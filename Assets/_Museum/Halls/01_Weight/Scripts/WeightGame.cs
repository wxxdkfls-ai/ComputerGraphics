using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MuseumOfLies.Weight
{
    /// <summary>
    /// 01. 무게를 팝니다 — SENSATION DEPARTMENT (기획서 01). 팀원 프로토타입(WeightCube의 이동 비율·슬롯 도킹)을 유지하고
    /// 진행을 기획서 단계로 재구성: 직원 등록 → 튜토리얼 → 기본 감별 → 일반 주문 001·002 → 특수 상품 003 → 최종 정렬 004
    /// → 경험 확인 2문항 → 업무 기록표 발급 → 관람 완료.
    /// 핵심 원리: 상품마다 실제 손의 수직 이동을 따라오는 비율(movementRatio)만 다르다. 실제 추적·XR Origin은 바꾸지 않는다.
    /// 무게 수치·정답은 보여 주지 않으며, 주관적 판단을 성공/실패로 판정하지 않는다 (업무 조건만 확인).
    /// </summary>
    public sealed class WeightGame : MonoBehaviour
    {
        public enum State { Entering, Introduction, Tutorial, WaitingForInbound, Arriving, Inspecting, ReadyToShip, Shipping, OrderCompleted, ShiftCompleted, ExperienceReview, RecordIssued, ReturningToHall, Exited }

        [Header("Orders (Tutorial, Basic, Standard ×2, Special, Final)")]
        public WeightOrderData[] orders;
        [Tooltip("GAME MODE(false, 위치 무작위): 시각·청각·햅틱·관성·환경 반응을 모두 적용. RESEARCH MODE(true, 위치 역균형): 시각·청각·햅틱·관성·환경 반응을 모두 적용. RESEARCH MODE(true): 기준 프로필의 단서를 모두 동일하게 두고 한 변수만 바꾼다")]
        public bool researchMode;
        public WeightProfile researchBaseline;
        public WeightResearchVariable researchVariable = WeightResearchVariable.MovementGain;
        [Header("Environment reaction")]
        [Tooltip("작업대 상판·검사대 — 무거운 상품을 내려놓으면 미세하게 흔들린다 (카메라는 움직이지 않음)")]
        public Transform[] benchParts;
        [Min(0)] public int shuffleSeed;
        [Min(0.1f)] public float orderTransition = 1.6f;
        public float exitHoldSeconds = 2f;

        [Header("Stations")]
        public WeightSlot[] homes = new WeightSlot[3];       // A, B, C on the inspection table
        public WeightSlot inspectSlot;                       // tutorial target + basic inspection slot
        public WeightSlot shipSlot;                          // single shipping slot
        public WeightSlot[] rankSlots = new WeightSlot[3];   // LIGHT, MEDIUM, HEAVY
        public Transform inboundOutlet;                      // products leave the inbound machine here
        public Transform shippingBox, boxLid;
        public Vector3 shipTravel = new Vector3(0.75f, 0f, 0f);
        public Collider[] supportSurfaces;
        public Transform stock;

        [Header("Devices")]
        public PhysicalButton inboundButton, inspectButton, shipButton, resetButton;
        public WeightUI ui;
        public InstructionPanel intro;
        public ChoicePanel choice;
        public WeightRecordUnit recordUnit;
        public MuseumProgressBar exitProgress;
        public TMP_FontAsset labelFont;

        [Header("Audio")]
        public AudioSource sfx, pa;
        public AudioClip voWelcome, voTutorial, voBasic, voBasicDone, voOrder, voSpecial, voFinal, voEnd, voCheck;
        public AudioClip arrivalClip, scanClip, shipClip, conveyorClip, completeClip, denyClip;

        [Header("Hand visual follows the held product (render-only controller models)")]
        public bool correctHandVisuals = true;
        public XRRig rig;
        public Transform leftVisual, rightVisual;
        [Min(1f)] public float visualReturnSpeed = 12f;

        public State CurrentState { get; private set; } = State.Entering;
        public bool Cleaning { get; private set; }

        readonly List<WeightCube> products = new();
        Bounds[] supports;
        WeightSessionResult session;
        WeightOrderResult record;
        System.Random random;
        int orderIndex = -1, specialCounter;
        float shiftStarted, orderStarted, inspectStarted, exitHold;
        float activeDecisionSeconds;
        Vector3 leftAtRest, rightAtRest, boxRest;
        Quaternion lidRest;
        bool leftAligned, rightAligned, ready, warnedUninspected;
        string task = "";
        ExperienceLog experience;
        ExperimentLogger logger;
        InputAction exitAction;

        struct ExperienceLog { public string difference, feeling, magnitude, natural, buglike; }

        static readonly string[] DifferenceOptions = { "느꼈다", "조금 느꼈다", "느끼지 못했다" };
        static readonly string[] ScaleOptions = { "1", "2", "3", "4", "5" };
        static readonly string[] BugOptions = { "그렇다", "조금 그렇다", "아니다" };
        static readonly string[] FeelingOptions = { "무겁거나 저항감이 느껴졌다", "움직임이 느리거나 어색하게 느껴졌다", "별다른 차이를 느끼지 못했다", "기타 / 응답하지 않음" };

        WeightOrderData Order => orders[orderIndex];
        WeightStage Stage => Order.stage;
        bool Grabbable => CurrentState is State.Tutorial or State.Inspecting or State.ReadyToShip;

        // ───────────────────────── lifecycle ─────────────────────────

        void Awake()
        {
            exitAction = new InputAction("Exit", InputActionType.Button);
            exitAction.AddBinding("<XRController>{LeftHand}/secondaryButton");
            exitAction.AddBinding("<XRController>{RightHand}/secondaryButton");
            exitAction.AddBinding("<Keyboard>/escape");
        }
        void OnEnable() => exitAction.Enable();
        void OnDisable() => exitAction.Disable();

        void Start()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            supports = supportSurfaces.Where(x => x).Select(x => x.bounds).ToArray();
            if (leftVisual) leftAtRest = leftVisual.localPosition;
            if (rightVisual) rightAtRest = rightVisual.localPosition;
            if (shippingBox) boxRest = shippingBox.localPosition;
            if (boxLid) lidRest = boxLid.localRotation;
            benchRest = benchParts == null ? new Vector3[0] : benchParts.Select(b => b ? b.localPosition : Vector3.zero).ToArray();
            if (intro && intro.primaryButton) intro.primaryButton.Button.onClick.AddListener(StartShift);
            inboundButton.Pressed += OnInbound;
            inspectButton.Pressed += OnInspectConfirm;
            shipButton.Pressed += Ship;
            resetButton.Pressed += OnReset;
            if (recordUnit) { recordUnit.Idle(); recordUnit.completeButton.Pressed += FinishVisit; recordUnit.Printed += () => { }; }
            ready = true;
            EnterIntroduction();
        }

        void OnDestroy()
        {
            SaveInterruption();
            try { logger?.Close(); } catch (IOException) { }
            exitAction?.Dispose();
        }

        // ───────────────────────── ZONE A — registration ─────────────────────────

        void EnterIntroduction()
        {
            CurrentState = State.Introduction;
            ClearStock();
            if (intro)
            {
                intro.Show(true);
                intro.SetContent("THE MUSEUM OF LIES · EXHIBITION 01 / WEIGHT",
                    "WEIGHT DISTRIBUTION DEPARTMENT\n무게 유통 부서에 오신 것을 환영합니다",
                    "왜   마지막 전시에 필요한 상품의 무게 정보를 기록합니다.\\n" +
                    "할 일   주문서 확인 → 입고 버튼 → 상품을 들어 무게 비교 → 배송 위치에 놓고 배송 버튼.\\n" +
                    "조작   그립 = 상품 잡기 · 트리거/손 = 버튼 · B/Y 2초 = 중단\\n" +
                    "종료   모든 주문과 마지막 질문을 마치면 기록이 저장됩니다.\\n" +
                    "획득   01 / WEIGHT 전시 모듈",
                    MuseumPalette.Weight, "업무 시작  START SHIFT");
            }
            SetButtons(false, false, false, false);
            task = "업무 시작 버튼을 눌러 주십시오.";
            // Welcome is provided by the shared M.O.L. dialogue system.
            Refresh();
        }

        public void StartShift()
        {
            if (!ready || CurrentState != State.Introduction) return;
            if (intro) intro.Show(false);
            DialogueManager.StopAll();
            random = shuffleSeed == 0 ? new System.Random() : new System.Random(shuffleSeed);
            session = new WeightSessionResult
            {
                participantId = Guid.NewGuid().ToString("N"),
                museumVisitId = MuseumSession.VisitId,
                mode = researchMode ? "Research" : "Visitor",
                totalOrders = orders.Count(o => o.stage != WeightStage.Tutorial),
                hasActiveWorkTime = true
            };
            WeightResults.Publish(session);
            shiftStarted = Time.unscaledTime;
            try { logger ??= new ExperimentLogger("Weight", researchMode ? "Research" : "Visitor"); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning($"Weight CSV unavailable: {e.Message}", this); }
            Write("shift_start", $"{{\"participant\":\"{session.participantId}\",\"mode\":\"{session.mode}\"}}");
            BeginOrder(0);
        }

        // ───────────────────────── orders ─────────────────────────

        void BeginOrder(int index)
        {
            ClearStock();
            orderIndex = index;
            warnedUninspected = false;
            record = new WeightOrderResult { participantId = session.participantId, orderId = Order.orderId, stage = Stage.ToString(), decisionTime = -1f };
            orderStarted = Time.unscaledTime;
            inspectStarted = activeDecisionSeconds = 0f;
            ResetBox();
            if (Stage == WeightStage.Tutorial)
            {
                CurrentState = State.Tutorial;
                SpawnProducts(false);
                task = "연습 상품을 들어 올린 뒤 노란 표시 위치에 놓으세요.";
                Say(voTutorial);
            }
            else
            {
                CurrentState = State.WaitingForInbound;
                task = "파란색 입고 버튼을 눌러 주십시오.";
                Say(Stage == WeightStage.Basic ? voBasic : Stage == WeightStage.Special ? voSpecial : Stage == WeightStage.Final ? voFinal : voOrder);
            }
            Refresh();
        }

        void OnInbound()
        {
            if (CurrentState != State.WaitingForInbound) return;   // no duplicate stock
            SpawnProducts(true);
            CurrentState = State.Arriving;
            task = "상품 입고 중…";
            Play(conveyorClip); Play(arrivalClip);
            Refresh();
        }

        /// <summary>Products leave the inbound outlet and slide to A/B/C. Identical products get their movement ratios shuffled over positions.</summary>
        void SpawnProducts(bool fromOutlet)
        {
            var items = Order.products.ToArray();
            int[] pos = Enumerable.Range(0, items.Length).ToArray();
            if (Order.identical || Order.shuffle)
            {
                if (researchMode && Order.identical)
                {
                    // counterbalance: rotate the assignment by the number of identical orders already run
                    int shift = (specialCounter++) % items.Length;
                    pos = pos.Select(i => (i + shift) % items.Length).ToArray();
                }
                else for (int i = pos.Length - 1; i > 0; i--) { int j = random.Next(i + 1); (pos[i], pos[j]) = (pos[j], pos[i]); }
            }
            string[] letters = { "A", "B", "C" };
            var placement = new string[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                int slot = pos[i];
                var cube = Instantiate(item.prefab, stock);
                cube.transform.position = fromOutlet && inboundOutlet ? inboundOutlet.position + Vector3.up * cube.halfSize.y : homes[slot].transform.position + Vector3.up * (cube.halfSize.y + 0.05f);
                string label = Stage == WeightStage.Tutorial ? "PRACTICE" : letters[slot];
                var profile = ResolveProfile(item);
                cube.Initialize(this, $"{Order.orderId}_{label}", 0, profile, homes[slot], true);
                cube.Label = label;
                AttachLabel(cube, label);
                products.Add(cube);
                placement[slot] = $"{label}:{item.objectId}:{profile.name}:{profile.Gain:0.00}";
            }
            record.initialPlacement = placement.Where(x => x != null).ToArray();
            Write("inbound", JsonUtility.ToJson(record));
        }

        internal void OnSettled(WeightCube cube)
        {
            if (CurrentState == State.Arriving && products.All(x => x.Settled))
            {
                CurrentState = State.Inspecting;
                inspectStarted = Time.unscaledTime;
                task = Stage switch
                {
                    WeightStage.Basic => "두 상품을 직접 들어 보고, 더 무겁게 느껴지는 상품을 감별 슬롯에 놓으세요.",
                    WeightStage.Final => "세 상품을 들어 보고 LIGHT · MEDIUM · HEAVY 순서로 배송 상자에 놓으세요.",
                    _ => "상품을 직접 들어 올려 비교해 주십시오."
                };
            }
            if (record != null && record.decisionTime < 0f && cube.Slot && cube.Slot != cube.Home && CurrentState != State.Arriving)
            {
                record.firstSelectedObject = cube.ObjectId;
                record.decisionTime = Time.unscaledTime - inspectStarted;
            }
            if (cube.Slot && cube.Slot != cube.Home && !AllInspected && !warnedUninspected && Stage != WeightStage.Tutorial)
            {
                warnedUninspected = true;
                Say(voCheck);   // "상품을 직접 확인해 주십시오."
            }
            if (Stage == WeightStage.Basic && cube.Slot == inspectSlot) Play(scanClip);
            UpdateReadiness();
        }

        /// <summary>GAME: the product's own profile. RESEARCH: the baseline with ONE variable taken from it.</summary>
        WeightProfile ResolveProfile(WeightOrderData.Product item)
        {
            var p = item.profile ? item.profile : WeightProfile.FromLegacyRatio(item.movementRatio);
            return researchMode && researchBaseline ? WeightProfile.ResearchVariant(researchBaseline, p, researchVariable) : p;
        }

        /// <summary>Called by a product when it lands (dock or drop). Bench tremble only for products on the inspection bench.</summary>
        internal void OnImpact(WeightCube cube, float strength)
        {
            if (!cube.Profile || cube.Profile.benchImpact <= 0f || benchParts == null || benchParts.Length == 0) return;
            if (cube.Slot && cube.Slot.transform.IsChildOf(shippingBox)) return;   // the shipping platform reacts instead
            benchAmp = Mathf.Max(benchAmp * Mathf.Exp(-benchT * 14f), cube.Profile.benchImpact * strength);
            benchT = 0f;
            Write("impact", $"{{\"product\":\"{cube.ObjectId}\",\"class\":\"{cube.Profile.weightClass}\",\"strength\":{strength:0.00}}}");
        }

        Vector3[] benchRest;
        float benchAmp, benchT, boxSink, boxSinkVel;

        /// <summary>Bench tremble (damped, ≤ 0.5 s) and shipping-platform press (spring toward the summed sink of products in the box).</summary>
        void UpdateEnvironment()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            if (benchAmp > 0f && benchParts != null)
            {
                benchT += dt;
                float y = benchT > 0.5f ? 0f : -benchAmp * Mathf.Exp(-benchT * 14f) * Mathf.Cos(benchT * 55f);
                for (int i = 0; i < benchParts.Length; i++) if (benchParts[i]) benchParts[i].localPosition = benchRest[i] + Vector3.up * y;
                if (benchT > 0.5f) benchAmp = 0f;
            }
            if (!shippingBox || !Grabbable) { boxSink = boxSinkVel = 0f; return; }
            float target = 0f;
            foreach (var slot in rankSlots.Append(shipSlot))
                if (slot && slot.gameObject.activeInHierarchy && slot.Product && slot.Product.Settled && slot.Product.Profile) target += slot.Product.Profile.platformSink;
            target = Mathf.Min(target, 0.04f);
            boxSinkVel += ((target - boxSink) * 420f - boxSinkVel * 16f) * dt;
            boxSink += boxSinkVel * dt;
            shippingBox.localPosition = boxRest + Vector3.down * boxSink;
        }

        internal void OnInspected(WeightCube cube)
        {
            Play(scanClip);
            Write("inspected", $"{{\"product\":\"{cube.ObjectId}\",\"ratio\":{cube.movementRatio:0.00}}}");
            UpdateReadiness();
        }

        bool AllInspected => products.All(p => p.Inspected);

        /// <summary>Objective work conditions only (quantity, slots, required inspection) — never the "right" weight.</summary>
        void UpdateReadiness()
        {
            if (!(CurrentState is State.Tutorial or State.Inspecting or State.ReadyToShip)) { Refresh(); return; }
            bool holds = products.Any(p => p.Held);
            bool ok;
            switch (Stage)
            {
                case WeightStage.Tutorial:
                case WeightStage.Basic:
                    ok = !holds && AllInspected && inspectSlot.Product && inspectSlot.Product.Settled;
                    inspectButton.SetInteractable(ok);
                    task = ok ? "노란색 감별 버튼을 눌러 주십시오." : !AllInspected ? (Stage == WeightStage.Tutorial ? "연습 상품을 손으로 들어 올려 잠시 들고 있어 보세요." : "두 상품을 모두 직접 들어 보세요.") :
                        Stage == WeightStage.Tutorial ? "노란 표시 위치에 내려놓으세요." : "더 무겁게 느껴지는 상품을 감별 슬롯에 놓으세요.";
                    break;
                case WeightStage.Final:
                    ok = !holds && AllInspected && rankSlots.All(s => s.Product && s.Product.Settled);
                    if (ok) CurrentState = State.ReadyToShip; else if (CurrentState == State.ReadyToShip) CurrentState = State.Inspecting;
                    shipButton.SetInteractable(ok);
                    task = ok ? "초록색 배송 버튼을 눌러 주십시오." : !AllInspected ? "세 상품을 모두 직접 들어 비교해 주십시오." : "배송 상자의 세 칸을 모두 채워 주십시오.";
                    break;
                default:
                    ok = !holds && AllInspected && shipSlot.Product && shipSlot.Product.Settled;
                    if (ok) CurrentState = State.ReadyToShip; else if (CurrentState == State.ReadyToShip) CurrentState = State.Inspecting;
                    shipButton.SetInteractable(ok);
                    task = ok ? "초록색 배송 버튼을 눌러 주십시오." : !AllInspected ? "두 상품의 무게를 비교해 주십시오." : "선택한 상품을 배송 상자에 넣어 주십시오.";
                    break;
            }
            Refresh();
        }

        void OnInspectConfirm()
        {
            if (!(Stage is WeightStage.Tutorial or WeightStage.Basic) || !(CurrentState is State.Tutorial or State.Inspecting)) return;
            if (!(AllInspected && inspectSlot.Product && inspectSlot.Product.Settled)) return;
            Play(scanClip);
            if (Stage == WeightStage.Tutorial)
            {
                Write("tutorial_complete", "{}");   // tutorial data is kept out of the session orders
                task = "연습 완료.";
            }
            else
            {
                CompleteOrder(new[] { inspectSlot.Product });
                Say(voBasicDone);
                task = "기본 상품 감별 완료 — EMPLOYEE STATUS: ACTIVE";
            }
            CurrentState = State.OrderCompleted;
            inspectButton.SetInteractable(false);
            Refresh();
            StartCoroutine(Next());
        }

        public void OnRepeatedLift()
        {
            if (Stage != WeightStage.Tutorial && (CurrentState is State.Inspecting or State.ReadyToShip))
                DialogueManager.Play("weight_relift");
        }

        bool _twinAsked, _twinRecorded;
        static readonly string[] TwinOptions = { "다시 확인하겠습니다", "그대로 제출합니다" };

        /// <summary>서사 수정안 02 STEP 3 — 외형이 같은 두 상품(특수 주문)을 고르면 M.O.L.이 묻는다. 판단이 틀렸다고 하지 않는다. 그저 관찰한다.</summary>
        void AskTwin()
        {
            record.firstConfirmedProduct = shipSlot.Product ? shipSlot.Product.ObjectId : null;
            DialogueManager.Play("weight_twin_question");
            choice.Ask("M.O.L. / WEIGHT CHECK", "선택하신 상품이 더 무겁게 느껴지셨습니까?\n최초 선택은 기록되었습니다.", TwinOptions, i =>
            {
                MuseumSession.SetRecord("Weight.twin_recheck", i == 0 ? "다시 확인" : i == 1 ? "그대로 제출" : "응답 없음");
                Write("twin_question", $"{{\"answer\":{i}}}");
                if (i == 0) { task = "상품을 다시 들어 본 뒤 배송 버튼을 눌러 주십시오."; Refresh(); }
                else Ship();
            });
        }

        public void Ship()
        {
            if (CurrentState != State.ReadyToShip) return;
            if (Stage == WeightStage.Special && choice && !_twinAsked) { _twinAsked = true; AskTwin(); return; }
            if (Stage == WeightStage.Special && !_twinRecorded)
            {
                _twinRecorded = true;
                bool changed = !string.IsNullOrEmpty(record.firstConfirmedProduct) &&
                               shipSlot.Product && record.firstConfirmedProduct != shipSlot.Product.ObjectId;
                DialogueManager.Play(changed ? "weight_changed" : "weight_twin_record");
            }
            var chosen = Stage == WeightStage.Final ? rankSlots.Select(s => s.Product).ToArray() : new[] { shipSlot.Product };
            CompleteOrder(chosen);   // record the final selection BEFORE any animation
            CurrentState = State.Shipping;
            shipButton.SetInteractable(false);
            task = "배송 중…";
            Play(shipClip); Play(conveyorClip);
            StartCoroutine(ShipAnimation(chosen));
            Refresh();
        }

        void CompleteOrder(WeightCube[] chosen)
        {
            record.orderCompleted = true;
            record.orderSeconds = Time.unscaledTime - orderStarted;
            record.inspectionSeconds = inspectStarted > 0f ? Time.unscaledTime - inspectStarted : 0f;
            record.selectedProducts = chosen.Select(c => c.ObjectId).ToArray();
            record.selectedGains = chosen.Select(c => c.movementRatio).ToArray();
            record.deliveredObjectIds = record.selectedProducts;
            if (Stage == WeightStage.Final) { record.perceivedOrder = record.selectedProducts; record.perceivedOrderGains = record.selectedGains; record.finalSortOrder = record.selectedProducts; }
            record.resetCount = products.Sum(p => p.ResetCount);
            record.products = Snapshot();
            record.hasActiveDecisionTime = inspectStarted > 0f && record.products.All(p => p.trackingValid);
            record.activeDecisionSeconds = activeDecisionSeconds;
            session.orders.Add(record);
            MuseumSession.SetRecord(WeightResults.ObservationKey, JsonUtility.ToJson(session));
            session.deliveries++;
            session.workingSeconds = Time.unscaledTime - shiftStarted;
            Write("order_completed", JsonUtility.ToJson(record));
        }

        IEnumerator ShipAnimation(WeightCube[] chosen)
        {
            foreach (var c in chosen) if (c) { c.Cancel(); c.transform.SetParent(shippingBox, true); }
            float t = 0f;
            while (t < 0.4f) { t += Time.deltaTime; if (boxLid) boxLid.localRotation = Quaternion.Slerp(lidRest, Quaternion.identity, t / 0.4f); yield return null; }
            t = 0f;
            var from = shippingBox.localPosition;
            while (t < 1.4f) { t += Time.deltaTime; shippingBox.localPosition = Vector3.Lerp(from, boxRest + shipTravel, Mathf.SmoothStep(0f, 1f, t / 1.4f)); yield return null; }
            CurrentState = State.OrderCompleted;
            task = "배송 완료 — SHIPPING COMPLETE";
            Refresh();
            yield return Next();
        }

        IEnumerator Next()
        {
            yield return new WaitForSecondsRealtime(orderTransition);
            if (orderIndex + 1 < orders.Length) { BeginOrder(orderIndex + 1); yield break; }
            EndShift(true);
        }

        void ResetBox()
        {
            if (shippingBox) { foreach (Transform c in shippingBox) if (c.GetComponent<WeightCube>()) Destroy(c.gameObject); shippingBox.localPosition = boxRest; }
            if (boxLid) boxLid.localRotation = lidRest;
        }

        void OnReset()
        {
            // 상품 복구 (red) — puts every free product back at its A/B/C position. Never restarts the order.
            if (!Grabbable) return;
            int moved = 0;
            foreach (var p in products)
                if (!p.Held && p.Slot != p.Home) { if (p.Home.Product && p.Home.Product != p) continue; p.ResetCount++; p.Dock(p.Home, true); moved++; }
            if (moved > 0) { session.resets += moved; Write("product_reset", $"{{\"moved\":{moved}}}"); }
            UpdateReadiness();
        }

        // ───────────────────────── end of shift / record ─────────────────────────

        void EndShift(bool completed)
        {
            ClearStock();
            ResetBox();
            SetButtons(false, false, false, false);
            session.completed = completed;
            session.completionStatus = completed ? "completed" : "exited";
            session.workingSeconds = Time.unscaledTime - shiftStarted;
            CurrentState = completed ? State.ShiftCompleted : State.Exited;
            task = completed ? "금일 배정된 모든 주문이 처리되었습니다." : "업무가 중단되었습니다. 기록을 발급합니다.";
            Refresh();
            if (completed)
            {
                Say(voEnd);
                CurrentState = State.ExperienceReview;
                AskExperience();
            }
            else IssueRecord();
        }

        void AskExperience()
        {
            if (!choice) { IssueRecord(); return; }
            choice.Ask("WEIGHT — 짧은 확인 1/5", "외형이 동일한 상품들 사이에서 무게 차이를 느꼈습니까?", DifferenceOptions, i =>
            {
                experience.difference = i < 0 ? "미응답" : DifferenceOptions[i];
                choice.Ask("WEIGHT — 짧은 확인 2/5", "상품을 들어 올리는 과정에서 어떤 느낌을 받았습니까?", FeelingOptions, j =>
                {
                    experience.feeling = j < 0 ? "미응답" : FeelingOptions[j];
                    choice.Ask("WEIGHT — 짧은 확인 3/5", "외형이 같은 상품들 사이의 무게 차이는 어느 정도로 느껴졌습니까?\n1 거의 같다 — 5 매우 크다", ScaleOptions, k =>
                    {
                        experience.magnitude = k < 0 ? "미응답" : ScaleOptions[k];
                        choice.Ask("WEIGHT — 짧은 확인 4/5", "상품을 잡고 옮기는 조작은 얼마나 자연스러웠습니까?\n1 매우 부자연스럽다 — 5 매우 자연스럽다", ScaleOptions, n =>
                        {
                            experience.natural = n < 0 ? "미응답" : ScaleOptions[n];
                            choice.Ask("WEIGHT — 짧은 확인 5/5", "무거운 상품의 움직임이 입력 지연이나 오류처럼 느껴졌습니까?", BugOptions, b =>
                            {
                                experience.buglike = b < 0 ? "미응답" : BugOptions[b];
                                IssueRecord();
                            });
                        });
                    });
                });
            });
        }

        void IssueRecord()
        {
            CurrentState = State.RecordIssued;
            session.experienceDifference = experience.difference ?? "미응답";
            session.experienceFeeling = experience.feeling ?? "미응답";
            session.experienceMagnitude = experience.magnitude ?? "미응답";
            session.experienceNatural = experience.natural ?? "미응답";
            session.experienceBugLike = experience.buglike ?? "미응답";
            var allProducts = session.orders.Where(o => o.products != null).SelectMany(o => o.products).ToArray();
            session.productsInspected = allProducts.Count(p => p.inspected);
            session.totalLifts = allProducts.Sum(p => p.liftCount);
            Write(session.completed ? "shift_completed" : "shift_interrupted", JsonUtility.ToJson(session));
            WeightResults.Publish(session);
            PublishRecords();
            ExhibitionFlow.Issue("Weight", session.completed);
            task = session.completed ? "감별 기록 저장 · 전시 모듈을 수령하십시오 → 오른쪽 초록 버튼으로 중앙 홀 복귀" : "체험 중단 · 오른쪽 초록 버튼으로 중앙 홀 복귀";
            Refresh();
            if (recordUnit)
            {
                var time = TimeSpan.FromSeconds(session.workingSeconds);
                recordUnit.record.SetHeader(MuseumPalette.Weight, "EXHIBITION 01 / OFFICIAL RECORD", "WEIGHT INSPECTION RECORD", "무게 감별 업무 기록표", "01");
                recordUnit.record.SetRows(
                    new[] { "ORDERS PROCESSED", "PRODUCTS INSPECTED", "LIFTS", "WORKING TIME", "SHIPPING STATUS" },
                    new[] { $"{session.deliveries:00} / {session.totalOrders:00}", $"{session.productsInspected:00}", $"{session.totalLifts:00}", $"{(int)time.TotalMinutes:00}:{time.Seconds:00}", session.completed ? "COMPLETE" : "ENDED" });
                recordUnit.record.SetVisitor(MuseumSession.VisitorId ?? "LOCAL");
                recordUnit.record.SetStamp(session.completed ? "WEIGHT\nVERIFIED" : "STOPPED", session.completed);
                recordUnit.Issue(session.completed);
            }
            else FinishVisit();
        }

        /// <summary>For the Truth Room (기획서 01 §33): per-product ratios and real vs virtual movement, choices, order, responses.</summary>
        void PublishRecords()
        {
            void Rec(string k, object v) => MuseumSession.SetRecord("Weight." + k, v);
            MuseumSession.SetRecord(WeightResults.ObservationKey, JsonUtility.ToJson(session));
            Rec("status", session.completionStatus);
            Rec("orders", $"{session.deliveries}/{session.totalOrders}");
            Rec("lifts", session.totalLifts); Rec("inspected", session.productsInspected); Rec("resets", session.resets);
            Rec("working_seconds", session.workingSeconds.ToString("F1"));
            var special = session.orders.FirstOrDefault(o => o.stage == nameof(WeightStage.Special));
            if (special != null)
            {
                Rec("special_products", string.Join("|", special.products.Select(p => $"{p.label}:{p.profile}:gain{p.movementRatio:0.00}:hand{p.handPath:0.00}m:obj{p.objectPath:0.00}m:lifts{p.liftCount}")));
                Rec("special_selected", $"{special.selectedProducts?[0]}:{special.selectedGains?[0]:0.00}");
            }
            var final = session.orders.FirstOrDefault(o => o.stage == nameof(WeightStage.Final));
            if (final != null && final.perceivedOrder != null)
            {
                Rec("final_products", string.Join("|", final.products.Select(p => $"{p.label}:{p.profile}:gain{p.movementRatio:0.00}:hand{p.handPath:0.00}m:obj{p.objectPath:0.00}m:lifts{p.liftCount}")));
                Rec("final_order_light_to_heavy", string.Join(">", final.perceivedOrder.Select((id, i) => $"{id.Split('_').Last()}({final.perceivedOrderGains[i]:0.00})")));
            }
            Rec("experience_difference", session.experienceDifference);
            Rec("experience_feeling", session.experienceFeeling);
            Rec("experience_magnitude", session.experienceMagnitude);
            Rec("experience_natural", session.experienceNatural);
            Rec("experience_buglike", session.experienceBugLike);
            Rec("mode", researchMode ? $"research:{researchVariable}" : "game");
            var all = session.orders.Where(o => o.products != null).SelectMany(o => o.products).ToArray();
            var twoHand = all.Where(p => p.twoHanded).Select(p => $"{p.objectId}({p.profile})").ToArray();
            Rec("two_hand_products", twoHand.Length > 0 ? string.Join("|", twoHand) : "없음");
            Rec("gain_limit_hits", session.orders.Where(o => o.products != null).SelectMany(o => o.products).Sum(p => p.gainLimitHits));
        }

        void FinishVisit()
        {
            if (CurrentState == State.ReturningToHall) return;
            CurrentState = State.ReturningToHall;
            if (session != null && session.completed) MuseumSession.CompleteExhibition("Weight");
            Write("visit_complete", "{}");
            try { logger?.Close(); } catch (IOException) { }
            logger = null;
            if (SceneTransition.CanLoad("CentralHall")) SceneTransition.Load("CentralHall");
        }

        // ───────────────────────── interaction API used by WeightCube ─────────────────────────

        internal bool CanGrab(WeightCube cube) => !Cleaning && Grabbable;

        internal bool TryDock(WeightCube cube, bool released)
        {
            if (Cleaning || !Grabbable) return false;
            var allowed = new List<WeightSlot> { cube.Home };
            if (Stage is WeightStage.Tutorial or WeightStage.Basic) allowed.Add(inspectSlot);
            else if (Stage == WeightStage.Final) allowed.AddRange(rankSlots);
            else allowed.Add(shipSlot);
            WeightSlot nearest = null; float best = float.PositiveInfinity;
            foreach (var slot in allowed)
            {
                if (!slot || !slot.CanReceive(cube.transform.position, cube.Bottom)) continue;
                if (!released && Mathf.Abs(cube.Bottom - slot.transform.position.y) > 0.055f) continue;
                float d = (slot.transform.position - cube.transform.position).sqrMagnitude;
                if (d < best) { best = d; nearest = slot; }
            }
            if (!nearest) return false;
            cube.Dock(nearest, true);
            return true;
        }

        internal void Recover(WeightCube cube)
        {
            if (cube.Home && !cube.Home.Product) { cube.ResetCount++; cube.Dock(cube.Home, true); }
        }

        internal float SupportHeight(Vector3 center, Vector3 extent)
        {
            float height = 0f;
            foreach (var b in supports)
                if (center.x + extent.x > b.min.x && center.x - extent.x < b.max.x && center.z + extent.z > b.min.z && center.z - extent.z < b.max.z)
                    height = Mathf.Max(height, b.max.y);
            return height;
        }

        internal void AlignVisual(Transform hand, Vector3 offset)
        {
            if (!correctHandVisuals || !hand || !rig) return;
            if (hand == rig.leftHand && leftVisual) { leftVisual.localPosition = leftAtRest + leftVisual.parent.InverseTransformVector(offset); leftAligned = true; }
            else if (hand == rig.rightHand && rightVisual) { rightVisual.localPosition = rightAtRest + rightVisual.parent.InverseTransformVector(offset); rightAligned = true; }
        }

        internal void RestoreVisual(Transform hand)
        {
            if (!rig) return;
            if (hand == rig.leftHand) leftAligned = false;
            if (hand == rig.rightHand) rightAligned = false;
        }

        // legacy entry points kept so the teammate's WeightDisplay still compiles
        public void VerifyScale() => OnInspectConfirm();
        public void VerifySort() => OnInspectConfirm();
        public void Pack() { }
        public void Exit() => EndShift(false);

        // ───────────────────────── update / UI ─────────────────────────

        void Update()
        {
            if (!ready) return;
            UpdateEnvironment();
            if (session != null && Application.isFocused && Time.timeScale > 0f &&
                Time.unscaledDeltaTime <= 0.1f && exitHold == 0f && !exitAction.IsPressed())
            {
                if (CurrentState is State.Tutorial or State.WaitingForInbound or State.Arriving or
                    State.Inspecting or State.ReadyToShip or State.Shipping or State.OrderCompleted)
                    session.activeWorkSeconds += Time.unscaledDeltaTime;
                if (CurrentState is (State.Inspecting or State.ReadyToShip) && products.All(p => p.TrackingValid))
                    activeDecisionSeconds += Time.unscaledDeltaTime;
            }
            if (leftVisual && (!leftAligned || !correctHandVisuals))
                leftVisual.localPosition = Vector3.Lerp(leftVisual.localPosition, leftAtRest, visualReturnSpeed * Time.unscaledDeltaTime);
            if (rightVisual && (!rightAligned || !correctHandVisuals))
                rightVisual.localPosition = Vector3.Lerp(rightVisual.localPosition, rightAtRest, visualReturnSpeed * Time.unscaledDeltaTime);

            bool canExit = CurrentState is State.Tutorial or State.WaitingForInbound or State.Arriving or State.Inspecting or State.ReadyToShip;
            exitHold = canExit && exitAction.IsPressed() ? exitHold + Time.deltaTime : 0f;
            if (exitProgress) exitProgress.SetValue(exitHold / exitHoldSeconds);
            if (exitHold > 0f) MuseumHaptics.Progress(exitHold / exitHoldSeconds);
            if (exitHold >= exitHoldSeconds) { exitHold = 0f; SaveInterruption(); EndShift(false); }

            if (CurrentState is State.Inspecting or State.ReadyToShip or State.Tutorial) UpdateReadinessThrottled();
        }

        float nextReadiness;
        void UpdateReadinessThrottled() { if (Time.unscaledTime < nextReadiness) return; nextReadiness = Time.unscaledTime + 0.25f; UpdateReadiness(); }

        void SetButtons(bool inbound, bool inspect, bool ship, bool reset)
        {
            inboundButton.SetInteractable(inbound); inspectButton.SetInteractable(inspect); shipButton.SetInteractable(ship); resetButton.SetInteractable(reset);
        }

        internal void Refresh()
        {
            if (!ready || !ui) return;
            bool inOrder = orderIndex >= 0 && orderIndex < orders.Length && CurrentState is not (State.Introduction or State.ShiftCompleted or State.ExperienceReview or State.RecordIssued or State.ReturningToHall or State.Exited);
            int processed = session?.deliveries ?? 0;
            ui.shiftStatus.text = CurrentState switch
            {
                State.Introduction or State.Entering => "SHIFT STATUS: STANDBY",
                State.ShiftCompleted or State.ExperienceReview or State.RecordIssued or State.ReturningToHall => "SHIFT STATUS: CLOSED",
                State.Exited => "SHIFT STATUS: ENDED",
                _ => "SHIFT STATUS: OPEN"
            };
            ui.currentOrder.text = inOrder ? (Stage == WeightStage.Tutorial ? "CURRENT ORDER: TRAINING" : $"CURRENT ORDER: {Order.orderId}") : "CURRENT ORDER: —";
            ui.processed.text = $"ORDERS PROCESSED: {processed:00}";
            ui.task.text = task;

            if (inOrder)
            {
                ui.orderNo.text = Stage == WeightStage.Tutorial ? "TRAINING" : $"ORDER NO. {Order.orderId}";
                ui.orderTitle.text = Order.title;
                ui.request.text = $"고객 요청\n“{Order.request}”";
                ui.quantity.text = $"입고 상품 {Order.products.Length:00}  ·  배송 수량 {Order.shipCount:00}";
                ui.inspection.text = products.Count == 0 ? "PRODUCTS — WAITING FOR INBOUND" :
                    string.Join("\n", products.OrderBy(p => p.Label).Select(p => $"PRODUCT {p.Label} — {(p.Inspected ? "CHECKED ✓" : "PENDING")}"));
                ui.delivery.text = CurrentState switch
                {
                    State.WaitingForInbound => "ORDER RECEIVED",
                    State.Arriving => "INBOUND IN PROGRESS",
                    State.ReadyToShip => "READY TO SHIP",
                    State.Shipping => "SHIPPING…",
                    State.OrderCompleted => Stage is WeightStage.Tutorial or WeightStage.Basic ? "INSPECTION COMPLETE" : "SHIPPING COMPLETE",
                    _ => "INSPECTION IN PROGRESS"
                };
            }
            else
            {
                ui.orderNo.text = "ORDER TERMINAL"; ui.orderTitle.text = "WEIGHT / UNIT 03";
                ui.request.text = CurrentState == State.Introduction ? "업무 시작 후 주문이 표시됩니다." : "금일 업무가 종료되었습니다.";
                ui.quantity.text = ""; ui.inspection.text = ""; ui.delivery.text = "";
            }

            bool inboundReady = CurrentState == State.WaitingForInbound;
            inboundButton.SetInteractable(inboundReady);
            resetButton.SetInteractable(Grabbable && products.Count > 0);
            ui.inboundDisplay.text = inboundReady ? "INBOUND\nREADY" : CurrentState == State.Arriving ? "INBOUND\nARRIVING" : "INBOUND\nSTANDBY";
            ui.Lamp(ui.inboundLamp, inboundReady || CurrentState == State.Arriving);
            bool shipReady = CurrentState == State.ReadyToShip;
            ui.shipDisplay.text = shipReady ? "SHIP\nREADY" : CurrentState == State.Shipping ? "SHIP\nSHIPPING" : CurrentState == State.OrderCompleted ? "SHIP\nCOMPLETE" : "SHIP\nWAITING";
            ui.Lamp(ui.shipLamp, shipReady || CurrentState == State.Shipping);

            string[] letters = { "A", "B", "C" };
            for (int i = 0; i < 3; i++)
            {
                var p = products.FirstOrDefault(x => x.Home == homes[i]);
                bool show = inOrder && p != null && Stage != WeightStage.Tutorial;
                ui.homeLabels[i].text = show ? (p.Inspected ? $"{letters[i]} ✓" : letters[i]) : "";
            }
            bool final = inOrder && Stage == WeightStage.Final;
            foreach (var g in ui.rankLabels) if (g) g.SetActive(final);
            foreach (var s in rankSlots) if (s) s.gameObject.SetActive(final);
            bool inspectStage = inOrder && Stage is WeightStage.Tutorial or WeightStage.Basic;
            if (ui.inspectSlotMarker) ui.inspectSlotMarker.SetActive(inspectStage);
            if (ui.inspectSlotLabel) ui.inspectSlotLabel.text = inspectStage ? (Stage == WeightStage.Tutorial ? "PRACTICE SPOT" : "INSPECTION SLOT") : "";
            if (ui.shipSingleMarker) ui.shipSingleMarker.SetActive(inOrder && !final && !inspectStage);
            if (shipSlot) shipSlot.gameObject.SetActive(inOrder && !final && !inspectStage);
        }

        // ───────────────────────── helpers ─────────────────────────

        void AttachLabel(WeightCube cube, string text)
        {
            if (!labelFont) return;
            float s = cube.halfSize.y;
            foreach (var (pos, rot) in new[] { (new Vector3(0, s + 0.001f, 0), Quaternion.Euler(90, 0, 0)), (new Vector3(0, 0, -s - 0.001f), Quaternion.identity) })
            {
                var go = new GameObject("Label", typeof(RectTransform), typeof(Canvas));
                go.transform.SetParent(cube.transform, false);
                go.transform.localPosition = pos; go.transform.localRotation = rot;
                go.transform.localScale = Vector3.one * 0.001f;
                go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)go.transform).sizeDelta = new Vector2(s * 1600f, s * 900f);
                var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                t.transform.SetParent(go.transform, false);
                var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                t.font = labelFont; t.fontSize = text.Length > 2 ? s * 330f : s * 700f; t.alignment = TextAlignmentOptions.Center;
                t.color = MuseumPalette.Charcoal; t.text = text; t.raycastTarget = false;
            }
        }

        void ClearStock()
        {
            Cleaning = true;
            foreach (var cube in products) if (cube) { cube.Cancel(); cube.ClearSlot(); Destroy(cube.gameObject); }
            products.Clear();
            leftAligned = rightAligned = false;
            if (leftVisual) leftVisual.localPosition = leftAtRest;
            if (rightVisual) rightVisual.localPosition = rightAtRest;
            Cleaning = false;
        }

        void SaveInterruption()
        {
            if (session == null || record == null || record.orderCompleted || record.interrupted || CurrentState is State.Introduction or State.RecordIssued or State.ReturningToHall) return;
            record.interrupted = true;
            record.orderSeconds = Time.unscaledTime - orderStarted;
            record.products = Snapshot();
            if (Stage != WeightStage.Tutorial) session.orders.Add(record);
            session.workingSeconds = Time.unscaledTime - shiftStarted;
            MuseumSession.SetRecord(WeightResults.ObservationKey, JsonUtility.ToJson(session));
            Write("order_interrupted", JsonUtility.ToJson(record));
        }

        WeightProductResult[] Snapshot() => products.Select(x => new WeightProductResult
        {
            objectId = x.ObjectId, label = x.Label, objectCondition = x.productType,
            condition = $"{x.productType}@{(x.Profile ? x.Profile.name : "")}:{x.movementRatio:0.00}",
            movementRatio = x.movementRatio, spawnPosition = x.SpawnPosition,
            hasObservationSettings = x.Profile && x.PhysicsBody,
            mass = x.PhysicsBody ? x.PhysicsBody.mass : 0f,
            useGravity = x.PhysicsBody && x.PhysicsBody.useGravity,
            kinematic = x.PhysicsBody && x.PhysicsBody.isKinematic,
            sceneGravity = Physics.gravity,
            liftResistance = x.Profile ? x.Profile.Lift : 0f,
            followSpeed = x.Profile ? Mathf.Min(x.Profile.Speed, 6f) : 0f,
            inertia = x.Profile ? x.Profile.Inertia : 0f,
            hapticAmplitude = x.Profile ? x.Profile.hapticAmplitude : 0f,
            impactPitch = x.Profile ? x.Profile.impactPitch : 0f,
            validLiftCount = x.ValidLiftCount,
            grabCount = x.GrabCount, liftCount = x.LiftCount, inspected = x.Inspected,
            rawHandDisplacement = x.PeakHandLift, objectDisplacement = x.PeakObjectLift,
            maxHandGap = x.PeakGap, heldSeconds = x.HeldSeconds, trackingValid = x.TrackingValid,
            gainLimitHits = x.GainLimitHits, resetCount = x.ResetCount,
            profile = x.Profile ? x.Profile.name : "", weightClass = x.Profile ? x.Profile.weightClass.ToString() : "",
            handPath = x.HandPath, objectPath = x.ObjectPath, liftSeconds = x.LiftSeconds,
            twoHanded = x.UsedTwoHands, twoHandSeconds = x.TwoHandSeconds, dragDistance = x.DragDistance
        }).ToArray();

        void Say(AudioClip c) => DialogueManager.PlayLabGuide(pa, c);
        void Play(AudioClip c) { if (sfx && c) sfx.PlayOneShot(c); }

        void Write(string evt, string data)
        {
            try { logger?.Log(Mathf.Max(0, orderIndex), Time.unscaledTime - orderStarted, evt, data); }
            catch (IOException e) { Debug.LogWarning($"Weight CSV write failed: {e.Message}", this); }
        }
    }
}
