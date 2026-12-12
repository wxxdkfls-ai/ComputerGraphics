#if UNITY_EDITOR
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// 엔딩 — 유리관 A-0123 안의 마네킹 (통합 기획 22 SHOT 03).
    /// 암전 직전 플레이어의 머리 방향과 두 손의 위치만 옮겨 받는다(실제로 추적한 부분만). 하체는 추적하지 않으므로 선 자세 그대로 둔다.
    /// 한 번 자세를 잡은 뒤에는 움직이지 않는다.
    /// </summary>
    public class ExhibitMannequin : MonoBehaviour
    {
        MannequinModel _model;
        // 캡처된 포즈 (플레이어 기준 좌표: 머리 기준 오프셋, 플레이어가 바라보던 방향이 +Z)
        Vector3 _left, _right; Quaternion _headLocal, _leftRot, _rightRot; bool _hasLeft, _hasRight;

        public static ExhibitMannequin Create(Transform caseRoot, GameObject prefab, Material material, XRRig rig)
        {
            var go = new GameObject("Mannequin_A-0123");
            go.transform.SetParent(caseRoot, false);
            go.transform.localPosition = new Vector3(0, 0.24f, 0);
            go.transform.localRotation = Quaternion.identity;
            var m = go.AddComponent<ExhibitMannequin>();
            m.Capture(rig);
            m.Build(prefab, material);
            return m;
        }

        void Capture(XRRig rig)
        {
            if (!rig || !rig.head) return;
            var f = Vector3.ProjectOnPlane(rig.head.forward, Vector3.up); if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            var inv = Quaternion.Inverse(Quaternion.LookRotation(f.normalized));
            _headLocal = inv * rig.head.rotation;
            if (rig.leftHand) { _hasLeft = true; _left = inv * (rig.leftHand.position - rig.head.position); _leftRot = inv * rig.leftHand.rotation; }
            if (rig.rightHand) { _hasRight = true; _right = inv * (rig.rightHand.position - rig.head.position); _rightRot = inv * rig.rightHand.rotation; }
        }

        void Build(GameObject prefab, Material material)
        {
            if (!prefab) return;
            // 유리관 앞면(−Z)을 향해 선다 — 보관소의 다른 여섯 개와 같은 방향·크기
            var facing = transform.rotation * Vector3.back;
            _model = new MannequinModel(Instantiate(prefab, transform), material, facing);
            _model.Root.localScale *= 1.82f / _model.MeshBounds(transform).size.y;
            var b = _model.MeshBounds(transform);
            _model.Root.localPosition -= new Vector3(0, b.min.y, 0);
            Pose(Quaternion.LookRotation(facing));
        }

        void Pose(Quaternion facing)
        {
            var head = _model.Head;
            var headRest = head.rotation;
            // 머리 — 캡처된 고개 방향 (몸통 기준). 과한 꺾임은 제한한다.
            var local = _headLocal;
            var e = local.eulerAngles; e.x = Mathf.Clamp(Mathf.DeltaAngle(0, e.x), -35f, 35f); e.y = Mathf.Clamp(Mathf.DeltaAngle(0, e.y), -50f, 50f); e.z = Mathf.Clamp(Mathf.DeltaAngle(0, e.z), -20f, 20f);
            head.rotation = facing * Quaternion.Euler(e) * Quaternion.Inverse(facing) * headRest;
            // 기본: 다른 여섯 개와 같은 차렷 자세
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f;   // facing 기준 바깥쪽 (왼팔은 마네킹의 왼쪽)
                MannequinModel.Aim(_model.Arm[i], _model.Forearm[i], facing * new Vector3(s * 0.1f, -1f, 0.03f));
                MannequinModel.Aim(_model.Forearm[i], _model.Hand[i], Vector3.down);
            }
            // 손 — 머리 기준 오프셋을 마네킹의 머리에 그대로 옮긴다
            for (int i = 0; i < 2; i++)
            {
                bool has = i == 0 ? _hasLeft : _hasRight; if (!has) continue;
                var off = i == 0 ? _left : _right;
                var target = head.position + facing * off;
                float side = i == 0 ? -1f : 1f;
                Vector3 pole = Vector3.down + facing * new Vector3(side * 0.6f, 0f, -0.3f);
                var handRest = _model.Hand[i].rotation;
                BendLimb(_model.Arm[i], _model.Forearm[i], _model.Hand[i], target, pole);
                _model.Hand[i].rotation = handRest;
            }
        }

        static void BendLimb(Transform start, Transform middle, Transform end, Vector3 target, Vector3 pole)
        {
            float upper = Vector3.Distance(start.position, middle.position);
            float lower = Vector3.Distance(middle.position, end.position);
            Vector3 offset = target - start.position;
            Vector3 direction = offset.sqrMagnitude > 0.000001f ? offset.normalized : Vector3.down;
            float reach = Mathf.Clamp(offset.magnitude, Mathf.Abs(upper - lower) + 0.001f, upper + lower - 0.001f);
            float along = (upper * upper - lower * lower + reach * reach) / (2f * reach);
            float bend = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 jointOffset = direction * along + Vector3.ProjectOnPlane(pole, direction).normalized * bend;
            MannequinModel.Aim(start, middle, jointOffset);
            MannequinModel.Aim(middle, end, start.position + direction * reach - middle.position);
        }
    }
}
#endif
