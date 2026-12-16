using System.Collections.Generic;
using MuseumOfLies.Common;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MuseumOfLies.Weight
{
    /// <summary>
    /// 1관 상품. 실제 추적 컨트롤러·HMD는 수정하지 않는다. 잡은 시점의 실제 손 위치(XR Origin 기준)를 기준점으로,
    /// 그 변위에 WeightProfile(이동 비율·들어 올리기 저항·속도/가속 제한·방향 전환 저항)을 적용해 가상 물체만 움직이고,
    /// 가상 손 모델을 물체의 잡기 지점에 붙인다. 실제 손과의 차이는 maxHandOffset 이하로 제한한다(넘으면 저항을 더하지 않음).
    /// 양손으로 잡으면 twoHandMultiplier만큼 운반이 쉬워지고, 초중량 상품은 한 손으로는 작업대 위에서 끌기만 된다.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class WeightCube : XRSimpleInteractable
    {
        public WeightProductType productType;
        public string objectName;
        [Tooltip("기록용: 적용된 이동 비율 (프로필에서 설정)")]
        [Range(0.05f, 1f)] public float movementRatio = 1f;
        [Header("Inspection (기획서 01 §15) — a lift counts when the REAL hand rises this far and holds")]
        [Min(0.02f)] public float inspectLift = 0.08f;
        [Min(0.1f)] public float inspectHold = 0.5f;
        [Min(0.03f)] public float grabReach = 0.24f;
        [Min(0.02f)] public float minimumLift = 0.06f;
        [Min(0.3f)] public float maxTravel = 1.5f;
        [Min(0.1f)] public float dockSpeed = 1.8f;
        [Min(0.5f)] public float recoverAfter = 1.8f;
        public Vector3 halfSize = Vector3.one * 0.08f;
        public AudioSource feedback;
        public AudioClip grabClip, placeClip;

        WeightGame game;
        Rigidbody body;
        readonly List<IXRSelectInteractor> holders = new List<IXRSelectInteractor>(2);
        readonly Transform[] hands = new Transform[2];
        readonly Vector3[] grips = new Vector3[2];
        readonly Vector3[] visualGrips = new Vector3[2];   // 가상 손 모델을 그릴 지점: 잡은 지점을 상품 표면 바깥으로 (손바닥이 상품 안에 묻히지 않게)
        [Tooltip("손바닥 반두께 + 여유 (m) — 가상 손 모델이 상품 표면에서 떨어져 있는 거리")]
        public float palmRadius = HandGrabFit.PalmRadius;
        TrackedPoseDriver driver;
        Transform originSpace;
        Vector3 refHand, refObject, pLocal, vLocal, lastHand, startObject;
        Quaternion gripRotation, rotLocal;
        float releasedAt, heldAt, strainBudget, nextStrain, nextDrag, nextCarry;
        bool countedLift, countedObjectLift, docking, loose, observedTrackedControl, limitedThisGrab, liftConsumed, wasFree;
        Transform lastHandReleased;

        public WeightProfile Profile { get; private set; }
        public string ObjectId { get; private set; }
        public Vector3 SpawnPosition { get; private set; }
        public int Units { get; private set; }
        public string PackedOrderId { get; private set; }
        public IReadOnlyList<string> PackedProductIds { get; private set; }
        public WeightSlot Home { get; private set; }
        public WeightSlot Slot { get; private set; }
        public bool Settled => Slot && !Held && !docking;
        public bool Held => holders.Count > 0;
        public bool TwoHanded => holders.Count > 1;
        bool DragMode => Profile && Profile.oneHandDragOnly && holders.Count == 1;
        public int GrabCount { get; private set; }
        public int LiftCount { get; private set; }
        public int ValidLiftCount { get; private set; }
        internal Rigidbody PhysicsBody => body;
        public float PeakHandLift { get; private set; }
        public float PeakObjectLift { get; private set; }
        public float PeakGap { get; private set; }
        public float HeldSeconds { get; private set; }
        public bool TrackingValid { get; private set; } = true;
        /// <summary>Met the inspection rule at least once (grab + real-hand lift ≥ inspectLift held ≥ inspectHold).</summary>
        public bool Inspected { get; private set; }
        /// <summary>Times the hand-offset safety limit capped the resistance (기획서 §14.8 — recorded).</summary>
        public int GainLimitHits { get; private set; }
        public int ResetCount { get; internal set; }
        public string Label { get; internal set; }
        /// <summary>Total real-hand path while held (m, origin space) and virtual object path (m).</summary>
        public float HandPath { get; private set; }
        public float ObjectPath { get; private set; }
        /// <summary>Seconds from the first grab to the first time the object left its support by 2 cm (-1 = never).</summary>
        public float LiftSeconds { get; private set; } = -1f;
        public bool UsedTwoHands { get; private set; }
        public float TwoHandSeconds { get; private set; }
        public float DragDistance { get; private set; }
        public int SlipCount { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            body = GetComponent<Rigidbody>();
            selectMode = InteractableSelectMode.Multiple;   // second hand = two-handed carry
        }

        /// <summary>개체 식별 번호 라벨 (서사 수정안 05): 상품에도 결과서와 같은 번호 체계 MOL-PR###-WT. 모든 상품이 같은 모양 라벨 — 무게를 암시하지 않는다.</summary>
        void AttachSerial(string id)
        {
            if (transform.Find("SerialLabel")) return;
            var rend = GetComponentInChildren<Renderer>(); if (rend == null) return;
            var b = rend.bounds;   // front face (toward the worker), lower half — works for closed and open products alike
            var front = transform.InverseTransformPoint(b.center + new Vector3(0, -b.extents.y * 0.45f, -b.extents.z - 0.0015f));
            var go = new GameObject("SerialLabel"); go.transform.SetParent(transform, false);
            go.transform.localPosition = front; go.transform.rotation = Quaternion.identity;
            var t = go.AddComponent<TMPro.TextMeshPro>();
            int n = 0; foreach (var ch in id ?? "") n = (n * 31 + ch) % 997;
            t.text = $"{MuseumSession.SerialFor("PR", n, "WT")}\n<size=70%>SN 2303{n:00000}</size>";
            t.fontSize = 0.13f; t.color = MuseumPalette.Charcoal; t.alignment = TMPro.TextAlignmentOptions.Center;
            t.rectTransform.sizeDelta = new Vector2(0.12f, 0.04f); t.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            var lossy = transform.lossyScale; go.transform.localScale = new Vector3(1f / Mathf.Max(lossy.x, 1e-4f), 1f / Mathf.Max(lossy.y, 1e-4f), 1f / Mathf.Max(lossy.z, 1e-4f));
        }

        public void Initialize(WeightGame owner, string id, int units, WeightProfile profile, WeightSlot home, bool animate)
        {
            game = owner;
            ObjectId = id;
            AttachSerial(id);
            Units = units;
            Profile = profile;
            movementRatio = profile.Gain;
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

        bool CanAddSecondHand(IXRSelectInteractor interactor) =>
            holders.Count == 1 && !holders.Contains(interactor) && interactor.interactablesSelected.Count == 0 &&
            Profile && Profile.twoHandMultiplier > 1f && TrackedHand(interactor) != hands[0] && InReach(interactor);

        public override bool IsHoverableBy(IXRHoverInteractor interactor) =>
            base.IsHoverableBy(interactor) && (Held || (game && game.CanGrab(this) && !docking && InReach(interactor)));

        public override bool IsSelectableBy(IXRSelectInteractor interactor) =>
            base.IsSelectableBy(interactor) && (holders.Contains(interactor) || (game && game.CanGrab(this) && !docking &&
            (Held ? CanAddSecondHand(interactor) : interactor.interactablesSelected.Count == 0 && InReach(interactor))));

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            var interactor = args.interactorObject;
            bool first = holders.Count == 0;
            holders.Add(interactor);
            int i = holders.Count - 1;
            hands[i] = TrackedHand(interactor);
            grips[i] = transform.InverseTransformPoint(hands[i].position);
            visualGrips[i] = VisualGrip(hands[i]);
            if (first)
            {
                driver = hands[0].GetComponent<TrackedPoseDriver>();
                originSpace = game && game.rig && game.rig.origin ? game.rig.origin : null;
                limitedThisGrab = false;
                startObject = transform.position;
                heldAt = Time.unscaledTime;
                countedLift = false;
                strainBudget = 2.5f;
                observedTrackedControl = driver && driver.trackingStateInput.action?.activeControl != null;
                GrabCount++;
                countedObjectLift = false;
                loose = false;
                body.isKinematic = true;
                ClearSlot();
                Play(Profile.grabAudioClip ? Profile.grabAudioClip : grabClip, 1f, 1f);
                MuseumHaptics.Weight(hands[0], Profile.hapticAmplitude * 0.6f, Profile.hapticDuration * 0.6f);
            }
            else
            {
                UsedTwoHands = true;
                MuseumHaptics.Weight(hands[i], Profile.hapticAmplitude * 0.4f, Profile.hapticDuration * 0.5f);
            }
            Rebase();
            base.OnSelectEntered(args);
            game.Refresh();
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            int i = holders.IndexOf(args.interactorObject);
            if (i >= 0)
            {
                var leaving = hands[i];
                game?.RestoreVisual(leaving);
                holders.RemoveAt(i);
                if (i == 0) { hands[0] = hands[1]; grips[0] = grips[1]; visualGrips[0] = visualGrips[1]; }
                hands[1] = null;
                if (holders.Count > 0)
                {
                    driver = hands[0].GetComponent<TrackedPoseDriver>();
                    Rebase();   // the remaining hand carries on from where the object is now
                }
                else
                {
                    HeldSeconds += Time.unscaledTime - heldAt;
                    lastHandReleased = leaving;
                    hands[0] = null;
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
                    }
                }
                if (game && !game.Cleaning) game.Refresh();
            }
            base.OnSelectExited(args);
        }

        /// <summary>New reference point whenever the set of holding hands changes — the object never jumps.</summary>
        void Rebase()
        {
            refHand = HandRef();
            pLocal = refObject = ToLocal(transform.position);
            vLocal = Vector3.zero;
            rotLocal = ToLocalRot(transform.rotation);
            gripRotation = Quaternion.Inverse(hands[0].rotation) * transform.rotation;
            for (int i = 0; i < holders.Count; i++) { grips[i] = transform.InverseTransformPoint(hands[i].position); visualGrips[i] = VisualGrip(hands[i]); }
            lastHand = refHand;
            // already off its support → the lift resistance has been overcome for this carry
            var extent = Extents(transform.rotation);
            liftConsumed = game && transform.position.y - extent.y > game.SupportHeight(transform.position, extent) + 0.01f;
            wasFree = liftConsumed;
        }

        Vector3 HandRef()
        {
            var a = HandLocal(hands[0]);
            return holders.Count > 1 && hands[1] ? (a + HandLocal(hands[1])) * 0.5f : a;
        }

        public override void ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase phase)
        {
            base.ProcessInteractable(phase);
            if (!game || (phase != XRInteractionUpdateOrder.UpdatePhase.Late &&
                          phase != XRInteractionUpdateOrder.UpdatePhase.OnBeforeRender)) return;

            if (Held)
            {
                if (!hands[0]) return;
                var trackingAction = driver ? driver.trackingStateInput.action : null;
                bool hasTrackingControl = trackingAction?.activeControl != null;
                observedTrackedControl |= hasTrackingControl;
                bool tracked = !observedTrackedControl || (hasTrackingControl &&
                    (trackingAction.ReadValue<int>() & (int)InputTrackingState.Position) != 0);
                var handNow = HandRef();
                var delta = handNow - refHand;   // origin-local: stick walking/turning is never counted as arm movement
                if (!tracked || delta.sqrMagnitude > maxTravel * maxTravel)
                {
                    if (!tracked) TrackingValid = false;
                    if (phase == XRInteractionUpdateOrder.UpdatePhase.Late) interactionManager.SelectCancel(holders[0], this);
                    return;
                }
                if (phase == XRInteractionUpdateOrder.UpdatePhase.Late) Step(delta, Time.deltaTime);
                Apply();
                return;
            }

            if (phase != XRInteractionUpdateOrder.UpdatePhase.Late) return;
            if (docking)
            {
                var target = DockPosition(Slot);
                float speed = dockSpeed * (Profile ? Mathf.Lerp(0.45f, 1f, Profile.Gain) : 1f);
                transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.unscaledDeltaTime);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Slot.transform.rotation, 720f * Time.unscaledDeltaTime);
                if ((transform.position - target).sqrMagnitude < 0.000001f &&
                    Quaternion.Angle(transform.rotation, Slot.transform.rotation) < 0.1f)
                {
                    transform.SetPositionAndRotation(target, Slot.transform.rotation);
                    docking = false;
                    Impact(1f);
                    game.OnSettled(this);
                }
            }
            else if (Settled)
            {
                var target = DockPosition(Slot);   // follow a pressed platform / trembling bench
                if ((transform.position - target).sqrMagnitude > 1e-8f) transform.position = target;
            }
            else if (loose)
            {
                if (game.TryDock(this, false)) return;
                if (Time.unscaledTime - releasedAt > recoverAfter || transform.position.y < -0.15f)
                    game.Recover(this);
            }
        }

        // ───────────── weight dynamics ─────────────

        void Step(Vector3 delta, float dt)
        {
            if (dt <= 0f) return;   // paused (safety menu)
            var P = Profile;
            float m = TwoHanded ? P.twoHandMultiplier : 1f;
            float gain = Mathf.Min(1f, P.Gain * m);
            float lift = liftConsumed ? 0f : P.Lift / m;
            float speed = Mathf.Min(6f, P.Speed * m);
            float inertia = P.Inertia / m;
            bool drag = DragMode;

            // lift resistance: the object stays on its support until the real hand has risen `lift`
            float effY = delta.y > lift ? delta.y - lift : Mathf.Min(delta.y, 0f);
            float strain = lift > 0f && delta.y > 0.01f && delta.y < lift ? delta.y / lift : 0f;
            if (drag) { strain = Mathf.Clamp01(delta.y / Mathf.Max(0.05f, P.liftResistanceDistance)); effY = Mathf.Min(effY, 0f); }
            float gH = drag ? gain * (1f - P.dragResistance) : gain;
            var goal = refObject + new Vector3(delta.x * gH, effY * gain, delta.z * gH);

            var before = pLocal;
            bool direct = gain >= 0.99f && lift <= 0f && speed >= 3.9f && inertia <= 0f;
            if (direct) pLocal = goal;
            else
            {
                float rate = Mathf.Lerp(6f, 40f, gain);
                var desired = Vector3.ClampMagnitude((goal - pLocal) * rate, speed);
                var dv = desired - vLocal;
                bool braking = Vector3.Dot(desired, vLocal) < vLocal.sqrMagnitude;
                float limit = braking ? P.deceleration * m : P.acceleration * m;
                if (vLocal.sqrMagnitude > 0.0004f && Vector3.Dot(desired, vLocal) < 0f) limit *= 1f - inertia;   // direction change resistance
                vLocal += Vector3.ClampMagnitude(dv, limit * dt);
                vLocal = Vector3.ClampMagnitude(vLocal, speed);
                pLocal += vLocal * dt;
            }

            // rotation follows the primary hand, slower for heavy products
            var desiredRot = ToLocalRot(hands[0].rotation * gripRotation);
            rotLocal = Quaternion.Slerp(rotLocal, desiredRot, 1f - Mathf.Exp(-P.rotationFollow * m * dt));

            // world constraints: rest on supports, stay within the safe hand offset
            var rot = ToWorldRot(rotLocal);
            var world = ToWorld(pLocal);
            var extent = Extents(rot);
            float support = game.SupportHeight(world, extent) + extent.y;
            if (drag) world.y = support; else world.y = Mathf.Max(world.y, support);
            var natural = Natural(rot);
            var off = world - natural;
            if (drag) off.y = 0f;
            float max = TwoHanded ? P.maxHandOffset / Mathf.Sqrt(m) : P.maxHandOffset;   // two hands: carried closer to the hands
            if (off.magnitude > max)
            {
                if (!limitedThisGrab) { limitedThisGrab = true; GainLimitHits++; }
                var clamped = natural + Vector3.ClampMagnitude(off, max);
                world = drag ? new Vector3(clamped.x, world.y, clamped.z) : new Vector3(clamped.x, Mathf.Max(clamped.y, support), clamped.z);
            }
            pLocal = ToLocal(world);
            vLocal = Vector3.ClampMagnitude((pLocal - before) / dt, speed * 1.2f);

            // safe release: lifting far above an object that cannot be lifted with one hand lets go (it stays on the bench)
            if (drag && (natural - world).magnitude > max + 0.02f) { SlipOut(); return; }

            // feedback — short, limited pulses only
            bool free = !drag && world.y - extent.y > support - extent.y + 0.01f;
            if (strain > 0f && strainBudget > 0f && Time.unscaledTime >= nextStrain)
            {
                nextStrain = Time.unscaledTime + 0.1f; strainBudget -= 0.1f;
                foreach (var h in hands) if (h) MuseumHaptics.Weight(h, P.hapticAmplitude * (0.25f + 0.6f * strain), 0.03f);
            }
            if (free && !wasFree && P.Lift > 0f)
            {
                foreach (var h in hands) if (h) MuseumHaptics.Weight(h, P.hapticAmplitude, P.hapticDuration);
                Play(P.grabAudioClip ? P.grabAudioClip : grabClip, P.impactPitch, 0.5f);
            }
            wasFree = free;
            // 들고 움직이는 동안 무게에 비례한 아주 약한 진동 (무거울수록 묵직하게, 가벼운 상품은 사실상 없음)
            if (free && P.hapticAmplitude >= 0.2f && vLocal.magnitude > 0.08f && Time.unscaledTime >= nextCarry)
            {
                nextCarry = Time.unscaledTime + 0.18f;
                foreach (var h in hands) if (h) MuseumHaptics.Weight(h, P.hapticAmplitude * 0.22f * Mathf.Clamp01(vLocal.magnitude / 0.5f + 0.4f), 0.03f);
            }
            if (drag && vLocal.magnitude > 0.05f && Time.unscaledTime >= nextDrag)
            {
                nextDrag = Time.unscaledTime + 0.15f;
                MuseumHaptics.Weight(hands[0], P.hapticAmplitude * 0.35f, 0.025f);
            }
            if (!direct && strain > 0f) pLocal += Vector3.up * (Mathf.Sin(Time.time * 47f) * 0.0012f * strain * (1f - gain));   // tiny strain tremble (no flashing)

            // records
            HandPath += (delta + refHand - lastHand).magnitude; lastHand = delta + refHand;
            float moved = (pLocal - before).magnitude; ObjectPath += moved;
            if (drag) DragDistance += moved;
            if (TwoHanded) TwoHandSeconds += dt;
            float objLift = world.y - startObject.y;
            if (LiftSeconds < 0f && objLift >= 0.02f) LiftSeconds = Time.unscaledTime - heldAt;
            PeakHandLift = Mathf.Max(PeakHandLift, delta.y);
            PeakObjectLift = Mathf.Max(PeakObjectLift, objLift);
            PeakGap = Mathf.Max(PeakGap, (world - natural).magnitude);
            if (!countedLift && delta.y >= minimumLift) { LiftCount++; countedLift = true; }
            if (!countedObjectLift && free && objLift >= 0.02f)
            {
                ValidLiftCount++;
                countedObjectLift = true;
                if (ValidLiftCount == 2 && game) game.OnRepeatedLift();
            }
            if (!Inspected && delta.y >= inspectLift && Time.unscaledTime - heldAt >= inspectHold)
            {
                Inspected = true;
                game.OnInspected(this);
            }
        }

        /// <summary>Too heavy for one hand: the product slips out and stays on the bench (thud + one pulse), never stretching the virtual hand further.</summary>
        void SlipOut()
        {
            var h = hands[0];
            interactionManager.SelectExit(holders[0], this);
            if (h) MuseumHaptics.Weight(h, Profile.hapticAmplitude, Profile.hapticDuration);
            Play(Profile.impactAudioClip ? Profile.impactAudioClip : placeClip, Profile.impactPitch, Profile.impactVolume * 0.6f);
            SlipCount++;
        }

        /// <summary>Pose → transform, then pin the virtual hand models to their grip points.</summary>
        void Apply()
        {
            transform.SetPositionAndRotation(ToWorld(pLocal), ToWorldRot(rotLocal));
            for (int i = 0; i < holders.Count; i++)
            {
                if (!hands[i]) continue;
                var offset = transform.TransformPoint(grips[i]) - hands[i].position;
                if (i > 0 && offset.magnitude > Profile.maxHandOffset * 1.6f + 0.05f) { interactionManager.SelectExit(holders[i], this); return; }   // hands pulled apart
                game.AlignVisual(hands[i], transform.TransformPoint(visualGrips[i]) - hands[i].position);   // 무게 지연(grip) + 표면 위치
            }
        }

        /// <summary>잡은 순간 손바닥이 상품 안(또는 표면에 너무 가까이)이면 가장 가까운 면 바깥으로 옮긴 지점. 물체의 움직임(무게 표현)은 바꾸지 않는다.</summary>
        Vector3 VisualGrip(Transform hand)
        {
            var push = HandGrabFit.Separation(colliders, hand.position, palmRadius);   // 물체를 옮길 양 → 손은 반대로
            return transform.InverseTransformPoint(hand.position - push);
        }

        Vector3 Natural(Quaternion rot)
        {
            var sum = Vector3.zero; int n = 0;
            for (int i = 0; i < holders.Count; i++) if (hands[i]) { sum += hands[i].position - rot * grips[i]; n++; }
            return n > 0 ? sum / n : transform.position;
        }

        void Impact(float strength)
        {
            var P = Profile;
            if (!P) { Play(placeClip, 1f, 1f); return; }
            Play(P.impactAudioClip ? P.impactAudioClip : placeClip, P.impactPitch, Mathf.Clamp01(P.impactVolume * strength));
            if (lastHandReleased && Time.unscaledTime - releasedAt < 0.8f) MuseumHaptics.Weight(lastHandReleased, P.hapticAmplitude * strength, P.hapticDuration);
            game.OnImpact(this, strength);
        }

        void OnCollisionEnter(Collision c)
        {
            if (!loose || Held) return;
            float v = c.relativeVelocity.magnitude;
            if (v > 0.35f) Impact(Mathf.Clamp01(v / 2f));
        }

        Vector3 ToLocal(Vector3 w) => originSpace ? originSpace.InverseTransformPoint(w) : w;
        Vector3 ToWorld(Vector3 l) => originSpace ? originSpace.TransformPoint(l) : l;
        Quaternion ToLocalRot(Quaternion w) => originSpace ? Quaternion.Inverse(originSpace.rotation) * w : w;
        Quaternion ToWorldRot(Quaternion l) => originSpace ? originSpace.rotation * l : l;

        Vector3 HandLocal(Transform h) => originSpace ? originSpace.InverseTransformPoint(h.position) : h.position;

        internal float Bottom => transform.position.y - Extents(transform.rotation).y;

        public void Dock(WeightSlot socket, bool animate)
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

        public void Cancel()
        {
            if (!interactionManager) return;
            for (int i = holders.Count - 1; i >= 0; i--) interactionManager.SelectCancel(holders[i], this);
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

        void Play(AudioClip clip, float pitch, float volume)
        {
            if (!feedback || !clip) return;
            feedback.pitch = pitch;
            feedback.PlayOneShot(clip, volume);
        }
    }
}
