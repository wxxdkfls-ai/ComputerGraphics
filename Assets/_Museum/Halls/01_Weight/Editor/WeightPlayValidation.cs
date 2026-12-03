using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MuseumOfLies.Common;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MuseumOfLies.Weight.EditorTools
{
    /// <summary>
    /// Menu: Museum ▸ Validate ▸ 01 Weight Profiles (Play mode in Weight.unity).
    /// Editor fixture: tracked-pose drivers are disabled and the controller transforms are moved by a scripted, identical hand path;
    /// the real NearFar interactors grab through a manual select input. Measures how far the VIRTUAL product moves for the SAME hand motion.
    /// This is not a perception result — 체감 무게는 Quest 3 착용 테스트로만 확인한다.
    /// </summary>
    public static class WeightPlayValidation
    {
        class Case { public string name; public WeightProfile profile; public bool twoHands; public Vector3 motion; public float lift25, lift50, endLift, endHoriz, maxGap; public bool settledAfter; public string note = ""; }

        static WeightGame game;
        static WeightCube cube;
        static XRBaseInputInteractor left, right;
        static List<Case> cases;
        static int index, phase;
        static double t0, deadline;
        static Vector3 startObj, handL0, handR0;
        static readonly List<string> log = new List<string>();
        const float MoveTime = 1.0f, HoldTime = 1.0f;

        [MenuItem("Museum/Validate/01 Weight Profiles (Play mode)")]
        public static void Menu() => Debug.Log(Run());

        public static string Run()
        {
            if (!EditorApplication.isPlaying) return "Enter Play mode in Weight.unity first";
            game = UnityEngine.Object.FindFirstObjectByType<WeightGame>();
            if (!game) return "WeightGame not found";
            string P(string n) => "Assets/_Museum/Halls/01_Weight/Data/Profiles/" + n + ".asset";
            var light = AssetDatabase.LoadAssetAtPath<WeightProfile>(P("WP_Light"));
            var medium = AssetDatabase.LoadAssetAtPath<WeightProfile>(P("WP_Medium"));
            var heavy = AssetDatabase.LoadAssetAtPath<WeightProfile>(P("WP_Heavy"));
            var extreme = AssetDatabase.LoadAssetAtPath<WeightProfile>(P("WP_Extreme"));
            var up = new Vector3(0, 0.30f, 0); var small = new Vector3(0, 0.10f, 0); var side = new Vector3(0.30f, 0.0f, 0);
            cases = new List<Case>
            {
                new Case { name = "LIGHT   one hand, lift 30 cm", profile = light, motion = up },
                new Case { name = "MEDIUM  one hand, lift 30 cm", profile = medium, motion = up },
                new Case { name = "HEAVY   one hand, lift 30 cm", profile = heavy, motion = up },
                new Case { name = "EXTREME one hand, lift 30 cm", profile = extreme, motion = up },
                new Case { name = "LIGHT   one hand, lift 10 cm", profile = light, motion = small },
                new Case { name = "MEDIUM  one hand, lift 10 cm", profile = medium, motion = small },
                new Case { name = "HEAVY   one hand, lift 10 cm", profile = heavy, motion = small },
                new Case { name = "HEAVY   two hands, lift 30 cm", profile = heavy, motion = up, twoHands = true },
                new Case { name = "EXTREME two hands, lift 30 cm", profile = extreme, motion = up, twoHands = true },
                new Case { name = "EXTREME one hand, drag 30 cm sideways", profile = extreme, motion = side },
            };
            foreach (var d in game.rig.origin.GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>()) d.enabled = false;
            left = game.rig.leftHand.GetComponentsInChildren<XRBaseInputInteractor>().First(x => x is NearFarInteractor);
            right = game.rig.rightHand.GetComponentsInChildren<XRBaseInputInteractor>().First(x => x is NearFarInteractor);
            foreach (var i in new[] { left, right }) { i.selectInput.inputSourceMode = XRInputButtonReader.InputSourceMode.ManualValue; i.selectInput.manualPerformed = false; }
            log.Clear();
            log.Add("EDITOR FIXTURE " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ": scripted identical hand paths (1.0 s move + 1.0 s hold), real interactors + production WeightCube code.");
            log.Add("Measures virtual product displacement only. NOT a perceived-weight result; no Quest 3 wearing test.");
            index = -1; phase = 0;
            deadline = EditorApplication.timeSinceStartup + 180;
            if (game.CurrentState == WeightGame.State.Introduction) game.StartShift();
            EditorApplication.update -= Tick; EditorApplication.update += Tick;
            return "Weight profile validation running…";
        }

        static void Tick()
        {
            try
            {
                if (!EditorApplication.isPlaying || !game) { Finish("FAIL: Play stopped"); return; }
                if (EditorApplication.timeSinceStartup > deadline) { Finish("FAIL: timeout"); return; }
                double now = EditorApplication.timeSinceStartup;
                if (phase == 0)
                {
                    cube = UnityEngine.Object.FindObjectsByType<WeightCube>(FindObjectsSortMode.None).FirstOrDefault();
                    if (!cube || !cube.Settled || game.CurrentState != WeightGame.State.Tutorial) return;
                    index++;
                    if (index >= cases.Count) { Finish(Summary()); return; }
                    var c = cases[index];
                    cube.Initialize(game, "VALIDATION_" + c.profile.name, 0, c.profile, cube.Home, false);
                    startObj = cube.transform.position;
                    float hx = cube.halfSize.x;
                    handR0 = startObj + new Vector3(hx * 0.6f, 0.01f, -0.02f);
                    handL0 = startObj + new Vector3(-hx * 0.6f, 0.01f, -0.02f);
                    game.rig.rightHand.position = handR0;
                    game.rig.leftHand.position = c.twoHands ? handL0 : handL0 + new Vector3(-0.5f, 0, -0.3f);
                    right.selectInput.manualPerformed = true;
                    phase = 1; t0 = now;
                    return;
                }
                var cs = cases[index];
                float t = (float)(now - t0);
                if (phase == 1)   // wait for the grab(s)
                {
                    if (cs.twoHands && t > 0.25f) left.selectInput.manualPerformed = true;
                    // the simulator's near caster may not report a hover for scripted poses → start the selection through the manager
                    // (IsSelectableBy is still evaluated by the interactable on the following frames)
                    var mgr = cube.interactionManager;
                    if (t > 0.3f && !cube.Held && cube.IsSelectableBy((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)right)) mgr.SelectEnter((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)right, cube);
                    if (cs.twoHands && t > 0.6f && cube.Held && !cube.TwoHanded && cube.IsSelectableBy((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)left)) mgr.SelectEnter((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)left, cube);
                    bool ok = cube.Held && (!cs.twoHands || cube.TwoHanded);
                    if (ok) { phase = 2; t0 = now; startObj = cube.transform.position; return; }
                    if (t > 1.5f) { cs.note = $"grab failed (held={cube.Held}, two={cube.TwoHanded}, selectableR={cube.IsSelectableBy((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)right)}, selectableL={cube.IsSelectableBy((UnityEngine.XR.Interaction.Toolkit.Interactors.IXRSelectInteractor)left)}, active={right.isSelectActive})"; Release(); phase = 4; t0 = now; }
                    return;
                }
                if (phase == 2)   // identical hand path
                {
                    float k = Mathf.Clamp01(t / MoveTime);
                    float s = Mathf.SmoothStep(0f, 1f, k);
                    game.rig.rightHand.position = handR0 + cs.motion * s;
                    if (cs.twoHands) game.rig.leftHand.position = handL0 + cs.motion * s;
                    float lift = cube.transform.position.y - startObj.y;
                    if (cs.lift25 == 0f && t >= 0.25f) cs.lift25 = Mathf.Max(0.0001f, lift);
                    if (cs.lift50 == 0f && t >= 0.5f) cs.lift50 = Mathf.Max(0.0001f, lift);
                    var grip = cube.transform.position - startObj; var hand = cs.motion * s;
                    cs.maxGap = Mathf.Max(cs.maxGap, (hand - grip).magnitude);
                    if (t >= MoveTime + HoldTime)
                    {
                        cs.endLift = cube.transform.position.y - startObj.y;
                        var d = cube.transform.position - startObj; d.y = 0; cs.endHoriz = d.magnitude;
                        if (!cube.Held) cs.note += " released by safety;";
                        Release(); phase = 3; t0 = now;
                    }
                    return;
                }
                if (phase == 3)   // after release the product must come back to rest (dock / home)
                {
                    if (cube.Settled) { cs.settledAfter = true; phase = 4; t0 = now; }
                    else if (t > 4f) { cs.settledAfter = false; cs.note += $" after release: held={cube.Held} slot={(cube.Slot ? cube.Slot.name : "none")} y={cube.transform.position.y:0.000};"; phase = 4; t0 = now; }
                    return;
                }
                if (phase == 4)
                {
                    if (!cube.Settled && t < 3f) return;
                    if (!cube.Settled || cube.Slot != cube.Home) { cube.Cancel(); cube.Dock(cube.Home, false); }
                    phase = 0;
                }
            }
            catch (Exception e) { Finish("FAIL: " + e); }
        }

        static void Release()
        {
            right.selectInput.manualPerformed = false; left.selectInput.manualPerformed = false;
            // a real grip release ends the selection; the forced fixture selection is ended the same way (non-cancel exit)
            if (cube) foreach (var i in cube.interactorsSelecting.ToArray()) cube.interactionManager.SelectExit(i, cube);
            game.rig.rightHand.position = handR0 + new Vector3(0, 0.25f, -0.25f);
            game.rig.leftHand.position = handL0 + new Vector3(0, 0.25f, -0.25f);
        }

        static string Summary()
        {
            log.Add("");
            log.Add("case                                   | obj Δy @0.25s | @0.50s | end Δy | end Δxz | max hand–grip gap | back at rest | note");
            foreach (var c in cases)
                log.Add($"{c.name,-38} | {c.lift25 * 100,6:0.0} cm | {c.lift50 * 100,5:0.0} cm | {c.endLift * 100,5:0.0} cm | {c.endHoriz * 100,5:0.0} cm | {c.maxGap * 100,5:0.0} cm | {(c.settledAfter ? "yes" : "NO")} | {c.note}");
            float L = cases[0].endLift, M = cases[1].endLift, H = cases[2].endLift, X = cases[3].endLift;
            log.Add("");
            Check(L > M && M > H && H > X, $"same 30 cm lift → object rise LIGHT {L * 100:0.0} > MEDIUM {M * 100:0.0} > HEAVY {H * 100:0.0} > EXTREME {X * 100:0.0} cm");
            Check(cases[4].endLift > cases[5].endLift && cases[5].endLift > cases[6].endLift, "same 10 cm lift → LIGHT > MEDIUM > HEAVY");
            Check(cases[6].endLift < 0.02f, $"HEAVY lift resistance: 10 cm hand lift raises it only {cases[6].endLift * 100:0.0} cm");
            Check(cases[2].lift25 < cases[0].lift25 * 0.5f, "HEAVY starts to rise later than LIGHT (first 0.25 s)");
            Check(cases[7].endLift > cases[2].endLift, $"HEAVY two hands {cases[7].endLift * 100:0.0} cm > one hand {cases[2].endLift * 100:0.0} cm");
            Check(cases[8].endLift > 0.05f && Mathf.Abs(cases[3].endLift) < 0.005f, $"EXTREME cannot be lifted with one hand ({cases[3].endLift * 100:0.0} cm) but can with two ({cases[8].endLift * 100:0.0} cm)");
            Check(cases[9].endHoriz > 0.05f && Mathf.Abs(cases[9].endLift) < 0.005f, $"EXTREME one hand drags along the bench {cases[9].endHoriz * 100:0.0} cm, stays on the surface");
            Check(cases.All(c => c.maxGap <= c.profile.maxHandOffset + 0.02f || c.note.Contains("released by safety")), "hand–grip gap stays within maxHandOffset (+2 cm grip tolerance) or the product is safely let go");
            Check(cases[3].note.Contains("released by safety"), "EXTREME pulled up with one hand slips out safely (stays on the bench) instead of stretching the virtual hand");
            Check(cases.All(c => c.settledAfter), "after release (mid-air or slipped) every product comes back to rest on its slot");
            Check(cases.All(c => !c.note.Contains("grab failed")), "all grabs (incl. second hand) succeeded through the real interactors");
            return "done";
        }

        static void Check(bool ok, string what) => log.Add((ok ? "PASS: " : "FAIL: ") + what);

        static void Finish(string result)
        {
            EditorApplication.update -= Tick;
            if (left != null) left.selectInput.manualPerformed = false;
            if (right != null) right.selectInput.manualPerformed = false;
            if (result != "done") log.Add(result);
            Directory.CreateDirectory("Docs/Validation");
            File.WriteAllLines("Docs/Validation/WEIGHT_PROFILE_EDITOR_RESULTS.txt", log);
            Debug.Log("[Weight validation]\n" + string.Join("\n", log));
        }
    }
}
