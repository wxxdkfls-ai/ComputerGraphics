using System.Collections.Generic;
using MuseumOfLies.Common;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.EditorTools
{
    /// <summary>
    /// Menu: Museum ▸ Build Interaction Kit — 공통 디자인 시스템 수정 (INTERACTION COLOR SYSTEM).
    /// 색 위계: Exhibition(공간 정체성) / Interaction(직접 조작하는 게임 오브젝트) / Base(기계·시설) / Semantic(상태).
    /// 머티리얼 MAT_* (Common/Materials), 베벨 큐브 메시, 프리팹 PF_* (Common/Prefabs/Interaction). 기존 M_* 머티리얼은 건드리지 않는다.
    /// </summary>
    public static class MuseumInteractionKit
    {
        public const string MatDir = "Assets/_Museum/Common/Materials/";
        public const string PrefabDir = "Assets/_Museum/Common/Prefabs/Interaction/";
        const string MeshDir = "Assets/_Museum/Common/Meshes/";
        static readonly string[] SignalNames = { "Red", "Yellow", "Green", "Blue" };

        [MenuItem("Museum/Build Interaction Kit")]
        public static void BuildAll()
        {
            Folder("Assets/_Museum/Common/Prefabs", "Interaction");
            Folder("Assets/_Museum/Common", "Meshes");
            Materials();
            BevelCubeMesh();
            BuildButtonPrefab("PF_InteractionButton_Round", false);
            BuildButtonPrefab("PF_InteractionButton_Square", true);
            BuildSwitchPrefab();
            BuildCubePrefab();
            BuildBallPrefab();
            BuildControlPanelPrefab();
            AssetDatabase.SaveAssets();
            Debug.Log("[Museum] Interaction kit built: " + PrefabDir);
        }

        // ───────────── materials ─────────────

        public static Material Interaction(MuseumPalette.Signal s) => Lit("MAT_Interaction_" + SignalNames[(int)s], MuseumPalette.SignalColor(s), 0.55f);
        public static Material InteractionOff(MuseumPalette.Signal s) => Lit("MAT_Interaction_" + SignalNames[(int)s] + "_Off", MuseumPalette.Desaturate(MuseumPalette.SignalColor(s), 0.75f), 0.25f);
        public static Material Base(string name) => Lit("MAT_Base_" + name, name == "Ivory" ? MuseumPalette.Ivory : name == "LightGray" ? MuseumPalette.LightGray : name == "Charcoal" ? MuseumPalette.Charcoal : MuseumPalette.Black, name == "Ivory" ? 0.2f : 0.3f);
        public static Material Exhibition(MuseumPalette.Exhibition e) => Lit("MAT_Exhibition_" + e, MuseumPalette.Accent(e), 0.35f);
        public static Material LampOn() => Unlit("MAT_Interaction_LampOn", MuseumPalette.LightCoolWhite);

        public static Material[] InteractionSet() { var a = new Material[4]; for (int i = 0; i < 4; i++) a[i] = Interaction((MuseumPalette.Signal)i); return a; }
        public static Material[] InteractionOffSet() { var a = new Material[4]; for (int i = 0; i < 4; i++) a[i] = InteractionOff((MuseumPalette.Signal)i); return a; }

        static void Materials()
        {
            InteractionSet(); InteractionOffSet();
            foreach (var b in new[] { "Ivory", "LightGray", "Charcoal", "Black" }) Base(b);
            foreach (MuseumPalette.Exhibition e in System.Enum.GetValues(typeof(MuseumPalette.Exhibition))) Exhibition(e);
            LampOn();
        }

        static Material Lit(string name, Color c, float smooth)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material Unlit(string name, Color c)
        {
            string path = MatDir + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m);
            return m;
        }

        // ───────────── bevel cube (작은 베벨) ─────────────

        /// <summary>Unit cube (1 m) with chamfered edges (bevel = fraction of the size). Flat-shaded so edges catch light.</summary>
        public static Mesh BevelCubeMesh(float bevel = 0.08f)
        {
            string path = MeshDir + "MESH_BevelCube.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing && existing.name == "MESH_BevelCube_v2") return existing;
            float h = 0.5f, b = bevel;
            Vector3 P(int sx, int sy, int sz, int axis) => new Vector3(sx * (axis == 0 ? h : h - b), sy * (axis == 1 ? h : h - b), sz * (axis == 2 ? h : h - b));
            var polys = new List<Vector3[]>();
            int[] s = { -1, 1 };
            // 6 faces
            foreach (int a in new[] { 0, 1, 2 }) foreach (int sg in s)
            {
                var pts = new List<Vector3>();
                foreach (int u in s) foreach (int v in s)
                {
                    int[] c = new int[3]; c[a] = sg; c[(a + 1) % 3] = u; c[(a + 2) % 3] = v;
                    pts.Add(P(c[0], c[1], c[2], a));
                }
                polys.Add(pts.ToArray());
            }
            // 12 edge bevels
            foreach (int a in new[] { 0, 1, 2 }) foreach (int s1 in s) foreach (int s2 in s)
            {
                int i1 = (a + 1) % 3, i2 = (a + 2) % 3;
                var pts = new List<Vector3>();
                foreach (int sa in s)
                {
                    int[] c = new int[3]; c[a] = sa; c[i1] = s1; c[i2] = s2;
                    pts.Add(P(c[0], c[1], c[2], i1)); pts.Add(P(c[0], c[1], c[2], i2));
                }
                polys.Add(pts.ToArray());
            }
            // 8 corners
            foreach (int x in s) foreach (int y in s) foreach (int z in s)
                polys.Add(new[] { P(x, y, z, 0), P(x, y, z, 1), P(x, y, z, 2) });

            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var tris = new List<int>();
            foreach (var poly in polys)
            {
                var center = Vector3.zero; foreach (var p in poly) center += p; center /= poly.Length;
                var n = center.normalized;
                var t = Vector3.Cross(n, Mathf.Abs(n.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                var bt = Vector3.Cross(n, t);
                var sorted = new List<Vector3>(poly);
                sorted.Sort((p, q) => Mathf.Atan2(Vector3.Dot(p - center, bt), Vector3.Dot(p - center, t)).CompareTo(Mathf.Atan2(Vector3.Dot(q - center, bt), Vector3.Dot(q - center, t))));
                var fn = Vector3.Cross(sorted[1] - sorted[0], sorted[2] - sorted[0]).normalized;
                if (Vector3.Dot(fn, n) < 0f) sorted.Reverse();   // keep the triangle normal pointing outward (Unity front face)
                int i0 = verts.Count;
                foreach (var p in sorted) { verts.Add(p); norms.Add(n.normalized); }
                for (int i = 1; i < sorted.Count - 1; i++) { tris.Add(i0); tris.Add(i0 + i); tris.Add(i0 + i + 1); }
            }
            var mesh = existing ? existing : new Mesh();
            mesh.Clear(); mesh.name = "MESH_BevelCube_v2";
            mesh.SetVertices(verts); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();   // flat per polygon (vertices are not shared)
            mesh.RecalculateBounds();
            if (existing) EditorUtility.SetDirty(mesh); else AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ───────────── prefabs ─────────────

        static void BuildButtonPrefab(string name, bool square)
        {
            var root = new GameObject(name).transform;
            var pb = MuseumDeviceKit.RoundButton(root, "Button", Vector3.zero, Quaternion.identity, MuseumPalette.Signal.Red, "LABEL", "●", null, null, 0.09f, square);
            Save(root.gameObject, name);
        }

        static void BuildSwitchPrefab()
        {
            var root = new GameObject("PF_InteractionSwitch").transform;
            var pb = MuseumDeviceKit.RoundButton(root, "Switch", Vector3.zero, Quaternion.identity, MuseumPalette.Signal.Yellow, "SWITCH", "<size=70%>I/O</size>", null, null, 0.08f, true);
            var lamp = GameObject.CreatePrimitive(PrimitiveType.Cylinder); lamp.name = "Lamp";
            Object.DestroyImmediate(lamp.GetComponent<Collider>());
            lamp.transform.SetParent(pb.transform, false); lamp.transform.localPosition = new Vector3(0.085f, 0.006f, 0); lamp.transform.localScale = new Vector3(0.02f, 0.004f, 0.02f);
            var sw = pb.gameObject.AddComponent<InteractionSwitch>();
            sw.lamp = lamp.GetComponent<Renderer>(); sw.lampOn = LampOn(); sw.lampOff = Base("Charcoal");
            lamp.GetComponent<Renderer>().sharedMaterial = sw.lampOff;
            Save(root.gameObject, "PF_InteractionSwitch");
        }

        static void BuildCubePrefab()
        {
            var go = new GameObject("PF_InteractionCube");
            var body = new GameObject("Body"); body.transform.SetParent(go.transform, false); body.transform.localScale = Vector3.one * 0.1f;
            body.AddComponent<MeshFilter>().sharedMesh = BevelCubeMesh();
            var r = body.AddComponent<MeshRenderer>(); r.sharedMaterial = Interaction(MuseumPalette.Signal.Blue);
            var col = go.AddComponent<BoxCollider>(); col.size = Vector3.one * 0.1f;
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.5f;
            go.AddComponent<MuseumOfLies.Common.MuseumGrabInteractable>();
            var ic = go.AddComponent<InteractionColor>(); ic.targets = new[] { (Renderer)r }; ic.signalMats = InteractionSet(); ic.signal = MuseumPalette.Signal.Blue;
            Save(go, "PF_InteractionCube");
        }

        static void BuildBallPrefab()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = "PF_InteractionBall";
            go.transform.localScale = Vector3.one * 0.08f;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = Interaction(MuseumPalette.Signal.Yellow);
            var rb = go.AddComponent<Rigidbody>(); rb.mass = 0.2f;
            go.AddComponent<MuseumOfLies.Common.MuseumGrabInteractable>();
            var ic = go.AddComponent<InteractionColor>(); ic.targets = new[] { r }; ic.signalMats = InteractionSet(); ic.signal = MuseumPalette.Signal.Yellow;
            Save(go, "PF_InteractionBall");
        }

        static void BuildControlPanelPrefab()
        {
            var root = new GameObject("PF_ControlPanel").transform;
            var tilt = new GameObject("Tilt").transform; tilt.SetParent(root, false); tilt.localRotation = Quaternion.Euler(-18f, 0, 0);
            var plate = GameObject.CreatePrimitive(PrimitiveType.Cube); plate.name = "Plate"; plate.transform.SetParent(tilt, false);
            plate.transform.localScale = new Vector3(0.62f, 0.03f, 0.3f); plate.GetComponent<Renderer>().sharedMaterial = Base("Ivory");
            var frame = GameObject.CreatePrimitive(PrimitiveType.Cube); frame.name = "Frame"; Object.DestroyImmediate(frame.GetComponent<Collider>());
            frame.transform.SetParent(tilt, false); frame.transform.localPosition = new Vector3(0, -0.006f, 0); frame.transform.localScale = new Vector3(0.64f, 0.025f, 0.32f);
            frame.GetComponent<Renderer>().sharedMaterial = Base("Charcoal");
            string[] labels = { "1", "2", "3", "4" }; string[] icons = { "●", "▲", "■", "◆" };
            for (int i = 0; i < 4; i++)
                MuseumDeviceKit.RoundButton(tilt, "Button" + (i + 1), new Vector3(-0.21f + i * 0.14f, 0.015f, 0.02f), Quaternion.identity, (MuseumPalette.Signal)i, labels[i], icons[i], null, null, 0.085f);
            var lc = MuseumUIBuilder.WorldCanvas("PanelLabel", 560, 50, false); lc.SetParent(tilt, false);
            lc.localPosition = new Vector3(0, 0.016f, 0.12f); lc.localRotation = Quaternion.Euler(90f, 0, 0);
            var lt = MuseumUIBuilder.Text("Text", lc, MuseumUIBuilder.EnBold, 28, MuseumPalette.Charcoal, TextAlignmentOptions.MidlineLeft, "CONTROL PANEL");
            MuseumUIBuilder.Stretch(lt.rectTransform); lt.characterSpacing = 4;
            Save(root.gameObject, "PF_ControlPanel");
        }

        static void Save(GameObject go, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + name + ".prefab");
            Object.DestroyImmediate(go);
        }

        static void Folder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + child)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
