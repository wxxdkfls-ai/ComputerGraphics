using UnityEngine;
using UnityEngine.InputSystem;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// 플레이어에게 보이는 "가상 손". 실제 컨트롤러 위치(source)를 따라가되, 게임이 지정한 오프셋만큼 옮겨서 그린다.
    /// 원안: 공 궤적/판정이 아니라 **가상 손 위치 보정**으로 잡게 만든다.
    /// - RealCatchPoint: 실제 손 기준 잡기 지점 (보정 전)
    /// - CatchPoint:     화면에 보이는 손 기준 잡기 지점 (판정은 이걸로 한다 = 플레이어가 보는 그대로)
    /// </summary>
    public class VirtualHand : MonoBehaviour
    {
        public Transform source;              // Left/Right Controller (tracked)
        public bool isLeft;
        public Transform catchPoint;          // child: palm center + a bit toward the fingers
        public Transform indexTip;            // child: for pressing the console button
        public Transform[] fingerJoints;      // 4 fingers × 3 joints (curl about local Y)
        public Transform[] thumbJoints;       // 2 joints
        [Tooltip("Seconds to reach the requested offset (smooth, never a jump)")]
        public float offsetSmoothTime = 0.07f;
        public float returnSmoothTime = 0.25f;

        public Vector3 Offset => _offset;
        public Vector3 RealCatchPoint => catchPoint ? catchPoint.position - _offset : transform.position;
        public Vector3 CatchPoint => catchPoint ? catchPoint.position : transform.position;

        Vector3 _offset, _target, _vel;
        bool _returning;
        float _curl, _autoCurl, _autoCurlTimer;
        InputAction _grip;

        void Awake()
        {
            _grip = new InputAction("Grip", InputActionType.Value, isLeft ? "<XRController>{LeftHand}/grip" : "<XRController>{RightHand}/grip");
        }
        void OnEnable() { _grip.Enable(); Application.onBeforeRender += Follow; }
        void OnDisable() { _grip.Disable(); Application.onBeforeRender -= Follow; }
        void OnDestroy() { _grip?.Dispose(); }

        /// <summary>World-space offset to draw the hand at. Smoothly approached.</summary>
        public void SetOffset(Vector3 worldOffset) { _target = worldOffset; _returning = false; }
        public void ClearOffset() { _target = Vector3.zero; _returning = true; }
        public void ResetOffsetImmediate() { _target = _offset = _vel = Vector3.zero; }

        /// <summary>Close the fingers for a moment (ball caught).</summary>
        public void Squeeze(float seconds = 0.6f) { _autoCurl = 0.75f; _autoCurlTimer = seconds; }

        void LateUpdate()
        {
            _offset = Vector3.SmoothDamp(_offset, _target, ref _vel, _returning ? returnSmoothTime : offsetSmoothTime);
            Follow();

            if (_autoCurlTimer > 0f) { _autoCurlTimer -= Time.deltaTime; if (_autoCurlTimer <= 0f) _autoCurl = 0f; }
            float want = Mathf.Max(_grip.ReadValue<float>(), _autoCurl);
            _curl = Mathf.MoveTowards(_curl, want, Time.deltaTime * 6f);
            ApplyCurl(_curl);
        }

        void Follow()
        {
            if (source == null) return;
            transform.SetPositionAndRotation(source.position + _offset, source.rotation);
        }

        void ApplyCurl(float c)
        {
            if (fingerJoints != null)
                for (int i = 0; i < fingerJoints.Length; i++)
                {
                    if (fingerJoints[i] == null) continue;
                    int seg = i % 3;
                    float rest = seg == 0 ? 8f : seg == 1 ? 12f : 8f;
                    float fist = seg == 0 ? 62f : seg == 1 ? 80f : 55f;
                    fingerJoints[i].localRotation = Quaternion.Euler(0f, -Mathf.Lerp(rest, fist, c), 0f);
                }
            if (thumbJoints != null)
                for (int i = 0; i < thumbJoints.Length; i++)
                    if (thumbJoints[i] != null)
                        thumbJoints[i].localRotation = Quaternion.Euler(0f, -Mathf.Lerp(5f, i == 0 ? 25f : 40f, c), 0f);
        }
    }
}
