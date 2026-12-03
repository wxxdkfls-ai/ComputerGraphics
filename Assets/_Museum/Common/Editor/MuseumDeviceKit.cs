using MuseumOfLies.Common;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.EditorTools
{
    /// <summary>
    /// 공용 기계 장치 부품 (기획서 01 §22 물리 버튼 공통 디자인): 원색 상판 + 검은 테두리 + 받침 + 라벨/아이콘.
    /// 머티리얼은 Common/Materials/M_Signal_*.mat (약한 광택 플라스틱).
    /// </summary>
    public static class MuseumDeviceKit
    {
        const string MatDir = "Assets/_Museum/Common/Materials/";

        public static Material Plastic(string name, Color c, float smooth = 0.6f)
        {
            string path = MatDir + "M_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Unlit(string name, Color c)
        {
            string path = MatDir + "M_" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", c); EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Round physical button (legacy color-name overload → Signal).</summary>
        public static PhysicalButton RoundButton(Transform parent, string name, Vector3 localPos, Quaternion localRot, Color color, string colorName,
            string label, string icon, AudioClip click, AudioClip deny, float diameter = 0.09f)
        {
            var sig = colorName == "Red" ? MuseumPalette.Signal.Red : colorName == "Yellow" ? MuseumPalette.Signal.Yellow : colorName == "Green" ? MuseumPalette.Signal.Green : MuseumPalette.Signal.Blue;
            return RoundButton(parent, name, localPos, localRot, sig, label, icon, click, deny, diameter);
        }

        /// <summary>
        /// Physical button with an Interaction Color cap (MAT_Interaction_*): colored top, dark ring, light base, icon + function label.
        /// The root's local +Y is the press axis; local -Z points toward the player (label side). square = rounded-square (bevel) cap.
        /// </summary>
        public static PhysicalButton RoundButton(Transform parent, string name, Vector3 localPos, Quaternion localRot, MuseumPalette.Signal signal,
            string label, string icon, AudioClip click, AudioClip deny, float diameter = 0.09f, bool square = false)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.localPosition = localPos; root.localRotation = localRot;
            var mats = MuseumInteractionKit.InteractionSet();
            var offs = MuseumInteractionKit.InteractionOffSet();
            var ringMat = MuseumInteractionKit.Base("Charcoal");
            var ringLit = MuseumInteractionKit.LampOn();
            var baseMat = MuseumInteractionKit.Base("LightGray");

            Shape(square, "Base", root, new Vector3(0, 0.004f, 0), new Vector3(diameter * 1.5f, 0.008f, diameter * 1.5f), baseMat);
            var ring = Shape(square, "Ring", root, new Vector3(0, 0.012f, 0), new Vector3(diameter * 1.18f, 0.012f, diameter * 1.18f), ringMat);
            var pivot = new GameObject("CapPivot").transform; pivot.SetParent(root, false); pivot.localPosition = new Vector3(0, 0.026f, 0);
            var cap = Shape(square, "Cap", pivot, Vector3.zero, new Vector3(diameter, 0.018f, diameter), mats[(int)signal]);
            var col = pivot.gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(diameter, 0.03f, diameter);
            pivot.gameObject.AddComponent<XRSimpleInteractable>();
            var iconCanvas = MuseumUIBuilder.WorldCanvas("Icon", 80, 80, false); iconCanvas.SetParent(pivot, false);
            iconCanvas.localPosition = new Vector3(0, 0.0095f, 0); iconCanvas.localRotation = Quaternion.Euler(90f, 0, 0);
            iconCanvas.localScale = Vector3.one * (diameter / 0.09f) * 0.001f;
            var it = MuseumUIBuilder.Text("Glyph", iconCanvas, MuseumUIBuilder.KrBold, 46, MuseumPalette.Ivory, TextAlignmentOptions.Center, icon);
            MuseumUIBuilder.Stretch(it.rectTransform);
            var lc = MuseumUIBuilder.WorldCanvas("Label", 220, 50, false); lc.SetParent(root, false);
            lc.localPosition = new Vector3(0, 0.002f, -(diameter * 0.75f + 0.03f)); lc.localRotation = Quaternion.Euler(90f, 0, 0);
            var lt = MuseumUIBuilder.Text("Text", lc, MuseumUIBuilder.KrBold, 30, MuseumPalette.Charcoal, TextAlignmentOptions.Center, label);
            MuseumUIBuilder.Stretch(lt.rectTransform); lt.characterSpacing = 4;

            var pb = root.gameObject.AddComponent<PhysicalButton>();
            pb.cap = pivot; pb.capHalfHeight = 0.009f; pb.radius = diameter * 0.6f;
            pb.capRenderer = cap.GetComponent<Renderer>();
            pb.signal = signal; pb.signalMats = mats; pb.signalOffMats = offs;
            pb.activeMat = mats[(int)signal]; pb.disabledMat = offs[(int)signal];
            pb.ring = ring.GetComponent<Renderer>(); pb.ringNormal = ringMat; pb.ringLit = ringLit;
            pb.label = lt;
            pb.source = root.gameObject.AddComponent<AudioSource>(); pb.source.playOnAwake = false; pb.source.spatialBlend = 1f; pb.source.minDistance = 0.4f; pb.source.maxDistance = 6f;
            pb.click = click; pb.deny = deny;
            return pb;
        }

        static GameObject Shape(bool square, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go;
            if (square)
            {
                go = new GameObject(name);
                go.AddComponent<MeshFilter>().sharedMesh = MuseumInteractionKit.BevelCubeMesh();
                go.AddComponent<MeshRenderer>();
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = name;
                Object.DestroyImmediate(go.GetComponent<Collider>());
                scale = new Vector3(scale.x, scale.y / 2f, scale.z);   // cylinder height is 2 units
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On;
            return go;
        }

        static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.On;
            if (name != "Cap") Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
    }
}
