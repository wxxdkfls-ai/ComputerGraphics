using System.Linq;
using MuseumOfLies.Common;
using MuseumOfLies.Weight;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace MuseumOfLies.EditorTools
{
    public static class WeightSceneBuilder
    {
        const string Hall = "Assets/_Museum/Halls/01_Weight/";
        const string ScenePath = Hall + "Weight.unity";
        const string Starter = "Assets/Samples/XR Interaction Toolkit/3.7.0/Starter Assets/";
        const string Pop = Starter + "DemoAssets/Audio/Button Pop.wav";
        const string Shared = "Assets/_Museum/Common/Materials/";

        [MenuItem("Museum/Build Scene/01 Weight")]
        public static void Build()
        {
            if (!Application.isBatchMode)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) &&
                    !EditorUtility.DisplayDialog("Rebuild Weight", "Replace Weight.unity with the builder defaults?", "Rebuild", "Cancel"))
                    return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var room = new GameObject("Weighing Room").transform;
            var concrete = MuseumEnvironmentKit.Mat("Concrete");
            const float tile = MuseumEnvironmentKit.ConcreteTile;
            Box("Floor", room, new(0, -0.08f, 0.9f), new(3.8f, 0.16f, 4f),
                MuseumEnvironmentKit.Mat("FloorPolished"), MuseumEnvironmentKit.FloorTile);
            Box("Ceiling", room, new(0, 2.78f, 0.9f), new(3.8f, 0.12f, 4f),
                MuseumEnvironmentKit.Mat("CeilingLight"), MuseumEnvironmentKit.CeilingTile);
            Box("Front Wall", room, new(0, 1.35f, 2.83f), new(3.8f, 2.7f, 0.14f), concrete, tile);
            foreach (int side in new[] { -1, 1 })
            {
                Box($"Side Wall {side}", room, new(side * 1.83f, 1.35f, 0.9f), new(0.14f, 2.7f, 4f), concrete, tile);
                Box($"Entrance Wall {side}", room, new(side * 1.17f, 1.35f, -1.02f), new(1.28f, 2.7f, 0.14f), concrete, tile);
            }
            Box("Entrance Lintel", room, new(0, 2.43f, -1.02f), new(1.06f, 0.54f, 0.14f), concrete, tile);
            var door = MuseumEnvironmentKit.Door("Entrance and Exit", room, new(0, 0, -0.94f), 0);
            var doorLeaf = door.transform.Find("Leaf");
            var handle = door.transform.Find("Handle");
            handle.SetParent(doorLeaf, true);
            GameObjectUtility.SetStaticEditorFlags(doorLeaf.gameObject, 0);
            GameObjectUtility.SetStaticEditorFlags(handle.gameObject, 0);

            Box("Bench Base", room, new(0, 0.44f, 1.02f), new(1.38f, 0.88f, 0.55f), Material("Charcoal"));
            Box("Worktop", room, new(0, 0.91f, 0.90f), new(1.52f, 0.06f, 0.81f), Material("LightGray"));
            foreach (int side in new[] { -1, 1 })
                Box($"Pedestal {side}", room, new(side * 0.30f, 0.96f, 0.63f), new(0.27f, 0.04f, 0.27f), Material("Ivory"));
            var light = MuseumEnvironmentKit.ApplyGalleryLighting();
            light.name = "Work Area Light";

            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(
                Starter + "Prefabs/XR Origin (XR Rig).prefab"));
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule));
            eventSystem.GetComponent<XRUIInputModule>().enableMouseInput = true;
            var systems = new GameObject("Weight Systems");
            var rig = systems.AddComponent<XRRig>();
            rig.origin = origin.transform;
            rig.Resolve();
            var game = systems.AddComponent<WeightGame>();
            game.rig = rig;
            game.exitThreshold = door.transform;
            game.doorLeaf = doorLeaf;
            game.workLight = light;
            game.narration = Audio("Narration", systems.transform, 0.75f, 0f);
            game.effects = Audio("Stage Feedback", systems.transform, 0.35f, 0f);
            game.nextNarration = Narration("next");
            game.completedNarration = Narration("complete");
            game.uiClick = AssetDatabase.LoadAssetAtPath<AudioClip>(Pop);

            var cubes = new GameObject("Stage Cubes").transform;
            var metal = Material("Env_Door");
            var sponge = SpongeMaterial();
            var neutral = Material("LightGray");
            game.stages = new[]
            {
                new WeightGame.Stage
                {
                    title = "연습", narration = Narration("welcome"),
                    instructions = "감별실에 오신 것을 환영합니다. 오늘 입고된 상품들의 무게 등급이 비어 있습니다. 물건을 직접 들어 보고 감별을 완료해 주세요.",
                    left = Cube(cubes, "Tutorial Cube", -0.30f, 0.14f, 1f, neutral)
                },
                new WeightGame.Stage
                {
                    title = "첫 번째 감별",
                    instructions = "왼쪽은 작은 금속 큐브, 오른쪽은 큰 스펀지 큐브입니다. 먼저 어느 쪽이 더 무거울지 예상해 주세요.",
                    left = Cube(cubes, "Small Metal", -0.30f, 0.105f, 1f, metal),
                    right = Cube(cubes, "Large Sponge", 0.30f, 0.20f, 0.7f, sponge)
                },
                new WeightGame.Stage
                {
                    title = "두 번째 감별",
                    instructions = "두 상품을 번갈아 들어 보세요. 더 무겁게 느껴지는 쪽을 선택해 주세요.",
                    left = Cube(cubes, "Comparison A", -0.30f, 0.15f, 1f, neutral),
                    right = Cube(cubes, "Comparison B", 0.30f, 0.15f, 0.7f, neutral)
                },
                new WeightGame.Stage
                {
                    title = "최종 감별", narration = Narration("final"),
                    instructions = "외관으로 구분할 수 없는 상품입니다. 감별사님의 감각으로 판단해 주세요.",
                    left = Cube(cubes, "Final A", -0.30f, 0.15f, 0.7f, neutral),
                    right = Cube(cubes, "Final B", 0.30f, 0.15f, 1f, neutral)
                }
            };
            game.stages[0].left.gameObject.SetActive(true);

            BuildUI(game, room);
            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!SystemInfo.graphicsDeviceType.Equals(UnityEngine.Rendering.GraphicsDeviceType.Null))
            {
                MuseumEnvironmentKit.BakeProbe("Room Reflection", new(0, 1.35f, 0.9f), new(3.8f, 2.7f, 4f), Hall + "Weight_Reflection.exr");
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            RegisterScene();
            AssetDatabase.SaveAssets();
            Debug.Log("[Weight] Scene built and registered.");
        }

        static void BuildUI(WeightGame game, Transform room)
        {
            var sign = Canvas("Exhibit Sign", new(0, 2.42f, 2.72f), 1300, 400, false, game);
            Label(sign, "Title", "무게를 팝니다", 48, 24, 1204, 122, 104, bold: true);
            var english = Label(sign, "English Title", "WEIGHT FOR SALE", 52, 146, 1196, 70, 52);
            english.font = MuseumUIBuilder.EnBold;
            Label(sign, "Motto", "모든 상품은 감별사의 판단을 거쳐 출고됩니다.", 52, 240, 1196, 92, 51);
            var accent = MuseumUIBuilder.Img("Accent", sign, MuseumPalette.Weight);
            MuseumUIBuilder.TopLeft(accent.rectTransform, 52, 345, 212, 8);

            var board = Canvas("Progress Board", new(0, 1.81f, 1.75f), 1160, 350, false, game);
            game.heading = Label(board, "Stage", "STEP 0   연습", 40, 26, 1080, 74, 62, bold: true);
            game.instructions = Label(board, "Instructions", game.stages[0].instructions, 40, 116, 1080, 205, 53);
            game.instructions.alignment = TextAlignmentOptions.TopLeft;

            var panel = Canvas("Judgment Panel", new(0, 1.26f, 1.40f), 1060, 342, true, game);
            Box("Panel Stand", room, new(0, 0.55f, 1.48f), new(0.10f, 1.10f, 0.1f), Material("Charcoal"));
            game.panelHeading = Label(panel, "Prompt", "큐브를 들어 올려 보세요", 24, 16, 1012, 68, 48, bold: true);
            game.choices = new MuseumButton[3];
            for (int i = 0; i < 3; i++)
                game.choices[i] = Button(panel, $"Choice {i + 1}", "Secondary", 24 + i * 342, 96, 328, 98);
            game.confidenceButtons = new MuseumButton[5];
            for (int i = 0; i < 5; i++)
                game.confidenceButtons[i] = Button(panel, $"Confidence {i + 1}", "Secondary", 24 + i * 205, 96, 192, 98);
            game.confirm = Button(panel, "Confirm", "Primary", 275, 222, 510, 94);
            game.exit = Button(panel, "Exit to Central Hall", "Exit", 245, 222, 570, 94);
            foreach (var button in game.choices.Concat(game.confidenceButtons).Append(game.confirm).Append(game.exit))
                button.gameObject.SetActive(false);

            game.leftGrade = PedestalLabel("Left", -0.30f, game);
            game.rightGrade = PedestalLabel("Right", 0.30f, game);
        }

        static TMP_Text PedestalLabel(string side, float x, WeightGame game)
        {
            var canvas = MuseumUIBuilder.WorldCanvas(side + " Pedestal Label", 250, 90, false);
            canvas.position = new Vector3(x, 0.86f, 0.49f);
            canvas.SetParent(game.transform, true);
            Label(canvas, "Side", side == "Left" ? "왼쪽" : "오른쪽", 0, 0, 250, 44, 32, true).color = MuseumPalette.Ivory;
            var grade = Label(canvas, "Grade", "", 0, 42, 250, 44, 31, true);
            grade.color = MuseumPalette.Ivory;
            return grade;
        }

        static RectTransform Canvas(string name, Vector3 position, float width, float height, bool interactive, WeightGame game)
        {
            var canvas = MuseumUIBuilder.WorldCanvas(name, width, height, interactive);
            canvas.position = position;
            canvas.SetParent(game.transform, true);
            canvas.GetComponent<Canvas>().worldCamera = game.rig.head.GetComponent<Camera>();
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Background", canvas, MuseumPalette.Ivory).rectTransform);
            return canvas;
        }

        static TextMeshProUGUI Label(RectTransform parent, string name, string text, float x, float y, float width, float height,
            float size, bool centered = false, bool bold = false)
        {
            var label = MuseumUIBuilder.Text(name, parent, bold ? MuseumUIBuilder.KrBold : MuseumUIBuilder.KrRegular,
                size, MuseumPalette.Charcoal, centered ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft, text);
            MuseumUIBuilder.TopLeft(label.rectTransform, x, y, width, height);
            return label;
        }

        static MuseumButton Button(RectTransform parent, string name, string style, float x, float y, float width, float height)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + $"UI_Button_{style}.prefab");
            var button = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).GetComponent<MuseumButton>();
            button.name = name;
            button.icon = "";
            button.label.enableAutoSizing = true;
            button.label.fontSizeMin = 25f;
            button.label.fontSizeMax = 38f;
            MuseumUIBuilder.TopLeft((RectTransform)button.transform, x, y, width, height);
            button.Button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        static WeightCube Cube(Transform parent, string name, float x, float size, float ratio, Material material)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = new Vector3(x, 0.98f + size / 2f, 0.63f);
            var home = new GameObject(name + " Dock").transform;
            home.SetParent(parent, false);
            home.localPosition = root.localPosition;
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(root, false);
            body.transform.localScale = Vector3.one * size;
            body.GetComponent<Renderer>().sharedMaterial = material;
            var collider = body.GetComponent<BoxCollider>();
            // The existing near/far casters ignore triggers. The cube has no dynamic body.
            var audio = Audio("Interaction Audio", root, 0.45f, 1f);
            var pop = AssetDatabase.LoadAssetAtPath<AudioClip>(Pop);
            var cube = root.gameObject.AddComponent<WeightCube>();
            cube.colliders.Add(collider);
            cube.verticalRatio = ratio;
            cube.Configure(home, collider, audio, pop, pop);
            root.gameObject.SetActive(false);
            return cube;
        }

        static AudioSource Audio(string name, Transform parent, float volume, float spatialBlend)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.playOnAwake = false;
            source.volume = volume;
            source.spatialBlend = spatialBlend;
            return source;
        }

        static Material SpongeMaterial()
        {
            const string path = Hall + "Sponge.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(Material("Weight"));
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.05f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>(Shared + "M_" + name + ".mat");
        static AudioClip Narration(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Hall + "Audio/" + name + ".wav");
        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, float tile = 1f)
            => MuseumEnvironmentKit.WorldBox(name, parent, position, size, material, tile);

        static void RegisterScene()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            int index = scenes.FindIndex(scene => scene.path == ScenePath);
            var entry = new EditorBuildSettingsScene(ScenePath, true);
            if (index >= 0) scenes[index] = entry;
            else scenes.Add(entry);
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
