using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Feedback;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// Wraps the XRI Starter "XR Origin (XR Rig)" so every scene behaves the same:
    /// - finds head / hands
    /// - movement policy  (left-stick walking and hold-to-aim teleport, right-stick snap turn)
    /// - pointer policy   (short STRAIGHT ray, 4 m — no big curved arc when pointing at far things)
    /// - haptics policy   (all XRI default hover/select vibration OFF; only MuseumHaptics may vibrate)
    /// </summary>
    public class XRRig : MonoBehaviour
    {
        public static XRRig Instance { get; private set; }

        public Transform origin;
        public Transform head;
        public Transform leftHand;
        public Transform rightHand;

        public enum LocomotionMode { None, LeftStickWalk }
        [Tooltip("None = real head/body only (exhibit halls). LeftStickWalk = hub spaces (left stick walk, right stick snap turn)")]
        public LocomotionMode locomotion = LocomotionMode.None;
        [Tooltip("Walk speed (m/s). Used only when smooth stick movement is selected.")]
        [Header("Stick walk speed (m/s) — 안전 메뉴의 느리게 / 보통 / 빠르게")]
        [Range(1f, 3.5f)] public float slowSpeed = 1.8f;
        [Range(1f, 3.5f)] public float normalSpeed = 2.5f;
        [Range(1f, 3.5f)] public float fastSpeed = 3.0f;
        public float SpeedFor(int level) => level <= 0 ? slowSpeed : level >= 2 ? fastSpeed : normalSpeed;
        bool movementLocked;
        public bool TutorialActive { get; set; }
        [Tooltip("Pointer ray length (m)")]
        public float rayLength = 4f;
        [Tooltip("오른쪽 스틱 스냅 회전 각도 (°) — 모든 공간 공통")]
        [Range(5f, 90f)] public float snapTurnDegrees = 15f;

        void Awake()
        {
            Instance = this;
            Resolve();
            ApplyPointerPolicy();
            ApplyHapticPolicy();
            if (locomotion == LocomotionMode.None) DisableLocomotion();
            else LeftStickWalk();
            MuseumSettings.Changed += ApplyMovementSettings;
        }
        [Tooltip("모든 공간에서 같은 기본 손(ABILITY 기준, Common/Resources/XR/CommonXRHand_*)을 쓴다. 씬에 그 컨트롤러를 따르는 손이 이미 있으면 만들지 않는다")]
        public bool commonHands = true;
        void Start() { if (commonHands) CommonXRHands.Ensure(this); }
        void OnDestroy() { MuseumSettings.Changed -= ApplyMovementSettings; if (Instance == this) Instance = null; }

        /// <summary>이동 속도 설정 (피드백 06: 기본 2.2 m/s, 느림/빠름 선택). 가속·카메라 흔들림 없음.</summary>
        public void ApplyMovementSettings()
        {
            if (movementLocked || locomotion == LocomotionMode.None) return;
            ApplyLocomotionPreference();
        }

        public void Resolve()
        {
            if (origin == null)
            {
                var o = FindFirstObjectByType<Unity.XR.CoreUtils.XROrigin>();
                if (o != null) origin = o.transform;
            }
            if (origin == null) return;
            if (head == null) head = FindDeep(origin, "Main Camera");
            if (leftHand == null) leftHand = FindDeep(origin, "Left Controller");
            if (rightHand == null) rightHand = FindDeep(origin, "Right Controller");
        }

        // ── haptics ─────────────────────────────────────────────
        public void Haptic(Transform hand, float amplitude, float duration)
        {
            if (hand == null) return;
            var player = hand.GetComponent<UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics.HapticImpulsePlayer>();
            if (player != null) player.SendHapticImpulse(Mathf.Clamp01(amplitude), duration);
        }
        public void HapticBoth(float amplitude, float duration) { Haptic(leftHand, amplitude, duration); Haptic(rightHand, amplitude, duration); }

        /// <summary>XRI's default hover/select buzz would give hints (e.g. hovering a forbidden object) — turn it all off.</summary>
        void ApplyHapticPolicy()
        {
            if (origin == null) return;
            foreach (var f in origin.GetComponentsInChildren<SimpleHapticFeedback>(true)) f.enabled = false;
        }

        // ── pointer ─────────────────────────────────────────────
        void ApplyPointerPolicy()
        {
            if (origin == null) return;
            foreach (var c in origin.GetComponentsInChildren<CurveInteractionCaster>(true))
            {
                c.hitDetectionType = CurveInteractionCaster.HitDetectionType.Raycast; // straight, no cone snapping → no big arc
                c.castDistance = rayLength;
            }
            foreach (var v in origin.GetComponentsInChildren<CurveVisualController>(true))
                v.maxVisualCurveDistance = rayLength;
        }

        // ── locomotion ──────────────────────────────────────────
        /// <summary>Left-stick walking with optional hold-to-aim teleport and right-stick snap-turn.</summary>
        public void LeftStickWalk()
        {
            if (origin == null) return;
            var loco = origin.Find("Locomotion");
            if (loco != null)
            {
                loco.gameObject.SetActive(true);
                foreach (var n in new[] { "Grab Move", "Climb", "Jump" })
                {
                    var c = loco.Find(n);
                    if (c != null) c.gameObject.SetActive(false);
                }
                var turn = loco.Find("Turn");
                var cont = turn != null ? turn.GetComponent<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.ContinuousTurnProvider>() : null;
                if (cont != null) cont.enabled = false;
            }
            EnsureTeleportAreas();
            ApplyLocomotionPreference();
        }

        void ApplyLocomotionPreference()
        {
            if (origin == null) return;
            bool hybrid = !TutorialActive && MuseumSettings.HoldToTeleport;
            var loco = origin.Find("Locomotion");
            var move = loco ? loco.GetComponentInChildren<DynamicMoveProvider>(true) : null;
            if (move)
            {
                move.moveSpeed = SpeedFor(MuseumSettings.MoveLevel);
                move.gameObject.SetActive(true);
            }
            var snap = loco ? loco.GetComponentInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider>(true) : null;
            if (snap) snap.turnAmount = snapTurnDegrees;   // 한 번에 15°씩 (기본 45°는 너무 크다)
            var teleport = loco ? loco.Find("Teleportation") : null;
            if (teleport) teleport.gameObject.SetActive(hybrid);
            if (leftHand && leftHand.TryGetComponent<ControllerInputActionManager>(out var leftController))
                leftController.ConfigureHybridMovement(hybrid ? move : null);
            SetController(leftHand, smoothMotion: true);
            if (leftHand && leftHand.TryGetComponent<ControllerInputActionManager>(out var leftNoTp)) leftNoTp.SetTeleportModeAllowed(hybrid);
            // Keep the right stick assigned to snap-turn in both comfort modes.
            SetController(rightHand, smoothMotion: false);
            if (rightHand && rightHand.TryGetComponent<ControllerInputActionManager>(out var rightController))
                rightController.SetTeleportModeAllowed(false);   // 오른쪽 스틱 = 스냅 회전 전용
            var rightTeleport = rightHand ? rightHand.Find("Teleport Interactor") : null;
            if (rightTeleport) rightTeleport.gameObject.SetActive(false);
        }

        void EnsureTeleportAreas()
        {
            foreach (var floor in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (floor.name == "Floor") EnsureTeleportArea(floor.GetComponent<Collider>());
        }

        public void EnsureTeleportArea(Collider surface)
        {
            if (!surface || surface.isTrigger || surface.bounds.size.y > 0.25f) return;
            int teleportMask = InteractionLayerMask.GetMask("Teleport");
            if (teleportMask == 0) return;
            var loco = origin ? origin.Find("Locomotion/Teleportation") : null;
            var provider = loco ? loco.GetComponent<TeleportationProvider>() : null;
            var area = surface.GetComponent<TeleportationArea>();
            if (!area) area = surface.gameObject.AddComponent<TeleportationArea>();
            var layers = area.interactionLayers;
            layers.value = teleportMask;
            area.interactionLayers = layers;
            if (provider) area.teleportationProvider = provider;
        }

        static void SetController(Transform hand, bool smoothMotion)
        {
            var m = hand != null ? hand.GetComponent<ControllerInputActionManager>() : null;
            if (m == null) return;
            m.smoothMotionEnabled = smoothMotion;
            m.smoothTurnEnabled = false; // snap turn only
        }

        /// <summary>Temporarily stop/allow stick walking & turning (e.g. DO NOTHING while an attempt runs). Exit input is never affected.</summary>
        public void SetLocomotionActive(bool on)
        {
            if (origin == null || locomotion == LocomotionMode.None) return;
            var loco = origin.Find("Locomotion");
            movementLocked = !on;
            if (loco != null) loco.gameObject.SetActive(on);
            if (on) ApplyLocomotionPreference();
            else
            {
                // XRI's teleport aim action lives on the controller manager, outside Locomotion.
                // Force its teleport action off while a hall explicitly locks movement.
                if (leftHand && leftHand.TryGetComponent<ControllerInputActionManager>(out var leftController))
                    leftController.ConfigureHybridMovement(null);
                SetController(leftHand, smoothMotion: true);
                SetController(rightHand, smoothMotion: true);
                foreach (var hand in new[] { leftHand, rightHand })
                {
                    var tp = hand ? hand.Find("Teleport Interactor") : null;
                    if (tp) tp.gameObject.SetActive(false);
                }
            }
        }

        public void DisableLocomotion()
        {
            if (origin == null) return;
            var loco = origin.Find("Locomotion");
            if (loco != null) loco.gameObject.SetActive(false);
            SetController(leftHand, smoothMotion: true);
            SetController(rightHand, smoothMotion: true);
            foreach (var name in new[] { "Left Controller", "Right Controller" })
            {
                var c = FindDeep(origin, name);
                var tp = c != null ? c.Find("Teleport Interactor") : null;
                if (tp != null) tp.gameObject.SetActive(false);
            }
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var r = FindDeep(c, name);
                if (r != null) return r;
            }
            return null;
        }
    }
}
