using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// 마지막 전시실의 인간형 마네킹 — 손 스캔 뒤 플레이어의 머리와 양손을 거울처럼 따라 한다.
    /// 실제로 추적하는 것은 HMD와 두 컨트롤러뿐이므로 하체는 서 있는 자세 그대로 둔다(추적한 척하지 않음).
    /// 기준면(mirrorPlane)의 +Z 쪽에 플레이어, 반대쪽에 마네킹이 있다. Freeze()로 마지막 자세를 고정한다.
    /// </summary>
    public class MannequinSync : MonoBehaviour
    {
        public Transform mirrorPlane;            // 평면의 위치 · 법선(forward)
        public Material material;
        public GameObject modelPrefab;
        [Tooltip("동기화 중 움직임을 부드럽게 (0 = 즉시)")]
        [Range(0f, 0.9f)] public float smoothing = 0.35f;
        public bool Syncing { get; private set; }
        public bool Frozen { get; private set; }
        public float MovedDistance { get; private set; }   // 동기화 이후 플레이어가 머리·손을 움직인 누적 거리 (m)

        XRRig _rig;
        MannequinModel _model;
        Quaternion _rootRest, _headRest;
        readonly Quaternion[] _armRest = new Quaternion[2], _forearmRest = new Quaternion[2], _handRest = new Quaternion[2];
        Vector3 _lastHead, _lastL, _lastR;
        
        void Start()
        {
            _rig = XRRig.Instance ? XRRig.Instance : FindFirstObjectByType<XRRig>();
            if (!modelPrefab) return;
            _model = new MannequinModel(Instantiate(modelPrefab, transform), material, transform.forward);
            _model.Root.localScale *= 1.82f / _model.MeshBounds(transform).size.y;
            var b = _model.MeshBounds(transform);
            _model.Root.localPosition -= new Vector3(b.center.x, b.min.y, b.center.z);
            _rootRest = Quaternion.Inverse(transform.rotation) * _model.Root.rotation;
            _headRest = Quaternion.Inverse(_model.Root.rotation) * _model.Head.rotation;
            for (int i = 0; i < 2; i++)
            {
                _armRest[i] = _model.Arm[i].localRotation;
                _forearmRest[i] = _model.Forearm[i].localRotation;
                MannequinModel.Aim(_model.Arm[i], _model.Forearm[i], Vector3.down);
                MannequinModel.Aim(_model.Forearm[i], _model.Hand[i], Vector3.down);
                _handRest[i] = Quaternion.Inverse(_model.Root.rotation) * _model.Hand[i].rotation;
            }
        }

        public void Begin() { if (Frozen) return; Syncing = true; MovedDistance = 0f; if (_rig) { _lastHead = _rig.head.position; _lastL = _rig.leftHand ? _rig.leftHand.position : Vector3.zero; _lastR = _rig.rightHand ? _rig.rightHand.position : Vector3.zero; } }
        public void Freeze() { Syncing = false; Frozen = true; }

        /// <summary>엔딩 외부 시점: 고정한 자세 그대로 유리관 안(target)으로 옮긴다. target.forward 쪽을 바라본다.</summary>
        public void PlaceAt(Transform target)
        {
            if (_model == null || !target) return;
            // 마네킹 모델은 이 오브젝트의 자식 → 부모만 옮기면 고정된 자세가 그대로 따라온다
            transform.SetPositionAndRotation(target.position, target.rotation);
        }

        Vector3 Reflect(Vector3 p)
        {
            var n = mirrorPlane.forward; float d = Vector3.Dot(p - mirrorPlane.position, n);
            return p - 2f * d * n;
        }
        Vector3 ReflectDir(Vector3 v) { var n = mirrorPlane.forward; return v - 2f * Vector3.Dot(v, n) * n; }

        void LateUpdate()
        {
            if (!Syncing || _model == null || !_rig || !_rig.head || !mirrorPlane) return;
            var head = _rig.head;
            MovedDistance += Vector3.Distance(head.position, _lastHead) + (_rig.leftHand ? Vector3.Distance(_rig.leftHand.position, _lastL) : 0) + (_rig.rightHand ? Vector3.Distance(_rig.rightHand.position, _lastR) : 0);
            _lastHead = head.position; if (_rig.leftHand) _lastL = _rig.leftHand.position; if (_rig.rightHand) _lastR = _rig.rightHand.position;

            float k = 1f - Mathf.Pow(smoothing, Time.deltaTime * 60f);
            if (smoothing <= 0f) k = 1f;
            var f = Vector3.ProjectOnPlane(ReflectDir(head.forward), Vector3.up);
            if (f.sqrMagnitude < 1e-4f) f = transform.forward;
            var facing = Quaternion.LookRotation(f.normalized);
            _model.Root.rotation = Quaternion.Slerp(_model.Root.rotation, facing * _rootRest, k);
            var headRot = Quaternion.LookRotation(ReflectDir(head.forward), ReflectDir(head.up));
            _model.Head.rotation = Quaternion.Slerp(_model.Head.rotation, headRot * _rootRest * _headRest, k);
            // 머리 위치만 옮긴다 (발은 바닥에 — 상체 기울기는 표현하지 않는다)
            var target = Reflect(head.position - head.forward * 0.06f);
            var move = target - _model.Head.position; move.y = 0f;
            _model.Root.position += move * k;
            // 거울상: 플레이어의 오른손 ↔ 마네킹의 왼손(같은 쪽에 보인다)
            PoseArm(1, _rig.rightHand, k);
            PoseArm(0, _rig.leftHand, k);
        }

        void PoseArm(int i, Transform tracked, float k)
        {
            var arm = _model.Arm[i]; var elbow = _model.Forearm[i]; var hand = _model.Hand[i];
            arm.localRotation = _armRest[i]; elbow.localRotation = _forearmRest[i];
            Vector3 target = tracked ? Reflect(tracked.position) : arm.position + Vector3.down;
            float side = i == 0 ? -1f : 1f;
            Vector3 pole = Vector3.down + _model.Root.rotation * new Vector3(side * 0.6f, 0f, -0.3f);
            Bend(arm, elbow, hand, target, pole);
        }

        static void Bend(Transform start, Transform middle, Transform end, Vector3 target, Vector3 pole)
        {
            float upper = Vector3.Distance(start.position, middle.position), lower = Vector3.Distance(middle.position, end.position);
            Vector3 offset = target - start.position;
            Vector3 dir = offset.sqrMagnitude > 1e-6f ? offset.normalized : Vector3.down;
            float reach = Mathf.Clamp(offset.magnitude, Mathf.Abs(upper - lower) + 0.001f, upper + lower - 0.001f);
            float along = (upper * upper - lower * lower + reach * reach) / (2f * reach);
            float bend = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 joint = dir * along + Vector3.ProjectOnPlane(pole, dir).normalized * bend;
            MannequinModel.Aim(start, middle, joint);
            MannequinModel.Aim(middle, end, start.position + dir * reach - middle.position);
        }
    }
}
