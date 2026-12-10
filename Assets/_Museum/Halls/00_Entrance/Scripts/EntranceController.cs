using MuseumOfLies.CentralHall;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.Entrance
{
    /// <summary>
    /// PROLOGUE — 각성 (서사 기획 05). 검은 화면에서 천천히 밝아짐 → M.O.L. "정상적으로 깨어나셨군요" →
    /// 손 움직이기·주변 둘러보기(VR 조작 튜토리얼, 시간 초과 시 자동 진행) → 안전 안내 → 관람 전 확인 절차(5문항) →
    /// "응답이 정상적으로 기록되었습니다" → 중앙 전시홀 자동문 개방. 플레이어가 직접 걸어 들어간다.
    /// </summary>
    public class EntranceController : MonoBehaviour
    {
        public XRRig rig;
        public Transform desk;
        public float activateDistance = 1.8f;
        public PhysicalButton startButton;
        public RegistrationPanel registration;
        public AutoDoor hallDoor;
        public Transform hallDoorPlane;        // +Z points through the door
        public Collider corridorFloor;
        public Renderer doorLight;
        public Material lightOff, lightOn;
        public AudioSource roomTone;

        [Header("Prologue (각성)")]
        public float wakeFadeSeconds = 3.5f;
        public float autoActivateDelay = 4.5f;      // M.O.L. speaks on its own after waking
        public float checkTimeout = 12f;            // tutorial steps never block
        public float handPathNeeded = 0.35f;        // metres of hand movement (both hands summed)
        public float lookRangeNeeded = 70f;         // degrees of head yaw range

        enum State { Idle, Welcome, CheckHands, CheckLook, Registering, Registered, Leaving }
        State _state;
        ExperimentLogger _log;
        float _t0;

        void Start()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            if (!MuseumSession.Started || MuseumSession.Registered) MuseumSession.Begin();   // the entrance always begins a NEW visit
            _log = new ExperimentLogger("Entrance", "visit");
            _t0 = Time.time;
            _log.Log(0, 0f, "session_start", $"session={MuseumSession.SessionId};visitor={MuseumSession.VisitorId}");
            if (startButton) startButton.Pressed += Activate;
            if (registration) { registration.gameObject.SetActive(false); registration.Registered += OnRegistered; }
            SceneTransition.FadeFromBlack(wakeFadeSeconds);
            if (hallDoor) hallDoor.locked = true;
            if (doorLight && lightOff) doorLight.sharedMaterial = lightOff;
            if (roomTone) { roomTone.clip = ProceduralSfx.RoomTone(); roomTone.loop = true; roomTone.Play(); }
        }

        float _stepT, _handPath, _yawMin, _yawMax;
        Vector3 _lPrev, _rPrev;

        void Update()
        {
            if (rig == null || rig.head == null) return;
            if (_state == State.Idle)
            {
                bool near = false;
                if (desk) { var d = rig.head.position - desk.position; d.y = 0f; near = d.magnitude < activateDistance; }
                if (near || Time.time - _t0 > autoActivateDelay) Activate();
            }
            if (_state == State.CheckHands)
            {
                if (rig.leftHand) { _handPath += (rig.leftHand.position - _lPrev).magnitude; _lPrev = rig.leftHand.position; }
                if (rig.rightHand) { _handPath += (rig.rightHand.position - _rPrev).magnitude; _rPrev = rig.rightHand.position; }
                if (_handPath > handPathNeeded || Time.time - _stepT > checkTimeout) StartLookCheck(_handPath > handPathNeeded);
            }
            else if (_state == State.CheckLook)
            {
                float yaw = Mathf.DeltaAngle(0f, rig.head.eulerAngles.y);
                _yawMin = Mathf.Min(_yawMin, yaw); _yawMax = Mathf.Max(_yawMax, yaw);
                if (_yawMax - _yawMin > lookRangeNeeded || Time.time - _stepT > checkTimeout) FinishChecks(_yawMax - _yawMin > lookRangeNeeded);
            }
            if (_state == State.Registered && hallDoorPlane && hallDoor && !hallDoor.locked)
            {
                var local = hallDoorPlane.InverseTransformPoint(rig.head.position);
                if (Mathf.Abs(local.x) < 1.2f && local.z > 0.6f) Leave();
            }
        }

        void Activate()
        {
            if (_state != State.Idle) return;
            _state = State.Welcome;
            _log.Log(0, Time.time - _t0, "mol_activated");
            DialogueManager.Play("entrance_welcome", StartHandCheck);
        }

        void StartHandCheck()
        {
            if (_state != State.Welcome) return;
            _state = State.CheckHands; _stepT = Time.time; _handPath = 0f;
            if (rig.leftHand) _lPrev = rig.leftHand.position;
            if (rig.rightHand) _rPrev = rig.rightHand.position;
            DialogueManager.Play("entrance_check_hands");
        }

        void StartLookCheck(bool handsDone)
        {
            MuseumSession.SetRecord("Registration.hand_check", handsDone ? "done" : "timeout");
            _state = State.CheckLook; _stepT = Time.time;
            _yawMin = _yawMax = Mathf.DeltaAngle(0f, rig.head.eulerAngles.y);
            DialogueManager.Play("entrance_check_look");
        }

        void FinishChecks(bool lookDone)
        {
            MuseumSession.SetRecord("Registration.look_check", lookDone ? "done" : "timeout");
            _state = State.Welcome;
            _log.Log(0, Time.time - _t0, "body_check", $"hands={MuseumSession.Record("Registration.hand_check")};look={MuseumSession.Record("Registration.look_check")}");
            DialogueManager.Play("entrance_check_ok", () =>
                DialogueManager.Play("identity_operational", () => DialogueManager.Play("entrance_safety", OpenRegistration)));
        }

        void OpenRegistration()
        {
            if (_state != State.Welcome) return;
            _state = State.Registering;
            if (registration) registration.Open();
        }

        void OnRegistered()
        {
            var a = registration.Answers;
            for (int i = 0; i < a.Length; i++) MuseumSession.SetRecord("Registration." + RegistrationPanel.RecordKeys[i], a[i]);
            MuseumSession.SetRecord("Registration.human", registration.HumanAnswer);
            MuseumSession.Register(a[2]);   // 03 "자신의 판단을 신뢰하십니까?" = 입장 시 확신도 (진실의 방에서 같은 질문으로 비교)
            _state = State.Registered;
            _log.Log(0, Time.time - _t0, "visitor_registered", $"visitor={MuseumSession.VisitorId};answers={string.Join("|", a)};human={registration.HumanAnswer}");
            DialogueManager.Play("entrance_registered", () =>
            {
                if (hallDoor) hallDoor.locked = false;
                if (rig) rig.EnsureTeleportArea(corridorFloor);
                if (doorLight && lightOn) doorLight.sharedMaterial = lightOn;
            });
        }

        void Leave()
        {
            _state = State.Leaving;
            _log.Log(0, Time.time - _t0, "to_central_hall");
            _log.Close();
            MuseumSession.Export();
            if (SceneTransition.CanLoad("CentralHall")) SceneTransition.Load("CentralHall");
        }

        void OnDestroy() { _log?.Close(); }
    }
}
