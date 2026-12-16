using System.Collections.Generic;
using MuseumOfLies.CentralHall;
using MuseumOfLies.Common;
using MuseumOfLies.EditorTools;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MuseumOfLies.Entrance.EditorTools
{
    /// <summary>
    /// Menu: Museum ▸ Build Scene ▸ 00 Entrance — 박물관 입구 (마스터 §11–14). 앱 시작 씬(빌드 0번).
    /// 노출 콘크리트 갤러리: 로고 벽, 안내 데스크 + M.O.L. 단말기, 관람객 등록 패널, 조작·안전 안내판, 미완성 전시 암시 좌대, 중앙홀로 가는 자동문.
    /// Player spawns at origin facing +Z.
    /// </summary>
    public static class EntranceSceneBuilder
    {
        const string Dir = "Assets/_Museum/Halls/00_Entrance/";
        const string ScenePath = Dir + "Entrance.unity";
        const string XROriginPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const float W = 7f, H = 4.2f, FrontZ = 2.0f, BackZ = -2.4f;   // PROLOGUE: a small registration room — you wake up facing the panel

        [MenuItem("Museum/Build Scene/00 Entrance")]
        public static void Build()
        {
            if (MuseumNarrativeKit.Prefab("PF_DialogueSystem") == null) MuseumNarrativeKit.BuildAll();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MuseumEnvironmentKit.ApplyGalleryLighting();
            var concrete = MuseumEnvironmentKit.Mat("GalleryWall"); float ct = MuseumEnvironmentKit.ConcreteTile;
            var ivory = MuseumInteractionKit.Base("Ivory"); var charcoal = MuseumInteractionKit.Base("Charcoal"); var black = MuseumInteractionKit.Base("Black"); var gray = MuseumInteractionKit.Base("LightGray");

            var room = new GameObject("Room").transform;
            float depth = FrontZ - BackZ, cz = (FrontZ + BackZ) / 2f;
            MuseumEnvironmentKit.WorldBox("Floor", room, new Vector3(0, -0.05f, cz), new Vector3(W, 0.1f, depth), MuseumEnvironmentKit.Mat("GalleryFloor"), MuseumEnvironmentKit.FloorTile);
            MuseumEnvironmentKit.WorldBox("Ceiling", room, new Vector3(0, H + 0.05f, cz), new Vector3(W, 0.1f, depth), MuseumEnvironmentKit.Mat("GalleryCeiling"), MuseumEnvironmentKit.CeilingTile);
            MuseumEnvironmentKit.LinearCeiling(room,W,depth,H,cz);
            MuseumEnvironmentKit.WorldBox("Wall_Front", room, new Vector3(0, H / 2, FrontZ + 0.1f), new Vector3(W + 0.4f, H, 0.2f), concrete, ct);
            MuseumEnvironmentKit.WorldBox("Wall_Back", room, new Vector3(0, H / 2, BackZ - 0.1f), new Vector3(W + 0.4f, H, 0.2f), concrete, ct);
            MuseumEnvironmentKit.WorldBox("Wall_Left", room, new Vector3(-W / 2 - 0.1f, H / 2, cz), new Vector3(0.2f, H, depth), concrete, ct);
            // right wall with an opening for the automatic door to the central hall (z 1.6–3.8)
            float doorZ = -0.1f, dw = 2.2f, dh = 3.2f;
            MuseumEnvironmentKit.WorldBox("Wall_Right_A", room, new Vector3(W / 2 + 0.1f, H / 2, (BackZ + doorZ - dw / 2 - 0.1f) / 2), new Vector3(0.2f, H, doorZ - dw / 2 - 0.1f - BackZ), concrete, ct);
            MuseumEnvironmentKit.WorldBox("Wall_Right_B", room, new Vector3(W / 2 + 0.1f, H / 2, (doorZ + dw / 2 + 0.1f + FrontZ) / 2), new Vector3(0.2f, H, FrontZ - doorZ - dw / 2 - 0.1f), concrete, ct);
            MuseumEnvironmentKit.WorldBox("Wall_Right_Top", room, new Vector3(W / 2 + 0.1f, (dh + 0.1f + H) / 2, doorZ), new Vector3(0.2f, H - dh - 0.1f, dw + 0.2f), concrete, ct);
            var corridor = MuseumEnvironmentKit.WorldBox("Corridor", room, new Vector3(W / 2 + 1.6f, -0.05f, doorZ), new Vector3(3f, 0.1f, dw + 0.4f), MuseumEnvironmentKit.Mat("CorridorFloor"), 1f);
            MuseumEnvironmentKit.WorldBox("CorridorEnd", room, new Vector3(W / 2 + 3.1f, H / 2, doorZ), new Vector3(0.2f, H, dw + 0.6f), MuseumEnvironmentKit.Mat("CorridorWall"), 1f);

            // logo wall
            // 타이틀 — 처음에는 보이지 않고, 중앙 홀 문이 열릴 때 나타난다 (통합 기획 05 SCENE 08)
            var titles = new List<TMP_Text>();
            var logo = Text(room, "Logo", new Vector3(0, 3.35f, FrontZ - 0.01f), 6000, 260, MuseumUIBuilder.EnBold, 200, MuseumPalette.Black, TextAlignmentOptions.Center, "THE MUSEUM OF LIES"); logo.characterSpacing = 10; titles.Add(logo);
            titles.Add(Text(room, "LogoKr", new Vector3(0, 2.9f, FrontZ - 0.01f), 4000, 140, MuseumUIBuilder.KrBold, 110, MuseumPalette.Black, TextAlignmentOptions.Center, "거짓말하는 박물관"));
            titles.Add(Text(room, "Slogan", new Vector3(0, 2.55f, FrontZ - 0.01f), 4000, 100, MuseumUIBuilder.KrRegular, 64, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "당신은 당신을 얼마나 믿습니까?"));
            var bars = new List<Renderer>(); int ci = 0;
            foreach (var e in MuseumExhibitions.All)
                bars.Add(NoCol(MuseumEnvironmentKit.WorldBox("ColorBar_" + e.id, room, new Vector3(-0.9f + ci++ * 0.6f, 2.3f, FrontZ - 0.02f), new Vector3(0.5f, 0.05f, 0.02f), MuseumInteractionKit.Exhibition(e.exhibition), 1f)).GetComponent<Renderer>());

            // PROLOGUE layout (서사 기획 05): no lobby desk. The registration panel is mounted on the wall right in front of where you wake up,
            // lit by one lamp above it; the M.O.L. terminal stands beside it. The exit to the central hall is on the right, locked until registration.
            var desk = new GameObject("RegistrationWall").transform; desk.SetParent(room, false); desk.localPosition = new Vector3(0, 0, FrontZ - 0.03f);
            NoCol(MuseumEnvironmentKit.WorldBox("PanelBack", desk, new Vector3(0, 1.55f, 0.005f), new Vector3(1.32f, 0.84f, 0.02f), charcoal, 1f));
            NoCol(MuseumEnvironmentKit.WorldBox("LampHousing", desk, new Vector3(0, 2.12f, -0.09f), new Vector3(1.36f, 0.05f, 0.18f), charcoal, 1f));
            NoCol(MuseumEnvironmentKit.WorldBox("Lamp", desk, new Vector3(0, 2.093f, -0.09f), new Vector3(1.28f, 0.012f, 0.12f), MuseumEnvironmentKit.Mat("LightStrip"), 1f));
            MuseumNarrativeKit.AddTerminal(room, new Vector3(1.45f, 0, 1.35f), -25f);

            // 정면 안내 화면 (HUMAN ARCHIVE PROJECT · 세 가지 검증 · 등록 번호) + 사전 자기 평가 선택지 — 같은 벽면
            var boardUi = EntranceBoardBuilder.Build(room, new Vector3(0, 1.55f, FrontZ - 0.045f));
            var selfEval = MuseumUIBuilder.BuildChoicePanel(room, new Vector3(0, 1.5f, FrontZ - 0.06f), MuseumPalette.Charcoal);

            // controls & safety board (left of the desk)
            var board = new GameObject("ControlsBoard").transform; board.SetParent(room, false);
            board.localPosition = new Vector3(-2.35f, 0, 0.9f); board.localRotation = Quaternion.Euler(0, -48f, 0);
            MuseumEnvironmentKit.WorldBox("Stand", board, new Vector3(0, 0.6f, 0.03f), new Vector3(0.06f, 1.2f, 0.06f), charcoal, 1f, true);
            MuseumEnvironmentKit.WorldBox("Panel", board, new Vector3(0, 1.45f, 0), new Vector3(1.0f, 0.8f, 0.03f), ivory, 1f, true);
            var bt = Text(board, "Text", new Vector3(0, 1.45f, -0.02f), 940, 740, MuseumUIBuilder.KrRegular, 34, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft,
                ControlsBoardText);
            bt.textWrappingMode = TextWrappingModes.Normal; bt.margin = new Vector4(30, 24, 30, 0);

            // automatic door to the central hall (locked until registration)
            var doorRoot = new GameObject("HallDoor").transform; doorRoot.SetParent(room, false);
            doorRoot.localPosition = new Vector3(W / 2, 0, doorZ); doorRoot.localRotation = Quaternion.Euler(0, 90f, 0);   // +Z → into the corridor
            var ad = doorRoot.gameObject.AddComponent<AutoDoor>();
            var l = MuseumEnvironmentKit.WorldBox("Leaf_L", doorRoot, new Vector3(-dw / 4, dh / 2, 0.1f), new Vector3(dw / 2, dh, 0.06f), gray, 1f, true, false);
            var r = MuseumEnvironmentKit.WorldBox("Leaf_R", doorRoot, new Vector3(dw / 4, dh / 2, 0.1f), new Vector3(dw / 2, dh, 0.06f), gray, 1f, true, false);
            ad.leafLeft = l.transform; ad.leafRight = r.transform; ad.slide = dw / 2 - 0.04f; ad.openDistance = 2.4f; ad.closeDistance = 3.2f;
            ad.audioSource = doorRoot.gameObject.AddComponent<AudioSource>(); ad.audioSource.playOnAwake = false; ad.audioSource.spatialBlend = 1f;
            var light = MuseumEnvironmentKit.WorldBox("LightBar", doorRoot, new Vector3(0, dh + 0.06f, -0.12f), new Vector3(dw, 0.05f, 0.03f), charcoal, 1f);
            NoCol(light);
            Text(doorRoot, "Sign", new Vector3(0, dh + 0.35f, -0.13f), 2000, 200, MuseumUIBuilder.EnBold, 120, MuseumPalette.Black, TextAlignmentOptions.Center, "CENTRAL HALL  →").characterSpacing = 6;
            Text(doorRoot, "SignKr", new Vector3(0, dh + 0.18f, -0.13f), 2000, 120, MuseumUIBuilder.KrBold, 70, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "중앙 전시홀");

            // XR rig
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab));
            origin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(XRUIInputModule));
            var systems = new GameObject("Systems");
            // 손 = 공통 손 (XRRig → CommonXRHands, ABILITY 기준). 이전: systems.AddComponent<MannequinHand>().material = MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Mannequin;   // 인공적인 손 — 처음부터 마네킹과 같은 손
            var rig = systems.AddComponent<XRRig>();
            rig.origin = origin.transform; rig.locomotion = XRRig.LocomotionMode.LeftStickWalk; rig.Resolve();
            MuseumNarrativeKit.AddDialogueSystem();
            var tone = systems.AddComponent<AudioSource>(); tone.spatialBlend = 0f; tone.volume = 0.2f; tone.playOnAwake = false;

            var ctrl = systems.AddComponent<EntranceController>();
            ctrl.rig = rig; ctrl.desk = desk; ctrl.board = boardUi; ctrl.selfEval = selfEval;
            ctrl.titleTexts = titles.ToArray(); ctrl.titleBars = bars.ToArray();
            ctrl.hallDoor = ad; ctrl.hallDoorPlane = doorRoot; ctrl.corridorFloor = corridor.GetComponent<Collider>(); ctrl.doorLight = light.GetComponent<Renderer>();
            ctrl.systemCheck = EntranceSystemCheckBuilder.Build(null, rig);   // 시작 대기 → SYSTEM CHECK → 준비 완료 (사용자 테스트 개선)
            ctrl.lightOff = charcoal; ctrl.lightOn = MuseumInteractionKit.LampOn(); ctrl.roomTone = tone;

            // PROLOGUE 각성 (서사 기획 05): 어두운 회색 방, 정면 안내 패널 위 한 줄 조명 — THE COLD INSTITUTION Dim
            MuseumInstitutionKit.Restyle(MuseumInstitutionKit.Style.Dim);
            MuseumInstitutionKit.WallText("Logo", "LogoKr", "Slogan", "Sign", "SignKr");
            // (the wall-mounted registration panel already carries its own lamp — see RegistrationWall)
            MuseumIntegrationBuilder.AddSafety();
            EditorSceneManager.SaveScene(scene, ScenePath);
            MuseumEnvironmentKit.BakeProbe("ReflectionProbe", new Vector3(0, H / 2, cz), new Vector3(W, H, depth), Dir + "Entrance_Reflection.exr");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == ScenePath);
            list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = list.ToArray();
            Debug.Log("[Museum] Entrance built: " + ScenePath);
        }

        /// <summary>PROLOGUE 등록 설문 — 레퍼런스 "M.O.L. / REGISTRATION · 01 — 05 · 관람 전 확인 절차" 시안. 한 화면에 한 문항.</summary>
        internal const string ControlsBoardText = "<size=26><b>HOW TO VISIT</b></size>\n<b>왼쪽 스틱</b>  이동     <b>오른쪽 스틱</b>  회전\n<b>그립</b>  물체 잡기     <b>트리거</b>  UI 선택\n<b>A / X</b>  안내 넘기기\n<b>B / Y 2초</b>  체험 종료\n\n<size=26><b>SAFETY</b></size>\n<size=28>왼쪽 메뉴 버튼으로 체험을 중단할 수 있습니다.\n불편하면 언제든 종료하십시오.\n\n<b>RECORDS</b>  머리·손 위치, 버튼 입력, 응답, 소요 시간을\n이 기기에만 기록합니다. 이름·연락처는 받지 않습니다.</size>";

        static RegistrationPanel BuildRegistration(Vector3 pos)
        {
            const float Wp = 1200, Hp = 720, P = 64;
            var root = MuseumUIBuilder.WorldCanvas("RegistrationPanel", Wp, Hp, true);
            root.position = pos;
            var bg = MuseumUIBuilder.Img("Background", root, MuseumPalette.Ivory, true); MuseumUIBuilder.Stretch(bg.rectTransform);
            var rp = root.gameObject.AddComponent<RegistrationPanel>();
            TMP_Text T(string n, TMP_FontAsset f, float s, Color c, float x, float y, float w, float h, string t = "", TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
            { var tx = MuseumUIBuilder.Text(n, root, f, s, c, al, t); MuseumUIBuilder.TopLeft(tx.rectTransform, x, y, w, h); tx.textWrappingMode = TextWrappingModes.NoWrap; return tx; }
            T("Header", MuseumUIBuilder.EnRegular, 28, MuseumPalette.Charcoal, P, 44, 600, 40, "M.O.L. / REGISTRATION");
            rp.page = T("Page", MuseumUIBuilder.EnRegular, 28, MuseumPalette.Charcoal, Wp - P - 300, 44, 300, 40, "01 — 05", TextAlignmentOptions.TopRight);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule", root, MuseumPalette.Black).rectTransform, P, 100, Wp - 2 * P, 3);
            T("Title", MuseumUIBuilder.KrBold, 62, MuseumPalette.Black, P, 136, Wp - 2 * P, 84, "관람 전 확인 절차");
            rp.question = T("Question", MuseumUIBuilder.KrRegular, 40, MuseumPalette.Black, P, 250, Wp - 2 * P, 90);
            float bw = (Wp - 2 * P - 4 * 16) / 5f;
            for (int i = 0; i < 5; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_Button_Secondary.prefab"), root);
                MuseumUIBuilder.TopLeft((RectTransform)go.transform, P + i * (bw + 16), 360, bw, 100);
                var mb = go.GetComponent<MuseumButton>(); mb.icon = ""; mb.SetText((i + 1).ToString());
                rp.scale.Add(mb);
            }
            rp.low = T("Low", MuseumUIBuilder.KrRegular, 24, MuseumPalette.Charcoal, P, 474, 460, 34, "1  전혀 그렇지 않다");
            rp.high = T("High", MuseumUIBuilder.KrRegular, 24, MuseumPalette.Charcoal, Wp - P - 460, 474, 460, 34, "5  매우 그렇다", TextAlignmentOptions.TopRight);
            float hw = (Wp - 2 * P - 24) / 2f;
            foreach (var (label, i) in new[] { ("예", 0), ("아니오", 1) })
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_Button_Secondary.prefab"), root);
                MuseumUIBuilder.TopLeft((RectTransform)go.transform, P + i * (hw + 24), 370, hw, 110);
                var mb = go.GetComponent<MuseumButton>(); mb.icon = ""; mb.SetText(label);
                rp.binary.Add(mb); go.SetActive(false);
            }
            var c = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_Button_Primary.prefab"), root);
            MuseumUIBuilder.TopLeft((RectTransform)c.transform, Wp - P - 300, Hp - P - 90, 300, 90);
            rp.next = c.GetComponent<MuseumButton>(); rp.next.SetText("다음", "→");
            T("Footer", MuseumUIBuilder.EnRegular, 22, MuseumPalette.Charcoal, P, Hp - P - 60, 600, 34, "REGISTRATION INTERFACE");
            return rp;
        }

        static TextMeshProUGUI Text(Transform parent, string name, Vector3 pos, float w, float h, TMP_FontAsset font, float size, Color c, TextAlignmentOptions al, string text)
        {
            var rt = MuseumUIBuilder.WorldCanvas(name, w, h, false);
            rt.SetParent(parent, false); rt.localPosition = pos; rt.localRotation = Quaternion.identity;
            var t = MuseumUIBuilder.Text("Text", rt, font, size, c, al, text);
            MuseumUIBuilder.Stretch(t.rectTransform);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        static GameObject NoCol(GameObject g) { var c = g.GetComponent<Collider>(); if (c) Object.DestroyImmediate(c); return g; }
    }
}
