using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// EPILOGUE — 거울 속 마네킹 (서사 기획 10·15). 거울 뒤에 거울상 공간을 실제 지오메트리로 두고(양안 VR에서 정확),
    /// 플레이어의 HMD·양손 컨트롤러 위치/회전을 거울 평면(z = planeZ)에 대해 반사한 위치에 관절 마네킹을 그린다.
    /// 오른손을 들면 거울 속 마네킹도 같은 쪽 손을 든다. 몸통·다리는 머리 위치에서 추정한다(전신 추적 없음).
    /// 카메라·실제 추적값은 바꾸지 않는다.
    /// </summary>
    public class MirrorAvatar : MonoBehaviour
    {
        public float planeZ = 8.9f;
        public Material material;
        public float upperArm = 0.3f, foreArm = 0.28f;

        XRRig _rig;
        Transform _head, _neck, _chest, _waist, _pelvis;
        Transform[] _upper = new Transform[2], _fore = new Transform[2], _hand = new Transform[2], _shoulder = new Transform[2], _elbow = new Transform[2];
        Transform[] _thigh = new Transform[2], _shin = new Transform[2], _knee = new Transform[2], _foot = new Transform[2];

        public bool HandRaised { get; private set; }
        public bool LeftRaised { get; private set; }
        public bool RightRaised { get; private set; }

        Transform P(PrimitiveType t, string n, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(t); go.name = n;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false); go.transform.localScale = scale;
            if (material) go.GetComponent<Renderer>().sharedMaterial = material;
            return go.transform;
        }

        void Start()
        {
            _rig = FindFirstObjectByType<XRRig>();
            _head = P(PrimitiveType.Sphere, "Head", new Vector3(0.17f, 0.23f, 0.19f));
            _neck = P(PrimitiveType.Cylinder, "Neck", new Vector3(0.065f, 0.06f, 0.065f));
            _chest = P(PrimitiveType.Sphere, "Chest", new Vector3(0.34f, 0.36f, 0.21f));
            _waist = P(PrimitiveType.Capsule, "Waist", new Vector3(0.22f, 0.1f, 0.15f));
            _pelvis = P(PrimitiveType.Sphere, "Pelvis", new Vector3(0.3f, 0.17f, 0.19f));
            for (int i = 0; i < 2; i++)
            {
                _shoulder[i] = P(PrimitiveType.Sphere, "Shoulder", Vector3.one * 0.095f);
                _upper[i] = P(PrimitiveType.Capsule, "UpperArm", Vector3.one);
                _elbow[i] = P(PrimitiveType.Sphere, "Elbow", Vector3.one * 0.065f);
                _fore[i] = P(PrimitiveType.Capsule, "Forearm", Vector3.one);
                var hp = new GameObject("HandPivot").transform; hp.SetParent(transform, false);
                MannequinHand.Build(hp, material, i == 1);   // reflection of the right hand reads as a left hand (and vice versa)
                _hand[i] = hp;
                _thigh[i] = P(PrimitiveType.Capsule, "Thigh", Vector3.one);
                _knee[i] = P(PrimitiveType.Sphere, "Knee", Vector3.one * 0.088f);
                _shin[i] = P(PrimitiveType.Capsule, "Shin", Vector3.one);
                _foot[i] = P(PrimitiveType.Sphere, "Foot", new Vector3(0.08f, 0.06f, 0.21f));
            }
        }

        Vector3 M(Vector3 p) => new Vector3(p.x, p.y, 2f * planeZ - p.z);
        Vector3 MD(Vector3 d) => new Vector3(d.x, d.y, -d.z);

        static void Limb(Transform t, Vector3 a, Vector3 b, float r)
        {
            var d = b - a; float len = Mathf.Max(d.magnitude, 0.01f);
            t.position = (a + b) * 0.5f;
            t.rotation = Quaternion.FromToRotation(Vector3.up, d / len);
            t.localScale = new Vector3(r * 2f, len * 0.5f + r * 0.6f, r * 2f);
        }

        void LateUpdate()
        {
            if (_rig == null || _rig.head == null) return;
            // ── real-space body estimate from the head (yaw only)
            var head = _rig.head;
            Vector3 fwd = head.forward; fwd.y = 0f; if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward; fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 headC = head.position - head.forward * 0.06f;                  // eyes → head centre
            float floor = _rig.origin ? _rig.origin.position.y : 0f;
            Vector3 neckBase = headC + Vector3.down * 0.2f - fwd * 0.03f;
            Vector3 chest = neckBase + Vector3.down * 0.2f;
            Vector3 pelvis = new Vector3(neckBase.x, Mathf.Max(floor + 0.45f, neckBase.y - 0.62f), neckBase.z) - fwd * 0.02f;
            Vector3 waist = Vector3.Lerp(chest, pelvis, 0.6f);

            // ── mirror everything across z = planeZ
            _head.position = M(headC);
            _head.rotation = Quaternion.LookRotation(MD(head.forward), MD(head.up));
            Limb(_neck, M(neckBase), M(neckBase + Vector3.up * 0.1f), 0.032f);
            _chest.position = M(chest); _chest.rotation = Quaternion.LookRotation(MD(fwd));
            _waist.position = M(waist); _waist.rotation = _chest.rotation;
            _pelvis.position = M(pelvis); _pelvis.rotation = _chest.rotation;

            HandRaised = LeftRaised = RightRaised = false;
            var hands = new[] { _rig.leftHand, _rig.rightHand };
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                Vector3 sh = neckBase + right * side * 0.2f + Vector3.down * 0.04f;
                Vector3 hand = hands[i] ? hands[i].position : sh + Vector3.down * 0.55f;
                if (hands[i] && hand.y > head.position.y - 0.05f) { HandRaised = true; if (i == 0) LeftRaised = true; else RightRaised = true; }
                // two-bone arm with the elbow bending down / outward / back
                Vector3 to = hand - sh; float d = Mathf.Clamp(to.magnitude, 0.05f, upperArm + foreArm - 0.001f);
                Vector3 dir = to.normalized; hand = sh + dir * d;
                float a = (upperArm * upperArm - foreArm * foreArm + d * d) / (2f * d);
                float h = Mathf.Sqrt(Mathf.Max(0f, upperArm * upperArm - a * a));
                Vector3 pole = Vector3.down + right * side * 0.6f - fwd * 0.3f;
                pole = Vector3.ProjectOnPlane(pole, dir).normalized;
                Vector3 elbow = sh + dir * a + pole * h;
                _shoulder[i].position = M(sh);
                Limb(_upper[i], M(sh), M(elbow), 0.038f); _elbow[i].position = M(elbow);
                Limb(_fore[i], M(elbow), M(hand), 0.032f);
                _hand[i].position = M(hand);
                if (hands[i]) _hand[i].rotation = Quaternion.LookRotation(MD(hands[i].forward), MD(hands[i].up)) * Quaternion.Euler(10f, 0, 0);
                // legs: hips → knees (slightly forward when crouching) → feet on the floor
                Vector3 hip = pelvis + right * side * 0.09f;
                Vector3 foot = new Vector3(hip.x, floor + 0.06f, hip.z) + right * side * 0.02f;
                Vector3 knee = Vector3.Lerp(hip, foot, 0.5f) + fwd * Mathf.Clamp01(0.95f - (hip.y - floor)) * 0.35f;
                Limb(_thigh[i], M(hip), M(knee), 0.058f); _knee[i].position = M(knee);
                Limb(_shin[i], M(knee), M(foot), 0.043f);
                _foot[i].position = M(foot + Vector3.down * 0.03f + fwd * 0.06f); _foot[i].rotation = Quaternion.LookRotation(MD(fwd));
            }
        }
    }
}
