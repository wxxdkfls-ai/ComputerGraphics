using System.Collections.Generic;
using MuseumOfLies.Common;
using MuseumOfLies.EditorTools;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MuseumOfLies.CentralHall.EditorTools
{
    public static class CentralHallSceneBuilder
    {
        const string HallDir = "Assets/_Museum/Halls/00_CentralHall/";
        const string ScenePath = HallDir + "CentralHall.unity";
        const string XROriginPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        const float HalfW = 6f, HalfD = 6f, H = 5.4f, WallT = 0.4f;
        const float DoorW = 2.2f, DoorH = 3.2f, VestDepth = 2f;
        static Material M(string token) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Museum/Common/Materials/M_" + token + ".mat");
        static Material Env(string n) => MuseumEnvironmentKit.Mat(n);
        static float CT => MuseumEnvironmentKit.ConcreteTile;

        [MenuItem("Museum/Build Scene/00 Central Hall")]
        public static void Build()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_Timer.prefab") == null) MuseumUIBuilder.BuildAll();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MuseumEnvironmentKit.ApplyGalleryLighting();

            var room = new GameObject("Atrium").transform;
            var concrete = Env("GalleryWall");
            var dark = M("Charcoal");

            // ── floor / ceiling
            var floor = MuseumEnvironmentKit.WorldBox("Floor", room, new Vector3(0, -0.05f, 0), new Vector3(HalfW * 2, 0.1f, HalfD * 2), Env("GalleryFloor"), MuseumEnvironmentKit.FloorTile);
            MuseumEnvironmentKit.WorldBox("Ceiling", room, new Vector3(0, H + 0.05f, 0), new Vector3(HalfW * 2, 0.1f, HalfD * 2), Env("GalleryCeiling"), 1.8f);
            MuseumEnvironmentKit.LinearCeiling(room,HalfW*2,HalfD*2,H,0);


            var gates = new List<Gate>();
            TMP_Text lockLabel = null;
            var route = new GameObject("FinalRoute").transform;
            AutoDoor finalDoor = null;
            TMP_Text finalSign = null;
            Renderer lamp = null;
            for (int i = 0; i < 4; i++)
            {
                bool final = i == 3;
                var wall = new GameObject(final ? "Registration" : MuseumSession.HallIds[i]).transform;
                wall.SetParent(room, false);
                wall.localRotation = Quaternion.Euler(0, (i - 1) * 90, 0);
                float offset = i == 0 ? 1.75f : i == 2 ? -1.75f : 0;
                float left = offset - DoorW / 2, right = offset + DoorW / 2;
                void Segment(string name, float a, float b, float bottom)
                {
                    MuseumEnvironmentKit.WorldBox(name, wall, new Vector3((a+b)/2, (bottom+H)/2, HalfD+WallT/2),
                        new Vector3(b-a, H-bottom, WallT), concrete, CT);
                }
                Segment("West", -HalfW, left, 0);
                Segment("East", right, HalfW, 0);
                Segment("Lintel", left, right, DoorH);
                foreach (int side in new[]{-1,1})
                {
                    float x = side * 5.45f;
                    MuseumEnvironmentKit.WorldBox("Pier", wall, new Vector3(x,H/2,5.85f), new Vector3(.34f,H,.3f), concrete,CT);
                    MuseumEnvironmentKit.WorldBox("Reveal", wall, new Vector3(x, H/2,5.69f), new Vector3(.034f,H,.018f), dark,CT);
                }
                var gate = BuildGate(wall, i, wall.name, offset, HalfD);
                if (!final)
                {
                    gate.ApplyHall(MuseumSession.HallIds[i]);
                    gate.gateLabel.alignment = TextAlignmentOptions.Center;
                    gate.gateLabel.margin = new Vector4(0,0,0,190);
                    WorldText("TitleKr",gate.transform,new Vector3(0,3.63f,-.055f),2800,250,MuseumUIBuilder.KrBold,99,MuseumPalette.Charcoal,TextAlignmentOptions.Center,MuseumExhibitions.All[i].titleKr);
                    gate.SetState(false,true);
                    gates.Add(gate);
                    var stripe = MuseumEnvironmentKit.WorldBox("Approach",wall,new Vector3(offset,.005f,3.53f),
                        new Vector3(.065f,.004f,1.44f),gate.hallMaterials[i],1);
                    Object.DestroyImmediate(stripe.GetComponent<Collider>());
                    continue;
                }
                finalDoor = gate.door;
                finalDoor.locked = true;
                lamp = gate.transform.Find("LightBar").GetComponent<Renderer>();
                lamp.sharedMaterial = dark;
                foreach (var digit in gate.doorDigits) digit.text = "";
                gate.gateLabel.fontSize = 155;
                gate.gateLabel.alignment = TextAlignmentOptions.Center;
                gate.gateLabel.margin = new Vector4(0,0,0,280);
                gate.gateLabel.text = "FINAL EXHIBIT";
                lockLabel = gate.placardTitle;
                gate.placardStatus.text = "";
                finalSign = WorldText("RegistrationSign",gate.transform,new Vector3(0,3.6f,-.08f),2400,280,
                    MuseumUIBuilder.KrBold,114,MuseumPalette.Charcoal,TextAlignmentOptions.Center,"마지막 전시실");
                Object.DestroyImmediate(gate);
            }
            for (int j=0; j<8; j++)
                foreach (int side in new[]{-1,1})
                {
                    var arrow = MuseumEnvironmentKit.WorldBox("Chevron",route,new Vector3(side*.16f,.012f,3-j*1.06f),
                        new Vector3(.42f,.006f,.07f),dark,1);
                    arrow.transform.localRotation = Quaternion.Euler(0,-side*36,0);
                    Object.DestroyImmediate(arrow.GetComponent<Collider>());
                }
            route.gameObject.SetActive(false);
            var status = WorldText("AssessmentStatus",room,new Vector3(-3.72f,1.84f,5.93f),2440,1600,
                MuseumUIBuilder.KrBold,102,MuseumPalette.Charcoal,TextAlignmentOptions.MidlineLeft,"");
            Placard(status.transform.parent,2.62f,1.74f);
            var objective = WorldText("Objective",room,new Vector3(3.72f,1.84f,5.93f),2440,1600,
                MuseumUIBuilder.KrBold,87,MuseumPalette.Charcoal,TextAlignmentOptions.MidlineLeft,"");
            Placard(objective.transform.parent,2.62f,1.74f);
            var hud = WorldText("NextGoal",room,Vector3.zero,1500,160,MuseumUIBuilder.KrBold,36,
                MuseumPalette.Charcoal,TextAlignmentOptions.Center,"");
            hud.gameObject.transform.parent.gameObject.SetActive(false);
            // ── XR rig & systems
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab));
            var spawn = new GameObject("Spawn_Entrance").transform;
            spawn.SetPositionAndRotation(new Vector3(0, 0, -3.25f), Quaternion.identity);
            origin.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(XRUIInputModule));

            var systems = new GameObject("Systems");
            // 손 = 공통 손 (XRRig → CommonXRHands, ABILITY 기준). 이전: systems.AddComponent<MannequinHand>().material = MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Mannequin;   // 인공적인 손 — 처음부터 마네킹과 같은 손
            var rig = systems.AddComponent<XRRig>();
            rig.origin = origin.transform;
            rig.locomotion = XRRig.LocomotionMode.LeftStickWalk;
            rig.Resolve();
            var tone = systems.AddComponent<AudioSource>();
            tone.spatialBlend = 0f; tone.volume = 0.22f; tone.playOnAwake = false;

            var ctrl = systems.AddComponent<CentralHallController>();
            ctrl.rig = rig; ctrl.gates = gates; ctrl.defaultSpawn = spawn; ctrl.roomTone = tone;

            ctrl.truthDoor = finalDoor;
            ctrl.truthDoorPlane = finalDoor.transform;
            ctrl.truthLight = lamp;
            ctrl.truthLightOff = dark;
            ctrl.truthLightOn = MuseumInteractionKit.LampOn();
            ctrl.truthPlacard = finalSign;
            ctrl.lockLabel = lockLabel;
            ctrl.status = status;
            ctrl.objective = objective;
            ctrl.goal = hud;
            ctrl.route = route.gameObject;
            // ── THE UNFINISHED EXHIBIT: 관람 패스 발급기(입장 위치 앞 왼쪽) + 중앙 전시 조립 장치(공간의 시각적 중심)
            var modulePrefab = MuseumNarrativeKit.Prefab("PF_RecordModule").GetComponent<RecordModule>();
            var dispenser = MuseumQuestKit.BuildDispenser(room, new Vector3(-1.25f, 0, -2.05f), -50f);
            var asm = MuseumQuestKit.BuildAssembly(room, new Vector3(0, 0, 0.35f), 0f, modulePrefab);
            ctrl.dispenser = dispenser; ctrl.scanner = asm.scanner; ctrl.sockets = asm.sockets; ctrl.tray = asm.tray;
            ctrl.activateButton = asm.activate; ctrl.recallButton = asm.recall; ctrl.activateLamp = asm.activateLamp;
            ctrl.activateLampOff = asm.activateLamp.sharedMaterial; ctrl.activateLampOn = MuseumInteractionKit.LampOn();
            ctrl.deviceDisplay = asm.display; ctrl.deviceProgress = asm.progress;
            ctrl.modulePrefab = modulePrefab; ctrl.passPrefab = MuseumQuestKit.PassPrefab;
            ctrl.Refresh();
            MuseumNarrativeKit.AddDialogueSystem();
            MuseumNarrativeKit.AddTerminal(room,new Vector3(-4.8f,0,-3.9f),-135);
            MuseumIntegrationBuilder.AddSafety();
            // ACT 1 평범한 박물관 → THE COLD INSTITUTION Bright: 무광 흰 벽, 광택 바닥, 검은 메시 천장 + 촘촘한 가로 선형 조명
            MuseumInstitutionKit.Restyle(MuseumInstitutionKit.Style.Bright);
            EditorSceneManager.SaveScene(scene, ScenePath);
            MuseumEnvironmentKit.BakeProbe("ReflectionProbe", new Vector3(0, H / 2, 0), new Vector3(HalfW * 2, H, HalfD * 2), HallDir + "CentralHall_Reflection.exr");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            int entIdx = list.FindIndex(s => s.path.Contains("00_Entrance"));
            list.Insert(entIdx >= 0 ? entIdx + 1 : 0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[Museum] Central Hall built: " + ScenePath);
        }

        // ───────────────────────── parts ─────────────────────────

        static Gate BuildGate(Transform parent, int index, string label, float side, float z)
        {
            // Gate root sits in the wall opening; its +Z points INTO the vestibule (away from the atrium).
            var root = new GameObject($"Gate_{label}").transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(side, 0, z);
            root.localRotation = Quaternion.identity;
            var gate = root.gameObject.AddComponent<Gate>();
            gate.index = index; gate.positionLabel = label;

            // ── reference design (2026-12-04): light gray surround → slate frame → white light bar → Ivory "DEPT. 0N / TITLE" sign
            //    → double door painted in the hall colour with an inset line and a big split number → call panel on the right.
            var frameMat = HallMaterial("Gate_Frame", MuseumPalette.WaitingFrame, 0.25f, 0f);
            var surroundMat = HallMaterial("Gate_Surround", MuseumPalette.WaitingWall, 0.2f, 0f);
            const float SurW = 3.5f, SurTop = 4.5f, FrameOut = DoorW / 2 + 0.1f;
            float sideW = SurW / 2 - FrameOut;
            MuseumEnvironmentKit.WorldBox("Surround_L", root, new Vector3(-(FrameOut + sideW / 2), SurTop / 2, -0.01f), new Vector3(sideW, SurTop, 0.02f), surroundMat, 1f);
            MuseumEnvironmentKit.WorldBox("Surround_R", root, new Vector3(FrameOut + sideW / 2, SurTop / 2, -0.01f), new Vector3(sideW, SurTop, 0.02f), surroundMat, 1f);
            MuseumEnvironmentKit.WorldBox("Surround_Top", root, new Vector3(0, (DoorH + 0.1f + SurTop) / 2, -0.01f), new Vector3(FrameOut * 2, SurTop - DoorH - 0.1f, 0.02f), surroundMat, 1f);

            MuseumEnvironmentKit.WorldBox("Jamb_L", root, new Vector3(-DoorW / 2 - 0.04f, DoorH / 2, 0.185f), new Vector3(0.1f, DoorH, 0.45f), frameMat, 1f);
            MuseumEnvironmentKit.WorldBox("Jamb_R", root, new Vector3(DoorW / 2 + 0.04f, DoorH / 2, 0.185f), new Vector3(0.1f, DoorH, 0.45f), frameMat, 1f);
            MuseumEnvironmentKit.WorldBox("Head", root, new Vector3(0, DoorH + 0.04f, 0.185f), new Vector3(DoorW + 0.2f, 0.1f, 0.45f), frameMat, 1f);
            var bar = MuseumEnvironmentKit.WorldBox("LightBar", root, new Vector3(0, DoorH + 0.13f, -0.03f), new Vector3(1.1f, 0.04f, 0.02f), Env("LightStrip"), 1f);
            Object.DestroyImmediate(bar.GetComponent<Collider>());

            float signH = 0.9f, signY = DoorH + 0.2f + signH / 2;
            var board = MuseumEnvironmentKit.WorldBox("Sign_Board", root, new Vector3(0, signY, -0.03f), new Vector3(2.95f, signH, 0.02f), M("Ivory"), 1f);
            Object.DestroyImmediate(board.GetComponent<Collider>());
            var lab = WorldText("Sign_Label", root, new Vector3(0, signY, -0.045f), 2950, 900, MuseumUIBuilder.EnBold, 200, MuseumPalette.Black, TextAlignmentOptions.MidlineLeft, "DEPT. 00\nEXHIBITION");
            lab.textWrappingMode = TextWrappingModes.NoWrap; lab.margin = new Vector4(190, 0, 120, 0);
            lab.characterSpacing = 4; lab.lineSpacing = 24;
            lab.fontSize = 210;
            gate.band = null; gate.accentStrip = null;
            gate.gateLabel = lab;
            gate.hallMaterials = new[] { M("Weight"), M("Ability"), M("DoNothing") };
            gate.lineMaterials = new[] { LineMat("Weight", MuseumPalette.Weight), LineMat("Ability", MuseumPalette.Ability), LineMat("DoNothing", MuseumPalette.DoNothing) };

            // call panel (decorative — the door opens by standing in front of it)
            var call = MuseumEnvironmentKit.WorldBox("CallPanel", root, new Vector3(FrameOut + sideW / 2 - 0.02f, 1.25f, -0.035f), new Vector3(0.13f, 0.28f, 0.03f), M("Charcoal"), 1f);
            Object.DestroyImmediate(call.GetComponent<Collider>());
            var dot = Prim(PrimitiveType.Sphere, "CallDot", call.transform, new Vector3(0, 0.07f, -0.016f), new Vector3(0.04f, 0.04f, 0.012f), M("Ivory"));
            Object.DestroyImmediate(dot.GetComponent<Collider>());

            // sliding leaves (hall colour applied at runtime) — each carries half of the inset line and one digit of the number
            var door = root.gameObject.AddComponent<AutoDoor>();
            var l = MuseumEnvironmentKit.WorldBox("Leaf_L", root, new Vector3(-DoorW / 4, DoorH / 2, 0.2f), new Vector3(DoorW / 2, DoorH, 0.06f), M("LightGray"), 1f, true, false);
            var r = MuseumEnvironmentKit.WorldBox("Leaf_R", root, new Vector3(DoorW / 4, DoorH / 2, 0.2f), new Vector3(DoorW / 2, DoorH, 0.06f), M("LightGray"), 1f, true, false);
            var seam = MuseumEnvironmentKit.WorldBox("Seam", l.transform, new Vector3(DoorW / 4 - 0.004f, 0, -0.032f), new Vector3(0.008f, DoorH, 0.004f), frameMat, 1f, false, false);
            Object.DestroyImmediate(seam.GetComponent<BoxCollider>());
            const float inset = 0.12f, lw = 0.02f; float half = DoorW / 4;
            var lines = new List<Renderer>();
            foreach (var (leaf, s) in new[] { (l.transform, -1f), (r.transform, 1f) })
            {
                float vx = s * (half - inset), lvh = DoorH - inset;
                var lv = MuseumEnvironmentKit.WorldBox("Line_V", leaf, new Vector3(vx, lvh / 2 - DoorH / 2, -0.032f), new Vector3(lw, lvh, 0.004f), M("LightGray"), 1f, false, false);
                var hlen = half * 2 - inset;
                var h = MuseumEnvironmentKit.WorldBox("Line_H", leaf, new Vector3(s * (half - inset - hlen / 2 + lw / 2) , DoorH / 2 - inset, -0.032f), new Vector3(hlen, lw, 0.004f), M("LightGray"), 1f, false, false);
                foreach (var go in new[] { lv, h }) { Object.DestroyImmediate(go.GetComponent<BoxCollider>()); lines.Add(go.GetComponent<Renderer>()); }
            }
            var digitL = WorldText("Digit", l.transform, new Vector3(0, 0.4f, -0.036f), DoorW / 2 * 1000, 1000, MuseumUIBuilder.EnBold, 780, MuseumPalette.Ivory, TextAlignmentOptions.MidlineRight, "0");
            digitL.margin = new Vector4(0, 0, 28, 0); digitL.textWrappingMode = TextWrappingModes.NoWrap;
            var digitR = WorldText("Digit", r.transform, new Vector3(0, 0.4f, -0.036f), DoorW / 2 * 1000, 1000, MuseumUIBuilder.EnBold, 780, MuseumPalette.Ivory, TextAlignmentOptions.MidlineLeft, "0");
            digitR.margin = new Vector4(28, 0, 0, 0); digitR.textWrappingMode = TextWrappingModes.NoWrap;
            gate.leaves = new[] { l.GetComponent<Renderer>(), r.GetComponent<Renderer>() };
            gate.leafLines = lines.ToArray();
            gate.doorDigits = new TMP_Text[] { digitL, digitR };
            door.leafLeft = l.transform; door.leafRight = r.transform; door.slide = DoorW / 2 - 0.04f;
            var a = root.gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 1f; a.maxDistance = 15f; a.volume = 0.8f;
            door.audioSource = a;
            gate.door = door;

            // vestibule behind the door — dark, short, reveals nothing
            var v = new GameObject("Vestibule").transform; v.SetParent(root, false);
            float d0 = 0, d1 = d0 + VestDepth, vw = DoorW + 0.4f, vh = DoorH + 0.2f;
            var vf = MuseumEnvironmentKit.WorldBox("Floor", v, new Vector3(0, -0.05f, (d0 + d1) / 2), new Vector3(vw, 0.1f, d1 - d0), Env("CorridorFloor"), MuseumEnvironmentKit.FloorTile);
            MuseumEnvironmentKit.WorldBox("Ceiling", v, new Vector3(0, vh + 0.05f, (d0 + d1) / 2), new Vector3(vw, 0.1f, d1 - d0), Env("CorridorCeiling"), CT);
            MuseumEnvironmentKit.WorldBox("Wall_L", v, new Vector3(-vw / 2 - 0.1f, vh / 2, (d0 + d1) / 2), new Vector3(0.2f, vh, d1 - d0), Env("CorridorWall"), CT);
            MuseumEnvironmentKit.WorldBox("Wall_R", v, new Vector3(vw / 2 + 0.1f, vh / 2, (d0 + d1) / 2), new Vector3(0.2f, vh, d1 - d0), Env("CorridorWall"), CT);
            MuseumEnvironmentKit.WorldBox("Wall_End", v, new Vector3(0, vh / 2, d1 + 0.1f), new Vector3(vw + 0.4f, vh, 0.2f), Env("CorridorWall"), CT);
            MuseumEnvironmentKit.WorldBox("Strip", v, new Vector3(0, vh - 0.02f, (d0 + d1) / 2), new Vector3(0.06f, 0.02f, d1 - d0 - 0.4f), Env("LightStrip"), 1f);
            var soon = WorldText("ComingSoon", v, new Vector3(0, 1.55f, d1 - 0.01f), 900, 300, MuseumUIBuilder.KrBold, 54, MuseumPalette.Charcoal, TextAlignmentOptions.Center,
                "이 전시는 아직 준비 중입니다\n<size=32>다른 문을 선택해 주세요</size>");
            var soonRoot = new GameObject("ComingSoon").transform; soonRoot.SetParent(v, false);
            soon.transform.parent.SetParent(soonRoot, true);
            Placard(soon.transform.parent, 0.95f, 0.36f);
            gate.comingSoon = soon;
            gate.comingSoonRoot = soonRoot.gameObject;
            soonRoot.gameObject.SetActive(false);
            gate.enterDepth = 1.0f; // one step past the door frame = enter

            // identical floor mark in front of every door: "stand here and it opens" (no hint about the content)
            MuseumEnvironmentKit.WorldBox("Mat_Outer", root, new Vector3(0, 0.003f, -1.1f), new Vector3(1.8f, 0.006f, 1.2f), M("Charcoal"), 1f);
            MuseumEnvironmentKit.WorldBox("Mat_Inner", root, new Vector3(0, 0.004f, -1.1f), new Vector3(1.72f, 0.006f, 1.12f), Env("GalleryFloor"), MuseumEnvironmentKit.FloorTile);

            // Korean title + tagline + state beside the gate (reference: Korean title under the English sign)
            var plc = WorldText("Placard", root, new Vector3(SurW / 2 + 0.4f, 1.45f, -0.045f), 640, 280, MuseumUIBuilder.KrRegular, 26, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "");
            Placard(plc.transform.parent, 0.66f, 0.3f);
            gate.placardTitle = plc;
            var status = MuseumUIBuilder.Text("Status", plc.transform.parent, MuseumUIBuilder.KrBold, 24, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "전시 관람 가능");
            MuseumUIBuilder.TopLeft(status.rectTransform, 22, 214, 600, 44); status.textWrappingMode = TextWrappingModes.NoWrap;
            gate.placardStatus = status;

            // where you stand when you come back out of this gate (2 m into the atrium, facing it)
            var ret = new GameObject("ReturnSpawn").transform; ret.SetParent(root, false);
            ret.localPosition = new Vector3(0, 0, -3.1f);
            ret.rotation = Quaternion.identity;
            gate.returnSpawn = ret;
            return gate;
        }

        public static Material Mannequin => HallMaterial("Mannequin", MuseumPalette.CeilingPanel, 0.62f, 0f);

        public static Transform Figure(Transform parent, bool seated) => FigureModel(parent, seated).Head;

        static MannequinModel FigureModel(Transform parent, bool seated)
        {
            var figure = new GameObject(seated ? "Figure_Seated" : "Figure_Standing").transform;
            figure.SetParent(parent, false);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MannequinModel.AssetPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, figure);
            var model = new MannequinModel(instance, Mannequin, -figure.forward);
            var bounds = model.MeshBounds(figure);
            model.Root.localScale *= 1.82f / bounds.size.y;

            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? 1f : -1f;
                MannequinModel.Aim(model.Arm[i], model.Forearm[i],
                    figure.TransformDirection(new Vector3(side * 0.1f, -1f, seated ? -0.25f : 0.03f)));
                MannequinModel.Aim(model.Forearm[i], model.Hand[i],
                    figure.TransformDirection(seated ? new Vector3(-side * 0.18f, -0.25f, -1f) : Vector3.down));
                if (!seated) continue;

                Quaternion footRotation = model.Foot[i].rotation;
                MannequinModel.Aim(model.Thigh[i], model.Shin[i], -figure.forward);
                MannequinModel.Aim(model.Shin[i], model.Foot[i], -figure.up - 0.16f * figure.forward);
                model.Foot[i].rotation = footRotation;
            }

            bounds = model.MeshBounds(figure);
            if (seated)
            {
                var hips = figure.InverseTransformPoint(model.Hips.position);
                model.Root.localPosition += new Vector3(-hips.x, 0.52f - hips.y, 0.06f - hips.z);
            }
            else
            {
                model.Root.localPosition -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            }
            return model;
        }

        static TextMeshProUGUI WorldText(string name, Transform parent, Vector3 localPos, float w, float h, TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, string text)
        {
            var rt = MuseumUIBuilder.WorldCanvas(name, w, h, false);
            rt.SetParent(parent, false);
            rt.localPosition = localPos;
            rt.localRotation = Quaternion.identity;
            var t = MuseumUIBuilder.Text("Text", rt, font, size, color, align, text);
            MuseumUIBuilder.Stretch(t.rectTransform);
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        /// <summary>Ivory placard board behind a world text canvas (UI stays on the base palette).</summary>
        static void Placard(Transform canvas, float w, float h)
        {
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = "Board";
            Object.DestroyImmediate(b.GetComponent<Collider>());
            b.transform.SetParent(canvas.parent, false);
            b.transform.localPosition = canvas.localPosition + canvas.localRotation * new Vector3(0, 0, 0.012f);
            b.transform.localRotation = canvas.localRotation;
            b.transform.localScale = new Vector3(w, h, 0.02f);
            b.GetComponent<Renderer>().sharedMaterial = M("Ivory");
            b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var t = canvas.GetComponentInChildren<TextMeshProUGUI>();
            if (t && t.margin == Vector4.zero) t.margin = new Vector4(22, 18, 22, 0);
        }

        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Inset line on the door leaf: the hall colour lifted toward Ivory (tokens only, no HEX).</summary>
        static Material LineMat(string hall, Color accent) => HallMaterial("Gate_Line_" + hall, Color.Lerp(accent, MuseumPalette.Ivory, 0.35f), 0.3f, 0f);

        static Material HallMaterial(string name, Color c, float smooth, float metal)
        {
            string path = HallDir + "Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            if (!AssetDatabase.IsValidFolder(HallDir + "Materials")) AssetDatabase.CreateFolder(HallDir.TrimEnd('/'), "Materials");
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
