using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using MuseumOfLies.Weight;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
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
        const float DeskTop = 0.84f;
        const float PadTop = 0.875f;
        static readonly Vector2[] incomingPositions = { new(-0.78f, 0.39f), new(-0.52f, 0.39f), new(-0.78f, 0.68f), new(-0.52f, 0.68f) };
        static readonly Vector2[] scalePositions = { new(-0.19f, 0.38f), new(0.07f, 0.38f), new(-0.19f, 0.64f), new(0.07f, 0.64f) };
        static readonly Vector2[] sortPositions = { new(-0.54f, 0.94f), new(-0.28f, 0.94f), new(-0.02f, 0.94f) };
        static readonly Vector2[] packPositions = { new(0.36f, 0.39f), new(0.62f, 0.39f), new(0.36f, 0.65f), new(0.62f, 0.65f) };

        [MenuItem("Museum/Build Scene/01 Weight")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) return;
            if (!Application.isBatchMode)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                if (!EditorUtility.DisplayDialog("Rebuild Weight", "Rebuild the Weight scene layout from the builder?", "Rebuild", "Cancel")) return;
            }
            BuildScene();
        }

        // Also called by the local smoke-test entry point.
        public static void BuildScene()
        {
            EnsureFolder("Materials");
            EnsureFolder("Prefabs");
            EnsureFolder("Data");
            var paper = Product("PAPER", "PAPER BOX", WeightProductType.Paper, new(0.12f, 0.12f, 0.12f),
                Finish("Paper", Material("Ivory"), new Color32(185, 151, 109, 255), 0.12f));
            var wood = Product("WOOD", "WOOD BLOCK", WeightProductType.Wood, new(0.17f, 0.17f, 0.17f),
                Finish("Wood", Material("Ivory"), new Color32(116, 78, 51, 255), 0.2f));
            var metal = Product("METAL", "METAL BLOCK", WeightProductType.Metal, new(0.22f, 0.22f, 0.22f), Material("Env_Door"));
            var white = Product("UNKNOWN", "UNKNOWN SERIES", WeightProductType.Unknown, new(0.15f, 0.15f, 0.15f), Material("Ivory"));
            var empty = Product("EMPTY", "EMPTY BOX", WeightProductType.Empty, new(0.19f, 0.16f, 0.19f), Material("Env_Door"));
            var parcel = Product("PARCEL", "PACKED", WeightProductType.Parcel, new(0.22f, 0.16f, 0.20f), Material("Weight"));

            var orders = new[]
            {
                Order("001", "NORMAL DELIVERY", "가벼운 상품 하나를 보내 주십시오.", "상품 1개 · 가장 가벼운 것", WeightRule.Target, 1, 1, 1,
                    Item("PAPER", paper, 1), Item("WOOD", wood, 3), Item("METAL", metal, 5)),
                Order("002", "UNEXPECTED DELIVERY", "가장 무거운 상품을 보내 주십시오.", "상품 1개 · 가장 무거운 것", WeightRule.Target, 1, 1, 5,
                    Item("PAPER", paper, 5, 0.70f), Item("WOOD", wood, 3, 0.85f), Item("METAL", metal, 1)),
                Order("003", "IDENTICAL DELIVERY", "상품을 가벼운 것부터 무거운 것 순서로 정렬해 주십시오.", "LIGHT → MEDIUM → HEAVY", WeightRule.Sort, 3, 3, 0,
                    Item("UNKNOWN_A", white, 1), Item("UNKNOWN_B", white, 3, 0.85f), Item("UNKNOWN_C", white, 5, 0.70f)),
                Order("004", "CUSTOM WEIGHT DELIVERY", "총 6 WEIGHT UNIT의 상품을 보내 주십시오.", "목표   6 UNIT · 2개 이상", WeightRule.Target, 2, 4, 6,
                    Item("A", white, 1), Item("B", white, 2, 0.90f), Item("C", white, 4, 0.80f), Item("D", white, 5, 0.70f)),
                Order("005", "THE WEIGHT OF NOTHING", "아무것도 없는 것의 무게를 보내 주십시오.", "빈 상자 1개", WeightRule.Any, 1, 1, 0,
                    Item("EMPTY", empty, 4, 0.70f))
            };

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var room = Group("WEIGHT Distribution Service");
            var entrance = BuildRoom(room);
            var origin = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Starter + "Prefabs/XR Origin (XR Rig).prefab"));
            new GameObject("EventSystem", typeof(EventSystem), typeof(XRUIInputModule))
                .GetComponent<XRUIInputModule>().enableMouseInput = true;
            var systems = Group("Weight Systems");
            var rig = systems.gameObject.AddComponent<XRRig>();
            rig.origin = origin.transform;
            rig.Resolve();

            var game = systems.gameObject.AddComponent<WeightGame>();
            game.orders = orders;
            game.parcelPrefab = parcel;
            game.rig = rig;
            game.doorLeaf = entrance.Find("Leaf");
            game.stock = Group("Runtime Stock");
            game.audioSource = Audio(systems, 0.4f, 0f);
            game.introClip = Clip("welcome");
            game.arrivalClip = Clip("arrival");
            game.verifyClip = Clip("verify");
            game.packClip = Clip("pack");
            game.shipClip = Clip("ship");
            game.completeClip = Clip("complete");

            var supports = new List<Collider>();
            var bench = Group("Main Workbench", room);
            Box("Ochre base", bench, new(0, 0.38f, 0.65f), new(1.89f, 0.72f, 0.79f), Material("Weight"));
            supports.Add(Box("Shared worktop", bench, new(0, DeskTop - 0.025f, 0.66f), new(2.04f, 0.05f, 0.98f), Material("Charcoal")).GetComponent<Collider>());

            var incoming = Group("01 Incoming Station", room);
            Box("Conveyor frame", incoming, new(-0.65f, 0.81f, 0.54f), new(0.51f, 0.07f, 0.56f), Material("Weight"));
            game.incoming = Slots(incomingPositions, incoming, WeightStation.Incoming, "Infeed", supports, Material("Env_Door"));

            var sorting = Group("02 Sorting Station", room);
            game.sorting = Slots(sortPositions, sorting, WeightStation.Sort, "Tray", supports, Material("LightGray"));

            var scaleStation = Group("03 Scale Station", room);
            Box("Scale chassis", scaleStation, new(-0.06f, 0.812f, 0.51f), new(0.53f, 0.067f, 0.51f), Material("Weight"));
            game.scale = scaleStation.gameObject.AddComponent<ScaleController>();
            game.scale.slots = Slots(scalePositions, scaleStation, WeightStation.Scale, "Platform", supports, Material("Env_Door"));

            var packing = Group("04 Packing Station", room);
            Box("Packing chassis", packing, new(0.49f, 0.812f, 0.52f), new(0.53f, 0.067f, 0.51f), Material("Weight"));
            game.packing = Slots(packPositions, packing, WeightStation.Pack, "Pack bed", supports, Material("LightGray"));
            game.parcelHome = Slot(packing, WeightStation.Pack, "Parcel outlet", new(0.49f, 0.91f), supports, Material("Weight"));

            var delivery = Group("05 Delivery Station", room);
            game.deliverySlot = Slot(delivery, WeightStation.Delivery, "Dispatch hatch", new(0.83f, 0.72f), supports, Material("Env_Door"));
            Box("Dispatch back", delivery, new(0.84f, 0.99f, 0.835f), new(0.27f, 0.22f, 0.035f), Material("Weight"));
            game.supportSurfaces = supports.ToArray();
            BuildDisplay(game, room, incoming, sorting, scaleStation, packing, delivery);
            foreach (var station in new[] { bench, incoming, sorting, scaleStation, packing, delivery })
                station.localPosition += Vector3.back * 0.12f;

            EditorSceneManager.SaveScene(scene, ScenePath);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                MuseumEnvironmentKit.BakeProbe("Room Reflection", new(0, 1.35f, 0.9f), new(3.8f, 2.7f, 4f), Hall + "Weight_Reflection.exr");
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
            else
            {
                var baked = AssetDatabase.LoadAssetAtPath<Cubemap>(Hall + "Weight_Reflection.exr");
                if (baked)
                {
                    var probe = Group("Room Reflection", room).gameObject.AddComponent<ReflectionProbe>();
                    probe.transform.position = new Vector3(0, 1.35f, 0.9f);
                    probe.size = new Vector3(4.2f, 3.3f, 4.4f);
                    probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
                    probe.boxProjection = true;
                    probe.customBakedTexture = baked;
                    RenderSettings.customReflectionTexture = baked;
                    EditorSceneManager.SaveScene(scene, ScenePath);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Weight] Distribution scene built.");
        }

        static Transform BuildRoom(Transform room)
        {
            var wall = Finish("Shop Wall", Material("Env_Concrete"), new Color32(217, 223, 223, 255), 0.18f);
            var floor = Finish("Shop Floor", Material("Env_FloorPolished"), new Color32(146, 159, 163, 255), 0.4f);
            var doorFinish = Finish("Shop Door", Material("Env_Door"), new Color32(52, 66, 73, 255), 0.34f);
            const float tile = MuseumEnvironmentKit.ConcreteTile;
            Box("Floor", room, new(0, -0.08f, 0.9f), new(3.8f, 0.16f, 4f), floor, MuseumEnvironmentKit.FloorTile);
            Box("Ceiling", room, new(0, 2.78f, 0.9f), new(3.8f, 0.12f, 4f), Material("Env_CeilingLight"), MuseumEnvironmentKit.CeilingTile);
            Box("Front Wall", room, new(0, 1.35f, 2.83f), new(3.8f, 2.7f, 0.14f), wall, tile);
            foreach (int side in new[] { -1, 1 })
            {
                Box($"Side Wall {side}", room, new(side * 1.83f, 1.35f, 0.9f), new(0.14f, 2.7f, 4f), wall, tile);
                Box($"Entrance Wall {side}", room, new(side * 1.17f, 1.35f, -1.02f), new(1.28f, 2.7f, 0.14f), wall, tile);
            }
            Box("Entrance Lintel", room, new(0, 2.43f, -1.02f), new(1.06f, 0.54f, 0.14f), wall, tile);
            var door = MuseumEnvironmentKit.Door("Entrance and Exit", room, new(0, 0, -0.94f), 0).transform;
            var leaf = door.Find("Leaf");
            leaf.GetComponent<Renderer>().sharedMaterial = doorFinish;
            var handle = door.Find("Handle");
            handle.SetParent(leaf, true);
            GameObjectUtility.SetStaticEditorFlags(leaf.gameObject, 0);
            GameObjectUtility.SetStaticEditorFlags(handle.gameObject, 0);
            Box("WEIGHT wall band", room, new(0, 2.04f, 2.73f), new(3.47f, 0.07f, 0.04f), Material("Weight"));
            MuseumEnvironmentKit.ApplyGalleryLighting();
            return door;
        }

        static void BuildDisplay(WeightGame game, Transform room, Transform incoming, Transform sorting,
            Transform scale, Transform packing, Transform delivery)
        {
            var display = game.gameObject.AddComponent<WeightDisplay>();
            game.display = display;
            var sign = Panel("Exhibit sign", room, new(0, 2.44f, 2.71f), 1520, 410);
            Text(sign, "Museum", "THE MUSEUM OF LIES  /  EXHIBITION 01 — WEIGHT", 42, 23, 1436, 63, 46, MuseumUIBuilder.EnBold);
            Text(sign, "Name", "무게를 팝니다", 42, 92, 1436, 157, 124, MuseumUIBuilder.KrBold);
            Text(sign, "Promise", "WE SELL WEIGHT, NOT OBJECTS.", 42, 267, 1436, 90, 66, MuseumUIBuilder.EnBold);

            var order = Panel("Order Display", room, new(0, 1.78f, 1.57f), 1216, 560, true);
            Stripe(order, 0, 0, 1216, 82, MuseumPalette.Weight);
            Text(order, "Service", "WEIGHT DISTRIBUTION SERVICE", 36, 13, 1144, 54, 42, MuseumUIBuilder.EnBold);
            display.orderNumber = Text(order, "Order number", "", 36, 94, 950, 60, 48, MuseumUIBuilder.EnBold);
            display.orderTitle = Text(order, "Order title", "", 36, 152, 1100, 81, 57, MuseumUIBuilder.KrBold);
            display.request = Text(order, "Request", "", 36, 238, 1130, 110, 53, MuseumUIBuilder.KrBold);
            display.goal = Text(order, "Goal", "", 36, 350, 1100, 64, 42, MuseumUIBuilder.KrRegular);
            display.status = Text(order, "Work status", "", 36, 438, 1144, 82, 34, MuseumUIBuilder.KrRegular);
            display.start = Button(order, "Start shift", "근무 시작", 831, 352, 349, 77);
            for (int i = 0, x = 894; i < 24; i++, x += 10)
                Stripe(order, x, 110, (i * 7 % 5) + 2, 47, MuseumPalette.Charcoal);
            var graphic = MuseumUIBuilder.UI("Empty Box Graphic", order);
            MuseumUIBuilder.TopLeft(graphic, 1030, 152, 133, 96);
            Stripe(graphic, 25, 76, 85, 6, MuseumPalette.Weight);
            Stripe(graphic, 25, 39, 6, 42, MuseumPalette.Weight);
            Stripe(graphic, 104, 39, 6, 42, MuseumPalette.Weight);
            Stripe(graphic, 7, 34, 27, 6, MuseumPalette.Weight);
            Stripe(graphic, 101, 34, 27, 6, MuseumPalette.Weight);
            graphic.gameObject.SetActive(false);
            display.emptyGraphic = graphic.gameObject;

            LabelStation("INCOMING", incoming, new(-0.68f, 1.14f, 0.91f), "상품 입고");
            string[] labels = { "LIGHT", "MEDIUM", "HEAVY" };
            display.trayNumbers = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                var tag = Panel(labels[i], sorting, new(sortPositions[i].x, 1.012f, 1.07f), 234, 115);
                Text(tag, "Slot", labels[i], 10, 6, 214, 47, 31, MuseumUIBuilder.EnBold);
                display.trayNumbers[i] = Text(tag, "Verified unit", "", 10, 55, 214, 45, 33, MuseumUIBuilder.Numeric);
            }
            var scalePanel = Panel("Scale Display", scale, new(-0.18f, 1.164f, 0.99f), 432, 225, true);
            Stripe(scalePanel, 0, 0, 432, 49, MuseumPalette.Weight);
            Text(scalePanel, "Title", "CURRENT WEIGHT", 14, 6, 402, 37, 28, MuseumUIBuilder.EnBold);
            display.scale = Text(scalePanel, "Weight units", "", 14, 53, 402, 64, 51, MuseumUIBuilder.Numeric);
            display.scaleStatus = Text(scalePanel, "Scale status", "", 14, 117, 402, 42, 31, MuseumUIBuilder.KrBold);
            display.verifyScale = Button(scalePanel, "Verify scale", "저울 검수", 13, 157, 406, 60);
            display.verifySort = Button(scalePanel, "Verify sort", "분류 검수", 13, 157, 406, 60);

            var packPanel = Panel("Packing Display", packing, new(0.38f, 1.164f, 1.01f), 382, 228, true);
            Stripe(packPanel, 0, 0, 382, 49, MuseumPalette.Weight);
            Text(packPanel, "Title", "PACKING", 14, 6, 354, 37, 28, MuseumUIBuilder.EnBold);
            display.packing = Text(packPanel, "Packing status", "", 14, 60, 354, 83, 35, MuseumUIBuilder.KrBold);
            display.pack = Button(packPanel, "Pack", "포장", 13, 155, 356, 65);

            var deliveryPanel = Panel("Delivery Display", delivery, new(0.81f, 1.164f, 0.98f), 310, 228, true);
            Stripe(deliveryPanel, 0, 0, 310, 49, MuseumPalette.Weight);
            Text(deliveryPanel, "Title", "DELIVERY", 14, 6, 282, 37, 28, MuseumUIBuilder.EnBold);
            display.delivery = Text(deliveryPanel, "Delivery status", "", 14, 60, 282, 80, 31, MuseumUIBuilder.KrBold);
            display.ship = Button(deliveryPanel, "Dispatch", "배송", 13, 155, 284, 65);

            var exit = Panel("Shift Controls", room, new(0.79f, 1.44f, 1.26f), 415, 104, true);
            display.exit = Button(exit, "Exit", "중앙 홀로 돌아가기", 6, 7, 403, 90, "Exit");
            var receipt = Panel("Receipt Display", room, new(0, 1.25f, 1.23f), 950, 420);
            Stripe(receipt, 0, 0, 950, 83, MuseumPalette.Weight);
            Text(receipt, "Receipt title", "SHIFT COMPLETE", 40, 9, 870, 62, 51, MuseumUIBuilder.EnBold);
            display.receipt = Text(receipt, "Shift totals", "", 40, 101, 870, 224, 42, MuseumUIBuilder.Numeric);
            Text(receipt, "Thanks", "THANK YOU FOR YOUR SERVICE.", 40, 347, 870, 52, 37, MuseumUIBuilder.EnBold);
            receipt.gameObject.SetActive(false);
            display.receiptPanel = receipt.gameObject;
        }

        static void LabelStation(string title, Transform parent, Vector3 position, string subtitle)
        {
            var panel = Panel(title, parent, position, 400, 129);
            Stripe(panel, 0, 0, 400, 52, MuseumPalette.Weight);
            Text(panel, "Station", title, 14, 5, 372, 40, 33, MuseumUIBuilder.EnBold);
            Text(panel, "Label", subtitle, 14, 54, 372, 62, 36, MuseumUIBuilder.KrBold);
        }

        static RectTransform Panel(string name, Transform parent, Vector3 position, int width, int height, bool interactive = false)
        {
            var canvas = MuseumUIBuilder.WorldCanvas(name, width, height, interactive);
            canvas.SetParent(parent, false);
            canvas.localPosition = position;
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Ivory plate", canvas, MuseumPalette.Ivory).rectTransform);
            return canvas;
        }

        static TMP_Text Text(RectTransform parent, string name, string value, float x, float y, float w, float h, float size, TMP_FontAsset font)
        {
            var label = MuseumUIBuilder.Text(name, parent, font, size, MuseumPalette.Charcoal, TextAlignmentOptions.MidlineLeft, value);
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.67f;
            label.fontSizeMax = size;
            MuseumUIBuilder.TopLeft(label.rectTransform, x, y, w, h);
            return label;
        }

        static void Stripe(RectTransform parent, float x, float y, float w, float h, Color color) =>
            MuseumUIBuilder.TopLeft(MuseumUIBuilder.Img("Graphic", parent, color).rectTransform, x, y, w, h);

        static MuseumButton Button(RectTransform parent, string name, string text, float x, float y, float w, float h, string style = "Primary")
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MuseumUIBuilder.Dir + $"UI_Button_{style}.prefab");
            var button = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).GetComponent<MuseumButton>();
            button.name = name;
            button.SetText(text, "");
            button.label.enableAutoSizing = true;
            button.label.fontSizeMin = 23;
            button.label.fontSizeMax = 37;
            MuseumUIBuilder.TopLeft((RectTransform)button.transform, x, y, w, h);
            return button;
        }

        static WeightSlot[] Slots(Vector2[] points, Transform parent, WeightStation station, string name,
            List<Collider> supports, Material material) =>
            points.Select((point, i) => Slot(parent, station, name + $" {i + 1}", point, supports, material)).ToArray();

        static WeightSlot Slot(Transform parent, WeightStation station, string name, Vector2 point, List<Collider> supports, Material material)
        {
            var surface = Box(name, parent, new(point.x, PadTop - 0.0175f, point.y), new(0.238f, 0.035f, 0.238f), material);
            supports.Add(surface.GetComponent<Collider>());
            var marker = new GameObject("Socket").AddComponent<WeightSlot>();
            marker.transform.SetParent(surface.transform, false);
            marker.transform.localPosition = Vector3.up * 0.0175f;
            marker.station = station;
            return marker;
        }

        static WeightCube Product(string key, string name, WeightProductType type, Vector3 size, Material material)
        {
            string path = Hall + "Prefabs/" + key + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<WeightCube>(path);
            if (existing) return existing;

            var root = Group(key);
            var body = root.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.mass = 1f;
            var cube = root.gameObject.AddComponent<WeightCube>();
            cube.productType = type;
            cube.objectName = name;
            cube.halfSize = size / 2f;
            if (type == WeightProductType.Empty)
            {
                const float wall = 0.012f;
                Part(cube, "Bottom", new(0, -size.y / 2f + wall / 2f, 0), new(size.x, wall, size.z), material);
                foreach (int side in new[] { -1, 1 })
                {
                    Part(cube, $"Side {side}", new(side * (size.x - wall) / 2f, 0, 0), new(wall, size.y, size.z), material);
                    Part(cube, $"End {side}", new(0, 0, side * (size.z - wall) / 2f), new(size.x - 2f * wall, size.y, wall), material);
                }
            }
            else
            {
                Part(cube, "Body", Vector3.zero, size, material);
                if (type is WeightProductType.Paper or WeightProductType.Parcel)
                    Part(cube, "Tape seam", new(0, size.y / 2f + 0.001f, 0), new(size.x * 0.19f, 0.002f, size.z), Material("Ivory"), false);
            }
            var pop = AssetDatabase.LoadAssetAtPath<AudioClip>(Pop);
            cube.feedback = Audio(root, 0.25f, 1f);
            cube.grabClip = cube.placeClip = pop;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, path).GetComponent<WeightCube>();
            Object.DestroyImmediate(root.gameObject);
            return prefab;
        }

        static void Part(WeightCube parent, string name, Vector3 offset, Vector3 size, Material material, bool collision = true)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = offset;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
            var shape = part.GetComponent<Collider>();
            if (collision) parent.colliders.Add(shape);
            else Object.DestroyImmediate(shape);
        }

        static WeightOrderData.Product Item(string id, WeightCube prefab, int units, float ratio = 1f) =>
            new() { objectId = id, prefab = prefab, units = units, movementRatio = ratio };

        static WeightOrderData Order(string id, string title, string request, string goal, WeightRule rule,
            int min, int max, int target, params WeightOrderData.Product[] products)
        {
            string path = Hall + "Data/Order_" + id + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<WeightOrderData>(path);
            if (existing) return existing;
            var data = ScriptableObject.CreateInstance<WeightOrderData>();
            data.orderId = id;
            data.title = title;
            data.request = request;
            data.goal = goal;
            data.rule = rule;
            data.minimumItems = min;
            data.maximumItems = max;
            data.targetUnits = target;
            data.products = products;
            data.shuffle = rule == WeightRule.Sort;
            data.showEmptyGraphic = id == "005";
            AssetDatabase.CreateAsset(data, path);
            return data;
        }

        static Material Finish(string name, Material source, Color color, float smoothness)
        {
            string path = Hall + "Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(source);
            material.color = color;
            material.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Transform Group(string name, Transform parent = null)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        static void EnsureFolder(string folder)
        {
            if (!AssetDatabase.IsValidFolder(Hall + folder)) AssetDatabase.CreateFolder(Hall.TrimEnd('/'), folder);
        }

        static Material Material(string name) => AssetDatabase.LoadAssetAtPath<Material>(Shared + "M_" + name + ".mat");
        static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Hall + "Audio/" + name + ".wav");

        static AudioSource Audio(Transform parent, float volume, float blend)
        {
            var source = Group("Audio", parent).gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.volume = volume;
            source.spatialBlend = blend;
            return source;
        }

        static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material material, float tile = 1f) =>
            MuseumEnvironmentKit.WorldBox(name, parent, pos, size, material, tile);
    }
}
