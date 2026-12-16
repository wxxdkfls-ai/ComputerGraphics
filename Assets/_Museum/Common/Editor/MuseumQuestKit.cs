using MuseumOfLies.Common;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.EditorTools
{
    /// <summary>
    /// 《미완성 전시》 메인 퀘스트 장치 (재생성 가능): 관람 패스 프리팹, 패스 발급기, 중앙 전시 조립 장치(스캐너 · 슬롯 3 · 활성화 버튼 · 진행도 화면 · 모듈 보관대).
    /// 디자인: THE COLD INSTITUTION — 아이보리 외장, 차콜 화면, 금속 프레임, 절제된 표시등. 색은 MuseumPalette 토큰만 사용.
    /// 각 장치의 정면 = 로컬 -Z (플레이어 쪽).
    /// </summary>
    public static class MuseumQuestKit
    {
        public const string PrefabDir = "Assets/_Museum/Common/Prefabs/Quest/";
        public static string PassPath => "Assets/_Museum/Common/Resources/XR/PF_VisitorPass.prefab";   // Resources: 모든 공간에서 PassDock이 같은 카드를 만든다
        public static string HolderPath => "Assets/_Museum/Common/Resources/XR/PF_PassHolder.prefab";

        static AudioClip Click => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Museum/Halls/01_Weight/Audio/sfx_click.wav");
        static AudioClip Deny => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Museum/Halls/01_Weight/Audio/sfx_deny.wav");
        static Material Ivory => MuseumInteractionKit.Base("Ivory");
        static Material Charcoal => MuseumInteractionKit.Base("Charcoal");
        static Material Black => MuseumInteractionKit.Base("Black");
        static Material Gray => MuseumInteractionKit.Base("LightGray");
        static Material Lamp => MuseumInteractionKit.LampOn();
        static Material Metal { get { var m = MuseumDeviceKit.Plastic("Quest_Metal", MuseumPalette.DoorSteel, 0.7f); m.SetFloat("_Metallic", 0.8f); return m; } }
        static Material ErrorMat => MuseumDeviceKit.Unlit("Quest_Error", MuseumPalette.Error);
        static Material SuccessLamp => MuseumDeviceKit.Unlit("Quest_Success", MuseumPalette.Success);
        static Material LampOffMat => MuseumDeviceKit.Plastic("Quest_LampOff", Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.LightGray, 0.25f), 0.5f);

        // ───────────────────────── 관람 패스 (프리팹) ─────────────────────────
        public static VisitorPass BuildPassPrefab()
        {
            if (!AssetDatabase.IsValidFolder(PrefabDir.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Museum/Common/Prefabs", "Quest");
            EnsureResourcesXR();
            const float W = 0.12f, H = 0.076f, T = 0.005f;
            var root = new GameObject("PF_VisitorPass");
            var face = new GameObject("Card"); face.transform.SetParent(root.transform, false);
            face.transform.localScale = new Vector3(W, H, T);
            face.AddComponent<MeshFilter>().sharedMesh = MuseumInteractionKit.BevelCubeMesh();
            var faceR = face.AddComponent<MeshRenderer>(); faceR.sharedMaterial = Ivory; faceR.shadowCastingMode = ShadowCastingMode.Off;
            var stripe = Cube("Stripe", root.transform, new Vector3(0, H / 2 - 0.009f, -T / 2 - 0.0004f), new Vector3(W - 0.006f, 0.004f, 0.0006f), Charcoal);
            var pass = root.AddComponent<VisitorPass>();
            pass.face = faceR; pass.stripe = stripe.GetComponent<Renderer>();
            pass.visitorFace = Ivory; pass.exhibitFace = Charcoal; pass.visitorStripe = Charcoal; pass.exhibitStripe = Ivory;
            // front (-Z) and back (+Z) print — the same live text on both faces so it reads whichever way it is held
            for (int side = 0; side < 2; side++)
            {
                var c = MuseumUIBuilder.WorldCanvas(side == 0 ? "Front" : "Back", 1200, 760, false);
                c.SetParent(root.transform, false);
                c.localScale = Vector3.one * 0.0001f;
                c.localPosition = new Vector3(0, 0, side == 0 ? -T / 2 - 0.0008f : T / 2 + 0.0008f);
                c.localRotation = side == 0 ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
                var head = MuseumUIBuilder.Text("Head", c, MuseumUIBuilder.EnBold, 64, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "THE MUSEUM OF LIES");
                MuseumUIBuilder.TopLeft(head.rectTransform, 70, 40, 1060, 80); head.characterSpacing = 8;
                var role = MuseumUIBuilder.Text("Role", c, MuseumUIBuilder.EnBold, 210, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "VISITOR");
                MuseumUIBuilder.TopLeft(role.rectTransform, 64, 175, 1080, 230);
                var no = MuseumUIBuilder.Text("No", c, MuseumUIBuilder.Numeric, 92, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "ID. 0000");
                MuseumUIBuilder.TopLeft(no.rectTransform, 70, 420, 1060, 110);
                var kind = MuseumUIBuilder.Text("Kind", c, MuseumUIBuilder.EnBold, 70, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "ACCESS PASS");
                MuseumUIBuilder.TopLeft(kind.rectTransform, 70, 540, 1060, 90); kind.characterSpacing = 10;
                var foot = MuseumUIBuilder.Text("Foot", c, MuseumUIBuilder.KrBold, 48, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "거짓말하는 박물관");
                MuseumUIBuilder.TopLeft(foot.rectTransform, 70, 650, 1060, 70);
                foreach (var t in new[] { head, role, no, kind, foot }) t.textWrappingMode = TextWrappingModes.NoWrap;
                if (side == 0) { pass.role = role; pass.number = no; pass.kind = kind; pass.footer = foot; }
                else pass.gameObject.AddComponent<PassBackPrint>().Bind(role, no, kind, foot, head);
            }
            var col = root.AddComponent<BoxCollider>(); col.size = new Vector3(W + 0.01f, H + 0.01f, 0.02f);
            var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; rb.mass = 0.05f;
            var g = root.AddComponent<MuseumOfLies.Common.MuseumGrabInteractable>();
            g.throwOnDetach = false; g.movementType = XRBaseInteractable.MovementType.Instantaneous; g.useDynamicAttach = true;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PassPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<VisitorPass>();
        }

        public static VisitorPass PassPrefab => AssetDatabase.LoadAssetAtPath<GameObject>(PassPath)?.GetComponent<VisitorPass>() ?? BuildPassPrefab();

        static void EnsureResourcesXR()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Museum/Common/Resources")) AssetDatabase.CreateFolder("Assets/_Museum/Common", "Resources");
            if (!AssetDatabase.IsValidFolder("Assets/_Museum/Common/Resources/XR")) AssetDatabase.CreateFolder("Assets/_Museum/Common/Resources", "XR");
        }

        // ───────────────────────── 관람 패스 홀더 (오른쪽 허리) ─────────────────────────
        /// <summary>
        /// 산업용 직사각형 카드 홀더: 차콜 무광 본체(작은 베벨) + 아이보리 얇은 외곽선 + VISITOR PASS 라벨 + 상태 LED.
        /// 카드 아래쪽 절반만 감싸 VISITOR · ID가 보이고 윗부분을 잡아 꺼낸다. 모든 재질은 프로젝트 URP 에셋(런타임 기본 재질 없음).
        /// 로컬 -Z = 카드 앞면(플레이어 쪽). Menu: Museum ▸ Build Pass Holder.
        /// </summary>
        [MenuItem("Museum/Build Pass Holder")]
        public static PassDock BuildPassHolder()
        {
            EnsureResourcesXR();
            var root = new GameObject("PF_PassHolder");
            var dock = root.AddComponent<PassDock>();
            var anchor = new GameObject("Anchor").transform; anchor.SetParent(root.transform, false);
            dock.anchor = anchor;
            const float W = 0.136f, CardH = 0.076f;
            float bottom = -CardH / 2f - 0.006f, lip = -0.016f;          // 카드 아래 약 0.03 m만 감싼다 → VISITOR · ID 가 보인다
            float sleeveH = lip - bottom;
            var body = new GameObject("Body").transform; body.SetParent(root.transform, false);
            Piece("Back", body, new Vector3(0, (bottom + 0.03f) / 2f, 0.0055f), new Vector3(W, 0.03f - bottom, 0.005f), Charcoal);
            Piece("Front", body, new Vector3(0, bottom + sleeveH / 2f, -0.0055f), new Vector3(W, sleeveH, 0.005f), Charcoal);
            Piece("Base", body, new Vector3(0, bottom - 0.003f, 0), new Vector3(W, 0.006f, 0.016f), Charcoal);
            foreach (float x in new[] { -1f, 1f }) Piece("Rail", body, new Vector3(x * (W / 2f - 0.003f), bottom + sleeveH / 2f, 0), new Vector3(0.006f, sleeveH, 0.016f), Charcoal);
            // 얇은 아이보리 외곽선 (슬리브 입구 + 양옆)
            Cube("Edge_Top", body, new Vector3(0, lip - 0.0008f, -0.0083f), new Vector3(W, 0.0016f, 0.0008f), Ivory);
            foreach (float x in new[] { -1f, 1f }) Cube("Edge_Side", body, new Vector3(x * (W / 2f - 0.0008f), bottom + sleeveH / 2f, -0.0083f), new Vector3(0.0016f, sleeveH, 0.0008f), Ivory);
            // 라벨
            var label = new GameObject("Label").AddComponent<TextMeshPro>();
            label.transform.SetParent(body, false);
            label.transform.localPosition = new Vector3(-0.012f, bottom + sleeveH * 0.42f, -0.0085f);
            label.rectTransform.sizeDelta = new Vector2(0.1f, 0.02f);
            label.font = MuseumUIBuilder.EnBold; label.fontSize = 0.09f; label.characterSpacing = 8f;
            label.alignment = TextAlignmentOptions.MidlineLeft; label.color = MuseumPalette.Ivory; label.text = "VISITOR PASS";
            label.textWrappingMode = TextWrappingModes.NoWrap;
            // 상태 LED
            var ledGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ledGo.name = "LED";
            Object.DestroyImmediate(ledGo.GetComponent<Collider>());
            ledGo.transform.SetParent(body, false);
            ledGo.transform.localPosition = new Vector3(W / 2f - 0.014f, bottom + sleeveH * 0.42f, -0.0085f);
            ledGo.transform.localRotation = Quaternion.Euler(90f, 0, 0); ledGo.transform.localScale = new Vector3(0.007f, 0.0012f, 0.007f);
            dock.led = ledGo.GetComponent<Renderer>(); dock.led.shadowCastingMode = ShadowCastingMode.Off;
            dock.ledOff = LampOffMat; dock.ledStored = SuccessLamp; dock.ledAttention = Lamp;
            dock.led.sharedMaterial = LampOffMat;
            // 찾지 못할 때만: 얇은 노란 안내 테두리 (점멸 없음)
            var guide = new GameObject("AttentionGuide").transform; guide.SetParent(root.transform, false);
            var y0 = bottom - 0.01f; var y1 = CardH / 2f + 0.01f; float gw = W + 0.016f;
            var sig = MuseumInteractionKit.Interaction(MuseumPalette.Signal.Yellow);
            Cube("G_T", guide, new Vector3(0, y1, -0.002f), new Vector3(gw, 0.002f, 0.001f), sig);
            Cube("G_B", guide, new Vector3(0, y0, -0.002f), new Vector3(gw, 0.002f, 0.001f), sig);
            foreach (float x in new[] { -1f, 1f }) Cube("G_S", guide, new Vector3(x * gw / 2f, (y0 + y1) / 2f, -0.002f), new Vector3(0.002f, y1 - y0, 0.001f), sig);
            guide.gameObject.SetActive(false);
            dock.attentionGuide = guide.gameObject;
            dock.source = root.AddComponent<AudioSource>(); dock.source.playOnAwake = false; dock.source.spatialBlend = 1f; dock.source.minDistance = 0.3f;
            dock.seatClip = Click;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, HolderPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<PassDock>();
        }

        static void Piece(string name, Transform parent, Vector3 pos, Vector3 size, Material m)
        {
            var go = MuseumEnvironmentKit.MachineBox(name, parent, pos, size, m, false);   // 작은 베벨
            var c = go.GetComponent<Collider>(); if (c) Object.DestroyImmediate(c);
        }

        // ───────────────────────── 관람 패스 발급기 ─────────────────────────
        public static PassDispenser BuildDispenser(Transform parent, Vector3 pos, float yaw)
        {
            var root = new GameObject("PassDispenser").transform; root.SetParent(parent, false);
            root.localPosition = pos; root.localRotation = Quaternion.Euler(0, yaw, 0);
            Box("Body", root, new Vector3(0, 0.56f, 0), new Vector3(0.5f, 1.12f, 0.38f), Ivory, true);
            Box("Toe", root, new Vector3(0, 0.03f, 0.01f), new Vector3(0.46f, 0.06f, 0.34f), Charcoal);
            Box("Head", root, new Vector3(0, 1.17f, 0.02f), new Vector3(0.52f, 0.1f, 0.42f), Charcoal);
            var lamp = Box("Lamp", root, new Vector3(0, 1.225f, 0.02f), new Vector3(0.44f, 0.012f, 0.34f), LampOffMat);
            // slot: black opening on the front + a small lip where the card waits
            Box("SlotFrame", root, new Vector3(0, 0.74f, -0.195f), new Vector3(0.22f, 0.05f, 0.012f), Black);
            Box("Lip", root, new Vector3(0, 0.705f, -0.24f), new Vector3(0.2f, 0.012f, 0.1f), Gray, true);
            var slot = new GameObject("CardSlot").transform; slot.SetParent(root, false);
            slot.localPosition = new Vector3(0, 0.74f, -0.25f); slot.localRotation = Quaternion.Euler(70f, 0, 0);
            // button on the angled front face
            var btn = MuseumDeviceKit.RoundButton(root, "IssueButton", new Vector3(0, 1.02f, -0.2f), Quaternion.Euler(-60f, 0, 0), MuseumPalette.Signal.Blue,
                "발급  ISSUE", "▶", Click, Deny, 0.1f);
            var sign = MuseumUIBuilder.WorldCanvas("Sign", 1000, 300, false); sign.SetParent(root, false);
            sign.localPosition = new Vector3(0, 0.45f, -0.192f); sign.localScale = Vector3.one * 0.00045f;
            var st = MuseumUIBuilder.Text("Text", sign, MuseumUIBuilder.KrBold, 70, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "VISITOR PASS\n<size=60>관람 패스 발급기</size>");
            MuseumUIBuilder.Stretch(st.rectTransform);
            var d = root.gameObject.AddComponent<PassDispenser>();
            d.button = btn; d.slot = slot; d.prefab = PassPrefab; d.lamp = lamp.GetComponent<Renderer>(); d.lampOff = LampOffMat; d.lampOn = Lamp;
            d.source = root.gameObject.AddComponent<AudioSource>(); d.source.playOnAwake = false; d.source.spatialBlend = 1f; d.source.maxDistance = 8f;
            return d;
        }

        // ───────────────────────── 중앙 전시 조립 장치 ─────────────────────────
        public class Assembly
        {
            public Transform root;
            public PassScanner scanner;
            public ModuleSocket[] sockets = new ModuleSocket[3];
            public ModuleTray tray;
            public PhysicalButton activate, recall;
            public Renderer activateLamp;
            public TMP_Text display, progress;
        }

        public static Assembly BuildAssembly(Transform parent, Vector3 pos, float yaw, RecordModule modulePrefab)
        {
            var a = new Assembly();
            var root = new GameObject("ExhibitionAssembly").transform; root.SetParent(parent, false);
            root.localPosition = pos; root.localRotation = Quaternion.Euler(0, yaw, 0);
            a.root = root;
            // body: ivory plinth, recessed charcoal toe, thin metal frame, charcoal inlay on top
            Box("Body", root, new Vector3(0, 0.45f, 0), new Vector3(1.5f, 0.9f, 0.64f), Ivory, true);
            Box("Toe", root, new Vector3(0, 0.03f, 0.02f), new Vector3(1.44f, 0.06f, 0.56f), Charcoal);
            Box("Top", root, new Vector3(0, 0.915f, 0), new Vector3(1.54f, 0.03f, 0.68f), Metal, true);
            Box("Inlay", root, new Vector3(0, 0.931f, 0.02f), new Vector3(1.4f, 0.004f, 0.5f), Charcoal);
            Box("SeamL", root, new Vector3(-0.5f, 0.45f, -0.322f), new Vector3(0.006f, 0.82f, 0.004f), Gray);
            Box("SeamR", root, new Vector3(0.5f, 0.45f, -0.322f), new Vector3(0.006f, 0.82f, 0.004f), Gray);
            var plate = MuseumUIBuilder.WorldCanvas("Label", 2000, 160, false); plate.SetParent(root, false);
            plate.localPosition = new Vector3(0, 0.74f, -0.322f); plate.localScale = Vector3.one * 0.0007f;
            var pl = MuseumUIBuilder.Text("Text", plate, MuseumUIBuilder.EnBold, 74, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "EXHIBITION ASSEMBLY UNIT  ·  <size=64>전시 조립 장치</size>");
            MuseumUIBuilder.Stretch(pl.rectTransform); pl.characterSpacing = 6; pl.textWrappingMode = TextWrappingModes.NoWrap;

            // display: charcoal screen on a metal frame behind the sockets
            Box("ScreenFrame", root, new Vector3(0, 1.22f, 0.29f), new Vector3(1.5f, 0.56f, 0.05f), Metal, true);
            Box("Screen", root, new Vector3(0, 1.22f, 0.262f), new Vector3(1.44f, 0.5f, 0.01f), Charcoal);
            var sc = MuseumUIBuilder.WorldCanvas("Display", 1440, 500, false); sc.SetParent(root, false);
            sc.localPosition = new Vector3(0, 1.22f, 0.255f); sc.localScale = Vector3.one * 0.001f;
            a.display = MuseumUIBuilder.Text("Quest", sc, MuseumUIBuilder.KrBold, 46, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "MAIN QUEST\n마지막 전시를 완성하십시오.");
            MuseumUIBuilder.TopLeft(a.display.rectTransform, 50, 34, 960, 440); a.display.fontSize = 40;
            a.progress = MuseumUIBuilder.Text("Progress", sc, MuseumUIBuilder.Numeric, 210, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, "0/3");
            MuseumUIBuilder.TopLeft(a.progress.rectTransform, 1000, 40, 400, 240); a.progress.fontSize = 190;
            

            // three sockets
            string[] icons = { "●", "▲", "■" };
            var tray = new GameObject("ModuleTray").transform; tray.SetParent(root, false);
            a.tray = tray.gameObject.AddComponent<ModuleTray>();
            a.tray.prefab = modulePrefab; a.tray.lampOff = LampOffMat; a.tray.lampOn = Lamp;
            for (int i = 0; i < 3; i++)
            {
                var info = MuseumExhibitions.All[i];
                var accent = MuseumInteractionKit.Exhibition(info.exhibition);
                var s = new GameObject("Socket_" + info.id).transform; s.SetParent(root, false);
                s.localPosition = new Vector3(-0.44f + i * 0.44f, 0.933f, 0.1f);
                var rim = Box("Rim", s, new Vector3(0, 0.012f, 0), new Vector3(0.24f, 0.024f, 0.17f), accent);
                Box("Well", s, new Vector3(0, 0.02f, 0), new Vector3(0.19f, 0.012f, 0.125f), Black);
                Box("Key", s, new Vector3(-0.086f, 0.03f, 0), new Vector3(0.01f, 0.012f, 0.06f), Metal);
                var lampR = Box("Lamp", s, new Vector3(0.1f, 0.026f, -0.07f), new Vector3(0.018f, 0.006f, 0.018f), LampOffMat);
                var snap = new GameObject("Snap").transform; snap.SetParent(s, false); snap.localPosition = new Vector3(0, 0.045f, 0);
                var lc = MuseumUIBuilder.WorldCanvas("Label", 400, 150, false); lc.SetParent(s, false);
                lc.localPosition = new Vector3(0, 0.004f, -0.13f); lc.localRotation = Quaternion.Euler(70f, 0, 0); lc.localScale = Vector3.one * 0.0006f;
                var color = ColorUtility.ToHtmlStringRGB(info.Color);
                var lt = MuseumUIBuilder.Text("Name", lc, MuseumUIBuilder.EnBold, 54, MuseumPalette.Ivory, TextAlignmentOptions.Top, $"<color=#{color}>{icons[i]}</color> {info.Number} / {info.code}");
                MuseumUIBuilder.TopLeft(lt.rectTransform, 0, 0, 400, 70); lt.textWrappingMode = TextWrappingModes.NoWrap;
                var stt = MuseumUIBuilder.Text("State", lc, MuseumUIBuilder.KrBold, 38, MuseumPalette.Ivory, TextAlignmentOptions.Top, "○ 비어 있음");
                MuseumUIBuilder.TopLeft(stt.rectTransform, 0, 76, 400, 60); stt.textWrappingMode = TextWrappingModes.NoWrap;
                var sock = s.gameObject.AddComponent<ModuleSocket>();
                sock.exhibitionId = info.id; sock.snapPoint = snap;
                sock.lamp = lampR.GetComponent<Renderer>(); sock.lampOff = LampOffMat; sock.lampOn = SuccessLamp;
                sock.rim = rim.GetComponent<Renderer>(); sock.rimNormal = accent; sock.rimHover = Lamp; sock.rimError = ErrorMat;
                sock.state = stt;
                sock.source = s.gameObject.AddComponent<AudioSource>(); sock.source.playOnAwake = false; sock.source.spatialBlend = 1f; sock.source.maxDistance = 8f;
                a.sockets[i] = sock;
            }
            a.tray.sockets = a.sockets;

            // activation button (front lip, centre)
            a.activate = MuseumDeviceKit.RoundButton(root, "ActivateButton", new Vector3(0, 0.93f, -0.19f), Quaternion.identity, MuseumPalette.Signal.Green,
                "전시 활성화  ACTIVATE", "▶", Click, Deny, 0.11f);
            a.activateLamp = Box("ActivateLamp", root, new Vector3(0, 0.934f, -0.105f), new Vector3(0.34f, 0.004f, 0.012f), LampOffMat).GetComponent<Renderer>();

            // pass scanner (right pedestal)
            var sp = new GameObject("PassScanner").transform; sp.SetParent(root, false); sp.localPosition = new Vector3(1.02f, 0, -0.02f);
            Box("Column", sp, new Vector3(0, 0.5f, 0), new Vector3(0.24f, 1.0f, 0.24f), Charcoal, true);
            var head = new GameObject("Head").transform; head.SetParent(sp, false); head.localPosition = new Vector3(0, 1.03f, 0); head.localRotation = Quaternion.Euler(-25f, 0, 0);
            Box("Plate", head, Vector3.zero, new Vector3(0.28f, 0.03f, 0.24f), Ivory, true);
            Box("Pad", head, new Vector3(0, 0.017f, 0.01f), new Vector3(0.17f, 0.006f, 0.12f), Black);
            var sl = Box("Lamp", head, new Vector3(0, 0.017f, -0.09f), new Vector3(0.17f, 0.006f, 0.014f), LampOffMat);
            var zone = new GameObject("Zone").transform; zone.SetParent(head, false); zone.localPosition = new Vector3(0, 0.05f, 0.01f);
            var sc2 = MuseumUIBuilder.WorldCanvas("Label", 500, 120, false); sc2.SetParent(sp, false);
            sc2.localPosition = new Vector3(0, 0.86f, -0.122f); sc2.localScale = Vector3.one * 0.00045f;
            var stl = MuseumUIBuilder.Text("Text", sc2, MuseumUIBuilder.KrBold, 46, MuseumPalette.Ivory, TextAlignmentOptions.Center, "PASS  ·  관람 패스 태그");
            MuseumUIBuilder.Stretch(stl.rectTransform);
            a.scanner = sp.gameObject.AddComponent<PassScanner>();
            a.scanner.zone = zone; a.scanner.lamp = sl.GetComponent<Renderer>(); a.scanner.lampIdle = LampOffMat; a.scanner.lampReady = Lamp; a.scanner.lampDone = SuccessLamp;
            a.scanner.source = sp.gameObject.AddComponent<AudioSource>(); a.scanner.source.playOnAwake = false; a.scanner.source.spatialBlend = 1f;

            // module tray (left pedestal): three cradles + recall button
            var tp = new GameObject("TrayStand").transform; tp.SetParent(root, false); tp.localPosition = new Vector3(-1.2f, 0, -0.02f);
            Box("Stand", tp, new Vector3(0, 0.45f, 0), new Vector3(0.62f, 0.9f, 0.34f), Ivory, true);
            Box("Top", tp, new Vector3(0, 0.915f, 0), new Vector3(0.66f, 0.03f, 0.38f), Metal, true);
            a.tray.cradles = new Transform[3]; a.tray.cradleLamps = new Renderer[3];
            for (int i = 0; i < 3; i++)
            {
                var info = MuseumExhibitions.All[i];
                float x = -0.2f + i * 0.2f;
                Box("Cradle", tp, new Vector3(x, 0.934f, 0.03f), new Vector3(0.18f, 0.008f, 0.12f), Black);
                var cl = Box("CradleLamp", tp, new Vector3(x, 0.934f, -0.06f), new Vector3(0.12f, 0.008f, 0.012f), LampOffMat);
                var cr = new GameObject("Cradle_" + info.id).transform; cr.SetParent(tp, false); cr.localPosition = new Vector3(x, 0.968f, 0.03f);
                cr.localRotation = Quaternion.Euler(0, 90f, 0);
                a.tray.cradles[i] = cr; a.tray.cradleLamps[i] = cl.GetComponent<Renderer>();
            }
            var tl = MuseumUIBuilder.WorldCanvas("Label", 1000, 120, false); tl.SetParent(tp, false);
            tl.localPosition = new Vector3(0, 0.8f, -0.172f); tl.localScale = Vector3.one * 0.0006f;
            var tlt = MuseumUIBuilder.Text("Text", tl, MuseumUIBuilder.KrBold, 48, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "MODULE STORAGE  ·  획득한 모듈 보관대");
            MuseumUIBuilder.Stretch(tlt.rectTransform); tlt.textWrappingMode = TextWrappingModes.NoWrap; tlt.fontSize = 40;
            a.recall = MuseumDeviceKit.RoundButton(tp, "RecallButton", new Vector3(0, 0.62f, -0.172f), Quaternion.Euler(-90f, 0, 0), MuseumPalette.Signal.Yellow,
                "다시 꺼내기  RECALL", "↺", Click, Deny, 0.07f, true);
            return a;
        }

        // ───────────────────────── helpers ─────────────────────────
        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material m, bool collider = false)
        {
            var go = MuseumEnvironmentKit.WorldBox(name, parent, pos, size, m, 1f, false, false);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        static GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }
    }
}
