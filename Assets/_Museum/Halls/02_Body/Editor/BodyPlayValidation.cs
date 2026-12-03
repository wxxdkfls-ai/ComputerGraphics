using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MuseumOfLies.Common;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Body.EditorTools
{
    /// <summary>Editor fixtures inject poses/locked-hand state. Exercises production Update/snap/grab/stage flow; not a user study or headset validation.</summary>
    public static class BodyPlayValidation
    {
        static BodyGame game;
        static XRBaseInteractor left,right;
        static BodyCube pending;
        static int step;
        static double next,deadline;
        static List<string> checks;
        static bool wrongTest,pauseTest;
        public static string Run()
        {
            if(!EditorApplication.isPlaying)throw new Exception("Enter BODY Play mode first");
            game=UnityEngine.Object.FindFirstObjectByType<BodyGame>();
            if(!game || game.CurrentStage!=BodyGame.Stage.Intro)throw new Exception("Fresh BODY intro required");
            MuseumSession.ValidationMode=true;MuseumSession.Begin();MuseumSession.EnterExhibition("Body");
            var logField=typeof(BodyGame).GetField("log",BindingFlags.NonPublic|BindingFlags.Instance);
            ((ExperimentLogger)logField.GetValue(game)).Close();logField.SetValue(game,new ExperimentLogger("Body","editor_validation"));
            foreach(var p in game.rig.origin.GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>())p.enabled=false;
            left=game.rig.leftHand.GetComponentsInChildren<XRBaseInteractor>().First(x=>x is NearFarInteractor);
            right=game.rig.rightHand.GetComponentsInChildren<XRBaseInteractor>().First(x=>x is NearFarInteractor);
            checks=new List<string>{"EDITOR FIXTURES: synthetic poses and lock states; no human or Quest wearing results."};
            wrongTest=pauseTest=false;pending=null;step=0;deadline=EditorApplication.timeSinceStartup+90;next=0;
            game.Begin();EditorApplication.update-=Tick;EditorApplication.update+=Tick;return "BODY regression running";
        }
        static void Lock(BodyExtraHand hand,BodyHoldSwitch sw)
        {
            hand.transform.position=sw.contact.position;
            typeof(BodyExtraHand).GetField("<State>k__BackingField",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(hand,BodyExtraHand.HandState.Locked);
        }
        static void Tick()
        {
            try {
                if(!EditorApplication.isPlaying || !game){Finish("FAIL: Play stopped");return;}
                if(EditorApplication.timeSinceStartup>deadline){Finish("FAIL: timeout at "+game.CurrentStage+" placement="+game.PlacementCount);return;}
                game.rig.leftHand.position=game.frameHandle.transform.position;game.rig.rightHand.position=new Vector3(.1f,1.1f,.6f);
                if(EditorApplication.timeSinceStartup<next)return;
                next=EditorApplication.timeSinceStartup+.12;
                var stage=game.CurrentStage;
                if(stage==BodyGame.Stage.PracticeThird || stage==BodyGame.Stage.PracticeFourth){
                    Lock(game.third,game.switchA);if(game.fourth.Registered)Lock(game.fourth,game.switchB);
                    if(game.continueButton.interactable){checks.Add("PASS: practice lock gate "+stage);game.Continue();}return;
                }
                if(stage==BodyGame.Stage.Survey){game.survey.skipButton.Button.onClick.Invoke();return;}
                if(stage==BodyGame.Stage.Record){
                    Check(MuseumSession.Completed.Contains("Body"),"BODY completion/module registered");
                    Check(MuseumSession.Record("Body.ownership")=="미응답","skipped ownership preserved as missing");
                    Check(game.Records.Any(x=>x.stage=="Basic" && x.complete) && game.Records.Any(x=>x.stage=="Retest" && x.complete),"basic/retest both completed");
                    Check(!game.third.Registered && !game.fourth.Registered,"extra hands removed; real hands preserved");
                    Finish("PASS: full tutorial→2→3→4→2→survey→record flow");return;
                }
                if(!game.NeedsAssembly)return;
                if(stage==BodyGame.Stage.ThreeHands || stage==BodyGame.Stage.FourHands)Lock(game.third,game.switchA);
                if(stage==BodyGame.Stage.FourHands){Lock(game.fourth,game.switchB);if(!left.isPerformingManualInteraction)left.StartManualInteraction((IXRSelectInteractable)game.frameHandle);}
                if(stage==BodyGame.Stage.ThreeHands && !pauseTest && game.PlacementCount==1){
                    game.third.ResetHand();game.switchA.Tick();int before=game.PlacementCount;
                    Check(!game.Powered && game.SpawnSelected()==null && game.PlacementCount==before,"power loss pauses spawning without deleting progress");pauseTest=true;return;
                }
                if(stage==BodyGame.Stage.Retest && left.isPerformingManualInteraction)left.EndManualInteraction();
                if(pending){
                    if(step==0){right.StartManualInteraction((IXRSelectInteractable)pending.grab);step=1;return;}
                    right.EndManualInteraction();pending.GetComponent<Rigidbody>().isKinematic=true;
                    pending.transform.position=game.slots[game.PlacementCount].position;
                    pending=null;step=0;return;
                }
                if(stage==BodyGame.Stage.Basic && !wrongTest){
                    game.Select(3);var bad=game.SpawnSelected();bad.GetComponent<Rigidbody>().isKinematic=true;bad.transform.position=game.slots[0].position;
                    EditorApplication.delayCall+=()=>{Check(game.PlacementCount==0,"wrong-color cube rejected");if(bad)bad.transform.position=new Vector3(-1.5f,1.1f,.6f);};wrongTest=true;return;
                }
                if(game.PlacementCount>=game.TargetSequence.Length)return;
                pending=UnityEngine.Object.FindObjectsByType<BodyCube>(FindObjectsSortMode.None).FirstOrDefault(x=>!x.Docked && Vector3.Distance(x.transform.position,game.spawnPoint.position)<.14f);
                if(!pending){game.Select(game.TargetSequence[game.PlacementCount]);pending=game.SpawnSelected();}
            } catch(Exception ex){Finish("FAIL: "+ex);}
        }
        static void Check(bool pass,string label){if(!pass)throw new Exception(label);checks.Add("PASS: "+label);}
        static void Finish(string status)
        {
            EditorApplication.update-=Tick;checks.Add(status);Directory.CreateDirectory("Temp/Validation");File.WriteAllLines("Temp/Validation/body-play.txt",checks);Debug.Log(status);
        }
    }
}
