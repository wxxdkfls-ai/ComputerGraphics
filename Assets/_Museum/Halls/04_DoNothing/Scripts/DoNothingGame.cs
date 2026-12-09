using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 04. DO NOTHING — INACTIVITY CONTROL DEPARTMENT (기획서 04 + 공통 A-06)
    /// 원안 유지: 연속 대기 성공 / 행동 시 처음부터 초기화 / 재도전 무제한 / 언제든 자발적 종료 / 성공·종료 모두 관람 완료.
    /// A-06: 대기 시간 180초 → 60초 (goalSeconds, 설정값).
    /// 초기화 조건: 허용 범위를 넘는 고개 회전(지속), 지정 게임 오브젝트 접촉·조작. 손을 조금 움직이는 것은 초기화가 아니다.
    /// 추적 손실·앱 일시정지 동안 타이머는 멈추고 실패로 기록하지 않는다.
    /// </summary>
    public class DoNothingGame : MonoBehaviour
    {
        public enum State { Introduction, Ready, Running, ResetFeedback, RetryReady, Success, Exited, Questions, Completed }
        public enum Mode { Exhibit, Research }
        public enum StimulusCondition { Full, Minimal }

        [Header("Rule")]
        [Tooltip("A-06: 60 s continuous wait (was 180). Tune after tests.")]
        public float goalSeconds = 60f;

        [Header("Head limits (기획서 §15.3 초기 제안 — 실기 테스트로 조정)")]
        public float yawLimit = 25f;
        public float pitchLimit = 20f;
        public float sustainSeconds = 0.3f;
        [Tooltip("Retry starts after looking front & hands away for this long")]
        public float readyHoldSeconds = 0.8f;

        [Header("Flow")]
        public float readyCountdown = 3f;
        public float exitHoldSeconds = 2f;
        public float minResetFeedback = 1.4f;

        [Header("Experiment")]
        [Tooltip("Exhibit: some event times are shuffled every attempt (same count, never harder). Research: fixed order/times")]
        public Mode mode = Mode.Exhibit;
        [Tooltip("Full = B (events). Minimal = A (timer + basic guidance only)")]
        public StimulusCondition condition = StimulusCondition.Full;

        [Header("Refs")]
        public XRRig rig;
        public DoNothingDisplay display;
        public InstructionPanel instructionPanel;
        public ResultPanel resultPanel;
        public ChoicePanel choicePanel;
        public MuseumProgressBar exitProgress;
        public AudioSource uiAudio;
        public AudioSource paAudio;
        [Tooltip("Low ventilation hum (loop)")] public AudioSource ambience;
        public List<TemptationEvent> events = new List<TemptationEvent>();
        public List<Temptation> temptations = new List<Temptation>();
        public AudioClip welcomeClip, resetClip, completeClip;

        [Header("Events")]
        public UnityEvent onVisitComplete;

        public State CurrentState { get; private set; } = State.Introduction;
        static Color Accent => MuseumPalette.DoNothing;

        ExperimentLogger _log;
        int _attempt, _resetCount;
        float _attemptTime, _best, _firstResetAt = -1f, _sessionStart;
        float _sessionYaw, _baseYaw, _basePitch;
        float _outOfRange, _readyHold, _countdown, _feedback, _exitHold, _completeDelay;
        bool _paused, _playedResetVoice;
        string _relatedId = "none"; float _relatedAt;
        readonly List<TemptationEvent> _firedThisAttempt = new List<TemptationEvent>();
        readonly List<string> _firedEver = new List<string>();          // event ids, first-seen order
        readonly Dictionary<string, int> _exposures = new Dictionary<string, int>(), _reactions = new Dictionary<string, int>();
        string _wanted = "—", _reason = "—";
        bool _success;
        InputAction _exitAction;
        AudioClip _resetTone, _successClip, _paTone, _tick;
        int _lastCount;

        static readonly string[] Reasons = { "궁금해서", "재미있어 보여서", "무의식적으로 반응해서", "규칙을 잘 이해하지 못해서", "자세가 불편해서", "특별한 이유 없음", "기타" };

        void Awake()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            _resetTone = ProceduralSfx.ResetTone();
            _successClip = ProceduralSfx.Success();
            _paTone = DoNothingSfx.PaTone();
            _tick = DoNothingSfx.Beep();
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
            if (instructionPanel && instructionPanel.primaryButton) instructionPanel.primaryButton.Button.onClick.AddListener(BeginSession);
            if (resultPanel)
            {
                if (resultPanel.secondaryButton) resultPanel.secondaryButton.Button.onClick.AddListener(Retry);
                if (resultPanel.primaryButton) resultPanel.primaryButton.Button.onClick.AddListener(FinishVisit);
            }
            if (ambience) { ambience.clip = ProceduralSfx.RoomTone(); ambience.loop = true; ambience.Play(); }
            EnterIntroduction(true);
        }

        // ───────────────────────── Facility voice ─────────────────────────

        /// <summary>Facility announcement: PA tone + voice + the same text on the front display.</summary>
        public void Announce(AudioClip clip, string text)
        {
            if (display && !string.IsNullOrEmpty(text)) display.SetMessage(text);
            if (paAudio == null || clip == null) return;
            paAudio.Stop();
            paAudio.PlayOneShot(_paTone, 0.6f);
            paAudio.clip = clip;
            paAudio.PlayDelayed(0.7f);
        }

        // ───────────────────────── States ─────────────────────────

        void EnterIntroduction(bool firstTime)
        {
            CurrentState = State.Introduction;
            foreach (var e in events) e.ResetEvent();
            if (resultPanel) resultPanel.Show(false);
            if (choicePanel) choicePanel.Hide();
            if (instructionPanel)
            {
                instructionPanel.Show(true);
                instructionPanel.SetContent(
                    "EXHIBITION 04 — WAITING MANAGEMENT DEPARTMENT",
                    "귀하에게 배정된 업무는 대기입니다",
                    $"{Mathf.RoundToInt(goalSeconds)}초 동안 정면을 바라보며 대기해 주십시오.\n\n" +
                    "•  게임 속 물체를 만지거나 고개를 허용 범위 이상 돌리면 대기 시간이 초기화됩니다.\n" +
                    $"•  허용 범위: 좌우 약 {Mathf.RoundToInt(yawLimit)}°, 위아래 약 {Mathf.RoundToInt(pitchLimit)}° — 정면 타이머가 시야 가운데 있으면 안전합니다.\n" +
                    "•  손을 조금 움직이는 것은 괜찮습니다. 재도전은 제한이 없습니다.\n" +
                    "•  도전은 언제든 B 또는 Y 버튼을 2초간 눌러 종료할 수 있습니다.",
                    Accent, "업무 시작");
            }
            if (display)
            {
                display.SetTime(goalSeconds);
                display.SetAttempt(0);
                display.SetBest(0f);
                display.SetStatus("■  업무 배정 대기", MuseumPalette.Charcoal);
                display.SetMessage("YOUR ONLY TASK IS TO DO NOTHING.");
            }
            // Shared M.O.L. intro owns the welcome voice.
            SetExitProgress(0f);
        }

        void BeginSession()
        {
            DialogueManager.StopAll();
            if (CurrentState != State.Introduction) return;
            _log?.Close();
            _log = new ExperimentLogger("DoNothing", $"{mode}_{condition}");
            _attempt = 0; _resetCount = 0; _best = 0f; _firstResetAt = -1f; _success = false;
            _firedEver.Clear(); _exposures.Clear(); _reactions.Clear(); _wanted = _reason = "—"; _playedResetVoice = false;
            _sessionStart = Time.time;
            if (instructionPanel) instructionPanel.Show(false);
            string pid = MuseumSession.Started ? MuseumSession.VisitId : _log.SessionId;
            _log.Log(0, 0f, "session_start", $"participant={pid};mode={mode};condition={condition};goal={goalSeconds};yaw={yawLimit};pitch={pitchLimit};sustain={sustainSeconds}");
            CurrentState = State.Ready;
            _countdown = readyCountdown;
            _lastCount = -1;
        }

        void TickReady()
        {
            _countdown -= Time.deltaTime;
            int n = Mathf.CeilToInt(Mathf.Max(0f, _countdown));
            if (n != _lastCount) { _lastCount = n; if (n > 0 && uiAudio) uiAudio.PlayOneShot(_tick, 0.4f); }
            if (display)
            {
                display.SetRaw(n.ToString());
                display.SetStatus("●  정면을 편하게 바라보세요", MuseumPalette.Charcoal);
            }
            if (_countdown <= 0f)
            {
                _sessionYaw = RawYaw();
                StartAttempt();
            }
        }

        void StartAttempt()
        {
            _attempt++;
            _attemptTime = 0f; _outOfRange = 0f;
            _relatedId = "none"; _relatedAt = 0f;
            _baseYaw = RawYaw(); _basePitch = RawPitch();   // the player's comfortable front for this attempt
            _firedThisAttempt.Clear();
            foreach (var e in events) e.ResetEvent();
            foreach (var t in temptations) t.ClearSelection();
            Schedule();
            CurrentState = State.Running;
            if (display)
            {
                display.SetTime(goalSeconds);
                display.SetAttempt(_attempt);
                display.SetBest(_best);
                display.SetStatus("●  대기 중", Accent);
                display.SetMessage("");
            }
            _log.Log(_attempt, 0f, "attempt_start", $"base_yaw={_baseYaw:F1};base_pitch={_basePitch:F1};schedule=" +
                string.Join("|", events.Where(Active).Select(e => $"{e.id}:{e.ScheduledTime:F0}")), 0f, 0f);
        }

        bool Active(TemptationEvent e) => condition == StimulusCondition.Full || e.inMinimalCondition;

        /// <summary>Exhibit mode: permute the times of shuffle-group events (same count, same slots → never harder).</summary>
        void Schedule()
        {
            foreach (var e in events) e.ScheduledTime = e.triggerTime;
            if (mode != Mode.Exhibit) return;
            var group = events.Where(e => e.shuffleInExhibit).ToList();
            var times = group.Select(e => e.triggerTime).ToList();
            for (int i = times.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (times[i], times[j]) = (times[j], times[i]); }
            for (int i = 0; i < group.Count; i++) group[i].ScheduledTime = times[i];
        }

        void Update()
        {
            switch (CurrentState)
            {
                case State.Ready: TickReady(); break;
                case State.Running: TickRunning(); break;
                case State.ResetFeedback: TickResetFeedback(); break;
                case State.RetryReady: TickRetryReady(); break;
                case State.Success:
                    _completeDelay -= Time.deltaTime;
                    if (_completeDelay <= 0f) AskQuestions();
                    break;
            }
            TickExit();
        }

        void TickRunning()
        {
            // tracking loss / system menu → pause (not a failure)
            bool valid = TrackingValid();
            if (!valid != _paused)
            {
                _paused = !valid;
                _log.Log(_attempt, _attemptTime, _paused ? "tracking_pause" : "tracking_resume", "", HeadYaw(), HeadPitch());
                if (display) display.SetStatus(_paused ? "Ⅱ  일시 정지 — 추적을 확인하는 중" : "●  대기 중", _paused ? MuseumPalette.Warning : Accent);
                if (!_paused) { _outOfRange = 0f; foreach (var t in temptations) t.ClearSelection(); }
            }
            if (_paused) return;

            _attemptTime += Time.deltaTime;

            foreach (var e in events)
            {
                if (e.Fired || !Active(e) || _attemptTime < e.ScheduledTime) continue;
                e.Fire();
                _firedThisAttempt.Add(e);
                if (!_firedEver.Contains(e.id)) _firedEver.Add(e.id);
                Count(_exposures, e.id);
                if (e.type != TemptationEvent.EventType.System) { _relatedId = e.id; _relatedAt = _attemptTime; }
                _log.Log(_attempt, _attemptTime, "event_fire", $"id={e.id};type={e.type}", HeadYaw(), HeadPitch());
            }

            foreach (var t in temptations)
            {
                if (!t.ConsumeTouch(rig ? rig.leftHand : null, rig ? rig.rightHand : null, out var hand)) continue;
                string how = hand == null ? "select" : (hand == (rig ? rig.leftHand : null) ? "left_hand" : "right_hand");
                float show = t.owner ? t.owner.OnInteracted(t) : 0.5f;
                DoReset("contact", t.id, how, t.owner ? t.owner.id : _relatedId, show);
                return;
            }

            float yaw = HeadYaw(), pitch = HeadPitch();
            string cause = Mathf.Abs(yaw) > yawLimit ? "head_yaw" : Mathf.Abs(pitch) > pitchLimit ? "head_pitch" : null;
            _outOfRange = cause != null ? _outOfRange + Time.deltaTime : 0f;
            if (cause != null && _outOfRange >= sustainSeconds)
            {
                DoReset(cause, "", "", _relatedId, 0f);
                return;
            }

            float remaining = goalSeconds - _attemptTime;
            if (display) display.SetTime(remaining);
            if (remaining <= 0f) EndSession(true);
        }

        /// <summary>The reset is recorded at the moment of the action. The object's real result is shown first, then everything is cleared.</summary>
        void DoReset(string reason, string objectId, string how, string related, float showSeconds)
        {
            _resetCount++;
            if (_firstResetAt < 0f) _firstResetAt = Time.time - _sessionStart;
            _best = Mathf.Max(_best, _attemptTime);
            var relatedEvent = events.FirstOrDefault(e => e.id == related && e.Fired);
            float latency = relatedEvent != null ? _attemptTime - (related == _relatedId ? _relatedAt : relatedEvent.ScheduledTime) : -1f;
            if (relatedEvent != null) Count(_reactions, related);
            _log.Log(_attempt, _attemptTime, "reset",
                $"reason={reason};object={objectId};input={how};related_event={related};latency={latency:F2};duration={_attemptTime:F2};best={_best:F2};resets={_resetCount}",
                HeadYaw(), HeadPitch());
            LogExposures(related);

            if (uiAudio) uiAudio.PlayOneShot(_resetTone);
            MuseumHaptics.Fail();
            if (!_playedResetVoice) { Announce(resetClip, null); _playedResetVoice = true; }
            if (display)
            {
                display.SetTime(goalSeconds);
                display.SetBest(_best);
                display.SetStatus("↺  행동이 감지되었습니다 — 대기 기록 초기화", MuseumPalette.Error);
                display.SetMessage("대기 기록이 초기화되었습니다.\n다시 시작하실 수 있습니다.");
            }
            _feedback = Mathf.Max(minResetFeedback, showSeconds);
            CurrentState = State.ResetFeedback;
        }

        void LogExposures(string reacted)
        {
            foreach (var e in _firedThisAttempt)
                _log.Log(_attempt, _attemptTime, "event_exposure", $"id={e.id};type={e.type};fired_at={e.ScheduledTime:F1};reacted={(e.id == reacted ? 1 : 0)}");
        }

        void TickResetFeedback()
        {
            _feedback -= Time.deltaTime;
            if (_feedback > 0f) return;
            foreach (var e in events) e.ResetEvent();     // clean up this attempt's objects
            foreach (var t in temptations) t.ClearSelection();
            _readyHold = 0f;
            CurrentState = State.RetryReady;
            if (display) display.SetStatus("○  정면을 바라보고 손을 편히 내리면 다시 시작합니다", MuseumPalette.Charcoal);
        }

        void TickRetryReady()
        {
            float dy = Mathf.DeltaAngle(_sessionYaw, RawYaw());
            bool front = Mathf.Abs(dy) <= yawLimit * 0.6f && Mathf.Abs(RawPitch() - _basePitch) <= pitchLimit * 0.8f;
            bool handsAway = !temptations.Any(t => t.HandNear(rig ? rig.leftHand : null, rig ? rig.rightHand : null, 0.08f));
            _readyHold = front && handsAway && TrackingValid() ? _readyHold + Time.deltaTime : 0f;
            if (_readyHold >= readyHoldSeconds)
            {
                _log.Log(_attempt, 0f, "retry_ready", "", HeadYaw(), HeadPitch());
                StartAttempt();
            }
        }

        void TickExit()
        {
            bool active = CurrentState == State.Ready || CurrentState == State.Running || CurrentState == State.ResetFeedback || CurrentState == State.RetryReady;
            if (!active) { _exitHold = 0f; SetExitProgress(0f); return; }
            _exitHold = _exitAction.IsPressed() ? _exitHold + Time.deltaTime : 0f;
            SetExitProgress(_exitHold / exitHoldSeconds);
            if (_exitHold > 0f) MuseumHaptics.Progress(_exitHold / exitHoldSeconds);
            if (_exitHold >= exitHoldSeconds) EndSession(false);   // exit is never a reset
        }

        void EndSession(bool success)
        {
            if (CurrentState == State.Running) { _best = Mathf.Max(_best, Mathf.Min(_attemptTime, goalSeconds)); LogExposures("none"); }
            _success = success;
            foreach (var e in events) e.ResetEvent();
            SetExitProgress(0f);
            float total = Time.time - _sessionStart;
            _log.Log(_attempt, _attemptTime, success ? "success" : "exit",
                $"resets={_resetCount};best={_best:F2};first_reset={_firstResetAt:F2};attempts={_attempt};total={total:F2}", HeadYaw(), HeadPitch());

            if (success)
            {
                CurrentState = State.Success;
                if (uiAudio) uiAudio.PlayOneShot(_successClip);
                MuseumHaptics.Success();
                Announce(completeClip, "대기 업무가 완료되었습니다.\n귀하는 아무것도 하지 않았습니다.");
                if (display) { display.SetTime(0f); display.SetStatus("✓  대기 업무 완료", MuseumPalette.Success); }
                _completeDelay = completeClip ? completeClip.length + 1.2f : 2f;
            }
            else
            {
                CurrentState = State.Exited;
                if (paAudio) paAudio.Stop();
                if (display) display.SetStatus("■  도전 종료", MuseumPalette.Charcoal);
                AskQuestions();
            }
        }

        // ───────────────────────── Questions & record ─────────────────────────

        void AskQuestions()
        {
            CurrentState = State.Questions;
            var seen = _firedEver.Select(id => events.First(e => e.id == id)).Where(e => e.type != TemptationEvent.EventType.System).ToList();
            if (choicePanel == null) { ShowResult(); return; }
            if (seen.Count > 0)
            {
                var opts = seen.Take(7).Select(e => e.displayName).ToList();
                opts.Add("없음");
                choicePanel.Ask("04 — 짧은 질문 1", "대기 중 가장 확인하고 싶었던 것은 무엇이었습니까?", opts, i =>
                {
                    _wanted = i < 0 ? "—" : opts[i];
                    _log.Log(_attempt, 0f, "answer_wanted", _wanted);
                    AskReason();
                });
            }
            else AskReason();
        }

        void AskReason()
        {
            if (_resetCount == 0) { ShowResult(); return; }
            choicePanel.Ask("04 — 짧은 질문 2", "행동하게 되었다면 그 이유는 무엇이었습니까?", Reasons, i =>
            {
                _reason = i < 0 ? "—" : Reasons[i];
                _log.Log(_attempt, 0f, "answer_reason", _reason);
                ShowResult();
            });
        }

        void ShowResult()
        {
            CurrentState = State.Completed;
            int seenCount = _firedEver.Count(id => events.First(e => e.id == id).type != TemptationEvent.EventType.System);
            int reactedCount = _reactions.Count;

            MuseumSession.SetRecord("DoNothing.status", _success ? "success" : "exit");
            MuseumSession.SetRecord("DoNothing.goal", goalSeconds);
            MuseumSession.SetRecord("DoNothing.best", _best.ToString("F1"));
            MuseumSession.SetRecord("DoNothing.attempts", _attempt);
            MuseumSession.SetRecord("DoNothing.resets", _resetCount);
            MuseumSession.SetRecord("DoNothing.first_reset", _firstResetAt.ToString("F1"));
            MuseumSession.SetRecord("DoNothing.events_seen", string.Join("|", _firedEver));
            MuseumSession.SetRecord("DoNothing.events_reacted", string.Join("|", _reactions.Select(kv => $"{kv.Key}:{kv.Value}")));
            MuseumSession.SetRecord("DoNothing.wanted", _wanted);
            MuseumSession.SetRecord("DoNothing.reason", _reason);

            ExhibitionFlow.Issue("DoNothing", _success);
            if (!resultPanel) return;
            resultPanel.Show(true);
            resultPanel.SetHeader("THE MUSEUM OF LIES · VISITOR RECORD / 04", "DO NOTHING — 당신이 기다린 시간", Accent);
            resultPanel.SetOutcome(_success ? ResultPanel.Outcome.Success : ResultPanel.Outcome.Ended, _success ? "도전 성공" : "도전 종료");
            resultPanel.ClearRows();
            resultPanel.AddRow("최고 연속 대기", TimerDisplay.FormatElapsed(Mathf.Min(_best, goalSeconds)), true);
            resultPanel.AddRow("총 도전 / 초기화", $"{_attempt}회 / {_resetCount}회");
            resultPanel.AddRow("최초 초기화까지", _firstResetAt < 0f ? "—" : TimerDisplay.FormatElapsed(_firstResetAt));
            resultPanel.AddRow("만난 유혹 / 반응한 유혹", $"{seenCount}개 / {reactedCount}개");
            resultPanel.AddRow("가장 확인하고 싶었던 것", _wanted, false, false);
            if (_resetCount > 0) resultPanel.AddRow("행동한 이유", _reason, false, false);
            resultPanel.SetFootnote("당신에게 배정된 업무는 아무것도 하지 않는 것이었습니다. 그러나 이 공간은 당신에게 계속해서 행동할 이유를 제공했습니다. 성공과 종료 모두 관람 완료로 기록됩니다.");
        }

        void Retry()
        {
            if (CurrentState != State.Completed) return;
            _log?.Log(_attempt, 0f, "retry_session");
            EnterIntroduction(false);
            BeginSession();
        }

        void FinishVisit()
        {
            _log?.Log(_attempt, 0f, "visit_complete");
            _log?.Close(); _log = null;
            onVisitComplete?.Invoke();
            MuseumSession.CompleteExhibition("DoNothing", _success);
            if (SceneTransition.CanLoad("CentralHall")) SceneTransition.Load("CentralHall");
            else EnterIntroduction(false);
        }

        // ───────────────────────── Helpers ─────────────────────────

        bool TrackingValid()
        {
#if !UNITY_EDITOR
            if (!Application.isFocused) return false;   // Quest system menu / headset off
#endif
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!head.isValid) return true;
            if (head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out bool present) && !present) return false;
            if (head.TryGetFeatureValue(UnityEngine.XR.CommonUsages.isTracked, out bool tracked) && !tracked) return false;
            return true;
        }

        void SetExitProgress(float v)
        {
            if (!exitProgress) return;
            exitProgress.SetValue(v);
        }

        static void Count(Dictionary<string, int> d, string k) { d.TryGetValue(k, out int n); d[k] = n + 1; }

        Vector3 HeadForwardLocal()
        {
            if (rig == null || rig.head == null) return Vector3.forward;
            return rig.origin ? rig.origin.InverseTransformDirection(rig.head.forward) : rig.head.forward;
        }
        float RawYaw() { var f = HeadForwardLocal(); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
        float RawPitch() { var f = HeadForwardLocal(); return Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg; }

        /// <summary>Yaw relative to this attempt's front (deg, + = right).</summary>
        public float HeadYaw() => Mathf.DeltaAngle(_baseYaw, RawYaw());
        /// <summary>Pitch relative to this attempt's front (deg, + = up).</summary>
        public float HeadPitch() => RawPitch() - _basePitch;
    }
}
