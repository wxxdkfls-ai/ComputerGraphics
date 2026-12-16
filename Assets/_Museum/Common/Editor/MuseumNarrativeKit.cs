using System;
using System.Collections.Generic;
using System.IO;
using MuseumOfLies.Common;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.EditorTools
{
    /// <summary>
    /// Menu: Museum ▸ Build Narrative Kit (마스터 기획서 공통 시스템).
    /// - Common/Dialogue/mol_dialogue.json → DialogueData assets + MOL_Library (voice: Common/Audio/MOL/{id}_{n}.wav)
    /// - PF_DialogueSystem (DialogueManager + tag-along subtitle), PF_MolTerminal, PF_RecordModule, UI_ExhibitionIntro
    /// 대사 문구는 JSON(또는 생성된 에셋)에서 고친다 — 게임 스크립트에 하드코딩하지 않는다.
    /// </summary>
    public static class MuseumNarrativeKit
    {
        const string Root = "Assets/_Museum/Common/";
        const string DataDir = Root + "Dialogue/Data/";
        const string JsonPath = Root + "Dialogue/mol_dialogue.json";
        const string VoiceDir = Root + "Audio/MOL/";
        public const string PrefabDir = Root + "Prefabs/Narrative/";

        [Serializable] class JLine { public string id, kind, speaker; public int priority, maxPlay; public bool canSkip; public float cooldown; public string[] lines, voiceFiles; public int[] skipLines; public string profile; }
        [Serializable] class JRoot { public JLine[] dialogues; }

        [MenuItem("Museum/Build Narrative Kit")]
        public static void BuildAll()
        {
            Folder(Root.TrimEnd('/'), "Dialogue"); Folder(Root + "Dialogue", "Data"); Folder(Root + "Prefabs", "Narrative");
            var lib = BuildDialogues();
            BuildDialogueSystem(lib);
            BuildTerminal();
            BuildRecordModule();
            BuildIntroPanel();
            AssetDatabase.SaveAssets();
            Debug.Log($"[Museum] Narrative kit built: {lib.dialogues.Count} dialogues");
        }

        public static DialogueLibrary Library => AssetDatabase.LoadAssetAtPath<DialogueLibrary>(Root + "Dialogue/MOL_Library.asset");
        public static GameObject Prefab(string n) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + n + ".prefab");

        // ───────────── dialogues ─────────────

        public static DialogueLibrary BuildDialogues()
        {
            var json = File.ReadAllText(JsonPath);
            var root = JsonUtility.FromJson<JRoot>(json);
            string libPath = Root + "Dialogue/MOL_Library.asset";
            var lib = AssetDatabase.LoadAssetAtPath<DialogueLibrary>(libPath);
            if (!lib) { lib = ScriptableObject.CreateInstance<DialogueLibrary>(); AssetDatabase.CreateAsset(lib, libPath); }
            lib.dialogues.Clear();
            foreach (var j in root.dialogues)
            {
                string p = DataDir + j.id + ".asset";
                var d = AssetDatabase.LoadAssetAtPath<DialogueData>(p);
                if (!d) { d = ScriptableObject.CreateInstance<DialogueData>(); AssetDatabase.CreateAsset(d, p); }
                d.dialogueId = j.id; d.speaker = string.IsNullOrEmpty(j.speaker) ? "M.O.L." : j.speaker;
                d.kind = (DialogueData.Kind)Enum.Parse(typeof(DialogueData.Kind), j.kind);
                d.priority = j.priority; d.maxPlayCount = j.maxPlay; d.canSkip = j.canSkip; d.cooldown = j.cooldown;
                d.voiceProfile = j.profile switch
                {
                    "G" => DialogueData.VoiceProfile.Guidance,
                    "N" => DialogueData.VoiceProfile.Normal,
                    "R" => DialogueData.VoiceProfile.Record,
                    "S" => DialogueData.VoiceProfile.Story,
                    "I" => DialogueData.VoiceProfile.Internal,
                    "A" => DialogueData.VoiceProfile.Safety,
                    _ => DialogueData.VoiceProfile.Legacy
                };
                d.lines = new List<DialogueData.Line>();
                for (int i = 0; i < j.lines.Length; i++)
                {
                    var (text, pause) = SplitPause(j.lines[i]);
                    string file = j.voiceFiles != null && i < j.voiceFiles.Length ? j.voiceFiles[i] : $"{j.id}_{i}.wav";
                    d.lines.Add(new DialogueData.Line {
                        text = text, pauseAfter = pause,
                        clip = AssetDatabase.LoadAssetAtPath<AudioClip>(VoiceDir + file),
                        skipPlayback = j.skipLines != null && Array.IndexOf(j.skipLines, i) >= 0
                    });
                }
                EditorUtility.SetDirty(d);
                lib.dialogues.Add(d);
            }
            EditorUtility.SetDirty(lib);
            return lib;
        }

        /// <summary>"문장. [2]" → ("문장.", 2초 정적). 음성 생성기도 같은 규칙으로 [n]을 지운다.</summary>
        public static (string, float) SplitPause(string line)
        {
            var m = System.Text.RegularExpressions.Regex.Match(line ?? "", @"^(.*?)\s*\[(\d+(?:\.\d+)?)\]\s*$");
            return m.Success ? (m.Groups[1].Value, float.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)) : (line, 0f);
        }

        // ───────────── prefabs ─────────────

        static void BuildDialogueSystem(DialogueLibrary lib)
        {
            var go = new GameObject("PF_DialogueSystem");
            var dm = go.AddComponent<DialogueManager>();
            dm.library = lib;
            dm.voice = go.AddComponent<AudioSource>();
            dm.voice.playOnAwake = false; dm.voice.spatialBlend = 0f; dm.voice.volume = 1f;
            const float W = 1100, H = 250;
            var canvas = MuseumUIBuilder.WorldCanvas("Subtitle", W, H, false);
            canvas.SetParent(go.transform, false);
            var sub = canvas.gameObject.AddComponent<SubtitleDisplay>();
            sub.group = canvas.gameObject.AddComponent<CanvasGroup>();
            var bg = MuseumUIBuilder.Img("Background", canvas, new Color(MuseumPalette.Charcoal.r, MuseumPalette.Charcoal.g, MuseumPalette.Charcoal.b, 0.92f));
            MuseumUIBuilder.Stretch(bg.rectTransform);
            sub.speaker = MuseumUIBuilder.Text("Speaker", canvas, MuseumUIBuilder.EnBold, 28, MuseumPalette.LightGray, TextAlignmentOptions.TopLeft, "M.O.L.");
            MuseumUIBuilder.TopLeft(sub.speaker.rectTransform, 150, 22, 500, 36); sub.speaker.characterSpacing = 6;
            sub.text = MuseumUIBuilder.Text("Text", canvas, MuseumUIBuilder.KrBold, 40, MuseumPalette.Ivory, TextAlignmentOptions.TopLeft, "");
            MuseumUIBuilder.TopLeft(sub.text.rectTransform, 150, 64, W - 190, 140);
            sub.hint = MuseumUIBuilder.Text("Hint", canvas, MuseumUIBuilder.KrRegular, 22, MuseumPalette.LightGray, TextAlignmentOptions.BottomRight, "");
            MuseumUIBuilder.TopLeft(sub.hint.rectTransform, W - 520, H - 46, 490, 32);
            for (int i = 0; i < 5; i++)
            {
                var bar = MuseumUIBuilder.Img($"Bar{i}", canvas, MuseumPalette.Ivory);
                MuseumUIBuilder.TopLeft(bar.rectTransform, 34 + i * 18, 70, 10, 110);
                bar.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                bar.rectTransform.anchoredPosition = new Vector2(39 + i * 18, -125);
                sub.bars.Add(bar.rectTransform);
            }
            dm.subtitle = sub;
            Save(go, "PF_DialogueSystem");
        }

        static void BuildTerminal()
        {
            var root = new GameObject("PF_MolTerminal");
            var t = root.AddComponent<MolTerminal>();
            var ivory = MuseumInteractionKit.Base("Ivory"); var charcoal = MuseumInteractionKit.Base("Charcoal"); var black = MuseumInteractionKit.Base("Black");
            Box(root.transform, "Post", new Vector3(0, 0.55f, 0), new Vector3(0.14f, 1.1f, 0.14f), charcoal, true);
            Box(root.transform, "MonitorBase", new Vector3(0, 1.05f, -0.09f), new Vector3(0.7f, 0.06f, 0.35f), ivory, true);
            Box(root.transform, "ScreenBezel", new Vector3(0, 1.36f, -0.037f), new Vector3(0.59f, 0.39f, 0.01f), charcoal, false);
            Box(root.transform, "Head", new Vector3(0, 1.35f, 0), new Vector3(0.62f, 0.46f, 0.08f), ivory, true);
            Box(root.transform, "Screen", new Vector3(0, 1.36f, -0.042f), new Vector3(0.54f, 0.34f, 0.004f), black, false);
            Box(root.transform, "KeyboardTray",new Vector3(0,1.065f,-0.27f),new Vector3(0.58f,0.035f,0.21f),ivory,false);
            for(int row=0;row<3;row++) for(int key=0;key<9;key++)
                Box(root.transform,"Key",new Vector3(-0.22f+key*0.055f,1.089f,-0.32f+row*0.045f),new Vector3(0.045f,0.012f,0.035f),charcoal,false);
            // M.O.L.의 눈 (서사 수정안 05) — 대기실에서 크게 등장하는 두 눈과 같은 모양의 작은 아이콘 + 그 아래 음성 파형
            foreach (float ex in new[] { -0.045f, 0.045f })
            {
                var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere); eye.name = "Eye"; UnityEngine.Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.transform.SetParent(root.transform, false); eye.transform.localPosition = new Vector3(ex, 1.415f, -0.046f); eye.transform.localScale = new Vector3(0.045f, 0.075f, 0.004f);
                eye.GetComponent<Renderer>().sharedMaterial = MuseumInteractionKit.LampOn(); t.eyes.Add(eye.GetComponent<Renderer>());
                var pupil = Box(root.transform, "Pupil", new Vector3(ex, 1.415f, -0.0485f), new Vector3(0.016f, 0.03f, 0.002f), black, false);   // 머리를 따라가는 눈동자
                t.pupils.Add(pupil.transform);
            }
            for (int i = 0; i < 9; i++)
            {
                var b = Box(root.transform, $"Wave{i}", new Vector3(-0.16f + i * 0.04f, 1.31f, -0.046f), new Vector3(0.018f, 0.06f, 0.004f), MuseumInteractionKit.LampOn(), false);
                t.bars.Add(b.transform);
            }
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Sphere); lamp.name = "Lamp"; UnityEngine.Object.DestroyImmediate(lamp.GetComponent<Collider>());
            lamp.transform.SetParent(root.transform, false); lamp.transform.localPosition = new Vector3(0.25f, 1.55f, -0.04f); lamp.transform.localScale = Vector3.one * 0.03f;
            t.lamp = lamp.GetComponent<Renderer>(); t.lampIdle = charcoal; t.lampActive = MuseumInteractionKit.LampOn(); t.lamp.sharedMaterial = charcoal;
            var c = MuseumUIBuilder.WorldCanvas("Status", 520, 50, false); c.SetParent(root.transform, false); c.localPosition = new Vector3(0, 1.235f, -0.047f);
            t.status = MuseumUIBuilder.Text("Text", c, MuseumUIBuilder.Numeric, 26, MuseumPalette.LightGray, TextAlignmentOptions.Center, "OBSERVATION ACTIVE");
            MuseumUIBuilder.Stretch(t.status.rectTransform);
            var l = MuseumUIBuilder.WorldCanvas("Label", 600, 60, false); l.SetParent(root.transform, false); l.localPosition = new Vector3(0, 1.62f, -0.041f);
            var lt = MuseumUIBuilder.Text("Text", l, MuseumUIBuilder.EnBold, 30, MuseumPalette.Charcoal, TextAlignmentOptions.Center, "M.O.L.  ·  MUSEUM OF LIES SYSTEM"); MuseumUIBuilder.Stretch(lt.rectTransform);
            Save(root, "PF_MolTerminal");
        }

        static void BuildRecordModule()
        {
            var root = new GameObject("PF_RecordModule");
            var m = root.AddComponent<RecordModule>();
            var body = new GameObject("Body"); body.transform.SetParent(root.transform, false); body.transform.localScale = new Vector3(0.16f, 0.055f, 0.1f);
            body.AddComponent<MeshFilter>().sharedMesh = MuseumInteractionKit.BevelCubeMesh();
            body.AddComponent<MeshRenderer>().sharedMaterial = MuseumInteractionKit.Base("Ivory");
            var band = Box(root.transform, "Band", new Vector3(-0.055f, 0, 0), new Vector3(0.03f, 0.057f, 0.102f), MuseumInteractionKit.Exhibition(MuseumPalette.Exhibition.Weight), false);
            var lamp = Box(root.transform, "Lamp", new Vector3(0.065f, 0.028f, -0.035f), new Vector3(0.012f, 0.004f, 0.012f), MuseumInteractionKit.Base("Charcoal"), false);
            m.band = band.GetComponent<Renderer>(); m.lamp = lamp.GetComponent<Renderer>(); m.lampOn = MuseumInteractionKit.LampOn();
            // 산업용 데이터 카트리지: 삽입 방향(▶) 쪽 끝에 금속 접점 4개 + 반대쪽 홈(키)
            var metal = MuseumDeviceKit.Plastic("Quest_Metal", MuseumPalette.DoorSteel, 0.7f); metal.SetFloat("_Metallic", 0.8f);
            for (int ci = 0; ci < 4; ci++) Box(root.transform, "Contact", new Vector3(0.0805f, -0.012f, -0.03f + ci * 0.02f), new Vector3(0.002f, 0.018f, 0.012f), metal, false);
            Box(root.transform, "KeyNotch", new Vector3(-0.073f, -0.024f, 0), new Vector3(0.016f, 0.008f, 0.05f), MuseumInteractionKit.Base("Charcoal"), false);
            m.exhibitionMats = new[] { MuseumInteractionKit.Exhibition(MuseumPalette.Exhibition.Weight), MuseumInteractionKit.Exhibition(MuseumPalette.Exhibition.Ability), MuseumInteractionKit.Exhibition(MuseumPalette.Exhibition.DoNothing) };
            var c = MuseumUIBuilder.WorldCanvas("Label", 120, 100, false); c.SetParent(root.transform, false);
            c.localPosition = new Vector3(0.012f, 0.0285f, 0); c.localRotation = Quaternion.Euler(90f, 0, 0); c.localScale = Vector3.one * 0.001f;
            var mark = MuseumUIBuilder.Text("Mark", c, MuseumUIBuilder.EnBold, 7, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "THE MUSEUM OF LIES   ▶"); MuseumUIBuilder.TopLeft(mark.rectTransform, 4, 4, 112, 10);
            m.number = MuseumUIBuilder.Text("No", c, MuseumUIBuilder.Numeric, 30, MuseumPalette.Black, TextAlignmentOptions.TopLeft, "01"); MuseumUIBuilder.TopLeft(m.number.rectTransform, 4, 16, 60, 36);
            m.moduleName = MuseumUIBuilder.Text("Name", c, MuseumUIBuilder.EnBold, 9, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, "RECORD"); MuseumUIBuilder.TopLeft(m.moduleName.rectTransform, 4, 56, 112, 14);
            m.recordId = MuseumUIBuilder.Text("Id", c, MuseumUIBuilder.Numeric, 7, MuseumPalette.Charcoal, TextAlignmentOptions.TopLeft, ""); MuseumUIBuilder.TopLeft(m.recordId.rectTransform, 4, 74, 112, 12);
            foreach (var t in new[] { mark, m.number, m.moduleName, m.recordId }) t.textWrappingMode = TextWrappingModes.NoWrap;
            var col = root.AddComponent<BoxCollider>(); col.size = new Vector3(0.16f, 0.055f, 0.1f);
            var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false; rb.mass = 0.3f;
            var g = root.AddComponent<MuseumOfLies.Common.MuseumGrabInteractable>(); g.throwOnDetach = false; g.movementType = XRBaseInteractable.MovementType.Instantaneous;
            Save(root, "PF_RecordModule");
        }

        static void BuildIntroPanel()
        {
            const float W = 1300, H = 1000, P = 70;
            var root = MuseumUIBuilder.WorldCanvas("UI_ExhibitionIntro", W, H, true);
            var bg = MuseumUIBuilder.Img("Background", root, MuseumPalette.Ivory, true); MuseumUIBuilder.Stretch(bg.rectTransform);
            var ep = root.gameObject.AddComponent<ExhibitionIntroPanel>();
            ep.topBar = MuseumUIBuilder.Img("TopBar", root, MuseumPalette.Weight); MuseumUIBuilder.TopLeft(ep.topBar.rectTransform, 0, 0, W, 16);
            ep.accentBar = ep.topBar;
            TMP_Text T(string n, TMP_FontAsset f, float size, Color c, float x, float y, float w, float h, bool wrap = false)
            { var t = MuseumUIBuilder.Text(n, root, f, size, c, TextAlignmentOptions.TopLeft, ""); MuseumUIBuilder.TopLeft(t.rectTransform, x, y, w, h); t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap; return t; }
            ep.department = T("Department", MuseumUIBuilder.Numeric, 28, MuseumPalette.Charcoal, P, 46, 600, 40);
            ep.numberTile = MuseumUIBuilder.Img("NumberTile", root, MuseumPalette.Weight); MuseumUIBuilder.TopLeft(ep.numberTile.rectTransform, P, 92, 150, 150);
            ep.numberText = MuseumUIBuilder.Text("No", ep.numberTile.transform, MuseumUIBuilder.EnBold, 80, MuseumPalette.Ivory, TextAlignmentOptions.Center, "01"); MuseumUIBuilder.Stretch(ep.numberText.rectTransform);
            const float TX = P + 186;
            ep.code = T("Code", MuseumUIBuilder.EnRegular, 30, MuseumPalette.Charcoal, TX, 88, W - TX - P, 40);
            ep.titleKr = T("TitleKr", MuseumUIBuilder.KrBold, 72, MuseumPalette.Black, TX, 126, W - TX - P, 88);
            ep.tagline = T("Tagline", MuseumUIBuilder.KrRegular, 28, MuseumPalette.Charcoal, TX, 214, W - TX - P, 36);
            ep.deptName = T("DeptName", MuseumUIBuilder.EnBold, 22, MuseumPalette.Charcoal, P, 270, W - 2 * P, 34);
            var rule = MuseumUIBuilder.Img("Rule", root, MuseumPalette.Black); MuseumUIBuilder.TopLeft(rule.rectTransform, P, 324, W - 2 * P, 3);
            T("RoleLabel", MuseumUIBuilder.EnBold, 22, MuseumPalette.Charcoal, P, 348, 400, 30).text = "EXIT AUTHORIZATION";
            ep.role = T("Role", MuseumUIBuilder.KrBold, 38, MuseumPalette.Black, P, 380, W - 2 * P, 54);
            T("TaskLabel", MuseumUIBuilder.EnBold, 22, MuseumPalette.Charcoal, P, 450, 400, 30).text = "YOUR TASK";
            ep.task = T("Task", MuseumUIBuilder.KrRegular, 34, MuseumPalette.Black, P, 482, W - 2 * P, 90, true);
            T("HowLabel", MuseumUIBuilder.EnBold, 22, MuseumPalette.Charcoal, P, 580, 400, 30).text = "HOW TO PLAY";
            ep.howTo = T("HowTo", MuseumUIBuilder.KrRegular, 29, MuseumPalette.Charcoal, P, 614, W - 2 * P, 190, true);
            ep.howTo.lineSpacing = 8;
            var btn = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_Button_Primary.prefab"), root);
            MuseumUIBuilder.TopLeft((RectTransform)btn.transform, W - P - 460, H - P - 96, 460, 96);
            ep.primaryButton = btn.GetComponent<MuseumButton>();
            ep.eyebrow = ep.department; ep.title = ep.titleKr; ep.body = ep.howTo;
            var path = MuseumUIBuilder.Dir + "UI_ExhibitionIntro.prefab";
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            UnityEngine.Object.DestroyImmediate(root.gameObject);
        }

        // ───────────── scene helpers ─────────────

        /// <summary>Adds the dialogue system to the open scene.</summary>
        public static DialogueManager AddDialogueSystem()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("PF_DialogueSystem"));
            return go.GetComponent<DialogueManager>();
        }

        public static MolTerminal AddTerminal(Transform parent, Vector3 pos, float yaw)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("PF_MolTerminal"), parent);
            go.transform.localPosition = pos; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            return go.GetComponent<MolTerminal>();
        }

        public static ExhibitionIntroPanel AddIntroPanel(Transform parent, Vector3 worldPos, Quaternion rot)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + "UI_ExhibitionIntro.prefab"), parent);
            go.transform.SetPositionAndRotation(worldPos, rot);
            return go.GetComponent<ExhibitionIntroPanel>();
        }

        public static RecordModuleIssuer AddIssuer(Transform parent, Vector3 localPos, AudioClip clip)
        {
            var go = new GameObject("RecordModuleIssuer"); go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            var iss = go.AddComponent<RecordModuleIssuer>();
            iss.prefab = Prefab("PF_RecordModule").GetComponent<RecordModule>();
            iss.source = go.AddComponent<AudioSource>(); iss.source.playOnAwake = false; iss.source.spatialBlend = 1f; iss.issueClip = clip;
            return iss;
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool collider)
        {
            var g = MuseumEnvironmentKit.MachineBox(name,parent,pos,size,mat,true);
            if (!collider) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
            var r = g.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On;
            return g;
        }

        static void Save(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
        }

        static void Folder(string parent, string child) { if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child); }
    }
}
