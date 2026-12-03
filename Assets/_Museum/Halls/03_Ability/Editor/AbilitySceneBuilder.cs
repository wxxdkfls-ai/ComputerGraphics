using System.Collections.Generic;
using MuseumOfLies.Common;
using MuseumOfLies.EditorTools;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MuseumOfLies.Ability.EditorTools
{
    /// <summary>
    /// Menu: Museum ▸ Build Scene ▸ 03 Ability
    /// THE ABILITY DEPARTMENT (기획서 03). 무드: 하얀 라인 드로잉 실험실(레퍼런스) + 메인 컬러 #648E79 색면(정면 벽, 기계 프레임, 바닥 검정 구역, 사인).
    /// ZONE A 반응 검정(책상 콘솔의 빨강·노랑·초록·파랑 버튼 + 목표 표시) / ZONE B 공 잡기(정면 발사 장치 + 검은 점수판) / ZONE C 기록표(결과 패널).
    /// 한 검정 위치에서 순차적으로 진행 (기획서 §4.3 대안). Player stands at origin facing +Z.
    /// </summary>
    public static class AbilitySceneBuilder
    {
        const string HallDir = "Assets/_Museum/Halls/03_Ability/";
        const string ScenePath = HallDir + "Ability.unity";
        const string MatDir = HallDir + "Materials/";
        const string XROriginPrefab = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/Prefabs/XR Origin (XR Rig).prefab";
        const float RoomW = 8f, RoomH = 3.6f, FrontZ = 5.6f, BackZ = -2.6f;
        const float LauncherFaceZ = 4.2f;

        static Shader Toon => Shader.Find("Museum/Ability/Toon");
        static GameObject UIPrefab(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + n + ".prefab");

        // palette-derived tones
        static Color White => MuseumPalette.Ivory;
        static Color WhiteShade => Color.Lerp(MuseumPalette.Ivory, MuseumPalette.CorridorWall, 0.75f);
        static Color FloorTone => Color.Lerp(MuseumPalette.Ivory, MuseumPalette.LightGray, 0.45f);
        static Color Line => MuseumPalette.Charcoal;
        static Color PanelGray => Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.LightGray, 0.32f);

        [MenuItem("Museum/Build Scene/03 Ability")]
        public static void Build()
        {
            if (UIPrefab("UI_InstructionPanel") == null) MuseumUIBuilder.BuildAll();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ── materials
            var mWall = ToonMat("M_AB_Wall", White, Color.Lerp(White, WhiteShade, 0.5f), 0.3f, 0f, false);
            var mCeil = ToonMat("M_AB_Ceiling", White, White, 0.3f, 0f, false);
            var mFloor = ToonMat("M_AB_Floor", FloorTone, Color.Lerp(FloorTone, MuseumPalette.CorridorWall, 0.6f), 0.35f, 0f, false);
            var mLine = ToonMat("M_AB_Line", Line, Line, 0.5f, 0f, false);
            var mGrid = ToonMat("M_AB_Grid", MuseumPalette.LightGray, MuseumPalette.LightGray, 0.5f, 0f, false);
            var mObj = ToonMat("M_AB_Object", White, WhiteShade, 0.45f, 0.012f, true);
            var mObjSmooth = ToonMat("M_AB_ObjectRound", White, WhiteShade, 0.45f, 0.006f, false);
            var mPanel = ToonMat("M_AB_PanelGray", PanelGray, Color.Lerp(PanelGray, Line, 0.3f), 0.45f, 0.01f, true);
            var mHole = ToonMat("M_AB_Hole", Line, Line, 0.5f, 0f, false);
            var mHand = ToonMat("M_AB_Hand", White, WhiteShade, 0.42f, 0.0028f, false);
            var accents = new[] { MuseumPalette.Weight, MuseumPalette.Body, MuseumPalette.Ability, MuseumPalette.DoNothing };
            var accentNames = new[] { "Orange", "Blue", "Green", "Red" };
            var mBall = new Material[4]; var mRing = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                mBall[i] = ToonMat("M_AB_Ball_" + accentNames[i], accents[i], Color.Lerp(accents[i], Line, 0.3f), 0.42f, 0.004f, false, 0.7f);
                mRing[i] = ToonMat("M_AB_Ring_" + accentNames[i], accents[i], Color.Lerp(accents[i], Line, 0.25f), 0.45f, 0.004f, false, 0.4f);
            }
            var mGreen = ToonMat("M_AB_Green", MuseumPalette.Ability, Color.Lerp(MuseumPalette.Ability, Line, 0.25f), 0.45f, 0.01f, true);
            var mGreenFlat = ToonMat("M_AB_GreenFlat", MuseumPalette.Ability, Color.Lerp(MuseumPalette.Ability, Line, 0.15f), 0.3f, 0f, false);
            var mDisplay = ToonMat("M_AB_Display", MuseumPalette.Black, MuseumPalette.Black, 0.5f, 0.006f, true);
            var btnColors = new[] { MuseumPalette.Error, MuseumPalette.Warning, MuseumPalette.Success, MuseumPalette.Body };
            var btnNames = new[] { "Red", "Yellow", "Green", "Blue" };
            var mBtn = new Material[4];
            for (int i = 0; i < 4; i++) mBtn[i] = ToonMat("M_AB_Button_" + btnNames[i], btnColors[i], Color.Lerp(btnColors[i], Line, 0.3f), 0.42f, 0.004f, false, 0.7f);
            var mRingDark = ToonMat("M_AB_ButtonRing", MuseumPalette.Charcoal, MuseumPalette.Charcoal, 0.5f, 0.003f, false);
            var mRingLit = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "M_AB_ButtonRingLit.mat");
            if (mRingLit == null) { mRingLit = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(mRingLit, MatDir + "M_AB_ButtonRingLit.mat"); }
            mRingLit.SetColor("_BaseColor", MuseumPalette.LightCoolWhite);

            // ── lighting: soft top-left key for clear 2-tone shading (toon shader ignores intensity)
            var sun = MuseumEnvironmentKit.ApplyGalleryLighting();
            sun.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            sun.color = MuseumPalette.LightCoolWhite;
            sun.shadowStrength = 0.6f;

            // ── room: white line-drawing lab
            var room = new GameObject("Room").transform;
            float depth = FrontZ - BackZ, cz = (FrontZ + BackZ) / 2f;
            MuseumEnvironmentKit.WorldBox("Floor", room, new Vector3(0, -0.05f, cz), new Vector3(RoomW, 0.1f, depth), mFloor, 1f);
            MuseumEnvironmentKit.WorldBox("Ceiling", room, new Vector3(0, RoomH + 0.05f, cz), new Vector3(RoomW, 0.1f, depth), mCeil, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Front", room, new Vector3(0, RoomH / 2, FrontZ + 0.1f), new Vector3(RoomW + 0.4f, RoomH, 0.2f), mWall, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Back", room, new Vector3(0, RoomH / 2, BackZ - 0.1f), new Vector3(RoomW + 0.4f, RoomH, 0.2f), mWall, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Left", room, new Vector3(-RoomW / 2 - 0.1f, RoomH / 2, cz), new Vector3(0.2f, RoomH, depth), mWall, 1f);
            MuseumEnvironmentKit.WorldBox("Wall_Right", room, new Vector3(RoomW / 2 + 0.1f, RoomH / 2, cz), new Vector3(0.2f, RoomH, depth), mWall, 1f);
            // drawn edges (the room reads like a sketch)
            const float L = 0.018f;
            var lines = new GameObject("Lines").transform; lines.SetParent(room, false);
            foreach (float y in new[] { L / 2, RoomH - L / 2 })
            {
                Strip(lines, new Vector3(0, y, FrontZ - L / 2), new Vector3(RoomW, L, L), mLine);
                Strip(lines, new Vector3(0, y, BackZ + L / 2), new Vector3(RoomW, L, L), mLine);
                Strip(lines, new Vector3(-RoomW / 2 + L / 2, y, cz), new Vector3(L, L, depth), mLine);
                Strip(lines, new Vector3(RoomW / 2 - L / 2, y, cz), new Vector3(L, L, depth), mLine);
            }
            foreach (float x in new[] { -RoomW / 2 + L / 2, RoomW / 2 - L / 2 })
            foreach (float z in new[] { FrontZ - L / 2, BackZ + L / 2 })
                Strip(lines, new Vector3(x, RoomH / 2, z), new Vector3(L, RoomH, L), mLine);
            // faint floor grid (1.2 m)
            var grid = new GameObject("FloorGrid").transform; grid.SetParent(room, false);
            for (float x = -3.6f; x <= 3.61f; x += 1.2f) Strip(grid, new Vector3(x, 0.001f, cz), new Vector3(0.012f, 0.002f, depth), mGrid);
            for (float z = BackZ + 0.8f; z < FrontZ; z += 1.2f) Strip(grid, new Vector3(0, 0.001f, z), new Vector3(RoomW, 0.002f, 0.012f), mGrid);
            // stand circle
            // entrance door behind
            var door = new GameObject("EntranceDoor").transform; door.SetParent(room, false);
            Box("Door_Leaf", door, new Vector3(0, 1.075f, BackZ + 0.02f), new Vector3(1.0f, 2.15f, 0.04f), mObj, false);

            // main color fields (기획서 03 §4.2): front wall panel behind the test machines + floor test zone
            NoColBox("FrontPanel", room, new Vector3(0, 1.85f, FrontZ - 0.02f), new Vector3(6.6f, 3.0f, 0.03f), mGreenFlat);
            var dept = WorldText("Dept", room, new Vector3(-2.25f, 2.95f, FrontZ - 0.04f), 1900, 260, MuseumUIBuilder.EnBold, 104, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "THE ABILITY\nDEPARTMENT");
            dept.characterSpacing = 4;
            WorldText("DeptSub", room, new Vector3(-2.25f, 2.66f, FrontZ - 0.04f), 1900, 160, MuseumUIBuilder.KrRegular, 50, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "능력 검정 부서\nHOW MUCH OF YOUR ABILITY IS YOURS?");
            WorldText("DeptNo", room, new Vector3(2.25f, 2.95f, FrontZ - 0.04f), 1900, 260, MuseumUIBuilder.Numeric, 150, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, "AD-03");
            float zs = 1.1f, zt = 0.05f;
            NoColBox("Zone_F", room, new Vector3(0, 0.004f, zs / 2), new Vector3(zs, 0.004f, zt), mGreenFlat);
            NoColBox("Zone_B", room, new Vector3(0, 0.004f, -zs / 2), new Vector3(zs, 0.004f, zt), mGreenFlat);
            NoColBox("Zone_L", room, new Vector3(-zs / 2, 0.004f, 0), new Vector3(zt, 0.004f, zs), mGreenFlat);
            NoColBox("Zone_R", room, new Vector3(zs / 2, 0.004f, 0), new Vector3(zt, 0.004f, zs), mGreenFlat);
            var zoneLabel = WorldText("ZoneLabel", room, new Vector3(0, 0.008f, -0.42f), 900, 120, MuseumUIBuilder.EnBold, 64, MuseumPalette.Ability, TextAlignmentOptions.Center, "TEST AREA · 03");
            zoneLabel.transform.parent.localRotation = Quaternion.Euler(90f, 0, 0);

            // ── ball machine (white rounded console with 4 colored ports)
            var machine = new GameObject("BallMachine").transform; machine.SetParent(room, false);
            Box("Plinth", machine, new Vector3(0, 0.36f, LauncherFaceZ + 0.4f), new Vector3(2.2f, 0.72f, 0.7f), mObj, true);
            Box("Body", machine, new Vector3(0, 1.38f, LauncherFaceZ + 0.35f), new Vector3(2.5f, 1.3f, 0.7f), mObj, true);
            Box("Body_Top", machine, new Vector3(0, 2.08f, LauncherFaceZ + 0.45f), new Vector3(2.3f, 0.1f, 0.5f), mObj, true);
            Box("Frame_L", machine, new Vector3(-1.3f, 1.38f, LauncherFaceZ + 0.35f), new Vector3(0.1f, 1.4f, 0.74f), mGreen, true);
            Box("Frame_R", machine, new Vector3(1.3f, 1.38f, LauncherFaceZ + 0.35f), new Vector3(0.1f, 1.4f, 0.74f), mGreen, true);
            Box("Plinth_Band", machine, new Vector3(0, 0.66f, LauncherFaceZ + 0.04f), new Vector3(2.2f, 0.08f, 0.02f), mGreen, false);
            var machineLabel = WorldText("MachineLabel", machine, new Vector3(-1.1f + 0.22f, 1.93f, LauncherFaceZ - 0.003f), 600, 60,
                MuseumUIBuilder.EnBold, 40, MuseumPalette.Black, TextAlignmentOptions.TopLeft, "CATCH TEST · LAUNCHER 03");
            machineLabel.characterSpacing = 6;
            machineLabel.transform.parent.localRotation = Quaternion.identity;
            var ports = new Transform[4];
            float[] px = { -0.81f, -0.27f, 0.27f, 0.81f };
            for (int i = 0; i < 4; i++)
            {
                var ring = Prim(PrimitiveType.Cylinder, $"Port{i}_Ring", machine, new Vector3(px[i], 1.38f, LauncherFaceZ - 0.012f), new Vector3(0.3f, 0.012f, 0.3f), mRing[i], false);
                ring.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                var hole = Prim(PrimitiveType.Cylinder, $"Port{i}_Hole", machine, new Vector3(px[i], 1.38f, LauncherFaceZ - 0.022f), new Vector3(0.2f, 0.004f, 0.2f), mHole, false);
                hole.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                var mouth = new GameObject($"Port{i}_Mouth").transform;
                mouth.SetParent(machine, false);
                mouth.localPosition = new Vector3(px[i], 1.38f, LauncherFaceZ);
                mouth.localRotation = Quaternion.Euler(0, 180f, 0); // forward = toward the player
                ports[i] = mouth;
            }

            // ── scoreboard: black display with corner brackets (검정 진행 UI)
            var board = new GameObject("Scoreboard").transform; board.SetParent(room, false);
            var boardZ = LauncherFaceZ + 0.5f;
            Box("Board_Back", board, new Vector3(0, 2.66f, boardZ), new Vector3(2.3f, 1.0f, 0.08f), mObj, false);
            Box("Board_Window", board, new Vector3(0, 2.66f, boardZ - 0.05f), new Vector3(2.04f, 0.8f, 0.02f), mDisplay, false);
            float bx = 1.02f, by = 0.4f, bl = 0.12f, bt = 0.022f, bz = boardZ - 0.065f;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sy in new[] { -1, 1 })
            {
                Box("Bracket_H", board, new Vector3(sx * (bx - bl / 2), 2.66f + sy * by, bz), new Vector3(bl, bt, 0.01f), mGreen, false);
                Box("Bracket_V", board, new Vector3(sx * bx, 2.66f + sy * (by - bl / 2), bz), new Vector3(bt, bl, 0.01f), mGreen, false);
            }
            var sbCanvas = MuseumUIBuilder.WorldCanvas("ScoreCanvas", 2000, 780, false);
            sbCanvas.SetParent(board, false);
            sbCanvas.localPosition = new Vector3(0, 2.66f, boardZ - 0.07f);
            sbCanvas.localRotation = Quaternion.identity;
            var sb = sbCanvas.gameObject.AddComponent<Scoreboard>();
            TMPro.TextMeshProUGUI T(string n, TMP_FontAsset f, float size, Color c, TextAlignmentOptions al, float x, float y, float w, float h)
            { var t = MuseumUIBuilder.Text(n, sbCanvas, f, size, c, al, ""); MuseumUIBuilder.TopLeft(t.rectTransform, x, y, w, h); return t; }
            sb.testName = T("TestName", MuseumUIBuilder.EnBold, 84, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 80, 50, 1100, 110); sb.testName.characterSpacing = 6;
            sb.stageText = T("Stage", MuseumUIBuilder.Numeric, 64, MuseumPalette.Ability, TextAlignmentOptions.TopLeft, 80, 160, 700, 90);
            sb.timeText = T("Time", MuseumUIBuilder.Numeric, 64, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 700, 160, 400, 90);
            sb.scoreText = T("Score", MuseumUIBuilder.Numeric, 230, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, 1060, 20, 860, 260);
            sb.comboText = T("Combo", MuseumUIBuilder.EnBold, 70, MuseumPalette.Warning, TextAlignmentOptions.TopRight, 1060, 280, 860, 90);
            sb.countText = T("Count", MuseumUIBuilder.Numeric, 64, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 80, 260, 700, 90);
            sb.statusText = T("Status", MuseumUIBuilder.KrBold, 70, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 80, 380, 1840, 100);
            sb.popupText = T("Popup", MuseumUIBuilder.EnBold, 110, MuseumPalette.Warning, TextAlignmentOptions.Center, 600, 370, 800, 130);
            sb.devText = T("Dev", MuseumUIBuilder.Numeric, 34, MuseumPalette.Warning, TextAlignmentOptions.BottomLeft, 80, 720, 1840, 50);
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            for (int i = 0; i < 10; i++)
            {
                var dot = MuseumUIBuilder.Img($"Dot{i}", sbCanvas, PanelGray);
                dot.sprite = knob;
                MuseumUIBuilder.TopLeft(dot.rectTransform, 0, 0, 110, 110);
                dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                dot.rectTransform.anchoredPosition = new Vector2(190 + i * 180, -590);
                sb.dots.Add(dot);
            }

            // ── ZONE A: desk console — 4 color buttons (red·yellow·green·blue, numbered) + target display
            var desk = new GameObject("Console").transform; desk.SetParent(room, false);
            desk.localPosition = new Vector3(0, 0, 0.62f);
            Box("Pedestal", desk, new Vector3(0, 0.36f, 0), new Vector3(0.66f, 0.72f, 0.36f), mObj, true);
            Box("Pedestal_Side_L", desk, new Vector3(-0.34f, 0.36f, 0), new Vector3(0.03f, 0.72f, 0.36f), mGreen, true);
            Box("Pedestal_Side_R", desk, new Vector3(0.34f, 0.36f, 0), new Vector3(0.03f, 0.72f, 0.36f), mGreen, true);
            var top = new GameObject("Top").transform; top.SetParent(desk, false);
            top.localPosition = new Vector3(0, 0.76f, -0.02f);
            top.localRotation = Quaternion.Euler(-18f, 0, 0); // tilted toward the player
            Box("TopPlate", top, Vector3.zero, new Vector3(0.78f, 0.05f, 0.46f), mObj, true);
            var colorButtons = new ConsoleButton[4];
            for (int i = 0; i < 4; i++)
            {
                var root = new GameObject($"Button{i + 1}_{btnNames[i]}").transform; root.SetParent(top, false);
                root.localPosition = new Vector3(-0.27f + i * 0.18f, 0.025f, 0.03f);
                var ring = Prim(PrimitiveType.Cylinder, "Ring", root, new Vector3(0, 0.006f, 0), new Vector3(0.15f, 0.006f, 0.15f), mRingDark, true);
                var capGo = Prim(PrimitiveType.Cylinder, "Cap", root, new Vector3(0, 0.03f, 0), new Vector3(0.12f, 0.02f, 0.12f), mBtn[i], true);
                var num = WorldText("Number", root, new Vector3(0, 0.002f, -0.115f), 80, 60, MuseumUIBuilder.EnBold, 44, MuseumPalette.Black, TextAlignmentOptions.Center, (i + 1).ToString());
                num.transform.parent.localRotation = Quaternion.Euler(90f, 0, 0);
                var cb = root.gameObject.AddComponent<ConsoleButton>();
                cb.index = i; cb.cap = capGo.transform; cb.ring = ring.GetComponent<Renderer>(); cb.ringNormal = mRingDark; cb.ringLit = mRingLit;
                colorButtons[i] = cb;
            }
            // target display: small black screen standing at the back of the console
            Box("TargetScreen", desk, new Vector3(0, 0.95f, 0.2f), new Vector3(0.62f, 0.22f, 0.04f), mDisplay, true);
            var tdCanvas = MuseumUIBuilder.WorldCanvas("TargetCanvas", 600, 200, false);
            tdCanvas.SetParent(desk, false);
            tdCanvas.localPosition = new Vector3(0, 0.95f, 0.178f);
            var td = tdCanvas.gameObject.AddComponent<TargetDisplay>();
            td.swatch = MuseumUIBuilder.Img("Swatch", tdCanvas, MuseumPalette.Error);
            td.swatch.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            MuseumUIBuilder.TopLeft(td.swatch.rectTransform, 30, 25, 150, 150);
            td.number = MuseumUIBuilder.Text("Number", tdCanvas, MuseumUIBuilder.Numeric, 140, MuseumPalette.Ivory, TextAlignmentOptions.Center, "");
            MuseumUIBuilder.TopLeft(td.number.rectTransform, 190, 10, 140, 180);
            td.caption = MuseumUIBuilder.Text("Caption", tdCanvas, MuseumUIBuilder.KrBold, 34, MuseumPalette.Ivory, TextAlignmentOptions.MidlineLeft, "");
            MuseumUIBuilder.TopLeft(td.caption.rectTransform, 340, 20, 250, 160);

            // ── XR rig + virtual hands
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab));
            origin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(XRUIInputModule));
            var systems = new GameObject("Systems");
            var rig = systems.AddComponent<XRRig>();
            rig.origin = origin.transform;
            rig.locomotion = XRRig.LocomotionMode.None;
            rig.Resolve();
            var handsRoot = new GameObject("VirtualHands").transform;
            var left = BuildHand(handsRoot, true, rig.leftHand, mHand);
            var right = BuildHand(handsRoot, false, rig.rightHand, mHand);

            foreach (var cb in colorButtons) cb.hands = new[] { left, right };

            // ── balls (pool)
            var ballsRoot = new GameObject("Balls").transform;
            var balls = new List<AbilityBall>();
            for (int i = 0; i < 3; i++)
            {
                var b = Prim(PrimitiveType.Sphere, $"Ball{i}", ballsRoot, Vector3.zero, Vector3.one * 0.13f, mBall[2], true);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                GameObjectUtility.SetStaticEditorFlags(b, 0);
                balls.Add(b.AddComponent<AbilityBall>());
            }

            // ── audio
            var uiAudio = systems.AddComponent<AudioSource>();
            uiAudio.playOnAwake = false; uiAudio.spatialBlend = 0f; uiAudio.volume = 0.8f;
            var launcherGo = new GameObject("LauncherAudio"); launcherGo.transform.SetParent(machine, false);
            launcherGo.transform.localPosition = new Vector3(0, 1.38f, LauncherFaceZ);
            var launcherAudio = launcherGo.AddComponent<AudioSource>();
            launcherAudio.playOnAwake = false; launcherAudio.spatialBlend = 1f; launcherAudio.rolloffMode = AudioRolloffMode.Linear;
            launcherAudio.minDistance = 1f; launcherAudio.maxDistance = 14f;
            var paGo = new GameObject("PA_Speaker"); paGo.transform.position = new Vector3(0, 3.3f, 1.8f);
            var pa = paGo.AddComponent<AudioSource>();
            pa.playOnAwake = false; pa.spatialBlend = 0.4f; pa.rolloffMode = AudioRolloffMode.Linear; pa.minDistance = 3f; pa.maxDistance = 14f;

            // ── UI
            var ui = new GameObject("UI").transform;
            var instr = Place<InstructionPanel>("UI_InstructionPanel", ui, new Vector3(0, 1.45f, 1.45f), Quaternion.identity);
            var result = Place<ResultPanel>("UI_ResultPanel", ui, new Vector3(0, 1.45f, 1.45f), Quaternion.identity);
            result.gameObject.SetActive(false);
            var choice = MuseumUIBuilder.BuildChoicePanel(ui, new Vector3(0, 1.45f, 1.45f), MuseumPalette.Ability);
            choice.gameObject.SetActive(false);
            var exitHold = Place<Transform>("UI_ExitHold", ui, new Vector3(-0.72f, 0.95f, 1.0f), Quaternion.Euler(25f, -30f, 0f));

            // ── game
            var game = systems.AddComponent<AbilityGame>();
            game.rig = rig; game.leftHand = left; game.rightHand = right;
            game.colorButtons = colorButtons; game.colorButtonColors = btnColors; game.targetDisplay = td;
            game.ports = ports; game.ballMaterials = mBall; game.ballColors = accents; game.balls = balls.ToArray();
            game.scoreboard = sb; game.instructionPanel = instr; game.resultPanel = result; game.choicePanel = choice;
            game.exitProgress = exitHold.GetComponentInChildren<MuseumProgressBar>();
            game.uiAudio = uiAudio; game.launcherAudio = launcherAudio; game.paAudio = pa;
            AudioClip C(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(HallDir + "Audio/" + n + ".wav");
            game.welcomeClip = C("ab_welcome"); game.comboClip = C("ab_combo"); game.recordClip = C("ab_record"); game.nextClip = C("ab_next"); game.completeClip = C("ab_complete");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log("[Museum] Ability scene built: " + ScenePath);
        }

        // ───────────── hand ─────────────

        /// <summary>White cartoon hand from primitives. Right hand: palm faces -X, fingers +Z, thumb +Y. Left = mirrored.</summary>
        static VirtualHand BuildHand(Transform parent, bool isLeft, Transform source, Material mat)
        {
            var root = new GameObject(isLeft ? "VirtualHand_L" : "VirtualHand_R").transform;
            root.SetParent(parent, false);
            var model = new GameObject("Model").transform;
            model.SetParent(root, false);
            model.localScale = new Vector3(isLeft ? -1f : 1f, 1f, 1f);
            Part(PrimitiveType.Sphere, "Palm", model, new Vector3(0, -0.004f, 0.0f), new Vector3(0.032f, 0.088f, 0.1f), Quaternion.identity, mat);
            Part(PrimitiveType.Sphere, "Wrist", model, new Vector3(0.002f, -0.006f, -0.068f), new Vector3(0.036f, 0.058f, 0.07f), Quaternion.identity, mat);

            var joints = new List<Transform>();
            float[] fy = { 0.03f, 0.01f, -0.011f, -0.031f };
            float[] splay = { -7f, -1f, 5f, 11f };
            float[][] len = { new[] { 0.042f, 0.027f, 0.022f }, new[] { 0.046f, 0.029f, 0.023f }, new[] { 0.043f, 0.027f, 0.022f }, new[] { 0.034f, 0.021f, 0.018f } };
            float[] rad = { 0.0098f, 0.01f, 0.0096f, 0.0086f };
            Transform indexTip = null;
            for (int f = 0; f < 4; f++)
            {
                var b = new GameObject($"Finger{f}_Base").transform; b.SetParent(model, false);
                b.localPosition = new Vector3(0, fy[f], 0.042f);
                b.localRotation = Quaternion.Euler(splay[f], 0, 0);
                Transform p = b;
                for (int s = 0; s < 3; s++)
                {
                    var j = new GameObject($"J{s}").transform; j.SetParent(p, false);
                    j.localPosition = s == 0 ? Vector3.zero : new Vector3(0, 0, len[f][s - 1]);
                    joints.Add(j);
                    float r = rad[f] * (s == 2 ? 0.9f : 1f);
                    Part(PrimitiveType.Capsule, "Seg", j, new Vector3(0, 0, len[f][s] / 2), new Vector3(r * 2, (len[f][s] + r * 1.2f) / 2, r * 2), Quaternion.Euler(90, 0, 0), mat);
                    p = j;
                }
                if (f == 0)
                {
                    indexTip = new GameObject("IndexTip").transform; indexTip.SetParent(p, false);
                    indexTip.localPosition = new Vector3(0, 0, len[f][2] + 0.006f);
                }
            }
            var thumbBase = new GameObject("Thumb_Base").transform; thumbBase.SetParent(model, false);
            thumbBase.localPosition = new Vector3(-0.006f, 0.034f, -0.022f);
            thumbBase.localRotation = Quaternion.Euler(-48f, -22f, 0);
            var thumbJoints = new List<Transform>();
            Transform tp = thumbBase;
            float[] tl = { 0.036f, 0.028f };
            for (int s = 0; s < 2; s++)
            {
                var j = new GameObject($"TJ{s}").transform; j.SetParent(tp, false);
                j.localPosition = s == 0 ? Vector3.zero : new Vector3(0, 0, tl[0]);
                thumbJoints.Add(j);
                Part(PrimitiveType.Capsule, "Seg", j, new Vector3(0, 0, tl[s] / 2), new Vector3(0.022f, (tl[s] + 0.013f) / 2, 0.022f), Quaternion.Euler(90, 0, 0), mat);
                tp = j;
            }
            var catchPoint = new GameObject("CatchPoint").transform; catchPoint.SetParent(model, false);
            catchPoint.localPosition = new Vector3(-0.02f, 0.0f, 0.035f);

            var vh = root.gameObject.AddComponent<VirtualHand>();
            vh.source = source; vh.isLeft = isLeft; vh.catchPoint = catchPoint; vh.indexTip = indexTip;
            vh.fingerJoints = joints.ToArray(); vh.thumbJoints = thumbJoints.ToArray();
            if (source) root.SetPositionAndRotation(source.position, source.rotation);
            return vh;
        }

        static void Part(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            var go = GameObject.CreatePrimitive(t);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localRotation = rot; go.transform.localScale = scale;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.On;
        }

        // ───────────── helpers ─────────────

        static Material ToonMat(string name, Color baseC, Color shade, float step, float outline, bool boxOutline, float highlight = 0f)
        {
            if (!AssetDatabase.IsValidFolder(HallDir + "Materials")) AssetDatabase.CreateFolder(HallDir.TrimEnd('/'), "Materials");
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null;
            if (isNew) m = new Material(Toon);
            m.shader = Toon;
            m.SetColor("_BaseColor", baseC);
            m.SetColor("_ShadeColor", shade);
            m.SetFloat("_ShadeStep", step);
            m.SetFloat("_ShadeSoft", 0.05f);
            m.SetColor("_OutlineColor", MuseumPalette.Charcoal);
            m.SetFloat("_OutlineWidth", outline);
            m.SetFloat("_OutlineBox", boxOutline ? 1f : 0f);
            m.SetFloat("_Highlight", highlight);
            m.SetShaderPassEnabled("SRPDefaultUnlit", outline > 0f);
            m.enableInstancing = true;
            if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }

        static void NoColBox(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = MuseumEnvironmentKit.WorldBox(name, parent, pos, size, mat, 1f);
            Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        }

        static void Strip(Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = MuseumEnvironmentKit.WorldBox("Line", parent, pos, size, mat, 1f);
            Object.DestroyImmediate(go.GetComponent<BoxCollider>());
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool castShadow)
        {
            var go = MuseumEnvironmentKit.WorldBox(name, parent, pos, size, mat, 1f, castShadow);
            return go;
        }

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
            if (go.GetComponent<Collider>()) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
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
