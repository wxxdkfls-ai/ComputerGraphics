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
    /// 무드 레퍼런스(사용자 제공): 하얀 공간 + 검은 외곽선 라인 드로잉, 둥근 흰 기계, 원색 버튼, 하얀 손.
    /// → 다른 체험관(노출 콘크리트)과 달리 이 방만 "하얀 라인 드로잉 실험실". 색은 모두 MuseumPalette 토큰.
    /// Player stands at origin facing +Z. Launcher 4.2 m ahead. Desk with the start button 0.6 m ahead.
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
            var mButtonBase = ToonMat("M_AB_ButtonBase", MuseumPalette.LightGray, Color.Lerp(MuseumPalette.LightGray, Line, 0.2f), 0.45f, 0.004f, false);
            var accents = new[] { MuseumPalette.Weight, MuseumPalette.Body, MuseumPalette.Ability, MuseumPalette.DoNothing };
            var accentNames = new[] { "Orange", "Blue", "Green", "Red" };
            var mBall = new Material[4]; var mRing = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                mBall[i] = ToonMat("M_AB_Ball_" + accentNames[i], accents[i], Color.Lerp(accents[i], Line, 0.3f), 0.42f, 0.004f, false, 0.7f);
                mRing[i] = ToonMat("M_AB_Ring_" + accentNames[i], accents[i], Color.Lerp(accents[i], Line, 0.25f), 0.45f, 0.004f, false, 0.4f);
            }
            var mStart = ToonMat("M_AB_StartButton", MuseumPalette.Ability, Color.Lerp(MuseumPalette.Ability, Line, 0.3f), 0.42f, 0.004f, false, 0.7f);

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
            var standOuter = Prim(PrimitiveType.Cylinder, "StandRing", room, new Vector3(0, 0.003f, 0), new Vector3(0.8f, 0.002f, 0.8f), mLine, false);
            Prim(PrimitiveType.Cylinder, "StandRing_Inner", room, new Vector3(0, 0.005f, 0), new Vector3(0.76f, 0.002f, 0.76f), mFloor, false);
            // entrance door behind
            var door = new GameObject("EntranceDoor").transform; door.SetParent(room, false);
            Box("Door_Leaf", door, new Vector3(0, 1.075f, BackZ + 0.02f), new Vector3(1.0f, 2.15f, 0.04f), mObj, false);

            // hall label (front wall, top-left) — Black text on white, accent underline
            var hallLabel = WorldText("HallLabel", room, new Vector3(-3.75f + 1.2f, 3.15f, FrontZ - 0.01f), 2400, 200,
                MuseumUIBuilder.KrBold, 140, MuseumPalette.Black, TextAlignmentOptions.TopLeft, "03  내 손이 먼저 알고 있었다");
            WorldText("HallSub", room, new Vector3(-3.75f + 1.2f, 2.95f, FrontZ - 0.01f), 2400, 90,
                MuseumUIBuilder.KrRegular, 60, MuseumPalette.Black, TextAlignmentOptions.TopLeft, "능력 — 당신의 손은 얼마나 빠를까?");
            Box("HallLabel_Line", room, new Vector3(-3.75f + 0.3f, 2.8f, FrontZ - 0.012f), new Vector3(0.6f, 0.016f, 0.006f), ToonMat("M_AB_AccentLine", MuseumPalette.Ability, MuseumPalette.Ability, 0.5f, 0f, false), false);

            // ── ball machine (white rounded console with 4 colored ports)
            var machine = new GameObject("BallMachine").transform; machine.SetParent(room, false);
            Box("Plinth", machine, new Vector3(0, 0.36f, LauncherFaceZ + 0.4f), new Vector3(2.2f, 0.72f, 0.7f), mObj, true);
            Box("Body", machine, new Vector3(0, 1.38f, LauncherFaceZ + 0.35f), new Vector3(2.5f, 1.3f, 0.7f), mObj, true);
            Box("Body_Top", machine, new Vector3(0, 2.08f, LauncherFaceZ + 0.45f), new Vector3(2.3f, 0.1f, 0.5f), mObj, true);
            var machineLabel = WorldText("MachineLabel", machine, new Vector3(-1.1f + 0.22f, 1.93f, LauncherFaceZ - 0.003f), 600, 60,
                MuseumUIBuilder.EnBold, 40, MuseumPalette.Black, TextAlignmentOptions.TopLeft, "BALL MACHINE");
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

            // ── scoreboard (gray window with corner brackets, colored dots — like the reference indicator)
            var board = new GameObject("Scoreboard").transform; board.SetParent(room, false);
            var boardZ = LauncherFaceZ + 0.5f;
            Box("Board_Back", board, new Vector3(0, 2.72f, boardZ), new Vector3(2.1f, 0.95f, 0.08f), mObj, false);
            Box("Board_Window", board, new Vector3(0, 2.72f, boardZ - 0.05f), new Vector3(1.8f, 0.72f, 0.02f), mPanel, false);
            float bx = 0.9f, by = 0.36f, bl = 0.12f, bt = 0.022f, bz = boardZ - 0.065f;
            foreach (int sx in new[] { -1, 1 })
            foreach (int sy in new[] { -1, 1 })
            {
                Box("Bracket_H", board, new Vector3(sx * (bx - bl / 2), 2.72f + sy * by, bz), new Vector3(bl, bt, 0.01f), mLine, false);
                Box("Bracket_V", board, new Vector3(sx * bx, 2.72f + sy * (by - bl / 2), bz), new Vector3(bt, bl, 0.01f), mLine, false);
            }
            var sbCanvas = MuseumUIBuilder.WorldCanvas("ScoreCanvas", 1760, 700, false);
            sbCanvas.SetParent(board, false);
            sbCanvas.localPosition = new Vector3(0, 2.72f, boardZ - 0.07f);
            sbCanvas.localRotation = Quaternion.identity;
            var sb = sbCanvas.gameObject.AddComponent<Scoreboard>();
            sb.roundText = MuseumUIBuilder.Text("Round", sbCanvas, MuseumUIBuilder.EnBold, 92, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "ROUND 1");
            MuseumUIBuilder.TopLeft(sb.roundText.rectTransform, 90, 50, 760, 120);
            sb.roundText.characterSpacing = 6;
            sb.scoreText = MuseumUIBuilder.Text("Score", sbCanvas, MuseumUIBuilder.Numeric, 250, MuseumPalette.Ivory, TextAlignmentOptions.TopRight, "00 / 10");
            MuseumUIBuilder.TopLeft(sb.scoreText.rectTransform, 820, 10, 860, 300);
            sb.statusText = MuseumUIBuilder.Text("Status", sbCanvas, MuseumUIBuilder.KrBold, 78, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "");
            MuseumUIBuilder.TopLeft(sb.statusText.rectTransform, 90, 190, 1000, 120);
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            for (int i = 0; i < 10; i++)
            {
                var dot = MuseumUIBuilder.Img($"Dot{i}", sbCanvas, PanelGray);
                dot.sprite = knob;
                MuseumUIBuilder.TopLeft(dot.rectTransform, 0, 0, 120, 120);
                dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                dot.rectTransform.anchoredPosition = new Vector2(150 + i * 162, -480);
                sb.dots.Add(dot);
            }

            // ── desk console with the start button (poke with the visible hand)
            var desk = new GameObject("Console").transform; desk.SetParent(room, false);
            desk.localPosition = new Vector3(0, 0, 0.62f);
            Box("Pedestal", desk, new Vector3(0, 0.36f, 0), new Vector3(0.62f, 0.72f, 0.36f), mObj, true);
            var top = new GameObject("Top").transform; top.SetParent(desk, false);
            top.localPosition = new Vector3(0, 0.76f, -0.02f);
            top.localRotation = Quaternion.Euler(-18f, 0, 0); // tilted toward the player
            Box("TopPlate", top, Vector3.zero, new Vector3(0.74f, 0.05f, 0.46f), mObj, true);
            var btnRoot = new GameObject("StartButton").transform; btnRoot.SetParent(top, false);
            btnRoot.localPosition = new Vector3(0.1f, 0.025f, 0.02f);
            Prim(PrimitiveType.Cylinder, "Base", btnRoot, new Vector3(0, 0.008f, 0), new Vector3(0.2f, 0.008f, 0.2f), mButtonBase, true);
            var cap = Prim(PrimitiveType.Cylinder, "Cap", btnRoot, new Vector3(0, 0.035f, 0), new Vector3(0.15f, 0.022f, 0.15f), mStart, true);
            var deskLabel = WorldText("Label", top, new Vector3(-0.2f, 0.026f, 0.02f), 260, 200, MuseumUIBuilder.EnBold, 44, MuseumPalette.Black, TextAlignmentOptions.Center, "READY\n<size=60%>눌러서 시작</size>");
            deskLabel.transform.parent.localRotation = Quaternion.Euler(90f, 0, 0);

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

            var button = btnRoot.gameObject.AddComponent<ConsoleButton>();
            button.cap = cap.transform;
            button.hands = new[] { left, right };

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

            // ── UI
            var ui = new GameObject("UI").transform;
            var instr = Place<InstructionPanel>("UI_InstructionPanel", ui, new Vector3(0, 1.45f, 1.45f), Quaternion.identity);
            var result = Place<ResultPanel>("UI_ResultPanel", ui, new Vector3(0, 1.45f, 1.45f), Quaternion.identity);
            result.gameObject.SetActive(false);
            var scale = BuildScalePanel(ui, new Vector3(0, 1.45f, 1.45f));
            scale.gameObject.SetActive(false);
            var exitHold = Place<Transform>("UI_ExitHold", ui, new Vector3(-0.72f, 0.95f, 1.0f), Quaternion.Euler(25f, -30f, 0f));

            // ── game
            var game = systems.AddComponent<AbilityGame>();
            game.rig = rig; game.leftHand = left; game.rightHand = right; game.consoleButton = button;
            game.ports = ports; game.ballMaterials = mBall; game.ballColors = accents; game.balls = balls.ToArray();
            game.scoreboard = sb; game.instructionPanel = instr; game.resultPanel = result; game.scalePanel = scale;
            game.exitProgress = exitHold.GetComponentInChildren<MuseumProgressBar>();
            game.uiAudio = uiAudio; game.launcherAudio = launcherAudio;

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

        // ───────────── question panel ─────────────

        static ScalePanel BuildScalePanel(Transform parent, Vector3 pos)
        {
            const float W = 1200, H = 640, P = 64;
            var root = MuseumUIBuilder.WorldCanvas("UI_ScalePanel", W, H, true);
            root.SetParent(parent, false);
            root.localPosition = pos;
            var bg = MuseumUIBuilder.Img("Background", root, MuseumPalette.Ivory, true);
            MuseumUIBuilder.Stretch(bg.rectTransform);
            var sp = root.gameObject.AddComponent<ScalePanel>();
            sp.accentBar = MuseumUIBuilder.Img("AccentBar", root, MuseumPalette.Ability);
            MuseumUIBuilder.TopLeft(sp.accentBar.rectTransform, 0, 0, 12, H);
            sp.eyebrow = MuseumUIBuilder.Text("Eyebrow", root, MuseumUIBuilder.KrBold, MuseumTypeScale.Caption, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "03 — 예측");
            MuseumUIBuilder.TopLeft(sp.eyebrow.rectTransform, P, 52, W - 2 * P, 40);
            sp.title = MuseumUIBuilder.Text("Title", root, MuseumUIBuilder.KrBold, 52, MuseumPalette.Black, TextAlignmentOptions.TopLeft, "질문");
            MuseumUIBuilder.TopLeft(sp.title.rectTransform, P, 100, W - 2 * P, 140);
            sp.body = MuseumUIBuilder.Text("Body", root, MuseumUIBuilder.KrRegular, MuseumTypeScale.Body, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "");
            MuseumUIBuilder.TopLeft(sp.body.rectTransform, P, 240, W - 2 * P, 60);
            const float bw = 88, gap = 10;
            float total = 11 * bw + 10 * gap, x0 = (W - total) / 2;
            for (int i = 0; i < 11; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(UIPrefab("UI_Button_Secondary"), root);
                go.name = $"Option{i}";
                MuseumUIBuilder.TopLeft((RectTransform)go.transform, x0 + i * (bw + gap), 330, bw, bw);
                var mb = go.GetComponent<MuseumButton>();
                mb.icon = "";
                mb.SetText(i.ToString());
                sp.buttons.Add(mb);
            }
            sp.minLabel = MuseumUIBuilder.Text("MinLabel", root, MuseumUIBuilder.KrRegular, MuseumTypeScale.Caption, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "");
            MuseumUIBuilder.TopLeft(sp.minLabel.rectTransform, x0, 430, 400, 40);
            sp.maxLabel = MuseumUIBuilder.Text("MaxLabel", root, MuseumUIBuilder.KrRegular, MuseumTypeScale.Caption, MuseumPalette.Charcoal, TextAlignmentOptions.TopRight, "");
            MuseumUIBuilder.TopLeft(sp.maxLabel.rectTransform, W - x0 - 400, 430, 400, 40);
            var confirm = (GameObject)PrefabUtility.InstantiatePrefab(UIPrefab("UI_Button_Primary"), root);
            confirm.name = "Confirm";
            MuseumUIBuilder.TopLeft((RectTransform)confirm.transform, W - P - 360, H - P - 96, 360, 96);
            sp.confirmButton = confirm.GetComponent<MuseumButton>();
            sp.confirmButton.SetText("확인", "→");
            return sp;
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
