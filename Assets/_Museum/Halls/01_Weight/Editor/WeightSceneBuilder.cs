using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Ability;
using MuseumOfLies.Ability.EditorTools;
using MuseumOfLies.Common;
using MuseumOfLies.Weight;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MuseumOfLies.EditorTools
{
    /// <summary>
    /// Menu: Museum ▸ Build Scene ▸ 01 Weight — SENSATION DEPARTMENT (기획서 01).
    /// 팀원 프로토타입의 상품 메커니즘(WeightCube 이동 비율, WeightSlot 도킹)을 그대로 쓰고, 공간·장치·진행을 기획서대로 배치한다.
    /// 긴 작업대 하나에 UNIT 01 입고 → UNIT 02 감별 작업대(A·B·C + 감별 슬롯) → UNIT 04 배송 장치, 뒤쪽 UNIT 03 주문 단말기,
    /// 오른쪽 UNIT 05 기록 발급기. 왼쪽 스틱 이동 + 오른쪽 스냅 회전. 주문·상품 데이터는 Data/Spec, Prefabs/Spec (있으면 유지 = 튜닝 보존).
    /// </summary>
    public static class WeightSceneBuilder
    {
        const string Hall = "Assets/_Museum/Halls/01_Weight/";
        const string ScenePath = Hall + "Weight.unity";
        const string XROriginPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const float RoomW = 6.4f, RoomH = 3.2f, FrontZ = 3.2f, BackZ = -2.2f;
        const float Top = 0.9f;                         // workbench surface
        const float BenchZ0 = 0.4f, BenchZ1 = 1.08f;    // front / back edge
        static readonly float[] HomeX = { -0.55f, -0.15f, 0.25f };
        const float HomeZ = 0.73f;
        static readonly Vector3 InspectPos = new Vector3(-0.15f, Top, 0.96f);
        static readonly Vector3 BoxPos = new Vector3(0.78f, Top, 0.72f);   // C 자리 바로 오른쪽 — 어느 상품에서든 한 걸음 안
        const float ButtonZ = 0.53f;

        static Material CM(string n) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Museum/Common/Materials/M_" + n + ".mat");
        static GameObject UIPrefab(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + n + ".prefab");
        static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(Hall + "Audio/" + n + ".wav");

        [MenuItem("Museum/Build Scene/01 Weight")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) return;
            BuildScene();
        }

        public static void BuildScene()
        {
            if (UIPrefab("UI_InstructionPanel") == null) MuseumUIBuilder.BuildAll();
            Folder("Prefabs/Spec"); Folder("Data/Spec"); Folder("Materials");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ── materials (기획서 §5): Weight Gold frames, Ivory casings, Light Gray floor/conveyors, Charcoal displays
            // Color hierarchy (공통 디자인 수정): Exhibition = space/frames, Base = casings/tops/displays, Interaction = things you touch
            var gold = MuseumInteractionKit.Exhibition(MuseumPalette.Exhibition.Weight);
            var ivory = MuseumInteractionKit.Base("Ivory");
            var gray = MuseumInteractionKit.Base("LightGray");
            var charcoal = MuseumInteractionKit.Base("Charcoal");
            var black = MuseumInteractionKit.Base("Black");
            Material Sig(MuseumPalette.Signal sg) => MuseumInteractionKit.Interaction(sg);
            var floorMat = MuseumDeviceKit.Plastic("WT_Floor", Color.Lerp(MuseumPalette.LightGray, MuseumPalette.Ivory, 0.3f), 0.45f);
            var lampOff = MuseumDeviceKit.Plastic("WT_LampOff", Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.LightGray, 0.3f), 0.6f);
            var lampOn = MuseumDeviceKit.Unlit("WT_LampOn", MuseumPalette.SignalGreen);

            // ── 상품 재질 (시각) — 무게 설정과 독립. 이미 있으면 유지 (팀원이 보내 준 재질로 교체 가능)
            var wood = WeightMaterialKit.Wood(); var metal = WeightMaterialKit.Metal(); var foam = WeightMaterialKit.Foam();
            // ── 상품: 라운드 1은 같은 나무 · 크기만 다름, 라운드 2·3은 같은 크기·형태 · 재질만 다름
            const float Same = 0.15f;
            var pWoodLarge = Crate("P_WoodLarge", WeightProductType.Wood, 0.22f, wood, "neutral");
            var pWoodSmall = Crate("P_WoodSmall", WeightProductType.Wood, 0.11f, wood, "neutral");
            var pMetal = Crate("P_MetalBox", WeightProductType.Metal, Same, metal, "neutral");
            var pWood = Crate("P_WoodBox", WeightProductType.Wood, Same, wood, "neutral");
            var pFoam = Crate("P_FoamBox", WeightProductType.Special, Same, foam, "neutral");
            // ── 체감 무게 프로필 (상품별 에셋 — Inspector에서 상품마다 조절, 이미 있으면 유지 = 실기 튜닝 보존)
            Folder("Data/Profiles");
            var research = Profile("WP_ResearchBase", WeightClass.Medium, 1.00f, 0.00f, 6.0f, 40f, 40f, 0.0f, 30f, 0.16f, 1.0f, false, 0.0f, 0.20f, 0.03f, "neutral", 1.00f, 0.55f, 0.000f, 0.000f);
            WeightProfile Light(string n) => Profile(n, WeightClass.Light, 1.00f, 0.000f, 5.0f, 60f, 60f, 0.00f, 40f, 0.02f, 1.0f, false, 0f, 0.05f, 0.015f, "light", 1.25f, 0.25f, 0.001f, 0.000f);   // 2026-12-16 차이 강화
            WeightProfile Medium(string n) => Profile(n, WeightClass.Medium, 0.58f, 0.045f, 1.5f, 8f, 9f, 0.30f, 11f, 0.10f, 1.6f, false, 0f, 0.35f, 0.05f, "neutral", 1.00f, 0.60f, 0.009f, 0.003f);
            WeightProfile Heavy(string n) => Profile(n, WeightClass.Heavy, 0.28f, 0.100f, 0.65f, 2.5f, 3f, 0.60f, 5f, 0.18f, 2.5f, false, 0f, 0.75f, 0.09f, "heavy", 0.75f, 1.00f, 0.022f, 0.007f);
            var orders = new[]
            {
                Round("R01_Size", 1, "SIZE CHECK", "두 나무 상자 중 가장 무거운 상품을 포장해 주십시오.",
                    Item("WOOD_LARGE", "큰 나무 상자", "wood", pWoodLarge, Light("WP_R1_WoodLarge")),
                    Item("WOOD_SMALL", "작은 나무 상자", "wood", pWoodSmall, Heavy("WP_R1_WoodSmall"))),
                Round("R02_Material", 2, "MATERIAL CHECK", "두 상자 중 가장 무거운 상품을 포장해 주십시오.",
                    Item("METAL", "금속 상자", "metal", pMetal, Light("WP_R2_Metal")),
                    Item("WOOD", "나무 상자", "wood", pWood, Heavy("WP_R2_Wood"))),
                Round("R03_Mixed", 3, "FINAL ORDER", "세 상자 중 가장 무거운 상품을 포장해 주십시오.",
                    Item("METAL", "금속 상자", "metal", pMetal, Light("WP_R3_Metal")),
                    Item("WOOD", "나무 상자", "wood", pWood, Medium("WP_R3_Wood")),
                    Item("FOAM", "스티로폼 상자", "foam", pFoam, Heavy("WP_R3_Foam"))),
            };

            // ── lighting & room (bright, tidy institution; main color on the front wall + floor graphics)
            MuseumEnvironmentKit.ApplyGalleryLighting();
            var room = Group("Room");
            float depth = FrontZ - BackZ, cz = (FrontZ + BackZ) / 2f;
            MuseumEnvironmentKit.WorldBox("Floor", room, new Vector3(0, -0.05f, cz), new Vector3(RoomW, 0.1f, depth), floorMat, 1f);
            MuseumEnvironmentKit.WorldBox("Ceiling", room, new Vector3(0, RoomH + 0.05f, cz), new Vector3(RoomW, 0.1f, depth), MuseumEnvironmentKit.Mat("CeilingLight"), MuseumEnvironmentKit.CeilingTile);
            MuseumEnvironmentKit.WorldBox("Wall_Front", room, new Vector3(0, RoomH / 2, FrontZ + 0.1f), new Vector3(RoomW + 0.4f, RoomH, 0.2f), ivory, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Back", room, new Vector3(0, RoomH / 2, BackZ - 0.1f), new Vector3(RoomW + 0.4f, RoomH, 0.2f), ivory, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Left", room, new Vector3(-RoomW / 2 - 0.1f, RoomH / 2, cz), new Vector3(0.2f, RoomH, depth), ivory, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Right", room, new Vector3(RoomW / 2 + 0.1f, RoomH / 2, cz), new Vector3(0.2f, RoomH, depth), ivory, 1f);
            foreach (var (p, s) in new[] { (new Vector3(0, 0.07f, BackZ + 0.01f), new Vector3(RoomW, 0.14f, 0.02f)), (new Vector3(-RoomW / 2 + 0.01f, 0.07f, cz), new Vector3(0.02f, 0.14f, depth)), (new Vector3(RoomW / 2 - 0.01f, 0.07f, cz), new Vector3(0.02f, 0.14f, depth)) })
                NoCol(Box("GoldBand", room, p, s, gold));
            // Quiet architectural reveal, deliberately thin rather than a repeated wall texture.
            foreach(float side in new[]{-1f,1f})
                NoCol(MuseumEnvironmentKit.WorldBox("WallReveal", room, new Vector3(side*(RoomW/2-0.012f),0.015f,cz), new Vector3(0.012f,0.03f,depth),charcoal,1f));
            MuseumEnvironmentKit.Door("EntranceDoor", room, new Vector3(-1.6f, 0f, BackZ), 0f);
            // front wall: main-color field + department + shift status display
            NoCol(Box("DeptField", room, new Vector3(0, 2.2f, FrontZ - 0.02f), new Vector3(5.2f, 1.9f, 0.03f), gold));
            Text(room, "Dept", new Vector3(-0.6f, 3.03f, FrontZ - 0.04f), 3600, 140, MuseumUIBuilder.EnBold, 110, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "WEIGHT DISTRIBUTION DEPARTMENT");
            Text(room, "Motto", new Vector3(-0.6f, 2.88f, FrontZ - 0.04f), 3600, 80, MuseumUIBuilder.EnRegular, 56, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "WE SELL WHAT YOU FEEL.  ·  무게 유통 부서");
            Text(room, "DeptNo", new Vector3(2.15f, 3.03f, FrontZ - 0.04f), 700, 140, MuseumUIBuilder.Numeric, 93, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, "W-01");
            NoCol(Box("StatusDisplay", room, new Vector3(0, 2.36f, FrontZ - 0.05f), new Vector3(4.6f, 0.72f, 0.04f), charcoal));
            var ui = new GameObject("WeightUI").AddComponent<WeightUI>();
            var st = Canvas(room, "StatusCanvas", new Vector3(0, 2.36f, FrontZ - 0.075f), 4500, 700);
            ui.shiftStatus = T(st, MuseumUIBuilder.Numeric, 80, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 80, 40, 2200, 100);
            ui.currentOrder = T(st, MuseumUIBuilder.Numeric, 80, MuseumPalette.Weight, TextAlignmentOptions.TopLeft, 2300, 40, 2100, 100);
            ui.processed = T(st, MuseumUIBuilder.Numeric, 64, MuseumPalette.LightGray, TextAlignmentOptions.TopLeft, 80, 160, 2200, 80);
            var rule = MuseumUIBuilder.Img("Rule", st, MuseumPalette.Weight); MuseumUIBuilder.TopLeft(rule.rectTransform, 80, 270, 4340, 8);
            ui.task = T(st, MuseumUIBuilder.KrBold, 110, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 80, 310, 4340, 360);
            ui.task.textWrappingMode = TextWrappingModes.Normal;

            // floor zone graphics
            FloorLabel(room, "A · REGISTRATION", new Vector3(0, 0.006f, -0.55f));
            FloorLabel(room, "B · INBOUND", new Vector3(-1.25f, 0.006f, 0.15f));
            FloorLabel(room, "C · INSPECTION", new Vector3(-0.15f, 0.006f, 0.15f));
            FloorLabel(room, "D · PACKING", new Vector3(1.1f, 0.006f, 0.15f));
            FloorLabel(room, "E · RECORD", new Vector3(2.1f, 0.006f, -0.75f));
            NoCol(Box("WorkLine", room, new Vector3(0, 0.004f, 0.3f), new Vector3(3.4f, 0.004f, 0.04f), gold));

            // ── main workbench (one long bench, aisle in front for stick movement)
            var bench = Group("Workbench", room);
            float bz = (BenchZ0 + BenchZ1) / 2f, bd = BenchZ1 - BenchZ0;
            Box("Frame", bench, new Vector3(0, (Top - 0.04f) / 2f, bz), new Vector3(3.3f, Top - 0.04f, bd - 0.06f), gold);
            var top = Box("Top", bench, new Vector3(0, Top - 0.02f, bz), new Vector3(3.4f, 0.04f, bd), ivory);
            var supports = new List<Collider> { top.GetComponent<Collider>() };
            // thin lines + numbers dividing the functional areas
            foreach (float x in new[] { -0.85f, 0.6f }) NoCol(Box("Divider", bench, new Vector3(x, Top + 0.001f, bz), new Vector3(0.008f, 0.002f, bd), charcoal));

            // ── UNIT 01 INBOUND MACHINE
            var inbound = Group("UNIT01_Inbound", room);
            Box("Casing", inbound, new Vector3(-1.4f, 1.2f, 1.33f), new Vector3(0.56f, 0.62f, 0.5f), ivory);
            Box("Frame_L", inbound, new Vector3(-1.69f, 1.2f, 1.33f), new Vector3(0.03f, 0.62f, 0.52f), gold);
            Box("Frame_R", inbound, new Vector3(-1.11f, 1.2f, 1.33f), new Vector3(0.03f, 0.62f, 0.52f), gold);
            Box("Stand", inbound, new Vector3(-1.4f, 0.45f, 1.33f), new Vector3(0.4f, 0.9f, 0.36f), gold);
            NoCol(Box("Outlet", inbound, new Vector3(-1.4f, 0.99f, 1.079f), new Vector3(0.26f, 0.16f, 0.01f), black));
            var conveyor = Box("Conveyor", bench, new Vector3(-1.2f, Top + 0.006f, 0.84f), new Vector3(0.55f, 0.012f, 0.3f), gray);
            for (int i = 0; i < 7; i++) NoCol(Box("Roller", bench, new Vector3(-1.44f + i * 0.08f, Top + 0.013f, 0.84f), new Vector3(0.012f, 0.002f, 0.28f), charcoal));
            var outlet = new GameObject("InboundOutlet").transform; outlet.SetParent(inbound, false); outlet.localPosition = new Vector3(-1.38f, Top + 0.015f, 0.95f);
            Text(inbound, "UnitLabel", new Vector3(-1.4f, 1.47f, 1.079f), 520, 50, MuseumUIBuilder.EnBold, 30, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "WEIGHT / UNIT 01 · INBOUND");
            NoCol(Box("Screen", inbound, new Vector3(-1.4f, 1.27f, 1.079f), new Vector3(0.34f, 0.16f, 0.006f), charcoal));
            ui.inboundDisplay = Text(inbound, "InboundDisplay", new Vector3(-1.4f, 1.27f, 1.075f), 330, 150, MuseumUIBuilder.Numeric, 40, MuseumPalette.Ivory, TextAlignmentOptions.Center, "INBOUND\nSTANDBY");
            var inLamp = Lamp(inbound, new Vector3(-1.2f, 1.47f, 1.075f), lampOff);
            ui.inboundLamp = inLamp; ui.lampOff = lampOff; ui.lampOn = lampOn;

            // ── UNIT 02 INSPECTION TABLE: homes A/B/C + inspection slot
            var table = Group("UNIT02_Inspection", room);
            var homes = new WeightSlot[3];
            for (int i = 0; i < 3; i++)
            {
                homes[i] = Pad(table, $"Home_{"ABC"[i]}", new Vector3(HomeX[i], Top, HomeZ), gray, supports, WeightStation.Incoming, 0.22f);
                ui.homeLabels[i] = FlatText(table, $"HomeLabel_{"ABC"[i]}", new Vector3(HomeX[i] - 0.15f, Top + 0.002f, HomeZ), 120, 60, MuseumUIBuilder.EnBold, 44, MuseumPalette.Charcoal, "");
            }
            Text(table, "UnitLabel", new Vector3(-0.15f, Top - 0.2f, BenchZ0 - 0.002f), 700, 50, MuseumUIBuilder.EnBold, 32, MuseumPalette.Ivory, TextAlignmentOptions.Center, "WEIGHT / UNIT 02 · INSPECTION");

            // ── UNIT 03 ORDER TERMINAL (receipt) — behind the bench, eye height
            var term = Group("UNIT03_OrderTerminal", room);
            Box("Post", term, new Vector3(-0.15f, 0.5f, 1.35f), new Vector3(0.08f, 1.0f, 0.08f), gold);
            Box("Frame", term, new Vector3(-0.15f, 1.33f, 1.33f), new Vector3(1.24f, 0.86f, 0.05f), charcoal);
            NoCol(Box("Paper", term, new Vector3(-0.15f, 1.33f, 1.302f), new Vector3(1.12f, 0.76f, 0.006f), ivory));
            var rc = Canvas(term, "Receipt", new Vector3(-0.15f, 1.33f, 1.297f), 1100, 740);
            rc.parent.localRotation = Quaternion.identity;
            var gbar = MuseumUIBuilder.Img("Bar", rc, MuseumPalette.Weight); MuseumUIBuilder.TopLeft(gbar.rectTransform, 0, 0, 1100, 14);
            T(rc, MuseumUIBuilder.EnBold, 26, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, 40, 30, 700, 34).text = "WEIGHT / UNIT 03 · ORDER TERMINAL";
            ui.orderNo = T(rc, MuseumUIBuilder.Numeric, 64, MuseumPalette.Black, TextAlignmentOptions.TopLeft, 40, 70, 600, 80);
            ui.orderTitle = T(rc, MuseumUIBuilder.EnBold, 40, MuseumPalette.Weight, TextAlignmentOptions.TopRight, 560, 86, 500, 60);
            var r2 = MuseumUIBuilder.Img("Rule", rc, MuseumPalette.Black); MuseumUIBuilder.TopLeft(r2.rectTransform, 40, 160, 1020, 3);
            ui.request = T(rc, MuseumUIBuilder.KrBold, 40, MuseumPalette.Black, TextAlignmentOptions.TopLeft, 40, 178, 1020, 130); ui.request.textWrappingMode = TextWrappingModes.Normal;
            ui.quantity = T(rc, MuseumUIBuilder.KrRegular, 30, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, 40, 320, 1020, 44);
            var r3 = MuseumUIBuilder.Img("Rule2", rc, MuseumPalette.LightGray); MuseumUIBuilder.TopLeft(r3.rectTransform, 40, 372, 1020, 2);
            ui.inspection = T(rc, MuseumUIBuilder.Numeric, 32, MuseumPalette.Black, TextAlignmentOptions.TopLeft, 40, 388, 1020, 180);
            ui.delivery = T(rc, MuseumUIBuilder.Numeric, 40, MuseumPalette.Weight, TextAlignmentOptions.TopLeft, 40, 640, 1020, 60);

            // ── UNIT 04 SHIPPING MACHINE: box with LIGHT/MEDIUM/HEAVY compartments (center = single slot), conveyor into the machine
            var ship = Group("UNIT04_Shipping", room);
            Box("Casing", ship, new Vector3(2.0f, 0.75f, 0.72f), new Vector3(0.6f, 1.5f, 0.75f), ivory);
            Box("Frame", ship, new Vector3(2.0f, 1.52f, 0.72f), new Vector3(0.64f, 0.05f, 0.79f), gold);
            NoCol(Box("Mouth", ship, new Vector3(1.699f, Top + 0.12f, 0.72f), new Vector3(0.01f, 0.24f, 0.36f), black));
            NoCol(Box("ExitConveyor", bench, new Vector3(1.5f, Top + 0.006f, 0.72f), new Vector3(0.4f, 0.012f, 0.3f), gray));
            NoCol(Box("Screen", ship, new Vector3(2.0f, 1.25f, 0.344f), new Vector3(0.36f, 0.18f, 0.006f), charcoal));
            ui.shipDisplay = Text(ship, "ShipDisplay", new Vector3(2.0f, 1.25f, 0.34f), 350, 170, MuseumUIBuilder.Numeric, 40, MuseumPalette.Ivory, TextAlignmentOptions.Center, "SHIP\nWAITING");
            ui.shipLamp = Lamp(ship, new Vector3(2.22f, 1.42f, 0.34f), lampOff);
            Text(ship, "UnitLabel", new Vector3(2.0f, 1.42f, 0.344f), 400, 44, MuseumUIBuilder.EnBold, 26, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "WEIGHT / UNIT 04 · SHIP");
            // 포장 상자 = 최종 판단 제출. 한 칸, 큰 상자도 들어가는 안쪽 0.30 m. 상자 안에서 손을 놓아야 제출된다.
            var box = new GameObject("PackingBox").transform; box.SetParent(ship, false); box.localPosition = BoxPos;
            var boxMat = MuseumDeviceKit.Plastic("WT_Cardboard", Color.Lerp(MuseumPalette.Weight, MuseumPalette.Ivory, 0.45f), 0.1f);
            const float BW = 0.33f, BH = 0.10f;
            Box("Bottom", box, new Vector3(0, 0.006f, 0), new Vector3(BW, 0.012f, BW), boxMat);
            NoCol(Box("Wall_F", box, new Vector3(0, BH / 2, -BW / 2), new Vector3(BW, BH, 0.006f), boxMat));
            NoCol(Box("Wall_B", box, new Vector3(0, BH / 2, BW / 2), new Vector3(BW, BH, 0.006f), boxMat));
            NoCol(Box("Wall_L", box, new Vector3(-BW / 2, BH / 2, 0), new Vector3(0.006f, BH, BW), boxMat));
            NoCol(Box("Wall_R", box, new Vector3(BW / 2, BH / 2, 0), new Vector3(0.006f, BH, BW), boxMat));
            var lid = new GameObject("LidHinge").transform; lid.SetParent(box, false); lid.localPosition = new Vector3(0, BH, BW / 2);
            NoCol(Box("Lid", lid, new Vector3(0, 0.003f, -BW / 2), new Vector3(BW, 0.006f, BW), boxMat));
            lid.localRotation = Quaternion.Euler(-115f, 0, 0);   // open
            Text(box, "PackLabel", new Vector3(0, BH * 0.5f, -BW / 2 - 0.004f), 330, 90, MuseumUIBuilder.KrBold, 22, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "PACK\n<size=70%>가장 무거운 상품</size>");
            var packSlot = Socket(box, "PackSlot", new Vector3(0, 0.012f, 0), WeightStation.Pack, 0.15f);
            packSlot.releaseHeight = 0.2f;
            var single = Group("PackMarker", box);
            NoCol(Box("Mark", single, new Vector3(0, 0.013f, 0), new Vector3(0.24f, 0.002f, 0.24f), Sig(MuseumPalette.Signal.Green)));
            ui.shipSingleMarker = single.gameObject;
            supports.Add(box.Find("Bottom").GetComponent<Collider>());

            // ── physical buttons on the bench front (blue INBOUND, red RESET, yellow INSPECT, green SHIP)
            var click = Clip("sfx_click"); var deny = Clip("sfx_deny");
            var btnRoot = Group("Buttons", room);
            var bReset = MuseumDeviceKit.RoundButton(btnRoot, "RESET", new Vector3(-0.85f, Top, ButtonZ), Quaternion.identity, MuseumPalette.SignalRed, "Red", "RESET", "↺", click, deny, 0.07f);
            var bInspector = MuseumDeviceKit.RoundButton(btnRoot, "INSPECTOR", new Vector3(0.45f, Top, ButtonZ), Quaternion.identity, MuseumPalette.SignalYellow, "Yellow", "INSPECTOR", "▶", click, deny);

            // ── UNIT 05 RECORD UNIT (ZONE E, right side, faces the aisle)
            var kiosk = new GameObject("UNIT05_Record").transform; kiosk.SetParent(room, false);
            kiosk.localPosition = new Vector3(2.55f, 0, -0.6f); kiosk.localRotation = Quaternion.Euler(0, 90f, 0);
            Box("Body", kiosk, new Vector3(0, 0.78f, 0), new Vector3(0.56f, 1.56f, 0.4f), ivory);
            Box("Frame_L", kiosk, new Vector3(-0.29f, 0.78f, 0), new Vector3(0.03f, 1.56f, 0.42f), gold);
            Box("Frame_R", kiosk, new Vector3(0.29f, 0.78f, 0), new Vector3(0.03f, 1.56f, 0.42f), gold);
            NoCol(Box("Screen", kiosk, new Vector3(0, 1.3f, -0.201f), new Vector3(0.46f, 0.32f, 0.006f), charcoal));
            var rec = kiosk.gameObject.AddComponent<WeightRecordUnit>();
            rec.screen = Text(kiosk, "ScreenText", new Vector3(0, 1.3f, -0.206f), 440, 300, MuseumUIBuilder.KrBold, 24, MuseumPalette.Ivory, TextAlignmentOptions.Center, "");
            rec.screen.textWrappingMode = TextWrappingModes.Normal;
            rec.lamp = Lamp(kiosk, new Vector3(0.2f, 1.5f, -0.205f), lampOff); rec.lampOff = lampOff; rec.lampOn = lampOn;
            Text(kiosk, "UnitLabel", new Vector3(-0.04f, 1.5f, -0.206f), 380, 40, MuseumUIBuilder.EnBold, 22, MuseumPalette.Charcoal, TextAlignmentOptions.MidlineLeft, "WEIGHT / UNIT 05 · RECORD");
            NoCol(Box("Outlet", kiosk, new Vector3(0, 0.98f, -0.2f), new Vector3(0.26f, 0.02f, 0.012f), black));
            var card = new GameObject("RecordCard").transform; card.SetParent(kiosk, false);
            NoCol(Box("Paper", card, new Vector3(0, 0, -0.15f), new Vector3(0.2f, 0.003f, 0.3f), ivory));
            var rcard = MuseumUIBuilder.BuildRecordCard(card, MuseumPalette.Weight);
            rcard.transform.localPosition = new Vector3(0, 0.0025f, -0.15f); rcard.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            var ccol = card.gameObject.AddComponent<BoxCollider>(); ccol.center = new Vector3(0, 0, -0.15f); ccol.size = new Vector3(0.2f, 0.01f, 0.3f);
            var crb = card.gameObject.AddComponent<Rigidbody>(); crb.isKinematic = true; crb.useGravity = false;
            var grab = card.gameObject.AddComponent<MuseumOfLies.Common.MuseumGrabInteractable>(); grab.throwOnDetach = false; grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
            rec.card = card; rec.record = rcard; rec.cardHidden = new Vector3(0, 0.98f, 0.12f); rec.cardShown = new Vector3(0, 0.98f, -0.11f);
            card.localPosition = rec.cardHidden;
            rec.completeButton = MuseumDeviceKit.RoundButton(kiosk, "COMPLETE", new Vector3(0.16f, 0.86f, -0.205f), Quaternion.Euler(-90f, 0, 0), MuseumPalette.SignalGreen, "Green", "관람 완료", "✓", click, deny, 0.08f);
            rec.source = kiosk.gameObject.AddComponent<AudioSource>(); rec.source.playOnAwake = false; rec.source.spatialBlend = 1f; rec.printClip = Clip("sfx_print");

            // ── XR rig (left stick walk + right stick snap turn) and systems
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab));
            origin.transform.SetPositionAndRotation(new Vector3(0, 0, -0.05f), Quaternion.identity);
            new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
            var systems = Group("Weight Systems");
            var rig = systems.gameObject.AddComponent<XRRig>();
            rig.origin = origin.transform; rig.locomotion = XRRig.LocomotionMode.LeftStickWalk;
            rig.Resolve();
            var stock = Group("Runtime Stock");

            // ── UI panels (ZONE A)
            var uiRoot = Group("UI");
            var instr = Place<InstructionPanel>("UI_ExhibitionIntro", uiRoot, new Vector3(0, 1.5f, 1.15f));
            var choice = MuseumUIBuilder.BuildChoicePanel(uiRoot, new Vector3(0, 1.5f, 1.15f), MuseumPalette.Weight);
            choice.gameObject.SetActive(false);
            var exitHold = Place<Transform>("UI_ExitHold", uiRoot, new Vector3(-1.75f, 1.0f, 0.3f));
            exitHold.rotation = Quaternion.Euler(30f, -35f, 0);

            // ── game
            var game = systems.gameObject.AddComponent<WeightGame>();
            game.orders = orders;
            game.homes = homes; game.packSlot = packSlot;
            game.shippingBox = box; game.boxLid = lid; game.shipTravel = new Vector3(1.0f, 0, 0);
            game.supportSurfaces = supports.ToArray(); game.stock = stock;
            game.inspectorButton = bInspector; game.resetButton = bReset;
            game.ui = ui; ui.transform.SetParent(systems, false);
            game.intro = instr; game.choice = choice; game.recordUnit = rec;
            game.exitProgress = exitHold.GetComponentInChildren<MuseumProgressBar>();
            game.labelFont = MuseumUIBuilder.EnBold;
            game.rig = rig;
            game.researchBaseline = research;
            game.benchParts = new[] { top.transform, table };
            BuildHandVisuals(game);
            game.sfx = systems.gameObject.AddComponent<AudioSource>(); game.sfx.playOnAwake = false; game.sfx.spatialBlend = 0f; game.sfx.volume = 0.7f;
            game.arrivalClip = Clip("arrival"); game.scanClip = Clip("sfx_scan"); game.packClip = Clip("pack"); game.shipClip = Clip("ship"); game.conveyorClip = Clip("sfx_conveyor");

            MuseumNarrativeKit.AddDialogueSystem();
            var bridge = systems.gameObject.AddComponent<ExhibitionFlow>();
            bridge.exhibitionId = "Weight";
            bridge.issuer = MuseumNarrativeKit.AddIssuer(null, new Vector3(0.8f, 1.05f, 0.6f), null);
            EditorSceneManager.SaveScene(scene, ScenePath);
            MuseumEnvironmentKit.BakeProbe("ReflectionProbe", new Vector3(0, RoomH / 2, cz), new Vector3(RoomW, RoomH, depth), Hall + "Weight_Reflection.exr");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log("[Museum] Weight scene built (spec layout): " + ScenePath);
        }

        // ───────────── products / orders ─────────────

        static WeightOrderData.Product Item(string id, string display, string material, WeightCube prefab, WeightProfile profile) =>
            new WeightOrderData.Product { objectId = id, displayName = display, materialName = material, prefab = prefab, profile = profile, movementRatio = profile.movementGain, units = 0 };

        /// <summary>상품 상자: 기본 큐브(면마다 0–1 UV → 재질 텍스처가 한 면에 한 장). 이미 있으면 크기·재질만 갱신 (GUID 유지).</summary>
        static WeightCube Crate(string key, WeightProductType type, float size, Material mat, string sound)
        {
            string path = Hall + "Prefabs/Spec/" + key + ".prefab";
            if (AssetDatabase.LoadAssetAtPath<WeightCube>(path))
            {
                var contents = PrefabUtility.LoadPrefabContents(path);
                var b = contents.transform.Find("Body");
                if (b) { b.localScale = Vector3.one * size; b.GetComponent<Renderer>().sharedMaterial = mat; }
                var c = contents.GetComponent<WeightCube>(); c.halfSize = Vector3.one * (size / 2f); c.productType = type; c.maxTravel = 2.5f;
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                PrefabUtility.UnloadPrefabContents(contents);
                return AssetDatabase.LoadAssetAtPath<WeightCube>(path);
            }
            var root = new GameObject(key);
            var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.mass = 1f; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube); body.name = "Body";
            body.transform.SetParent(root.transform, false); body.transform.localScale = Vector3.one * size;
            body.GetComponent<Renderer>().sharedMaterial = mat;
            var cube = root.AddComponent<WeightCube>();
            cube.productType = type; cube.objectName = key; cube.halfSize = Vector3.one * (size / 2f);
            cube.maxTravel = 2.5f;   // 작업대 끝에서 포장 상자까지 팔을 뻗어도 추적 이상으로 취소되지 않게 (스틱 이동은 원래 제외)
            var a = root.AddComponent<AudioSource>(); a.playOnAwake = false; a.spatialBlend = 1f; a.minDistance = 0.3f; a.maxDistance = 6f; a.volume = 0.6f;
            cube.feedback = a;
            cube.grabClip = Clip("sfx_grab_" + sound); cube.placeClip = Clip("sfx_place_" + sound);   // 같은 소리 — 무게는 프로필이 결정
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<WeightCube>();
            Object.DestroyImmediate(root);
            return prefab;
        }

        const int RoundSpecVersion = 3;   // 3 = 3라운드 (크기 · 재질 · 복합)

        static WeightOrderData Round(string file, int round, string title, string request, params WeightOrderData.Product[] products)
        {
            string path = Hall + "Data/Spec/" + file + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<WeightOrderData>(path);
            if (existing && existing.specVersion >= RoundSpecVersion) return existing;   // keep tuned data
            var o = existing ? existing : ScriptableObject.CreateInstance<WeightOrderData>();
            o.specVersion = RoundSpecVersion;
            o.stage = WeightStage.Round; o.round = round; o.orderId = $"R{round:00}"; o.title = title; o.request = request; o.goal = "";
            o.shipCount = 1; o.shuffle = true; o.identical = false; o.rule = WeightRule.Any;
            o.minimumItems = o.maximumItems = 1; o.products = products;
            if (existing) EditorUtility.SetDirty(o); else AssetDatabase.CreateAsset(o, path);
            return o;
        }

        static WeightProfile Profile(string name, WeightClass c, float gain, float lift, float speed, float accel, float decel, float inertia, float rot, float maxOffset,
            float twoHand, bool dragOnly, float drag, float hapticAmp, float hapticDur, string sound, float pitch, float volume, float sink, float bench)
        {
            string path = Hall + "Data/Profiles/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<WeightProfile>(path);
            if (existing) return existing;   // keep device-tuned values
            var p = ScriptableObject.CreateInstance<WeightProfile>();
            p.weightClass = c; p.movementGain = gain; p.liftResistanceDistance = lift; p.maxFollowSpeed = speed; p.acceleration = accel; p.deceleration = decel;
            p.inertiaStrength = inertia; p.rotationFollow = rot; p.maxHandOffset = maxOffset; p.twoHandMultiplier = twoHand; p.oneHandDragOnly = dragOnly; p.dragResistance = drag;
            p.hapticAmplitude = hapticAmp; p.hapticDuration = hapticDur; p.impactAudioClip = Clip("sfx_place_" + sound); p.grabAudioClip = Clip("sfx_grab_" + sound);
            p.impactPitch = pitch; p.impactVolume = volume; p.platformSink = sink; p.benchImpact = bench;
            AssetDatabase.CreateAsset(p, path);
            return p;
        }

        // ───────────── geometry / UI helpers ─────────────

        static WeightSlot Pad(Transform parent, string name, Vector3 pos, Material mat, List<Collider> supports, WeightStation station, float size)
        {
            var pad = Box(name, parent, pos + new Vector3(0, 0.005f, 0), new Vector3(size, 0.01f, size), mat);
            supports.Add(pad.GetComponent<Collider>());
            var s = new GameObject("Socket").AddComponent<WeightSlot>();
            s.transform.SetParent(pad.transform, false); s.transform.localPosition = new Vector3(0, 0.005f, 0);
            s.station = station; s.radius = 0.12f;
            return s;
        }

        static WeightSlot Socket(Transform parent, string name, Vector3 local, WeightStation station, float radius)
        {
            var s = new GameObject(name).AddComponent<WeightSlot>();
            s.transform.SetParent(parent, false); s.transform.localPosition = local;
            s.station = station; s.radius = radius;
            return s;
        }

        static Renderer Lamp(Transform parent, Vector3 pos, Material off)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder); go.name = "Lamp";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90f, 0, 0); go.transform.localScale = new Vector3(0.05f, 0.008f, 0.05f);
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = off;
            return r;
        }

        static void FloorLabel(Transform parent, string text, Vector3 pos)
        {
            var t = FlatText(parent, "Floor_" + text, pos, 900, 90, MuseumUIBuilder.EnBold, 56, MuseumPalette.Weight, text);
            t.characterSpacing = 4;
        }

        static TextMeshProUGUI FlatText(Transform parent, string name, Vector3 pos, float w, float h, TMP_FontAsset font, float size, Color c, string text)
        {
            var t = Text(parent, name, pos, w, h, font, size, c, TextAlignmentOptions.Center, text);
            t.transform.parent.localRotation = Quaternion.Euler(90f, 0, 0);
            return t;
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

        static RectTransform Canvas(Transform parent, string name, Vector3 pos, float w, float h)
        {
            var rt = MuseumUIBuilder.WorldCanvas(name, w, h, false);
            rt.SetParent(parent, false); rt.localPosition = pos; rt.localRotation = Quaternion.identity;
            return rt;
        }

        static TextMeshProUGUI T(RectTransform parent, TMP_FontAsset font, float size, Color c, TextAlignmentOptions al, float x, float y, float w, float h)
        {
            var t = MuseumUIBuilder.Text("Text", parent, font, size, c, al, "");
            MuseumUIBuilder.TopLeft(t.rectTransform, x, y, w, h);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
            => MuseumEnvironmentKit.MachineBox(name, parent, pos, size, mat, true);

        static GameObject NoCol(GameObject go) { var c = go.GetComponent<Collider>(); if (c) Object.DestroyImmediate(c); return go; }

        static Transform Group(string name, Transform parent = null)
        {
            var t = new GameObject(name).transform;
            if (parent) t.SetParent(parent, false);
            return t;
        }

        internal static void BuildHandVisuals(WeightGame game)
        {
            game.rig.Resolve();

            Transform Build(Transform controller, bool isLeft)
            {
                string side = isLeft ? "Left" : "Right";
                var controllerVisual = Find(controller, side + " Controller Visual");
                if (controllerVisual) controllerVisual.gameObject.SetActive(false);

                // 공통 손 (ABILITY 기준 모델·외곽선 재질) — 컨트롤러 자식, 오프셋 0
                if (MuseumHandKit.Prefab(isLeft) == null) MuseumHandKit.Build();
                var hand = (VirtualHand)PrefabUtility.InstantiatePrefab(MuseumHandKit.Prefab(isLeft), controller);
                hand.source = controller; hand.isLeft = isLeft;
                hand.transform.localPosition = Vector3.zero; hand.transform.localRotation = Quaternion.identity;
                // Weight correction moves only the model. Tracking, grab, poke and rays stay on the controller.
                return hand.transform.Find("Model");
            }

            game.leftVisual = Build(game.rig.leftHand, true);
            game.rightVisual = Build(game.rig.rightHand, false);
        }

        static Transform Find(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        static T Place<T>(string prefab, Transform parent, Vector3 pos) where T : Component
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(UIPrefab(prefab), parent);
            go.transform.position = pos;
            return go.GetComponent<T>();
        }

        static void Folder(string sub)
        {
            var parts = sub.Split('/');
            string cur = Hall.TrimEnd('/');
            foreach (var p in parts) { if (!AssetDatabase.IsValidFolder(cur + "/" + p)) AssetDatabase.CreateFolder(cur, p); cur += "/" + p; }
        }

        static void AddToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (list.Any(s => s.path == path)) return;
            int hub = list.FindIndex(s => s.path.Contains("00_CentralHall"));
            list.Insert(hub >= 0 ? hub + 1 : list.Count, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
