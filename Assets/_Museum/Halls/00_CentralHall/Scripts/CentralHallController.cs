using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.CentralHall
{
    /// <summary>
    /// 중앙 전시홀 (마스터 §15–19, §28). 네 출입문은 고정 배치·번호·제목·상태 공개.
    /// 메인 스토리는 방문 순서가 아니라 "고유 완료 개수"로 진행: 복귀할 때마다 미완성 전시대에 기록 모듈이 등록되고,
    /// 진행도별 M.O.L. 대사는 같은 상태에서 다시 재생하지 않는다. 모든 기록이 모이면 최종 전시실 문이 열린다(강제 이동 없음).
    /// 기록: 첫 선택 전시실·선택까지 시간·문별 응시 시간·방문 순서·재입장 (제목이 공개되어 있으므로 선호도 단일 지표로 해석하지 않는다).
    /// </summary>
    public class CentralHallController : MonoBehaviour
    {
        public XRRig rig;
        public List<Gate> gates = new List<Gate>();
        public EntrySurvey entrySurvey;          // legacy (moved to the entrance) — unused when null
        public Transform defaultSpawn;
        public AudioSource roomTone;
        public UnfinishedExhibit exhibit;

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
            { "Weight", "Weight" }, { "Body", "Body" }, { "Ability", "Ability" }, { "DoNothing", "DoNothing" }
        };
        public static string HallName(string id) => MuseumExhibitions.Get(id)?.titleKr ?? id;   // public title (공통 설정 MuseumExhibitions)

        ExperimentLogger _log;
        float _t0;
        bool _entering;
        readonly float[] _gaze = new float[4];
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
            if (spawn && rig && rig.origin) rig.origin.SetPositionAndRotation(spawn.position, spawn.rotation);
            if (entrySurvey) entrySurvey.gameObject.SetActive(false);

            // arriving modules + progress line (by unique completed count; each state's line plays once)
            string arrived = returning && MuseumSession.Completed.Contains(MuseumSession.CurrentHall) ? MuseumSession.CurrentHall : null;
            if (exhibit) exhibit.Refresh(arrived);
            ApplyFinalDoor();
            int state = MuseumSession.FinalUnlocked ? 4 : Mathf.Min(MuseumSession.CompletedCount, 3);
            if (MuseumSession.AnnouncedProgress != state)
            {
                MuseumSession.AnnouncedProgress = state;
                // 3/4 — 짧은 내부 통신 뒤 아무 일 없었다는 듯 정상 안내로 돌아온다 (통합 기획 06)
                if (state == 3) DialogueManager.Play("hall_state_3", () => StartCoroutine(InternalReport()));
                else if (state == 4) DialogueManager.Play("hall_state_4", () => DialogueManager.Play("hall_final_door"));
                else DialogueManager.Play("hall_state_" + state);
                _log.Log(0, Time.time - _t0, "progress_state", $"{state}");
            }
            MuseumSession.CurrentHall = null;
            if (roomTone) { roomTone.clip = ProceduralSfx.RoomTone(); roomTone.loop = true; roomTone.Play(); }
        }

        System.Collections.IEnumerator InternalReport()
        {
            yield return new WaitForSeconds(1.2f);
            MolTerminal.SetEyesVisible(false);
            yield return new WaitForSeconds(0.8f);
            bool done = false; if (!DialogueManager.Play("internal_hall_3", () => done = true)) done = true;
            while (!done) yield return null;
            yield return new WaitForSeconds(1.0f);
            MolTerminal.SetEyesVisible(true);
            DialogueManager.Play("hall_state_3_resume");
        }

        void ApplyFinalDoor()
        {
            bool open = MuseumSession.FinalUnlocked;
            if (truthDoor) truthDoor.locked = !open;
            if (truthBarriers != null) foreach (var b in truthBarriers) if (b) b.SetActive(!open);
            if (truthLight && truthLightOn && truthLightOff) truthLight.sharedMaterial = open ? truthLightOn : truthLightOff;
            if (truthPlacard) truthPlacard.text = open
                ? "<size=24>FINAL EXHIBITION</size>\n<b>마지막 전시실</b>\n<size=24>AVAILABLE — 계단 위 회색 문</size>"
                : $"<size=24>FINAL EXHIBITION</size>\n<b>마지막 전시실</b>\n<size=24>LOCKED — 기록 {MuseumSession.CompletedCount} / 4</size>";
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

            if (MuseumSession.FinalUnlocked && truthDoor && truthDoor.IsOpen && truthDoorPlane)
            {
                var local = truthDoorPlane.InverseTransformPoint(head);
                if (Mathf.Abs(local.x) < 1.2f && local.z > -0.9f && local.z < 0.5f) EnterTruthRoom();   // step up to the open door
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
