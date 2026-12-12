using System.Collections;
using MuseumOfLies.CentralHall;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MuseumOfLies.Entrance
{
    /// <summary>
    /// PROLOGUE (통합 기획 05) — 플레이어는 이미 등록 공간 안에 있다.
    /// 01 초기화("정상적으로 깨어나셨군요") → 02 HUMAN ARCHIVE PROJECT → 03 네 가지 기초 검증 → 안전·기록 안내 →
    /// 04 기본 작동 상태 확인(왼손 · 오른손 · 정면, 버튼 대체 입력, 시간 초과 시 자동 진행) → 05 등록 번호 A-0123 →
    /// 06 사전 자기 평가(4지선다) → 07 내부 통신(눈이 잠시 사라짐) → 08 중앙 홀 문 개방 + 타이틀.
    /// 플레이어를 강제로 움직이지 않는다. 어떤 단계도 진행을 막지 않는다.
    /// </summary>
    public class EntranceController : MonoBehaviour
    {
        public XRRig rig;
        public Transform desk;
        public EntranceBoard board;
        public ChoicePanel selfEval;
        [Tooltip("시작 대기 → 조작 환경 확인 → 준비 완료. 비어 있으면 예전처럼 바로 프롤로그.")]
        public EntranceSystemCheck systemCheck;
        public AutoDoor hallDoor;
        public Transform hallDoorPlane;        // +Z points through the door
        public Collider corridorFloor;
        public Renderer doorLight;
        public Material lightOff, lightOn;
        public AudioSource roomTone;
        public TMP_Text[] titleTexts = new TMP_Text[0];   // 정면 벽 타이틀 — 문이 열릴 때 나타난다
        public Renderer[] titleBars = new Renderer[0];

        [Header("Prologue")]
        public float wakeFadeSeconds = 3.5f;
        public float autoActivateDelay = 4.5f;
        public float checkTimeout = 12f;
        public float altInputHintAfter = 6f;

        public static readonly string[] SelfEvalOptions = { "매우 신뢰합니다.", "어느 정도 신뢰합니다.", "잘 모르겠습니다.", "신뢰하지 않습니다." };
        static readonly int[] SelfEvalScale = { 5, 4, 3, 1 };   // 기존 1–5 확신도 기록과 호환 (진실의 방 비교용)

        enum State { Standby, Idle, Prologue, Registered, Leaving }
        State _state;
        ExperimentLogger _log;
        float _t0;
        AudioSource _beep;
        InputAction _anyButton;

        void Start()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            if (!MuseumSession.Started || MuseumSession.Registered) MuseumSession.Begin();   // the entrance always begins a NEW visit
            _log = new ExperimentLogger("Entrance", "visit");
            _t0 = Time.time;
            _log.Log(0, 0f, "session_start", $"session={MuseumSession.SessionId};visitor={MuseumSession.VisitorId};registration={MuseumSession.RegistrationNo}");
            if (selfEval) selfEval.Hide();
            if (systemCheck)
            {
                // STANDBY: 오프닝 음성·자막·진행 타이머 없음. 사용자가 착용 후 직접 시작해야 프롤로그가 열린다.
                _state = State.Standby;
                if (board) board.Hide();
                SceneTransition.FadeFromBlack(1f);
                systemCheck.Run(BeginPrologue);
            }
            else SceneTransition.FadeFromBlack(wakeFadeSeconds);
            if (hallDoor) hallDoor.locked = true;
            if (doorLight && lightOff) doorLight.sharedMaterial = lightOff;
            if (roomTone) { roomTone.clip = ProceduralSfx.RoomTone(); roomTone.loop = true; roomTone.Play(); }
            SetTitle(0f);
            _beep = gameObject.AddComponent<AudioSource>(); _beep.playOnAwake = false; _beep.spatialBlend = 0f;
            _anyButton = new InputAction("CheckAlt", InputActionType.Button);
            foreach (var b in new[] { "<XRController>{LeftHand}/triggerPressed", "<XRController>{RightHand}/triggerPressed", "<Keyboard>/enter" }) _anyButton.AddBinding(b);
            _anyButton.Enable();
        }

        void OnDestroy() { _log?.Close(); _anyButton?.Dispose(); }

        /// <summary>준비 완료 화면에서 '검증 시작'을 누른 뒤 (화면이 어두운 상태) — 각성 페이드와 함께 첫 대사부터 시작.</summary>
        void BeginPrologue()
        {
            if (_state != State.Standby) return;   // 한 번만
            _t0 = Time.time;
            _log.Log(0, 0f, "main_start", $"system_check={MuseumSession.Record("Registration.system_check")}");
            SceneTransition.FadeFromBlack(wakeFadeSeconds);
            _state = State.Prologue;
            StartCoroutine(Prologue());
        }

        void Update()
        {
            if (rig == null || rig.head == null) return;
            if (_state == State.Idle)
            {
                bool near = false;
                if (desk) { var d = rig.head.position - desk.position; d.y = 0f; near = d.magnitude < 1.8f; }
                if (near || Time.time - _t0 > autoActivateDelay) { _state = State.Prologue; StartCoroutine(Prologue()); }
            }
            if (_state == State.Registered && hallDoorPlane && hallDoor && !hallDoor.locked)
            {
                var local = hallDoorPlane.InverseTransformPoint(rig.head.position);
                if (Mathf.Abs(local.x) < 1.2f && local.z > 0.6f) Leave();
            }
        }

        static IEnumerator Say(string id, float timeout = 60f)
        {
            bool done = false; if (!DialogueManager.Play(id, () => done = true)) done = true;
            float t = 0f; while (!done && t < timeout) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator Prologue()
        {
            _log.Log(0, Time.time - _t0, "mol_activated");
            // SCENE 01 — 초기화
            yield return Say("entrance_welcome");
            // SCENE 02 — 박물관의 목적
            if (board) { board.Show(0); StartCoroutine(board.RevealProjectAll(1.6f)); }
            yield return Say("entrance_purpose");
            // SCENE 03 — 네 가지 기초 검증
            if (board) board.Show(1);
            yield return new WaitForSeconds(0.8f);
            yield return SayAssessments();
            // 체험 전 기록·종료 안내 (통합 기획 26 — 반전을 위해 숨기지 않는다)
            yield return Say("entrance_safety");
            // SCENE 04 — 기본 작동 상태 확인
            if (board) board.Hide();
            yield return Say("entrance_check_intro");
            yield return Check("left", "entrance_check_left", "entrance_check_left_ok", () => Raised(rig.leftHand));
            yield return Check("right", "entrance_check_right", "entrance_check_right_ok", () => Raised(rig.rightHand));
            yield return Check("front", "entrance_check_front", null, FacingFront);
            if (MuseumSession.Record("Registration.check_left") == "motion" &&
                MuseumSession.Record("Registration.check_right") == "motion" &&
                MuseumSession.Record("Registration.check_front") == "motion")
                yield return Say("entrance_check_ok");
            _log.Log(0, Time.time - _t0, "system_check", $"left={MuseumSession.Record("Registration.check_left")};right={MuseumSession.Record("Registration.check_right")};front={MuseumSession.Record("Registration.check_front")}");
            // SCENE 05 — 등록 번호 발급
            if (board) board.Show(2);
            MuseumSession.SetRecord("Registration.number", MuseumSession.RegistrationNo);
            yield return Say("entrance_number");
            // SCENE 06 — 사전 자기 평가
            yield return Say("entrance_selfeval");
            if (board) board.Hide();
            int answer = -1; bool answered = false; float asked = Time.time;
            if (selfEval) selfEval.Ask("HUMAN ARCHIVE PROJECT  ·  " + MuseumSession.RegistrationNo, "귀하는 자신의 감각과 판단을 신뢰하십니까?", SelfEvalOptions, i => { answer = i; answered = true; });
            else answered = true;
            while (!answered) yield return null;
            if (selfEval) selfEval.Hide();
            string text = answer < 0 ? "응답 없음" : SelfEvalOptions[answer];
            MuseumSession.SetRecord("Registration.self_trust", text);
            MuseumSession.SetRecord("Registration.self_trust_seconds", (Time.time - asked).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            MuseumSession.Register(answer < 0 ? 3 : SelfEvalScale[answer]);
            _log.Log(0, Time.time - _t0, "self_assessment", text);
            yield return Say("entrance_registered");
            // SCENE 07 — 내부 통신 (눈이 잠시 사라진다)
            yield return new WaitForSeconds(0.8f);
            MolTerminal.SetEyesVisible(false);
            yield return new WaitForSeconds(0.9f);
            yield return Say("internal_entrance");
            Beep();
            yield return new WaitForSeconds(1.2f);
            MolTerminal.SetEyesVisible(true);
            yield return new WaitForSeconds(0.6f);
            yield return Say("entrance_thanks_wait");
            // SCENE 08 — 중앙 홀 입장 (문이 열리고 타이틀)
            _state = State.Registered;
            if (hallDoor) hallDoor.locked = false;
            if (rig) rig.EnsureTeleportArea(corridorFloor);
            if (doorLight && lightOn) doorLight.sharedMaterial = lightOn;
            yield return Say("entrance_open");
            for (float t = 0; t < 3f; t += Time.deltaTime) { SetTitle(Mathf.SmoothStep(0, 1, t / 3f)); yield return null; }
            SetTitle(1f);
        }

        IEnumerator SayAssessments()
        {
            // 항목을 말할 때마다 화면의 해당 줄이 나타난다 (대사 줄 번호와 동기화)
            bool done = false; if (!DialogueManager.Play("entrance_assessments", () => done = true)) done = true;
            int shown = 0;
            while (!done)
            {
                int line = DialogueManager.Instance ? DialogueManager.Instance.CurrentLine : 0;
                while (board && shown < 4 && line >= shown + 1) board.RevealAssessment(shown++);
                yield return null;
            }
            while (board && shown < 4) board.RevealAssessment(shown++);
        }

        bool Raised(Transform hand) => hand && rig.head && hand.position.y > rig.head.position.y - 0.2f;
        bool FacingFront()
        {
            if (!desk || !rig.head) return true;
            var to = desk.position + Vector3.up * 1.5f - rig.head.position;
            return Vector3.Angle(rig.head.forward, to) < 20f;
        }

        IEnumerator Check(string key, string prompt, string ok, System.Func<bool> passed)
        {
            yield return Say(prompt);
            float t0 = Time.time, held = 0f; bool hinted = false; string how = "timeout";
            _anyButton.WasPressedThisFrame();
            while (Time.time - t0 < checkTimeout)
            {
                held = passed() ? held + Time.deltaTime : 0f;
                if (held > 0.35f) { how = "motion"; break; }
                if (_anyButton.WasPressedThisFrame()) { how = "button"; break; }   // 신체 움직임이 어려운 사용자를 위한 대체 입력
                if (!hinted && Time.time - t0 > altInputHintAfter) { hinted = true; DialogueManager.Play("entrance_check_alt"); }
                yield return null;
            }
            MuseumSession.SetRecord("Registration.check_" + key, how);
            Beep();
            if (ok != null && how == "motion") yield return Say(ok); else yield return new WaitForSeconds(0.6f);
        }

        void Beep() { if (_beep) _beep.PlayOneShot(ProceduralSfx.Ding(), 0.35f); }

        void SetTitle(float a)
        {
            foreach (var t in titleTexts) if (t) { var c = t.color; c.a = a; t.color = c; }
            foreach (var r in titleBars) if (r) r.enabled = a > 0.5f;
        }

        void Leave()
        {
            _state = State.Leaving;
            _log.Log(0, Time.time - _t0, "to_central_hall");
            _log.Close();
            MuseumSession.Export();
            if (SceneTransition.CanLoad("CentralHall")) SceneTransition.Load("CentralHall");
        }
    }
}
