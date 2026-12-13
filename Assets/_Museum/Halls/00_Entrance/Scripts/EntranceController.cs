using System.Collections;
using MuseumOfLies.CentralHall;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.Entrance
{
    /// <summary>
    /// 앱 시작 씬: 시작 대기 → SYSTEM CHECK(조작 확인) → 준비 완료 → "관람 시작" → 중앙 홀(오프닝·관람 패스 발급).
    /// 플레이어의 역할은 처음부터 관람객이다. 예전 퇴실 인증 프롤로그(Prologue)는 openingInCentralHall=false일 때만 쓰인다.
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

        [Tooltip("true: 관람 시작 후 바로 중앙 홀로 이동해 그곳에서 오프닝을 재생한다 (THE UNFINISHED EXHIBIT)")]
        public bool openingInCentralHall = true;

        [Header("Prologue (legacy)")]
        public float wakeFadeSeconds = 3.5f;
        public float autoActivateDelay = 4.5f;

        public static readonly string[] SelfEvalOptions = { "매우 신뢰합니다.", "어느 정도 신뢰합니다.", "잘 모르겠습니다.", "신뢰하지 않습니다." };
        static readonly int[] SelfEvalScale = { 5, 4, 3, 1 };   // 기존 1–5 확신도 기록과 호환 (진실의 방 비교용)

        enum State { Standby, Idle, Prologue, Registered, Leaving }
        State _state;
        ExperimentLogger _log;
        float _t0;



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

        }

        void OnDestroy() { _log?.Close(); }

        void BeginPrologue()
        {
            if (_state != State.Standby) return;   // 한 번만
            _t0 = Time.time;
            _log.Log(0, 0f, "main_start", $"system_check={MuseumSession.Record("Registration.system_check")}");
            if (openingInCentralHall && SceneTransition.CanLoad("CentralHall"))
            {
                _state = State.Leaving;
                _log.Close(); _log = null;
                MuseumSession.Export();
                SceneTransition.Load("CentralHall");
                return;
            }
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
            if (rig && rig.head && board && selfEval)
            {
                var forward = Vector3.ProjectOnPlane(rig.head.forward, Vector3.up).normalized;
                if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
                float distance = 1.55f;
                foreach (var hit in Physics.RaycastAll(rig.head.position, forward, distance, ~0, QueryTriggerInteraction.Ignore))
                    if (!hit.transform.IsChildOf(rig.origin)) distance = Mathf.Min(distance, Mathf.Max(.5f, hit.distance - .12f));
                foreach (var panel in new[]{board.transform, selfEval.transform})
                {
                    panel.SetPositionAndRotation(rig.head.position + forward * distance, Quaternion.LookRotation(forward));
                    panel.localScale *= distance / 1.55f;
                }
            }
            if (board) board.Show(2);
            MuseumSession.SetRecord("Registration.number", MuseumSession.RegistrationNo);
            yield return Say("mission");
            roomTone.PlayOneShot(ProceduralSfx.DoorWhoosh(.7f));
            yield return new WaitForSeconds(.75f);
            if (board) { board.Show(0); StartCoroutine(board.RevealProjectAll(.35f)); }
            yield return Say("missing_entry");
            yield return Say("entrance_selfeval");
            if (board) board.Hide();
            int answer = -1; bool answered = false; float asked = Time.time;
            if (selfEval) selfEval.Ask("EXIT REQUEST  ·  " + MuseumSession.RegistrationNo, "귀하는 자신의 감각과 판단을 신뢰하십니까?", SelfEvalOptions, i => { answer = i; answered = true; });
            else answered = true;
            while (!answered) yield return null;
            if (selfEval) selfEval.Hide();
            string text = answer < 0 ? "응답 없음" : SelfEvalOptions[answer];
            MuseumSession.SetRecord("Registration.self_trust", text);
            MuseumSession.SetRecord("Registration.self_trust_seconds", (Time.time - asked).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            MuseumSession.Register(answer < 0 ? 3 : SelfEvalScale[answer]);
            _log.Log(0, Time.time - _t0, "self_assessment", text);
            if (board) board.Hide();
            _state = State.Registered;
            if (hallDoor) hallDoor.locked = false;
            if (rig) rig.EnsureTeleportArea(corridorFloor);
            if (doorLight && lightOn) doorLight.sharedMaterial = lightOn;
            yield return Say("go_hall");
            for (float t = 0; t < 3f; t += Time.deltaTime) { SetTitle(Mathf.SmoothStep(0, 1, t / 3f)); yield return null; }
            SetTitle(1f);
        }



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
