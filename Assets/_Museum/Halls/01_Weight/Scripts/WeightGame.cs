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
    /// 01. 무게를 팝니다 — 3라운드 감별·포장 업무 (2026-12 수정).
    /// 연구 질문: "알고 있는 것과 직접 느끼는 것이 다를 때, 인간은 무엇을 믿는가?"
    /// INSPECTOR 버튼 → 상품 즉시 등장 → 들어 보기 전 최초 판단(잡기 잠김) → 잡기 활성화 → 직접 비교
    /// → 가장 무겁다고 판단한 상품을 포장 상자에 넣고 손을 놓으면 최종 판단 → 포장 효과 → 다음 라운드 자동 등장
    /// → 3라운드 후 판단 기준 질문 → 전시 모듈.
    /// 무게 체감은 기존 WeightCube + WeightProfile(이동 비율·들기 저항·속도·관성·햅틱·소리)을 그대로 쓴다. 시각 재질과 무게 설정은 독립.
    /// 정답/오답은 표시하지 않으며 어떤 상품을 골라도 정상 처리한다.
    /// </summary>
    public sealed class WeightGame : MonoBehaviour
    {
        public enum State { Entering, Introduction, Predicting, Comparing, Packing, ShiftCompleted, ExperienceReview, RecordIssued, ReturningToHall, Exited }

        [Header("Rounds (ROUND 01 크기 · ROUND 02 재질 · ROUND 03 복합)")]
        public WeightOrderData[] orders;
        [Tooltip("GAME(false): 상품 프로필의 모든 단서 적용. RESEARCH(true): 기준 프로필에서 한 변수만 상품 값으로 바꾼다")]
        public bool researchMode;
        public WeightProfile researchBaseline;
        public WeightResearchVariable researchVariable = WeightResearchVariable.MovementGain;
        [Header("Environment reaction")]
        [Tooltip("작업대 상판 — 무거운 상품을 내려놓으면 미세하게 흔들린다 (카메라는 움직이지 않음)")]
        public Transform[] benchParts;
        [Tooltip("라운드마다 상품 위치(A·B·C)를 섞는다")]
        public bool shufflePositions = true;
        [Min(0)] public int shuffleSeed;
        [Header("Timing")]
        [Tooltip("포장 상자 뚜껑이 닫히는 시간 (s)")]
        [Min(0.1f)] public float packCloseSeconds = 0.35f;
        [Tooltip("포장 상자가 배송 장치로 들어가는 시간 (s)")]
        [Min(0.1f)] public float packTravelSeconds = 0.9f;
        [Tooltip("포장이 끝난 뒤 다음 라운드 상품이 나타날 때까지 (s)")]
        [Min(0f)] public float nextRoundDelay = 0.25f;
        public float exitHoldSeconds = 2f;

        [Header("Stations")]
        public WeightSlot[] homes = new WeightSlot[3];       // A, B, C on the inspection table
        [Tooltip("포장 상자 = 최종 판단 제출 (상자 안에서 손을 놓았을 때만)")]
        public WeightSlot packSlot;
        public Transform shippingBox, boxLid;
        public Vector3 shipTravel = new Vector3(0.75f, 0f, 0f);
        public Collider[] supportSurfaces;
        public Transform stock;

        [Header("Devices")]
        [Tooltip("노란 INSPECTOR 버튼 — 작업 시작")]
        public PhysicalButton inspectorButton;
        [Tooltip("빨간 RESET — 상품을 A·B·C 자리로 복구 (판단은 유지)")]
        public PhysicalButton resetButton;
        public WeightUI ui;
        public InstructionPanel intro;
        public ChoicePanel choice;
        public WeightRecordUnit recordUnit;
        public MuseumProgressBar exitProgress;
        public TMP_FontAsset labelFont;

        [Header("Audio")]
        public AudioSource sfx;
        public AudioClip arrivalClip, scanClip, packClip, shipClip, conveyorClip;

        [Header("Hand visual follows the held product (render-only controller models)")]
        public bool correctHandVisuals = true;
        public XRRig rig;
        public Transform leftVisual, rightVisual;
        [Min(1f)] public float visualReturnSpeed = 12f;

        public State CurrentState { get; private set; } = State.Entering;
        public bool Cleaning { get; private set; }
        public int RoundIndex => orderIndex;

        readonly List<WeightCube> products = new();
        Bounds[] supports;
        WeightSessionResult session;
        WeightOrderResult record;
        System.Random random;
        int orderIndex = -1;
        float shiftStarted, roundStarted, compareStarted, exitHold;
        Vector3 leftAtRest, rightAtRest, boxRest;
        Quaternion lidRest;
        bool leftAligned, rightAligned, ready;
        string task = "";
        ExperimentLogger logger;
        InputAction exitAction;

        public static readonly string[] TrustOptions = { "기존에 알고 있던 지식", "직접 들어 올렸을 때의 느낌", "두 가지를 종합한 판단", "잘 모르겠다" };
        static readonly string[] Letters = { "A", "B", "C" };

        WeightOrderData Order => orders[orderIndex];
        bool Grabbable => CurrentState == State.Comparing;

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
            if (inspectorButton) inspectorButton.Pressed += StartShift;
            if (resetButton) resetButton.Pressed += OnReset;
            if (recordUnit) { recordUnit.Idle(); recordUnit.completeButton.Pressed += FinishVisit; }
            ready = true;
            EnterIntroduction();
        }

        void OnDestroy()
        {
            SaveInterruption();
            try { logger?.Close(); } catch (IOException) { }
            exitAction?.Dispose();
        }

        // ───────────────────────── 입장 ─────────────────────────

        void EnterIntroduction()
        {
            CurrentState = State.Introduction;
            ClearStock();
            if (intro)
            {
                intro.Show(true);
                intro.SetContent("THE MUSEUM OF LIES · EXHIBITION 01 / WEIGHT",
                    "WEIGHT DISTRIBUTION DEPARTMENT\n상품 무게 감별 · 포장 업무",
                    "왜   주문 상품의 무게를 감별해 포장합니다.\\n" +
                    "할 일   들어 보기 전에 가장 무거울 상품 선택 → 직접 들어 비교 → 가장 무거운 상품을 포장 상자에 넣기 (3회)\\n" +
                    "조작   그립 = 상품 잡기 · 트리거/손 = 버튼 · B/Y 2초 = 중단\\n" +
                    "종료   세 주문을 마치고 마지막 질문에 답하면 기록이 저장됩니다.\\n" +
                    "획득   01 / WEIGHT 전시 모듈",
                    MuseumPalette.Weight, "INSPECTOR  작업 시작");
            }
            if (inspectorButton) inspectorButton.SetInteractable(true);
            if (resetButton) resetButton.SetInteractable(false);
            task = "노란색 INSPECTOR 버튼을 눌러 작업을 시작해 주십시오.";
            Refresh();
        }

        /// <summary>INSPECTOR 버튼 (또는 안내 패널 버튼) — 첫 라운드 상품이 즉시 작업대에 나타난다.</summary>
        public void StartShift()
        {
            if (!ready || CurrentState != State.Introduction) return;
            if (intro) intro.Show(false);
            if (inspectorButton) inspectorButton.SetInteractable(false);
            random = shuffleSeed == 0 ? new System.Random() : new System.Random(shuffleSeed);
            session = new WeightSessionResult
            {
                participantId = Guid.NewGuid().ToString("N"),
                museumVisitId = MuseumSession.VisitId,
                mode = researchMode ? "Research" : "Visitor",
                totalOrders = orders.Length,
                hasActiveWorkTime = true
            };
            WeightResults.Publish(session);
            shiftStarted = Time.unscaledTime;
            try { logger ??= new ExperimentLogger("Weight", researchMode ? "Research" : "Visitor"); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning($"Weight CSV unavailable: {e.Message}", this); }
            Write("shift_start", $"{{\"participant\":\"{session.participantId}\",\"mode\":\"{session.mode}\"}}");
            Play(scanClip);
            BeginRound(0);
        }

        // ───────────────────────── 라운드 ─────────────────────────

        void BeginRound(int index)
        {
            ClearStock();
            ResetBox();
            orderIndex = index;
            record = new WeightOrderResult
            {
                participantId = session.participantId, orderId = Order.orderId, stage = Order.stage.ToString(),
                round = Order.round > 0 ? Order.round : index + 1, title = Order.title, decisionTime = -1f
            };
            roundStarted = Time.unscaledTime;
            compareStarted = 0f;
            SpawnProducts();
            Play(arrivalClip);
            CurrentState = State.Predicting;
            task = "들어 보기 전에 어떤 상품이 가장 무거울 것 같습니까?";
            DialogueManager.Play($"weight_r{record.round}_ask");   // 음성 · 상품 · 선택 화면이 동시에
            AskPrediction();
            Refresh();
        }

        /// <summary>상품은 입고 대기 없이 바로 A·B·C에 놓인다. 2개면 A·C(간격 확보), 3개면 A·B·C.</summary>
        void SpawnProducts()
        {
            var items = Order.products;
            int[] slots = items.Length == 2 ? new[] { 0, 2 } : Enumerable.Range(0, Mathf.Min(items.Length, 3)).ToArray();
            int[] order = Enumerable.Range(0, slots.Length).ToArray();
            if (shufflePositions) for (int i = order.Length - 1; i > 0; i--) { int j = random.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            var specs = new List<string>();
            for (int i = 0; i < slots.Length; i++)
            {
                var item = items[order[i]];
                int slot = slots[i];
                var cube = Instantiate(item.prefab, stock);
                string label = Letters[i];   // 왼쪽부터 A, B, C
                var profile = ResolveProfile(item);
                cube.Initialize(this, $"R{record.round}_{label}_{item.objectId}", 0, profile, homes[slot], false);
                cube.Label = label;
                cube.objectName = string.IsNullOrEmpty(item.displayName) ? item.objectId : item.displayName;
                AttachLabel(cube, label);
                products.Add(cube);
                specs.Add($"{label}|{cube.objectName}|{item.materialName}|{cube.halfSize.x * 2f:0.00}m|{profile.name}|gain{profile.Gain:0.00}|lift{profile.Lift:0.00}|speed{profile.Speed:0.0}");
            }
            record.productSpecs = specs.ToArray();
            record.initialPlacement = record.productSpecs;
            Write("round_start", JsonUtility.ToJson(record));
        }

        string Name(WeightCube c) => c ? $"{c.Label} · {c.objectName}" : "";

        void AskPrediction()
        {
            if (!choice) { OnPrediction(-1); return; }
            if (choice.skipButton) choice.skipButton.gameObject.SetActive(false);   // 최초 판단은 건너뛰지 않는다
            var options = products.Select(Name).ToArray();
            choice.Ask($"ROUND {record.round:00} / {orders.Length:00}  ·  {Order.title}", "들어 보기 전에\n어떤 상품이 가장 무거울 것 같습니까?", options, OnPrediction);
        }

        void OnPrediction(int i)
        {
            if (CurrentState != State.Predicting) return;
            if (choice && choice.skipButton) choice.skipButton.gameObject.SetActive(true);
            var picked = i >= 0 && i < products.Count ? products[i] : null;
            record.hasInitialChoice = picked;
            record.initialChoice = picked ? picked.ObjectId : null;
            record.initialLabel = picked ? Name(picked) : null;
            record.initialSeconds = Time.unscaledTime - roundStarted;
            Write("initial_choice", $"{{\"round\":{record.round},\"product\":\"{record.initialChoice}\",\"seconds\":{record.initialSeconds:0.00}}}");
            CurrentState = State.Comparing;
            compareStarted = Time.unscaledTime;
            if (resetButton) resetButton.SetInteractable(true);
            task = "상품을 직접 들어 올려 무게를 감별해 주십시오.\n가장 무겁다고 판단되는 상품을 포장 상자에 넣어 주십시오.";
            DialogueManager.Play($"weight_r{record.round}_go");
            Refresh();
        }

        /// <summary>상품이 슬롯에 자리 잡았을 때 (WeightCube). 포장 상자에 자리 잡은 경우만 = 손을 놓아 상자 안에 넣은 경우 → 최종 판단.</summary>
        internal void OnSettled(WeightCube cube)
        {
            if (CurrentState == State.Comparing && packSlot && cube.Slot == packSlot && !cube.Held) Submit(cube);
            else Refresh();
        }

        void Submit(WeightCube cube)
        {
            CurrentState = State.Packing;   // 중복 제출 방지: 이 시점부터 잡기·도킹 불가
            if (resetButton) resetButton.SetInteractable(false);
            foreach (var p in products) if (p != cube && p.Held) p.Cancel();
            record.finalChoice = cube.ObjectId;
            record.finalLabel = Name(cube);
            record.changedChoice = record.hasInitialChoice && record.initialChoice != record.finalChoice;
            record.compareSeconds = compareStarted > 0f ? Time.unscaledTime - compareStarted : -1f;
            record.firstSelectedObject = record.initialChoice;
            record.decisionTime = record.compareSeconds;
            CompleteOrder(cube);
            Play(packClip);
            if (record.round < orders.Length) DialogueManager.Play($"weight_r{record.round}_done");
            task = "포장 완료 — 감별 결과가 등록되었습니다.";
            Refresh();
            StartCoroutine(PackAndNext(cube));
        }

        void CompleteOrder(WeightCube chosen)
        {
            record.orderCompleted = true;
            record.orderSeconds = Time.unscaledTime - roundStarted;
            record.inspectionSeconds = record.compareSeconds;
            record.selectedProducts = new[] { chosen.ObjectId };
            record.selectedGains = new[] { chosen.movementRatio };
            record.deliveredObjectIds = record.selectedProducts;
            record.resetCount = products.Sum(p => p.ResetCount);
            record.products = Snapshot();
            record.hasActiveDecisionTime = record.compareSeconds >= 0f && record.products.All(p => p.trackingValid);
            record.activeDecisionSeconds = Mathf.Max(0f, record.compareSeconds);
            session.orders.Add(record);
            session.deliveries++;
            session.workingSeconds = Time.unscaledTime - shiftStarted;
            MuseumSession.SetRecord(WeightResults.ObservationKey, JsonUtility.ToJson(session));
            Write("order_completed", JsonUtility.ToJson(record));
        }

        /// <summary>포장 효과: 뚜껑이 닫히고 상자가 배송 장치로 들어간다 → 확인 버튼 없이 다음 라운드.</summary>
        IEnumerator PackAndNext(WeightCube chosen)
        {
            if (chosen) chosen.transform.SetParent(shippingBox, true);
            if (shippingBox)
            {
                float t = 0f;
                while (t < packCloseSeconds) { t += Time.deltaTime; if (boxLid) boxLid.localRotation = Quaternion.Slerp(lidRest, Quaternion.identity, t / packCloseSeconds); yield return null; }
                Play(shipClip); Play(conveyorClip);
                t = 0f;
                var from = shippingBox.localPosition;
                while (t < packTravelSeconds) { t += Time.deltaTime; shippingBox.localPosition = Vector3.Lerp(from, boxRest + shipTravel, Mathf.SmoothStep(0f, 1f, t / packTravelSeconds)); yield return null; }
            }
            yield return new WaitForSecondsRealtime(nextRoundDelay);
            if (orderIndex + 1 < orders.Length) BeginRound(orderIndex + 1);
            else EndShift(true);
        }

        /// <summary>GAME: 상품 자체 프로필. RESEARCH: 기준 프로필에서 한 변수만.</summary>
        WeightProfile ResolveProfile(WeightOrderData.Product item)
        {
            var p = item.profile ? item.profile : WeightProfile.FromLegacyRatio(item.movementRatio);
            return researchMode && researchBaseline ? WeightProfile.ResearchVariant(researchBaseline, p, researchVariable) : p;
        }

        internal void OnImpact(WeightCube cube, float strength)
        {
            if (!cube.Profile || cube.Profile.benchImpact <= 0f || benchParts == null || benchParts.Length == 0) return;
            if (cube.Slot && shippingBox && cube.Slot.transform.IsChildOf(shippingBox)) return;   // 포장 상자가 대신 눌린다
            benchAmp = Mathf.Max(benchAmp * Mathf.Exp(-benchT * 14f), cube.Profile.benchImpact * strength);
            benchT = 0f;
        }

        Vector3[] benchRest;
        float benchAmp, benchT, boxSink, boxSinkVel;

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
            if (!shippingBox || CurrentState == State.Packing) { boxSink = boxSinkVel = 0f; return; }
            float target = packSlot && packSlot.Product && packSlot.Product.Settled && packSlot.Product.Profile ? Mathf.Min(packSlot.Product.Profile.platformSink, 0.04f) : 0f;
            boxSinkVel += ((target - boxSink) * 420f - boxSinkVel * 16f) * dt;
            boxSink += boxSinkVel * dt;
            shippingBox.localPosition = boxRest + Vector3.down * boxSink;
        }

        internal void OnInspected(WeightCube cube)
        {
            Write("inspected", $"{{\"product\":\"{cube.ObjectId}\",\"ratio\":{cube.movementRatio:0.00}}}");
            Refresh();
        }

        public void OnRepeatedLift() { }   // 음성 안내 최소화 — 들어 올린 횟수만 기록

        void ResetBox()
        {
            if (shippingBox) { foreach (Transform c in shippingBox) if (c.GetComponent<WeightCube>()) Destroy(c.gameObject); shippingBox.localPosition = boxRest; }
            if (boxLid) boxLid.localRotation = lidRest;
        }

        void OnReset()
        {
            if (!Grabbable) return;
            int moved = 0;
            foreach (var p in products)
                if (!p.Held && p.Slot != p.Home) { if (p.Home.Product && p.Home.Product != p) continue; p.ResetCount++; p.Dock(p.Home, true); moved++; }
            if (moved > 0) { session.resets += moved; Write("product_reset", $"{{\"moved\":{moved}}}"); }
            Refresh();
        }

        // ───────────────────────── 체험 종료 ─────────────────────────

        void EndShift(bool completed)
        {
            ClearStock();
            ResetBox();
            if (inspectorButton) inspectorButton.SetInteractable(false);
            if (resetButton) resetButton.SetInteractable(false);
            session.completed = completed;
            session.completionStatus = completed ? "completed" : "exited";
            session.workingSeconds = Time.unscaledTime - shiftStarted;
            CurrentState = completed ? State.ShiftCompleted : State.Exited;
            task = completed ? "모든 감별 작업이 완료되었습니다." : "업무가 중단되었습니다.";
            Refresh();
            if (!completed) { IssueRecord(); return; }
            DialogueManager.StopAll();
            DialogueManager.Play("weight_end");
            CurrentState = State.ExperienceReview;
            if (!choice) { IssueRecord(); return; }
            choice.Ask("WEIGHT · 마지막 질문", "상품의 무게를 판단할 때\n무엇을 가장 신뢰하셨습니까?", TrustOptions, i =>
            {
                session.trustBasis = i < 0 ? "미응답" : TrustOptions[i];
                Write("trust_basis", $"{{\"answer\":{i}}}");
                IssueRecord();
            });
        }

        void IssueRecord()
        {
            CurrentState = State.RecordIssued;
            var allProducts = session.orders.Where(o => o.products != null).SelectMany(o => o.products).ToArray();
            session.productsInspected = allProducts.Count(p => p.inspected);
            session.totalLifts = allProducts.Sum(p => p.liftCount);
            Write(session.completed ? "shift_completed" : "shift_interrupted", JsonUtility.ToJson(session));
            WeightResults.Publish(session);
            PublishRecords();
            ExhibitionFlow.Issue("Weight", session.completed);   // "귀하의 판단이 저장되었습니다. 전시 모듈을 수령해 주십시오."
            task = session.completed ? "판단이 저장되었습니다 · 전시 모듈을 수령해 주십시오 → 오른쪽 초록 버튼으로 중앙 홀 복귀" : "체험 중단 · 오른쪽 초록 버튼으로 중앙 홀 복귀";
            Refresh();
            if (recordUnit)
            {
                int changed = session.orders.Count(o => o.changedChoice);
                var time = TimeSpan.FromSeconds(session.workingSeconds);
                recordUnit.record.SetHeader(MuseumPalette.Weight, "EXHIBITION 01 / OFFICIAL RECORD", "WEIGHT INSPECTION RECORD", "무게 감별 업무 기록표", "01");
                recordUnit.record.SetRows(
                    new[] { "ORDERS PACKED", "PRODUCTS LIFTED", "LIFTS", "WORKING TIME", "STATUS" },
                    new[] { $"{session.deliveries:00} / {session.totalOrders:00}", $"{session.productsInspected:00}", $"{session.totalLifts:00}", $"{(int)time.TotalMinutes:00}:{time.Seconds:00}", session.completed ? "COMPLETE" : "ENDED" });
                recordUnit.record.SetVisitor(MuseumSession.VisitorId ?? "LOCAL");
                recordUnit.record.SetStamp(session.completed ? "WEIGHT\nVERIFIED" : "STOPPED", session.completed);
                recordUnit.Issue(session.completed);
            }
            else FinishVisit();
        }

        /// <summary>마지막 전시실용 기록 — 실제로 일어난 판단만 저장한다 (없는 값은 키를 만들지 않는다).</summary>
        void PublishRecords()
        {
            void Rec(string k, object v) => MuseumSession.SetRecord("Weight." + k, v);
            MuseumSession.SetRecord(WeightResults.ObservationKey, JsonUtility.ToJson(session));
            Rec("status", session.completionStatus);
            Rec("orders", $"{session.deliveries}/{session.totalOrders}");
            Rec("lifts", session.totalLifts); Rec("inspected", session.productsInspected); Rec("resets", session.resets);
            Rec("working_seconds", session.workingSeconds.ToString("F1"));
            Rec("mode", researchMode ? $"research:{researchVariable}" : "game");
            int rounds = 0, changed = 0;
            foreach (var o in session.orders.Where(o => o.round > 0 && o.orderCompleted))
            {
                rounds++;
                string r = "r" + o.round + "_";
                Rec(r + "title", o.title);
                Rec(r + "products", string.Join("/", o.productSpecs ?? new string[0]));
                if (o.hasInitialChoice) Rec(r + "initial", o.initialLabel);
                Rec(r + "final", o.finalLabel);
                if (o.hasInitialChoice) { Rec(r + "changed", o.changedChoice ? "변경" : "유지"); if (o.changedChoice) changed++; }
                Rec(r + "initial_seconds", o.initialSeconds.ToString("F1"));
                if (o.compareSeconds >= 0f) Rec(r + "compare_seconds", o.compareSeconds.ToString("F1"));
                if (o.products != null) Rec(r + "lifts", string.Join(" ", o.products.Select(p => $"{p.label}{p.liftCount}")));
                // 실제로 가장 무겁게 설정된 상품 (프로필 이동 비율이 가장 낮은 상품) — 설정값이지 판정이 아니다
                if (o.products is { Length: > 0 })
                {
                    var heaviest = o.products.OrderBy(p => p.movementRatio).First();
                    var spec = o.productSpecs?.FirstOrDefault(s => s.StartsWith(heaviest.label + "|"));
                    Rec(r + "heaviest_setting", spec != null ? $"{heaviest.label} · {spec.Split('|')[1]}" : heaviest.label);
                }
            }
            Rec("rounds_completed", rounds);
            if (session.orders.Any(o => o.round > 0 && o.orderCompleted && o.hasInitialChoice)) Rec("changed_count", changed);
            if (session.completed) Rec("trust", session.trustBasis);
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

        // ───────────────────────── WeightCube API ─────────────────────────

        internal bool CanGrab(WeightCube cube) => !Cleaning && Grabbable;

        internal bool TryDock(WeightCube cube, bool released)
        {
            if (Cleaning || !Grabbable) return false;
            WeightSlot nearest = null; float best = float.PositiveInfinity;
            foreach (var slot in new[] { cube.Home, packSlot })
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

        // 팀원 WeightDisplay 호환용 (사용하지 않음)
        public void VerifyScale() { }
        public void VerifySort() { }
        public void Pack() { }
        public void Ship() { }
        public void Exit() => EndShift(false);

        /// <summary>테스트용: 현재 라운드의 최초 판단을 등록한다 (선택 패널 버튼과 같은 경로).</summary>
        public void SubmitPrediction(int index) { if (choice && choice.gameObject.activeSelf) choice.Hide(); OnPrediction(index); }

        // ───────────────────────── update / UI ─────────────────────────

        void Update()
        {
            if (!ready) return;
            UpdateEnvironment();
            if (session != null && Application.isFocused && Time.timeScale > 0f && Time.unscaledDeltaTime <= 0.1f && exitHold == 0f && !exitAction.IsPressed()
                && CurrentState is State.Predicting or State.Comparing or State.Packing)
                session.activeWorkSeconds += Time.unscaledDeltaTime;
            if (leftVisual && (!leftAligned || !correctHandVisuals))
                leftVisual.localPosition = Vector3.Lerp(leftVisual.localPosition, leftAtRest, visualReturnSpeed * Time.unscaledDeltaTime);
            if (rightVisual && (!rightAligned || !correctHandVisuals))
                rightVisual.localPosition = Vector3.Lerp(rightVisual.localPosition, rightAtRest, visualReturnSpeed * Time.unscaledDeltaTime);

            bool canExit = CurrentState is State.Predicting or State.Comparing;
            exitHold = canExit && exitAction.IsPressed() ? exitHold + Time.deltaTime : 0f;
            if (exitProgress) exitProgress.SetValue(exitHold / exitHoldSeconds);
            if (exitHold > 0f) MuseumHaptics.Progress(exitHold / exitHoldSeconds);
            if (exitHold >= exitHoldSeconds) { exitHold = 0f; if (choice) choice.Hide(); SaveInterruption(); EndShift(false); }
        }

        internal void Refresh()
        {
            if (!ready || !ui) return;
            bool inRound = orderIndex >= 0 && orderIndex < orders.Length && CurrentState is State.Predicting or State.Comparing or State.Packing;
            int processed = session?.deliveries ?? 0;
            if (ui.shiftStatus) ui.shiftStatus.text = CurrentState switch
            {
                State.Introduction or State.Entering => "SHIFT STATUS: STANDBY",
                State.Exited => "SHIFT STATUS: ENDED",
                State.ShiftCompleted or State.ExperienceReview or State.RecordIssued or State.ReturningToHall => "SHIFT STATUS: CLOSED",
                _ => "SHIFT STATUS: OPEN"
            };
            if (ui.currentOrder) ui.currentOrder.text = inRound ? $"CURRENT ORDER: ROUND {record.round:00}" : "CURRENT ORDER: —";
            if (ui.processed) ui.processed.text = $"ORDERS PACKED: {processed:00} / {orders.Length:00}";
            if (ui.task) ui.task.text = task;

            if (inRound)
            {
                if (ui.orderNo) ui.orderNo.text = $"ROUND {record.round:00} / {orders.Length:00}";
                if (ui.orderTitle) ui.orderTitle.text = Order.title;
                if (ui.request) ui.request.text = $"고객 요청\n“{Order.request}”";
                if (ui.quantity) ui.quantity.text = $"입고 상품 {products.Count:00}  ·  포장 수량 01";
                if (ui.inspection) ui.inspection.text = string.Join("\n", products.Select(p => $"{p.Label}   {p.objectName}{(p.LiftCount > 0 ? "   ✓" : "")}"));
                if (ui.delivery) ui.delivery.text = CurrentState switch
                {
                    State.Predicting => "PREDICTION — 들어 보기 전 판단",
                    State.Packing => "PACKED ✓",
                    _ => "INSPECTION IN PROGRESS"
                };
            }
            else
            {
                if (ui.orderNo) ui.orderNo.text = "ORDER TERMINAL";
                if (ui.orderTitle) ui.orderTitle.text = "WEIGHT / UNIT 03";
                if (ui.request) ui.request.text = CurrentState == State.Introduction ? "INSPECTOR 버튼을 누르면 주문이 표시됩니다." : "금일 업무가 종료되었습니다.";
                if (ui.quantity) ui.quantity.text = "";
                if (ui.inspection) ui.inspection.text = "";
                if (ui.delivery) ui.delivery.text = "";
            }
            if (ui.shipDisplay) ui.shipDisplay.text = CurrentState == State.Packing ? "PACK\nCOMPLETE" : CurrentState == State.Comparing ? "PACK\nREADY" : "PACK\nWAITING";
            ui.Lamp(ui.shipLamp, CurrentState is State.Comparing or State.Packing);
            if (ui.inboundDisplay) ui.inboundDisplay.text = CurrentState == State.Introduction ? "INSPECTOR\nREADY" : inRound ? "ROUND\n" + record.round.ToString("00") : "INSPECTOR\nSTANDBY";
            ui.Lamp(ui.inboundLamp, CurrentState == State.Introduction);
            for (int i = 0; i < ui.homeLabels.Length; i++)
            {
                if (!ui.homeLabels[i]) continue;
                var p = products.FirstOrDefault(x => x.Home == homes[i]);
                ui.homeLabels[i].text = inRound && p ? p.Label : "";
            }
            if (ui.shipSingleMarker) ui.shipSingleMarker.SetActive(CurrentState == State.Comparing);
        }

        // ───────────────────────── helpers ─────────────────────────

        void AttachLabel(WeightCube cube, string text)
        {
            if (!labelFont) return;
            float s = cube.halfSize.y;
            float k = Mathf.Min(s, 0.075f);   // 큰 상자에도 같은 크기의 라벨 (크기 단서를 키우지 않음)
            foreach (var (pos, rot) in new[] { (new Vector3(0, s + 0.002f, 0), Quaternion.Euler(90, 0, 0)), (new Vector3(0, 0, -s - 0.002f), Quaternion.identity) })
            {
                var go = new GameObject("Label", typeof(RectTransform), typeof(Canvas));
                go.transform.SetParent(cube.transform, false);
                go.transform.localPosition = pos; go.transform.localRotation = rot;
                go.transform.localScale = Vector3.one * 0.001f;
                go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
                ((RectTransform)go.transform).sizeDelta = new Vector2(k * 1600f, k * 900f);
                var t = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                t.transform.SetParent(go.transform, false);
                var rt = t.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
                t.font = labelFont; t.fontSize = k * 700f; t.alignment = TextAlignmentOptions.Center;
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
            if (session == null || record == null || record.orderCompleted || record.interrupted || !(CurrentState is State.Predicting or State.Comparing)) return;
            record.interrupted = true;
            record.orderSeconds = Time.unscaledTime - roundStarted;
            record.products = Snapshot();
            session.orders.Add(record);
            session.workingSeconds = Time.unscaledTime - shiftStarted;
            MuseumSession.SetRecord(WeightResults.ObservationKey, JsonUtility.ToJson(session));
            Write("order_interrupted", JsonUtility.ToJson(record));
        }

        WeightProductResult[] Snapshot() => products.Select(x => new WeightProductResult
        {
            objectId = x.ObjectId, label = x.Label, objectCondition = x.productType,
            condition = $"{x.objectName}@{(x.Profile ? x.Profile.name : "")}:{x.movementRatio:0.00}",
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

        void Play(AudioClip c) { if (sfx && c) sfx.PlayOneShot(c); }

        void Write(string evt, string data)
        {
            try { logger?.Log(Mathf.Max(0, orderIndex), Time.unscaledTime - roundStarted, evt, data); }
            catch (IOException e) { Debug.LogWarning($"Weight CSV write failed: {e.Message}", this); }
        }
    }
}
