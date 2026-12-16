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
    /// ABILITY TESTING DEPARTMENT (기획서 03). 무드: 하얀 라인 드로잉 실험실(레퍼런스) + 메인 컬러 #648E79 색면(정면 벽, 기계 프레임, 바닥 검정 구역, 사인).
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

            // ── materials (toon line-drawing + main color #648E79; displays Charcoal/Black)
            var mWall = ToonMat("M_AB_Wall", White, Color.Lerp(White, WhiteShade, 0.5f), 0.3f, 0f, false);
            var mCeil = ToonMat("M_AB_Ceiling", White, White, 0.3f, 0f, false);
            var mFloor = ToonMat("M_AB_Floor", FloorTone, Color.Lerp(FloorTone, MuseumPalette.CorridorWall, 0.6f), 0.35f, 0f, false);
            var mLine = ToonMat("M_AB_Line", Line, Line, 0.5f, 0f, false);
            var mGrid = ToonMat("M_AB_Grid", MuseumPalette.LightGray, MuseumPalette.LightGray, 0.5f, 0f, false);
            var mObj = ToonMat("M_AB_Object", White, WhiteShade, 0.45f, 0.012f, true);
            var mHole = ToonMat("M_AB_Hole", MuseumPalette.Black, MuseumPalette.Black, 0.5f, 0f, false);
            var mHand = ToonMat("M_AB_Hand", White, WhiteShade, 0.42f, 0.0028f, false);
            var mGreen = ToonMat("M_AB_Green", MuseumPalette.Ability, Color.Lerp(MuseumPalette.Ability, Line, 0.25f), 0.45f, 0.01f, true);
            var mGreenFlat = ToonMat("M_AB_GreenFlat", MuseumPalette.Ability, Color.Lerp(MuseumPalette.Ability, Line, 0.15f), 0.3f, 0f, false);
            var mDisplay = ToonMat("M_AB_Display", MuseumPalette.Charcoal, MuseumPalette.Charcoal, 0.5f, 0.006f, true);
            // Interaction Color: game objects use Signal colors (never the exhibition green). Same ball in every stage.
            var mBall = ToonMat("M_AB_Ball", MuseumPalette.SignalYellow, Color.Lerp(MuseumPalette.SignalYellow, Line, 0.28f), 0.42f, 0.004f, false, 0.6f);
            var mBand = ToonMat("M_AB_BallBand", MuseumPalette.Charcoal, MuseumPalette.Charcoal, 0.42f, 0f, false);
            var btnColors = new[] { MuseumPalette.SignalRed, MuseumPalette.SignalYellow, MuseumPalette.SignalGreen, MuseumPalette.SignalBlue };
            var mSignalGreen = ToonMat("M_AB_Signal_Green", MuseumPalette.SignalGreen, Color.Lerp(MuseumPalette.SignalGreen, Line, 0.3f), 0.42f, 0.004f, false, 0.7f);
            var btnNames = new[] { "Red", "Yellow", "Green", "Blue" };
            var symbolNames = new[] { "circle", "triangle", "square", "diamond" };
            var symbols = new Sprite[4];
            var mBtn = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                mBtn[i] = ToonMat("M_AB_Button_" + btnNames[i], btnColors[i], Color.Lerp(btnColors[i], Line, 0.3f), 0.42f, 0.004f, false, 0.7f);
                symbols[i] = MuseumShapeSprites.Get(symbolNames[i]);
            }
            var mRingDark = ToonMat("M_AB_ButtonRing", MuseumPalette.Charcoal, MuseumPalette.Charcoal, 0.5f, 0.003f, false);
            var mLit = UnlitMat("M_AB_LampLit", MuseumPalette.LightCoolWhite);
            var mLampOff = ToonMat("M_AB_LampOff", MuseumPalette.Charcoal, MuseumPalette.Charcoal, 0.5f, 0.003f, false, 0.5f);
            var mPaper = ToonMat("M_AB_Paper", White, White, 0.3f, 0.002f, true);

            // ── lighting
            var sun = MuseumEnvironmentKit.ApplyGalleryLighting();
            sun.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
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
            var grid = new GameObject("FloorGrid").transform; grid.SetParent(room, false);
            for (float x = -3.6f; x <= 3.61f; x += 1.2f) Strip(grid, new Vector3(x, 0.001f, cz), new Vector3(0.012f, 0.002f, depth), mGrid);
            for (float z = BackZ + 0.8f; z < FrontZ; z += 1.2f) Strip(grid, new Vector3(0, 0.001f, z), new Vector3(RoomW, 0.002f, 0.012f), mGrid);
            // back: door to the central hall
            var door = new GameObject("EntranceDoor").transform; door.SetParent(room, false);
            Box("Door_Leaf", door, new Vector3(0, 1.075f, BackZ + 0.02f), new Vector3(1.0f, 2.15f, 0.04f), mObj, false);
            Box("Door_Frame", door, new Vector3(0, 2.2f, BackZ + 0.03f), new Vector3(1.16f, 0.08f, 0.05f), mGreen, false);

            // ── front: department panel (main color field)
            NoColBox("FrontPanel", room, new Vector3(0, 1.85f, FrontZ - 0.02f), new Vector3(6.6f, 3.0f, 0.03f), mGreenFlat);
            var dept = WorldText("Dept", room, new Vector3(-2.25f, 2.95f, FrontZ - 0.04f), 1900, 260, MuseumUIBuilder.EnBold, 100, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "THE ABILITY\nDEPARTMENT");
            dept.characterSpacing = 4;
            WorldText("DeptSub", room, new Vector3(-2.25f, 2.66f, FrontZ - 0.04f), 1900, 160, MuseumUIBuilder.KrRegular, 50, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "능력 검정 부서\nHOW MUCH OF YOUR ABILITY IS YOURS?");
            WorldText("DeptNo", room, new Vector3(2.25f, 2.95f, FrontZ - 0.04f), 1900, 260, MuseumUIBuilder.Numeric, 150, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, "AD-03");

            // ── floor zones: B (catch position, center) + guide lines/labels to A (left) and C (right)
            float zs = 1.1f, zt = 0.05f;
            NoColBox("ZoneB_F", room, new Vector3(0, 0.004f, zs / 2), new Vector3(zs, 0.004f, zt), mGreenFlat);
            NoColBox("ZoneB_B", room, new Vector3(0, 0.004f, -zs / 2), new Vector3(zs, 0.004f, zt), mGreenFlat);
            NoColBox("ZoneB_L", room, new Vector3(-zs / 2, 0.004f, 0), new Vector3(zt, 0.004f, zs), mGreenFlat);
            NoColBox("ZoneB_R", room, new Vector3(zs / 2, 0.004f, 0), new Vector3(zt, 0.004f, zs), mGreenFlat);
            FloorText(room, "ZoneB_Label", new Vector3(0, 0.008f, -0.42f), 0f, "B · CATCH TEST", 56);
            FloorText(room, "ZoneA_Label", new Vector3(-0.28f, 0.008f, 0.32f), 90f, "A · REACTION", 44);
            FloorText(room, "ZoneC_Label", new Vector3(0.28f, 0.008f, 0.32f), -90f, "C · RECORD", 44);
            // launch direction graphic: chevrons from the launcher toward the catch zone
            for (int i = 0; i < 4; i++)
            {
                float z = 3.4f - i * 0.6f;
                var ch = new GameObject("Chevron").transform; ch.SetParent(room, false); ch.localPosition = new Vector3(0, 0.004f, z);
                var l1 = Box("L", ch, new Vector3(-0.09f, 0, 0.06f), new Vector3(0.26f, 0.004f, 0.045f), mGreenFlat, false); NoCol(l1); l1.transform.localRotation = Quaternion.Euler(0, 35f, 0);
                var l2 = Box("R", ch, new Vector3(0.09f, 0, 0.06f), new Vector3(0.26f, 0.004f, 0.045f), mGreenFlat, false); NoCol(l2); l2.transform.localRotation = Quaternion.Euler(0, -35f, 0);
            }

            // ── ZONE B — CATCH UNIT (ABILITY / UNIT 02)
            var machine = new GameObject("CatchUnit").transform; machine.SetParent(room, false);
            Box("Plinth", machine, new Vector3(0, 0.36f, LauncherFaceZ + 0.4f), new Vector3(2.2f, 0.72f, 0.7f), mObj, true);
            Box("Body", machine, new Vector3(0, 1.38f, LauncherFaceZ + 0.35f), new Vector3(2.5f, 1.3f, 0.7f), mObj, true);
            Box("Body_Top", machine, new Vector3(0, 2.08f, LauncherFaceZ + 0.45f), new Vector3(2.3f, 0.1f, 0.5f), mObj, true);
            Box("Frame_L", machine, new Vector3(-1.3f, 1.38f, LauncherFaceZ + 0.35f), new Vector3(0.1f, 1.4f, 0.74f), mGreen, true);
            Box("Frame_R", machine, new Vector3(1.3f, 1.38f, LauncherFaceZ + 0.35f), new Vector3(0.1f, 1.4f, 0.74f), mGreen, true);
            Box("Plinth_Band", machine, new Vector3(0, 0.66f, LauncherFaceZ + 0.04f), new Vector3(2.2f, 0.08f, 0.02f), mGreen, false);
            var unitLabel = WorldText("UnitLabel", machine, new Vector3(-1.1f + 0.36f, 1.94f, LauncherFaceZ - 0.003f), 900, 60, MuseumUIBuilder.EnBold, 40, MuseumPalette.Black, TextAlignmentOptions.TopLeft, "ABILITY / UNIT 02 · CATCH");
            unitLabel.characterSpacing = 4;
            var ports = new Transform[4];
            var lamps = new Renderer[4];
            float[] px = { -0.81f, -0.27f, 0.27f, 0.81f };
            for (int i = 0; i < 4; i++)
            {
                var ring = Prim(PrimitiveType.Cylinder, $"Port{i}_Frame", machine, new Vector3(px[i], 1.38f, LauncherFaceZ - 0.012f), new Vector3(0.3f, 0.012f, 0.3f), mGreen, false);
                ring.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                var hole = Prim(PrimitiveType.Cylinder, $"Port{i}_Hole", machine, new Vector3(px[i], 1.38f, LauncherFaceZ - 0.022f), new Vector3(0.2f, 0.004f, 0.2f), mHole, false);
                hole.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                var lamp = Prim(PrimitiveType.Cylinder, $"Port{i}_Lamp", machine, new Vector3(px[i], 1.62f, LauncherFaceZ - 0.01f), new Vector3(0.05f, 0.008f, 0.05f), mLampOff, false);
                lamp.transform.localRotation = Quaternion.Euler(90f, 0, 0);
                lamps[i] = lamp.GetComponent<Renderer>();
                var mouth = new GameObject($"Port{i}_Mouth").transform;
                mouth.SetParent(machine, false);
                mouth.localPosition = new Vector3(px[i], 1.38f, LauncherFaceZ);
                mouth.localRotation = Quaternion.Euler(0, 180f, 0);
                ports[i] = mouth;
            }

            // big display (Charcoal) — hierarchy: time/target > score/combo > caught/progress > dept/unit
            var board = new GameObject("CatchDisplay").transform; board.SetParent(room, false);
            var boardZ = LauncherFaceZ + 0.5f;
            Box("Board_Back", board, new Vector3(0, 2.66f, boardZ), new Vector3(2.4f, 1.04f, 0.08f), mObj, false);
            Box("Board_Window", board, new Vector3(0, 2.66f, boardZ - 0.05f), new Vector3(2.16f, 0.86f, 0.02f), mDisplay, false);
            var sbCanvas = MuseumUIBuilder.WorldCanvas("CatchCanvas", 2160, 860, false);
            sbCanvas.SetParent(board, false);
            sbCanvas.localPosition = new Vector3(0, 2.66f, boardZ - 0.065f);
            var sb = sbCanvas.gameObject.AddComponent<Scoreboard>();
            var frame = MuseumUIBuilder.Img("Frame", sbCanvas, MuseumPalette.Ability); MuseumUIBuilder.Stretch(frame.rectTransform);
            var inner = MuseumUIBuilder.Img("Inner", sbCanvas, MuseumPalette.Charcoal); MuseumUIBuilder.TopLeft(inner.rectTransform, 12, 12, 2136, 836);
            sb.frame = frame; sb.frameNormal = MuseumPalette.Ability; sb.frameLit = MuseumPalette.LightCoolWhite;
            TMPro.TextMeshProUGUI T(RectTransform parent, string n, TMP_FontAsset f, float size, Color c, TextAlignmentOptions al, float x, float y, float w, float h, string text = "")
            { var t = MuseumUIBuilder.Text(n, parent, f, size, c, al, text); MuseumUIBuilder.TopLeft(t.rectTransform, x, y, w, h); t.textWrappingMode = TextWrappingModes.NoWrap; return t; }
            sb.dept = T(sbCanvas, "Dept", MuseumUIBuilder.EnBold, 44, MuseumPalette.LightGray, TextAlignmentOptions.TopLeft, 70, 44, 1100, 60, "ABILITY TESTING DEPARTMENT  ·  UNIT 02");
            sb.stageText = T(sbCanvas, "Stage", MuseumUIBuilder.Numeric, 52, MuseumPalette.Ability, TextAlignmentOptions.TopRight, 1290, 40, 800, 70);
            sb.testName = T(sbCanvas, "TestName", MuseumUIBuilder.EnBold, 96, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 70, 110, 1100, 120); sb.testName.characterSpacing = 6;
            sb.timeText = T(sbCanvas, "Time", MuseumUIBuilder.Numeric, 96, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, 890, 120, 1200, 120);
            var rule = MuseumUIBuilder.Img("Rule", sbCanvas, MuseumPalette.Ability); MuseumUIBuilder.TopLeft(rule.rectTransform, 70, 250, 2020, 6);
            sb.scoreText = T(sbCanvas, "Score", MuseumUIBuilder.Numeric, 130, MuseumPalette.Ivory, TextAlignmentOptions.MidlineLeft, 70, 280, 1200, 160);
            sb.scoreText.rectTransform.pivot = new Vector2(0f, 0.5f);
            sb.comboText = T(sbCanvas, "Combo", MuseumUIBuilder.EnBold, 110, MuseumPalette.Ability, TextAlignmentOptions.TopRight, 1090, 290, 1000, 140);
            sb.caughtText = T(sbCanvas, "Caught", MuseumUIBuilder.Numeric, 70, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 70, 470, 1100, 90);
            sb.popupText = T(sbCanvas, "Popup", MuseumUIBuilder.EnBold, 84, MuseumPalette.Ability, TextAlignmentOptions.TopRight, 1090, 470, 1000, 100);
            sb.statusText = T(sbCanvas, "Status", MuseumUIBuilder.KrBold, 64, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 70, 590, 2020, 90);
            var track = MuseumUIBuilder.Img("ProgressTrack", sbCanvas, Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.LightGray, 0.25f)); MuseumUIBuilder.TopLeft(track.rectTransform, 70, 712, 2020, 22);
            var fill = MuseumUIBuilder.Img("ProgressFill", track.rectTransform, MuseumPalette.Ability);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(0f, 1f); fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
            sb.progressFill = fill.rectTransform;
            sb.devText = T(sbCanvas, "Dev", MuseumUIBuilder.Numeric, 30, MuseumPalette.Warning, TextAlignmentOptions.TopLeft, 70, 760, 2020, 50);

            // ── ZONE A — REACTION UNIT (left, ABILITY / UNIT 01), faces the player at the center
            var desk = new GameObject("ReactionUnit").transform; desk.SetParent(room, false);
            desk.localPosition = new Vector3(-0.62f, 0, 0.05f);
            desk.localRotation = Quaternion.Euler(0, -90f, 0);   // local -Z → toward the player (+X)
            Box("Pedestal", desk, new Vector3(0, 0.36f, 0), new Vector3(0.66f, 0.72f, 0.36f), mObj, true);
            Box("Pedestal_Side_L", desk, new Vector3(-0.34f, 0.36f, 0), new Vector3(0.03f, 0.72f, 0.36f), mGreen, true);
            Box("Pedestal_Side_R", desk, new Vector3(0.34f, 0.36f, 0), new Vector3(0.03f, 0.72f, 0.36f), mGreen, true);
            WorldText("UnitLabel", desk, new Vector3(0, 0.62f, -0.185f), 620, 60, MuseumUIBuilder.EnBold, 32, MuseumPalette.Black, TextAlignmentOptions.Center, "ABILITY / UNIT 01 · REACTION");
            var top = new GameObject("Top").transform; top.SetParent(desk, false);
            top.localPosition = new Vector3(0, 0.76f, -0.02f);
            top.localRotation = Quaternion.Euler(-18f, 0, 0);
            Box("TopPlate", top, Vector3.zero, new Vector3(0.78f, 0.05f, 0.46f), mObj, true);
            var colorButtons = new ConsoleButton[4];
            for (int i = 0; i < 4; i++)
            {
                var root = new GameObject($"Button{i + 1}_{btnNames[i]}").transform; root.SetParent(top, false);
                root.localPosition = new Vector3(-0.27f + i * 0.18f, 0.025f, 0.03f);
                var ring = Prim(PrimitiveType.Cylinder, "Ring", root, new Vector3(0, 0.006f, 0), new Vector3(0.15f, 0.006f, 0.15f), mRingDark, true);
                var capPivot = new GameObject("CapPivot").transform; capPivot.SetParent(root, false); capPivot.localPosition = new Vector3(0, 0.03f, 0);
                Prim(PrimitiveType.Cylinder, "Cap", capPivot, Vector3.zero, new Vector3(0.12f, 0.02f, 0.12f), mBtn[i], true);
                var sym = MuseumUIBuilder.WorldCanvas("Symbol", 60, 60, false); sym.SetParent(capPivot, false);
                sym.localPosition = new Vector3(0, 0.0205f, 0); sym.localRotation = Quaternion.Euler(90f, 0, 0);
                var symImg = MuseumUIBuilder.Img("Shape", sym, MuseumPalette.Ivory); MuseumUIBuilder.Stretch(symImg.rectTransform); symImg.sprite = symbols[i];
                var num = WorldText("Number", root, new Vector3(0, 0.002f, -0.115f), 160, 60, MuseumUIBuilder.EnBold, 30, MuseumPalette.Black, TextAlignmentOptions.Center, btnNames[i].ToUpper());
                num.transform.parent.localRotation = Quaternion.Euler(90f, 0, 0);
                var cb = root.gameObject.AddComponent<ConsoleButton>();
                cb.index = i; cb.cap = capPivot; cb.capHalfHeight = 0.02f;
                cb.ring = ring.GetComponent<Renderer>(); cb.ringNormal = mRingDark; cb.ringLit = mLit;
                colorButtons[i] = cb;
            }
            // reaction display (Charcoal) on a riser behind the buttons
            Box("DisplayRiser", desk, new Vector3(0, 1.06f, 0.21f), new Vector3(0.76f, 0.44f, 0.05f), mObj, true);
            Box("DisplayFace", desk, new Vector3(0, 1.06f, 0.182f), new Vector3(0.7f, 0.38f, 0.008f), mDisplay, false);
            var rdCanvas = MuseumUIBuilder.WorldCanvas("ReactionCanvas", 700, 380, false);
            rdCanvas.SetParent(desk, false);
            rdCanvas.localPosition = new Vector3(0, 1.06f, 0.177f);
            var rd = rdCanvas.gameObject.AddComponent<ReactionDisplay>();
            rd.stage = T(rdCanvas, "Stage", MuseumUIBuilder.EnBold, 26, MuseumPalette.LightGray, TextAlignmentOptions.TopLeft, 24, 16, 400, 34);
            T(rdCanvas, "Title", MuseumUIBuilder.EnBold, 30, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, 330, 14, 346, 36, "REACTION TEST");
            rd.time = T(rdCanvas, "Time", MuseumUIBuilder.Numeric, 30, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 24, 52, 400, 40);
            rd.level = T(rdCanvas, "Level", MuseumUIBuilder.EnBold, 20, MuseumPalette.Ability, TextAlignmentOptions.TopRight, 330, 58, 346, 30);
            T(rdCanvas, "SeqLabel", MuseumUIBuilder.EnBold, 16, MuseumPalette.LightGray, TextAlignmentOptions.TopLeft, 24, 98, 300, 22, "INPUT SEQUENCE");
            for (int i = 0; i < 4; i++)
            {
                float sx = 24 + i * 120;
                var slotRoot = MuseumUIBuilder.UI($"Slot{i}", rdCanvas); MuseumUIBuilder.TopLeft(slotRoot, sx, 122, 108, 108);
                var frameImg = MuseumUIBuilder.Img("Frame", slotRoot, MuseumPalette.Ivory); MuseumUIBuilder.Stretch(frameImg.rectTransform);
                var sw = MuseumUIBuilder.Img("Swatch", slotRoot, btnColors[0]); MuseumUIBuilder.TopLeft(sw.rectTransform, 8, 8, 92, 92);
                var sy = MuseumUIBuilder.Img("Symbol", slotRoot, MuseumPalette.Ivory); MuseumUIBuilder.TopLeft(sy.rectTransform, 26, 26, 56, 56); sy.sprite = symbols[0];
                var mk = MuseumUIBuilder.Text("Mark", slotRoot, MuseumUIBuilder.EnBold, 44, MuseumPalette.Ivory, TextAlignmentOptions.Center, ""); MuseumUIBuilder.Stretch(mk.rectTransform);
                rd.slots.Add(new ReactionDisplay.Slot { root = slotRoot.gameObject, frame = frameImg, swatch = sw, symbol = sy, mark = mk });
            }
            rd.score = T(rdCanvas, "Score", MuseumUIBuilder.Numeric, 24, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 512, 124, 176, 32);
            rd.combo = T(rdCanvas, "Combo", MuseumUIBuilder.EnBold, 28, MuseumPalette.Ability, TextAlignmentOptions.TopLeft, 512, 162, 176, 36);
            rd.best = T(rdCanvas, "Best", MuseumUIBuilder.Numeric, 17, MuseumPalette.LightGray, TextAlignmentOptions.TopLeft, 512, 206, 176, 24);
            rd.status = T(rdCanvas, "Status", MuseumUIBuilder.KrBold, 30, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 24, 250, 652, 70);
            var rTrack = MuseumUIBuilder.Img("ProgressTrack", rdCanvas, Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.LightGray, 0.25f)); MuseumUIBuilder.TopLeft(rTrack.rectTransform, 24, 340, 652, 12);
            var rFill = MuseumUIBuilder.Img("ProgressFill", rTrack.rectTransform, MuseumPalette.Ability);
            rFill.rectTransform.anchorMin = Vector2.zero; rFill.rectTransform.anchorMax = new Vector2(0f, 1f); rFill.rectTransform.offsetMin = rFill.rectTransform.offsetMax = Vector2.zero;
            rd.progressFill = rFill.rectTransform;

            // ── ZONE C — RECORD UNIT (right, ABILITY / UNIT 03): vertical kiosk with screen, outlet, lamp, done button
            var kiosk = new GameObject("RecordUnit").transform; kiosk.SetParent(room, false);
            kiosk.localPosition = new Vector3(0.86f, 0, 0.05f);
            kiosk.localRotation = Quaternion.Euler(0, 90f, 0);   // local -Z → toward the player (-X)
            Box("Body", kiosk, new Vector3(0, 0.8f, 0), new Vector3(0.56f, 1.6f, 0.38f), mObj, true);
            Box("Frame_L", kiosk, new Vector3(-0.29f, 0.8f, 0), new Vector3(0.03f, 1.6f, 0.4f), mGreen, true);
            Box("Frame_R", kiosk, new Vector3(0.29f, 0.8f, 0), new Vector3(0.03f, 1.6f, 0.4f), mGreen, true);
            Box("Cap", kiosk, new Vector3(0, 1.63f, 0), new Vector3(0.62f, 0.06f, 0.42f), mGreen, true);
            var kLamp = Prim(PrimitiveType.Cylinder, "Lamp", kiosk, new Vector3(0.2f, 1.53f, -0.19f), new Vector3(0.05f, 0.008f, 0.05f), mLampOff, false);
            kLamp.transform.localRotation = Quaternion.Euler(90f, 0, 0);
            WorldText("UnitLabel", kiosk, new Vector3(-0.05f, 1.53f, -0.192f), 400, 40, MuseumUIBuilder.EnBold, 24, MuseumPalette.Black, TextAlignmentOptions.MidlineLeft, "ABILITY / UNIT 03 · RECORD");
            Box("Screen", kiosk, new Vector3(0, 1.28f, -0.19f), new Vector3(0.48f, 0.38f, 0.01f), mDisplay, false);
            var kCanvas = MuseumUIBuilder.WorldCanvas("KioskCanvas", 460, 360, true);
            kCanvas.SetParent(kiosk, false);
            kCanvas.localPosition = new Vector3(0, 1.28f, -0.197f);
            var ru = kiosk.gameObject.AddComponent<RecordUnit>();
            ru.screenTitle = T(kCanvas, "Title", MuseumUIBuilder.EnBold, 30, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 20, 16, 420, 40);
            ru.screenBody = T(kCanvas, "Body", MuseumUIBuilder.KrRegular, 20, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, 20, 64, 420, 160);
            ru.screenBody.textWrappingMode = TextWrappingModes.Normal;
            var btnRow = MuseumUIBuilder.UI("Buttons", kCanvas); MuseumUIBuilder.TopLeft(btnRow, 20, 250, 420, 90);
            var done = (GameObject)PrefabUtility.InstantiatePrefab(UIPrefab("UI_Button_Primary"), btnRow);
            MuseumUIBuilder.TopLeft((RectTransform)done.transform, 0, 0, 250, 80);
            ru.doneButton = done.GetComponent<MuseumButton>(); ru.doneButton.SetText("관람 완료", "→"); ru.doneButton.SetStyle(MuseumButton.Style.Secondary);
            var retry = (GameObject)PrefabUtility.InstantiatePrefab(UIPrefab("UI_Button_Secondary"), btnRow);
            MuseumUIBuilder.TopLeft((RectTransform)retry.transform, 262, 0, 158, 80);
            ru.retryButton = retry.GetComponent<MuseumButton>(); ru.retryButton.SetText("다시", "↺"); ru.retryButton.SetStyle(MuseumButton.Style.Exit);
            ru.screenButtons = btnRow.gameObject;
            // outlet slot + card
            NoColBox("Outlet", kiosk, new Vector3(0, 0.98f, -0.19f), new Vector3(0.26f, 0.02f, 0.012f), mHole);
            var card = new GameObject("Certificate").transform; card.SetParent(kiosk, false);
            var paper = Box("Paper", card, new Vector3(0, 0, -0.15f), new Vector3(0.2f, 0.003f, 0.3f), mPaper, true); NoCol(paper);
            var rc = MuseumUIBuilder.BuildRecordCard(card, MuseumPalette.Ability);
            rc.transform.localPosition = new Vector3(0, 0.0025f, -0.15f);
            rc.transform.localRotation = Quaternion.Euler(90f, 0, 0);      // lying flat, top edge away from the player → readable
            var cardCol = card.gameObject.AddComponent<BoxCollider>(); cardCol.center = new Vector3(0, 0, -0.15f); cardCol.size = new Vector3(0.2f, 0.01f, 0.3f);
            var crb = card.gameObject.AddComponent<Rigidbody>(); crb.isKinematic = true; crb.useGravity = false;
            var grab = card.gameObject.AddComponent<MuseumOfLies.Common.MuseumGrabInteractable>();
            grab.throwOnDetach = false; grab.movementType = UnityEngine.XR.Interaction.Toolkit.Interactables.XRBaseInteractable.MovementType.Instantaneous;
            ru.card = card; ru.record = rc;
            ru.cardHiddenLocal = new Vector3(0, 0.98f, 0.12f);    // inside the body
            ru.cardShownLocal = new Vector3(0, 0.98f, -0.11f);    // ~0.22 m of the 0.3 m card comes out of the slot
            card.localPosition = ru.cardHiddenLocal;
            ru.lamp = kLamp.GetComponent<Renderer>(); ru.lampOff = mLampOff; ru.lampOn = mLit;
            // physical "관람 완료" button under the screen
            var doneRoot = new GameObject("DoneButton").transform; doneRoot.SetParent(kiosk, false);
            doneRoot.localPosition = new Vector3(0.17f, 0.9f, -0.21f); doneRoot.localRotation = Quaternion.Euler(-90f, 0, 0);
            var dRing = Prim(PrimitiveType.Cylinder, "Ring", doneRoot, new Vector3(0, 0.006f, 0), new Vector3(0.1f, 0.006f, 0.1f), mRingDark, true);
            var dPivot = new GameObject("CapPivot").transform; dPivot.SetParent(doneRoot, false); dPivot.localPosition = new Vector3(0, 0.022f, 0);
            Prim(PrimitiveType.Cylinder, "Cap", dPivot, Vector3.zero, new Vector3(0.08f, 0.014f, 0.08f), mSignalGreen, true);
            WorldText("DoneLabel", kiosk, new Vector3(0.17f, 0.81f, -0.192f), 200, 40, MuseumUIBuilder.KrBold, 22, MuseumPalette.Black, TextAlignmentOptions.Center, "관람 완료");
            var doneCb = doneRoot.gameObject.AddComponent<ConsoleButton>();
            doneCb.cap = dPivot; doneCb.capHalfHeight = 0.014f; doneCb.radius = 0.05f;
            doneCb.ring = dRing.GetComponent<Renderer>(); doneCb.ringNormal = mRingDark; doneCb.ringLit = mLit;
            ru.doneConsole = doneCb;
            var printGo = new GameObject("PrintAudio"); printGo.transform.SetParent(kiosk, false); printGo.transform.localPosition = new Vector3(0, 0.98f, -0.1f);
            ru.source = printGo.AddComponent<AudioSource>(); ru.source.playOnAwake = false; ru.source.spatialBlend = 1f; ru.source.minDistance = 0.5f;

            // ── XR rig + virtual hands
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(XROriginPrefab));
            origin.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(XRUIInputModule));
            var systems = new GameObject("Systems");
            var rig = systems.AddComponent<XRRig>();
            rig.origin = origin.transform;
            rig.locomotion = XRRig.LocomotionMode.LeftStickWalk;
            rig.Resolve();
            var handsRoot = new GameObject("VirtualHands").transform;
            var handMat = MuseumOfLies.EditorTools.MuseumHandKit.Material ?? mHand;   // 공통 손 재질 (외곽선 없음)
            var left = BuildHand(handsRoot, true, rig.leftHand, handMat);
            var right = BuildHand(handsRoot, false, rig.rightHand, handMat);
            foreach (var cb in colorButtons) cb.hands = new[] { left, right };
            doneCb.hands = new[] { left, right };

            // ── balls (pool): identical ivory ball with a main-color band in every stage
            var ballsRoot = new GameObject("Balls").transform;
            var balls = new List<AbilityBall>();
            for (int i = 0; i < 3; i++)
            {
                var b = Prim(PrimitiveType.Sphere, $"Ball{i}", ballsRoot, Vector3.zero, Vector3.one * 0.13f, mBall, true);
                var band = Prim(PrimitiveType.Cylinder, "Band", b.transform, Vector3.zero, new Vector3(1.02f, 0.09f, 1.02f), mBand, false);
                GameObjectUtility.SetStaticEditorFlags(b, 0); GameObjectUtility.SetStaticEditorFlags(band, 0);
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

            // ── UI (front)
            var ui = new GameObject("UI").transform;
            var instr = Place<InstructionPanel>("UI_ExhibitionIntro", ui, new Vector3(0, 1.45f, 1.45f), Quaternion.identity);
            var choice = MuseumUIBuilder.BuildChoicePanel(ui, new Vector3(0, 1.45f, 1.45f), MuseumPalette.Ability);
            choice.gameObject.SetActive(false);
            var exitHold = Place<Transform>("UI_ExitHold", ui, new Vector3(-0.35f, 0.62f, 0.75f), Quaternion.Euler(40f, -15f, 0f));

            // ── game
            var game = systems.AddComponent<AbilityGame>();
            game.rig = rig; game.leftHand = left; game.rightHand = right;
            game.colorButtons = colorButtons; game.colorButtonColors = btnColors; game.buttonSymbols = symbols; game.reactionDisplay = rd;
            game.ports = ports; game.portLamps = lamps; game.lampOff = mLampOff; game.lampOn = mLit;
            game.ballMaterial = mBall; game.balls = balls.ToArray();
            game.scoreboard = sb; game.recordUnit = ru; game.instructionPanel = instr; game.choicePanel = choice;
            game.exitProgress = exitHold.GetComponentInChildren<MuseumProgressBar>();
            game.uiAudio = uiAudio; game.launcherAudio = launcherAudio; game.paAudio = pa;
            AudioClip C(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>(HallDir + "Audio/" + n + ".wav");
            game.welcomeClip = C("ab_welcome"); game.reactionGuideClip = C("ab_reaction_guide"); game.catchGuideClip = C("ab_catch_guide");
            game.comboClip = C("ab_combo"); game.recordClip = C("ab_record"); game.nextClip = C("ab_next"); game.issueClip = C("ab_issue"); game.completeClip = C("ab_complete");

            MuseumNarrativeKit.AddDialogueSystem();
            var bridge = systems.gameObject.AddComponent<ExhibitionFlow>();
            bridge.exhibitionId = "Ability";
            bridge.issuer = MuseumNarrativeKit.AddIssuer(null, new Vector3(0.8f, 1.05f, 0.6f), null);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Debug.Log("[Museum] Ability scene built: " + ScenePath);
        }

        static void FloorText(Transform parent, string name, Vector3 pos, float yaw, string text, float size)
        {
            var t = WorldText(name, parent, pos, 700, 90, MuseumUIBuilder.EnBold, size, MuseumPalette.Ability, TextAlignmentOptions.Center, text);
            t.transform.parent.localRotation = Quaternion.Euler(90f, yaw, 0);
            t.characterSpacing = 4;
        }

        static GameObject NoCol(GameObject go) { var c = go.GetComponent<Collider>(); if (c) Object.DestroyImmediate(c); return go; }

        static Material UnlitMat(string name, Color c)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + name + ".mat");
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, MatDir + name + ".mat"); }
            m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m);
            return m;
        }

        // ───────────── hand ─────────────

        /// <summary>White cartoon hand from primitives. Right hand: palm faces -X, fingers +Z, thumb +Y. Left = mirrored.</summary>
        public static VirtualHand BuildHand(Transform parent, bool isLeft, Transform source, Material mat)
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
