using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.CentralHall
{
    public class CentralHallController : MonoBehaviour
    {
        public XRRig rig;
        public List<Gate> gates = new List<Gate>();
        public EntrySurvey entrySurvey;          // legacy (moved to the entrance) — unused when null
        public Transform defaultSpawn;
        public AudioSource roomTone;
        public TMPro.TMP_Text status, objective, goal, lockLabel;
        public GameObject route;
        float lastProgress, bestDistance, nextGoalUpdate;
        bool reminded;

        [Header("Final exhibition (Truth Room)")]
        public AutoDoor truthDoor;
        public Transform truthDoorPlane;         // +Z points into the Truth Room
        public GameObject[] truthBarriers;       // velvet rope, stair blocker
        public Renderer truthLight;
        public Material truthLightOff, truthLightOn;
        public TMPro.TMP_Text truthPlacard;

        [Header("Experiment")]
        [Tooltip("Head-direction cone (deg) that counts as looking at a door")]
        public float gazeConeDeg = 12f;

        public static readonly Dictionary<string, string> HallScene = new Dictionary<string, string>
        {
            { "Weight", "Weight" }, { "Ability", "Ability" }, { "DoNothing", "DoNothing" }
        };
        public static string HallName(string id) => MuseumExhibitions.Get(id)?.titleKr ?? id;   // public title (공통 설정 MuseumExhibitions)

        ExperimentLogger _log;
        float _t0;
        bool _entering;
        readonly float[] _gaze = new float[3];
        bool _choiceMade;
        readonly HashSet<int> _unavailableShown = new HashSet<int>();

        void Start()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            bool returning = MuseumSession.Started && MuseumSession.VisitOrder.Count > 0;
            MuseumSession.EnsureStarted();   // launched directly (dev) → a session without registration

            _log = new ExperimentLogger("CentralHall", "fixed_doors");
            _t0 = Time.time;
            _choiceMade = MuseumSession.FirstExhibition != null;
            _log.Log(0, 0f, returning ? "return" : "visit_start",
                $"session={MuseumSession.SessionId};visitor={MuseumSession.VisitorId};completed={string.Join("|", MuseumSession.Completed)};count={MuseumSession.CompletedCount}/{MuseumSession.RequiredCount};last={MuseumSession.CurrentHall}");

            foreach (var g in gates)
            {
                string hall = MuseumSession.GateToHall[g.index];
                g.ApplyHall(hall);
                g.SetState(MuseumSession.Completed.Contains(hall), SceneTransition.CanLoad(HallScene[hall]));
                g.ShowComingSoon(false);
                var gate = g;
                g.door.Opened += () => _log.Log(MuseumSession.VisitOrder.Count, Time.time - _t0, "door_open", $"gate={gate.positionLabel};hall={MuseumSession.GateToHall[gate.index]}");
            }

            // spawn in front of the door you came out of, otherwise at the entrance side
            Transform spawn = defaultSpawn;
            if (returning && MuseumSession.LastGate >= 0)
            {
                var g = gates.FirstOrDefault(x => x.index == MuseumSession.LastGate);
                if (g && g.returnSpawn) spawn = g.returnSpawn;
            }
            if (spawn && rig && rig.origin) rig.origin.position = spawn.position;
            if (entrySurvey) entrySurvey.gameObject.SetActive(false);

            RefreshStatus();
            int state = MuseumSession.CompletedCount;
            if (roomTone) { roomTone.clip = ProceduralSfx.RoomTone(); roomTone.loop = true; roomTone.Play(); }
            if (MuseumSession.AnnouncedProgress != state)
            {
                MuseumSession.AnnouncedProgress = state;
                if (state == 3) gameObject.AddComponent<AudioSource>().PlayOneShot(ProceduralSfx.Success(), .65f);
                DialogueManager.Play(new[] { "choose_gate", "one_done", "two_done", "registration_open" }[state]);
            }
            if (MuseumSession.FinalUnlocked)
            {
                var display = goal.transform.parent;
                display.SetParent(rig.head, false);
                display.localPosition = new Vector3(0,.45f,1.55f);
                display.gameObject.SetActive(true);
                lastProgress = Time.time;
                bestDistance = float.PositiveInfinity;
            }
            MuseumSession.CurrentHall = null;
        }

        public void RefreshStatus()
        {
            int count = MuseumSession.CompletedCount;
            bool open = MuseumSession.FinalUnlocked;
            truthDoor.locked = !open;
            truthLight.sharedMaterial = open ? truthLightOn : truthLightOff;
            route.SetActive(open);
            truthPlacard.text = open ? "퇴실 절차   ·   OPEN" : "퇴실 절차   ·   LOCKED";
            lockLabel.text = open ? "<size=44>개방되었습니다</size>\n회색 문을 통과하십시오." : "<size=44>잠겨 있습니다</size>\n세 가지 인증 완료 후 개방";
            truthPlacard.color = open ? MuseumPalette.Success : MuseumPalette.Charcoal;
            status.text = $"EXIT AUTHORIZATION\n퇴실 승인 진행 현황     {count}/3\n";
            string[] icons = { "●", "▲", "■" };
            foreach (var info in MuseumExhibitions.All)
            {
                string color = ColorUtility.ToHtmlStringRGB(info.Color);
                string state = MuseumSession.Completed.Contains(info.id) ? "완료" : "미완료";
                status.text += $"\n<color=#{color}>{icons[info.number-1]}</color>  {info.code}<pos=1850>{state}";
            }
            objective.text = open
                ? "EXIT AUTHORIZED   ·   퇴실 승인\n<size=210>3/3</size>\n퇴실 승인 · 회색 문으로 이동하기\n바닥 화살표를 따라가십시오."
                : "현재 목표\n\n세 가지 인증을 완료하고\n박물관에서 나가기\n\n순서는 자유입니다.\n\n왼쪽 스틱으로 이동하면\n문이 자동으로 열립니다.";
        }

        void Update()
        {
            if (rig == null || rig.head == null || _entering) return;
            Vector3 head = rig.head.position;

            if (!_choiceMade)
                foreach (var g in gates)
                {
                    Vector3 to = g.transform.position + Vector3.up * 1.5f - head;
                    if (Vector3.Angle(rig.head.forward, to) < gazeConeDeg) _gaze[g.index] += Time.deltaTime;
                }

            foreach (var g in gates)
            {
                if (!g.door.IsOpen) continue;
                if (g.DepthInside(head) > g.enterDepth) { Enter(g); break; }
            }

            if (MuseumSession.FinalUnlocked && truthDoor && truthDoorPlane && Time.time >= nextGoalUpdate)
            {
                nextGoalUpdate = Time.time + .1f;
                var delta = Vector3.ProjectOnPlane(truthDoorPlane.position - head, Vector3.up);
                float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(rig.head.forward,Vector3.up), delta, Vector3.up);
                string direction = Mathf.Abs(angle) < 25 ? "정면" : angle > 0 ? "오른쪽" : "왼쪽";
                goal.text = $"<mark=#F5F3ECF0>  3/3   퇴실 승인 · 회색 문으로 이동하기    {direction}  {delta.magnitude:0.0} m  </mark>";
                if (delta.magnitude < bestDistance - .4f) { bestDistance = delta.magnitude; lastProgress = Time.time; }
                if (!reminded && Time.time - lastProgress > 18 && DialogueManager.Instance && !DialogueManager.Instance.IsPlaying)
                    reminded = DialogueManager.Play("registration_hint");
            }
            if (MuseumSession.FinalUnlocked && truthDoor && truthDoor.IsOpen && truthDoorPlane)
            {
                var local = truthDoorPlane.InverseTransformPoint(head);
                if (Mathf.Abs(local.x) < 1.2f && local.z > 0.45f) EnterTruthRoom();   // step up to the open door
            }
        }

        void Enter(Gate g)
        {
            string hall = MuseumSession.GateToHall[g.index];
            string scene = HallScene[hall];
            bool available = SceneTransition.CanLoad(scene);
            if (!available && _unavailableShown.Contains(g.index)) return;
            if (!available) _unavailableShown.Add(g.index);
            int order = MuseumSession.VisitOrder.Count + 1;
            bool revisit = MuseumSession.Completed.Contains(hall);
            string gaze = _choiceMade ? "" : ";gaze=" + string.Join("|", gates.OrderBy(x => x.index).Select(x => $"{MuseumSession.GateToHall[x.index]}:{_gaze[x.index]:F1}"));
            _log.Log(order, Time.time - _t0, available ? "gate_enter" : "gate_enter_unavailable",
                $"gate={g.positionLabel};hall={hall};order={order};first_choice={(!_choiceMade)};revisit={revisit}{gaze}");
            if (!available) { g.ShowComingSoon(true); return; }
            _entering = true;
            _choiceMade = true;
            MuseumSession.Enter(g.index);
            _log.Close();
            SceneTransition.Load(scene);
        }

        void EnterTruthRoom()
        {
            if (!SceneTransition.CanLoad("TruthRoom")) return;
            _entering = true;
            _log.Log(0, Time.time - _t0, "truth_room_enter", $"count={MuseumSession.CompletedCount}");
            _log.Close();
            SceneTransition.Load("TruthRoom");
        }

        void OnDestroy() { _log?.Close(); }
    }
}
