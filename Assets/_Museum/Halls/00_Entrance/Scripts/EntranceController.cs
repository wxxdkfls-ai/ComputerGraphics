using MuseumOfLies.CentralHall;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.Entrance
{
    /// <summary>
    /// ACT 01 — 초대 (마스터 §11–14). 입구에서 자유롭게 둘러보다가 안내 데스크에 다가가거나 시작 버튼을 누르면 M.O.L. 활성화 →
    /// 환영 대사 → 안전 안내 → 관람객 등록(확신도 5단계) → 등록 대사 → 중앙 전시홀 자동문 개방. 플레이어가 직접 걸어 들어간다.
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
        public Renderer doorLight;
        public Material lightOff, lightOn;
        public AudioSource roomTone;

        enum State { Idle, Welcome, Registering, Registered, Leaving }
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
            if (hallDoor) hallDoor.locked = true;
            if (doorLight && lightOff) doorLight.sharedMaterial = lightOff;
            if (roomTone) { roomTone.clip = ProceduralSfx.RoomTone(); roomTone.loop = true; roomTone.Play(); }
        }

        void Update()
        {
            if (rig == null || rig.head == null) return;
            if (_state == State.Idle && desk)
            {
                var d = rig.head.position - desk.position; d.y = 0f;
                if (d.magnitude < activateDistance) Activate();
            }
            if (_state == State.Registered && hallDoorPlane && hallDoor && hallDoor.IsOpen)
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
            DialogueManager.Play("entrance_welcome", () => DialogueManager.Play("entrance_safety", OpenRegistration));
        }

        void OpenRegistration()
        {
            if (_state != State.Welcome) return;
            _state = State.Registering;
            if (registration) registration.Open();
        }

        void OnRegistered(int confidence)
        {
            MuseumSession.Register(confidence);
            _state = State.Registered;
            _log.Log(0, Time.time - _t0, "visitor_registered", $"visitor={MuseumSession.VisitorId};initial_confidence={confidence}/5");
            DialogueManager.Play("entrance_registered", () =>
            {
                if (hallDoor) hallDoor.locked = false;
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
