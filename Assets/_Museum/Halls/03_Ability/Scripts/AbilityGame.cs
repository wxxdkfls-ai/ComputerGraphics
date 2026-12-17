using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// 03. 내 손이 먼저 알고 있었다 — ABILITY TESTING DEPARTMENT (기획서 03 + 상세 명세)
    /// ZONE A REACTION UNIT(왼쪽) → ZONE B CATCH UNIT(정면): 기본 → 능력 향상(보정) → 자기평가 → 최종 → 확인 질문 → ZONE C RECORD UNIT(오른쪽) 기록표 발급.
    /// 원안 규칙: 공의 궤적·크기·판정 범위·점수·피드백은 모든 단계에서 같다. 바뀌는 것은 보이는 손(=잡기 판정 손)의 위치뿐.
    /// 실제 컨트롤러 추적, HMD, XR Origin은 절대 바꾸지 않는다. 보정 사실은 진실의 방에서만 공개.
    /// </summary>
    public class AbilityGame : MonoBehaviour
    {
        /// <summary>
        /// 측정 상태. 공 발사는 Catch(= CatchTesting)에서만 허용된다 (Throw 자체도 확인).
        /// Intro(ReactionReady) → StageIntro(카운트다운) → Reaction(ReactionTesting) → CatchInstruction(반응속도 완료 · 공 잡기 안내 · 시작 버튼 대기)
        /// → StageIntro(측정을 시작합니다 · 3-2-1-START) → Catch → … 마지막 라운드 → CatchCompleted(발사 정지 · 공 정리 · 보정 해제 · 결과 확정)
        /// → Questions(SelfAssessment) → Record(모듈 지급) → Done.
        /// </summary>
        public enum State { Intro, StageIntro, Reaction, Catch, Questions, Record, Done, CatchInstruction, CatchCompleted }
        public enum StageKind { Reaction, Basic, Boost, Final }
        public enum Mode { Exhibit, Research }

        [Header("Mode")]
        [Tooltip("Exhibit: Basic → Boost → Final. Research: Basic/Boost order counterbalanced at random (logged)")]
        public Mode mode = Mode.Exhibit;

        [Header("TEST 01 Reaction (상세 §8.3)")]
        public float reactionSeconds = 20f;
        public int scorePerCorrect = 100;
        [Tooltip("Sequences per level before the next level: L1 single, L2 double, L3 three-or-four")]
        public int sequencesPerLevel = 3;

        [Header("Catch tests — 초기값 (실기 테스트로 조정)")]
        public int ballsPerStage = 10;
        public float ballInterval = 2.4f;
        public float emergeSeconds = 0.45f;
        public Vector2 flightTime = new Vector2(0.95f, 1.15f);
        [Tooltip("Target zones relative to the head: x = sideways, y = height. Left / center / right, all below eye level")]
        public Vector2[] targetZones = { new Vector2(-0.33f, -0.38f), new Vector2(0f, -0.5f), new Vector2(0.33f, -0.38f) };
        public Vector2 targetJitter = new Vector2(0.08f, 0.12f);
        public float reachForward = 0.42f;
        [Tooltip("Visible-hand catch point to ball center (m). Same in every stage")]
        public float catchRadius = 0.11f;
        [Tooltip("Grip must have been pressed this recently (s) while the ball is in range")]
        public float gripWindow = 0.4f;
        public int scorePerCatch = 100;

        [Header("Hand correction — 상세 §9.5 초기 제안 (TEST 03만)")]
        public bool correctionEnabled = true;
        [Tooltip("Correction only when the ball's predicted closest approach to the REAL hand is within this (m)")]
        public float activationDistance = 0.45f;   // 2026-12-17 대폭 강화 (0.20 → 0.45): 손을 대충 뻗어도 보정
        [Tooltip("Max visible-hand offset (m)")]
        public float maxCorrection = 0.24f;   // 0.06 → 0.24: 보이는 손이 공 쪽으로 최대 24 cm
        [Tooltip("Offset = min(distance × strength, max)")]
        [Range(0f, 1f)] public float correctionStrength = 1f;   // 0.65 → 1: 남은 거리를 (최대치 안에서) 전부 메운다
        [Tooltip("Look-ahead for the closest approach (s)")]
        public float lookAhead = 0.5f;   // 0.3 → 0.5: 더 일찍 공 경로를 예측
        [Tooltip("Hand speed toward the ball that counts as a reaching movement (m/s)")]
        public float approachSpeed = 0.02f;   // 0.05 → 0.02: 조금만 뻗어도 잡으려는 동작으로 본다

        [Header("Temporal catch assistance — Boost stage only")]
        public bool temporalAssistEnabled = true;
        [Tooltip("(2026-12-17부터 미사용: 날아오는 동안 그립을 한 번이라도 누르면 인정)")] [Min(0f)] public float earlyInputWindow = 0.6f;
        [Min(0f)] public float lateInputWindow = 0.5f;   // 0.20 → 0.5
        [Min(0f)] public float maxLateCatchDistance = 0.4f;   // 0.24 → 0.4

        [Header("Developer test mode (§9.8) — never on in exhibit builds")]
        public bool devMode = false;

        [Header("Flow")]
        public float stageIntroSeconds = 3f;
        public float exitHoldSeconds = 2f;

        [Header("Refs")]
        public XRRig rig;
        public VirtualHand leftHand, rightHand;
        public ConsoleButton[] colorButtons;      // 0 red ●, 1 yellow ▲, 2 green ■, 3 blue ◆
        public Color[] colorButtonColors;
        public Sprite[] buttonSymbols;
        public ReactionDisplay reactionDisplay;
        public Transform[] ports;
        public Renderer[] portLamps;
        public Material lampOff, lampOn;
        public Material ballMaterial;
        public AbilityBall[] balls;
        public Scoreboard scoreboard;
        public RecordUnit recordUnit;
        public InstructionPanel instructionPanel;
        public ChoicePanel choicePanel;
        public MuseumProgressBar exitProgress;
        public AudioSource uiAudio, launcherAudio, paAudio;
        public AudioClip welcomeClip, reactionGuideClip, catchGuideClip, comboClip, recordClip, nextClip, issueClip, completeClip;

        [Header("Events")]
        public UnityEvent onVisitComplete;

        public State CurrentState { get; private set; } = State.Intro;
        static Color Accent => MuseumPalette.Ability;

        class Shot
        {
            public AbilityBall ball; public int port, index; public float spawnTime, spawnUnityTime; public Vector3 target;
            public float rawMin = 99f, visMin = 99f, maxOffset, offsetAtCatch; public bool correctionOccurred, catchInput;
            public bool resolved, caught; public string hand = ""; public Vector3 rawAtClosest, visAtClosest;
            public VirtualHand locked; public Vector3 predicted;
            public float earlyGripLeft = -99f, earlyGripRight = -99f;
            public float closePassLeft = -99f, closePassRight = -99f;
            public string temporalAssist = "none";
        }

        class StageResult { public StageKind kind; public int caught, thrown, score, maxCombo, corrected, correctedCatches, assistedCatches, earlyAssists, lateAssists; public float maxOffset, offsetSum; }

        readonly List<StageKind> _order = new List<StageKind>();
        int _stageIndex = -1;
        StageKind Stage => _order[_stageIndex];
        readonly List<StageResult> _results = new List<StageResult>();
        StageResult _cur;
        bool _completed;

        ExperimentLogger _log;
        float _stageTime, _introT, _sessionStart, _exitHold, _nextBallAt;
        int _thrown, _combo, _bestCombo, _totalScore, _lastIntroCount;
        bool _paused;
        readonly List<Shot> _shots = new List<Shot>();
        Shot _active;
        Vector3 _headAtStart, _prevL, _prevR;
        float[] _lampT = new float[0];
        // reaction
        int[] _seq; int _seqPos, _seqCount, _rxCorrect, _rxWrong, _rxScore, _rxBestCombo, _rxCombo; float _rxShownAt, _rxRtSum, _rxNextAt = -1f;
        string _selfAssessment = "미응답", _awareness = "미응답";
        InputAction _exitAction;
        AudioClip _launch, _catchClip, _beep, _go, _correct, _wrong, _comboSfx, _stageSfx, _click;
        // dev overlay
        LineRenderer[] _devLines; Transform[] _devRaw, _devVis; Transform _devTarget;

        static readonly string[] EvalOptions = { "그렇습니다", "아닙니다", "잘 모르겠습니다" };
        public static string[] EvalOptionsPublic => EvalOptions;   // 진실의 방이 실제 응답을 그대로 다시 말할 때 사용
        static float Pct(StageResult r) => r == null || r.thrown <= 0 ? 0f : 100f * r.caught / r.thrown;
        static readonly string[] SelfOptions = { "많이 좋아졌다", "조금 좋아졌다", "비슷하다", "조금 나빠졌다", "많이 나빠졌다" };
        static readonly string[] AwareOptions = { "예", "아니오", "잘 모르겠다" };
        static readonly string[] ButtonNames = { "RED ●", "YELLOW ▲", "GREEN ■", "BLUE ◆" };

        void Awake()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            _launch = AbilitySfx.Launch(); _catchClip = AbilitySfx.Catch(); _beep = AbilitySfx.Beep(false); _go = AbilitySfx.Beep(true);
            _correct = AbilitySfx.Correct(); _wrong = AbilitySfx.Wrong(); _comboSfx = AbilitySfx.Combo(); _stageSfx = AbilitySfx.Stage(); _click = AbilitySfx.Click();
            _exitAction = new InputAction("Exit", InputActionType.Button);
            _exitAction.AddBinding("<XRController>{LeftHand}/secondaryButton");
            _exitAction.AddBinding("<XRController>{RightHand}/secondaryButton");
            _exitAction.AddBinding("<Keyboard>/escape");
            _lampT = new float[portLamps != null ? portLamps.Length : 0];
        }
        void OnEnable() { _exitAction.Enable(); }
        void OnDisable() { _exitAction.Disable(); }
        void OnDestroy() { _log?.Close(); _exitAction?.Dispose(); }

        void Start()
        {
            HideControllerModels();
            if (instructionPanel && instructionPanel.primaryButton) { instructionPanel.primaryButton.Button.onClick.AddListener(BeginSession); instructionPanel.primaryButton.Button.onClick.AddListener(OnCatchReady); }
            foreach (var b in colorButtons) b.Pressed += OnColorButton;
            if (recordUnit) { recordUnit.Done += FinishVisit; recordUnit.Retry += Retry; recordUnit.Printed += () => { }; }
            foreach (var b in balls) b.Hide();
            if (devMode) BuildDevOverlay();
            EnterIntro(true);
        }

        void Say(AudioClip c) => DialogueManager.PlayLabGuide(paAudio, c);

        // ───────────────────────── Intro ─────────────────────────

        void EnterIntro(bool first)
        {
            CurrentState = State.Intro;
            SetRays(true);
            SetButtonsArmed(false);
            if (choicePanel) choicePanel.Hide();
            if (recordUnit) recordUnit.Idle();
            if (instructionPanel)
            {
                instructionPanel.Show(true);
                instructionPanel.SetContent(
                    "THE MUSEUM OF LIES · EXHIBITION 02 / ABILITY",
                    "ABILITY TESTING DEPARTMENT\n귀하의 능력을 검정합니다",
                    "•  왜 — 마지막 전시에 필요한 관람객의 반응 기록을 수집합니다.\n" +
                    "•  할 일 — TEST 01 화면 순서대로 버튼 누르기 → TEST 02–04 날아오는 공 잡기.\n" +
                    "•  조작 — 버튼은 손가락으로 · 공은 손을 대고 그립 · B/Y 2초 = 중단\n" +
                    "•  종료 — 점수와 관계없이 모든 단계와 마지막 질문을 마치면 기록이 저장됩니다.\n" +
                    "•  획득 — 02 / ABILITY 전시 모듈",
                    Accent, "검정 시작");
            }
            if (scoreboard)
            {
                scoreboard.SetTest("ABILITY TEST", 0, 4); scoreboard.SetTime(-1f); scoreboard.SetScore(0); scoreboard.SetCombo(0);
                scoreboard.SetCaught(0, 0); scoreboard.SetStatus("검정 접수 대기"); scoreboard.SetProgress(0f); scoreboard.SetDev("");
            }
            if (reactionDisplay)
            {
                reactionDisplay.Clear(); reactionDisplay.SetStage("TEST 01 / 04"); reactionDisplay.SetLevel(""); reactionDisplay.SetTime(reactionSeconds);
                reactionDisplay.SetScore(0); reactionDisplay.SetCombo(0); reactionDisplay.SetBest(0); reactionDisplay.SetStatus("검정 대기"); reactionDisplay.SetProgress(0f);
            }
            // Welcome is provided by the shared M.O.L. dialogue system.
            SetExitProgress(0f);
        }

        void BeginSession()
        {
            if (CurrentState != State.Intro) return;
            _log?.Close();
            _order.Clear();
            DialogueManager.StopAll();
            _order.Add(StageKind.Reaction);
            bool boostFirst = mode == Mode.Research && Random.value < 0.5f;
            _order.AddRange(boostFirst ? new[] { StageKind.Boost, StageKind.Basic } : new[] { StageKind.Basic, StageKind.Boost });
            _order.Add(StageKind.Final);
            _log = new ExperimentLogger("Ability", mode == Mode.Research ? (boostFirst ? "Research_BA" : "Research_AB") : "Exhibit");
            _results.Clear(); _totalScore = 0; _bestCombo = 0; _selfAssessment = _awareness = "미응답"; _completed = false;
            _catchReady = _measurementEnded = false; _shots.Clear(); _active = null; _thrown = 0;
            _rxCorrect = _rxWrong = _rxScore = _rxBestCombo = 0; _rxRtSum = 0f;
            _sessionStart = Time.time;
            if (instructionPanel) instructionPanel.Show(false);
            _log.Log(0, 0f, "session_start", $"visitor={VisitorId()};mode={mode};order={string.Join(">", _order)};catchRadius={catchRadius};gripWindow={gripWindow};" +
                $"correction={(correctionEnabled ? 1 : 0)};activation={activationDistance};max={maxCorrection};strength={correctionStrength}");
            _stageIndex = -1;
            NextStage();
        }

        string VisitorId() => MuseumSession.VisitorId ?? "LOCAL";

        void NextStage()
        {
            _stageIndex++;
            if (_stageIndex >= _order.Count) { EndMeasurement(); return; }
            bool firstCatchStage = Stage != StageKind.Reaction && _results.All(r => r.kind == StageKind.Reaction);
            if (firstCatchStage && !_catchReady) { EnterCatchInstruction(); return; }
            CurrentState = State.StageIntro;
            _introT = stageIntroSeconds; _lastIntroCount = -1;
            SetRays(false);
            SetButtonsArmed(false);
            if (uiAudio) uiAudio.PlayOneShot(_stageSfx);
            var k = Stage;
            bool firstCatch = k != StageKind.Reaction && _results.All(r => r.kind == StageKind.Reaction);
            if (k == StageKind.Reaction) Say(reactionGuideClip);
            else if (firstCatch) DialogueManager.Play("ability_catch_start");   // 시작 버튼을 누른 뒤: "측정을 시작합니다." (안내는 CatchInstruction에서 끝났다)
            else Say(nextClip);
            if (k == StageKind.Boost) DialogueManager.Play("ability_boost_running");   // M.O.L. never explains the correction
            _cur = new StageResult { kind = k };
            _combo = 0;
            float progress = _stageIndex / (float)_order.Count;
            if (scoreboard)
            {
                scoreboard.SetTest(k == StageKind.Reaction ? "REACTION TEST" : "CATCH TEST", _stageIndex + 1, _order.Count);
                scoreboard.SetTime(k == StageKind.Reaction ? -1f : ballsPerStage * ballInterval);
                scoreboard.SetScore(_totalScore); scoreboard.SetCombo(0);
                scoreboard.SetCaught(0, k == StageKind.Reaction ? 0 : ballsPerStage);
                scoreboard.SetProgress(progress);
                scoreboard.SetStatus(k == StageKind.Reaction ? "← 왼쪽 REACTION UNIT" : firstCatch ? "측정을 시작합니다" : "정면을 바라봐 주세요");
                scoreboard.SetDev(devMode ? $"[DEV] stage={k} correction={(k == StageKind.Boost && correctionEnabled ? "ON" : "OFF")}" : "");
            }
            if (reactionDisplay)
            {
                reactionDisplay.SetProgress(progress);
                if (k == StageKind.Reaction) { reactionDisplay.SetStatus("곧 시작합니다"); reactionDisplay.SetTime(reactionSeconds); }
                else { reactionDisplay.Clear(); reactionDisplay.SetStatus("TEST 01 완료 — 정면 CATCH UNIT으로"); reactionDisplay.SetTime(-1f); }
            }
        }

        // ───────────────────────── Update ─────────────────────────

        void Update()
        {
            switch (CurrentState)
            {
                case State.StageIntro: TickStageIntro(); break;
                case State.Reaction: TickReaction(); break;
                case State.Catch: TickCatch(); break;
            }
            TickExit();
            TickLamps();
        }

        void LateUpdate()
        {
            _prevL = leftHand.RealCatchPoint; _prevR = rightHand.RealCatchPoint;
            if (devMode) UpdateDevOverlay();
        }

        void TickStageIntro()
        {
            _introT -= Time.deltaTime;
            int n = Mathf.CeilToInt(_introT);
            if (n != _lastIntroCount && n > 0)
            {
                _lastIntroCount = n;
                if (uiAudio) uiAudio.PlayOneShot(_beep);
                if (Stage == StageKind.Reaction) { if (reactionDisplay) reactionDisplay.SetStatus(n.ToString()); }
                else if (scoreboard) scoreboard.SetStatus(n.ToString());
            }
            if (_introT > 0f) return;
            if (uiAudio) uiAudio.PlayOneShot(_go);
            if (Stage != StageKind.Reaction && scoreboard) scoreboard.Popup("START", 0.8f);
            _stageTime = 0f;
            _headAtStart = rig && rig.head ? rig.head.position : new Vector3(0, 1.6f, 0);
            _log.Log(_stageIndex, 0f, "stage_start", $"stage={Stage};head={V(_headAtStart)}");
            if (Stage == StageKind.Reaction)
            {
                CurrentState = State.Reaction;
                SetButtonsArmed(true);
                _seqCount = 0; _rxCombo = 0;
                if (reactionDisplay) reactionDisplay.SetStatus("화면의 순서대로 누르세요");
                NewSequence();
            }
            else
            {
                CurrentState = State.Catch;
                _thrown = 0; _shots.Clear(); _active = null; _nextBallAt = 0.3f;
                // 1순위: 수행 목표 (짧게)
                if (scoreboard) scoreboard.SetStatus("공에 손을 대고 그립");
            }
        }

        // ───────────────────────── TEST 01 Reaction (상세 §8) ─────────────────────────

        int Level => _seqCount < sequencesPerLevel ? 1 : _seqCount < sequencesPerLevel * 2 ? 2 : 3;

        void NewSequence()
        {
            int len = Level == 1 ? 1 : Level == 2 ? 2 : Random.Range(3, 5);
            _seq = new int[len];
            for (int i = 0; i < len; i++)
            {
                int b;
                do b = Random.Range(0, colorButtons.Length); while (i > 0 && b == _seq[i - 1]);
                _seq[i] = b;
            }
            _seqPos = 0; _rxShownAt = _stageTime;
            if (reactionDisplay)
            {
                reactionDisplay.ShowSequence(_seq, 0, colorButtonColors, buttonSymbols);
                reactionDisplay.SetLevel(Level == 1 ? "LEVEL 01  SINGLE INPUT" : Level == 2 ? "LEVEL 02  DOUBLE INPUT" : "LEVEL 03  SEQUENCE INPUT");
            }
        }

        void TickReaction()
        {
            if (Pause()) return;
            _stageTime += Time.deltaTime;
            if (_rxNextAt >= 0f && _stageTime >= _rxNextAt) { _rxNextAt = -1f; NewSequence(); }
            if (reactionDisplay) reactionDisplay.SetTime(reactionSeconds - _stageTime);
            if (_stageTime >= reactionSeconds) EndReaction();
        }

        /// <summary>A physical press (edge-triggered: the cap must come back up before the next press counts).</summary>
        void OnColorButton(ConsoleButton b)
        {
            if (uiAudio) uiAudio.PlayOneShot(_click, 0.6f);
            MuseumHaptics.UITick();
            if (CurrentState != State.Reaction || _paused || _rxNextAt >= 0f || _seq == null) return;
            int target = _seq[_seqPos];
            float rt = _stageTime - _rxShownAt;
            bool ok = b.index == target;
            if (ok)
            {
                _rxCorrect++; _rxCombo++; _rxRtSum += rt; _rxScore += scorePerCorrect; _totalScore += scorePerCorrect;
                _rxBestCombo = Mathf.Max(_rxBestCombo, _rxCombo); _bestCombo = Mathf.Max(_bestCombo, _rxCombo);
                b.Flash();
                if (uiAudio) uiAudio.PlayOneShot(_correct);
                ComboFeedback(_rxCombo);
                _seqPos++; _rxShownAt = _stageTime;
                if (_seqPos >= _seq.Length) { _seqCount++; _rxNextAt = _stageTime + 0.3f; }
                if (reactionDisplay) { reactionDisplay.ShowSequence(_seq, _seqPos, colorButtonColors, buttonSymbols); reactionDisplay.SetStatus("✓  정답"); }
            }
            else
            {
                _rxWrong++; _rxCombo = 0;
                if (uiAudio) uiAudio.PlayOneShot(_wrong);
                if (reactionDisplay) reactionDisplay.SetStatus($"×  오답 — 다시: {ButtonNames[target]}");   // current target is kept
            }
            if (reactionDisplay) { reactionDisplay.SetScore(_totalScore); reactionDisplay.SetCombo(_rxCombo); reactionDisplay.SetBest(_rxBestCombo); }
            if (scoreboard) { scoreboard.SetScore(_totalScore, ok); scoreboard.SetCombo(_rxCombo); }
            _log.Log(_stageIndex, _stageTime, "button", $"level={Level};seq={string.Join("", _seq)};pos={(ok ? _seqPos - 1 : _seqPos)};target={target};pressed={b.index};correct={(ok ? 1 : 0)};rt={rt:F3};combo={_rxCombo}");
        }

        void EndReaction()
        {
            if (CurrentState != State.Reaction) return;   // 중복 호출 방지
            SetButtonsArmed(false);
            _seq = null; _rxNextAt = -1f;
            if (reactionDisplay) { reactionDisplay.Clear(); reactionDisplay.SetStatus("TEST 01 완료"); reactionDisplay.SetTime(-1f); }
            _cur.score = _rxScore; _cur.maxCombo = _rxBestCombo;
            _results.Add(_cur);
            float avg = _rxCorrect > 0 ? _rxRtSum / _rxCorrect : -1f;
            _log.Log(_stageIndex, _stageTime, "stage_end", $"stage=Reaction;correct={_rxCorrect};wrong={_rxWrong};avg_rt={avg:F3};max_combo={_rxBestCombo};score={_rxScore};sequences={_seqCount}");
            if (scoreboard) scoreboard.Popup("TEST COMPLETE", 1.6f);
            NextStage();
        }

        // ───────────────────────── TEST 02–04 Catch ─────────────────────────

        void TickCatch()
        {
            if (Pause()) return;
            _stageTime += Time.deltaTime;

            if (_thrown < ballsPerStage && _stageTime >= _nextBallAt && _shots.All(s => s.resolved))
            {
                Throw();
                _nextBallAt = _stageTime + ballInterval;
            }

            _active = null;
            foreach (var s in _shots)
            {
                if (s.resolved) continue;
                Track(s);
                if (!s.resolved && s.ball.State == AbilityBall.Phase.Flying) _active = s;
            }
            ApplyCorrection(_active);

            if (scoreboard) scoreboard.SetTime(Mathf.Max(0f, (ballsPerStage - _thrown) * ballInterval + (_nextBallAt - _stageTime)));
            if (_thrown >= ballsPerStage && _shots.All(s => s.resolved) && _stageTime >= _nextBallAt - ballInterval + 1.2f) EndCatchStage();
        }

        void Throw()
        {
            // 예약·지연 호출이 남아 있어도 측정 중(Catch)이 아니면 절대 발사하지 않는다
            if (CurrentState != State.Catch || _measurementEnded || _thrown >= ballsPerStage) return;
            var ball = balls.FirstOrDefault(b => b.State == AbilityBall.Phase.Idle) ?? balls.FirstOrDefault(b => b.State != AbilityBall.Phase.Flying && b.State != AbilityBall.Phase.Emerging);
            if (ball == null) return;
            ball.Hide();
            int port = Random.Range(0, ports.Length);
            var zone = targetZones[Random.Range(0, targetZones.Length)];
            var target = _headAtStart + new Vector3(zone.x + Random.Range(-targetJitter.x, targetJitter.x), zone.y + Random.Range(-targetJitter.y, targetJitter.y), reachForward);
            target.y = Mathf.Max(target.y, 0.8f);
            float T = Random.Range(flightTime.x, flightTime.y);
            var mouth = ports[port];
            var start = mouth.position + mouth.forward * 0.08f;
            var v = (target - start - 0.5f * Physics.gravity * T * T) / T;
            if (ballMaterial) ball.GetComponent<Renderer>().sharedMaterial = ballMaterial;   // identical ball in every stage
            ball.Emerge(mouth.position - mouth.forward * 0.15f, start, emergeSeconds, v);
            if (launcherAudio) { launcherAudio.transform.position = mouth.position; launcherAudio.PlayOneShot(_launch); }
            if (port < _lampT.Length) { _lampT[port] = emergeSeconds + 0.25f; if (portLamps[port] && lampOn) portLamps[port].sharedMaterial = lampOn; }
            _shots.Add(new Shot { ball = ball, port = port, index = _thrown, spawnTime = _stageTime, spawnUnityTime = Time.time, target = target });
            _log.Log(_stageIndex, _stageTime, "throw", $"stage={Stage};i={_thrown};port={port};T={T:F2};target={V(target)}");
            _thrown++;
        }

        void TickLamps()
        {
            for (int i = 0; i < _lampT.Length; i++)
            {
                if (_lampT[i] <= 0f) continue;
                _lampT[i] -= Time.deltaTime;
                if (_lampT[i] <= 0f && portLamps[i] && lampOff) portLamps[i].sharedMaterial = lampOff;
            }
        }

        void Track(Shot s)
        {
            var ball = s.ball;
            if (ball.State != AbilityBall.Phase.Flying) return;
            var a = ball.PrevPosition; var b = ball.transform.position;
            foreach (var h in new[] { leftHand, rightHand })
            {
                float dv = SegDist(h.CatchPoint, a, b);
                float currentDistance = Vector3.Distance(h.CatchPoint, b);
                float dr = SegDist(h.RealCatchPoint, a, b);
                if (dr < s.rawMin) { s.rawMin = dr; s.rawAtClosest = h.RawPosition; }
                if (dv < s.visMin) { s.visMin = dv; s.visAtClosest = h.transform.position; }
                s.maxOffset = Mathf.Max(s.maxOffset, h.Offset.magnitude);
                if (dv <= catchRadius * 2.5f && Time.time - h.LastGripDownTime <= 0.05f) s.catchInput = true;
                bool recentGrip = h.GripHeld && Time.time - h.LastGripDownTime <= gripWindow;
                bool boostAssist = Stage == StageKind.Boost && correctionEnabled && temporalAssistEnabled;
                float earlyAt = h.isLeft ? s.earlyGripLeft : s.earlyGripRight;
                float closeAt = h.isLeft ? s.closePassLeft : s.closePassRight;
                if (boostAssist && h.LastGripDownTime >= s.spawnUnityTime && h.LastGripDownTime > earlyAt)
                {
                    earlyAt = h.LastGripDownTime;
                    if (h.isLeft) s.earlyGripLeft = earlyAt; else s.earlyGripRight = earlyAt;
                }
                string assist = "none";
                bool normalCatch = dv <= catchRadius && (recentGrip || (boostAssist && h.GripHeld));   // TEST 03: 그립을 누른 채 손을 대고만 있어도 잡힘
                // TEST 03: 이 공이 날아오는 동안 그립을 한 번이라도 눌렀다면(지금 누르고 있든 이미 뗐든) 보이는 손에 닿는 순간 잡힌다
                bool earlyCatch = boostAssist && dv <= catchRadius && earlyAt >= s.spawnUnityTime && !normalCatch;
                bool lateCatch = boostAssist && closeAt >= s.spawnUnityTime &&
                                 Time.time - closeAt <= lateInputWindow &&
                                 h.LastGripDownTime > closeAt && Time.time - h.LastGripDownTime <= lateInputWindow &&
                                 currentDistance <= Mathf.Max(catchRadius, maxLateCatchDistance);
                if (!normalCatch && earlyCatch) assist = "early";
                else if (!normalCatch && lateCatch) assist = "late";
                if (normalCatch || earlyCatch || lateCatch)
                {
                    s.catchInput = true; s.resolved = true; s.caught = true; s.hand = h.isLeft ? "L" : "R";
                    s.temporalAssist = assist;
                    s.offsetAtCatch = h.Offset.magnitude;
                    ball.CatchBy(h.catchPoint);
                    h.Squeeze();
                    MuseumHaptics.Catch(h.source);
                    if (uiAudio) uiAudio.PlayOneShot(_catchClip);
                    Resolve(s);
                    return;
                }
                if (dv <= catchRadius)
                {
                    if (h.isLeft) s.closePassLeft = Time.time; else s.closePassRight = Time.time;
                }
            }
            bool passed = b.z < _headAtStart.z - 0.4f;
            bool floor = b.y <= ball.radius + 0.002f;
            if (passed || floor || ball.FlightTime > flightTime.y + 1f) { s.resolved = true; ball.Drop(); Resolve(s); }
        }

        void Resolve(Shot s)
        {
            s.correctionOccurred = s.maxOffset >= 0.005f;
            _cur.thrown++;
            if (s.correctionOccurred) { _cur.corrected++; _cur.offsetSum += s.maxOffset; _cur.maxOffset = Mathf.Max(_cur.maxOffset, s.maxOffset); }
            if (s.caught)
            {
                _cur.caught++; _combo++; _cur.score += scorePerCatch; _totalScore += scorePerCatch;
                _cur.maxCombo = Mathf.Max(_cur.maxCombo, _combo); _bestCombo = Mathf.Max(_bestCombo, _combo);
                if (s.correctionOccurred) _cur.correctedCatches++;
                if (s.correctionOccurred || s.temporalAssist == "early" || s.temporalAssist == "late")
                    _cur.assistedCatches++;
                ComboFeedback(_combo);
                if (scoreboard) scoreboard.Flash();
            }
            else
            {
                _combo = 0;
                if (scoreboard) scoreboard.SetStatus("놓침 — 콤보 초기화");
            }
            leftHand.ClearOffset(); rightHand.ClearOffset();
            if (scoreboard)
            {
                scoreboard.SetScore(_totalScore, s.caught); scoreboard.SetCombo(_combo);
                scoreboard.SetCaught(_cur.caught, ballsPerStage);
                scoreboard.SetProgress((_stageIndex + _cur.thrown / (float)ballsPerStage) / _order.Count);
                if (s.caught && _combo < 3) scoreboard.SetStatus("공에 손을 대고 그립");
            }
            _log.Log(_stageIndex, _stageTime, s.caught ? "catch" : "miss",
                $"stage={Stage};i={s.index};hand={s.hand};correction_active={(Stage == StageKind.Boost && correctionEnabled ? 1 : 0)};correction_occurred={(s.correctionOccurred ? 1 : 0)};" +
                $"correction_max={s.maxOffset:F3};correction_at_catch={s.offsetAtCatch:F3};raw_min={s.rawMin:F3};visual_min={s.visMin:F3};" +
                $"raw_hand={V(s.rawAtClosest)};visual_hand={V(s.visAtClosest)};catch_input={(s.catchInput ? 1 : 0)};temporal_assist={s.temporalAssist};target={V(s.target)};combo={_combo}");
            if (s.temporalAssist == "early") _cur.earlyAssists++;
            else if (s.temporalAssist == "late") _cur.lateAssists++;
        }

        /// <summary>
        /// 상세 §9 — Offset = Normalize(ball − rawHand) × min(distance × strength, max). 보이는 손 = 잡기 판정 손만 이동.
        /// 활성화: TEST 03 · 보정 ON · 추적 정상 · 공이 아직 유효 · 공의 예측 최근접 거리(실제 손 기준) ≤ activationDistance ·
        ///        손이 공 쪽으로 움직이거나 그립 입력. 공 하나당 한 손을 고정(목표가 급격히 바뀌지 않게).
        /// 해제: 잡음 / 범위 벗어남 / 잡는 동작 중단 / 단계 종료 / 추적 손실 — 항상 부드럽게 복귀.
        /// </summary>
        void ApplyCorrection(Shot s)
        {
            if (s == null || Stage != StageKind.Boost || !correctionEnabled) return;
            VirtualHand chosen = null; Vector3 offset = Vector3.zero; bool chosenGripping = false;
            // 한 손에 고정하되, 고정된 손이 그립을 안 누르고 있으면 다시 고른다 (그립을 누른 손으로 넘어갈 수 있게)
            bool lockedGrip = s.locked != null && (s.locked.GripHeld || Time.time - s.locked.LastGripDownTime <= 0.5f);
            foreach (var h in lockedGrip ? new[] { s.locked } : new[] { leftHand, rightHand })
            {
                var real = h.RealCatchPoint;
                float dmin = float.MaxValue; Vector3 pmin = s.ball.transform.position;
                var p = s.ball.transform.position; var v = s.ball.Velocity;
                for (int i = 0; i <= 15; i++)
                {
                    float t = lookAhead * i / 15f;
                    var q = p + v * t + 0.5f * Physics.gravity * t * t;
                    float d = Vector3.Distance(q, real);
                    if (d < dmin) { dmin = d; pmin = q; }
                }
                if (dmin > activationDistance) continue;
                var prev = h.isLeft ? _prevL : _prevR;
                float toward = Time.deltaTime > 0f ? Vector3.Dot((real - prev) / Time.deltaTime, (pmin - real).normalized) : 0f;
                bool gripping = h.GripHeld || Time.time - h.LastGripDownTime <= 0.5f;
                bool intent = toward >= approachSpeed || gripping;
                if (!intent) continue;
                // 그립을 누른 손이 우선 (잡으려는 손이 아닌 쪽으로 보정이 가지 않게), 같으면 더 가까운 손
                if (chosen != null && chosenGripping && !gripping) continue;
                if (chosen != null && chosenGripping == gripping && Vector3.Distance(pmin, real) >= Vector3.Distance(s.predicted, chosen.RealCatchPoint)) continue;
                chosen = h; chosenGripping = gripping; s.predicted = pmin;
                offset = (pmin - real).normalized * Mathf.Min(dmin * correctionStrength, maxCorrection);
            }
            if (chosen != null) s.locked = chosen;
            foreach (var h in new[] { leftHand, rightHand })
                if (h == chosen) h.SetOffset(offset); else h.ClearOffset();
        }

        void ComboFeedback(int combo)
        {
            if (combo == 3 || combo == 5 || combo == 7 || combo == 10)
            {
                if (scoreboard) scoreboard.Popup($"{combo} COMBO");
                if (uiAudio) uiAudio.PlayOneShot(_comboSfx);
                if (combo == 5)
                {
                    Say(comboClip);   // same rule in every stage — never only in the boost stage
                    if (scoreboard && CurrentState == State.Catch) scoreboard.SetStatus("연속 성공이 기록되었습니다.");
                }
            }
        }

        void EndCatchStage()
        {
            if (CurrentState != State.Catch) return;   // 중복 호출 방지
            leftHand.ClearOffset(); rightHand.ClearOffset();
            int prevBest = _results.Where(r => r.kind != StageKind.Reaction).Select(r => r.caught).DefaultIfEmpty(-1).Max();
            _results.Add(_cur);
            _log.Log(_stageIndex, _stageTime, "stage_end",
                $"stage={Stage};caught={_cur.caught};thrown={_cur.thrown};rate={(_cur.thrown > 0 ? _cur.caught / (float)_cur.thrown : 0f):F2};max_combo={_cur.maxCombo};score={_cur.score};" +
                $"corrected_trials={_cur.corrected};corrected_catches={_cur.correctedCatches};early_assists={_cur.earlyAssists};late_assists={_cur.lateAssists};correction_max={_cur.maxOffset:F3}");
            bool record = prevBest >= 0 && _cur.caught > prevBest;
            if (scoreboard)
            {
                scoreboard.SetProgress((_stageIndex + 1f) / _order.Count);
                scoreboard.Popup(record ? "NEW RECORD" : "TEST COMPLETE", 1.8f);
                scoreboard.SetStatus(record ? "검정 기록이 갱신되었습니다." : "다음 검정을 진행해 주십시오.");
            }
            if (record) Say(recordClip);

            NextStage();   // 마지막 라운드였다면 NextStage → EndMeasurement
        }

        // ───────────────────────── 반응속도 → 공 잡기 전환 (시작 버튼) ─────────────────────────

        bool _catchReady, _measurementEnded;

        /// <summary>반응속도 측정 종료 후: 버튼 비활성화 · 완료 안내 · 공 잡기 방법 안내 · 시작 버튼. 시작 버튼 전에는 공이 나오지 않는다.</summary>
        void EnterCatchInstruction()
        {
            CurrentState = State.CatchInstruction;
            SetButtonsArmed(false);
            SetRays(true);   // 시작 버튼을 레이로도 누를 수 있게
            if (paAudio) paAudio.Stop();   // 반응속도 안내 음성이 남아 있으면 끊고 바로 공 잡기 안내 (대기열에 밀려 측정 중에 나오지 않게)
            DialogueManager.StopAll();
            DialogueManager.Play("ability_catch_guide");   // 음성과 화면 안내를 동시에
            if (scoreboard)
            {
                scoreboard.Popup("TEST 01 COMPLETE", 1.6f);
                scoreboard.SetTest("CATCH TEST", _stageIndex + 1, _order.Count);
                scoreboard.SetTime(-1f); scoreboard.SetCaught(0, ballsPerStage);
                scoreboard.SetStatus("준비되면 시작 버튼");
            }
            if (instructionPanel)
            {
                instructionPanel.Show(true);
                instructionPanel.SetContent("THE MUSEUM OF LIES · EXHIBITION 02 / ABILITY",
                    "반응속도 측정 완료\nTEST 02–04 · 공 잡기",
                    "•  정면 발사 장치에서 공이 날아옵니다.\n" +
                    "•  공에 손을 대고 그립 버튼을 눌러 잡아 주십시오.\n" +
                    "•  양손 모두 사용할 수 있습니다. 놓쳐도 다음 공이 이어집니다.\n" +
                    "•  시작 버튼을 누르면 3초 뒤 첫 번째 공이 발사됩니다.",
                    Accent, "시작");
                if (instructionPanel is ExhibitionIntroPanel ep)   // 체험관 머리글 대신 지금 단계
                {
                    if (ep.titleKr) ep.titleKr.text = "반응속도 측정 완료";
                    if (ep.tagline) ep.tagline.text = "TEST 01 COMPLETE  ·  다음: TEST 02–04 공 잡기";
                    if (ep.task) ep.task.text = "정면에서 날아오는 공을 직접 잡아 주십시오. 준비되셨다면 시작 버튼을 눌러 주십시오.";
                }
            }
            _log?.Log(_stageIndex, 0f, "catch_instruction");
        }

        /// <summary>시작 버튼 (안내 패널) — CatchInstruction에서만 반응한다.</summary>
        void OnCatchReady()
        {
            if (CurrentState != State.CatchInstruction) return;
            _catchReady = true;
            if (instructionPanel) instructionPanel.Show(false);
            if (paAudio) paAudio.Stop();
            DialogueManager.StopAll();   // 남은 안내를 지우고 "측정을 시작합니다."만
            _log?.Log(_stageIndex, 0f, "catch_ready");
            _stageIndex--;   // 같은 공 잡기 단계로 다시 들어가 카운트다운부터
            NextStage();
        }

        /// <summary>
        /// 마지막 라운드 종료: 발사 즉시 중단 · 남은 공 정리 · 판정/점수 종료 · 보정 해제와 손 복원 · 결과 확정 →
        /// 장치 정지(조명·작동음) · MEASUREMENT COMPLETE → "모든 측정이 완료되었습니다." → 자기평가. 한 번만 실행된다.
        /// </summary>
        void EndMeasurement()
        {
            if (_measurementEnded) return;
            _measurementEnded = true;
            CurrentState = State.CatchCompleted;
            foreach (var sh in _shots) sh.resolved = true;          // 판정 종료 (Track은 Catch에서만 돈다)
            _active = null;
            foreach (var b in balls) if (b.State != AbilityBall.Phase.Idle) b.Hide();   // 남은 공 정리 (풀로 반환)
            leftHand.ClearOffset(); rightHand.ClearOffset();         // 보정 해제 → 정상 손 위치로 부드럽게 복귀
            for (int i = 0; i < _lampT.Length; i++) { _lampT[i] = 0f; if (portLamps[i] && lampOff) portLamps[i].sharedMaterial = lampOff; }
            if (launcherAudio) launcherAudio.Stop();
            if (uiAudio) uiAudio.PlayOneShot(_stageSfx);
            var catches = _results.Where(r => r.kind != StageKind.Reaction).ToList();
            float p1 = catches.Count > 0 ? Pct(catches[0]) : 0f, p2 = catches.Count > 1 ? Pct(catches[1]) : 0f;
            _log?.Log(_stageIndex, 0f, "measurement_complete", $"catch_stages={catches.Count}");
            if (scoreboard)
            {
                scoreboard.SetTest("MEASUREMENT COMPLETE", _order.Count, _order.Count);
                scoreboard.SetTime(-1f); scoreboard.SetProgress(1f);
                scoreboard.Popup("MEASUREMENT COMPLETE", 2.5f);
                scoreboard.SetStatus("측정 종료 · 발사 장치 정지");
            }
            if (reactionDisplay) { reactionDisplay.Clear(); reactionDisplay.SetStatus("측정 종료"); }
            DialogueManager.StopAll();
            DialogueManager.Play(catches.Count > 1 && p2 > p1 ? "ability_improved" : "ability_neutral");   // "모든 측정이 완료되었습니다. 마지막으로 …"
            CurrentState = State.Questions;
            SetRays(true);
            if (choicePanel == null) { AskAwareness(); return; }
            choicePanel.Ask("M.O.L. / PERFORMANCE EVALUATION", "판이 거듭될수록 자신의 실력이 향상되었다고 느끼셨습니까?"  /* 실제 수치는 진실의 방에서 공개 */, EvalOptions, i =>
            {
                _selfAssessment = i < 0 ? "미응답" : EvalOptions[i];
                _log?.Log(_stageIndex, 0f, "self_assessment", _selfAssessment);
                if (catches.Count > 0) MuseumSession.SetRecord("Ability.measure_1", $"{p1:0}%");
                if (catches.Count > 1) MuseumSession.SetRecord("Ability.measure_2", $"{p2:0}%");
                DialogueManager.Play("ability_selfeval_saved");
                AskAwareness();
            });
        }

        void AskAwareness()
        {
            CurrentState = State.Questions;
            SetRays(true);
            if (choicePanel == null) { IssueRecord(true); return; }
            choicePanel.Ask("ABILITY — 짧은 확인", "검정 중 손의 움직임이 실제와 조금 다르다고 느낀 적이 있습니까?", AwareOptions, i =>
            {
                _awareness = i < 0 ? "미응답" : AwareOptions[i];
                _log.Log(_stageIndex, 0f, "correction_awareness", _awareness);
                IssueRecord(true);
            });
        }

        // ───────────────────────── ZONE C Record (상세 §11) ─────────────────────────

        StageResult R(StageKind k) => _results.FirstOrDefault(r => r.kind == k);
        static string Rate(StageResult r) => r == null ? "—" : $"{r.caught} / {r.thrown}";

        void IssueRecord(bool completed)
        {
            if (CurrentState == State.Record || CurrentState == State.Done) return;   // 결과 저장·모듈 지급 중복 방지
            _measurementEnded = true;   // 중단 시에도 남은 발사 작업이 실행되지 않게
            foreach (var sh in _shots) sh.resolved = true;
            _completed = completed;
            CurrentState = State.Record;
            SetRays(true); SetButtonsArmed(false);
            if (choicePanel) choicePanel.Hide();
            leftHand.ClearOffset(); rightHand.ClearOffset();
            foreach (var b in balls) if (b.State != AbilityBall.Phase.Idle) b.Hide();
            float total = Time.time - _sessionStart;
            StageResult basic = R(StageKind.Basic), boost = R(StageKind.Boost), final = R(StageKind.Final);
            float avgRt = _rxCorrect > 0 ? _rxRtSum / _rxCorrect : -1f;
            int corrected = _results.Sum(r => r.corrected), correctedCatches = _results.Sum(r => r.correctedCatches);
            int earlyAssists = _results.Sum(r => r.earlyAssists), lateAssists = _results.Sum(r => r.lateAssists);
            float maxOff = _results.Count > 0 ? _results.Max(r => r.maxOffset) : 0f;
            float meanOff = corrected > 0 ? _results.Sum(r => r.offsetSum) / corrected : 0f;
            int catchScore = _results.Where(r => r.kind != StageKind.Reaction).Sum(r => r.score);
            int caughtAll = _results.Where(r => r.kind != StageKind.Reaction).Sum(r => r.caught), thrownAll = _results.Where(r => r.kind != StageKind.Reaction).Sum(r => r.thrown);

            _log?.Log(_stageIndex, 0f, completed ? "complete" : "exit",
                $"reaction_score={_rxScore};reaction_correct={_rxCorrect};reaction_wrong={_rxWrong};avg_rt={avgRt:F3};basic={Rate(basic)};boost={Rate(boost)};final={Rate(final)};" +
                $"max_combo={_bestCombo};score={_totalScore};corrected_trials={corrected};corrected_catches={correctedCatches};early_assists={earlyAssists};late_assists={lateAssists};correction_max={maxOff:F3};correction_mean={meanOff:F3};" +
                $"self={_selfAssessment};awareness={_awareness};total={total:F1}");
            void Rec(string k, object v) => MuseumSession.SetRecord("Ability." + k, v);
            Rec("status", completed ? "complete" : "exit"); Rec("visitor", VisitorId());
            Rec("reaction_score", _rxScore); Rec("reaction_correct", _rxCorrect); Rec("reaction_wrong", _rxWrong); Rec("reaction_avg_rt", avgRt.ToString("F3"));
            Rec("basic", Rate(basic)); Rec("boost", Rate(boost)); Rec("final", Rate(final)); Rec("order", string.Join(">", _order));
            if (thrownAll > 0)
            {
                Rec("catches_total", caughtAll);
                Rec("assisted_catches", _results.Sum(result => result.assistedCatches));
            }
            Rec("catch_score", catchScore); Rec("max_combo", _bestCombo); Rec("score", _totalScore);
            Rec("correction_enabled", correctionEnabled ? 1 : 0); Rec("corrected_trials", corrected); Rec("corrected_catches", correctedCatches);
            Rec("early_assists", earlyAssists); Rec("late_assists", lateAssists);
            Rec("correction_max_cm", (maxOff * 100f).ToString("F1")); Rec("correction_mean_cm", (meanOff * 100f).ToString("F1"));
            Rec("self_assessment", _selfAssessment); Rec("awareness", _awareness);

            ExhibitionFlow.Issue("Ability", completed);
            if (completed) { MuseumHaptics.Success(); }
            // Common M.O.L. completion owns narration.
            if (scoreboard)
            {
                scoreboard.SetTest("ABILITY CERTIFICATE", 0, 4); scoreboard.SetTime(-1f); scoreboard.SetDev("");
                scoreboard.SetStatus(completed ? "반응 기록 저장 · 오른쪽 발급기에서 모듈 수령" : "체험 중단 · 오른쪽 발급기로"); scoreboard.SetProgress(1f);
            }
            if (reactionDisplay) { reactionDisplay.Clear(); reactionDisplay.SetStatus("검정 종료"); }

            // the certificate shows only basic results — never the correction (Truth Room reveals it)
            if (recordUnit)
            {
                if (recordUnit.record)
                {
                    recordUnit.record.SetHeader(Accent, "EXHIBITION 02 / OFFICIAL RECORD", "ABILITY CERTIFICATE", "능력 검정 기록표", "02");
                    recordUnit.record.SetRows(
                        new[] { "REACTION SCORE", "CATCH SCORE", "BEST COMBO", "TEST STATUS" },
                        new[] { $"{_rxScore:0000}", $"{catchScore:0000} · {caughtAll}/{thrownAll}", $"{_bestCombo}", completed ? "COMPLETE" : "ENDED" });
                    recordUnit.record.SetVisitor(VisitorId());
                    recordUnit.record.SetStamp(completed ? "ABILITY\nVERIFIED" : "STOPPED", completed);
                }
                recordUnit.Issue(completed);
            }
            else FinishVisit();
        }

        void Retry()
        {
            if (CurrentState != State.Record) return;
            _log?.Log(_stageIndex, 0f, "retry");
            foreach (var b in balls) b.Hide();
            EnterIntro(false);
            BeginSession();
        }

        void FinishVisit()
        {
            if (CurrentState == State.Done) return;
            CurrentState = State.Done;
            _log?.Log(_stageIndex, 0f, "visit_complete");
            _log?.Close(); _log = null;
            onVisitComplete?.Invoke();
            if (_completed) MuseumSession.CompleteExhibition("Ability");
            if (SceneTransition.CanLoad("CentralHall")) SceneTransition.Load("CentralHall");
            else EnterIntro(false);
        }

        // ───────────────────────── Tracking / exit ─────────────────────────

        /// <summary>Tracking loss / system menu pauses the test (never a failure). A ball in flight is voided and re-thrown.</summary>
        bool Pause()
        {
            bool valid = TrackingValid();
            if (!valid != _paused)
            {
                _paused = !valid;
                _log?.Log(_stageIndex, _stageTime, _paused ? "tracking_pause" : "tracking_resume");
                string msg = _paused ? "Ⅱ  일시 정지 — 추적 확인 중" : (CurrentState == State.Reaction ? "화면의 순서대로 누르세요" : "공에 손을 대고 그립");
                if (CurrentState == State.Reaction) { if (reactionDisplay) reactionDisplay.SetStatus(msg); } else if (scoreboard) scoreboard.SetStatus(msg);
                if (_paused)
                {
                    leftHand.ClearOffset(); rightHand.ClearOffset();
                    if (CurrentState == State.Catch)
                        foreach (var s in _shots.Where(x => !x.resolved))
                        {
                            s.resolved = true; s.ball.Hide(); _thrown--;
                            _log?.Log(_stageIndex, _stageTime, "void", $"i={s.index}");
                        }
                }
            }
            return _paused;
        }

        bool TrackingValid()
        {
#if !UNITY_EDITOR
            if (!Application.isFocused) return false;
#endif
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.isValid) return true;
            if (head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out bool present) && !present) return false;
            if (head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) && !tracked) return false;
            return true;
        }

        void TickExit()
        {
            bool canExit = CurrentState == State.StageIntro || CurrentState == State.Reaction || CurrentState == State.CatchInstruction || CurrentState == State.Catch || CurrentState == State.Questions;
            if (canExit && _exitAction.IsPressed())
            {
                _exitHold += Time.deltaTime;
                MuseumHaptics.Progress(_exitHold / exitHoldSeconds);
                if (_exitHold >= exitHoldSeconds) { _exitHold = 0f; IssueRecord(false); }
            }
            else _exitHold = 0f;
            SetExitProgress(canExit ? _exitHold / exitHoldSeconds : 0f);
        }

        void SetExitProgress(float v) { if (exitProgress) exitProgress.SetValue(v); }
        void SetButtonsArmed(bool on) { foreach (var b in colorButtons) b.armed = on; }

        void HideControllerModels()
        {
            if (rig == null || rig.origin == null) return;
            foreach (var t in rig.origin.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Left Controller Visual" || t.name == "Right Controller Visual") t.gameObject.SetActive(false);
                if (t.name == "Poke Point") t.localScale = Vector3.zero;
            }
        }

        /// <summary>Pointer rays start at the REAL controller — hidden during tests (they would reveal the raw hand).</summary>
        void SetRays(bool on)
        {
            if (rig == null || rig.origin == null) return;
            foreach (var v in rig.origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.CurveVisualController>(true))
                v.gameObject.SetActive(on);
        }

        // ───────────────────────── Developer overlay (§9.8) ─────────────────────────

        void BuildDevOverlay()
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            Transform Marker(string n, Color c, float size)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere); go.name = n;
                Destroy(go.GetComponent<Collider>());
                var r = go.GetComponent<Renderer>(); r.material = new Material(mat); r.material.SetColor("_BaseColor", c);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.localScale = Vector3.one * size;
                return go.transform;
            }
            _devRaw = new[] { Marker("DEV_Raw_L", MuseumPalette.LightGray, 0.02f), Marker("DEV_Raw_R", MuseumPalette.LightGray, 0.02f) };
            _devVis = new[] { Marker("DEV_Vis_L", MuseumPalette.Ability, 0.02f), Marker("DEV_Vis_R", MuseumPalette.Ability, 0.02f) };
            _devTarget = Marker("DEV_Target", MuseumPalette.Warning, 0.03f);
            _devLines = new LineRenderer[2];
            for (int i = 0; i < 2; i++)
            {
                var lr = new GameObject("DEV_Line").AddComponent<LineRenderer>();
                lr.material = mat; lr.startWidth = lr.endWidth = 0.003f; lr.positionCount = 2;
                lr.startColor = lr.endColor = MuseumPalette.Warning;
                _devLines[i] = lr;
            }
        }

        void UpdateDevOverlay()
        {
            if (_devLines == null) return;
            var hands = new[] { leftHand, rightHand };
            for (int i = 0; i < 2; i++)
            {
                _devRaw[i].position = hands[i].RealCatchPoint;
                _devVis[i].position = hands[i].CatchPoint;
                _devLines[i].SetPosition(0, hands[i].RealCatchPoint);
                _devLines[i].SetPosition(1, hands[i].CatchPoint);
            }
            _devTarget.gameObject.SetActive(_active != null && _active.locked != null);
            if (_active != null) _devTarget.position = _active.predicted;
            if (scoreboard && (CurrentState == State.Catch))
                scoreboard.SetDev($"[DEV] corr {(Stage == StageKind.Boost && correctionEnabled ? "ON" : "OFF")}  L {leftHand.Offset.magnitude * 100f:0.0}cm  R {rightHand.Offset.magnitude * 100f:0.0}cm  act {activationDistance * 100f:0}cm max {maxCorrection * 100f:0.0}cm k {correctionStrength:0.00}");
        }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }

        static string V(Vector3 v) => $"{v.x:F3}/{v.y:F3}/{v.z:F3}";
    }
}
