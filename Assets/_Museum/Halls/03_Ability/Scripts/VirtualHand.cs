using UnityEngine;
using UnityEngine.InputSystem;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// 기획서 03 §9.1 — 실제 손과 가상 손의 분리.
    /// - RawHandPose:      source (실제 컨트롤러 추적). 절대 바꾸지 않는다.
    /// - VisualHand:       이 오브젝트 (보이는 손) = source + CorrectionOffset
    /// - InteractionHand:  CatchPoint (잡기 판정) — VisualHand와 같은 보정 위치를 쓴다 (보이는 손과 판정이 어긋나지 않게)
    /// - CorrectionOffset: Offset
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
        [Tooltip("Editor-only test: grip counts as freshly pressed every frame (ignored in builds)")]
        public bool debugGrip;

        public Vector3 Offset => _offset;
        public Vector3 RealCatchPoint => catchPoint ? catchPoint.position - _offset : transform.position;
        public Vector3 CatchPoint => catchPoint ? catchPoint.position : transform.position;

        Vector3 _offset, _target, _vel;
        bool _returning;
        float _curl, _autoCurl, _autoCurlTimer;
        InputAction _grip;
        bool _gripHeld;

        /// <summary>Grip (잡기 입력) state.</summary>
        public float GripValue => _grip != null ? _grip.ReadValue<float>() : 0f;
        public bool GripHeld => _gripHeld;
        public float LastGripDownTime { get; private set; } = -99f;
        public Vector3 RawPosition => source ? source.position : transform.position;

        // 신체관: 가상 손을 장치 위에 고정 — 컨트롤러 추적과 분리된다 (실제 추적 데이터는 그대로)
        bool _pinned; Vector3 _pinPos; Quaternion _pinRot;
        public bool Pinned => _pinned;
        public void Pin(Vector3 position, Quaternion rotation) { _pinned = true; _pinPos = position; _pinRot = rotation; Follow(); }
        public void Unpin() { _pinned = false; }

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
            bool held = GripValue > 0.55f;
            if (held && !_gripHeld) LastGripDownTime = Time.time;
#if UNITY_EDITOR
            if (debugGrip) { held = true; LastGripDownTime = Time.time; }
#endif
            _gripHeld = held;
            _offset = Vector3.SmoothDamp(_offset, _target, ref _vel, _returning ? returnSmoothTime : offsetSmoothTime);
            Follow();

            if (_autoCurlTimer > 0f) { _autoCurlTimer -= Time.deltaTime; if (_autoCurlTimer <= 0f) _autoCurl = 0f; }
            float want = _pinned ? 0.35f : Mathf.Max(GripValue, _autoCurl);   // 고정된 손은 장치를 누른 자세로 멈춘다
            _curl = Mathf.MoveTowards(_curl, want, Time.deltaTime * 6f);
            ApplyCurl(_curl);
        }

        void Follow()
        {
            if (_pinned) { transform.SetPositionAndRotation(_pinPos, _pinRot); return; }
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
