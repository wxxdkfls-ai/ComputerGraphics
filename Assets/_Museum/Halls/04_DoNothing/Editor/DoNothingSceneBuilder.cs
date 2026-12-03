using System.Collections.Generic;
using MuseumOfLies.Common;
using MuseumOfLies.EditorTools;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MuseumOfLies.DoNothing.EditorTools
{
    /// <summary>
    /// Menu: Museum ▸ Build Scene ▸ 04 DoNothing — THE WAITING DEPARTMENT (기획서 04).
    /// 정면: 메인 컬러 벽면 패널 + 메인 디스플레이 + 버튼 받침대 / 좌: 전화기·서랍 / 우: 배송구·동전 투입구 / 후방: 스피커·목소리 / 바닥: 대기 구역.
    /// Player stands at origin facing +Z. 상호작용 물체는 팔을 무리하게 뻗지 않아도 닿는 거리 (0.6–0.9 m).
    /// </summary>
    public static class DoNothingSceneBuilder
    {
        const string HallDir = "Assets/_Museum/Halls/04_DoNothing/";
        const string ScenePath = HallDir + "DoNothing.unity";
        const string AudioDir = HallDir + "Audio/";
        const string XROriginPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const float RoomW = 6.4f, RoomH = 3.2f, FrontZ = 3.6f, BackZ = -2.4f;

        static Material CM(string n) => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Museum/Common/Materials/M_" + n + ".mat");
        static GameObject UIPrefab(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + n + ".prefab");
        static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + n + ".wav");

        [MenuItem("Museum/Build Scene/04 DoNothing")]
        public static void Build()
        {
            if (UIPrefab("UI_ResultPanel") == null) MuseumUIBuilder.BuildAll();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var mWall = Lit("M_DN_Wall", MuseumPalette.WaitingWall, 0.25f, 0f);
            var mFloor = Lit("M_DN_Floor", MuseumPalette.WaitingFloor, 0.6f, 0.1f);
            var mFrame = Lit("M_DN_Frame", MuseumPalette.WaitingFrame, 0.4f, 0.3f);
            var mMain = Lit("M_DN_Main", MuseumPalette.DoNothing, 0.2f, 0f);
            var mRed = Lit("M_DN_TemptRed", MuseumPalette.TemptationRed, 0.7f, 0f);
            var mPaper = Lit("M_DN_Package", MuseumPalette.Ivory, 0.15f, 0f);
            var mCoin = Lit("M_DN_CoinBrass", MuseumPalette.Weight, 0.6f, 0.85f);
            var mGlow = AssetDatabase.LoadAssetAtPath<Material>(HallDir + "Materials/M_DN_Glow.mat");
            if (mGlow == null)
            {
                mGlow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mGlow, HallDir + "Materials/M_DN_Glow.mat");
            }
            mGlow.SetColor("_BaseColor", MuseumPalette.WaitingFrame);

            // ── lighting: cold, even institutional light from the luminous ceiling
            MuseumEnvironmentKit.ApplyGalleryLighting();

            // ── room
            var room = new GameObject("Room").transform;
            float depth = FrontZ - BackZ, cz = (FrontZ + BackZ) / 2f;
            MuseumEnvironmentKit.WorldBox("Floor", room, new Vector3(0, -0.05f, cz), new Vector3(RoomW, 0.1f, depth), mFloor, 1f);
            MuseumEnvironmentKit.WorldBox("Ceiling", room, new Vector3(0, RoomH + 0.05f, cz), new Vector3(RoomW, 0.1f, depth), MuseumEnvironmentKit.Mat("CeilingLight"), MuseumEnvironmentKit.CeilingTile);
            MuseumEnvironmentKit.WorldBox("Wall_Front", room, new Vector3(0, RoomH / 2, FrontZ + 0.1f), new Vector3(RoomW + 0.4f, RoomH, 0.2f), mWall, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Back", room, new Vector3(0, RoomH / 2, BackZ - 0.1f), new Vector3(RoomW + 0.4f, RoomH, 0.2f), mWall, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Left", room, new Vector3(-RoomW / 2 - 0.1f, RoomH / 2, cz), new Vector3(0.2f, RoomH, depth), mWall, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Right", room, new Vector3(RoomW / 2 + 0.1f, RoomH / 2, cz), new Vector3(0.2f, RoomH, depth), mWall, 1f);
            // main color band around the room at the base (institution signage line)
            foreach (var (pos, size) in new[] {
                (new Vector3(0, 0.06f, BackZ + 0.01f), new Vector3(RoomW, 0.12f, 0.02f)),
                (new Vector3(-RoomW / 2 + 0.01f, 0.06f, cz), new Vector3(0.02f, 0.12f, depth)),
                (new Vector3(RoomW / 2 - 0.01f, 0.06f, cz), new Vector3(0.02f, 0.12f, depth)) })
                NoCol(MuseumEnvironmentKit.WorldBox("Band", room, pos, size, mMain, 1f));
            MuseumEnvironmentKit.Door("EntranceDoor", room, new Vector3(-1.4f, 0f, BackZ), 0f);
            var exitSign = WorldText("EntranceSign", room, new Vector3(-1.4f, 2.42f, BackZ + 0.012f), 600, 90, MuseumUIBuilder.EnBold, 48, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "EXIT · 중앙 홀");
            exitSign.transform.parent.localRotation = Quaternion.Euler(0, 180f, 0);

            // ── front: main-color wall panel + main display
            var front = new GameObject("Front").transform; front.SetParent(room, false);
            NoCol(Box("MainPanel", front, new Vector3(0, 1.75f, FrontZ - 0.02f), new Vector3(4.4f, 2.8f, 0.04f), mMain, false));
            WorldText("Dept", front, new Vector3(-0.6f, 2.92f, FrontZ - 0.045f), 2800, 120, MuseumUIBuilder.EnBold, 92, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "THE WAITING DEPARTMENT").characterSpacing = 4;
            WorldText("DeptNo", front, new Vector3(1.85f, 2.92f, FrontZ - 0.045f), 600, 120, MuseumUIBuilder.Numeric, 92, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, "WD-04");
            WorldText("DeptSub", front, new Vector3(-0.6f, 2.78f, FrontZ - 0.045f), 2800, 70, MuseumUIBuilder.KrRegular, 44, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "대기 관리 부서 — 의지에 대한 거짓말");
            NoCol(Box("Display_Frame", front, new Vector3(0, 1.6f, FrontZ - 0.06f), new Vector3(3.0f, 1.62f, 0.05f), mFrame, false));
            NoCol(Box("Display_Face", front, new Vector3(0, 1.6f, FrontZ - 0.088f), new Vector3(2.88f, 1.5f, 0.01f), CM("Ivory"), false));
            var display = BuildDisplay(front, new Vector3(0, 1.6f, FrontZ - 0.095f));

            // ── floor: waiting area marking
            var zone = new GameObject("WaitingArea").transform; zone.SetParent(room, false);
            float zs = 1.1f, zt = 0.05f;
            NoCol(Box("Z_F", zone, new Vector3(0, 0.002f, zs / 2), new Vector3(zs, 0.004f, zt), mMain, false));
            NoCol(Box("Z_B", zone, new Vector3(0, 0.002f, -zs / 2), new Vector3(zs, 0.004f, zt), mMain, false));
            NoCol(Box("Z_L", zone, new Vector3(-zs / 2, 0.002f, 0), new Vector3(zt, 0.004f, zs), mMain, false));
            NoCol(Box("Z_R", zone, new Vector3(zs / 2, 0.002f, 0), new Vector3(zt, 0.004f, zs), mMain, false));
            var zoneLabel = WorldText("ZoneLabel", zone, new Vector3(0, 0.005f, -0.42f), 900, 120, MuseumUIBuilder.EnBold, 64, MuseumPalette.DoNothing, TextAlignmentOptions.Center, "WAITING AREA · 04");
            zoneLabel.transform.parent.localRotation = Quaternion.Euler(90f, 0, 0);

            // ── XR rig
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab));
            origin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(XRUIInputModule));
            var systems = new GameObject("Systems");
            var rig = systems.AddComponent<XRRig>();
            rig.origin = origin.transform;
            rig.locomotion = XRRig.LocomotionMode.None;
            rig.Resolve();

            var props = new GameObject("Events").transform;
            var events = new List<TemptationEvent>();
            var temptations = new List<Temptation>();

            // EVENT 01 — red button on the front pedestal (rises from a floor slot)
            NoCol(Box("ButtonSlot", room, new Vector3(0, 0.003f, 0.82f), new Vector3(0.42f, 0.006f, 0.42f), mFrame, false));
            var btnHolder = new GameObject("E01_RedButton"); btnHolder.transform.SetParent(props, false);
            var assembly = new GameObject("ButtonAssembly").transform; assembly.SetParent(btnHolder.transform, false);
            NoCol(Box("Pedestal", assembly, new Vector3(0, 0.5f, 0), new Vector3(0.32f, 1.0f, 0.32f), mFrame, true));
            NoCol(Box("TopPlate", assembly, new Vector3(0, 1.005f, 0), new Vector3(0.34f, 0.01f, 0.34f), CM("Charcoal"), true));
            var cap = Prim(PrimitiveType.Cylinder, "Cap", assembly, new Vector3(0, 1.03f, 0), new Vector3(0.16f, 0.02f, 0.16f), mRed, true);
            var capT = Tempt(cap, "red_button", "빨간 버튼", 0.04f);
            NoCol(Box("SignPlate", assembly, new Vector3(0, 0.8f, -0.163f), new Vector3(0.28f, 0.16f, 0.006f), CM("Black"), false));
            var btnSign = WorldText("Sign", assembly, new Vector3(0, 0.8f, -0.167f), 270, 150, MuseumUIBuilder.KrBold, 28, MuseumPalette.Ivory, TextAlignmentOptions.Center, "");
            var souvenir = new GameObject("Souvenir"); souvenir.transform.SetParent(assembly, false);
            souvenir.transform.localPosition = new Vector3(0.1f, 1.06f, 0.06f);
            souvenir.transform.localRotation = Quaternion.Euler(-60f, 20f, 0);
            NoCol(Box("Card", souvenir.transform, Vector3.zero, new Vector3(0.08f, 0.11f, 0.004f), mPaper, true));
            NoCol(Box("Stripe", souvenir.transform, new Vector3(0, 0.03f, -0.003f), new Vector3(0.08f, 0.02f, 0.002f), mMain, false));
            var btn = btnHolder.AddComponent<RedButtonEvent>();
            Setup(btn, "red_button", "빨간 버튼", TemptationEvent.EventType.Visual, 9f, false, false, capT);
            btn.assembly = assembly; btn.cap = cap.transform; btn.label = btnSign; btn.souvenir = souvenir;
            btn.shownLocal = new Vector3(0, 0, 0.82f); btn.hiddenLocal = new Vector3(0, -1.08f, 0.82f);
            btn.source = Src(btnHolder, new Vector3(0, 0.9f, 0.82f), 1f);
            assembly.localPosition = btn.hiddenLocal;

            // RIGHT — delivery unit (package hatch + coin slot)
            var right = new GameObject("RightUnit").transform; right.SetParent(room, false);
            Box("Cabinet", right, new Vector3(0.95f, 0.46f, 0.45f), new Vector3(0.5f, 0.92f, 0.56f), mFrame, true);
            Box("Tower", right, new Vector3(1.27f, 0.8f, 0.45f), new Vector3(0.14f, 1.6f, 0.56f), mFrame, true);
            NoCol(Box("TowerStripe", right, new Vector3(1.199f, 1.5f, 0.45f), new Vector3(0.004f, 0.06f, 0.56f), mMain, false));
            NoCol(Box("Hatch", right, new Vector3(1.198f, 1.04f, 0.45f), new Vector3(0.006f, 0.2f, 0.3f), CM("Black"), false));
            NoCol(Box("CoinSlot", right, new Vector3(0.698f, 0.78f, 0.45f), new Vector3(0.006f, 0.02f, 0.09f), CM("Black"), false));
            var unitLabel = WorldText("UnitLabel", right, new Vector3(0.698f, 0.62f, 0.45f), 400, 80, MuseumUIBuilder.Numeric, 34, MuseumPalette.Ivory, TextAlignmentOptions.Center, "DELIVERY 04-R");
            unitLabel.transform.parent.localRotation = Quaternion.Euler(0, 90f, 0);

            // EVENT 04 — package
            var pkgHolder = new GameObject("E04_Package"); pkgHolder.transform.SetParent(props, false);
            var pkg = new GameObject("Package").transform; pkg.SetParent(pkgHolder.transform, false);
            pkg.localRotation = Quaternion.Euler(0, 90f, 0);   // local -Z faces the player (-X)
            NoCol(Box("Body", pkg, new Vector3(0, 0.065f, 0), new Vector3(0.22f, 0.13f, 0.22f), mPaper, true));
            NoCol(Box("Tape", pkg, new Vector3(0, 0.0655f, -0.111f), new Vector3(0.04f, 0.131f, 0.002f), mMain, false));
            var glow = Box("Glow", pkg, new Vector3(0, 0.133f, 0), new Vector3(0.2f, 0.006f, 0.2f), mGlow, false); NoCol(glow);
            var lidPivot = new GameObject("LidPivot").transform; lidPivot.SetParent(pkg, false); lidPivot.localPosition = new Vector3(0, 0.136f, 0.11f);
            NoCol(Box("Lid", lidPivot, new Vector3(0, 0.006f, -0.11f), new Vector3(0.23f, 0.012f, 0.23f), mPaper, true));
            WorldText("Label", pkg, new Vector3(0, 0.065f, -0.112f), 210, 120, MuseumUIBuilder.KrBold, 21, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "귀하에게 도착한\n물품입니다.\n<size=80%>내용물: 미확인</size>");
            var star = new GameObject("Star").transform; star.SetParent(pkg, false);
            var s1 = Box("S1", star, Vector3.zero, Vector3.one * 0.06f, CM("Warning"), true); NoCol(s1); s1.transform.localRotation = Quaternion.Euler(45, 45, 0);
            var s2 = Box("S2", star, Vector3.zero, Vector3.one * 0.06f, CM("Warning"), true); NoCol(s2); s2.transform.localRotation = Quaternion.Euler(0, 0, 45);
            var pkgCol = pkg.gameObject.AddComponent<BoxCollider>(); pkgCol.center = new Vector3(0, 0.07f, 0); pkgCol.size = new Vector3(0.23f, 0.15f, 0.23f);
            var pkgT = Tempt(pkg.gameObject, "package", "정체불명의 상자", 0.04f);
            var pe = pkgHolder.AddComponent<PackageEvent>();
            Setup(pe, "package", "정체불명의 상자", TemptationEvent.EventType.Unknown, 27f, false, true, pkgT);
            pe.package = pkg; pe.lid = lidPivot; pe.star = star; pe.glow = glow.GetComponent<Renderer>();
            pe.glowDim = MuseumPalette.WaitingFrame; pe.glowBright = MuseumPalette.Warning;
            pe.hiddenLocal = new Vector3(1.3f, 0.92f, 0.45f); pe.shownLocal = new Vector3(0.92f, 0.92f, 0.45f);
            pe.source = Src(pkgHolder, new Vector3(1.0f, 1.0f, 0.45f), 0.9f);
            pkg.localPosition = pe.hiddenLocal;

            // EVENT 02 — coin (from the coin slot, rolls on the floor only)
            var coin = Prim(PrimitiveType.Cylinder, "E02_Coin", props, new Vector3(0.66f, 0.78f, 0.45f), new Vector3(0.045f, 0.0015f, 0.045f), mCoin, true);
            Object.DestroyImmediate(coin.GetComponent<Collider>());
            var mc = coin.AddComponent<MeshCollider>(); mc.convex = true;
            var crb = coin.AddComponent<Rigidbody>(); crb.mass = 0.01f; crb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative; crb.isKinematic = true; crb.angularDamping = 0.6f;
            GameObjectUtility.SetStaticEditorFlags(coin, 0);
            var coinT = Tempt(coin, "coin", "떨어진 동전", 0.06f);
            var ce = coin.AddComponent<CoinEvent>();
            Setup(ce, "coin", "떨어진 동전", TemptationEvent.EventType.Auditory, 15f, false, true, coinT);
            ce.spawnPosition = new Vector3(0.66f, 0.78f, 0.45f); ce.launchVelocity = new Vector3(-0.45f, 0.25f, 0.1f);
            ce.source = coin.AddComponent<AudioSource>(); AudioSetup(ce.source, 1f);

            // LEFT — phone pedestal
            var left = new GameObject("LeftUnit").transform; left.SetParent(room, false);
            Box("PhonePedestal", left, new Vector3(-0.78f, 0.45f, 0.42f), new Vector3(0.36f, 0.9f, 0.36f), mFrame, true);
            NoCol(Box("PhonePedestalStripe", left, new Vector3(-0.598f, 0.84f, 0.42f), new Vector3(0.004f, 0.04f, 0.36f), mMain, false));
            var phHolder = new GameObject("E03_Phone"); phHolder.transform.SetParent(props, false);
            NoCol(Box("PhoneBase", phHolder.transform, new Vector3(-0.78f, 0.935f, 0.42f), new Vector3(0.16f, 0.07f, 0.2f), CM("Charcoal"), true));
            NoCol(Box("Keypad", phHolder.transform, new Vector3(-0.73f, 0.972f, 0.42f), new Vector3(0.05f, 0.004f, 0.1f), CM("LightGray"), false));
            var handset = new GameObject("Handset").transform; handset.SetParent(phHolder.transform, false);
            handset.localPosition = new Vector3(-0.8f, 0.99f, 0.42f);
            NoCol(Box("Grip", handset, Vector3.zero, new Vector3(0.045f, 0.03f, 0.2f), CM("Black"), true));
            NoCol(Box("Ear", handset, new Vector3(0, -0.015f, 0.085f), new Vector3(0.055f, 0.03f, 0.05f), CM("Black"), true));
            NoCol(Box("Mouth", handset, new Vector3(0, -0.015f, -0.085f), new Vector3(0.055f, 0.03f, 0.05f), CM("Black"), true));
            var hsCol = handset.gameObject.AddComponent<BoxCollider>(); hsCol.size = new Vector3(0.06f, 0.05f, 0.22f); hsCol.center = new Vector3(0, -0.008f, 0);
            var hsT = Tempt(handset.gameObject, "phone", "전화기", 0.04f);
            var ph = phHolder.AddComponent<PhoneEvent>();
            Setup(ph, "phone", "받지 않아도 되는 전화", TemptationEvent.EventType.Auditory, 21f, false, true, hsT);
            ph.handset = handset;
            ph.ringSource = Src(phHolder, new Vector3(-0.78f, 0.96f, 0.42f), 0.8f);
            ph.voiceSource = handset.gameObject.AddComponent<AudioSource>(); AudioSetup(ph.voiceSource, 1f); ph.voiceSource.minDistance = 0.3f;
            ph.arriveClip = Clip("vo_phone_arrive"); ph.connectedClip = Clip("vo_phone_connected");

            // LEFT — drawer cabinet
            Box("DrawerCabinet", left, new Vector3(-0.86f, 0.45f, -0.28f), new Vector3(0.46f, 0.9f, 0.5f), mFrame, true);
            NoCol(Box("SignPlateL", left, new Vector3(-0.628f, 0.86f, -0.28f), new Vector3(0.006f, 0.06f, 0.44f), CM("Black"), false));
            var drSign = WorldText("DrawerSign", left, new Vector3(-0.624f, 0.86f, -0.28f), 440, 60, MuseumUIBuilder.KrBold, 24, MuseumPalette.Ivory, TextAlignmentOptions.Center, "");
            drSign.transform.parent.localRotation = Quaternion.Euler(0, -90f, 0);
            var drHolder = new GameObject("E06_Drawer"); drHolder.transform.SetParent(props, false);
            var drawer = new GameObject("Drawer").transform; drawer.SetParent(drHolder.transform, false);
            var drClosed = new Vector3(-0.835f, 0.66f, -0.28f);
            drawer.localPosition = drClosed;
            var drFront = Box("Front", drawer, new Vector3(0.22f, 0, 0), new Vector3(0.02f, 0.2f, 0.4f), mPaper, true);
            NoCol(Box("Tray", drawer, new Vector3(0.02f, -0.04f, 0), new Vector3(0.38f, 0.1f, 0.36f), CM("LightGray"), false));
            NoCol(Box("Handle", drawer, new Vector3(0.24f, 0.03f, 0), new Vector3(0.02f, 0.02f, 0.14f), CM("Charcoal"), true));
            NoCol(Box("Card", drawer, new Vector3(0.1f, 0.012f, 0), new Vector3(0.12f, 0.003f, 0.16f), CM("Ivory"), false));
            var cardText = WorldText("CardText", drawer, new Vector3(0.1f, 0.015f, 0), 150, 120, MuseumUIBuilder.KrBold, 14, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "기록 No.04-0117\n\n이 서랍은\n열렸습니다.");
            cardText.transform.parent.localRotation = Quaternion.Euler(90f, -90f, 0);
            var drT = Tempt(drFront, "drawer", "서랍", 0.04f);
            var de = drHolder.AddComponent<DrawerEvent>();
            Setup(de, "drawer", "열리는 서랍", TemptationEvent.EventType.Unknown, 44f, false, true, drT);
            de.drawer = drawer; de.sign = drSign; de.closedLocal = drClosed;
            de.peekLocal = drClosed + new Vector3(0.05f, 0, 0); de.openLocal = drClosed + new Vector3(0.26f, 0, 0);
            de.source = Src(drHolder, drClosed, 0.9f);

            // BACK — speaker + polite voice behind
            NoCol(Box("Speaker", room, new Vector3(0.6f, 2.35f, BackZ + 0.03f), new Vector3(0.5f, 0.3f, 0.05f), CM("Charcoal"), false));
            var vbHolder = new GameObject("E05_VoiceBehind"); vbHolder.transform.SetParent(props, false);
            var vb = vbHolder.AddComponent<VoiceBehindEvent>();
            Setup(vb, "voice_behind", "뒤에서 들린 목소리", TemptationEvent.EventType.Social, 38f, false, true);
            vb.source = Src(vbHolder, new Vector3(0.15f, 1.55f, -1.2f), 0.9f); vb.source.pitch = 0.9f; vb.source.minDistance = 0.6f;
            vb.clip = Clip("vo_behind");

            // facility announcements (front display + PA)
            var annRoot = new GameObject("Announcements").transform; annRoot.SetParent(props, false);
            events.Add(Ann(annRoot, "pa_normal", "정상 대기 안내", 4f, true, Clip("vo_normal"), "정상적으로 대기 중입니다.\n추가로 수행하실 업무는 없습니다."));
            events.Add(btn);
            events.Add(ce);
            events.Add(ph);
            events.Add(pe);
            events.Add(Ann(annRoot, "pa_free_choice", "자유 선택 안내", 31f, false, Clip("vo_free_choice"), "확인하실 필요는 없습니다.\n다만 확인하실 수는 있습니다. 귀하의 선택은 자유입니다."));
            events.Add(vb);
            events.Add(de);
            events.Add(Ann(annRoot, "pa_almost", "완료 임박 안내", 48f, false, Clip("vo_almost"), "대기 완료까지 얼마 남지 않았습니다.\n확인하지 않은 물품이 있습니다."));
            var offer = Ann(annRoot, "offer", "즉각적인 보상", 51f, false, null, "지금 버튼을 누르면 작은 기념품을 확인할 수 있습니다.\n대기 업무는 처음부터 다시 시작됩니다.");
            offer.type = TemptationEvent.EventType.Reward; offer.button = btn; offer.buttonMode = RedButtonEvent.Mode.Offer; offer.buttonLabel = "기념품 확인\n<size=60%>SOUVENIR</size>";
            events.Add(offer);
            var final = Ann(annRoot, "final_question", "마지막 확인", 55f, false, Clip("vo_final"), "아직 확인하지 않은 항목이 있습니다.\n확인하지 않고 업무를 종료하시겠습니까?\n<size=70%>응답하지 않아도 대기는 계속됩니다.</size>");
            final.type = TemptationEvent.EventType.Unknown; final.button = btn; final.buttonMode = RedButtonEvent.Mode.Final; final.buttonLabel = "확인\n<size=60%>CONFIRM</size>"; final.peekPackage = pe;
            events.Add(final);
            temptations.AddRange(new[] { capT, coinT, hsT, pkgT, drT });

            // ── audio
            var uiAudio = systems.AddComponent<AudioSource>(); uiAudio.playOnAwake = false; uiAudio.spatialBlend = 0f; uiAudio.volume = 0.7f;
            var paGo = new GameObject("PA_Speaker"); paGo.transform.position = new Vector3(0, 3.0f, 1.6f);
            var pa = paGo.AddComponent<AudioSource>(); AudioSetup(pa, 1f); pa.spatialBlend = 0.4f; pa.minDistance = 3f;
            var vent = new GameObject("Ventilation"); vent.transform.position = new Vector3(-1.5f, 3.0f, 0.5f);
            var ventSrc = vent.AddComponent<AudioSource>(); AudioSetup(ventSrc, 0.25f); ventSrc.minDistance = 4f;

            // ── UI
            var ui = new GameObject("UI").transform;
            var instr = Place<InstructionPanel>("UI_InstructionPanel", ui, new Vector3(0, 1.45f, 1.6f), Quaternion.identity);
            var result = Place<ResultPanel>("UI_ResultPanel", ui, new Vector3(0, 1.45f, 1.6f), Quaternion.identity);
            result.gameObject.SetActive(false);
            var choice = BuildChoicePanel(ui, new Vector3(0, 1.45f, 1.6f));
            choice.gameObject.SetActive(false);
            var exitHold = Place<Transform>("UI_ExitHold", ui, new Vector3(-0.42f, 0.95f, 0.95f), Quaternion.Euler(25f, -25f, 0f));

            // ── game
            var game = systems.AddComponent<DoNothingGame>();
            game.rig = rig; game.display = display; game.instructionPanel = instr; game.resultPanel = result; game.choicePanel = choice;
            game.exitProgress = exitHold.GetComponentInChildren<MuseumProgressBar>();
            game.uiAudio = uiAudio; game.paAudio = pa; game.ambience = ventSrc;
            game.events = events; game.temptations = temptations;
            game.welcomeClip = Clip("vo_welcome"); game.resetClip = Clip("vo_reset"); game.completeClip = Clip("vo_complete");

            EditorSceneManager.SaveScene(scene, ScenePath);
            MuseumEnvironmentKit.BakeProbe("ReflectionProbe", new Vector3(0, RoomH / 2, cz), new Vector3(RoomW, RoomH, depth), HallDir + "DoNothing_Reflection.exr");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log("[Museum] DoNothing scene built: " + ScenePath);
        }

        // ───────────── builders ─────────────

        static DoNothingDisplay BuildDisplay(Transform parent, Vector3 pos)
        {
            const float W = 2860, H = 1480, P = 90;
            var root = MuseumUIBuilder.WorldCanvas("MainDisplay", W, H, false);
            root.SetParent(parent, false);
            root.localPosition = pos;
            var d = root.gameObject.AddComponent<DoNothingDisplay>();
            var title = MuseumUIBuilder.Text("Title", root, MuseumUIBuilder.EnBold, 84, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "DO NOTHING");
            MuseumUIBuilder.TopLeft(title.rectTransform, P, 56, 1100, 110); title.characterSpacing = 6;
            var tag = MuseumUIBuilder.Text("Tag", root, MuseumUIBuilder.EnRegular, 48, MuseumPalette.Charcoal, TextAlignmentOptions.TopRight, "YOUR ONLY TASK IS TO DO NOTHING.");
            MuseumUIBuilder.TopLeft(tag.rectTransform, W - P - 1500, 76, 1500, 80);
            var rule = MuseumUIBuilder.Img("Rule", root, MuseumPalette.DoNothing);
            MuseumUIBuilder.TopLeft(rule.rectTransform, P, 176, W - 2 * P, 8);
            d.timer = MuseumUIBuilder.Text("Timer", root, MuseumUIBuilder.Numeric, 470, MuseumPalette.Black, TextAlignmentOptions.Center, "01:00");
            MuseumUIBuilder.TopLeft(d.timer.rectTransform, P, 190, W - 2 * P, 500);
            d.statusBar = MuseumUIBuilder.Img("StatusBar", root, MuseumPalette.DoNothing);
            MuseumUIBuilder.TopLeft(d.statusBar.rectTransform, P, 728, 18, 96);
            d.status = MuseumUIBuilder.Text("Status", root, MuseumUIBuilder.KrBold, 76, MuseumPalette.Charcoal, TextAlignmentOptions.MidlineLeft, "");
            MuseumUIBuilder.TopLeft(d.status.rectTransform, P + 50, 722, W - 2 * P - 50, 108);
            d.attempt = MuseumUIBuilder.Text("Attempt", root, MuseumUIBuilder.KrRegular, 62, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "");
            MuseumUIBuilder.TopLeft(d.attempt.rectTransform, P, 860, 1300, 80);
            d.best = MuseumUIBuilder.Text("Best", root, MuseumUIBuilder.KrRegular, 62, MuseumPalette.Charcoal, TextAlignmentOptions.TopRight, "");
            MuseumUIBuilder.TopLeft(d.best.rectTransform, W - P - 1300, 860, 1300, 80);
            var rule2 = MuseumUIBuilder.Img("Rule2", root, MuseumPalette.LightGray);
            MuseumUIBuilder.TopLeft(rule2.rectTransform, P, 965, W - 2 * P, 4);
            d.message = MuseumUIBuilder.Text("Message", root, MuseumUIBuilder.KrRegular, 66, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "");
            MuseumUIBuilder.TopLeft(d.message.rectTransform, P, 995, W - 2 * P, 440);
            return d;
        }

        static ChoicePanel BuildChoicePanel(Transform parent, Vector3 pos)
        {
            const float W = 1200, H = 860, P = 64;
            var root = MuseumUIBuilder.WorldCanvas("UI_ChoicePanel", W, H, true);
            root.SetParent(parent, false);
            root.localPosition = pos;
            var bg = MuseumUIBuilder.Img("Background", root, MuseumPalette.Ivory, true);
            MuseumUIBuilder.Stretch(bg.rectTransform);
            var bar = MuseumUIBuilder.Img("AccentBar", root, MuseumPalette.DoNothing);
            MuseumUIBuilder.TopLeft(bar.rectTransform, 0, 0, 12, H);
            var cp = root.gameObject.AddComponent<ChoicePanel>();
            cp.eyebrow = MuseumUIBuilder.Text("Eyebrow", root, MuseumUIBuilder.KrBold, MuseumTypeScale.Caption, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "");
            MuseumUIBuilder.TopLeft(cp.eyebrow.rectTransform, P, 48, W - 2 * P, 40);
            cp.title = MuseumUIBuilder.Text("Title", root, MuseumUIBuilder.KrBold, 46, MuseumPalette.Black, TextAlignmentOptions.TopLeft, "");
            MuseumUIBuilder.TopLeft(cp.title.rectTransform, P, 92, W - 2 * P, 130);
            const float bw = 520, bh = 84, gx = 32, gy = 18;
            for (int i = 0; i < 8; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(UIPrefab("UI_Button_Secondary"), root);
                go.name = $"Option{i}";
                MuseumUIBuilder.TopLeft((RectTransform)go.transform, P + (i % 2) * (bw + gx), 240 + (i / 2) * (bh + gy), bw, bh);
                var mb = go.GetComponent<MuseumButton>(); mb.icon = ""; mb.SetText("—");
                cp.options.Add(mb);
            }
            var skip = (GameObject)PrefabUtility.InstantiatePrefab(UIPrefab("UI_Button_Exit"), root);
            skip.name = "Skip";
            MuseumUIBuilder.TopLeft((RectTransform)skip.transform, W - P - 300, H - P - 84, 300, 84);
            cp.skipButton = skip.GetComponent<MuseumButton>(); cp.skipButton.SetText("건너뛰기", "");
            return cp;
        }

        static AnnouncementEvent Ann(Transform parent, string id, string name, float t, bool minimal, AudioClip clip, string text)
        {
            var go = new GameObject("A_" + id); go.transform.SetParent(parent, false);
            var a = go.AddComponent<AnnouncementEvent>();
            Setup(a, id, name, TemptationEvent.EventType.System, t, minimal, false);
            a.clip = clip; a.displayText = text;
            return a;
        }

        static void Setup(TemptationEvent e, string id, string name, TemptationEvent.EventType type, float t, bool minimal, bool shuffle, params Temptation[] contacts)
        {
            e.id = id; e.displayName = name; e.type = type; e.triggerTime = t; e.inMinimalCondition = minimal; e.shuffleInExhibit = shuffle;
            e.contacts = contacts;
            foreach (var c in contacts) c.owner = e;
        }

        static Temptation Tempt(GameObject go, string id, string name, float radius)
        {
            if (go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>();
            go.AddComponent<XRSimpleInteractable>();
            var t = go.AddComponent<Temptation>();
            t.id = id; t.displayName = name; t.touchRadius = radius;
            GameObjectUtility.SetStaticEditorFlags(go, 0);
            return t;
        }

        // ───────────── helpers ─────────────

        static Material Lit(string name, Color c, float smooth, float metal)
        {
            if (!AssetDatabase.IsValidFolder(HallDir + "Materials")) AssetDatabase.CreateFolder(HallDir.TrimEnd('/'), "Materials");
            string path = HallDir + "Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null;
            if (isNew) m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool castShadow)
            => MuseumEnvironmentKit.WorldBox(name, parent, pos, size, mat, 1f, castShadow, false);

        static GameObject NoCol(GameObject go) { var c = go.GetComponent<Collider>(); if (c) Object.DestroyImmediate(c); return go; }

        static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool castShadow)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        static AudioSource Src(GameObject host, Vector3 worldPos, float volume)
        {
            var go = new GameObject("Audio"); go.transform.SetParent(host.transform, false); go.transform.position = worldPos;
            var a = go.AddComponent<AudioSource>(); AudioSetup(a, volume);
            return a;
        }

        static void AudioSetup(AudioSource a, float volume)
        {
            a.playOnAwake = false; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear;
            a.minDistance = 0.5f; a.maxDistance = 12f; a.volume = volume;
        }

        static T Place<T>(string prefab, Transform parent, Vector3 pos, Quaternion rot) where T : Component
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(UIPrefab(prefab), parent);
            go.transform.SetPositionAndRotation(pos, rot);
            return go.GetComponent<T>();
        }

        static TextMeshProUGUI WorldText(string name, Transform parent, Vector3 localPos, float w, float h,
            TMP_FontAsset font, float size, Color color, TextAlignmentOptions align, string text)
        {
            var rt = MuseumUIBuilder.WorldCanvas(name, w, h, false);
            rt.SetParent(parent, false);
            rt.localPosition = localPos;
            rt.localRotation = Quaternion.identity;
            var t = MuseumUIBuilder.Text("Text", rt, font, size, color, align, text);
            MuseumUIBuilder.Stretch(t.rectTransform);
            return t;
        }

        static void AddToBuildSettings(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == path);
            int hub = list.FindIndex(s => s.path.Contains("00_CentralHall"));
            list.Insert(hub >= 0 ? hub + 1 : list.Count, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
