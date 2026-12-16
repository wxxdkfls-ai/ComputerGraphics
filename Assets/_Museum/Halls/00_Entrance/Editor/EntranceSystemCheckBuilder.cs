using MuseumOfLies.Common;
using MuseumOfLies.EditorTools;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.Entrance.EditorTools
{
    /// <summary>
    /// 시작 대기 · SYSTEM CHECK(조작 환경 확인) 화면과 확인 장치를 만든다. EntranceSceneBuilder가 호출한다.
    /// 모두 하나의 기준점(SystemCheck) 아래에 있어 정면 재설정 때 함께 옮겨진다. 기준점 = 사용자 발밑, 정면 +Z.
    /// </summary>
    public static class EntranceSystemCheckBuilder
    {
        const string ControllerModel = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Models/UniversalController.fbx";
        const float W = 1300, H = 820, P = 64;

        public static EntranceSystemCheck Build(Transform parent, XRRig rig)
        {
            var root = new GameObject("SystemCheck").transform; root.SetParent(parent, false);
            var sc = root.gameObject.AddComponent<EntranceSystemCheck>();
            sc.rig = rig; sc.root = root;
            var ivory = MuseumInteractionKit.Base("Ivory"); var charcoal = MuseumInteractionKit.Base("Charcoal"); var gray = MuseumInteractionKit.Base("LightGray");

            // ── 안내 패널 (THE COLD INSTITUTION: 아이보리 판 · 검은 선 · 굵은 한글 제목)
            var panel = MuseumUIBuilder.WorldCanvas("SystemCheckPanel", W, H, true);
            panel.SetParent(root, false); panel.localPosition = new Vector3(0, 1.45f, 1.6f); panel.localRotation = Quaternion.identity;
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Background", panel, MuseumPalette.Ivory, true).rectTransform);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("AccentBar", panel, MuseumPalette.Charcoal).rectTransform, 0, 0, 12, H);
            TMP_Text T(string n, TMP_FontAsset f, float s, Color c, float x, float y, float w, float h, string t = "", TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
            { var tx = MuseumUIBuilder.Text(n, panel, f, s, c, al, t); MuseumUIBuilder.TopLeft(tx.rectTransform, x, y, w, h); return tx; }
            T("Header", MuseumUIBuilder.EnRegular, 26, MuseumPalette.Charcoal, W - P - 420, 50, 420, 40, "M.O.L. / SYSTEM", TextAlignmentOptions.TopRight);
            sc.eyebrow = T("Eyebrow", MuseumUIBuilder.EnBold, 28, MuseumPalette.Charcoal, P, 50, 760, 40, "M.O.L.   /   SYSTEM STANDBY");
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule", panel, MuseumPalette.Black).rectTransform, P, 104, W - 2 * P, 3);
            sc.title = T("Title", MuseumUIBuilder.KrBold, 66, MuseumPalette.Black, P, 136, 860, 90, "THE MUSEUM OF LIES");
            sc.subtitle = T("Subtitle", MuseumUIBuilder.KrBold, 40, MuseumPalette.Charcoal, P, 230, 860, 56, "거짓말하는 박물관");
            sc.body = T("Body", MuseumUIBuilder.KrRegular, 38, MuseumPalette.Black, P, 310, 860, 190);
            sc.hint = T("Hint", MuseumUIBuilder.KrRegular, 27, MuseumPalette.Charcoal, P, 510, 860, 90);
            sc.status = T("Status", MuseumUIBuilder.KrBold, 32, MuseumPalette.Success, P, 604, 860, 50);
            sc.steps = T("Steps", MuseumUIBuilder.KrRegular, 30, MuseumPalette.Charcoal, 980, 150, W - 980 - P, 300);
            sc.steps.lineSpacing = 30;
            MuseumButton Btn(string prefab, string name, float x, float w, string label, string icon)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + prefab + ".prefab"), panel);
                go.name = name; MuseumUIBuilder.TopLeft((RectTransform)go.transform, x, H - P - 100, w, 100);
                var mb = go.GetComponent<MuseumButton>(); mb.icon = icon; mb.SetText(label, icon); return mb;
            }
            sc.recenter = Btn("UI_Button_Secondary", "Recenter", P, 320, "정면 재설정", "");
            sc.skip = Btn("UI_Button_Exit", "Skip", P + 340, 380, "조작 확인 건너뛰기", "");
            sc.primary = Btn("UI_Button_Primary", "Primary", W - P - 380, 380, "시작하기", "→");
            sc.howTo = Btn("UI_Button_Secondary", "HowTo", P + 330, 230, "조작 방법", "");
            sc.settings = Btn("UI_Button_Secondary", "Settings", P + 575, 200, "설정", "");

            // ── 컨트롤러 모형 (사용할 버튼만 강조) — 패널 오른쪽
            var diagramRoot = new GameObject("ControllerDiagram").transform; diagramRoot.SetParent(root, false);
            diagramRoot.localPosition = new Vector3(0.98f, 1.5f, 1.5f);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ControllerModel), diagramRoot);
            model.name = "Controller"; model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(-20f, -110f, 0f);   // 옆모습: 트리거(아래 앞) · 그립(옆) · 스틱(위)이 함께 보이게
            model.transform.localScale = Vector3.one * 4f;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) { r.sharedMaterial = gray; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            sc.controllerDiagram = model.transform;
            sc.diagramBase = gray; sc.diagramHighlight = MuseumInteractionKit.Interaction(MuseumPalette.Signal.Yellow);
            var label = MuseumUIBuilder.WorldCanvas("ControllerLabel", 520, 90, false);
            label.SetParent(diagramRoot, false); label.localPosition = new Vector3(0, -0.32f, 0);
            var lb = MuseumUIBuilder.Text("Text", label, MuseumUIBuilder.KrBold, 30, MuseumPalette.Ivory, TextAlignmentOptions.Center, "");
            MuseumUIBuilder.Stretch(lb.rectTransform);
            MuseumUIBuilder.Img("Plate", label, MuseumPalette.Charcoal).transform.SetAsFirstSibling();
            MuseumUIBuilder.Stretch((RectTransform)label.Find("Plate"));
            sc.controllerLabel = lb;

            // ── STEP 01: 작동 장치 (트리거로 선택)
            var device = MuseumUIBuilder.WorldCanvas("Device", 560, 360, true);
            device.SetParent(root, false); device.localPosition = new Vector3(0, 0.98f, 0.8f); device.localRotation = Quaternion.Euler(35f, 0, 0);
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Background", device, MuseumPalette.Charcoal, true).rectTransform);
            var dl = MuseumUIBuilder.Text("Label", device, MuseumUIBuilder.EnBold, 26, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "DEVICE  ·  작동 장치");
            MuseumUIBuilder.TopLeft(dl.rectTransform, 36, 28, 488, 40);
            var db = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_Button_Secondary.prefab"), device);
            db.name = "DeviceButton"; MuseumUIBuilder.TopLeft((RectTransform)db.transform, 60, 110, 440, 190);
            sc.deviceButton = db.GetComponent<MuseumButton>(); sc.deviceButton.icon = ""; sc.deviceButton.SetText("작동", "");
            sc.device = device.gameObject;

            // ── STEP 02: 작업대 · 큐브 · 놓을 자리 (그립으로 잡기)
            var table = new GameObject("Table").transform; table.SetParent(root, false);
            MuseumEnvironmentKit.WorldBox("Body", table, new Vector3(0, 0.42f, 0.62f), new Vector3(0.8f, 0.84f, 0.4f), charcoal, 1f, true, false);
            MuseumEnvironmentKit.WorldBox("Top", table, new Vector3(0, 0.85f, 0.62f), new Vector3(0.82f, 0.02f, 0.42f), ivory, 1f, false, false);
            var home = new GameObject("CubeHome").transform; home.SetParent(table, false); home.localPosition = new Vector3(-0.22f, 0.9f, 0.62f);
            var target = new GameObject("CubeTarget").transform; target.SetParent(table, false); target.localPosition = new Vector3(0.22f, 0.9f, 0.62f);
            var mark = MuseumEnvironmentKit.WorldBox("TargetMark", table, new Vector3(0.22f, 0.862f, 0.62f), new Vector3(0.12f, 0.004f, 0.12f), MuseumInteractionKit.InteractionOff(MuseumPalette.Signal.Green), 1f, false, false);
            Object.DestroyImmediate(mark.GetComponent<Collider>());
            var cube = new GameObject("CheckCube"); cube.transform.SetParent(table, false);
            cube.transform.localPosition = home.localPosition; cube.transform.localScale = Vector3.one * 0.07f;
            cube.AddComponent<MeshFilter>().sharedMesh = MuseumInteractionKit.BevelCubeMesh();
            cube.AddComponent<MeshRenderer>().sharedMaterial = MuseumInteractionKit.Interaction(MuseumPalette.Signal.Blue);
            cube.AddComponent<BoxCollider>();
            var rb = cube.AddComponent<Rigidbody>(); rb.mass = 0.2f; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var grab = cube.AddComponent<MuseumOfLies.Common.MuseumGrabInteractable>(); grab.throwOnDetach = false;
            TableLabel(table, "여기에 놓아 주십시오", new Vector3(0.22f, 0.98f, 0.62f));
            sc.table = table.gameObject; sc.cube = grab; sc.cubeHome = home; sc.cubeTarget = target;
            sc.targetMark = mark.GetComponent<Renderer>(); sc.markOn = MuseumInteractionKit.Interaction(MuseumPalette.Signal.Green);

            // ── STEP 03: 바닥 목표 지점 (왼쪽 스틱 이동) — 왼쪽 앞 약 1.2 m
            var mt = new GameObject("MoveTarget").transform; mt.SetParent(root, false); mt.localPosition = new Vector3(-0.75f, 0, 1.0f);
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); disc.name = "Disc"; disc.transform.SetParent(mt, false);
            disc.transform.localPosition = new Vector3(0, 0.005f, 0); disc.transform.localScale = new Vector3(0.7f, 0.004f, 0.7f);
            Object.DestroyImmediate(disc.GetComponent<Collider>()); disc.GetComponent<Renderer>().sharedMaterial = MuseumInteractionKit.Interaction(MuseumPalette.Signal.Yellow);
            var inner = GameObject.CreatePrimitive(PrimitiveType.Cylinder); inner.name = "Inner"; inner.transform.SetParent(mt, false);
            inner.transform.localPosition = new Vector3(0, 0.008f, 0); inner.transform.localScale = new Vector3(0.5f, 0.004f, 0.5f);
            Object.DestroyImmediate(inner.GetComponent<Collider>()); inner.GetComponent<Renderer>().sharedMaterial = charcoal;
            TableLabel(mt, "여기까지 이동해 주십시오", new Vector3(0, 1.25f, 0.2f));
            sc.moveTarget = mt.gameObject;

            // ── STEP 04: 돌아볼 방향 표지 (오른쪽 스틱 회전) — 오른쪽 1.7 m
            var tm = MuseumUIBuilder.WorldCanvas("TurnMarker", 760, 300, false);
            tm.SetParent(root, false); tm.localPosition = new Vector3(1.7f, 1.5f, 0.1f); tm.localRotation = Quaternion.Euler(0, 90f, 0);
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Plate", tm, MuseumPalette.Charcoal).rectTransform);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Bar", tm, MuseumPalette.SignalYellow).rectTransform, 0, 0, 760, 14);
            var tt = MuseumUIBuilder.Text("Text", tm, MuseumUIBuilder.KrBold, 54, MuseumPalette.Ivory, TextAlignmentOptions.Center, "이쪽을 바라봐 주십시오");
            MuseumUIBuilder.Stretch(tt.rectTransform);
            sc.turnMarker = tm.gameObject;

            device.gameObject.SetActive(false); table.gameObject.SetActive(false); mt.gameObject.SetActive(false); tm.gameObject.SetActive(false);
            diagramRoot.gameObject.SetActive(false);
            return sc;
        }

        static void TableLabel(Transform parent, string text, Vector3 pos)
        {
            var c = MuseumUIBuilder.WorldCanvas("Label", 600, 90, false);
            c.SetParent(parent, false); c.localPosition = pos; c.localRotation = Quaternion.identity; c.localScale = Vector3.one * 0.0006f;
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Plate", c, MuseumPalette.Charcoal).rectTransform);
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Text("Text", c, MuseumUIBuilder.KrBold, 40, MuseumPalette.Ivory, TextAlignmentOptions.Center, text).rectTransform);
        }
    }
}
