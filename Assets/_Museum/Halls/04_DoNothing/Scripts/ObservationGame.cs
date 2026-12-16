using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using XrUsage = UnityEngine.XR.CommonUsages;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 잠시만 기다려 주십시오 — WAITING DEPARTMENT / VOLITION (서사 수정안 01).
    /// 관찰 중 정면을 유지하며 손과 조작 입력을 멈춘다. 유효 행동은 관찰을 종료하고 안전 종료는 별도로 처리한다.
    /// </summary>
    public class ObservationGame : MonoBehaviour
    {
        public enum State { Briefing, Positioning, Opening, Observing, Ending, Questions, Report }

        [Header("Rule")]
        public float goalSeconds = 60f;
        [Tooltip("Head may wander this far from the display before it counts as looking away (deg)")]
        public float yawLimit = 55f, pitchLimit = 40f;
        public float sustainSeconds = 0.7f;
        [Tooltip("Leaving the floor mark by more than this (m, horizontal) ends the observation")]
        public float spotRadius = 0.6f;
        public float exitHoldSeconds = 2f;
        [Header("Controller tolerance")]
        [Min(0.01f)] public float handPositionTolerance = 0.10f;
        [Min(1f)] public float handRotationTolerance = 30f;
        [Min(0.05f)] public float handMotionSustain = 0.3f;
        [Range(0.05f, 1f)] public float analogPressThreshold = 0.2f;
        [Range(0.15f, 1f)] public float stickInputThreshold = 0.4f;

        [Header("Refs")]
        public XRRig rig;
        public ObservationEyes eyes;
        public ObservationReport report;
        public InstructionPanel instructionPanel;
        public ChoicePanel choicePanel;
        public MuseumProgressBar exitProgress;
        public Transform spot;
        public AudioSource ambience, behindAudio, uiAudio;
        public List<Temptation> temptations = new List<Temptation>();
        public RedButtonEvent redButton;
        [Tooltip("외부 자극 타임라인 (바퀴벌레 · 눈동자 · 뒤쪽 소리 · 빨간 버튼 · 실루엣 · 모니터 이상 · 정적)")]
        public ObservationStimuli stimuli;

        public State CurrentState { get; private set; } = State.Briefing;
        public bool LocksLocomotion => CurrentState == State.Opening || CurrentState == State.Observing || CurrentState == State.Positioning;

        ExperimentLogger _log;
        float _t, _out, _outSpot, _hold, _baseYaw, _basePitch, _ambienceVol, _exitHold;
        bool _paused, _briefingFinished;
        readonly ControllerSample _left = new ControllerSample();
        readonly ControllerSample _right = new ControllerSample();
        DialogueManager _observationDialogue;
        bool _previousSkipInput;
        int _restoreSkipFrame = -1;

        sealed class ControllerSample
        {
            public bool hasPose, secondaryPressed;
            public Vector3 position;
            public Quaternion rotation;
            public float motionTime, maxMove, maxTurn;   // 측정 중 최대 위치 변화(m) · 회전 변화(°) — 기록용
            public void Reset()
            {
                hasPose = secondaryPressed = false;
                motionTime = 0f;
            }
        }
        string _endReason, _endDetail, _reasonAnswer = "—";
        readonly HashSet<string> _done = new HashSet<string>();
        InputAction _exitAction;
        static readonly string[] Reasons = { "궁금해서", "확인하고 싶어서", "무의식적으로 반응해서", "불편해서", "특별한 이유 없음", "기타" };

        void Awake()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            _exitAction = new InputAction("Exit", InputActionType.Button);
            _exitAction.AddBinding("<XRController>{LeftHand}/secondaryButton");
            _exitAction.AddBinding("<XRController>{RightHand}/secondaryButton");
            _exitAction.AddBinding("<Keyboard>/escape");
        }
        void OnEnable() => _exitAction.Enable();
        void OnDisable()
        {
            _exitAction.Disable();
            RestoreDialogueInput();
        }

        void RestoreDialogueInput()
        {
            if (_observationDialogue) _observationDialogue.skipInputEnabled = _previousSkipInput;
            _observationDialogue = null;
            _restoreSkipFrame = -1;
        }
        void OnDestroy() { _log?.Close(); _exitAction?.Dispose(); }

        void Start()
        {
            if (ambience) { ambience.clip = ProceduralSfx.RoomTone(); ambience.loop = true; ambience.Play(); _ambienceVol = ambience.volume; }
            if (report) { report.gameObject.SetActive(false); if (report.confirm) report.confirm.Button.onClick.AddListener(FinishVisit); }
            if (eyes) { eyes.SetCaption("M.O.L. 대기 중"); eyes.SetTime(goalSeconds, goalSeconds); }
            if (instructionPanel)
            {
                instructionPanel.Show(true);
                instructionPanel.SetContent("EXHIBITION 03 — WAITING DEPARTMENT", "전시 기록 안정화 절차",
                    "•  왜 — 마지막 전시에 사용될 기록을 안정화합니다.\n" +
                    "•  할 일 — 바닥 표시 위치에 서서 60초 동안 정면의 화면을 바라보기.\n" +
                    "•  조작 — 양손을 편히 두고 버튼·스틱을 조작하지 않기 · B/Y 2초 = 중단\n" +
                    "•  종료 — 60초가 지나거나 행동이 감지되면 절차가 끝나고 기록이 저장됩니다.\n" +
                    "•  획득 — 03 / DO NOTHING 전시 모듈",
                    MuseumPalette.DoNothing, "관찰 시작");
                if (instructionPanel.primaryButton) instructionPanel.primaryButton.Button.onClick.AddListener(Begin);
            }
        }

        void Begin()
        {
            if (CurrentState != State.Briefing) return;
            DialogueManager.StopAll();
            if (instructionPanel) instructionPanel.Show(false);
            _log = new ExperimentLogger("DoNothing", "observation");
            _log.Log(0, 0f, "session_start", $"goal={goalSeconds};yaw={yawLimit};pitch={pitchLimit};spot={spotRadius}");
            CurrentState = State.Positioning; _hold = 0f;
            if (eyes) eyes.SetCaption("지정된 위치에 서 주십시오.");
            if (redButton && redButton.assembly) { redButton.assembly.gameObject.SetActive(true); redButton.assembly.localPosition = redButton.shownLocal; }   // 측면 버튼: 보이지만 어두운 상태 (27초에 켜짐). ResetEvent가 꺼 두므로 다시 켠다
        }

        void Update()
        {
            if (_restoreSkipFrame >= 0 && Time.frameCount >= _restoreSkipFrame) RestoreDialogueInput();
            if (rig == null || rig.head == null) return;
            TickExit();
            if (Time.timeScale == 0f)
            {
                _left.Reset();
                _right.Reset();
                return;
            }
            switch (CurrentState)
            {
                case State.Positioning:
                    _hold = OnSpot() ? _hold + Time.deltaTime : 0f;
                    if (_hold > 1.2f)
                    {
                        CurrentState = State.Opening;
                        _hold = 0f;
                        _briefingFinished = false;
                        if (eyes) { eyes.SetOpen(1f, 1.6f); eyes.SetCaption("제 눈을 바라봐 주십시오."); }
                        DialogueManager.Play("observe_now", () => _briefingFinished = true);
                    }
                    break;
                case State.Opening:
                    _hold += Time.deltaTime;
                    if (_hold > 1.8f && _briefingFinished && TrackingValid()) StartObservation();
                    break;
                case State.Observing: TickObserving(); break;
            }
        }

        void StartObservation()
        {
            CurrentState = State.Observing; _t = 0f; _out = _outSpot = 0f; _done.Clear(); _dropAt = -1f;
            _baseYaw = RawYaw(); _basePitch = RawPitch();
            _left.Reset();
            _right.Reset();
            _left.maxMove = _right.maxMove = _left.maxTurn = _right.maxTurn = 0f;
            _maxYaw = _maxPitch = 0f;
            if (stimuli) stimuli.Begin();
            _observationDialogue = DialogueManager.Instance;
            if (_observationDialogue)
            {
                _previousSkipInput = _observationDialogue.skipInputEnabled;
                _observationDialogue.skipInputEnabled = false;
            }
            if (eyes) eyes.SetCaption("정면의 눈을 바라보세요");
            foreach (var t in temptations) t.ClearSelection();
            _log.Log(0, 0f, "observation_start", $"base_yaw={_baseYaw:F1}");
        }

        float _dropAt = -1f, _maxYaw, _maxPitch;
        void Once(string id, float at, System.Action a) { if (_t >= at && _done.Add(id)) { a(); _log.Log(0, _t, "stimulus", id); } }

        void TickObserving()
        {
            bool valid = TrackingValid();
            if (!valid != _paused) { _paused = !valid; _log.Log(0, _t, _paused ? "tracking_pause" : "tracking_resume"); }
            if (_paused)
            {
                _left.Reset();
                _right.Reset();
                return;
            }
            _t += Time.deltaTime;
            if (eyes) eyes.SetTime(goalSeconds - _t, goalSeconds);

            // 외부 자극 타임라인 (Inspector: ObservationStimuli) — 측정 시작 3초부터
            if (stimuli) stimuli.Tick(_t);
            else Once("drop_behind", 44f, DropBehind);   // 자극 컴포넌트가 없는 이전 씬 호환

            string controllerAction = DetectController(XRNode.LeftHand, _left, "left") ??
                                      DetectController(XRNode.RightHand, _right, "right");
            if (controllerAction != null) { End("행동 감지", controllerAction); return; }
            if (Keyboard.current != null && (Keyboard.current.spaceKey.wasPressedThisFrame ||
                                             Keyboard.current.enterKey.wasPressedThisFrame))
            { End("행동 감지", "button:keyboard"); return; }

            // other objects
            foreach (var tm in temptations)
                if (tm.ConsumeTouch(rig.leftHand, rig.rightHand, out _)) { End("행동 감지", "object:" + tm.id); return; }
            // looking away / leaving the mark (tolerant, sustained)
            float yaw = Mathf.DeltaAngle(_baseYaw, RawYaw()), pitch = RawPitch() - _basePitch;
            _maxYaw = Mathf.Max(_maxYaw, Mathf.Abs(yaw)); _maxPitch = Mathf.Max(_maxPitch, Mathf.Abs(pitch));
            bool away = Mathf.Abs(yaw) > yawLimit || Mathf.Abs(pitch) > pitchLimit;
            _out = away ? _out + Time.deltaTime : 0f;
            _outSpot = OnSpot() ? 0f : _outSpot + Time.deltaTime;
            if (_out >= sustainSeconds) { End("행동 감지", $"look_away:yaw={yaw:F0};pitch={pitch:F0}"); return; }
            if (_outSpot >= sustainSeconds) { End("행동 감지", "left_spot"); return; }
            if (_t >= goalSeconds) End("관찰 완료", "time");
        }

        string DetectController(XRNode node, ControllerSample sample, string side)
        {
            var device = InputDevices.GetDeviceAtXRNode(node);
            if (!device.isValid)
            {
                sample.Reset();
                return null;
            }

            bool secondary = Pressed(device, XrUsage.secondaryButton);
            bool releasedSafetyButton = sample.secondaryPressed && !secondary;
            sample.secondaryPressed = secondary;
            bool gripping = Pressed(device, XrUsage.gripButton) ||
                            (device.TryGetFeatureValue(XrUsage.grip, out float grip) && grip >= analogPressThreshold);
            bool triggering = Pressed(device, XrUsage.triggerButton) ||
                              (device.TryGetFeatureValue(XrUsage.trigger, out float trigger) && trigger >= analogPressThreshold);
            bool safetyHeld = _exitAction.IsPressed();
            bool stickMoved = device.TryGetFeatureValue(XrUsage.primary2DAxis, out Vector2 stick) &&
                              stick.sqrMagnitude >= stickInputThreshold * stickInputThreshold;
            if (!safetyHeld && (releasedSafetyButton || Pressed(device, XrUsage.primaryButton) ||
                triggering || gripping || Pressed(device, XrUsage.primary2DAxisClick) || stickMoved))
                return "controller_input:" + side;

            // An in-progress safety hold takes precedence over pose changes.
            if (safetyHeld ||
                (device.TryGetFeatureValue(XrUsage.isTracked, out bool tracked) && !tracked) ||
                !device.TryGetFeatureValue(XrUsage.devicePosition, out Vector3 position) ||
                !device.TryGetFeatureValue(XrUsage.deviceRotation, out Quaternion rotation))
            {
                sample.hasPose = false;
                sample.motionTime = 0f;
                return null;
            }
            if (!sample.hasPose)
            {
                sample.position = position;
                sample.rotation = rotation;
                sample.hasPose = true;
            }

            sample.maxMove = Mathf.Max(sample.maxMove, (position - sample.position).magnitude);
            sample.maxTurn = Mathf.Max(sample.maxTurn, Quaternion.Angle(rotation, sample.rotation));
            bool moved = (position - sample.position).sqrMagnitude >= handPositionTolerance * handPositionTolerance ||
                         Quaternion.Angle(rotation, sample.rotation) >= handRotationTolerance;
            sample.motionTime = moved ? sample.motionTime + Time.deltaTime : 0f;
            return sample.motionTime >= handMotionSustain ? "controller_motion:" + side : null;
        }

        static bool Pressed(UnityEngine.XR.InputDevice device, InputFeatureUsage<bool> usage) =>
            device.TryGetFeatureValue(usage, out bool value) && value;

        void DropBehind()
        {
            if (behindAudio == null || rig.head == null) return;
            var back = rig.head.position - Vector3.ProjectOnPlane(rig.head.forward, Vector3.up).normalized * 1.8f; back.y = 0.1f;
            behindAudio.transform.position = back;
            behindAudio.PlayOneShot(ProceduralSfx.Clink(), 0.55f);
            _dropAt = _t;
            MuseumSession.SetRecord("DoNothing.stimulus_at", _t.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
        }

        void End(string reason, string detail)
        {
            if (CurrentState != State.Observing && CurrentState != State.Opening && CurrentState != State.Positioning) return;
            float seconds = CurrentState == State.Observing ? Mathf.Min(_t, goalSeconds) : 0f;
            _endReason = reason; _endDetail = detail;
            bool wasObserving = CurrentState == State.Observing;
            CurrentState = State.Ending;
            // 타이머는 위에서 확정됨 → 진행 중 자극 종료 · 남은 자극 취소 · 바퀴벌레/실루엣 정리 · 버튼 끄기
            if (stimuli) stimuli.StopAll();
            if (_observationDialogue) _restoreSkipFrame = Time.frameCount + 1;
            if (ambience) ambience.volume = _ambienceVol;
            if (eyes)
            {
                eyes.SetFixedStare(reason == "행동 감지");
                if (reason == "행동 감지") eyes.SetCaption("");
                else
                {
                    eyes.SetOpen(0f, reason == "관찰 완료" ? 2.2f : 1.2f);
                    eyes.SetCaption("관찰이 종료되었습니다.");
                }
            }
            _log.Log(0, seconds, "observation_end", $"reason={reason};detail={detail}");
            MuseumSession.SetRecord("DoNothing.status", reason);
            MuseumSession.SetRecord("DoNothing.duration", seconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            MuseumSession.SetRecord("DoNothing.goal", goalSeconds);
            MuseumSession.SetRecord("DoNothing.end_detail", detail);
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            bool action = reason == "행동 감지";
            MuseumSession.SetRecord("DoNothing.completed", reason == "관찰 완료" ? "yes" : "no");
            if (action) MuseumSession.SetRecord("DoNothing.action_type", ActionType(detail));
            if (stimuli && wasObserving)
            {
                MuseumSession.SetRecord("DoNothing.stimuli", string.Join("|", stimuli.Occurred.Select(o => $"{o.id}@{o.at.ToString("F1", inv)}")));
                MuseumSession.SetRecord("DoNothing.stimuli_heard", string.Join("|", stimuli.Occurred.Select(o => o.id)));
                // 시간적으로 가장 가까운 직전 자극 — 원인이라고 단정하지 않는다
                if (action && stimuli.Prior(seconds, out var priorId, out var priorAt))
                {
                    MuseumSession.SetRecord("DoNothing.prior_stimulus", priorId);
                    MuseumSession.SetRecord("DoNothing.prior_latency", (seconds - priorAt).ToString("F1", inv));
                    _dropAt = priorAt;
                }
                else _dropAt = -1f;
            }
            else MuseumSession.SetRecord("DoNothing.stimuli_heard", string.Join("|", _done));
            if (wasObserving)
            {
                MuseumSession.SetRecord("DoNothing.head_max_yaw", _maxYaw.ToString("F0", inv));
                MuseumSession.SetRecord("DoNothing.head_max_pitch", _maxPitch.ToString("F0", inv));
                if (_left.hasPose || _left.maxMove > 0f) MuseumSession.SetRecord("DoNothing.hand_max_left_cm", (_left.maxMove * 100f).ToString("F1", inv));
                if (_right.hasPose || _right.maxMove > 0f) MuseumSession.SetRecord("DoNothing.hand_max_right_cm", (_right.maxMove * 100f).ToString("F1", inv));
            }
            // 직전 자극 후 8초 이내의 행동 감지만 "자극 후 변화"로 기록
            bool afterStimulus = action && _dropAt >= 0f && seconds >= _dropAt && seconds - _dropAt <= 8f;
            MuseumSession.SetRecord("DoNothing.after_stimulus", afterStimulus ? "yes" : "no");
            MuseumSession.SetRecord("DoNothing.action_at", reason == "행동 감지" ? seconds.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) : "");
            string line = reason == "관찰 완료" ? "donothing_observed" :
                reason != "행동 감지" ? "donothing_exit" : detail switch
                {
                    "controller_input:left" => "donothing_input_left",
                    "controller_input:right" => "donothing_input_right",
                    "controller_motion:left" => "donothing_motion_left",
                    "controller_motion:right" => "donothing_motion_right",
                    _ => "donothing_detected"
                };
            DialogueManager.StopAll();
            DialogueManager.Play(line, () => AfterEnd(seconds));
        }

        static string ActionType(string detail) =>
            detail.StartsWith("look_away") ? "시선 이탈" :
            detail.StartsWith("controller_input") || detail == "button:keyboard" ? "버튼 입력" :
            detail.StartsWith("controller_motion") ? "손 움직임" :
            detail == "object:red_button" ? "빨간 버튼" :
            detail.StartsWith("object:") ? "물체 접촉" :
            detail == "left_spot" ? "위치 이탈" : detail;

        void AfterEnd(float seconds)
        {
            if (CurrentState != State.Ending) return;
            if (_endReason == "행동 감지" && eyes)
            {
                eyes.SetFixedStare(false);
                eyes.SetOpen(0f, 1.2f);
            }
            if (_endReason == "행동 감지" && choicePanel)
            {
                CurrentState = State.Questions;
                choicePanel.Ask("M.O.L. / OBSERVATION", "그때 어떤 일이 있었습니까?", Reasons, i =>
                {
                    _reasonAnswer = i < 0 ? "응답 없음" : Reasons[i];
                    MuseumSession.SetRecord("DoNothing.reason", _reasonAnswer);
                    ShowReport(seconds);
                });
            }
            else ShowReport(seconds);
        }

        void ShowReport(float seconds)
        {
            CurrentState = State.Report;

            if (_endReason == "체험 종료")
            {
                if (report) report.Show(seconds, goalSeconds, _endReason);
                MuseumSession.SetRecord("DoNothing.interruption", "safety_exit");
                MuseumSession.Export();
                return;
            }
            ExhibitionFlow.Issue("DoNothing", _endReason == "관찰 완료");
            if (report) report.Show(seconds, goalSeconds, _endReason);   // 행동 감지도 유효한 검증 완료 — 중도 종료(체험 종료)만 구분
        }

        void FinishVisit()
        {
            _log?.Log(0, 0f, "visit_complete"); _log?.Close(); _log = null;
            if (SceneTransition.CanLoad("CentralHall")) SceneTransition.Load("CentralHall");
        }

        void TickExit()
        {
            bool active = CurrentState == State.Positioning || CurrentState == State.Opening || CurrentState == State.Observing;
            if (!active) { _exitHold = 0f; if (exitProgress) exitProgress.SetValue(0f); return; }
            _exitHold = _exitAction.IsPressed() ? _exitHold + Time.deltaTime : 0f;
            if (exitProgress) exitProgress.SetValue(_exitHold / exitHoldSeconds);
            if (_exitHold > 0f) MuseumHaptics.Progress(_exitHold / exitHoldSeconds);
            if (_exitHold >= exitHoldSeconds) End("체험 종료", "exit_button");
        }

        bool OnSpot()
        {
            if (spot == null) return true;
            var d = rig.head.position - spot.position; d.y = 0f;
            return d.magnitude <= spotRadius;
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
        Vector3 Fwd() => rig.origin ? rig.origin.InverseTransformDirection(rig.head.forward) : rig.head.forward;
        float RawYaw() { var f = Fwd(); return Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; }
        float RawPitch() { var f = Fwd(); return Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg; }
    }
}
