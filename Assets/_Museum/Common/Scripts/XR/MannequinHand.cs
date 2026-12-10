using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 인공적인 손 (서사 수정안 05): 처음부터 플레이어가 쓰는 가상 손과 마지막 거울 속 마네킹의 손을 같은 디자인으로 통일한다.
    /// 무광 흰색 관절형 손(손바닥 + 마디 구 + 캡슐 손가락). 컨트롤러 모델은 숨긴다. 추적·입력은 바꾸지 않는다(시각만 교체).
    /// 공용 공간(입구·중앙 홀·진실의 방)에 붙인다 — 전시실은 각자의 손 시스템을 유지.
    /// </summary>
    public class MannequinHand : MonoBehaviour
    {
        public Material material;

        void Start()
        {
            var rig = XRRig.Instance ? XRRig.Instance : FindFirstObjectByType<XRRig>();
            if (rig == null) return;
            foreach (var (hand, left) in new[] { (rig.leftHand, true), (rig.rightHand, false) })
            {
                if (hand == null) continue;
                foreach (var tr in hand.GetComponentsInChildren<Transform>(true))
                    if (tr.name.Contains("Controller Visual")) foreach (var r in tr.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
                var h = Build(hand, material, left);
                h.localPosition = new Vector3(0, -0.01f, -0.03f); h.localRotation = Quaternion.Euler(10f, 0, 0);
            }
        }

        static Transform P(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material m)
        {
            var go = GameObject.CreatePrimitive(t); go.name = t.ToString();
            var c = go.GetComponent<Collider>(); if (c) Destroy(c);
            go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = scale; go.transform.localRotation = rot;
            var r = go.GetComponent<Renderer>(); if (m) r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Jointed mannequin hand. Fingers point +Z, back of the hand +Y. left = thumb on +X side.</summary>
        public static Transform Build(Transform parent, Material m, bool left)
        {
            var root = new GameObject(left ? "MannequinHand_L" : "MannequinHand_R").transform; root.SetParent(parent, false);
            float s = left ? 1f : -1f;
            P(PrimitiveType.Sphere, root, new Vector3(0, 0, 0.005f), new Vector3(0.078f, 0.026f, 0.092f), Quaternion.identity, m);           // palm (rounded)
            P(PrimitiveType.Capsule, root, new Vector3(0, -0.002f, -0.055f), new Vector3(0.042f, 0.02f, 0.03f), Quaternion.Euler(90f, 0, 0), m); // wrist
            for (int i = 0; i < 4; i++)
            {
                float x = s * (-0.027f + i * 0.018f) * -1f, len = i == 1 || i == 2 ? 0.034f : 0.028f;
                var k = new Vector3(x, 0f, 0.046f);
                P(PrimitiveType.Sphere, root, k, Vector3.one * 0.017f, Quaternion.identity, m);
                var curl = Quaternion.Euler(18f, 0, 0);
                var a = k + curl * new Vector3(0, 0, len * 0.5f);
                P(PrimitiveType.Capsule, root, a, new Vector3(0.014f, len * 0.5f, 0.014f), curl * Quaternion.Euler(90f, 0, 0), m);
                var j = k + curl * new Vector3(0, 0, len);
                P(PrimitiveType.Sphere, root, j, Vector3.one * 0.014f, Quaternion.identity, m);
                var curl2 = Quaternion.Euler(40f, 0, 0);
                P(PrimitiveType.Capsule, root, j + curl2 * new Vector3(0, 0, len * 0.4f), new Vector3(0.013f, len * 0.4f, 0.013f), curl2 * Quaternion.Euler(90f, 0, 0), m);
            }
            var tb = new Vector3(s * 0.042f, -0.004f, -0.005f);
            P(PrimitiveType.Sphere, root, tb, Vector3.one * 0.019f, Quaternion.identity, m);
            var tr = Quaternion.Euler(10f, s * 40f, 0);
            P(PrimitiveType.Capsule, root, tb + tr * new Vector3(0, 0, 0.02f), new Vector3(0.016f, 0.02f, 0.016f), tr * Quaternion.Euler(90f, 0, 0), m);
            return root;
        }
    }
}
