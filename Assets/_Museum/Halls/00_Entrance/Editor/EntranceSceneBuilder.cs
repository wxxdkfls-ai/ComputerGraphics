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
        const float W = 10f, H = 4.2f, FrontZ = 6f, BackZ = -3f;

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
            float doorZ = 2.7f, dw = 2.2f, dh = 3.2f;
            MuseumEnvironmentKit.WorldBox("Wall_Right_A", room, new Vector3(W / 2 + 0.1f, H / 2, (BackZ + doorZ - dw / 2 - 0.1f) / 2), new Vector3(0.2f, H, doorZ - dw / 2 - 0.1f - BackZ), concrete, ct);
            MuseumEnvironmentKit.WorldBox("Wall_Right_B", room, new Vector3(W / 2 + 0.1f, H / 2, (doorZ + dw / 2 + 0.1f + FrontZ) / 2), new Vector3(0.2f, H, FrontZ - doorZ - dw / 2 - 0.1f), concrete, ct);
            MuseumEnvironmentKit.WorldBox("Wall_Right_Top", room, new Vector3(W / 2 + 0.1f, (dh + 0.1f + H) / 2, doorZ), new Vector3(0.2f, H - dh - 0.1f, dw + 0.2f), concrete, ct);
            MuseumEnvironmentKit.WorldBox("Corridor", room, new Vector3(W / 2 + 1.6f, -0.05f, doorZ), new Vector3(3f, 0.1f, dw + 0.4f), MuseumEnvironmentKit.Mat("CorridorFloor"), 1f);
            MuseumEnvironmentKit.WorldBox("CorridorEnd", room, new Vector3(W / 2 + 3.1f, H / 2, doorZ), new Vector3(0.2f, H, dw + 0.6f), MuseumEnvironmentKit.Mat("CorridorWall"), 1f);

            // logo wall
            Text(room, "Logo", new Vector3(0, 3.35f, FrontZ - 0.01f), 6000, 260, MuseumUIBuilder.EnBold, 220, MuseumPalette.Black, TextAlignmentOptions.Center, "THE MUSEUM OF LIES").characterSpacing = 10;
            Text(room, "LogoKr", new Vector3(0, 2.9f, FrontZ - 0.01f), 4000, 140, MuseumUIBuilder.KrBold, 110, MuseumPalette.Black, TextAlignmentOptions.Center, "거짓말하는 박물관");
            Text(room, "Slogan", new Vector3(0, 2.55f, FrontZ - 0.01f), 4000, 100, MuseumUIBuilder.KrRegular, 64, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "당신은 당신을 얼마나 믿습니까?");
            int ci = 0;
            foreach (var e in MuseumExhibitions.All)
                NoCol(MuseumEnvironmentKit.WorldBox("ColorBar_" + e.id, room, new Vector3(-0.9f + ci++ * 0.6f, 2.3f, FrontZ - 0.02f), new Vector3(0.5f, 0.05f, 0.02f), MuseumInteractionKit.Exhibition(e.exhibition), 1f));

            // information desk + M.O.L. terminal + start button
            var desk = new GameObject("InfoDesk").transform; desk.SetParent(room, false); desk.localPosition = new Vector3(0, 0, 2.4f);
            MuseumEnvironmentKit.WorldBox("Body", desk, new Vector3(0, 0.5f, 0), new Vector3(2.4f, 1.0f, 0.7f), ivory, 1f, true);
            MuseumEnvironmentKit.WorldBox("Top", desk, new Vector3(0, 1.02f, 0), new Vector3(2.5f, 0.04f, 0.78f), charcoal, 1f, true);
            NoCol(MuseumEnvironmentKit.WorldBox("Kick", desk, new Vector3(0, 0.05f, -0.36f), new Vector3(2.4f, 0.1f, 0.02f), black, 1f));
            Text(desk, "DeskLabel", new Vector3(0, 0.78f, -0.352f), 1600, 90, MuseumUIBuilder.EnBold, 56, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "INFORMATION  ·  안내").characterSpacing = 6;
            var term = MuseumNarrativeKit.AddTerminal(desk, new Vector3(0.6f, 0.0f, 0.15f), 0f);
            var start = MuseumDeviceKit.RoundButton(desk, "StartButton", new Vector3(-0.55f, 1.04f, -0.15f), Quaternion.Euler(-12f, 0, 0), MuseumPalette.Signal.Green, "안내 시작", "▶", null, null, 0.09f);

            // registration panel (opens after the welcome)
            var reg = BuildRegistration(new Vector3(0, 1.62f, 1.75f));

            // controls & safety board (left of the desk)
            var board = new GameObject("ControlsBoard").transform; board.SetParent(room, false);
            board.localPosition = new Vector3(-2.6f, 0, 1.6f); board.localRotation = Quaternion.Euler(0, -30f, 0);
            MuseumEnvironmentKit.WorldBox("Stand", board, new Vector3(0, 0.6f, 0.03f), new Vector3(0.06f, 1.2f, 0.06f), charcoal, 1f, true);
            MuseumEnvironmentKit.WorldBox("Panel", board, new Vector3(0, 1.45f, 0), new Vector3(1.0f, 0.8f, 0.03f), ivory, 1f, true);
            var bt = Text(board, "Text", new Vector3(0, 1.45f, -0.02f), 940, 740, MuseumUIBuilder.KrRegular, 34, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft,
                "<size=26><b>HOW TO VISIT</b></size>\n<b>왼쪽 스틱</b>  이동     <b>오른쪽 스틱</b>  회전\n<b>그립</b>  물체 잡기\n<b>트리거</b>  버튼·UI (레이)   ·   손으로 직접 누르기\n<b>A / X</b>  안내 넘기기\n<b>B / Y 2초</b>  체험 종료\n\n<size=26><b>SAFETY</b></size>\n<size=28>일부 전시에는 가상 신체 움직임의 변화와 갑작스러운 소리가 포함될 수 있습니다. 불편하면 언제든 종료하십시오. 주변의 실제 공간을 확인한 뒤 관람을 시작해 주십시오.</size>");
            bt.textWrappingMode = TextWrappingModes.Normal; bt.margin = new Vector4(30, 24, 30, 0);

            // unfinished exhibition hint (right of the desk)
            var hint = new GameObject("UnfinishedHint").transform; hint.SetParent(room, false); hint.localPosition = new Vector3(2.7f, 0, 3.2f);
            MuseumEnvironmentKit.WorldBox("Plinth", hint, new Vector3(0, 0.5f, 0), new Vector3(0.7f, 1.0f, 0.7f), ivory, 1f, true);
            foreach (var e in MuseumExhibitions.All)
                NoCol(MuseumEnvironmentKit.WorldBox("EmptySlot" + e.number, hint, new Vector3(-0.24f + (e.number - 1) * 0.16f, 1.003f, 0), new Vector3(0.12f, 0.006f, 0.2f), gray, 1f));
            var ht = Text(hint, "Label", new Vector3(0, 0.62f, -0.352f), 640, 360, MuseumUIBuilder.KrRegular, 30, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft,
                "<size=24><b>UNFINISHED EXHIBITION</b></size>\n<b>미완성 전시</b>\n<size=26>RECORDS REQUIRED: 4\n이 전시는 관람객의 방문으로 완성됩니다.</size>");
            ht.margin = new Vector4(26, 20, 26, 0);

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
            var rig = systems.AddComponent<XRRig>();
            rig.origin = origin.transform; rig.locomotion = XRRig.LocomotionMode.LeftStickWalk; rig.Resolve();
            MuseumNarrativeKit.AddDialogueSystem();
            var tone = systems.AddComponent<AudioSource>(); tone.spatialBlend = 0f; tone.volume = 0.2f; tone.playOnAwake = false;

            var ctrl = systems.AddComponent<EntranceController>();
            ctrl.rig = rig; ctrl.desk = desk; ctrl.startButton = start; ctrl.registration = reg;
            ctrl.hallDoor = ad; ctrl.hallDoorPlane = doorRoot; ctrl.doorLight = light.GetComponent<Renderer>();
            ctrl.lightOff = charcoal; ctrl.lightOn = MuseumInteractionKit.LampOn(); ctrl.roomTone = tone;

            // PROLOGUE 각성 (서사 기획 05): 어두운 회색 방, 정면 안내 패널 위 한 줄 조명 — THE COLD INSTITUTION Dim
            MuseumInstitutionKit.Restyle(MuseumInstitutionKit.Style.Dim);
            MuseumInstitutionKit.WallText("Logo", "LogoKr", "Slogan", "Sign", "SignKr");
            NoCol(MuseumEnvironmentKit.WorldBox("PanelLight", room, new Vector3(0, 2.36f, 1.78f), new Vector3(1.3f, 0.025f, 0.06f), MuseumEnvironmentKit.Mat("LightStrip"), 1f));
            NoCol(MuseumEnvironmentKit.WorldBox("PanelLightArm", room, new Vector3(0, 2.4f, 1.8f), new Vector3(1.36f, 0.05f, 0.12f), charcoal, 1f));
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
