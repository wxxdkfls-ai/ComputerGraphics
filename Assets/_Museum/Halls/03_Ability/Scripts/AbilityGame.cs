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
    /// 03. 내 손이 먼저 알고 있었다 — THE ABILITY DEPARTMENT (기획서 03)
    /// TEST 01 반응 검정(컬러 버튼) → 02 기본 공 잡기 → 03 능력 향상(가상 손 제한 보정) → 자기평가 → 04 최종 검정(보정 없음) → 기록표.
    /// 원안 규칙: 공의 궤적·크기·판정 범위·점수는 모든 단계에서 같다. 바뀌는 것은 "보이는 손(=잡기 판정 손)"의 위치뿐.
    /// 보정은 실제 손이 이미 공 가까이 와 있고, 잡으려는 움직임/입력이 있을 때만, 최대 수 cm 이내로, 부드럽게.
    /// 보정 사실은 체험 중 공개하지 않는다 (진실의 방에서 공개).
    /// </summary>
    public class AbilityGame : MonoBehaviour
    {
        public enum State { Intro, StageIntro, Reaction, Catch, Questions, Result }
        public enum StageKind { Reaction, Basic, Boost, Final }
        public enum Mode { Exhibit, Research }

        [Header("Mode")]
        [Tooltip("Exhibit: Basic → Boost → Final. Research: Basic/Boost order counterbalanced at random (logged)")]
        public Mode mode = Mode.Exhibit;
        [Tooltip("Developer test: show correction state on the display")]
        public bool devMode = false;

        [Header("TEST 01 Reaction")]
        public float reactionSeconds = 20f;
        public int scorePerCorrect = 100;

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

        [Header("Hand correction (TEST 03 only) — 기획서 §9.2 초기 제안")]
        [Tooltip("Correction only when the ball's predicted closest approach to the REAL hand is within this (m)")]
        public float activationDistance = 0.14f;
        [Tooltip("Max visible-hand offset (m)")]
        public float maxCorrection = 0.045f;
        [Range(0f, 1f)] public float correctionStrength = 1f;
        [Tooltip("Look-ahead for the closest approach (s)")]
        public float lookAhead = 0.3f;
        [Tooltip("Hand speed toward the ball that counts as a reaching movement (m/s)")]
        public float approachSpeed = 0.05f;

        [Header("Flow")]
        public float stageIntroSeconds = 3f;
        public float exitHoldSeconds = 2f;

        [Header("Refs")]
        public XRRig rig;
        public VirtualHand leftHand, rightHand;
        public ConsoleButton[] colorButtons;      // 0 red, 1 yellow, 2 green, 3 blue
        public Color[] colorButtonColors;
        public TargetDisplay targetDisplay;
        public Transform[] ports;
        public Material[] ballMaterials;
        public Color[] ballColors;
        public AbilityBall[] balls;
        public Scoreboard scoreboard;
        public InstructionPanel instructionPanel;
        public ResultPanel resultPanel;
        public ChoicePanel choicePanel;
        public MuseumProgressBar exitProgress;
        public AudioSource uiAudio, launcherAudio, paAudio;
        public AudioClip welcomeClip, comboClip, recordClip, nextClip, completeClip;

        [Header("Events")]
        public UnityEvent onVisitComplete;

        public State CurrentState { get; private set; } = State.Intro;
        static Color Accent => MuseumPalette.Ability;

        class Shot
        {
            public AbilityBall ball; public int port, index; public float spawnTime; public Vector3 target;
            public float rawMin = 99f, visMin = 99f, maxOffset, offsetAtCatch; public bool correctionOccurred, catchInput;
            public bool resolved, caught, voided; public string hand = ""; public Vector3 rawAtClosest, visAtClosest;
        }

        class StageResult { public StageKind kind; public int caught, thrown, score, maxCombo, corrected, correctedCatches; public float maxOffset, offsetSum; }

        readonly List<StageKind> _order = new List<StageKind>();
        int _stageIndex = -1;
        StageKind Stage => _order[_stageIndex];
        readonly List<StageResult> _results = new List<StageResult>();
        StageResult _cur;

        ExperimentLogger _log;
        float _stageTime, _introT, _sessionStart, _exitHold, _nextBallAt;
        int _thrown, _combo, _bestCombo, _totalScore, _lastIntroCount;
        bool _paused;
        readonly List<Shot> _shots = new List<Shot>();
        Vector3 _headAtStart, _prevL, _prevR;
        // reaction
        int _target = -1, _rxCorrect, _rxWrong, _rxScore, _rxBestCombo, _rxCombo; float _rxShownAt, _rxRtSum, _rxNextAt = -1f;
        string _selfAssessment = "—", _awareness = "—";
        InputAction _exitAction;
        AudioClip _launch, _catchClip, _beep, _go, _correct, _wrong, _comboSfx, _stageSfx, _issue;

        static readonly string[] SelfOptions = { "많이 좋아졌다", "조금 좋아졌다", "비슷하다", "조금 나빠졌다", "많이 나빠졌다" };
        static readonly string[] AwareOptions = { "예", "아니오", "잘 모르겠다" };
        static readonly string[] ColorNames = { "빨강", "노랑", "초록", "파랑" };

        void Awake()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            _launch = AbilitySfx.Launch(); _catchClip = AbilitySfx.Catch(); _beep = AbilitySfx.Beep(false); _go = AbilitySfx.Beep(true);
            _correct = AbilitySfx.Correct(); _wrong = AbilitySfx.Wrong(); _comboSfx = AbilitySfx.Combo(); _stageSfx = AbilitySfx.Stage(); _issue = ProceduralSfx.Success();
            _exitAction = new InputAction("Exit", InputActionType.Button);
            _exitAction.AddBinding("<XRController>{LeftHand}/secondaryButton");
            _exitAction.AddBinding("<XRController>{RightHand}/secondaryButton");
            _exitAction.AddBinding("<Keyboard>/escape");
        }
        void OnEnable() { _exitAction.Enable(); }
        void OnDisable() { _exitAction.Disable(); }
        void OnDestroy() { _log?.Close(); _exitAction?.Dispose(); }

        void Start()
        {
            HideControllerModels();
            if (instructionPanel && instructionPanel.primaryButton) instructionPanel.primaryButton.Button.onClick.AddListener(BeginSession);
            if (resultPanel)
            {
                if (resultPanel.secondaryButton) resultPanel.secondaryButton.Button.onClick.AddListener(Retry);
                if (resultPanel.primaryButton) resultPanel.primaryButton.Button.onClick.AddListener(FinishVisit);
            }
            foreach (var b in colorButtons) b.Pressed += OnColorButton;
            foreach (var b in balls) b.Hide();
            EnterIntro(true);
        }

        void Say(AudioClip c) { if (paAudio && c) { paAudio.Stop(); paAudio.clip = c; paAudio.Play(); } }

        // ───────────────────────── Intro ─────────────────────────

        void EnterIntro(bool first)
        {
            CurrentState = State.Intro;
            SetRays(true);
            SetButtonsArmed(false);
            if (resultPanel) resultPanel.Show(false);
            if (choicePanel) choicePanel.Hide();
            if (instructionPanel)
            {
                instructionPanel.Show(true);
                instructionPanel.SetContent(
                    "THE MUSEUM OF LIES · EXHIBITION 03 / ABILITY",
                    "THE ABILITY DEPARTMENT\n귀하의 능력을 검정합니다",
                    "•  TEST 01  반응 검정 — 화면에 나온 색·번호의 버튼을 손가락으로 누르세요.\n" +
                    "•  TEST 02–04  공 잡기 검정 — 날아오는 공에 손을 대고 그립 버튼을 쥐면 잡힙니다.\n" +
                    "•  연속 성공하면 콤보가 쌓입니다. 점수와 관계없이 모든 검정을 완료할 수 있습니다.\n" +
                    "•  언제든 B 또는 Y 버튼을 2초간 누르면 나갈 수 있습니다.",
                    Accent, "검정 시작");
            }
            if (scoreboard)
            {
                scoreboard.SetTest("ABILITY TEST", 0, 4); scoreboard.SetTime(-1f); scoreboard.SetScore(0); scoreboard.SetCombo(0);
                scoreboard.SetCount(""); scoreboard.SetStatus("검정 접수 대기"); scoreboard.ResetDots(0); scoreboard.SetDev("");
            }
            if (targetDisplay) targetDisplay.Clear("REACTION TEST");
            if (first) Say(welcomeClip);
            SetExitProgress(0f);
        }

        void BeginSession()
        {
            if (CurrentState != State.Intro) return;
            _log?.Close();
            _order.Clear();
            _order.Add(StageKind.Reaction);
            bool boostFirst = mode == Mode.Research && Random.value < 0.5f;
            _order.AddRange(boostFirst ? new[] { StageKind.Boost, StageKind.Basic } : new[] { StageKind.Basic, StageKind.Boost });
            _order.Add(StageKind.Final);
            _log = new ExperimentLogger("Ability", mode == Mode.Research ? (boostFirst ? "Research_BA" : "Research_AB") : "Exhibit");
            _results.Clear(); _totalScore = 0; _bestCombo = 0; _selfAssessment = _awareness = "—";
            _rxCorrect = _rxWrong = _rxScore = _rxBestCombo = 0; _rxRtSum = 0f;
            _sessionStart = Time.time;
            if (instructionPanel) instructionPanel.Show(false);
            string pid = MuseumSession.Started ? MuseumSession.VisitId : _log.SessionId;
            _log.Log(0, 0f, "session_start", $"participant={pid};mode={mode};order={string.Join(">", _order)};catchRadius={catchRadius};gripWindow={gripWindow};activation={activationDistance};maxCorrection={maxCorrection};strength={correctionStrength}");
            _stageIndex = -1;
            NextStage();
        }

        void NextStage()
        {
            _stageIndex++;
            if (_stageIndex >= _order.Count) { AskAwareness(); return; }
            CurrentState = State.StageIntro;
            _introT = stageIntroSeconds; _lastIntroCount = -1;
            SetRays(false);
            SetButtonsArmed(false);
            if (uiAudio) uiAudio.PlayOneShot(_stageSfx);
            if (_stageIndex > 0) Say(nextClip);
            var k = Stage;
            _cur = new StageResult { kind = k };
            _combo = 0;
            if (scoreboard)
            {
                scoreboard.SetTest(k == StageKind.Reaction ? "REACTION TEST" : "CATCH TEST", _stageIndex + 1, _order.Count);
                scoreboard.SetTime(k == StageKind.Reaction ? reactionSeconds : ballsPerStage * ballInterval);
                scoreboard.SetScore(_totalScore); scoreboard.SetCombo(0);
                scoreboard.SetCount(k == StageKind.Reaction ? "" : $"0 / {ballsPerStage}");
                scoreboard.ResetDots(k == StageKind.Reaction ? 0 : ballsPerStage);
                scoreboard.SetDev(devMode ? $"[DEV] stage={k} correction={(k == StageKind.Boost ? "ON" : "OFF")}" : "");
            }
            if (targetDisplay) targetDisplay.Clear(k == StageKind.Reaction ? "곧 시작합니다" : "");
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
            if (rig) { if (rig.leftHand) _prevL = leftHand.RealCatchPoint; if (rig.rightHand) _prevR = rightHand.RealCatchPoint; }
        }

        void TickStageIntro()
        {
            _introT -= Time.deltaTime;
            int n = Mathf.CeilToInt(_introT);
            if (n != _lastIntroCount && n > 0)
            {
                _lastIntroCount = n;
                if (n <= 3 && uiAudio) uiAudio.PlayOneShot(_beep);
                if (scoreboard) scoreboard.SetStatus(n.ToString());
            }
            if (_introT > 0f) return;
            if (uiAudio) uiAudio.PlayOneShot(_go);
            _stageTime = 0f;
            _headAtStart = rig && rig.head ? rig.head.position : new Vector3(0, 1.6f, 0);
            _log.Log(_stageIndex, 0f, "stage_start", $"stage={Stage};head={V(_headAtStart)}");
            if (Stage == StageKind.Reaction)
            {
                CurrentState = State.Reaction;
                SetButtonsArmed(true);
                if (scoreboard) scoreboard.SetStatus("표시된 버튼을 누르세요");
                NewTarget();
            }
            else
            {
                CurrentState = State.Catch;
                _thrown = 0; _shots.Clear(); _nextBallAt = 0.3f;
                if (scoreboard) scoreboard.SetStatus("공을 잡으세요 — 손을 대고 그립");
            }
        }

        // ───────────────────────── TEST 01 Reaction ─────────────────────────

        void NewTarget()
        {
            int t;
            do t = Random.Range(0, colorButtons.Length); while (t == _target && colorButtons.Length > 1);
            _target = t; _rxShownAt = _stageTime;
            if (targetDisplay) targetDisplay.Show(colorButtonColors[t], t + 1, $"{ColorNames[t]} · {t + 1}번");
        }

        void TickReaction()
        {
            if (Pause()) return;
            _stageTime += Time.deltaTime;
            if (_rxNextAt >= 0f && _stageTime >= _rxNextAt) { _rxNextAt = -1f; NewTarget(); }
            if (scoreboard) scoreboard.SetTime(reactionSeconds - _stageTime);
            if (_stageTime >= reactionSeconds) EndReaction();
        }

        void OnColorButton(ConsoleButton b)
        {
            if (CurrentState != State.Reaction || _paused || _rxNextAt >= 0f) return;
            float rt = _stageTime - _rxShownAt;
            bool ok = b.index == _target;
            if (ok)
            {
                _rxCorrect++; _rxCombo++; _rxRtSum += rt; _rxScore += scorePerCorrect; _totalScore += scorePerCorrect;
                _rxBestCombo = Mathf.Max(_rxBestCombo, _rxCombo); _bestCombo = Mathf.Max(_bestCombo, _rxCombo);
                b.Flash();
                if (uiAudio) uiAudio.PlayOneShot(_correct);
                if (targetDisplay) targetDisplay.SetCaption("✓  정답");
                ComboFeedback(_rxCombo);
                _rxNextAt = _stageTime + 0.25f;
            }
            else
            {
                _rxWrong++; _rxCombo = 0;
                if (uiAudio) uiAudio.PlayOneShot(_wrong);
                if (targetDisplay) targetDisplay.SetCaption($"✕  오답 — {ColorNames[_target]} · {_target + 1}번");
            }
            if (scoreboard) { scoreboard.SetScore(_totalScore); scoreboard.SetCombo(_rxCombo); }
            _log.Log(_stageIndex, _stageTime, "button", $"target={_target};pressed={b.index};correct={(ok ? 1 : 0)};rt={rt:F3};combo={_rxCombo}");
        }

        void EndReaction()
        {
            SetButtonsArmed(false);
            _cur.score = _rxScore; _cur.maxCombo = _rxBestCombo;
            _results.Add(_cur);
            if (targetDisplay) targetDisplay.Clear("REACTION TEST 완료");
            float avg = _rxCorrect > 0 ? _rxRtSum / _rxCorrect : -1f;
            _log.Log(_stageIndex, _stageTime, "stage_end", $"stage=Reaction;correct={_rxCorrect};wrong={_rxWrong};avg_rt={avg:F3};max_combo={_rxBestCombo};score={_rxScore}");
            if (scoreboard) scoreboard.SetStatus($"정답 {_rxCorrect} · 오답 {_rxWrong}");
            NextStage();
        }

        // ───────────────────────── TEST 02–04 Catch ─────────────────────────

        void TickCatch()
        {
            if (Pause()) return;
            _stageTime += Time.deltaTime;

            if (_thrown < ballsPerStage && _stageTime >= _nextBallAt && !_shots.Any(s => !s.resolved))
            {
                Throw();
                _nextBallAt = _stageTime + ballInterval;
            }

            Shot active = null;
            foreach (var s in _shots)
            {
                if (s.resolved) continue;
                Track(s);
                if (!s.resolved && s.ball.State == AbilityBall.Phase.Flying) active = s;
            }
            ApplyCorrection(active);

            if (scoreboard) scoreboard.SetTime(Mathf.Max(0f, (ballsPerStage - _thrown) * ballInterval + (_nextBallAt - _stageTime)));
            if (_thrown >= ballsPerStage && _shots.All(s => s.resolved) && _stageTime >= _nextBallAt - ballInterval + 1.2f) EndCatchStage();
        }

        void Throw()
        {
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
            ball.GetComponent<Renderer>().sharedMaterial = ballMaterials[port];
            ball.Emerge(mouth.position - mouth.forward * 0.15f, start, emergeSeconds, v);
            if (launcherAudio) { launcherAudio.transform.position = mouth.position; launcherAudio.PlayOneShot(_launch); }
            var s = new Shot { ball = ball, port = port, index = _thrown, spawnTime = _stageTime, target = target };
            _shots.Add(s);
            if (scoreboard) scoreboard.HighlightDot(_thrown);
            _log.Log(_stageIndex, _stageTime, "throw", $"stage={Stage};i={_thrown};port={port};T={T:F2};target={V(target)}");
            _thrown++;
        }

        void Track(Shot s)
        {
            var ball = s.ball;
            if (ball.State != AbilityBall.Phase.Flying) return;
            var a = ball.PrevPosition; var b = ball.transform.position;
            foreach (var h in new[] { leftHand, rightHand })
            {
                float dv = SegDist(h.CatchPoint, a, b, out _);
                float dr = SegDist(h.RealCatchPoint, a, b, out _);
                if (dr < s.rawMin) { s.rawMin = dr; s.rawAtClosest = h.RawPosition; }
                if (dv < s.visMin) { s.visMin = dv; s.visAtClosest = h.transform.position; }
                s.maxOffset = Mathf.Max(s.maxOffset, h.Offset.magnitude);
                bool recentGrip = h.GripHeld && Time.time - h.LastGripDownTime <= gripWindow;
                if (dv <= catchRadius * 2.5f && Time.time - h.LastGripDownTime <= 0.05f) s.catchInput = true;
                if (dv <= catchRadius && recentGrip)
                {
                    s.catchInput = true;
                    s.resolved = true; s.caught = true; s.hand = h.isLeft ? "L" : "R";
                    s.offsetAtCatch = h.Offset.magnitude;
                    ball.CatchBy(h.catchPoint);
                    h.Squeeze();
                    MuseumHaptics.Catch(h.source);
                    if (uiAudio) uiAudio.PlayOneShot(_catchClip);
                    Resolve(s);
                    return;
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
                ComboFeedback(_combo);
            }
            else _combo = 0;
            leftHand.ClearOffset(); rightHand.ClearOffset();
            if (scoreboard)
            {
                scoreboard.MarkDot(s.index, s.caught, ballColors[s.port]);
                scoreboard.SetScore(_totalScore); scoreboard.SetCombo(_combo);
                scoreboard.SetCount($"{_cur.caught} / {ballsPerStage}");
            }
            _log.Log(_stageIndex, _stageTime, s.caught ? "catch" : "miss",
                $"stage={Stage};i={s.index};hand={s.hand};correction_active={(Stage == StageKind.Boost ? 1 : 0)};correction_occurred={(s.correctionOccurred ? 1 : 0)};" +
                $"correction_max={s.maxOffset:F3};correction_at_catch={s.offsetAtCatch:F3};raw_min={s.rawMin:F3};visual_min={s.visMin:F3};" +
                $"raw_hand={V(s.rawAtClosest)};visual_hand={V(s.visAtClosest)};catch_input={(s.catchInput ? 1 : 0)};target={V(s.target)};combo={_combo}");
        }

        /// <summary>
        /// 기획서 §9 — 보이는 손(=잡기 판정 손)만 공 쪽으로 제한적으로 이동. 실제 추적·공 궤적·판정 범위는 그대로.
        /// 조건: TEST 03, 공이 비행 중, 실제 손에 대한 공의 예측 최근접 거리 ≤ activationDistance, 곧(lookAhead 이내) 지나감,
        ///       손이 공 쪽으로 움직이거나 그립 입력이 있음. 오프셋 ≤ maxCorrection.
        /// </summary>
        void ApplyCorrection(Shot s)
        {
            if (s == null || Stage != StageKind.Boost) return;
            VirtualHand best = null; Vector3 bestOffset = Vector3.zero; float bestD = float.MaxValue;
            foreach (var h in new[] { leftHand, rightHand })
            {
                var real = h.RealCatchPoint;
                float dmin = float.MaxValue, tmin = 0f; Vector3 pmin = s.ball.transform.position;
                var p = s.ball.transform.position; var v = s.ball.Velocity;
                for (int i = 0; i <= 15; i++)
                {
                    float t = lookAhead * i / 15f;
                    var q = p + v * t + 0.5f * Physics.gravity * t * t;
                    float d = Vector3.Distance(q, real);
                    if (d < dmin) { dmin = d; tmin = t; pmin = q; }
                }
                if (dmin > activationDistance || dmin >= bestD) continue;
                var prev = h.isLeft ? _prevL : _prevR;
                float toward = Time.deltaTime > 0f ? Vector3.Dot((real - prev) / Time.deltaTime, (pmin - real).normalized) : 0f;
                bool intent = toward >= approachSpeed || h.GripHeld || Time.time - h.LastGripDownTime <= 0.5f;
                if (!intent) continue;
                bestD = dmin; best = h;
                bestOffset = (pmin - real).normalized * Mathf.Min(maxCorrection * correctionStrength, dmin);
            }
            foreach (var h in new[] { leftHand, rightHand })
                if (h == best) h.SetOffset(bestOffset); else h.ClearOffset();
            if (devMode && scoreboard) scoreboard.SetDev($"[DEV] correction ON  L {leftHand.Offset.magnitude * 100f:0.0}cm  R {rightHand.Offset.magnitude * 100f:0.0}cm");
        }

        void ComboFeedback(int combo)
        {
            if (combo == 3 || combo == 5 || combo == 7 || combo == 10)
            {
                if (scoreboard) scoreboard.Popup($"{combo} COMBO");
                if (uiAudio) uiAudio.PlayOneShot(_comboSfx);
                if (combo == 5) Say(comboClip);   // "연속 성공이 기록되었습니다." — same rule in every stage
            }
        }

        void EndCatchStage()
        {
            leftHand.ClearOffset(); rightHand.ClearOffset();
            int prevBest = _results.Where(r => r.kind != StageKind.Reaction).Select(r => r.caught).DefaultIfEmpty(-1).Max();
            _results.Add(_cur);
            _log.Log(_stageIndex, _stageTime, "stage_end",
                $"stage={Stage};caught={_cur.caught};thrown={_cur.thrown};rate={(_cur.thrown > 0 ? _cur.caught / (float)_cur.thrown : 0f):F2};max_combo={_cur.maxCombo};score={_cur.score};" +
                $"corrected_trials={_cur.corrected};corrected_catches={_cur.correctedCatches};correction_max={_cur.maxOffset:F3}");
            bool record = prevBest >= 0 && _cur.caught > prevBest;
            if (scoreboard) scoreboard.SetStatus(record ? "검정 기록이 갱신되었습니다" : $"{_cur.caught} / {ballsPerStage} 잡음");
            if (record) { if (scoreboard) scoreboard.Popup("NEW RECORD", 1.8f); Say(recordClip); }

            // mid self-assessment after the 2nd catch test (before the final)
            int catchDone = _results.Count(r => r.kind != StageKind.Reaction);
            if (catchDone == 2 && choicePanel)
            {
                CurrentState = State.Questions;
                SetRays(true);
                choicePanel.Ask("ABILITY — 자기평가", "이전 검정과 비교하여 자신의 공 잡기 능력이 어떻게 달라졌다고 생각하십니까?", SelfOptions, i =>
                {
                    _selfAssessment = i < 0 ? "—" : SelfOptions[i];
                    _log.Log(_stageIndex, 0f, "self_assessment", _selfAssessment);
                    NextStage();
                });
            }
            else NextStage();
        }

        void AskAwareness()
        {
            CurrentState = State.Questions;
            SetRays(true);
            if (choicePanel == null) { ShowResult(true); return; }
            choicePanel.Ask("ABILITY — 짧은 확인", "검정 중 손의 움직임이 실제와 조금 다르다고 느낀 적이 있습니까?", AwareOptions, i =>
            {
                _awareness = i < 0 ? "—" : AwareOptions[i];
                _log.Log(_stageIndex, 0f, "correction_awareness", _awareness);
                ShowResult(true);
            });
        }

        // ───────────────────────── Result (ABILITY CERTIFICATE) ─────────────────────────

        StageResult R(StageKind k) => _results.FirstOrDefault(r => r.kind == k);
        static string Rate(StageResult r) => r == null ? "—" : $"{r.caught} / {r.thrown}";

        void ShowResult(bool completed)
        {
            CurrentState = State.Result;
            SetRays(true); SetButtonsArmed(false);
            if (choicePanel) choicePanel.Hide();
            leftHand.ClearOffset(); rightHand.ClearOffset();
            foreach (var b in balls) if (b.State == AbilityBall.Phase.Flying || b.State == AbilityBall.Phase.Emerging) b.Hide();
            float total = Time.time - _sessionStart;
            StageResult basic = R(StageKind.Basic), boost = R(StageKind.Boost), final = R(StageKind.Final);
            float avgRt = _rxCorrect > 0 ? _rxRtSum / _rxCorrect : -1f;
            int corrected = _results.Sum(r => r.corrected), correctedCatches = _results.Sum(r => r.correctedCatches);
            float maxOff = _results.Count > 0 ? _results.Max(r => r.maxOffset) : 0f;
            float meanOff = corrected > 0 ? _results.Sum(r => r.offsetSum) / corrected : 0f;

            _log?.Log(_stageIndex, 0f, completed ? "complete" : "exit",
                $"reaction_score={_rxScore};reaction_correct={_rxCorrect};reaction_wrong={_rxWrong};avg_rt={avgRt:F3};basic={Rate(basic)};boost={Rate(boost)};final={Rate(final)};" +
                $"max_combo={_bestCombo};score={_totalScore};corrected_trials={corrected};corrected_catches={correctedCatches};correction_max={maxOff:F3};correction_mean={meanOff:F3};" +
                $"self={_selfAssessment};awareness={_awareness};total={total:F1}");
            void Rec(string k, object v) => MuseumSession.SetRecord("Ability." + k, v);
            Rec("status", completed ? "complete" : "exit");
            Rec("reaction_score", _rxScore); Rec("reaction_correct", _rxCorrect); Rec("reaction_wrong", _rxWrong); Rec("reaction_avg_rt", avgRt.ToString("F3"));
            Rec("basic", Rate(basic)); Rec("boost", Rate(boost)); Rec("final", Rate(final));
            Rec("max_combo", _bestCombo); Rec("score", _totalScore);
            Rec("corrected_trials", corrected); Rec("corrected_catches", correctedCatches);
            Rec("correction_max_cm", (maxOff * 100f).ToString("F1")); Rec("correction_mean_cm", (meanOff * 100f).ToString("F1"));
            Rec("self_assessment", _selfAssessment); Rec("awareness", _awareness);
            Rec("order", string.Join(">", _order));

            if (completed) { if (uiAudio) uiAudio.PlayOneShot(_issue); MuseumHaptics.Success(); Say(completeClip); }
            if (scoreboard) { scoreboard.SetTest("ABILITY CERTIFICATE", 0, 4); scoreboard.SetStatus(completed ? "검정 완료" : "검정 종료"); scoreboard.SetTime(-1f); scoreboard.SetDev(""); }
            if (targetDisplay) targetDisplay.Clear("");

            if (!resultPanel) return;
            resultPanel.Show(true);
            resultPanel.SetHeader("ABILITY CERTIFICATE · 능력 검정 기록표", completed ? "모든 검정이 완료되었습니다" : "여기까지 기록되었습니다", Accent);
            resultPanel.SetOutcome(completed ? ResultPanel.Outcome.Success : ResultPanel.Outcome.Ended, completed ? "검정 완료" : "검정 종료");
            resultPanel.ClearRows();
            resultPanel.AddRow("TEST 01  반응 검정", $"{_rxScore}점");
            resultPanel.AddRow("TEST 02  공 잡기", Rate(_order.Count > 1 ? R(_order[1]) : null));
            resultPanel.AddRow("TEST 03  공 잡기", Rate(_order.Count > 2 ? R(_order[2]) : null));
            resultPanel.AddRow("TEST 04  최종 검정", Rate(final), true);
            resultPanel.AddRow("최고 콤보", $"{_bestCombo}");
            resultPanel.AddRow("총점", $"{_totalScore}점", true);
            resultPanel.SetFootnote("귀하의 기록이 박물관에 등록되었습니다. 상세 기록은 마지막 전시실에서 확인하실 수 있습니다.");
        }

        void Retry()
        {
            if (CurrentState != State.Result) return;
            _log?.Log(_stageIndex, 0f, "retry");
            foreach (var b in balls) b.Hide();
            EnterIntro(false);
            BeginSession();
        }

        void FinishVisit()
        {
            _log?.Log(_stageIndex, 0f, "visit_complete");
            _log?.Close(); _log = null;
            onVisitComplete?.Invoke();
            MuseumSession.CompleteCurrentHall();
            if (SceneTransition.CanLoad("CentralHall")) SceneTransition.Load("CentralHall");
            else EnterIntro(false);
        }

        // ───────────────────────── Tracking / exit ─────────────────────────

        /// <summary>Tracking loss / system menu pauses the test (never a failure). A ball in flight at that moment is voided and re-thrown.</summary>
        bool Pause()
        {
            bool valid = TrackingValid();
            if (!valid != _paused)
            {
                _paused = !valid;
                _log?.Log(_stageIndex, _stageTime, _paused ? "tracking_pause" : "tracking_resume");
                if (scoreboard) scoreboard.SetStatus(_paused ? "Ⅱ  일시 정지 — 추적 확인 중" : (CurrentState == State.Reaction ? "표시된 버튼을 누르세요" : "공을 잡으세요 — 손을 대고 그립"));
                if (_paused && CurrentState == State.Catch)
                    foreach (var s in _shots.Where(x => !x.resolved))
                    {
                        s.resolved = true; s.voided = true; s.ball.Hide(); _thrown--;
                        leftHand.ClearOffset(); rightHand.ClearOffset();
                        _log?.Log(_stageIndex, _stageTime, "void", $"i={s.index}");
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
            bool canExit = CurrentState == State.StageIntro || CurrentState == State.Reaction || CurrentState == State.Catch || CurrentState == State.Questions;
            if (canExit && _exitAction.IsPressed())
            {
                _exitHold += Time.deltaTime;
                MuseumHaptics.Progress(_exitHold / exitHoldSeconds);
                if (_exitHold >= exitHoldSeconds) { _exitHold = 0f; ShowResult(false); }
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

        static float SegDist(Vector3 p, Vector3 a, Vector3 b, out Vector3 closest)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            closest = a + ab * t;
            return Vector3.Distance(p, closest);
        }

        static string V(Vector3 v) => $"{v.x:F3}/{v.y:F3}/{v.z:F3}";
    }
}
