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
    /// Menu: Museum ▸ Build Scene ▸ 04 DoNothing — INACTIVITY CONTROL DEPARTMENT (기획서 04).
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

            var mWall = MuseumEnvironmentKit.Mat("GalleryWall");
            var mFloor = MuseumEnvironmentKit.Mat("GalleryFloor");
            var mFrame = Lit("M_DN_Frame", MuseumPalette.Charcoal, 0.22f, 0f);
            var mCasing = Lit("M_DN_Casing", MuseumPalette.Ivory, 0.26f, 0f);
            var mMain = Lit("M_DN_Main", MuseumPalette.DoNothing, 0.2f, 0f);
            // Interaction Color: temptation devices use Signal colors (vivid, distinct from the muted exhibition red)
            var mRed = Lit("M_DN_TemptRed", MuseumPalette.SignalRed, 0.6f, 0f);
            var mSigYellow = MuseumInteractionKit.Interaction(MuseumPalette.Signal.Yellow);
            var mSigBlue = MuseumInteractionKit.Interaction(MuseumPalette.Signal.Blue);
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
            NoCol(Box("MainPanel", front, new Vector3(0, 1.75f, FrontZ - 0.02f), new Vector3(4.4f, 2.62f, 0.04f), mMain, false));
            WorldText("Dept", front, new Vector3(-0.6f, 2.92f, FrontZ - 0.045f), 2800, 120, MuseumUIBuilder.EnBold, 92, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "WAITING MANAGEMENT DEPARTMENT").characterSpacing = 4;
            WorldText("DeptNo", front, new Vector3(1.85f, 2.92f, FrontZ - 0.045f), 600, 120, MuseumUIBuilder.Numeric, 80, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, "WD-03");
            WorldText("DeptSub", front, new Vector3(-0.6f, 2.78f, FrontZ - 0.045f), 2800, 70, MuseumUIBuilder.KrRegular, 44, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "대기 관리 부서 · WAITING MANAGEMENT");
            NoCol(Box("Display_Frame", front, new Vector3(0, 1.6f, FrontZ - 0.06f), new Vector3(3.0f, 1.62f, 0.05f), mFrame, false));
            NoCol(Box("Display_Face", front, new Vector3(0, 1.6f, FrontZ - 0.088f), new Vector3(2.88f, 1.5f, 0.01f), CM("Black"), false));
            var eyes = BuildEyesDisplay(front, new Vector3(0, 1.6f, FrontZ - 0.095f));   // M.O.L. / OBSERVATION — two geometric eyes + timer

            // ── floor: waiting area marking
            var zone = new GameObject("WaitingArea").transform; zone.SetParent(room, false);
            float zs = 1.1f, zt = 0.05f;
            NoCol(Box("Z_F", zone, new Vector3(0, 0.002f, zs / 2), new Vector3(zs, 0.004f, zt), mMain, false));
            NoCol(Box("Z_B", zone, new Vector3(0, 0.002f, -zs / 2), new Vector3(zs, 0.004f, zt), mMain, false));
            NoCol(Box("Z_L", zone, new Vector3(-zs / 2, 0.002f, 0), new Vector3(zt, 0.004f, zs), mMain, false));
            NoCol(Box("Z_R", zone, new Vector3(zs / 2, 0.002f, 0), new Vector3(zt, 0.004f, zs), mMain, false));
            var zoneLabel = WorldText("ZoneLabel", zone, new Vector3(0, 0.005f, -0.42f), 900, 120, MuseumUIBuilder.EnBold, 64, MuseumPalette.DoNothing, TextAlignmentOptions.Center, "WAITING AREA · 03");
            zoneLabel.transform.parent.localRotation = Quaternion.Euler(90f, 0, 0);

            // ── XR rig
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab));
            origin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(XRUIInputModule));
            var systems = new GameObject("Systems");
            var rig = systems.AddComponent<XRRig>();
            rig.origin = origin.transform;
            rig.locomotion = XRRig.LocomotionMode.LeftStickWalk;
            rig.Resolve();

            var props = new GameObject("Events").transform;
            var events = new List<TemptationEvent>();
            var temptations = new List<Temptation>();

            // EVENT 01 — red button on the front pedestal (rises from a floor slot)
            NoCol(Box("ButtonSlot", room, new Vector3(0, 0.003f, 0.82f), new Vector3(0.42f, 0.006f, 0.42f), mFrame, false));
            var btnHolder = new GameObject("E01_RedButton"); btnHolder.transform.SetParent(props, false);
            var assembly = new GameObject("ButtonAssembly").transform; assembly.SetParent(btnHolder.transform, false);
            NoCol(Box("Pedestal", assembly, new Vector3(0, 0.5f, 0), new Vector3(0.32f, 1.0f, 0.32f), mCasing, true));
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
            // 이벤트 04 (자극 타임라인): 앞쪽 오른편 — 정면 모니터만 보고 있어도 시야 오른쪽(약 28°)에 들어온다. 처음엔 어두운 버튼, 27초에 조명 + 짧은 전자음.
            btnHolder.transform.localPosition = new Vector3(1.0f, 0f, 1.9f);
            btnHolder.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(1.0f, 1.9f) * Mathf.Rad2Deg, 0);   // 표지판(로컬 -Z)이 플레이어를 본다
            btn.shownLocal = Vector3.zero; btn.hiddenLocal = new Vector3(0, -1.08f, 0);
            btn.source = Src(btnHolder, new Vector3(1.0f, 0.9f, 1.9f), 1f);
            assembly.localPosition = btn.hiddenLocal;
            var capIdle = Lit("M_DN_ButtonIdle", Color.Lerp(MuseumPalette.SignalRed, MuseumPalette.Charcoal, 0.55f), 0.5f, 0f);
            var capLit = MuseumDeviceKit.Unlit("DN_ButtonLit", MuseumPalette.SignalRed);
            var ringIdle = Lit("M_DN_RingIdle", MuseumPalette.Charcoal, 0.3f, 0f);
            var ringLit = MuseumDeviceKit.Unlit("DN_RingLit", Color.Lerp(MuseumPalette.SignalRed, MuseumPalette.Ivory, 0.35f));
            cap.GetComponent<Renderer>().sharedMaterial = capIdle;
            var ring = Prim(PrimitiveType.Cylinder, "Ring", assembly, new Vector3(0, 1.012f, 0), new Vector3(0.2f, 0.004f, 0.2f), ringIdle, false);
            NoCol(ring);

            // RIGHT — delivery unit (package hatch + coin slot)
            var right = new GameObject("RightUnit").transform; right.SetParent(room, false);
            Box("Cabinet", right, new Vector3(0.95f, 0.46f, 0.45f), new Vector3(0.5f, 0.92f, 0.56f), mCasing, true);
            Box("Tower", right, new Vector3(1.27f, 0.8f, 0.45f), new Vector3(0.14f, 1.6f, 0.56f), mCasing, true);
            NoCol(Box("TowerStripe", right, new Vector3(1.199f, 1.5f, 0.45f), new Vector3(0.004f, 0.06f, 0.56f), mMain, false));
            NoCol(Box("Hatch", right, new Vector3(1.198f, 1.04f, 0.45f), new Vector3(0.006f, 0.2f, 0.3f), CM("Black"), false));
            NoCol(Box("CoinSlot", right, new Vector3(0.698f, 0.78f, 0.45f), new Vector3(0.006f, 0.02f, 0.09f), CM("Black"), false));
            var unitLabel = WorldText("UnitLabel", right, new Vector3(0.698f, 0.62f, 0.45f), 400, 80, MuseumUIBuilder.Numeric, 34, MuseumPalette.Ivory, TextAlignmentOptions.Center, "DELIVERY 03-R");
            unitLabel.transform.parent.localRotation = Quaternion.Euler(0, 90f, 0);

            // EVENT 04 — package
            var pkgHolder = new GameObject("E04_Package"); pkgHolder.transform.SetParent(props, false);
            var pkg = new GameObject("Package").transform; pkg.SetParent(pkgHolder.transform, false);
            pkg.localRotation = Quaternion.Euler(0, 90f, 0);   // local -Z faces the player (-X)
            NoCol(Box("Body", pkg, new Vector3(0, 0.065f, 0), new Vector3(0.22f, 0.13f, 0.22f), mPaper, true));
            NoCol(Box("Tape", pkg, new Vector3(0, 0.0655f, -0.111f), new Vector3(0.04f, 0.131f, 0.002f), mSigYellow, false));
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
            Box("PhonePedestal", left, new Vector3(-0.78f, 0.45f, 0.42f), new Vector3(0.36f, 0.9f, 0.36f), mCasing, true);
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
            Box("DrawerCabinet", left, new Vector3(-0.86f, 0.45f, -0.28f), new Vector3(0.46f, 0.9f, 0.5f), mCasing, true);
            NoCol(Box("SignPlateL", left, new Vector3(-0.628f, 0.86f, -0.28f), new Vector3(0.006f, 0.06f, 0.44f), CM("Black"), false));
            var drSign = WorldText("DrawerSign", left, new Vector3(-0.624f, 0.86f, -0.28f), 440, 60, MuseumUIBuilder.KrBold, 24, MuseumPalette.Ivory, TextAlignmentOptions.Center, "");
            drSign.transform.parent.localRotation = Quaternion.Euler(0, -90f, 0);
            var drHolder = new GameObject("E06_Drawer"); drHolder.transform.SetParent(props, false);
            var drawer = new GameObject("Drawer").transform; drawer.SetParent(drHolder.transform, false);
            var drClosed = new Vector3(-0.835f, 0.66f, -0.28f);
            drawer.localPosition = drClosed;
            var drFront = Box("Front", drawer, new Vector3(0.22f, 0, 0), new Vector3(0.02f, 0.2f, 0.4f), mPaper, true);
            NoCol(Box("Tray", drawer, new Vector3(0.02f, -0.04f, 0), new Vector3(0.38f, 0.1f, 0.36f), CM("LightGray"), false));
            NoCol(Box("Handle", drawer, new Vector3(0.24f, 0.03f, 0), new Vector3(0.02f, 0.025f, 0.14f), mSigBlue, true));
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
            var instr = Place<InstructionPanel>("UI_ExhibitionIntro", ui, new Vector3(0, 1.45f, 1.6f), Quaternion.identity);
            var result = Place<ResultPanel>("UI_ResultPanel", ui, new Vector3(0, 1.45f, 1.6f), Quaternion.identity);
            result.gameObject.SetActive(false);
            var choice = MuseumUIBuilder.BuildChoicePanel(ui, new Vector3(0, 1.45f, 1.6f), MuseumPalette.DoNothing);
            choice.gameObject.SetActive(false);
            var exitHold = Place<Transform>("UI_ExitHold", ui, new Vector3(-0.42f, 0.95f, 0.95f), Quaternion.Euler(25f, -25f, 0f));

            // ── report (M.O.L. / OBSERVATION REPORT 04)
            var report = BuildReport(ui, new Vector3(0, 1.45f, 1.55f));
            report.gameObject.SetActive(false);
            var behind = new GameObject("BehindSpeaker").AddComponent<AudioSource>(); AudioSetup(behind, 1f); behind.spatialBlend = 1f; behind.minDistance = 0.6f; behind.maxDistance = 8f;

            // ── 외부 자극 (P1 모델): 바퀴벌레 · 측면 관찰창 실루엣
            var stimRoot = new GameObject("Stimuli").transform;
            // 정면을 보고 있을 때의 아래 시야(약 40°) 안에서만 움직인다: 모니터 아래에서 나와 앞쪽 1.9 m에서 멈췄다가 앞쪽 오른편으로 사라진다
            var roach = BuildCockroach(stimRoot, new Vector3(0.25f, 0.003f, FrontZ - 0.25f), new Vector3(1.25f, 0.003f, 2.7f));
            roach.approachDistance = 1.9f;
            var sil = BuildObservationWindow(stimRoot, room, mFrame, mWall);
            // 움직이는 자극은 정적(Static) 배칭에서 빼야 실제로 움직여 보인다
            foreach (var tr in stimRoot.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(tr.gameObject, 0);

            // ── game: 1-minute observation (replaces the reset-based DoNothingGame on this branch)
            var game = systems.AddComponent<ObservationGame>();
            game.rig = rig; game.eyes = eyes; game.report = report; game.instructionPanel = instr; game.choicePanel = choice;
            game.exitProgress = exitHold.GetComponentInChildren<MuseumProgressBar>();
            game.uiAudio = uiAudio; game.ambience = ventSrc; game.behindAudio = behind;
            game.temptations = temptations; game.redButton = btn; game.spot = zone;
            var stim = systems.AddComponent<ObservationStimuli>();
            stim.eyes = eyes; stim.cockroach = roach; stim.silhouette = sil; stim.behindAudio = behind; stim.ambience = ventSrc;
            stim.buttonCap = cap.GetComponent<Renderer>(); stim.buttonRing = ring.GetComponent<Renderer>();
            stim.capIdle = capIdle; stim.capLit = capLit; stim.ringIdle = ringIdle; stim.ringLit = ringLit; stim.buttonAudio = btn.source;
            game.stimuli = stim;
            stim.whisperClip = Clip("vo_whisper_behind");
            // 노크: 관찰창 유리 가운데 (플레이어 쪽 면)
            if (sil) { var kp = new GameObject("KnockPoint").transform; kp.SetParent(sil.transform.parent, false); kp.localPosition = new Vector3(0.2f, 1.6f, 0.3f); stim.knockPoint = kp; }
            result.gameObject.SetActive(false);

            MuseumNarrativeKit.AddDialogueSystem();
            var bridge = systems.gameObject.AddComponent<ExhibitionFlow>();
            bridge.exhibitionId = "DoNothing";
            bridge.issuer = MuseumNarrativeKit.AddIssuer(null, new Vector3(0.8f, 1.05f, 0.6f), null);
            EditorSceneManager.SaveScene(scene, ScenePath);
            MuseumEnvironmentKit.BakeProbe("ReflectionProbe", new Vector3(0, RoomH / 2, cz), new Vector3(RoomW, RoomH, depth), HallDir + "DoNothing_Reflection.exr");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log("[Museum] DoNothing scene built: " + ScenePath);
        }

        // ───────────── builders ─────────────

        /// <summary>Black display: "M.O.L. / OBSERVATION" + rec dot, two geometric eyes (white ovals, dark pupils), 01:00, progress line, caption.</summary>
        static ObservationEyes BuildEyesDisplay(Transform parent, Vector3 pos)
        {
            const float W = 2860, H = 1480, P = 90;
            var root = MuseumUIBuilder.WorldCanvas("ObservationDisplay", W, H, false);
            root.SetParent(parent, false); root.localPosition = pos;
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Screen", root, MuseumPalette.Black).rectTransform);
            var e = root.gameObject.AddComponent<ObservationEyes>();
            var dim = Color.Lerp(MuseumPalette.Black, MuseumPalette.Ivory, 0.55f);
            var head = MuseumUIBuilder.Text("Header", root, MuseumUIBuilder.EnRegular, 60, dim, TextAlignmentOptions.TopLeft, "M.O.L. / OBSERVATION");
            MuseumUIBuilder.TopLeft(head.rectTransform, P, 70, 1400, 80);
            var rec = MuseumUIBuilder.Img("RecDot", root, MuseumPalette.DoNothing); rec.sprite = MuseumShapeSprites.Get("circle");
            MuseumUIBuilder.TopLeft(rec.rectTransform, W - P - 40, 84, 40, 40);
            var circle = MuseumShapeSprites.Get("circle");
            RectTransform Eye(string n, float cx, out RectTransform pupil)
            {
                var eye = MuseumUIBuilder.Img(n, root, MuseumPalette.Ivory); eye.sprite = circle;
                var rt = eye.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(440, 600); rt.anchoredPosition = new Vector2(cx, -620);
                var p = MuseumUIBuilder.Img("Pupil", rt, MuseumPalette.Black); p.sprite = circle;
                pupil = p.rectTransform; pupil.anchorMin = pupil.anchorMax = pupil.pivot = new Vector2(0.5f, 0.5f);
                pupil.sizeDelta = new Vector2(150, 260); pupil.anchoredPosition = Vector2.zero;
                return rt;
            }
            e.eyeL = Eye("EyeL", -360, out e.pupilL); e.eyeR = Eye("EyeR", 360, out e.pupilR);
            e.timer = MuseumUIBuilder.Text("Timer", root, MuseumUIBuilder.EnBold, 155, MuseumPalette.Ivory, TextAlignmentOptions.Center, "01:00");
            MuseumUIBuilder.TopLeft(e.timer.rectTransform, 0, 1000, W, 200);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Track", root, Color.Lerp(MuseumPalette.Black, MuseumPalette.Ivory, 0.2f)).rectTransform, P, 1235, W - 2 * P, 8);
            e.progressFill = MuseumUIBuilder.Img("Fill", root, MuseumPalette.DoNothing); MuseumUIBuilder.TopLeft(e.progressFill.rectTransform, P, 1235, 0, 8);
            e.progressWidth = W - 2 * P;
            e.caption = MuseumUIBuilder.Text("Caption", root, MuseumUIBuilder.KrRegular, 66, dim, TextAlignmentOptions.Top, "");
            MuseumUIBuilder.TopLeft(e.caption.rectTransform, 0, 1290, W, 100);
            return e;
        }

        /// <summary>Ivory report: M.O.L. / OBSERVATION REPORT · 04, DoNothing bar, 행동 관찰 결과서, duration / 60.00 SEC + bar, 종료 사유, 기록 상태, message.</summary>
        static ObservationReport BuildReport(Transform parent, Vector3 pos)
        {
            const float W = 1200, H = 900, P = 70;
            var root = MuseumUIBuilder.WorldCanvas("ObservationReport", W, H, true);
            root.SetParent(parent, false); root.localPosition = pos;
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Paper", root, MuseumPalette.Ivory, true).rectTransform);
            var r = root.gameObject.AddComponent<ObservationReport>();
            TMP_Text T(string n, TMP_FontAsset f, float sz, Color c, float x, float y, float w, float h, string t, TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
            { var tx = MuseumUIBuilder.Text(n, root, f, sz, c, al, t); MuseumUIBuilder.TopLeft(tx.rectTransform, x, y, w, h); tx.textWrappingMode = TextWrappingModes.NoWrap; return tx; }
            T("Header", MuseumUIBuilder.EnRegular, 28, MuseumPalette.Charcoal, P, 44, 700, 40, "M.O.L. / OBSERVATION REPORT");
            T("No", MuseumUIBuilder.EnRegular, 28, MuseumPalette.Charcoal, W - P - 200, 44, 200, 40, "03", TextAlignmentOptions.TopRight);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Bar", root, MuseumPalette.DoNothing).rectTransform, P, 96, W - 2 * P, 8);
            T("Title", MuseumUIBuilder.KrBold, 60, MuseumPalette.Black, P, 130, W - 2 * P, 80, "행동 관찰 결과서");
            T("DurLabel", MuseumUIBuilder.EnRegular, 26, MuseumPalette.Charcoal, P, 232, 600, 36, "OBSERVATION DURATION");
            r.duration = T("Duration", MuseumUIBuilder.EnBold, 108, MuseumPalette.Black, P, 270, 520, 140, "0.00");
            T("Of", MuseumUIBuilder.EnRegular, 34, MuseumPalette.Charcoal, P + 330, 350, 400, 50, "/ 60.00 SEC");
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Track", root, MuseumPalette.LightGray).rectTransform, P, 430, W - 2 * P, 10);
            r.barFill = MuseumUIBuilder.Img("Fill", root, MuseumPalette.DoNothing); MuseumUIBuilder.TopLeft(r.barFill.rectTransform, P, 430, 0, 10); r.barWidth = W - 2 * P;
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule", root, MuseumPalette.LightGray).rectTransform, P, 474, W - 2 * P, 2);
            T("ReasonLabel", MuseumUIBuilder.KrRegular, 30, MuseumPalette.Charcoal, P, 500, 400, 44, "종료 사유");
            r.reason = T("Reason", MuseumUIBuilder.KrBold, 30, MuseumPalette.Black, W - P - 500, 500, 500, 44, "", TextAlignmentOptions.TopRight);
            T("StateLabel", MuseumUIBuilder.KrRegular, 30, MuseumPalette.Charcoal, P, 556, 400, 44, "기록 상태");
            T("State", MuseumUIBuilder.KrBold, 30, MuseumPalette.Black, W - P - 500, 556, 500, 44, "보존 완료", TextAlignmentOptions.TopRight);
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Rule2", root, MuseumPalette.LightGray).rectTransform, P, 622, W - 2 * P, 2);
            T("Msg", MuseumUIBuilder.KrRegular, 32, MuseumPalette.Black, P, 650, W - 2 * P, 46, "귀하의 행동은 정상적으로 기록되었습니다.");
            T("Thanks", MuseumUIBuilder.EnRegular, 26, MuseumPalette.Charcoal, P, 712, 760, 36, "THANK YOU FOR YOUR COOPERATION.");
            r.serial = T("Serial", MuseumUIBuilder.Numeric, 22, MuseumPalette.Charcoal, P, 756, 600, 32, "");
            var btn = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_Button_Primary.prefab"), root);
            MuseumUIBuilder.TopLeft((RectTransform)btn.transform, W - P - 300, H - P - 80, 300, 80);
            r.confirm = btn.GetComponent<MuseumButton>(); r.confirm.SetText("확인", "→");
            return r;
        }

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

        /// <summary>
        /// 바퀴벌레 (약 8 cm): 광택 있는 짙은 갈색 몸통 · 머리 · 다리 6개 · 더듬이 2개. 모니터 아래(emerge)에서 나와 캐비닛 밑(hide)으로 숨는다.
        /// 기본 프리미티브에 프로젝트 재질을 지정한다. 콜라이더 없음.
        /// </summary>
        static StimulusCockroach BuildCockroach(Transform parent, Vector3 emerge, Vector3 hide)
        {
            var shell = Lit("M_DN_Roach", Color.Lerp(MuseumPalette.Weight, MuseumPalette.Black, 0.78f), 0.78f, 0f);
            var legM = Lit("M_DN_RoachLeg", Color.Lerp(MuseumPalette.Weight, MuseumPalette.Black, 0.6f), 0.4f, 0f);
            var root = new GameObject("E01_Cockroach").transform; root.SetParent(parent, false);
            root.position = emerge;
            var c = root.gameObject.AddComponent<StimulusCockroach>();
            var body = new GameObject("Body").transform; body.SetParent(root, false); body.localPosition = new Vector3(0, 0.012f, 0);
            Prim(PrimitiveType.Sphere, "Shell", body, new Vector3(0, 0, -0.005f), new Vector3(0.042f, 0.016f, 0.07f), shell, true);
            Prim(PrimitiveType.Sphere, "Pronotum", body, new Vector3(0, 0.001f, 0.03f), new Vector3(0.036f, 0.012f, 0.026f), shell, true);
            Prim(PrimitiveType.Sphere, "Head", body, new Vector3(0, -0.002f, 0.044f), new Vector3(0.016f, 0.01f, 0.012f), shell, true);
            for (int i = 0; i < 6; i++)
            {
                int side = i < 3 ? -1 : 1, idx = i % 3;
                var hip = new GameObject($"Leg{i}").transform; hip.SetParent(body, false);
                hip.localPosition = new Vector3(side * 0.012f, -0.004f, 0.02f - idx * 0.018f);
                hip.localRotation = Quaternion.Euler(0, side * (60f + idx * 25f) - (side < 0 ? 0 : 0), side * -25f);
                Prim(PrimitiveType.Capsule, "Seg", hip, new Vector3(0, 0, 0.014f), new Vector3(0.0035f, 0.016f, 0.0035f), legM, false).transform.localRotation = Quaternion.Euler(90, 0, 0);
                c.legs[i] = hip;
            }
            for (int i = 0; i < 2; i++)
            {
                var a = new GameObject($"Antenna{i}").transform; a.SetParent(body, false);
                a.localPosition = new Vector3((i == 0 ? -1 : 1) * 0.004f, 0.001f, 0.049f);
                a.localRotation = Quaternion.Euler(-12f, (i == 0 ? -1 : 1) * 25f, 0);
                Prim(PrimitiveType.Capsule, "Seg", a, new Vector3(0, 0, 0.025f), new Vector3(0.0015f, 0.026f, 0.0015f), legM, false).transform.localRotation = Quaternion.Euler(90, 0, 0);
                c.antennae[i] = a;
            }
            foreach (var col in root.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
            c.body = body;
            var e = new GameObject("Emerge").transform; e.SetParent(parent, false); e.position = emerge; c.emerge = e;
            var h = new GameObject("Hide").transform; h.SetParent(parent, false); h.position = hide; c.hide = h;
            c.scuttle = root.gameObject.AddComponent<AudioSource>(); AudioSetup(c.scuttle, 0.25f); c.scuttle.spatialBlend = 1f; c.scuttle.minDistance = 0.3f; c.scuttle.maxDistance = 4f;
            c.scuttle.loop = true;   // 소리는 런타임에 만든다
            return c;
        }

        /// <summary>
        /// 측면(왼쪽 벽) 관찰창: 뒤에서 비추는 젖빛 패널 + 차콜 창틀 + 창 주변을 가리는 벽판. 그 사이를 어두운 마네킹이 천천히 가로지른다.
        /// </summary>
        static StimulusSilhouette BuildObservationWindow(Transform parent, Transform room, Material frame, Material wall)
        {
            // 앞쪽 왼편 모서리를 비스듬히 가로지르는 칸막이(높이 2.5 m)에 낸 관찰창 — 정면 모니터를 볼 때 시야 왼쪽(약 35°)에 들어온다.
            // 로컬 좌표: x = 칸막이 법선(플레이어 쪽 +), z = 칸막이 길이 방향, 원점 = 뒤판(백라이트) 면.
            const float L = 2.2f, top = 2.5f, depth = 0.18f;
            float z0 = -0.25f, z1 = 0.85f, y0 = 0.95f, y1 = 2.25f;
            float zc = (z0 + z1) / 2f, yc = (y0 + y1) / 2f, w = z1 - z0, hgt = y1 - y0;
            var win = new GameObject("E05_ObservationWindow").transform; win.SetParent(room, false);
            win.localPosition = new Vector3(-2.45f, 0f, 2.85f); win.localRotation = Quaternion.Euler(0, 45f, 0);
            var back = MuseumDeviceKit.Unlit("DN_WindowBacklight", Color.Lerp(MuseumPalette.Ivory, MuseumPalette.LightGray, 0.35f));
            NoCol(Box("Backlight", win, new Vector3(0.005f, top / 2f, zc), new Vector3(0.01f, top - 0.05f, w + 0.6f), back, false));
            float fx = depth;
            // 칸막이 벽판 (창 밖 실루엣은 보이지 않는다)
            Box("Fascia_Bottom", win, new Vector3(fx, y0 / 2f, 0), new Vector3(0.02f, y0, L), wall, true);
            NoCol(Box("Fascia_Top", win, new Vector3(fx, (y1 + top) / 2f, 0), new Vector3(0.02f, top - y1, L), wall, false));
            float a0 = -L / 2f, a1 = L / 2f;
            NoCol(Box("Fascia_Front", win, new Vector3(fx, yc, (a0 + z0) / 2f), new Vector3(0.02f, hgt, z0 - a0), wall, false));
            NoCol(Box("Fascia_Back", win, new Vector3(fx, yc, (z1 + a1) / 2f), new Vector3(0.02f, hgt, a1 - z1), wall, false));
            NoCol(Box("Cap", win, new Vector3(fx / 2f, top, 0), new Vector3(fx + 0.02f, 0.02f, L), wall, false));
            foreach (int e in new[] { -1, 1 }) NoCol(Box("End", win, new Vector3(fx / 2f, top / 2f, e * L / 2f), new Vector3(fx + 0.02f, top, 0.02f), wall, false));
            // 창틀
            foreach (var (p, sz) in new[] { (new Vector3(fx + 0.01f, y0 - 0.02f, zc), new Vector3(0.05f, 0.04f, w + 0.08f)), (new Vector3(fx + 0.01f, y1 + 0.02f, zc), new Vector3(0.05f, 0.04f, w + 0.08f)),
                                             (new Vector3(fx + 0.01f, yc, z0 - 0.02f), new Vector3(0.05f, hgt, 0.04f)), (new Vector3(fx + 0.01f, yc, z1 + 0.02f), new Vector3(0.05f, hgt, 0.04f)) })
                NoCol(Box("Frame", win, p, sz, frame, false));
            // 젖빛 유리 (반투명)
            var glass = MuseumDeviceKit.Plastic("DN_FrostedGlass", MuseumPalette.Ivory, 0.2f);
            glass.SetFloat("_Surface", 1f); glass.SetFloat("_Blend", 0f); glass.SetOverrideTag("RenderType", "Transparent");
            glass.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); glass.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); glass.SetInt("_ZWrite", 0);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); glass.renderQueue = (int)RenderQueue.Transparent;
            glass.SetColor("_BaseColor", new Color(MuseumPalette.Ivory.r, MuseumPalette.Ivory.g, MuseumPalette.Ivory.b, 0.35f));
            NoCol(Box("Glass", win, new Vector3(fx - 0.004f, yc, zc), new Vector3(0.006f, hgt, w), glass, false));
            WorldText("WindowLabel", win, new Vector3(fx + 0.012f, y1 + 0.13f, zc), 600, 60, MuseumUIBuilder.Numeric, 30, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "OBSERVATION 03-L").transform.parent.localRotation = Quaternion.Euler(0, -90f, 0);

            // 실루엣: 기존 마네킹 모델을 어둡게, 칸막이 깊이에 맞게 납작하게. 칸막이 안쪽에서 창을 가로지른다.
            var sil = new GameObject("E05_Silhouette").transform; sil.SetParent(win, false);
            var s = sil.gameObject.AddComponent<StimulusSilhouette>();
            var flat = new GameObject("FigureScale").transform; flat.SetParent(sil, false);
            MuseumOfLies.CentralHall.EditorTools.CentralHallSceneBuilder.Figure(flat, false);
            var dark = Lit("M_DN_Silhouette", MuseumPalette.Black, 0.1f, 0f);
            foreach (var r in flat.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = dark; r.shadowCastingMode = ShadowCastingMode.Off; }
            flat.localScale = new Vector3(0.35f, 1f, 1f);
            s.figure = flat;
            float mx = depth * 0.45f;
            var from = new GameObject("From").transform; from.SetParent(sil, false); from.localPosition = new Vector3(mx, 0f, a0 + 0.3f);
            var to = new GameObject("To").transform; to.SetParent(sil, false); to.localPosition = new Vector3(mx, 0f, a1 - 0.3f);
            s.from = from; s.to = to;
            var spk = new GameObject("StepsSpeaker").transform; spk.SetParent(sil, false); spk.localPosition = new Vector3(mx, 0.2f, zc);
            s.steps = spk.gameObject.AddComponent<AudioSource>(); AudioSetup(s.steps, 0.2f); s.steps.spatialBlend = 1f; s.steps.loop = true;
            return s;
        }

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
            => MuseumEnvironmentKit.MachineBox(name, parent, pos, size, mat, castShadow);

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
