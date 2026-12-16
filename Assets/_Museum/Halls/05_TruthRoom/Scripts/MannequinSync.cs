using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// 마지막 전시실의 인간형 마네킹 — 손 스캔 뒤 플레이어의 머리와 양손을 거울처럼 따라 한다.
    /// 다리: Quest가 추적하는 것은 HMD와 두 컨트롤러뿐이다. 그래서 다리는 머리 높이(앉기 → 무릎 굽힘)와
    /// 몸의 이동(옆걸음 → 발을 한 발씩 옮김)에서만 추정한다 — 발목·무릎을 직접 추적한다고 말하지 않는다.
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
        [Tooltip("거울이 켜지기 전에는 보이지 않는다")]
        public bool hiddenAtStart = true;
        [Tooltip("발을 옮기기 시작하는 거리 (m)")]
        public float stepDistance = 0.2f;
        public float stepSeconds = 0.24f;
        public float stepLift = 0.07f;

        XRRig _rig;
        MannequinModel _model;
        Quaternion _rootRest, _headRest;
        readonly Quaternion[] _armRest = new Quaternion[2], _forearmRest = new Quaternion[2], _handRest = new Quaternion[2];
        Vector3 _lastHead, _lastL, _lastR;
        readonly Vector3[] _target = new Vector3[2], _palmLocal = new Vector3[2], _palm = new Vector3[2];
        bool _targetsInit;
        readonly Quaternion[] _thighRest = new Quaternion[2], _shinRest = new Quaternion[2], _footRest = new Quaternion[2];
        readonly Vector3[] _footInRoot = new Vector3[2], _footPlant = new Vector3[2], _footFrom = new Vector3[2];
        readonly float[] _stepT = { 1f, 1f };
        float _rootLocalY, _floorLocalY, _standY;
        bool _feetInit;
        Renderer[] _renderers;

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
            for (int i = 0; i < 2; i++)
            {
                _thighRest[i] = _model.Thigh[i].localRotation;
                _shinRest[i] = _model.Shin[i].localRotation;
                _footRest[i] = Quaternion.Inverse(_model.Root.rotation) * _model.Foot[i].rotation;
                _footInRoot[i] = _model.Root.InverseTransformPoint(_model.Foot[i].position);
            }
            _rootLocalY = _model.Root.localPosition.y;
            _floorLocalY = transform.InverseTransformPoint(_model.Foot[0].position).y;
            _renderers = _model.Root.GetComponentsInChildren<Renderer>(true);
            if (hiddenAtStart) SetVisible(false);
            // 팔을 내린 자세에서 손바닥은 몸 안쪽을 본다 (T자세에서 팔을 아래로 돌린 결과) → 손바닥 법선의 손 로컬 축
            var mid = (_model.Arm[0].position + _model.Arm[1].position) * 0.5f;
            for (int i = 0; i < 2; i++)
            {
                var outward = Vector3.ProjectOnPlane(_model.Arm[i].position - mid, Vector3.up).normalized;
                _palmLocal[i] = Quaternion.Inverse(_model.Hand[i].rotation) * -outward;
            }
        }

        public bool Visible { get; private set; } = true;
        public void SetVisible(bool on) { Visible = on; if (_renderers != null) foreach (var r in _renderers) if (r) r.enabled = on; }

        public void Begin() { if (Frozen) return; SetVisible(true); Syncing = true; MovedDistance = 0f; _targetsInit = false; _feetInit = false; if (_rig) { _standY = _rig.head.position.y; _lastHead = _rig.head.position; _lastL = _rig.leftHand ? _rig.leftHand.position : Vector3.zero; _lastR = _rig.rightHand ? _rig.rightHand.position : Vector3.zero; } }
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
            // 거울상 (서로 마주 봄): 플레이어의 왼손은 플레이어가 보기에 왼쪽 = 마네킹의 해부학적 오른팔(Arm[1])이 맡는다.
            // (이전: 왼손 → Arm[0](왼팔). 반사된 목표는 마네킹 오른쪽에 있는데 왼팔이 몸을 가로질러 뻗어 팔이 X자로 교차했다)
            // 앉으면 엉덩이가 내려가고 무릎이 굽는다 (5 cm 이하의 고갯짓은 무시)
            _standY = Mathf.Max(_standY, head.position.y);
            float crouch = Mathf.Clamp(_standY - head.position.y - 0.05f, 0f, 0.7f);
            var lp = _model.Root.localPosition;
            lp.y = Mathf.Lerp(lp.y, _rootLocalY - crouch, k);
            _model.Root.localPosition = lp;
            PoseLegs(facing);
            PoseArm(1, _rig.leftHand, true, k);
            PoseArm(0, _rig.rightHand, false, k);
            _targetsInit = true;
        }

        /// <summary>
        /// i = 마네킹 팔 (0 왼팔 · 1 오른팔), tracked = 그 팔이 맡는 플레이어 컨트롤러(반대쪽 손).
        /// 위치: 컨트롤러 위치를 거울면에 반사한 점 (부드럽게). 팔꿈치: 그 팔의 어깨 바깥 · 아래 · 뒤쪽 (몸을 가로지르지 않는다 —
        /// 플레이어가 실제로 팔을 교차하면 목표가 반대쪽으로 가므로 그대로 교차한다). 손목: 반사된 손바닥 방향으로 팔뚝 축 회전만.
        /// 실제 추적 컨트롤러만 쓴다 — ABILITY의 가상 손 보정값은 전달되지 않는다.
        /// </summary>
        void PoseArm(int i, Transform tracked, bool trackedIsLeft, float k)
        {
            var arm = _model.Arm[i]; var elbow = _model.Forearm[i]; var hand = _model.Hand[i];
            arm.localRotation = _armRest[i]; elbow.localRotation = _forearmRest[i];
            Vector3 raw = tracked ? Reflect(tracked.position) : arm.position + Vector3.down;
            _target[i] = _targetsInit ? Vector3.Lerp(_target[i], raw, k) : raw;
            var mid = (_model.Arm[0].position + _model.Arm[1].position) * 0.5f;
            var outward = Vector3.ProjectOnPlane(arm.position - mid, Vector3.up).normalized;
            var facing = Vector3.ProjectOnPlane(_model.Head.forward, Vector3.up).normalized;
            Vector3 pole = Vector3.down + outward * 0.6f - facing * 0.4f;
            Bend(arm, elbow, hand, _target[i], pole);
            if (!tracked) return;
            // 손바닥: 플레이어 왼손 손바닥 ≈ 컨트롤러 +X, 오른손 ≈ -X → 거울 반사 → 팔뚝 축으로만 돌려 맞춘다
            var want = ReflectDir(trackedIsLeft ? tracked.right : -tracked.right);
            _palm[i] = _targetsInit ? Vector3.Slerp(_palm[i], want, k) : want;
            var axis = (hand.position - elbow.position).normalized;
            var cur = Vector3.ProjectOnPlane(hand.rotation * _palmLocal[i], axis);
            var tgt = Vector3.ProjectOnPlane(_palm[i], axis);
            if (cur.sqrMagnitude > 1e-4f && tgt.sqrMagnitude > 1e-4f)
                hand.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(cur, tgt, axis), axis) * hand.rotation;
        }

        /// <summary>발은 바닥에 붙어 있다가, 몸이 stepDistance 이상 옮겨 가면 한 발씩 짧게 들어 옮긴다. 무릎은 앞으로 굽는다.</summary>
        void PoseLegs(Quaternion facing)
        {
            float floorY = transform.TransformPoint(new Vector3(0f, _floorLocalY, 0f)).y;
            var knee = facing * Vector3.forward;
            for (int i = 0; i < 2; i++)
            {
                var want = _model.Root.TransformPoint(_footInRoot[i]); want.y = floorY;
                if (!_feetInit) { _footPlant[i] = _footFrom[i] = want; _stepT[i] = 1f; }
                bool otherStepping = _stepT[1 - i] < 1f;
                if (_stepT[i] >= 1f && !otherStepping && Vector3.Distance(_footPlant[i], want) > stepDistance)
                { _footFrom[i] = _footPlant[i]; _stepT[i] = 0f; }
                Vector3 foot = _footPlant[i];
                if (_stepT[i] < 1f)
                {
                    _stepT[i] = Mathf.Min(1f, _stepT[i] + Time.deltaTime / stepSeconds);
                    float s = Mathf.SmoothStep(0f, 1f, _stepT[i]);
                    foot = Vector3.Lerp(_footFrom[i], want, s) + Vector3.up * (Mathf.Sin(s * Mathf.PI) * stepLift);
                    if (_stepT[i] >= 1f) _footPlant[i] = want;
                }
                _model.Thigh[i].localRotation = _thighRest[i]; _model.Shin[i].localRotation = _shinRest[i];
                Bend(_model.Thigh[i], _model.Shin[i], _model.Foot[i], foot, knee);
                _model.Foot[i].rotation = _model.Root.rotation * _footRest[i];
            }
            _feetInit = true;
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
