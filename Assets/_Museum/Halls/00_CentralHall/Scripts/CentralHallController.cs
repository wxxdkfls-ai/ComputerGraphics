using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.CentralHall
{
    /// <summary>
    /// 중앙 홀 — THE UNFINISHED EXHIBIT의 허브.
    /// 오프닝 → 관람 패스 발급 → 중앙 장치에 태그(메인 퀘스트 활성화, 체험관 문 개방) → 체험관에서 모듈 획득 → 슬롯에 직접 삽입(0/3→3/3)
    /// → 전시 활성화 버튼 → 회색 문 개방 → 플레이어가 직접 회색 문을 통과. 진행 상태의 원본은 MuseumSession 하나.
    /// 모듈이 플레이어 자신의 기록이라는 사실은 여기서 절대 말하지 않는다.
    /// </summary>
    public class CentralHallController : MonoBehaviour
    {
        public XRRig rig;
        public List<Gate> gates = new List<Gate>();
        public EntrySurvey entrySurvey;          // legacy — unused when null
        public Transform defaultSpawn;
        public AudioSource roomTone;
        public TMPro.TMP_Text status, objective, goal, lockLabel;
        public GameObject route;

        [Header("Main quest devices")]
        public PassDispenser dispenser;
        public PassScanner scanner;
        public ModuleSocket[] sockets = new ModuleSocket[3];
        public ModuleTray tray;
        public PhysicalButton activateButton, recallButton;
        public Renderer activateLamp;
        public Material activateLampOff, activateLampOn;
        public TMPro.TMP_Text deviceDisplay, deviceProgress;
        public RecordModule modulePrefab;
        public VisitorPass passPrefab;

        [Header("Final exhibition (gray door)")]
        public AutoDoor truthDoor;
        public Transform truthDoorPlane;         // +Z points into the final exhibition room
        public GameObject[] truthBarriers;
        public Renderer truthLight;
        public Material truthLightOff, truthLightOn;
        public TMPro.TMP_Text truthPlacard;

        [Header("Guidance")]
        [Tooltip("회색 문 개방 후 이 시간(s) 동안 가까워지지 않으면 짧은 추가 안내")]
        public float finalHintAfter = 18f;
        [Tooltip("Head-direction cone (deg) that counts as looking at a door")]
        public float gazeConeDeg = 12f;

        public static readonly Dictionary<string, string> HallScene = new Dictionary<string, string>
        {
            { "Weight", "Weight" }, { "Ability", "Ability" }, { "DoNothing", "DoNothing" }
        };
        public static string HallName(string id) => MuseumExhibitions.Get(id)?.titleKr ?? id;

        ExperimentLogger _log;
        float _t0, _lastProgress, _bestDistance, _nextGoalUpdate, _nextLockedHint;
        bool _entering, _reminded, _choiceMade, _teaseLight, _approachSaid, _activating;
        readonly float[] _gaze = new float[3];
        readonly HashSet<int> _unavailableShown = new HashSet<int>();
        AudioSource _sfx;

        void Start()
        {
            if (rig == null) rig = FindFirstObjectByType<XRRig>();
            bool returning = MuseumSession.Started && MuseumSession.VisitOrder.Count > 0;
            MuseumSession.EnsureStarted();
            _sfx = gameObject.AddComponent<AudioSource>(); _sfx.playOnAwake = false;

            _log = new ExperimentLogger("CentralHall", "unfinished_exhibit");
            _t0 = Time.time;
            _choiceMade = MuseumSession.FirstExhibition != null;
            _log.Log(0, 0f, returning ? "return" : "visit_start",
                $"session={MuseumSession.SessionId};visitor={MuseumSession.VisitorId};pass={MuseumSession.PassTagged};registered={string.Join("|", MuseumSession.RegisteredModules)};completed={string.Join("|", MuseumSession.Completed)};last={MuseumSession.CurrentHall}");

            foreach (var g in gates)
            {
                string hall = MuseumSession.GateToHall[g.index];
                g.ApplyHall(hall);
                g.ShowComingSoon(false);
                var gate = g;
                g.door.Opened += () => _log.Log(MuseumSession.VisitOrder.Count, Time.time - _t0, "door_open", $"gate={gate.positionLabel};hall={MuseumSession.GateToHall[gate.index]}");
            }

            Transform spawn = defaultSpawn;
            if (returning && MuseumSession.LastGate >= 0)
            {
                var g = gates.FirstOrDefault(x => x.index == MuseumSession.LastGate);
                if (g && g.returnSpawn) spawn = g.returnSpawn;
            }
            if (spawn && rig && rig.origin) { rig.origin.position = spawn.position; rig.origin.rotation = spawn.rotation; }
            if (entrySurvey) entrySurvey.gameObject.SetActive(false);
            if (roomTone) { roomTone.clip = ProceduralSfx.RoomTone(); roomTone.loop = true; roomTone.Play(); }

            // devices
            PassDock.Ensure(passPrefab);
            foreach (var s in sockets) if (s) { s.ShowInserted(modulePrefab); s.ShowState(); s.Registered += OnRegistered; s.Rejected += OnRejected; }
            if (tray) tray.Refresh();
            if (scanner) scanner.Tagged += OnTagged;
            if (dispenser) dispenser.Issued += () => { Refresh(); DialogueManager.StopAll(); Say("pass_issued"); if (scanner) scanner.Arm(true); };
            if (activateButton) activateButton.Pressed += OnActivate;
            if (recallButton) recallButton.Pressed += Recall;
            MuseumSession.QuestChanged += Refresh;

            Refresh();
            MuseumSession.CurrentHall = null;
            if (MuseumSession.FinalActivated)
            {
                ShowGoalHud();   // 다른 체험관에 다시 다녀와도 회색 문 안내 유지
                foreach (var g in gates) { var bar = g.transform.Find("LightBar"); if (bar && truthLightOff) bar.GetComponent<Renderer>().sharedMaterial = truthLightOff; }
            }
            StartCoroutine(Flow(returning));
        }

        void OnDestroy() { MuseumSession.QuestChanged -= Refresh; _log?.Close(); }

        static bool Say(string id, System.Action done = null) => DialogueManager.Play(id, done);
        static IEnumerator SayAndWait(string id, float timeout = 40f)
        {
            bool done = false; if (!DialogueManager.Play(id, () => done = true)) done = true;
            float t = 0; while (!done && t < timeout) { t += Time.deltaTime; yield return null; }
        }

        IEnumerator Flow(bool returning)
        {
            if (!MuseumSession.PassTagged)
            {
                if (MuseumSession.Record("Quest.opening") == null)
                {
                    MuseumSession.SetRecord("Quest.opening", "played");
                    yield return new WaitForSeconds(1.2f);
                    yield return SayAndWait("opening_a");
                    // "저 문 너머에는…" — 회색 문 위 조명이 켜진다 (문은 잠긴 채)
                    _teaseLight = true; Refresh();
                    if (truthDoor) truthDoor.GetComponent<AudioSource>()?.PlayOneShot(ProceduralSfx.Rise(0.8f), 0.6f);
                    yield return new WaitForSeconds(0.6f);
                    yield return SayAndWait("opening_b");
                }
                if (!MuseumSession.PassIssued)
                {
                    if (dispenser) dispenser.Highlight(true);
                    Say("pass_request");
                    while (!MuseumSession.PassIssued) yield return null;   // dispenser.Issued → "pass_tag"
                }
                else { if (scanner) scanner.Arm(true); Say("pass_tag"); }
                if (PassDock.Instance) PassDock.Instance.Attention(true);   // 태그가 필요한 순간에만 홀더 표시등
                while (!MuseumSession.PassTagged) yield return null;
                if (PassDock.Instance) PassDock.Instance.Attention(false);
                yield break;   // OnTagged continues the story
            }
            yield return new WaitForSeconds(0.8f);
            if (MuseumSession.FinalActivated) { Say("final_hint"); yield break; }
            if (MuseumSession.AllRegistered) { Say("module_registered_3"); yield break; }
            if (MuseumSession.HallIds.Any(MuseumSession.HasUnregisteredModule)) Say("module_return");
        }

        void OnTagged()
        {
            if (MuseumSession.PassTagged) return;
            MuseumSession.TagPass();
            _teaseLight = false;
            _sfx.PlayOneShot(ProceduralSfx.Success(), 0.6f);
            _log.Log(0, Time.time - _t0, "pass_tagged", $"pass={MuseumSession.PassNumber}");
            Refresh();
            DialogueManager.StopAll();
            Say("quest_start");
        }

        void OnRegistered(string id)
        {
            int n = MuseumSession.RegisteredCount;
            _log.Log(n, Time.time - _t0, "module_registered", $"hall={id};count={n}/3");
            if (tray) tray.Refresh();
            Refresh();
            if (n >= 3) _sfx.PlayOneShot(ProceduralSfx.Success(), 0.7f);
            DialogueManager.StopAll();
            Say("module_registered_" + Mathf.Clamp(n, 1, 3));
        }

        void OnRejected(string socket, string module)
        {
            _log.Log(MuseumSession.RegisteredCount, Time.time - _t0, "module_wrong_socket", $"socket={socket};module={module}");
            if (!DialogueManager.Instance || DialogueManager.Instance.CurrentId != "socket_wrong") Say("socket_wrong");
        }

        void OnActivate()
        {
            if (_activating || !MuseumSession.AllRegistered || MuseumSession.FinalActivated) return;
            StartCoroutine(Activate());
        }

        /// <summary>세 체험관의 조명이 차례로 꺼지고 → 회색 문에 조명 → 묵직한 기계음과 함께 개방.</summary>
        IEnumerator Activate()
        {
            _activating = true;
            if (activateButton) activateButton.SetInteractable(false);
            DialogueManager.StopAll();
            _sfx.PlayOneShot(ProceduralSfx.Rise(1.4f), 0.7f);
            foreach (var g in gates.OrderBy(x => x.index))
            {
                var bar = g.transform.Find("LightBar");
                if (bar && truthLightOff) bar.GetComponent<Renderer>().sharedMaterial = truthLightOff;
                g.door.GetComponent<AudioSource>()?.PlayOneShot(ProceduralSfx.ResetTone(), 0.5f);
                yield return new WaitForSeconds(0.7f);
            }
            MuseumSession.ActivateFinal();
            _log.Log(3, Time.time - _t0, "final_activated", "");
            if (truthDoor) truthDoor.GetComponent<AudioSource>()?.PlayOneShot(ProceduralSfx.Rumble(1.6f), 0.9f);
            Refresh();
            yield return new WaitForSeconds(0.8f);
            Say("final_open");
            ShowGoalHud();
            _activating = false;
        }

        void ShowGoalHud()
        {
            if (goal && rig && rig.head)
            {
                var display = goal.transform.parent;
                display.SetParent(rig.head, false);
                display.localPosition = new Vector3(0, -.32f, 1.4f);
                display.localRotation = Quaternion.identity;
                display.gameObject.SetActive(true);
            }
            _lastProgress = Time.time; _bestDistance = float.PositiveInfinity;
        }

        void Recall()
        {
            if (tray) tray.RecallAll();
            if (MuseumSession.PassIssued)
            {
                var dock = PassDock.Ensure(passPrefab);
                if (dock.Pass && !dock.Pass.Held) dock.Pass.SetHome(dock.anchor, false);
            }
        }

        // ───────────── 현재 목표 · 진행도 (실제 상태에서만 계산 — 이미 한 일을 다시 시키지 않는다) ─────────────
        public string CurrentObjective()
        {
            if (!MuseumSession.PassIssued) return "관람 패스를 발급받으십시오.\n<size=70%>입장 위치 왼쪽의 발급기 파란 버튼</size>";
            if (!MuseumSession.PassTagged) return "관람 패스를 중앙 장치에 태그하십시오.\n<size=70%>오른쪽 허리 앞 보관대에서 패스를 꺼내 스캐너에 대기</size>";
            if (MuseumSession.FinalActivated) return "회색 문으로 이동하십시오.\n<size=70%>마지막 전시실이 개방되었습니다.</size>";
            if (MuseumSession.AllRegistered) return "전시 활성화 버튼을 눌러 주십시오.";
            if (MuseumSession.HallIds.Any(MuseumSession.HasUnregisteredModule)) return "전시 모듈을 중앙 장치에 등록하십시오.\n<size=70%>보관대의 모듈을 같은 번호 슬롯에 넣기</size>";
            return new[] { "원하는 체험관에 입장하십시오.", "첫 번째 모듈이 등록되었습니다.\n두 개의 모듈이 남아 있습니다.", "마지막 전시가 거의 완성되었습니다.\n한 개의 모듈이 남아 있습니다." }[Mathf.Clamp(MuseumSession.RegisteredCount, 0, 2)];
        }

        public void Refresh()
        {
            int n = MuseumSession.RegisteredCount;
            bool tagged = MuseumSession.PassTagged, open = MuseumSession.FinalActivated, ready = MuseumSession.AllRegistered;
            foreach (var g in gates)
            {
                string hall = MuseumSession.GateToHall[g.index];
                g.SetQuestState(hall, tagged, SceneTransition.CanLoad(HallScene[hall]));
            }
            foreach (var s in sockets) if (s) { s.accepting = tagged; s.ShowState(); }
            if (dispenser) dispenser.Highlight(!MuseumSession.PassIssued);
            if (scanner && tagged) scanner.Arm(false);
            if (activateButton) activateButton.SetInteractable(ready && !open && !_activating);
            if (activateLamp && activateLampOn && activateLampOff) activateLamp.sharedMaterial = ready && !open ? activateLampOn : activateLampOff;
            if (truthDoor) truthDoor.locked = !open;
            if (truthLight && truthLightOn && truthLightOff) truthLight.sharedMaterial = open || _teaseLight ? truthLightOn : truthLightOff;
            if (route) route.SetActive(open);
            if (truthPlacard) { truthPlacard.text = open ? "FINAL EXHIBIT   ·   OPEN" : "FINAL EXHIBIT   ·   LOCKED"; truthPlacard.color = open ? MuseumPalette.Success : MuseumPalette.Charcoal; }
            if (lockLabel) lockLabel.text = open ? "<size=44>개방되었습니다</size>\n마지막 전시실로 이동하십시오." : "<size=44>잠겨 있습니다</size>\n세 모듈 등록 후 전시 활성화";

            string goalText = CurrentObjective();
            string[] icons = { "●", "▲", "■" };
            var rows = "";
            foreach (var info in MuseumExhibitions.All)
            {
                string color = ColorUtility.ToHtmlStringRGB(info.Color);
                string st = MuseumSession.StateOf(info.id) switch
                {
                    MuseumSession.HallState.Registered => "등록 완료",
                    MuseumSession.HallState.Collected => "모듈 획득",
                    MuseumSession.HallState.ModuleAvailable => "모듈 수령 가능",
                    _ => "미체험"
                };
                rows += $"\n<color=#{color}>{icons[info.number - 1]}</color>  {info.Number} / {info.code}<pos=62%>{st}";
            }
            if (status) status.text = $"MAIN QUEST\n마지막 전시를 완성하십시오.\n<size=80%>등록된 모듈   {n}/3</size>\n{rows}";
            if (objective) objective.text = $"현재 목표\n\n{goalText}\n\n<size=75%>체험 순서는 자유입니다.\n문 앞에 서면 자동으로 열립니다.</size>";
            if (deviceProgress) deviceProgress.text = $"{n}/3";
            if (deviceDisplay)
                deviceDisplay.text = !tagged
                    ? "THE UNFINISHED EXHIBIT\n<size=80%>미완성된 마지막 전시</size>\n\n<size=70%>관람 패스를 태그하면\n전시 조립이 시작됩니다.</size>"
                    : $"MAIN QUEST\n<size=80%>마지막 전시를 완성하십시오.</size>\n\n<size=70%>{goalText}</size>";
        }

        void Update()
        {
            if (rig == null || rig.head == null || _entering) return;
            Vector3 head = rig.head.position;

            if (!_choiceMade && MuseumSession.PassTagged)
                foreach (var g in gates)
                {
                    Vector3 to = g.transform.position + Vector3.up * 1.5f - head;
                    if (Vector3.Angle(rig.head.forward, to) < gazeConeDeg) _gaze[g.index] += Time.deltaTime;
                }

            foreach (var g in gates)
            {
                if (!MuseumSession.PassTagged)
                {
                    // 잠긴 문 앞에 오래 서 있으면 짧게 안내 (반복 중첩 없음)
                    if (Time.time > _nextLockedHint && Vector3.Distance(Vector3.ProjectOnPlane(g.transform.position - head, Vector3.up), Vector3.zero) < 1.8f
                        && DialogueManager.Instance && !DialogueManager.Instance.IsPlaying)
                    { _nextLockedHint = Time.time + 20f; Say(MuseumSession.PassIssued ? "pass_first" : "pass_request"); }
                    continue;
                }
                if (!g.door.IsOpen) continue;
                if (g.DepthInside(head) > g.enterDepth) { Enter(g); break; }
            }

            if (MuseumSession.FinalUnlocked && truthDoor && truthDoorPlane && goal && Time.time >= _nextGoalUpdate)
            {
                _nextGoalUpdate = Time.time + .1f;
                var delta = Vector3.ProjectOnPlane(truthDoorPlane.position - head, Vector3.up);
                float angle = Vector3.SignedAngle(Vector3.ProjectOnPlane(rig.head.forward, Vector3.up), delta, Vector3.up);
                string direction = Mathf.Abs(angle) < 25 ? "정면" : Mathf.Abs(angle) > 135 ? "뒤쪽" : angle > 0 ? "오른쪽" : "왼쪽";
                goal.text = $"<mark=#F5F3ECF0>  현재 목표 · 회색 문으로 이동하십시오    {direction}  {delta.magnitude:0.0} m  </mark>";
                if (delta.magnitude < _bestDistance - .4f) { _bestDistance = delta.magnitude; _lastProgress = Time.time; }
                if (!_reminded && Time.time - _lastProgress > finalHintAfter && DialogueManager.Instance && !DialogueManager.Instance.IsPlaying)
                    _reminded = Say("final_hint");
                // 회색 문에 가까워지면: "오직 귀하만을 위해 준비된 전시입니다."
                if (!_approachSaid && delta.magnitude < 3.2f && DialogueManager.Instance && !DialogueManager.Instance.IsPlaying)
                    _approachSaid = Say("final_approach");
            }
            if (MuseumSession.FinalUnlocked && truthDoor && truthDoor.IsOpen && truthDoorPlane)
            {
                var local = truthDoorPlane.InverseTransformPoint(head);
                if (Mathf.Abs(local.x) < 1.2f && local.z > 0.45f) EnterTruthRoom();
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
            DialogueManager.StopAll();
            MuseumSession.Enter(g.index);
            _log.Close();
            SceneTransition.Load(scene);
        }

        void EnterTruthRoom()
        {
            if (!SceneTransition.CanLoad("TruthRoom")) return;
            _entering = true;
            DialogueManager.StopAll();
            _log.Log(3, Time.time - _t0, "final_room_enter", $"registered={MuseumSession.RegisteredCount}");
            _log.Close();
            SceneTransition.Load("TruthRoom");
        }

        // ───────────── 테스트 진입점 (에디터 검증) ─────────────
        public void TestTag() => OnTagged();
        public void TestActivate() => OnActivate();
    }
}
