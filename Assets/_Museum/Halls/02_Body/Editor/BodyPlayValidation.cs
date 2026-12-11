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
    /// <summary>
    /// 에디터 회귀 검증: 두 손 → 세 손(HAND 01 고정 · HAND 03 버튼 · HAND 02 조립) → 네 손(HAND 02 고정 · HAND 04 조립) → 두 손 복원 → 설문 → 기록.
    /// 합성 입력(고정·트리거·잡기 진입점)으로 실제 Update/스냅/단계 흐름을 돌린다. 사람이나 Quest 착용 결과가 아니다.
    /// </summary>
    public static class BodyPlayValidation
    {
        static BodyGame game;
        static XRBaseInteractor right;
        static BodyCube pending;
        static int step;
        static double next,deadline;
        static List<string> checks;
        static bool wrongTest,pauseTest,lockChecked3,lockChecked4,returnChecked,moved4;
        static float originYaw0;
        public static string Run()
        {
            if(!EditorApplication.isPlaying)throw new Exception("Enter BODY Play mode first");
            game=UnityEngine.Object.FindFirstObjectByType<BodyGame>();
            if(!game || game.CurrentStage!=BodyGame.Stage.Intro)throw new Exception("Fresh BODY intro required");
            MuseumSession.ValidationMode=true;MuseumSession.Begin();MuseumSession.EnterExhibition("Body");
            var logField=typeof(BodyGame).GetField("log",BindingFlags.NonPublic|BindingFlags.Instance);
            ((ExperimentLogger)logField.GetValue(game)).Close();logField.SetValue(game,new ExperimentLogger("Body","editor_validation"));
            foreach(var p in game.rig.origin.GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>())p.enabled=false;
            right=game.rig.rightHand.GetComponentsInChildren<XRBaseInteractor>(true).First(x=>x is NearFarInteractor);
            checks=new List<string>{"EDITOR FIXTURES: synthetic lock/trigger/grab inputs; no human or Quest wearing results."};
            wrongTest=pauseTest=lockChecked3=lockChecked4=returnChecked=moved4=false;originYaw0=game.rig.origin.eulerAngles.y;pending=null;step=0;deadline=EditorApplication.timeSinceStartup+300;next=0;
            game.Begin();EditorApplication.update-=Tick;EditorApplication.update+=Tick;return "BODY regression running";
        }
        static void Tick()
        {
            try {
                if(!EditorApplication.isPlaying || !game){Finish("FAIL: Play stopped");return;}
                if(EditorApplication.timeSinceStartup>deadline){Finish("FAIL: timeout at "+game.CurrentStage+" placement="+game.PlacementCount);return;}
                game.rig.leftHand.position=new Vector3(-.3f,1.1f,.45f);
                if(!moved4){game.rig.rightHand.position=new Vector3(.1f,1.1f,.6f);game.rig.rightHand.rotation=Quaternion.identity;}
                if(EditorApplication.timeSinceStartup<next)return;
                next=EditorApplication.timeSinceStartup+.12;
                var stage=game.CurrentStage;
                if(stage==BodyGame.Stage.Survey){game.survey.skipButton.Button.onClick.Invoke();return;}
                if(stage==BodyGame.Stage.Record){
                    Check(Mathf.Abs(Mathf.DeltaAngle(originYaw0,game.rig.origin.eulerAngles.y))<0.1f,"XR Origin never rotated by the BODY flow");
                    Check(game.rig.origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider>(true).All(p=>p.enabled),"snap turn restored after retrieval");
                    Check(MuseumSession.Completed.Contains("Body"),"BODY completion/module registered");
                    Check(game.Records.Any(x=>x.stage=="Basic" && x.complete) && game.Records.Any(x=>x.stage=="Retest" && x.complete),"basic/retest both completed");
                    Check(!game.third.Registered && !game.fourth.Registered,"extra hands removed");
                    Check(game.LeftBase.State==BodyBaseHand.HandState.Active && game.RightBase.State==BodyBaseHand.HandState.Active && !game.baseLeftHand.Pinned && !game.baseRightHand.Pinned,"base hands unpinned at record");
                    Check(MuseumSession.Record("Body.lock_left_at")!="" && MuseumSession.Record("Body.lock_right_at")!="" && MuseumSession.Record("Body.unlock_at")!="","lock/unlock times recorded");
                    Check(int.Parse(MuseumSession.Record("Body.hand3_presses"))>0 && int.Parse(MuseumSession.Record("Body.hand4_grabs"))>0,"HAND03 presses / HAND04 grabs recorded");
                    Finish("PASS: full 2 → 3 (HAND03 calibrated) → lock HAND01+02 → 4 (HAND04 tracked) → 2 (returned) → survey → record");return;
                }
                // ── 세 손 연습: HAND 01 고정 → HAND 03 지급 → HAND 03으로 지정 색 → 다음 업무
                if(stage==BodyGame.Stage.PracticeThird){
                    Check(game.third.Registered,"HAND03 issued without locking a base hand");
                    if(!game.third.Calibrated){
                        Check(!game.continueButton.interactable,"no practice progress before HAND03 calibration");
                        game.third.TestCalibrate();return;
                    }
                    if(!lockChecked3){Check(!game.baseLeftHand.Pinned && game.LeftBase.State==BodyBaseHand.HandState.Active,"HAND01 still free in the three-hand stage");lockChecked3=true;}
                    if(!game.continueButton.interactable){
                        int want=(int)typeof(BodyGame).GetField("practiceColor",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(game);
                        game.third.TestPressAt(game.colorButtons[want]);return;
                    }
                    game.third.TestPressAt(game.continueButton);checks.Add("PASS: HAND03 practice "+game.Records.Last().stage);return;
                }
                // ── 네 손 연습: HAND 02 고정 → HAND 04 지급 → HAND 04로 연습 큐브를 받침에 → 다음 업무(HAND 03)
                if(stage==BodyGame.Stage.PracticeFourth){
                    if(game.LeftBase.State!=BodyBaseHand.HandState.Locked){Check(!game.fourth.Registered,"HAND04 not issued before both base hands are locked");game.TestLock(1);return;}
                    if(!game.fourth.Registered){game.TestLock(2);return;}
                    if(!lockChecked4){
                        Check(game.baseLeftHand.Pinned && game.switchA.HeldBy==1,"HAND01 pinned on SWITCH A, switch active");
                        Check(game.baseRightHand.Pinned && game.switchB.HeldBy==2,"HAND02 pinned on SWITCH B, switch active");
                        Check(!game.rig.rightHand.GetComponentsInChildren<XRBaseInteractor>(false).Any(),"right controller interactors off while HAND02 locked (input goes to HAND04 only)");
                        Check(game.rig.origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider>(true).All(p=>!p.enabled),"snap turn suppressed while HAND04 is active");
                        var start=game.fourth.transform.position;
                        Check(Vector3.Distance(start,game.spawnPoint.position)<0.25f,"HAND04 issued over the cube tray (no jump to the real right hand)");
                        lockChecked4=true;
                    }
                    if(!moved4){
                        // 오른쪽 컨트롤러를 10 cm 옮기고 30° 돌린다 → HAND 04가 같은 만큼 움직이고 돌아야 한다
                        var before=game.fourth.transform.position;var pinned=game.baseRightHand.transform.position;
                        game.rig.rightHand.position+=new Vector3(.1f,0,0);game.rig.rightHand.rotation=Quaternion.Euler(0,30,0);moved4=true;
                        EditorApplication.delayCall+=()=>{
                            Check(Vector3.Distance(game.fourth.transform.position-before,new Vector3(.1f,0,0))<0.01f,"HAND04 follows controller movement 1:1");
                            Check(Vector3.Distance(game.baseRightHand.transform.position,pinned)<0.001f,"pinned HAND02 does not move with the controller");
                        };
                        return;
                    }
                    if(!game.continueButton.interactable){
                        var c=game.LiveCubes.FirstOrDefault(x=>x && !x.Docked);
                        if(c)game.fourth.TestGrabAndPlace(c,game.slots[0].position);
                        return;
                    }
                    moved4=false;
                    game.third.TestPressAt(game.continueButton);checks.Add("PASS: HAND04 practice "+game.Records.Last().stage);return;
                }
                if(stage==BodyGame.Stage.Retest && !returnChecked && game.LeftBase.State==BodyBaseHand.HandState.Active && game.RightBase.State==BodyBaseHand.HandState.Active){
                    Check(!game.baseLeftHand.Pinned && !game.baseRightHand.Pinned,"HAND01/02 unpinned on removal");
                    Check(right.gameObject.activeInHierarchy,"right controller grab restored");
                    returnChecked=true;
                }
                if(stage==BodyGame.Stage.Retest && !returnChecked)return;   // 회수 연출이 끝날 때까지
                if(!game.NeedsAssembly)return;
                bool extra=stage==BodyGame.Stage.ThreeHands || stage==BodyGame.Stage.FourHands;
                if(extra && game.continueButton.interactable){game.third.TestPressAt(game.continueButton);checks.Add("PASS: HAND03 '다음 업무' after assembly "+stage);return;}
                if(stage==BodyGame.Stage.ThreeHands && !pauseTest && game.PlacementCount==0){
                    Check(game.Powered,"three-hand stage runs with both base hands free");pauseTest=true;
                }
                if(pending){
                    if(stage==BodyGame.Stage.FourHands){
                        // HAND 04가 직접 집어 다음 칸에 놓는다
                        game.fourth.TestGrabAndPlace(pending,game.slots[game.PlacementCount].position);
                        pending=null;return;
                    }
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
                if(!pending){
                    int want=game.TargetSequence[game.PlacementCount];
                    if(extra){game.third.TestPressAt(game.colorButtons[want]);game.third.TestPressAt(game.spawnButton);}   // 세 손·네 손: HAND 03이 색·생성 버튼
                    else{game.Select(want);game.SpawnSelected();}
                }
            } catch(Exception ex){Finish("FAIL: "+ex);}
        }
        static void Check(bool pass,string label){if(!pass)throw new Exception(label);checks.Add("PASS: "+label);}
        static void Finish(string status)
        {
            EditorApplication.update-=Tick;checks.Add(status);Directory.CreateDirectory("Temp/Validation");File.WriteAllLines("Temp/Validation/body-play.txt",checks);Debug.Log(status);
        }
    }
}
