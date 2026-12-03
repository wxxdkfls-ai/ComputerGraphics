using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MuseumOfLies.Weight
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class WeightCube : XRSimpleInteractable
    {
        public WeightProductType productType;
        public string objectName;
        [Range(0.1f, 1f)] public float movementRatio = 1f;
        [Range(0.05f, 0.12f)] public float maxVisualGap = 0.10f;
        [Header("Inspection (기획서 01 §15) — a lift counts when the REAL hand rises this far and holds")]
        [Min(0.02f)] public float inspectLift = 0.08f;
        [Min(0.1f)] public float inspectHold = 0.5f;
        [Min(0.03f)] public float grabReach = 0.24f;
        [Min(0.02f)] public float minimumLift = 0.06f;
        [Min(0.3f)] public float maxTravel = 1.15f;
        [Min(0.1f)] public float dockSpeed = 1.8f;
        [Min(0.5f)] public float recoverAfter = 1.8f;
        public Vector3 halfSize = Vector3.one * 0.08f;
        public AudioSource feedback;
        public AudioClip grabClip, placeClip;

        WeightGame game;
        Rigidbody body;
        IXRSelectInteractor holder;
        TrackedPoseDriver driver;
        Transform hand;
        Vector3 startHand, startObject, localGrip;
        Quaternion startHandRotation, startRotation;
        float releasedAt, heldAt;
        bool countedLift, docking, loose, observedTrackedControl;

        public string ObjectId { get; private set; }
        public Vector3 SpawnPosition { get; private set; }
        public int Units { get; private set; }
        public string PackedOrderId { get; private set; }
        public System.Collections.Generic.IReadOnlyList<string> PackedProductIds { get; private set; }
        public WeightSlot Home { get; private set; }
        public WeightSlot Slot { get; private set; }
        public bool Settled => Slot && !Held && !docking;
        public bool Held => holder != null;
        public int GrabCount { get; private set; }
        public int LiftCount { get; private set; }
        public float PeakHandLift { get; private set; }
        public float PeakObjectLift { get; private set; }
        public float PeakGap { get; private set; }
        public float HeldSeconds { get; private set; }
        public bool TrackingValid { get; private set; } = true;
        /// <summary>Met the inspection rule at least once (grab + real-hand lift ≥ inspectLift held ≥ inspectHold).</summary>
        public bool Inspected { get; private set; }
        /// <summary>Times the visual-gap safety limit clipped the ratio (기획서 §14.8 — recorded).</summary>
        public int GainLimitHits { get; private set; }
        public int ResetCount { get; internal set; }
        public string Label { get; internal set; }
        Transform originSpace;
        bool limitedThisGrab;

        protected override void Awake()
        {
            base.Awake();
            body = GetComponent<Rigidbody>();
        }

        public void Initialize(WeightGame owner, string id, int units, float ratio, WeightSlot home, bool animate)
        {
            game = owner;
            ObjectId = id;
            Units = units;
            movementRatio = ratio;
            Home = home;
            SpawnPosition = DockPosition(home);
            Dock(home, animate);
        }

        internal void SetManifest(string orderId, string[] productIds)
        {
            PackedOrderId = orderId;
            PackedProductIds = System.Array.AsReadOnly((string[])productIds.Clone());
        }

        static Transform TrackedHand(IXRInteractor interactor)
        {
            for (var t = interactor.transform; t; t = t.parent)
                if (t.name == "Left Controller" || t.name == "Right Controller") return t;
            return interactor.transform;
        }

        bool InReach(IXRInteractor interactor)
        {
            var point = TrackedHand(interactor).position;
            foreach (var shape in colliders)
                if ((shape.ClosestPoint(point) - point).sqrMagnitude <= grabReach * grabReach) return true;
            return false;
        }

        public override bool IsHoverableBy(IXRHoverInteractor interactor) =>
            base.IsHoverableBy(interactor) && (Held || (game && game.CanGrab(this) && !docking && InReach(interactor)));

        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            base.IsSelectableBy(interactor) && (holder == interactor ||
            (!Held && game && game.CanGrab(this) && interactor.interactablesSelected.Count == 0 && !docking && InReach(interactor)));

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            holder = args.interactorObject;
            hand = TrackedHand(holder);
            driver = hand.GetComponent<TrackedPoseDriver>();
            originSpace = game && game.rig && game.rig.origin ? game.rig.origin : null;
            startHand = HandLocal();
            limitedThisGrab = false;
            startHandRotation = hand.rotation;
            startObject = transform.position;
            startRotation = transform.rotation;
            localGrip = transform.InverseTransformPoint(hand.position);
            heldAt = Time.unscaledTime;
            countedLift = false;
            observedTrackedControl = driver && driver.trackingStateInput.action?.activeControl != null;
            GrabCount++;
            loose = false;
            body.isKinematic = true;
            ClearSlot();
            Play(grabClip);
            base.OnSelectEntered(args);
            game.Refresh();
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            if (holder == args.interactorObject)
            {
                HeldSeconds += Time.unscaledTime - heldAt;
                game?.RestoreVisual(hand);
                holder = null;
                hand = null;
                if (game && !game.Cleaning)
                {
                    if (args.isCanceled) game.Recover(this);
                    else
                    {
                        loose = true;
                        releasedAt = Time.unscaledTime;
                        body.isKinematic = false;
                        body.linearVelocity = Vector3.zero;
                        body.angularVelocity = Vector3.zero;
                        game.TryDock(this, true);
                    }
                    game.Refresh();
                }
            }
            base.OnSelectExited(args);
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase phase)
        {
            base.ProcessInteractable(phase);
            if (!game || (phase != XRInteractionUpdateOrder.UpdatePhase.Late &&
                          phase != XRInteractionUpdateOrder.UpdatePhase.OnBeforeRender)) return;

            if (Held)
            {
                // origin-local: walking/turning with the stick moves the XR Origin, not the arm — never counted as lift
                var delta = hand ? HandLocal() - startHand : Vector3.zero;
                var trackingAction = driver ? driver.trackingStateInput.action : null;
                bool hasTrackingControl = trackingAction?.activeControl != null;
                observedTrackedControl |= hasTrackingControl;
                bool tracked = hand && (!observedTrackedControl || (hasTrackingControl &&
                    (trackingAction.ReadValue<int>() & (int)InputTrackingState.Position) != 0));
                if (!tracked || delta.sqrMagnitude > maxTravel * maxTravel)
                {
                    if (!tracked) TrackingValid = false;
                    if (phase == XRInteractionUpdateOrder.UpdatePhase.Late) interactionManager.SelectCancel(holder, this);
                    return;
                }

                var rotation = hand.rotation * Quaternion.Inverse(startHandRotation) * startRotation;
                var natural = hand.position - rotation * localGrip;
                // Preserve the grip through rotation, then offset only the translation on world Y.
                var target = natural;
                float wanted = delta.y * (1f - movementRatio);
                if (Mathf.Abs(wanted) > maxVisualGap && !limitedThisGrab) { limitedThisGrab = true; GainLimitHits++; }
                target.y -= Mathf.Clamp(wanted, -maxVisualGap, maxVisualGap);
                var extent = Extents(rotation);
                target.y = Mathf.Max(target.y, game.SupportHeight(target, extent) + extent.y);
                float gap = Vector3.Distance(target, natural);
                if (gap > maxVisualGap + 0.001f)
                {
                    if (phase == XRInteractionUpdateOrder.UpdatePhase.Late) interactionManager.SelectCancel(holder, this);
                    return;
                }
                transform.SetPositionAndRotation(target, rotation);
                PeakHandLift = Mathf.Max(PeakHandLift, delta.y);
                PeakObjectLift = Mathf.Max(PeakObjectLift, target.y - startObject.y);
                PeakGap = Mathf.Max(PeakGap, gap);
                if (!countedLift && delta.y >= minimumLift)
                {
                    LiftCount++;
                    countedLift = true;
                }
                if (!Inspected && delta.y >= inspectLift && Time.unscaledTime - heldAt >= inspectHold)
                {
                    Inspected = true;
                    game.OnInspected(this);
                }
                game.AlignVisual(hand, transform.TransformPoint(localGrip) - hand.position);
                return;
            }

            if (phase != XRInteractionUpdateOrder.UpdatePhase.Late) return;
            if (docking)
            {
                var target = DockPosition(Slot);
                transform.position = Vector3.MoveTowards(transform.position, target, dockSpeed * Time.unscaledDeltaTime);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Slot.transform.rotation, 720f * Time.unscaledDeltaTime);
                if ((transform.position - target).sqrMagnitude < 0.000001f &&
                    Quaternion.Angle(transform.rotation, Slot.transform.rotation) < 0.1f)
                {
                    transform.SetPositionAndRotation(target, Slot.transform.rotation);
                    docking = false;
                    Play(placeClip);
                    game.OnSettled(this);
                }
            }
            else if (loose)
            {
                if (game.TryDock(this, false)) return;
                if (Time.unscaledTime - releasedAt > recoverAfter || transform.position.y < -0.15f)
                    game.Recover(this);
            }
        }

        Vector3 HandLocal() => originSpace ? originSpace.InverseTransformPoint(hand.position) : hand.position;

        internal float Bottom => transform.position.y - Extents(transform.rotation).y;

        internal void Dock(WeightSlot socket, bool animate)
        {
            ClearSlot();
            Slot = socket;
            socket.Product = this;
            loose = false;
            body.isKinematic = true;
            docking = animate;
            if (!animate) transform.SetPositionAndRotation(DockPosition(socket), socket.transform.rotation);
        }

        internal void ClearSlot()
        {
            if (Slot && Slot.Product == this) Slot.Product = null;
            Slot = null;
        }

        internal void Cancel()
        {
            if (Held && interactionManager) interactionManager.SelectCancel(holder, this);
        }

        Vector3 DockPosition(WeightSlot socket) => socket.transform.position + Vector3.up * halfSize.y;

        Vector3 Extents(Quaternion rotation)
        {
            var x = rotation * Vector3.right * halfSize.x;
            var y = rotation * Vector3.up * halfSize.y;
            var z = rotation * Vector3.forward * halfSize.z;
            return new Vector3(Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
                Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
                Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z));
        }

        void Play(AudioClip clip)
        {
            if (feedback && clip) feedback.PlayOneShot(clip);
        }
    }
}
