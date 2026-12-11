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
    /// <summary>
    /// Menu: Museum ▸ Build Scene ▸ 00 Central Hall
    /// Monumental concrete atrium (18 × 24 m, 10 m ceiling): colonnade, grand staircase to the (locked) Truth Room,
    /// museum title wall, empty plinths, bench, and FOUR IDENTICAL automatic doors (2 per side wall).
    /// Which exhibition is behind which door is decided at runtime and never shown before entering.
    /// Movement: left stick walk + right stick snap turn (no teleport).
    /// </summary>
    public static class CentralHallSceneBuilder
    {
        const string HallDir = "Assets/_Museum/Halls/00_CentralHall/";
        const string ScenePath = HallDir + "CentralHall.unity";
        const string XROriginPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";

        const float HalfW = 9f, HalfD = 12f, H = 10f, WallT = 0.4f;
        const float DoorW = 2.2f, DoorH = 3.2f, VestDepth = 4f;
        static readonly float[] GateZ = { -5f, 1f };          // near, far (from the entrance)
        const float StairW = 7f, StepH = 0.2f, StepRun = 0.32f, StairZ0 = 3.4f; const int Steps = 20;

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

            // ── north / south walls
            MuseumEnvironmentKit.WorldBox("Wall_North", room, new Vector3(0, H / 2, HalfD + WallT / 2), new Vector3(HalfW * 2 + 0.8f, H, WallT), concrete, CT);
            MuseumEnvironmentKit.WorldBox("Wall_South", room, new Vector3(0, H / 2, -HalfD - WallT / 2), new Vector3(HalfW * 2 + 0.8f, H, WallT), concrete, CT);

            // ── side walls with two door openings each
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (HalfW + WallT / 2);
                var cuts = new List<(float a, float b)>();
                foreach (var gz in GateZ) cuts.Add((gz - DoorW / 2, gz + DoorW / 2));
                float z = -HalfD;
                int seg = 0;
                foreach (var c in cuts)
                {
                    MuseumEnvironmentKit.WorldBox($"Wall_{(side < 0 ? "W" : "E")}_{seg++}", room, new Vector3(x, H / 2, (z + c.a) / 2), new Vector3(WallT, H, c.a - z), concrete, CT);
                    MuseumEnvironmentKit.WorldBox($"Wall_{(side < 0 ? "W" : "E")}_Lintel{seg}", room, new Vector3(x, (DoorH + H) / 2, (c.a + c.b) / 2), new Vector3(WallT, H - DoorH, c.b - c.a), concrete, CT);
                    z = c.b;
                }
                MuseumEnvironmentKit.WorldBox($"Wall_{(side < 0 ? "W" : "E")}_{seg}", room, new Vector3(x, H / 2, (z + HalfD) / 2), new Vector3(WallT, H, HalfD - z), concrete, CT);
            }

            // ── colonnade: 2 rows × 5 monumental columns
            var cols = new GameObject("Colonnade").transform; cols.SetParent(room, false);
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < 5; i++)
                {
                    float cz = -8f + i * 3.6f;
                    var p = new Vector3(side * 5.6f, 0, cz);
                    MuseumEnvironmentKit.WorldBox($"Column_{(side < 0 ? "W" : "E")}{i}", cols, p + Vector3.up * H / 2, new Vector3(1.1f, H, 1.1f), Env("Concrete"), CT, true);
                    MuseumEnvironmentKit.WorldBox($"Column_{(side < 0 ? "W" : "E")}{i}_Base", cols, p + Vector3.up * 0.12f, new Vector3(1.4f, 0.24f, 1.4f), M("LightGray"), CT);
                }

            // ── grand staircase → landing → Truth Room door (locked)
            var truth = BuildStairs(room, concrete, dark);

            // ── title wall
            var title = WorldText("Title", room, new Vector3(0, 9.0f, HalfD - 0.02f), 12000, 1000, MuseumUIBuilder.EnBold, 760, MuseumPalette.Black, TextAlignmentOptions.Center, "THE MUSEUM OF LIES");
            title.characterSpacing = 18;
            WorldText("TitleKR", room, new Vector3(0, 8.15f, HalfD - 0.02f), 8000, 500, MuseumUIBuilder.KrBold, 340, MuseumPalette.Black, TextAlignmentOptions.Center, "거짓말하는 박물관");
            WorldText("Question", room, new Vector3(0, 7.62f, HalfD - 0.02f), 8000, 300, MuseumUIBuilder.KrRegular, 170, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "당신은 당신을 얼마나 믿습니까?");

            // ── museum furniture: bench + two empty plinths (the exhibits "haven't arrived" — foreshadowing)
            var furn = new GameObject("Furniture").transform; furn.SetParent(room, false);
            // (bench moved off the axis — the centre line is the visitor's procession: objects → status → records → OBJECT 003 → final stairs)
            MuseumEnvironmentKit.WorldBox("Bench", furn, new Vector3(-3.6f, 0.22f, -1.4f), new Vector3(0.55f, 0.44f, 2.2f), M("Charcoal"), 1f, true);
            foreach (float side in new float[0])
            {
                var pp = new Vector3(side * 2.9f, 0, -0.6f);
                MuseumEnvironmentKit.WorldBox($"Plinth_{(side < 0 ? "W" : "E")}", furn, pp + Vector3.up * 0.5f, new Vector3(0.6f, 1f, 0.6f), M("Ivory"), 1f, true);
                var lab = WorldText($"PlinthLabel_{(side < 0 ? "W" : "E")}", furn, pp + new Vector3(0, 0.62f, -0.302f), 520, 300, MuseumUIBuilder.KrRegular, 30, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft,
                    "<size=24>UNTITLED</size>\n작품명 미상\n<size=22>이 자리의 전시물은 아직 도착하지 않았습니다.</size>");
                lab.margin = new Vector4(24, 20, 24, 0);
            }

            // ── main entrance (behind spawn, decorative, closed)
            var ent = new GameObject("MainEntrance").transform; ent.SetParent(room, false);
            ent.localPosition = new Vector3(0, 0, -HalfD + 0.01f);
            MuseumEnvironmentKit.WorldBox("Leaf_L", ent, new Vector3(-0.8f, 1.8f, 0.03f), new Vector3(1.58f, 3.6f, 0.06f), Env("Door"), 1f);
            MuseumEnvironmentKit.WorldBox("Leaf_R", ent, new Vector3(0.8f, 1.8f, 0.03f), new Vector3(1.58f, 3.6f, 0.06f), Env("Door"), 1f);
            MuseumEnvironmentKit.WorldBox("Frame", ent, new Vector3(0, 3.66f, 0.03f), new Vector3(3.4f, 0.12f, 0.08f), dark, CT);

            // ── four identical gates
            var gatesRoot = new GameObject("Gates").transform;
            var gates = new List<Gate>();
            int idx = 0;
            foreach (float side in new[] { -1f, 1f })
                for (int i = 0; i < GateZ.Length; i++)
                {
                    string label = (side < 0 ? "L" : "R") + (i + 1);      // L1 = left-near … R2 = right-far (seen from the entrance)
                    gates.Add(BuildGate(gatesRoot, idx++, label, side, GateZ[i]));
                }

            // ── persistent how-to placard near the entrance (stays after the survey closes)
            var guide = WorldText("HowToPlacard", room, new Vector3(-2.3f, 1.35f, -8.6f), 640, 300, MuseumUIBuilder.KrRegular, 30, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft,
                "<size=24>HOW TO VISIT</size>\n<b>이동</b>  왼쪽 스틱\n<b>회전</b>  오른쪽 스틱\n<b>입장</b>  문 앞에 서면 열립니다 → 걸어 들어가기");
            guide.lineSpacing = 10;
            guide.transform.parent.localRotation = Quaternion.Euler(0, -25f, 0);
            Placard(guide.transform.parent, 0.66f, 0.32f);
            MuseumEnvironmentKit.WorldBox("HowToStand", room, new Vector3(-2.3f, 0.55f, -8.55f), new Vector3(0.06f, 1.1f, 0.06f), M("Charcoal"), 1f, true);

            // ── ACT 1 layout — one procession axis from the entrance to the final stairs:
            //    info boards (entry) → OBJECT 001 | OBJECT 002 flanking the path, facing it → REGISTRATION SYSTEM status (axis)
            //    → unfinished exhibit (record slots) → OBJECT 003, the empty plinth right at the foot of the final stairs (the player's place, never explained)
            BuildObjects(room);

            // ── collection directory (reference: number tile · English name · Korean title · tagline), mirrors the how-to placard
            BuildCollectionBoard(room, new Vector3(2.3f, 0, -8.6f), 25f);

            // ── XR rig & systems
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab));
            var spawn = new GameObject("Spawn_Entrance").transform;
            spawn.SetPositionAndRotation(new Vector3(0, 0, -9.6f), Quaternion.identity);
            origin.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(XRUIInputModule));

            var systems = new GameObject("Systems");
            systems.AddComponent<MannequinHand>().material = MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Mannequin;   // 인공적인 손 — 처음부터 마네킹과 같은 손
            var rig = systems.AddComponent<XRRig>();
            rig.origin = origin.transform;
            rig.locomotion = XRRig.LocomotionMode.LeftStickWalk;
            rig.Resolve();
            var tone = systems.AddComponent<AudioSource>();
            tone.spatialBlend = 0f; tone.volume = 0.22f; tone.playOnAwake = false;

            var ctrl = systems.AddComponent<CentralHallController>();
            ctrl.rig = rig; ctrl.gates = gates; ctrl.defaultSpawn = spawn; ctrl.roomTone = tone;
            ctrl.truthDoor = truth.door; ctrl.truthDoorPlane = truth.plane; ctrl.truthBarriers = truth.barriers.ToArray();
            ctrl.truthLight = truth.light; ctrl.truthLightOff = M("Charcoal"); ctrl.truthLightOn = MuseumInteractionKit.LampOn(); ctrl.truthPlacard = truth.placard;
            if (MuseumNarrativeKit.Prefab("PF_DialogueSystem") == null) MuseumNarrativeKit.BuildAll();
            MuseumNarrativeKit.AddDialogueSystem();
            ctrl.exhibit = BuildUnfinishedExhibit(room, new Vector3(2.2f, 0, -1.6f));   // right of the axis, paired with the status panel on the left
            ctrl.exhibit.transform.localRotation = Quaternion.Euler(0, 22f, 0);
            MuseumNarrativeKit.AddTerminal(room, new Vector3(2.0f, 0, 1.5f), -25f);   // M.O.L. stands beside the empty OBJECT 003 plinth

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

        static TruthRefs BuildStairs(Transform room, Material concrete, Material dark)
        {
            var st = new GameObject("GrandStaircase").transform; st.SetParent(room, false);
            for (int i = 0; i < Steps; i++)
            {
                float top = (i + 1) * StepH;
                float z = StairZ0 + i * StepRun + StepRun / 2;
                MuseumEnvironmentKit.WorldBox($"Step_{i:00}", st, new Vector3(0, top / 2, z), new Vector3(StairW, top, StepRun), concrete, CT);
                foreach (float s in new[] { -1f, 1f }) // stepped solid parapets
                    MuseumEnvironmentKit.WorldBox($"Parapet_{(s < 0 ? "W" : "E")}{i:00}", st, new Vector3(s * (StairW / 2 + 0.15f), (top + 1.0f) / 2, z), new Vector3(0.3f, top + 1.0f, StepRun), dark, CT);
            }
            float landY = Steps * StepH;
            float landZ0 = StairZ0 + Steps * StepRun;
            MuseumEnvironmentKit.WorldBox("Landing", st, new Vector3(0, landY / 2, (landZ0 + HalfD) / 2), new Vector3(StairW + 0.6f, landY, HalfD - landZ0), concrete, CT);

            // Truth Room door on the landing (locked until all four halls are visited)
            var door = new GameObject("TruthRoomDoor").transform; door.SetParent(st, false);
            door.localPosition = new Vector3(0, landY, HalfD - 0.01f);
            door.localRotation = Quaternion.Euler(0, 180, 0);
            var tl = MuseumEnvironmentKit.WorldBox("Leaf_L", door, new Vector3(-0.55f, 1.6f, 0.03f), new Vector3(1.08f, 3.2f, 0.06f), Env("Door"), 1f, true, false);
            var trr = MuseumEnvironmentKit.WorldBox("Leaf_R", door, new Vector3(0.55f, 1.6f, 0.03f), new Vector3(1.08f, 3.2f, 0.06f), Env("Door"), 1f, true, false);
            var tlight = MuseumEnvironmentKit.WorldBox("LightLine", door, new Vector3(0, 3.32f, 0.03f), new Vector3(2.2f, 0.03f, 0.03f), M("Charcoal"), 1f);
            var voidBox = MuseumEnvironmentKit.WorldBox("DoorwayVoid", door, new Vector3(0, 1.6f, 0.005f), new Vector3(2.16f, 3.2f, 0.004f), MuseumInteractionKit.Base("Black"), 1f);
            Object.DestroyImmediate(voidBox.GetComponent<Collider>());
            var tad = door.gameObject.AddComponent<AutoDoor>();
            tad.leafLeft = tl.transform; tad.leafRight = trr.transform; tad.slide = 1.06f; tad.locked = true; tad.openDistance = 2.4f; tad.closeDistance = 3.2f;
            tad.audioSource = door.gameObject.AddComponent<AudioSource>(); tad.audioSource.playOnAwake = false; tad.audioSource.spatialBlend = 1f;
            // the Truth Room door faces the atrium (rotated 180) → plane +Z must point INTO the room behind it
            var plane = new GameObject("TruthDoorPlane").transform; plane.SetParent(st, false);
            plane.localPosition = new Vector3(0, landY, HalfD - 0.01f);
            var tr = WorldText("TruthPlacard", st, new Vector3(1.55f, landY + 1.5f, HalfD - 0.02f), 500, 260, MuseumUIBuilder.KrRegular, 30, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft,
                "<size=24>05 — OBSERVATION RECORD</size>\n<b>결과 확인실</b>\n<size=24>네 가지 검증을 모두 완료한 뒤 열립니다.</size>");
            Placard(tr.transform.parent, 0.52f, 0.28f);
            var refs = new TruthRefs { door = tad, plane = plane, light = tlight.GetComponent<Renderer>(), placard = tr };

            // invisible blocker across the whole stair foot (walking is on; the Truth Room stays closed)
            var blocker = new GameObject("StairBlocker"); blocker.transform.SetParent(st, false);
            blocker.transform.localPosition = new Vector3(0, 1.5f, StairZ0 - 0.4f);
            blocker.AddComponent<BoxCollider>().size = new Vector3(StairW + 0.8f, 3f, 0.3f);
            refs.barriers.Add(blocker);

            // velvet rope at the foot of the stairs (classic museum barrier)
            var ropeMat = HallMaterial("M_CH_Velvet", new Color(0.43f, 0.12f, 0.14f), 0.35f, 0f);
            var rope = new GameObject("Stanchions").transform; rope.SetParent(st, false);
            refs.barriers.Add(rope.gameObject);
            float rz = StairZ0 - 0.6f;
            float[] xs = { -2.6f, -0.9f, 0.9f, 2.6f };
            foreach (var x in xs)
            {
                Prim(PrimitiveType.Cylinder, "Post", rope, new Vector3(x, 0.47f, rz), new Vector3(0.06f, 0.47f, 0.06f), M("Charcoal"));
                Prim(PrimitiveType.Cylinder, "Base", rope, new Vector3(x, 0.015f, rz), new Vector3(0.3f, 0.015f, 0.3f), M("Charcoal"));
                Prim(PrimitiveType.Sphere, "Cap", rope, new Vector3(x, 0.96f, rz), Vector3.one * 0.08f, M("Charcoal"));
            }
            for (int i = 0; i < xs.Length - 1; i++)
            {
                float mid = (xs[i] + xs[i + 1]) / 2, len = xs[i + 1] - xs[i];
                var r = Prim(PrimitiveType.Cylinder, "Rope", rope, new Vector3(mid, 0.82f, rz), new Vector3(0.035f, len / 2, 0.035f), null);
                r.GetComponent<Renderer>().sharedMaterial = ropeMat;
                r.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            return refs;
        }

        class TruthRefs { public AutoDoor door; public Transform plane; public Renderer light; public TMP_Text placard; public List<GameObject> barriers = new List<GameObject>(); }

        /// <summary>미완성 전시대: 받침대 + 유리 케이스 느낌의 얇은 프레임 + 슬롯 4개(번호·전시 색 테두리·표시등) + 상태 표시.</summary>
        static UnfinishedExhibit BuildUnfinishedExhibit(Transform room, Vector3 pos)
        {
            var root = new GameObject("UnfinishedExhibit").transform; root.SetParent(room, false); root.localPosition = pos;
            var ex = root.gameObject.AddComponent<UnfinishedExhibit>();
            var ivory = MuseumInteractionKit.Base("Ivory"); var charcoal = MuseumInteractionKit.Base("Charcoal"); var gray = MuseumInteractionKit.Base("LightGray");
            MuseumEnvironmentKit.WorldBox("Plinth", root, new Vector3(0, 0.5f, 0), new Vector3(1.4f, 1.0f, 0.8f), ivory, 1f, true);
            MuseumEnvironmentKit.WorldBox("Top", root, new Vector3(0, 1.015f, 0), new Vector3(1.46f, 0.03f, 0.86f), charcoal, 1f, true);
            var core = MuseumEnvironmentKit.WorldBox("Core", root, new Vector3(0, 1.032f, 0.28f), new Vector3(1.2f, 0.004f, 0.06f), charcoal, 1f);
            ex.coreGlow = core.GetComponent<Renderer>(); ex.coreIdle = charcoal; ex.coreActive = MuseumInteractionKit.LampOn();
            foreach (var (p, sz) in new[] { (new Vector3(-0.72f, 1.45f, -0.42f), new Vector3(0.012f, 0.86f, 0.012f)), (new Vector3(0.72f, 1.45f, -0.42f), new Vector3(0.012f, 0.86f, 0.012f)), (new Vector3(-0.72f, 1.45f, 0.42f), new Vector3(0.012f, 0.86f, 0.012f)), (new Vector3(0.72f, 1.45f, 0.42f), new Vector3(0.012f, 0.86f, 0.012f)), (new Vector3(0, 1.88f, -0.42f), new Vector3(1.45f, 0.012f, 0.012f)), (new Vector3(0, 1.88f, 0.42f), new Vector3(1.45f, 0.012f, 0.012f)), (new Vector3(-0.72f, 1.88f, 0), new Vector3(0.012f, 0.012f, 0.85f)), (new Vector3(0.72f, 1.88f, 0), new Vector3(0.012f, 0.012f, 0.85f)) })
            { var f = MuseumEnvironmentKit.WorldBox("CaseFrame", root, p, sz, charcoal, 1f); Object.DestroyImmediate(f.GetComponent<Collider>()); }
            for (int i = 0; i < 4; i++)
            {
                var info = MuseumExhibitions.All[i];
                float x = -0.48f + i * 0.32f;
                var rim = MuseumEnvironmentKit.WorldBox("SlotRim" + info.number, root, new Vector3(x, 1.034f, -0.04f), new Vector3(0.22f, 0.006f, 0.15f), MuseumInteractionKit.Exhibition(info.exhibition), 1f);
                Object.DestroyImmediate(rim.GetComponent<Collider>());
                var well = MuseumEnvironmentKit.WorldBox("SlotWell" + info.number, root, new Vector3(x, 1.036f, -0.04f), new Vector3(0.18f, 0.006f, 0.11f), gray, 1f);
                Object.DestroyImmediate(well.GetComponent<Collider>());
                var slot = new GameObject("Slot" + info.number).transform; slot.SetParent(root, false); slot.localPosition = new Vector3(x, 1.067f, -0.04f);
                ex.slots[i] = slot;
                var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere); lamp.name = "Lamp" + info.number; Object.DestroyImmediate(lamp.GetComponent<Collider>());
                lamp.transform.SetParent(root, false); lamp.transform.localPosition = new Vector3(x, 1.04f, 0.12f); lamp.transform.localScale = Vector3.one * 0.025f;
                lamp.GetComponent<Renderer>().sharedMaterial = charcoal; ex.slotLamps[i] = lamp.GetComponent<Renderer>();
                var n = WorldText("SlotNo" + info.number, root, new Vector3(x, 1.036f, -0.17f), 200, 60, MuseumUIBuilder.Numeric, 40, MuseumPalette.Ivory, TextAlignmentOptions.Center, $"{info.Number} {info.titleEn}");
                n.transform.parent.localRotation = Quaternion.Euler(90f, 0, 0); n.fontSize = 20;
            }
            ex.lampOff = charcoal; ex.lampOn = MuseumInteractionKit.LampOn();
            ex.modulePrefab = MuseumNarrativeKit.Prefab("PF_RecordModule").GetComponent<RecordModule>();
            var label = WorldText("Status", root, new Vector3(0, 0.62f, -0.402f), 1300, 760, MuseumUIBuilder.EnBold, 56, MuseumPalette.Black, TextAlignmentOptions.TopLeft, "");
            label.margin = new Vector4(40, 30, 40, 0); label.textWrappingMode = TextWrappingModes.Normal;
            ex.title = label;
            var c = WorldText("Collected", root, new Vector3(0, 0.36f, -0.402f), 1300, 200, MuseumUIBuilder.Numeric, 40, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "");
            c.margin = new Vector4(40, 0, 40, 0); ex.collected = c;
            var f2 = WorldText("Final", root, new Vector3(0, 0.15f, -0.402f), 1300, 80, MuseumUIBuilder.Numeric, 40, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "");
            f2.margin = new Vector4(40, 0, 40, 0); ex.finalState = f2;
            ex.source = root.gameObject.AddComponent<AudioSource>(); ex.source.playOnAwake = false; ex.source.spatialBlend = 1f;
            ex.registerClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Museum/Halls/01_Weight/Audio/sfx_scan.wav");
            return ex;
        }

        static Gate BuildGate(Transform parent, int index, string label, float side, float z)
        {
            // Gate root sits in the wall opening; its +Z points INTO the vestibule (away from the atrium).
            var root = new GameObject($"Gate_{label}").transform;
            root.SetParent(parent, false);
            root.position = new Vector3(side * HalfW, 0, z);
            root.rotation = Quaternion.Euler(0, side < 0 ? -90f : 90f, 0);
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
            gate.hallMaterials = new[] { M("Weight"), M("Body"), M("Ability"), M("DoNothing") };
            gate.lineMaterials = new[] { LineMat("Weight", MuseumPalette.Weight), LineMat("Body", MuseumPalette.Body), LineMat("Ability", MuseumPalette.Ability), LineMat("DoNothing", MuseumPalette.DoNothing) };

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
            float d0 = WallT / 2, d1 = d0 + VestDepth, vw = DoorW + 0.4f, vh = DoorH + 0.2f;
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
            ret.localPosition = new Vector3(0, 0, -2.2f);
            ret.localRotation = Quaternion.Euler(0, 180, 0);
            gate.returnSpawn = ret;
            return gate;
        }

        /// <summary>"THE MUSEUM OF LIES / COLLECTION" board: 01–04 rows with a hall-colour number tile, English name, Korean title and tagline.</summary>
        static void BuildCollectionBoard(Transform room, Vector3 pos, float yaw)
        {
            const float W = 1000, RowH = 210, Top = 100, P = 40, Tile = 150;
            float Hh = Top + RowH * 4 + 20;
            var root = MuseumUIBuilder.WorldCanvas("CollectionBoard", W, Hh, false);
            root.SetParent(room, false);
            root.localPosition = pos + Vector3.up * (0.55f + Hh * 0.0005f);
            root.localRotation = Quaternion.Euler(0, yaw, 0);
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Background", root, MuseumPalette.Ivory).rectTransform);
            var head = MuseumUIBuilder.Text("Header", root, MuseumUIBuilder.EnRegular, 26, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "THE MUSEUM OF LIES / COLLECTION");
            MuseumUIBuilder.TopLeft(head.rectTransform, P, 40, W - 2 * P, 40); head.textWrappingMode = TextWrappingModes.NoWrap;
            for (int i = 0; i < 4; i++)
            {
                var info = MuseumExhibitions.All[i];
                float y = Top + i * RowH;
                if (i > 0) MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule" + info.number, root, MuseumPalette.LightGray).rectTransform, P, y - 24, W - 2 * P, 2);
                var tile = MuseumUIBuilder.Img("Tile" + info.number, root, info.Color);
                MuseumUIBuilder.TopLeft(tile.rectTransform, P, y, Tile, Tile);
                var num = MuseumUIBuilder.Text("No", tile.transform, MuseumUIBuilder.EnBold, 80, MuseumPalette.Ivory, TextAlignmentOptions.Center, info.Number);
                MuseumUIBuilder.Stretch(num.rectTransform);
                float tx = P + Tile + 36, tw = W - tx - P;
                var en = MuseumUIBuilder.Text("En" + info.number, root, MuseumUIBuilder.EnRegular, 26, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, info.titleEn);
                MuseumUIBuilder.TopLeft(en.rectTransform, tx, y - 2, tw, 36);
                var kr = MuseumUIBuilder.Text("Kr" + info.number, root, MuseumUIBuilder.KrBold, 58, MuseumPalette.Black, TextAlignmentOptions.TopLeft, info.titleKr);
                MuseumUIBuilder.TopLeft(kr.rectTransform, tx, y + 36, tw, 72);
                var tg = MuseumUIBuilder.Text("Tag" + info.number, root, MuseumUIBuilder.KrRegular, 24, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, info.tagline);
                MuseumUIBuilder.TopLeft(tg.rectTransform, tx, y + 116, tw, 34);
                foreach (var t in new[] { en, kr, tg }) t.textWrappingMode = TextWrappingModes.NoWrap;
            }
            // thin board + stand behind the canvas
            var b = MuseumEnvironmentKit.WorldBox("CollectionBoard_Back", room, Vector3.zero, new Vector3(W * 0.001f + 0.02f, Hh * 0.001f + 0.02f, 0.02f), M("Ivory"), 1f);
            b.transform.localPosition = root.localPosition + root.localRotation * new Vector3(0, 0, 0.012f); b.transform.localRotation = root.localRotation;
            Object.DestroyImmediate(b.GetComponent<Collider>());
            MuseumEnvironmentKit.WorldBox("CollectionStand", room, pos + root.localRotation * new Vector3(0, 0, 0.05f) + Vector3.up * 0.3f, new Vector3(0.06f, 0.6f, 0.06f), M("Charcoal"), 1f, true);
        }

        // ───────────────────────── ACT 1 / ACT 3 objects ─────────────────────────

        public static Material Mannequin => HallMaterial("Mannequin", MuseumPalette.CeilingPanel, 0.62f, 0f);

        public static Transform Figure(Transform parent, bool seated) => FigureModel(parent, seated).Head;

        /// <summary>
        /// 중앙 홀 마네킹의 단계별 자세 (완료한 검증 수 0–4). 각 단계는 미리 만든 별도 자세이고, 홀에 들어올 때 하나만 켜진다 —
        /// 플레이어 앞에서 움직이는 모습은 절대 보이지 않는다. yaw/pitch: 머리(도), arms: 0 차렷 · 1 오른팔 앞으로 · 2 두 손을 앞에 들고 내려다봄 · 3 왼팔 위로.
        /// </summary>
        static GameObject PoseVariant(Transform parent, int n, bool seated, float headYaw, float headPitch, int arms, Vector3 offset = default, float bodyYaw = 0f)
        {
            var v = new GameObject("Pose_" + n).transform; v.SetParent(parent, false);
            v.localPosition = offset; v.localRotation = Quaternion.Euler(0, bodyYaw, 0);
            var m = FigureModel(v, seated);
            var fig = v.GetChild(0);
            Vector3 fwd = -fig.forward, up = Vector3.up, right = Vector3.Cross(up, fwd);
            if (arms == 1)
            {
                MannequinModel.Aim(m.Arm[1], m.Forearm[1], fwd * 0.75f - up * 0.55f + right * 0.1f);
                MannequinModel.Aim(m.Forearm[1], m.Hand[1], fwd * 0.8f + up * 0.35f - right * 0.1f);
            }
            if (arms == 2)
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? -1f : 1f;   // 0 = 왼팔 (마네킹의 왼쪽 = -right)
                    MannequinModel.Aim(m.Arm[i], m.Forearm[i], fwd * 0.35f - up * 0.9f + right * s * 0.12f);
                    MannequinModel.Aim(m.Forearm[i], m.Hand[i], fwd * 0.75f + up * 0.55f - right * s * 0.35f);
                }
            if (arms == 3)
            {
                MannequinModel.Aim(m.Arm[0], m.Forearm[0], up * 0.95f - right * 0.3f);
                MannequinModel.Aim(m.Forearm[0], m.Hand[0], up);
            }
            m.Head.rotation = Quaternion.AngleAxis(headYaw, up) * Quaternion.AngleAxis(headPitch, right) * m.Head.rotation;
            v.gameObject.SetActive(n == 0);
            return v.gameObject;
        }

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

        static (Transform root, TMP_Text label) ObjectLabel(Transform parent, string name, Vector3 pos, string text)
        {
            MuseumEnvironmentKit.WorldBox(name + "_Stand", parent, pos + new Vector3(0, 0.45f, 0.02f), new Vector3(0.05f, 0.9f, 0.05f), M("Charcoal"), 1f, true);
            var t = WorldText(name, parent, pos + new Vector3(0, 0.98f, 0), 460, 170, MuseumUIBuilder.KrRegular, 34, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, text);
            t.transform.parent.localRotation = Quaternion.Euler(28f, 0, 0);
            Placard(t.transform.parent, 0.48f, 0.19f);
            t.margin = new Vector4(26, 22, 20, 0);
            return (t.transform.parent, t);
        }

        static void BuildObjects(Transform room)
        {
            var root = new GameObject("HumanObjects").transform; root.SetParent(room, false);
            var objs = root.gameObject.AddComponent<CentralHallObjects>();
            var ivory = M("Ivory");

            // OBJECT 001 — standing figure on a round plinth, left of the axis, facing the path
            var o1 = new GameObject("OBJECT_001").transform; o1.SetParent(root, false); o1.localPosition = new Vector3(-3.1f, 0, -5.6f); o1.localRotation = Quaternion.Euler(0, -90f, 0);
            Prim(PrimitiveType.Cylinder, "Plinth", o1, new Vector3(0, 0.09f, 0), new Vector3(1.2f, 0.09f, 1.2f), ivory);
            var f1 = new GameObject("Stand").transform; f1.SetParent(o1, false); f1.localPosition = new Vector3(0, 0.18f, 0);
            // 0 차렷 → 1 고개가 조금 돌아감 → 2 더 돌아가고 숙임 → 3 오른팔을 앞으로 → 4 두 손을 앞에 들고 내려다봄
            objs.poses001 = new[] {
                PoseVariant(f1, 0, false, 0f, 0f, 0), PoseVariant(f1, 1, false, 14f, 0f, 0), PoseVariant(f1, 2, false, 28f, 7f, 0),
                PoseVariant(f1, 3, false, 28f, 4f, 1), PoseVariant(f1, 4, false, 6f, 28f, 2) };
            ObjectLabel(o1, "Label", new Vector3(0, 0, -1.0f), "<b>A-0117</b>\n<size=80%>REGISTRATION COMPLETE</size>");

            // OBJECT 002 — seated figure, right of the axis, facing the path
            var o2 = new GameObject("OBJECT_002").transform; o2.SetParent(root, false); o2.localPosition = new Vector3(3.1f, 0, -5.6f); o2.localRotation = Quaternion.Euler(0, 90f, 0);
            MuseumEnvironmentKit.WorldBox("Plinth", o2, new Vector3(0, 0.06f, 0), new Vector3(1.3f, 0.12f, 1.3f), ivory, 1f, true);
            var chair = new GameObject("Chair").transform; chair.SetParent(o2, false); chair.localPosition = new Vector3(0, 0.12f, 0.08f);
            var dark = M("Charcoal");
            MuseumEnvironmentKit.WorldBox("Seat", chair, new Vector3(0, 0.44f, 0), new Vector3(0.46f, 0.04f, 0.44f), dark, 1f, true);
            MuseumEnvironmentKit.WorldBox("Back", chair, new Vector3(0, 0.72f, 0.21f), new Vector3(0.46f, 0.44f, 0.03f), dark, 1f, true);
            foreach (var lp in new[] { new Vector3(-0.2f, 0.21f, -0.19f), new Vector3(0.2f, 0.21f, -0.19f), new Vector3(-0.2f, 0.21f, 0.19f), new Vector3(0.2f, 0.21f, 0.19f) })
                MuseumEnvironmentKit.WorldBox("Leg", chair, lp, new Vector3(0.03f, 0.42f, 0.03f), dark, 1f, true);
            var f2 = new GameObject("Sit").transform; f2.SetParent(o2, false); f2.localPosition = new Vector3(0, 0.12f, 0.02f);
            // 0 앉음 → 1 앉은 채 고개를 돌림 → 2 의자 옆에 서 있음 → 3 서서 왼팔을 들어 올림 → 4 몸을 통로 쪽으로 돌리고 왼팔을 든 채 고개를 돌림
            var beside = new Vector3(0.45f, 0f, -0.22f);
            objs.poses002 = new[] {
                PoseVariant(f2, 0, true, 0f, 0f, 0), PoseVariant(f2, 1, true, -18f, 3f, 0), PoseVariant(f2, 2, false, 0f, 0f, 0, beside),
                PoseVariant(f2, 3, false, -12f, 0f, 3, beside), PoseVariant(f2, 4, false, -30f, 5f, 3, beside, 35f) };
            objs.heads = new Transform[0];
            ObjectLabel(o2, "Label", new Vector3(0, 0, -1.05f), "<b>A-0118</b>\n<size=80%>REGISTRATION COMPLETE</size>");

            // OBJECT 003 — the same plinth, empty, on the axis at the foot of the final stairs. "등록 대기"
            var o3 = new GameObject("OBJECT_003").transform; o3.SetParent(root, false); o3.localPosition = new Vector3(0, 0, 1.95f);
            MuseumEnvironmentKit.WorldBox("Plinth", o3, new Vector3(0, 0.09f, 0), new Vector3(1.2f, 0.18f, 1.2f), ivory, 1f, true);
            ObjectLabel(o3, "Label", new Vector3(0.95f, 0, -0.45f), "<b>RESERVED</b>\n<size=80%>등록 대기</size>");

            BuildStatusPanel(objs, root, new Vector3(-2.2f, 0, -1.6f));   // beside the axis, turned toward it — keeps the view to OBJECT 003 and the stairs open
        }

        /// <summary>ACT 3 "M.O.L. / REGISTRATION SYSTEM" — dark status panel on a stand (small status info, not emphasised).</summary>
        static void BuildStatusPanel(CentralHallObjects objs, Transform parent, Vector3 pos)
        {
            const float W = 900, Hh = 640, P = 40;
            var c = MuseumUIBuilder.WorldCanvas("RegistrationSystem", W, Hh, false);
            c.SetParent(parent, false); c.localPosition = pos + Vector3.up * 1.45f; c.localRotation = Quaternion.Euler(8f, -22f, 0);
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Background", c, MuseumPalette.Charcoal).rectTransform);
            var faint = Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.62f);
            var line = Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.25f);
            TMP_Text T(string n, TMP_FontAsset f, float sz, Color col, float x, float y, float w, float h, string t = "", TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
            { var tx = MuseumUIBuilder.Text(n, c, f, sz, col, al, t); MuseumUIBuilder.TopLeft(tx.rectTransform, x, y, w, h); tx.textWrappingMode = TextWrappingModes.NoWrap; return tx; }
            T("Header", MuseumUIBuilder.EnRegular, 26, faint, P, 34, 600, 36, "M.O.L. / REGISTRATION SYSTEM");
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Dot", c, MuseumPalette.Ivory).rectTransform, W - P - 14, 42, 14, 14);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule", c, line).rectTransform, P, 90, W - 2 * P, 2);
            T("StatusLabel", MuseumUIBuilder.EnRegular, 24, faint, P, 118, 400, 34, "CURRENT STATUS");
            objs.statusEn = T("StatusEn", MuseumUIBuilder.EnBold, 84, MuseumPalette.Ivory, P, 156, W - 2 * P, 110, "APPLICANT");
            objs.statusKr = T("StatusKr", MuseumUIBuilder.KrRegular, 30, MuseumPalette.Ivory, P, 270, 400, 42, "지원자님");
            T("RecordsLabel", MuseumUIBuilder.EnRegular, 24, faint, P, 340, 500, 34, "COLLECTED RECORDS");
            objs.count = T("Count", MuseumUIBuilder.EnBold, 52, MuseumPalette.Ivory, W - P - 300, 322, 300, 64, "0 / 4", TextAlignmentOptions.TopRight);
            float sw = (W - 2 * P - 3 * 8) / 4f;
            for (int i = 0; i < 4; i++) { var seg = MuseumUIBuilder.Img("Segment" + i, c, line); MuseumUIBuilder.TopLeft(seg.rectTransform, P + i * (sw + 8), 398, sw, 10); objs.segments[i] = seg; }
            objs.note = T("Note", MuseumUIBuilder.KrRegular, 26, faint, P, 426, W - 2 * P, 38, "검증 기록 대기 중");
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule2", c, line).rectTransform, P, 500, W - 2 * P, 2);
            objs.voice = T("Voice", MuseumUIBuilder.KrRegular, 28, MuseumPalette.Ivory, P, 534, W - 2 * P, 44, "ılıl  원하시는 검증실부터 진행해 주십시오.");
            var back = MuseumEnvironmentKit.WorldBox("RegistrationSystem_Back", parent, Vector3.zero, new Vector3(0.92f, 0.66f, 0.03f), M("Charcoal"), 1f);
            back.transform.localPosition = c.localPosition + c.localRotation * new Vector3(0, 0, 0.018f); back.transform.localRotation = c.localRotation;
            Object.DestroyImmediate(back.GetComponent<Collider>());
            MuseumEnvironmentKit.WorldBox("RegistrationSystem_Stand", parent, pos + new Vector3(0, 0.56f, 0.05f), new Vector3(0.06f, 1.12f, 0.06f), M("Charcoal"), 1f, true);
        }

        static EntrySurvey BuildEntrySurvey(Vector3 pos)
        {
            const float W = 1200, Hh = 720, P = 64;
            var root = MuseumUIBuilder.WorldCanvas("EntrySurvey", W, Hh, true);
            root.position = pos;
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Background", root, MuseumPalette.Ivory).rectTransform);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("AccentBar", root, MuseumPalette.Charcoal).rectTransform, 0, 0, 12, Hh);
            var eb = MuseumUIBuilder.Text("Eyebrow", root, MuseumUIBuilder.EnBold, 28, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "ENTRANCE — 입장 질문");
            eb.characterSpacing = 4;
            MuseumUIBuilder.TopLeft(eb.rectTransform, P, 56, W - 2 * P, 40);
            var q = MuseumUIBuilder.Text("Question", root, MuseumUIBuilder.KrBold, 50, MuseumPalette.Black, TextAlignmentOptions.TopLeft,
                "당신은 자신의 감각과 행동을 얼마나 정확하게 알고 있다고 생각합니까?");
            q.lineSpacing = 8;
            MuseumUIBuilder.TopLeft(q.rectTransform, P, 104, W - 2 * P, 140);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Divider", root, MuseumPalette.LightGray).rectTransform, P, 262, W - 2 * P, 2);

            var survey = root.gameObject.AddComponent<EntrySurvey>();
            float bw = 120, gap = 16, total = 7 * bw + 6 * gap, x0 = (W - total) / 2;
            for (int i = 0; i < 7; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_Button_Secondary.prefab"), root);
                go.name = $"Scale_{i + 1}";
                var mb = go.GetComponent<MuseumButton>();
                mb.icon = ""; mb.SetText((i + 1).ToString());
                mb.label.font = MuseumUIBuilder.Numeric;
                MuseumUIBuilder.TopLeft((RectTransform)go.transform, x0 + i * (bw + gap), 300, bw, 96);
                survey.scaleButtons.Add(mb);
            }
            var lo = MuseumUIBuilder.Text("LabelLow", root, MuseumUIBuilder.KrRegular, MuseumTypeScale.Caption, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "전혀 모른다");
            MuseumUIBuilder.TopLeft(lo.rectTransform, x0, 408, 300, 40);
            var hi = MuseumUIBuilder.Text("LabelHigh", root, MuseumUIBuilder.KrRegular, MuseumTypeScale.Caption, MuseumPalette.Charcoal, TextAlignmentOptions.TopRight, "매우 정확히 안다");
            MuseumUIBuilder.TopLeft(hi.rectTransform, x0 + total - 300, 408, 300, 40);

            var ok = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_Button_Primary.prefab"), root);
            ok.name = "ConfirmButton";
            var okb = ok.GetComponent<MuseumButton>();
            okb.icon = "→"; okb.SetText("입장하기");
            var ort = (RectTransform)ok.transform;
            ort.anchorMin = ort.anchorMax = Vector2.zero; ort.pivot = Vector2.zero; ort.anchoredPosition = new Vector2(P, 56);
            survey.confirmButton = okb;

            var how = MuseumUIBuilder.Text("HowTo", root, MuseumUIBuilder.KrRegular, MuseumTypeScale.Caption, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft,
                "<b>이동</b> 왼쪽 스틱   ·   <b>회전</b> 오른쪽 스틱\n<b>입장</b> 문 앞 표시에 서면 문이 열리고, 안으로 걸어 들어가면 전시가 시작됩니다.");
            how.lineSpacing = 12;
            MuseumUIBuilder.TopLeft(how.rectTransform, P, 470, W - 2 * P, 90);
            return survey;
        }

        // ───────────────────────── helpers ─────────────────────────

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
