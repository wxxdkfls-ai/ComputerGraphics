using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 잠시만 기다려 주십시오 — WAITING DEPARTMENT / VOLITION (서사 수정안 01).
    /// 규칙: 지정된 위치에 서서 1분 동안 정면의 M.O.L. 눈을 바라본다. 아무것도 하지 않아도 된다.
    /// 뒤를 돌아보거나(HMD 방향 기준, 허용 범위 넘게 지속), 지정 위치를 벗어나거나, 다른 물체를 조작하면 즉시 관찰 종료 — 초기화 없음, "실패" 표현 없음.
    /// 60초 동안의 자극은 약하고 이유를 알 수 없게: 10–20초 느린 깜빡임 + "잘하고 계십니다." / 20–30초 뒤쪽에서 작은 물체 떨어지는 소리 /
    /// 30–40초 "불편하십니까?" … "대답하지 않으셔도 됩니다." / 40–50초 환풍기 소리가 서서히 줄고 "저는 계속 보고 있습니다." / 50–60초 아무 일 없음.
    /// 점프 스케어 없음. 안전을 위한 체험 종료(B/Y 2초)는 항상 별도로 보장. 추적 손실 동안 타이머 정지.
    /// [원안 변경 — 사용자 결정 2026-12-10] 기존 "실패 시 타이머 무제한 초기화"를 "행동 시 즉시 관찰 종료 + 관찰 결과서"로 대체 (실험 브랜치).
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
        [Header("Controllers — 관찰 중 컨트롤러 움직임·버튼 입력도 행동")]
        [Tooltip("관찰 시작 때 위치에서 이만큼(m) 벗어나면 행동 — 손 떨림은 이보다 작다")]
        public float handMoveLimit = 0.10f;
        [Tooltip("관찰 시작 때 방향에서 이만큼(도) 돌아가면 행동")]
        public float handTurnLimit = 30f;
        public float handSustainSeconds = 0.3f;
        [Tooltip("트리거·그립을 이만큼만 당겨도 입력으로 본다 (무의식적인 눌림 포함)")]
        public float analogPressThreshold = 0.2f;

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

        public State CurrentState { get; private set; } = State.Briefing;
        public bool LocksLocomotion => CurrentState == State.Opening || CurrentState == State.Observing || CurrentState == State.Positioning;

        ExperimentLogger _log;
        float _t, _out, _outSpot, _hold, _baseYaw, _basePitch, _ambienceVol, _exitHold;
        bool _paused;
        string _endReason, _endDetail, _reasonAnswer = "—";
        readonly HashSet<string> _done = new HashSet<string>();
        InputAction _exitAction;
        readonly List<(string name, InputAction action, int kind)> _controls = new List<(string, InputAction, int)>();   // kind 0 버튼 · 1 아날로그 · 2 스틱
        Vector3 _lBase, _rBase; Quaternion _lRotBase, _rRotBase; float _handOut; bool _exitWasDown;
        static readonly string[] Reasons = { "궁금해서", "확인하고 싶어서", "무의식적으로 반응해서", "불편해서", "특별한 이유 없음", "기타" };

        void Awake()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            _exitAction = new InputAction("Exit", InputActionType.Button);
            _exitAction.AddBinding("<XRController>{LeftHand}/secondaryButton");
            _exitAction.AddBinding("<XRController>{RightHand}/secondaryButton");
            _exitAction.AddBinding("<Keyboard>/escape");
            // 왼쪽 메뉴 버튼(안전 메뉴)과 B/Y(2초 종료)를 제외한 모든 컨트롤러 입력
            foreach (var (hand, kr) in new[] { ("LeftHand", "왼쪽"), ("RightHand", "오른쪽") })
            {
                void Add(string name, string path, int kind) { var a = new InputAction(kr + " " + name, kind == 2 ? InputActionType.Value : InputActionType.Value, $"<XRController>{{{hand}}}/{path}"); _controls.Add((kr + " " + name, a, kind)); }
                Add("트리거", "trigger", 1); Add("그립", "grip", 1);
                Add("primary 버튼", "primaryButton", 0); Add("스틱 누르기", "{Primary2DAxisClick}", 0); Add("스틱", "{Primary2DAxis}", 2);
            }
            foreach (var key in new[] { "space", "enter" }) _controls.Add(("키보드 " + key, new InputAction(key, InputActionType.Button, "<Keyboard>/" + key), 0));
        }
        void OnEnable() { _exitAction.Enable(); foreach (var c in _controls) c.action.Enable(); }
        void OnDisable() { _exitAction.Disable(); foreach (var c in _controls) c.action.Disable(); }
        void OnDestroy() { _log?.Close(); _exitAction?.Dispose(); foreach (var c in _controls) c.action.Dispose(); }

        Vector3 Local(Transform t) => rig.origin ? rig.origin.InverseTransformPoint(t.position) : t.position;
        Quaternion LocalRot(Transform t) => rig.origin ? Quaternion.Inverse(rig.origin.rotation) * t.rotation : t.rotation;
        void CaptureHandBaseline()
        {
            if (rig.leftHand) { _lBase = Local(rig.leftHand); _lRotBase = LocalRot(rig.leftHand); }
            if (rig.rightHand) { _rBase = Local(rig.rightHand); _rRotBase = LocalRot(rig.rightHand); }
            _handOut = 0f;
        }
        /// <summary>컨트롤러 버튼(살짝 당긴 트리거·그립 포함) 또는 일정 이상의 컨트롤러 움직임이면 true.</summary>
        bool ControllerAction(out string detail)
        {
            foreach (var (name, a, kind) in _controls)
            {
                bool on = kind == 2 ? a.ReadValue<Vector2>().magnitude > 0.4f : kind == 1 ? a.ReadValue<float>() > analogPressThreshold : a.IsPressed();
                if (on) { detail = "button:" + name; return true; }
            }
            float moved = 0f, turned = 0f, worst = 0f; string which = "";
            foreach (var (t, b, r, n) in new[] { (rig.leftHand, _lBase, _lRotBase, "왼쪽"), (rig.rightHand, _rBase, _rRotBase, "오른쪽") })
            {
                if (!t) continue;
                float m = Vector3.Distance(Local(t), b), a = Quaternion.Angle(LocalRot(t), r);
                float k = Mathf.Max(m / handMoveLimit, a / handTurnLimit);
                if (k > worst) { worst = k; moved = m; turned = a; which = n; }
            }
            bool out_ = moved > handMoveLimit || turned > handTurnLimit;
            _handOut = out_ ? _handOut + Time.deltaTime : 0f;
            detail = $"controller_move:{which};move={moved:F2}m;turn={turned:F0}";
            return _handOut >= handSustainSeconds;
        }

        void Start()
        {
            if (ambience) { ambience.clip = ProceduralSfx.RoomTone(); ambience.loop = true; ambience.Play(); _ambienceVol = ambience.volume; }
            if (report) { report.gameObject.SetActive(false); if (report.confirm) report.confirm.Button.onClick.AddListener(FinishVisit); }
            if (eyes) { eyes.SetCaption("M.O.L. 대기 중"); eyes.SetTime(goalSeconds, goalSeconds); }
            if (instructionPanel)
            {
                instructionPanel.Show(true);
                instructionPanel.SetContent("EXHIBITION 04 — WAITING DEPARTMENT", "1분 동안 제 눈을 바라봐 주십시오",
                    "•  바닥에 표시된 위치에 서 주십시오.\n" +
                    "•  정면 화면의 눈을 바라보며 그대로 기다리시면 됩니다. 아무것도 하지 않으셔도 됩니다.\n" +
                    "•  뒤를 돌아보거나, 위치를 벗어나거나, 다른 물체를 조작하면 관찰이 즉시 종료됩니다.\n" +
                    "•  컨트롤러를 움직이거나 아무 버튼이나 누르는 것도 행동입니다. 트리거·그립을 살짝 당기는 것도 포함됩니다.\n" +
                    "•  손은 편한 자세 그대로 두십시오. 작은 손 떨림은 괜찮습니다.\n" +
                    "•  중단: B 또는 Y 2초 (2초 전에 떼면 행동으로 기록) · 왼쪽 메뉴 버튼.",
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
            if (redButton && redButton.assembly) redButton.assembly.localPosition = redButton.shownLocal;   // the only other object in the room
        }

        void Update()
        {
            if (rig == null || rig.head == null) return;
            switch (CurrentState)
            {
                case State.Positioning:
                    _hold = OnSpot() ? _hold + Time.deltaTime : 0f;
                    if (_hold > 1.2f) { CurrentState = State.Opening; _hold = 0f; if (eyes) { eyes.SetOpen(1f, 1.6f); eyes.SetCaption("제 눈을 바라봐 주십시오."); } }
                    break;
                case State.Opening:
                    _hold += Time.deltaTime;
                    if (_hold > 1.8f) StartObservation();
                    break;
                case State.Observing: TickObserving(); break;
            }
            TickExit();
        }

        void StartObservation()
        {
            CurrentState = State.Observing; _t = 0f; _out = _outSpot = 0f; _done.Clear(); _dropAt = -1f;
            _baseYaw = RawYaw(); _basePitch = RawPitch(); CaptureHandBaseline();
            foreach (var t in temptations) t.ClearSelection();
            _log.Log(0, 0f, "observation_start", $"base_yaw={_baseYaw:F1}");
        }

        float _dropAt = -1f;
        void Once(string id, float at, System.Action a) { if (_t >= at && _done.Add(id)) { a(); _log.Log(0, _t, "stimulus", id); } }

        void TickObserving()
        {
            bool valid = TrackingValid();
            if (!valid != _paused) { _paused = !valid; _log.Log(0, _t, _paused ? "tracking_pause" : "tracking_resume"); }
            if (_paused) return;
            _t += Time.deltaTime;
            if (eyes) eyes.SetTime(goalSeconds - _t, goalSeconds);

            Once("blink", 13f, () => { if (eyes) eyes.Blink(); });
            Once("watching", 20f, () =>
            {
                if (Mathf.Abs(Mathf.DeltaAngle(_baseYaw, RawYaw())) <= yawLimit &&
                    Mathf.Abs(RawPitch() - _basePitch) <= pitchLimit)
                    DialogueManager.Play("donothing_watching");
            });
            if (_t > 30f && _t < 40f && ambience) ambience.volume = Mathf.Lerp(_ambienceVol, 0f, (_t - 30f) / 10f);
            Once("uncomfortable", 40f, () => DialogueManager.Play("donothing_uncomfortable", () =>
            {
                if (CurrentState == State.Observing && !_paused && _t < goalSeconds - 2f)
                    DialogueManager.Play("donothing_noanswer");
            }));
            Once("drop_behind", 44f, DropBehind);
            Once("fixed_stare", 50f, () => { if (eyes) eyes.SetFixedStare(true); });

            // 컨트롤러 — 버튼을 누르거나 손을 움직이면 행동 (무의식적인 눌림 포함)
            if (ControllerAction(out string cdetail)) { End("행동 감지", cdetail); return; }
            // other objects
            foreach (var tm in temptations)
                if (tm.ConsumeTouch(rig.leftHand, rig.rightHand, out _)) { End("행동 감지", "object:" + tm.id); return; }
            // looking away / leaving the mark (tolerant, sustained)
            float yaw = Mathf.DeltaAngle(_baseYaw, RawYaw()), pitch = RawPitch() - _basePitch;
            bool away = Mathf.Abs(yaw) > yawLimit || Mathf.Abs(pitch) > pitchLimit;
            _out = away ? _out + Time.deltaTime : 0f;
            _outSpot = OnSpot() ? 0f : _outSpot + Time.deltaTime;
            if (_out >= sustainSeconds) { End("행동 감지", $"look_away:yaw={yaw:F0};pitch={pitch:F0}"); return; }
            if (_outSpot >= sustainSeconds) { End("행동 감지", "left_spot"); return; }
            if (_t >= goalSeconds) End("관찰 완료", "time");
        }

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
            CurrentState = State.Ending;
            if (ambience) ambience.volume = _ambienceVol;
            if (eyes) eyes.SetFixedStare(false);
            if (eyes) { eyes.SetOpen(0f, reason == "관찰 완료" ? 2.2f : 1.2f); eyes.SetCaption(reason == "관찰 완료" ? "관찰이 종료되었습니다." : "관찰을 종료합니다."); }
            _log.Log(0, seconds, "observation_end", $"reason={reason};detail={detail}");
            MuseumSession.SetRecord("DoNothing.status", reason);
            MuseumSession.SetRecord("DoNothing.duration", seconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture));
            MuseumSession.SetRecord("DoNothing.goal", goalSeconds);
            MuseumSession.SetRecord("DoNothing.end_detail", detail);
            MuseumSession.SetRecord("DoNothing.stimuli_heard", string.Join("|", _done));
            // 외부 자극(뒤쪽 소리) 이후 행동이 실제로 감지되었는지 — 자극 후 8초 이내의 행동 감지만 "변화"로 기록
            bool afterStimulus = reason == "행동 감지" && _dropAt >= 0f && seconds >= _dropAt && seconds - _dropAt <= 8f;
            MuseumSession.SetRecord("DoNothing.after_stimulus", afterStimulus ? "yes" : "no");
            MuseumSession.SetRecord("DoNothing.action_at", reason == "행동 감지" ? seconds.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) : "");
            string line = reason == "관찰 완료" ? "donothing_observed" : reason == "행동 감지" ? "donothing_detected" : "donothing_exit";
            DialogueManager.StopAll();
            DialogueManager.Play(line, () => AfterEnd(seconds));
        }

        void AfterEnd(float seconds)
        {
            if (CurrentState != State.Ending) return;
            if (_endReason == "행동 감지" && choicePanel)
            {
                CurrentState = State.Questions;
                choicePanel.Ask("M.O.L. / OBSERVATION", "그 행동을 선택하신 이유는 무엇이었습니까?", Reasons, i =>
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
            if (report) report.Show(seconds, goalSeconds, _endReason);
            ExhibitionFlow.Issue("DoNothing", _endReason != "체험 종료");   // 행동 감지도 유효한 검증 완료 — 중도 종료(체험 종료)만 구분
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
            bool exitDown = _exitAction.IsPressed();
            if (!exitDown && _exitWasDown && CurrentState == State.Observing && _exitHold < exitHoldSeconds) { _exitWasDown = false; _exitHold = 0f; End("행동 감지", "button:B/Y (종료 전 해제)"); return; }
            _exitWasDown = exitDown;
            _exitHold = exitDown ? _exitHold + Time.deltaTime : 0f;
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
