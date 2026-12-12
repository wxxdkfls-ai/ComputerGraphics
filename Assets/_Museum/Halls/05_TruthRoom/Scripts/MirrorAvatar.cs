#if UNITY_EDITOR
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>Drives the reflected mannequin from HMD and controller poses.</summary>
    public class MirrorAvatar : MonoBehaviour
    {
        public float planeZ = 8.9f;
        public Material material;
        public GameObject modelPrefab;

        XRRig _rig;
        MannequinModel _model;
        Quaternion _rootRest, _headRest;
        readonly Quaternion[] _armRest = new Quaternion[2];
        readonly Quaternion[] _forearmRest = new Quaternion[2];
        readonly Quaternion[] _handRest = new Quaternion[2];
        readonly Quaternion[] _thighRest = new Quaternion[2];
        readonly Quaternion[] _shinRest = new Quaternion[2];
        readonly Quaternion[] _footRest = new Quaternion[2];
        readonly float[] _ankleHeight = new float[2];

        public bool HandRaised { get; private set; }
        public bool LeftRaised { get; private set; }
        public bool RightRaised { get; private set; }

        void Start()
        {
            _rig = FindFirstObjectByType<XRRig>();
            if (!modelPrefab) return;
            _model = new MannequinModel(Instantiate(modelPrefab, transform), material, Vector3.forward);
            _model.Root.localScale *= 1.82f / _model.MeshBounds(transform).size.y;
            float sole = _model.MeshBounds(transform).min.y;
            _rootRest = _model.Root.rotation;
            _headRest = _model.Head.rotation;
            for (int i = 0; i < 2; i++)
            {
                _armRest[i] = _model.Arm[i].localRotation;
                _forearmRest[i] = _model.Forearm[i].localRotation;
                MannequinModel.Aim(_model.Arm[i], _model.Forearm[i], Vector3.down);
                MannequinModel.Aim(_model.Forearm[i], _model.Hand[i], Vector3.down);
                _handRest[i] = _model.Hand[i].rotation;
                _thighRest[i] = _model.Thigh[i].localRotation;
                _shinRest[i] = _model.Shin[i].localRotation;
                _footRest[i] = _model.Foot[i].rotation;
                _ankleHeight[i] = transform.InverseTransformPoint(_model.Foot[i].position).y - sole;
            }
        }

        Vector3 Reflect(Vector3 p) => new Vector3(p.x, p.y, 2f * planeZ - p.z);
        static Vector3 Direction(Vector3 d) => new Vector3(d.x, d.y, -d.z);

        void LateUpdate()
        {
            if (_rig == null || _rig.head == null || _model == null) return;
            var head = _rig.head;
            var forward = Vector3.ProjectOnPlane(Direction(head.forward), Vector3.up);
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            var facing = Quaternion.LookRotation(forward);
            var headRotation = Quaternion.LookRotation(Direction(head.forward), Direction(head.up));
            _model.Root.rotation = facing * _rootRest;
            _model.Head.rotation = headRotation * _headRest;
            _model.Root.position += Reflect(head.position - head.forward * 0.06f) - _model.Head.position;

            // Reflection swaps the model's anatomical sides.
            LeftRaised = PoseArm(1, _rig.leftHand, facing, head.position.y);
            RightRaised = PoseArm(0, _rig.rightHand, facing, head.position.y);
            HandRaised = LeftRaised || RightRaised;
            float floor = _rig.origin ? _rig.origin.position.y : 0f;
            for (int i = 0; i < 2; i++)
            {
                var thigh = _model.Thigh[i];
                var shin = _model.Shin[i];
                var foot = _model.Foot[i];
                thigh.localRotation = _thighRest[i];
                shin.localRotation = _shinRest[i];
                var target = foot.position;
                target.y = floor + _ankleHeight[i];
                BendLimb(thigh, shin, foot, target, facing * Vector3.forward);
                foot.rotation = facing * _footRest[i];
            }
        }

        bool PoseArm(int i, Transform tracked, Quaternion facing, float headHeight)
        {
            var arm = _model.Arm[i];
            var elbow = _model.Forearm[i];
            var hand = _model.Hand[i];
            arm.localRotation = _armRest[i];
            elbow.localRotation = _forearmRest[i];

            Vector3 target = tracked ? Reflect(tracked.position) : arm.position + Vector3.down;
            float side = i == 0 ? -1f : 1f;
            Vector3 pole = Vector3.down + facing * new Vector3(side * 0.6f, 0f, -0.3f);
            BendLimb(arm, elbow, hand, target, pole);
            hand.rotation = tracked
                ? Quaternion.LookRotation(Direction(tracked.forward), Direction(tracked.up)) * _handRest[i]
                : facing * _handRest[i];
            return tracked && tracked.position.y > headHeight - 0.05f;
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
