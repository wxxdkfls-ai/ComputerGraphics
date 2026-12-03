using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MuseumOfLies.Weight
{
    // XRI owns selection. This component is the sole writer of the cube pose.
    public sealed class WeightCube : XRSimpleInteractable
    {
        [Range(0.1f, 1f)] public float verticalRatio = 1f;
        [Min(0.05f)] public float grabReach = 0.24f;
        [Min(0.1f)] public float maxTravel = 0.95f;
        [Min(0.05f)] public float returnSpeed = 1.6f;
        [Min(0.01f)] public float minimumLift = 0.06f;
        [SerializeField] Transform home;
        [SerializeField] Collider grabCollider;
        [SerializeField] AudioSource feedback;
        [SerializeField] AudioClip grabSound;
        [SerializeField] AudioClip returnSound;

        IXRSelectInteractor holder;
        Transform trackedHand;
        Vector3 handAtGrab;
        Vector3 cubeAtGrab;
        float handPeak;
        bool returning;

        public int GrabCount { get; private set; }
        public float PeakHandLift { get; private set; }
        public float PeakCubeLift { get; private set; }
        public bool LiftCompleted { get; private set; }
        public bool Busy => holder != null || returning;
        public event System.Action Changed;

        public void Configure(Transform dock, Collider shape, AudioSource source, AudioClip grab, AudioClip release)
        {
            home = dock;
            grabCollider = shape;
            feedback = source;
            grabSound = grab;
            returnSound = release;
        }

        // Use the raw, tracked controller rather than the far attach point, which can
        // move or stabilize independently of the controller after XRI selection.
        static Transform Hand(IXRInteractor interactor)
        {
            var origin = interactor.transform;
            for (var candidate = origin; candidate != null; candidate = candidate.parent)
                if (candidate.name == "Left Controller" || candidate.name == "Right Controller")
                    return candidate;
            return origin;
        }

        bool InReach(IXRInteractor interactor)
        {
            var position = Hand(interactor).position;
            return (grabCollider.ClosestPoint(position) - position).sqrMagnitude <= grabReach * grabReach;
        }

        public override bool IsHoverableBy(IXRHoverInteractor interactor) =>
            base.IsHoverableBy(interactor) && (isSelected || (!returning && InReach(interactor)));

        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            base.IsSelectableBy(interactor) &&
            (holder == interactor || (holder == null && !returning && InReach(interactor)));

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            holder = args.interactorObject;
            trackedHand = Hand(holder);
            handAtGrab = trackedHand.position;
            cubeAtGrab = transform.position;
            handPeak = 0f;
            GrabCount++;
            if (grabSound) feedback.PlayOneShot(grabSound);
            base.OnSelectEntered(args);
            Changed?.Invoke();
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            if (holder == args.interactorObject)
            {
                if (!args.isCanceled && handPeak >= minimumLift) LiftCompleted = true;
                holder = null;
                trackedHand = null;
                returning = true;
            }
            base.OnSelectExited(args);
            Changed?.Invoke();
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase updatePhase)
        {
            base.ProcessInteractable(updatePhase);
            bool beforeRender = updatePhase == XRInteractionUpdateOrder.UpdatePhase.OnBeforeRender;
            if (!beforeRender && updatePhase != XRInteractionUpdateOrder.UpdatePhase.Late) return;

            if (holder != null)
            {
                var delta = trackedHand ? trackedHand.position - handAtGrab : Vector3.zero;
                if (!trackedHand || delta.sqrMagnitude > maxTravel * maxTravel)
                {
                    if (!beforeRender) interactionManager.SelectCancel(holder, this);
                    return;
                }

                var target = cubeAtGrab + new Vector3(delta.x, delta.y * verticalRatio, delta.z);
                target.y = Mathf.Max(home.position.y, target.y);
                transform.position = target;
                handPeak = Mathf.Max(handPeak, delta.y);
                PeakHandLift = Mathf.Max(PeakHandLift, delta.y);
                PeakCubeLift = Mathf.Max(PeakCubeLift, target.y - cubeAtGrab.y);
                return;
            }

            if (beforeRender || !returning) return;
            transform.position = Vector3.MoveTowards(transform.position, home.position, returnSpeed * Time.unscaledDeltaTime);
            if (transform.position != home.position) return;

            returning = false;
            if (returnSound) feedback.PlayOneShot(returnSound);
            Changed?.Invoke();
        }

        public void ResetCube()
        {
            if (holder != null && interactionManager != null) interactionManager.SelectCancel(holder, this);
            returning = false;
            LiftCompleted = false;
            GrabCount = 0;
            PeakHandLift = PeakCubeLift = 0f;
            transform.SetPositionAndRotation(home.position, home.rotation);
        }
    }
}
