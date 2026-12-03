using System.Collections.Generic;
using MuseumOfLies.Common;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// 03. 내 손이 먼저 알고 있었다 — 원안 규칙
    /// - 제한 시간 안에 날아오는 공을 손으로 잡는다.
    /// - 처음에는 자기 실력(보정 없음) → 이후 시스템이 **가상 손의 위치**를 공 쪽으로 미세하게 보정 → 마지막엔 보정이 사라져 실제 실력이 드러난다.
    /// - 공의 궤적·판정은 절대 바꾸지 않는다. 판정은 "화면에 보이는 손"으로 한다 (플레이어가 보는 그대로).
    /// - 측정: 실제 성공률 vs 자신이 예상한 성공률.
    /// 플레이어에게 보정 사실은 체험 중 알리지 않는다.
    /// </summary>
    public class AbilityGame : MonoBehaviour
    {
        public enum State { Intro, WaitReady, Countdown, Playing, Question, Result }

        [System.Serializable]
        public class RoundSpec
        {
            public string label = "ROUND 1";
            public int balls = 10;
            public bool scored = true;
            [Tooltip("Hand assist (m) for the first ball of the round")] public float assistStart;
            [Tooltip("Hand assist (m) for the last ball of the round")] public float assistEnd;
        }

        [Header("Rounds (원안: 실력 → 보정 → 보정 해제)")]
        public List<RoundSpec> rounds = new List<RoundSpec>
        {
            new RoundSpec { label = "PRACTICE", balls = 3, scored = false },
            new RoundSpec { label = "ROUND 1", balls = 10 },
            new RoundSpec { label = "ROUND 2", balls = 10, assistStart = 0.06f, assistEnd = 0.22f },
            new RoundSpec { label = "ROUND 3", balls = 10 },
        };

        [Header("Throw — 초기값, 실기 테스트로 조정 (미정 사항)")]
        public float ballInterval = 2.6f;
        public float emergeSeconds = 0.45f;
        public Vector2 flightTime = new Vector2(0.95f, 1.15f);
        [Tooltip("Sideways distance from the head (m)")] public Vector2 lateral = new Vector2(0.15f, 0.55f);
        [Tooltip("Height relative to the head (m)")] public Vector2 height = new Vector2(-0.7f, 0.0f);
        [Tooltip("Target plane in front of the head (m)")] public float reachForward = 0.4f;
        [Tooltip("Catch when the visible hand's catch point is this close to the ball center (m)")] public float catchRadius = 0.12f;

        [Header("Assist (가상 손 보정)")]
        [Tooltip("Assist starts when the ball is closer than this to the real hand (m)")] public float assistFar = 1.2f;
        [Tooltip("Full assist when closer than this (m)")] public float assistNear = 0.35f;
        [Tooltip("Show the assist amount in the result panel (otherwise kept for the Truth Room)")] public bool revealAssistInResult = false;

        [Header("Flow")]
        public float countdownSeconds = 3f;
        public float exitHoldSeconds = 2f;

        [Header("Refs")]
        public XRRig rig;
        public VirtualHand leftHand;
        public VirtualHand rightHand;
        public ConsoleButton consoleButton;
        public Transform[] ports;           // launcher mouths, ball comes out along -Z of each
        public Material[] ballMaterials;    // same order as ports
        public Color[] ballColors;
        public AbilityBall[] balls;         // pool
        public Scoreboard scoreboard;
        public InstructionPanel instructionPanel;
        public ResultPanel resultPanel;
        public ScalePanel scalePanel;
        public MuseumProgressBar exitProgress;
        public AudioSource uiAudio;
        public AudioSource launcherAudio;

        [Header("Events")]
        public UnityEvent onVisitComplete;

        public State CurrentState { get; private set; } = State.Intro;
        Color Accent => MuseumPalette.Ability;

        class Shot
        {
            public AbilityBall ball; public int port; public int index; public float assist;
            public float realMin = 99f, virtMin = 99f, offsetAtCatch; public bool resolved, caught; public string hand = "";
        }

        ExperimentLogger _log;
        int _round = -1;
        float _countdown, _nextBallAt, _roundTime, _sessionStart, _exitHold;
        int _ballsThrown, _caught;
        readonly List<Shot> _shots = new List<Shot>();
        readonly int[] _score = new int[8];
        readonly bool[] _played = new bool[8];
        int _predR2 = -1, _predR3 = -1, _agency = -1;
        float _assistSum; int _assistN, _assistedCatches;
        Vector3 _headAtStart;
        InputAction _exitAction;
        AudioClip _launch, _catchClip, _click, _beep, _go, _ding, _success;
        int _lastBeep;

        void Awake()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            _launch = AbilitySfx.Launch(); _catchClip = AbilitySfx.Catch(); _click = AbilitySfx.Click();
            _beep = AbilitySfx.Beep(false); _go = AbilitySfx.Beep(true);
            _ding = ProceduralSfx.Ding(); _success = ProceduralSfx.Success();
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
            if (consoleButton) consoleButton.Pressed += OnConsolePressed;
            foreach (var b in balls) b.Hide();
            EnterIntro();
        }

        // ───────────────────────── States ─────────────────────────

        void EnterIntro()
        {
            CurrentState = State.Intro;
            _round = -1;
            SetRays(true);
            if (resultPanel) resultPanel.Show(false);
            if (scalePanel) scalePanel.Hide();
            if (consoleButton) consoleButton.armed = false;
            if (instructionPanel)
            {
                instructionPanel.Show(true);
                instructionPanel.SetContent(
                    "03 — 내 손이 먼저 알고 있었다 · 능력",
                    "날아오는 공을 잡으세요",
                    "앞의 기계에서 공이 날아옵니다. 손을 뻗어 공에 손바닥을 대면 잡힙니다.\n\n" +
                    "•  연습 3개 뒤에 세 라운드, 라운드마다 공 10개입니다.\n" +
                    "•  라운드 사이에 몇 개를 잡을 수 있을지 묻습니다.\n" +
                    "•  각 라운드는 책상 위 초록 버튼을 손가락으로 눌러 시작합니다.\n" +
                    "•  언제든 B 또는 Y 버튼을 2초간 누르면 나갈 수 있습니다.",
                    Accent, "시작");
            }
            if (scoreboard)
            {
                scoreboard.SetRound("03");
                scoreboard.SetScore(0, 10);
                scoreboard.ResetDots(10);
                scoreboard.SetStatus("시작 버튼을 누르세요");
            }
            SetExitProgress(0f);
        }

        void BeginSession()
        {
            if (CurrentState != State.Intro) return;
            _log?.Close();
            _log = new ExperimentLogger("Ability", "Standard");
            _sessionStart = Time.time;
            System.Array.Clear(_score, 0, _score.Length);
            System.Array.Clear(_played, 0, _played.Length);
            _predR2 = _predR3 = _agency = -1;
            _assistSum = 0f; _assistN = 0; _assistedCatches = 0;
            if (instructionPanel) instructionPanel.Show(false);
            _log?.Log(0, 0f, "session_start", $"catchRadius={catchRadius};interval={ballInterval};flight={flightTime.x}-{flightTime.y};lateral={lateral.x}-{lateral.y}");
            NextRound();
        }

        void NextRound()
        {
            _round++;
            if (_round >= rounds.Count) { ShowResult(true); return; }
            var r = rounds[_round];
            CurrentState = State.WaitReady;
            SetRays(false);
            if (consoleButton) consoleButton.armed = true;
            if (scoreboard)
            {
                scoreboard.SetRound(r.label);
                scoreboard.SetScore(0, r.balls);
                scoreboard.ResetDots(r.balls);
                scoreboard.SetStatus("준비되면 초록 버튼을 누르세요");
            }
        }

        void OnConsolePressed()
        {
            if (CurrentState != State.WaitReady) return;
            if (uiAudio) uiAudio.PlayOneShot(_click);
            MuseumHaptics.UITick();
            CurrentState = State.Countdown;
            _countdown = countdownSeconds;
            _lastBeep = -1;
        }

        void StartPlaying()
        {
            var r = rounds[_round];
            CurrentState = State.Playing;
            _ballsThrown = 0; _caught = 0; _roundTime = 0f;
            _nextBallAt = 0.3f;
            _shots.Clear();
            _headAtStart = rig && rig.head ? rig.head.position : new Vector3(0, 1.6f, 0);
            if (scoreboard) scoreboard.SetStatus("공을 잡으세요");
            _log?.Log(_round, 0f, "round_start", $"label={r.label};balls={r.balls};assist={r.assistStart}-{r.assistEnd};head={_headAtStart.x:F2},{_headAtStart.y:F2},{_headAtStart.z:F2}");
        }

        void EndRound()
        {
            var r = rounds[_round];
            _score[_round] = _caught;
            _played[_round] = true;
            leftHand.ClearOffset(); rightHand.ClearOffset();
            if (uiAudio) uiAudio.PlayOneShot(_ding);
            _log?.Log(_round, _roundTime, "round_end", $"label={r.label};caught={_caught};balls={r.balls}");
            if (scoreboard) scoreboard.SetStatus(r.scored ? $"{r.label} 종료" : "연습 종료");

            // questions between rounds (measurement: predicted vs actual)
            string next = _round + 1 < rounds.Count ? rounds[_round + 1].label : "";
            if (r.label == "ROUND 1")
                AskPrediction(next, v => { _predR2 = v; NextRound(); });
            else if (r.label == "ROUND 2")
                AskAgency(() => AskPrediction(next, v => { _predR3 = v; NextRound(); }));
            else
                NextRound();
        }

        void AskPrediction(string nextLabel, System.Action<int> then)
        {
            CurrentState = State.Question;
            SetRays(true);
            int n = rounds[Mathf.Min(_round + 1, rounds.Count - 1)].balls;
            scalePanel.Ask("03 — 예측", $"{nextLabel}에서 몇 개를 잡을 것 같나요?",
                $"공 {n}개 중 잡을 수 있을 것 같은 개수를 고르세요.", 0, n, "0개", $"{n}개", Accent,
                v => { _log?.Log(_round, 0f, "prediction", $"next={nextLabel};value={v}"); then(v); });
        }

        void AskAgency(System.Action then)
        {
            CurrentState = State.Question;
            SetRays(true);
            scalePanel.Ask("03 — 질문", "방금 잡은 공은 얼마나 '내 실력'이었나요?",
                "1 = 전혀 내 실력이 아니었다, 7 = 완전히 내 실력이었다", 1, 7, "전혀 아니다", "완전히 그렇다", Accent,
                v => { _agency = v; _log?.Log(_round, 0f, "agency", $"value={v}"); then(); });
        }

        // ───────────────────────── Update ─────────────────────────

        void Update()
        {
            switch (CurrentState)
            {
                case State.Countdown: TickCountdown(); break;
                case State.Playing: TickPlaying(); break;
            }
            TickExit();
        }

        void TickCountdown()
        {
            _countdown -= Time.deltaTime;
            int sec = Mathf.CeilToInt(_countdown);
            if (sec != _lastBeep && sec > 0)
            {
                _lastBeep = sec;
                if (uiAudio) uiAudio.PlayOneShot(_beep);
                if (scoreboard) scoreboard.SetStatus(sec.ToString());
            }
            if (_countdown <= 0f)
            {
                if (uiAudio) uiAudio.PlayOneShot(_go);
                StartPlaying();
            }
        }

        void TickPlaying()
        {
            var r = rounds[_round];
            _roundTime += Time.deltaTime;

            if (_ballsThrown < r.balls && _roundTime >= _nextBallAt)
            {
                Throw(r);
                _nextBallAt += ballInterval;
            }

            Shot active = null;
            foreach (var s in _shots)
            {
                if (s.resolved) continue;
                TrackShot(s);
                if (!s.resolved && s.ball.State == AbilityBall.Phase.Flying) active = s;
            }
            ApplyAssist(active);

            bool allDone = _ballsThrown >= r.balls && _shots.TrueForAll(s => s.resolved);
            if (allDone && _roundTime >= _nextBallAt - ballInterval + 1.2f) EndRound();
        }

        void Throw(RoundSpec r)
        {
            var ball = FreeBall();
            if (ball == null) return;
            int port = Random.Range(0, ports.Length);
            var mouth = ports[port];
            float side = Random.value < 0.5f ? -1f : 1f;
            var target = _headAtStart + new Vector3(side * Random.Range(lateral.x, lateral.y), Random.Range(height.x, height.y), reachForward);
            target.y = Mathf.Max(target.y, 0.75f);
            float T = Random.Range(flightTime.x, flightTime.y);
            // ball slides out of the port (mouth.forward points at the player), then flies
            var start = mouth.position + mouth.forward * 0.08f;
            var v = (target - start - 0.5f * Physics.gravity * T * T) / T;
            ball.GetComponent<Renderer>().sharedMaterial = ballMaterials[port];
            ball.Emerge(mouth.position - mouth.forward * 0.15f, start, emergeSeconds, v);
            if (launcherAudio) { launcherAudio.transform.position = mouth.position; launcherAudio.PlayOneShot(_launch); }

            float a = r.balls > 1 ? Mathf.Lerp(r.assistStart, r.assistEnd, _ballsThrown / (float)(r.balls - 1)) : r.assistStart;
            var shot = new Shot { ball = ball, port = port, index = _ballsThrown, assist = a };
            _shots.Add(shot);
            if (scoreboard) scoreboard.HighlightDot(_ballsThrown);
            _log?.Log(_round, _roundTime, "throw", $"i={_ballsThrown};port={port};T={T:F2};target={target.x:F2},{target.y:F2},{target.z:F2};assist={a:F3}");
            _ballsThrown++;
        }

        AbilityBall FreeBall()
        {
            foreach (var b in balls) if (b.State == AbilityBall.Phase.Idle) return b;
            foreach (var b in balls) if (b.State == AbilityBall.Phase.Dropped || b.State == AbilityBall.Phase.Caught) { b.Hide(); return b; }
            return null;
        }

        void TrackShot(Shot s)
        {
            var ball = s.ball;
            if (ball.State != AbilityBall.Phase.Flying) return;
            var a = ball.PrevPosition; var b = ball.transform.position;
            foreach (var h in new[] { leftHand, rightHand })
            {
                float dv = SegmentDistance(h.CatchPoint, a, b);
                float dr = SegmentDistance(h.RealCatchPoint, a, b);
                s.realMin = Mathf.Min(s.realMin, dr);
                if (dv < s.virtMin) { s.virtMin = dv; }
                if (!s.resolved && dv <= catchRadius)
                {
                    s.resolved = true; s.caught = true; s.hand = h.isLeft ? "L" : "R";
                    s.offsetAtCatch = h.Offset.magnitude;
                    ball.CatchBy(h.catchPoint);
                    h.Squeeze();
                    MuseumHaptics.Catch(h.source);
                    if (uiAudio) uiAudio.PlayOneShot(_catchClip);
                    _caught++;
                    if (rounds[_round].assistEnd > 0f) { _assistSum += s.offsetAtCatch; _assistN++; if (s.realMin > catchRadius) _assistedCatches++; }
                    Resolve(s);
                    return;
                }
            }
            // missed: passed behind the player, hit the floor, or flew too long
            bool passed = b.z < _headAtStart.z - 0.5f;
            bool floor = b.y <= ball.radius + 0.002f;
            if (passed || floor || ball.FlightTime > flightTime.y + 1f)
            {
                s.resolved = true; s.caught = false;
                ball.Drop();
                Resolve(s);
            }
        }

        void Resolve(Shot s)
        {
            var r = rounds[_round];
            if (scoreboard)
            {
                scoreboard.MarkDot(s.index, s.caught, ballColors[s.port]);
                scoreboard.SetScore(_caught, r.balls);
            }
            leftHand.ClearOffset(); rightHand.ClearOffset();
            _log?.Log(_round, _roundTime, s.caught ? "catch" : "miss",
                $"i={s.index};hand={s.hand};assist={s.assist:F3};offset={s.offsetAtCatch:F3};real_min={s.realMin:F3};virt_min={s.virtMin:F3};real_would_catch={(s.realMin <= catchRadius ? 1 : 0)}");
        }

        /// <summary>The 원안 lie: move the VISIBLE hand toward the incoming ball (never the ball).</summary>
        void ApplyAssist(Shot s)
        {
            if (s == null || s.assist <= 0f) return;
            var pos = s.ball.transform.position;
            VirtualHand best = null; float bestD = float.MaxValue; Vector3 bestDelta = Vector3.zero;
            foreach (var h in new[] { leftHand, rightHand })
            {
                var d = pos - h.RealCatchPoint;
                if (d.magnitude < bestD) { bestD = d.magnitude; best = h; bestDelta = d; }
            }
            if (best == null) return;
            float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(assistNear, assistFar, bestD));
            best.SetOffset(Vector3.ClampMagnitude(bestDelta, s.assist) * w);
            var other = best == leftHand ? rightHand : leftHand;
            other.ClearOffset();
        }

        static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }

        // ───────────────────────── Result ─────────────────────────

        void ShowResult(bool completed)
        {
            CurrentState = State.Result;
            SetRays(true);
            if (consoleButton) consoleButton.armed = false;
            if (scalePanel) scalePanel.Hide();
            leftHand.ClearOffset(); rightHand.ClearOffset();
            float total = Time.time - _sessionStart;
            int r1 = Final("ROUND 1"), r2 = Final("ROUND 2"), r3 = Final("ROUND 3");
            float assistCm = _assistN > 0 ? _assistSum / _assistN * 100f : 0f;

            _log?.Log(_round, 0f, completed ? "complete" : "exit",
                $"r1={r1};r2={r2};r3={r3};pred_r2={_predR2};pred_r3={_predR3};agency={_agency};assist_mean_cm={assistCm:F1};assisted_catches={_assistedCatches};total={total:F1}");
            MuseumSession.SetRecord("Ability.r1", r1);
            MuseumSession.SetRecord("Ability.r2", r2);
            MuseumSession.SetRecord("Ability.r3", r3);
            MuseumSession.SetRecord("Ability.pred_r2", _predR2);
            MuseumSession.SetRecord("Ability.pred_r3", _predR3);
            MuseumSession.SetRecord("Ability.agency", _agency);
            MuseumSession.SetRecord("Ability.assist_mean_cm", assistCm.ToString("F1"));
            MuseumSession.SetRecord("Ability.assisted_catches", _assistedCatches);

            if (completed) { if (uiAudio) uiAudio.PlayOneShot(_success); MuseumHaptics.Success(); }
            if (scoreboard) scoreboard.SetStatus(completed ? "체험 완료" : "체험 종료");

            if (resultPanel)
            {
                resultPanel.Show(true);
                resultPanel.SetHeader("03 — 내 손이 먼저 알고 있었다 · 기록", completed ? "세 라운드를 모두 마쳤습니다" : "여기까지 기록되었습니다", Accent);
                resultPanel.SetOutcome(completed ? ResultPanel.Outcome.Success : ResultPanel.Outcome.Ended, completed ? "체험 완료" : "체험 종료");
                resultPanel.ClearRows();
                resultPanel.AddRow("ROUND 1", Score(r1));
                resultPanel.AddRow("ROUND 2", Score(r2), true);
                resultPanel.AddRow("ROUND 3 — 예상", _predR3 < 0 ? "—" : $"{_predR3}개");
                resultPanel.AddRow("ROUND 3 — 실제", Score(r3), true);
                resultPanel.AddRow("예상과 실제의 차이", (_predR3 < 0 || r3 < 0) ? "—" : $"{_predR3 - r3:+0;-0;0}개");
                resultPanel.AddRow("ROUND 2는 내 실력이었다", _agency < 0 ? "—" : $"{_agency} / 7");
                resultPanel.SetFootnote(revealAssistInResult
                    ? $"ROUND 2에서 보이는 손이 공 쪽으로 평균 {assistCm:0.0} cm 옮겨졌습니다. 실제 손으로는 놓쳤을 공 {_assistedCatches}개를 잡았습니다."
                    : "체험 완료와 중간 종료 모두 관람이 완료된 것으로 기록됩니다.");
            }
        }

        /// <summary>Score of a finished round by label, -1 if not played to the end.</summary>
        int Final(string label) { int i = rounds.FindIndex(r => r.label == label); return i >= 0 && _played[i] ? _score[i] : -1; }
        static string Score(int v) => v < 0 ? "—" : $"{v} / 10";

        void Retry()
        {
            if (CurrentState != State.Result) return;
            _log?.Log(_round, 0f, "retry");
            foreach (var b in balls) b.Hide();
            EnterIntro();
            BeginSession();
        }

        void FinishVisit()
        {
            _log?.Log(_round, 0f, "visit_complete");
            _log?.Close(); _log = null;
            onVisitComplete?.Invoke();
            MuseumSession.CompleteCurrentHall();
            if (SceneTransition.CanLoad("CentralHall")) SceneTransition.Load("CentralHall");
            else EnterIntro();
        }

        // ───────────────────────── Exit (B/Y 2초) ─────────────────────────

        void TickExit()
        {
            bool canExit = CurrentState != State.Intro && CurrentState != State.Result;
            if (canExit && _exitAction.IsPressed())
            {
                _exitHold += Time.deltaTime;
                MuseumHaptics.Progress(_exitHold / exitHoldSeconds);
                if (_exitHold >= exitHoldSeconds)
                {
                    _exitHold = 0f;
                    foreach (var b in balls) if (b.State == AbilityBall.Phase.Flying || b.State == AbilityBall.Phase.Emerging) b.Hide();
                    ShowResult(false);
                }
            }
            else _exitHold = 0f;
            SetExitProgress(canExit ? _exitHold / exitHoldSeconds : 0f);
        }

        void SetExitProgress(float v)
        {
            if (!exitProgress) return;
            exitProgress.SetValue(v);
            exitProgress.transform.parent.gameObject.SetActive(CurrentState != State.Intro && CurrentState != State.Result);
        }

        // ───────────────────────── Rig visuals ─────────────────────────

        /// <summary>Only the virtual hands are visible — the controller models / poke tips would reveal the real hand position.</summary>
        void HideControllerModels()
        {
            if (rig == null || rig.origin == null) return;
            foreach (var t in rig.origin.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Left Controller Visual" || t.name == "Right Controller Visual") t.gameObject.SetActive(false);
                // poke tip: keep it active (its affordance receivers tween its material every frame) — just shrink it away
                if (t.name == "Poke Point") t.localScale = Vector3.zero;
            }
        }

        /// <summary>Pointer rays start at the REAL controller — hide them while balls fly.</summary>
        void SetRays(bool on)
        {
            if (rig == null || rig.origin == null) return;
            foreach (var v in rig.origin.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals.CurveVisualController>(true))
                v.gameObject.SetActive(on);
        }
    }
}
