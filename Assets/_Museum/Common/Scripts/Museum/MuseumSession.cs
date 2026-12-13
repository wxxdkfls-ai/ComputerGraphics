using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// One museum visit (마스터 기획서 §43–45). Static so it survives scene loads.
    /// - Visitor/session ids, initial & final confidence (5-point), visit order, first choice, stay times
    /// - Unique completion per exhibition (re-visits never double count) → final exhibition unlock
    /// - Collected record modules (data is separate from the module GameObject — losing the object never blocks progress)
    /// - Records["Weight./Body./Ability./DoNothing.*"] for the Truth Room, JSON export
    /// - Common events so halls never reference the central hall directly
    /// </summary>
    public static class MuseumSession
    {
        public static readonly string[] HallIds = { "Weight", "Ability", "DoNothing" };
        public const int ConfidenceScale = 5;

        public static bool Started { get; private set; }
        public static string VisitId { get; private set; }      // = SessionId (kept for older callers)
        public static string SessionId => VisitId;
        public static string VisitorId { get; private set; }
        public static DateTime StartTime { get; private set; }
        public static DateTime EndTime { get; private set; }
        public static bool Registered { get; private set; }

        public static string[] GateToHall { get; private set; } = (string[])HallIds.Clone();   // fixed (master §16): gate i = hall i
        public static readonly List<string> VisitOrder = new List<string>();
        public static readonly List<int> GateOrder = new List<int>();
        public static readonly HashSet<string> Completed = new HashSet<string>();
        public static readonly HashSet<string> CollectedModules = new HashSet<string>();
        /// <summary>중앙 전시 조립 장치에 직접 꽂아 등록한 모듈 (메인 퀘스트 진행도의 기준).</summary>
        public static readonly HashSet<string> RegisteredModules = new HashSet<string>();
        public static bool PassIssued { get; private set; }
        public static bool PassTagged { get; private set; }
        public static bool FinalActivated { get; private set; }
        public static bool PassIsExhibit { get; private set; }
        public static readonly HashSet<string> SuccessfulTasks = new HashSet<string>();   // game success ≠ visit completion
        public static readonly Dictionary<string, float> StaySeconds = new Dictionary<string, float>();
        public static readonly Dictionary<string, int> EntryCount = new Dictionary<string, int>();
        public static readonly Dictionary<string, int> DialogueCounts = new Dictionary<string, int>();
        public static readonly Dictionary<string, string> Records = new Dictionary<string, string>();
        public static string FirstExhibition;
        public static float FirstChoiceSeconds = -1f;
        public static int InitialConfidence = -1;   // 1..5, -1 = not answered
        public static int FinalConfidence = -1;
        public static int LastGate = -1;
        public static string CurrentHall;
        public static int AnnouncedProgress = -1;   // central-hall progress line already played for this count
        static float _enterTime, _registeredAt;
        public static bool ValidationMode;

        /// <summary>Kept for older code: the entry question (now 5-point).</summary>
        public static int EntryConfidence { get => InitialConfidence; set => InitialConfidence = value; }

        public static event Action VisitorRegistered, ProgressChanged, AllExhibitionsCompleted, FinalReflectionCompleted, MuseumCompleted;
        public static event Action<string> ExhibitionEntered, ExhibitionCompleted, RecordModuleCollected, ModuleRegistered;
        public static event Action QuestChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            EndTime = default;
            Started = Registered = false; VisitId = VisitorId = null; CurrentHall = null;
            _enterTime = -1f; _registeredAt = 0f;
            VisitOrder.Clear(); GateOrder.Clear(); Completed.Clear(); CollectedModules.Clear(); SuccessfulTasks.Clear(); RegisteredModules.Clear();
            PassIssued = PassTagged = FinalActivated = PassIsExhibit = false;
            StaySeconds.Clear(); EntryCount.Clear(); DialogueCounts.Clear(); Records.Clear();
            InitialConfidence = FinalConfidence = -1; LastGate = -1; AnnouncedProgress = -1; FirstExhibition = null; FirstChoiceSeconds = -1f;
            VisitorRegistered = ProgressChanged = AllExhibitionsCompleted = FinalReflectionCompleted = MuseumCompleted = null;
            ExhibitionEntered = ExhibitionCompleted = RecordModuleCollected = ModuleRegistered = null; QuestChanged = null;
        }

        /// <summary>Starts a new visit (new session — never overwrites previous logs). `randomize` is ignored: gates are fixed (master §16).</summary>
        public static void Begin(bool randomize = false, int seed = 0)
        {
            ResetStatics();
            Started = true;
            StartTime = DateTime.Now;
            VisitId = StartTime.ToString("yyyyMMdd_HHmmss_fff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            VisitorId = "V-" + UnityEngine.Random.Range(1000, 9999);
            GateToHall = (string[])HallIds.Clone();
        }

        public static void EnsureStarted() { if (!Started) Begin(); }

        /// <summary>Visitor registration at the entrance (master §13). confidence 1..5.</summary>
        public static void Register(int confidence)
        {
            EnsureStarted();
            InitialConfidence = confidence;
            Registered = true;
            _registeredAt = Time.realtimeSinceStartup;
            VisitorRegistered?.Invoke();
        }

        public static void Enter(int gate)
        {
            EnsureStarted();
            LastGate = gate;
            EnterExhibition(GateToHall[gate]);
            GateOrder.Add(gate);
        }

        public static void EnterExhibition(string hallId)
        {
            EnsureStarted();
            CurrentHall = hallId;
            VisitOrder.Add(hallId);
            EntryCount[hallId] = EntryCount.TryGetValue(hallId, out int n) ? n + 1 : 1;
            if (FirstExhibition == null)
            {
                FirstExhibition = hallId;
                FirstChoiceSeconds = Registered ? Time.realtimeSinceStartup - _registeredAt : -1f;
            }
            _enterTime = Time.realtimeSinceStartup;
            ExhibitionEntered?.Invoke(hallId);
        }

        /// <summary>
        /// The exhibition's record was issued → visit completed. A detected reaction counts even when the timer did not expire.
        /// Unique: completing the same hall again never raises the count.
        /// </summary>
        public static void CompleteExhibition(string hallId, bool taskSucceeded = true)
        {
            EnsureStarted();
            if (taskSucceeded) SuccessfulTasks.Add(hallId);
            if (CurrentHall == hallId && _enterTime > 0f)
            {
                StaySeconds[hallId] = (StaySeconds.TryGetValue(hallId, out float s) ? s : 0f) + Time.realtimeSinceStartup - _enterTime;
                _enterTime = -1f;
            }
            if (!HallIds.Contains(hallId)) throw new ArgumentException("Unknown exhibition: " + hallId);
            // 체험 완료 = 모듈 수령 가능(ModuleAvailable). 획득은 모듈을 직접 잡을 때(CollectModule), 진행도는 등록할 때(RegisterModule).
            if (!Completed.Add(hallId)) return;
            ExhibitionCompleted?.Invoke(hallId);
            ProgressChanged?.Invoke(); QuestChanged?.Invoke();
            Export();
        }

        public static void CompleteCurrentHall() { if (!string.IsNullOrEmpty(CurrentHall)) CompleteExhibition(CurrentHall); }

        public static void CollectModule(string hallId)
        {
            if (!HallIds.Contains(hallId)) return;
            if (CollectedModules.Add(hallId)) { RecordModuleCollected?.Invoke(hallId); QuestChanged?.Invoke(); }
        }

        // ───────────── MAIN QUEST: 마지막 전시를 완성하십시오 ─────────────
        public enum HallState { NotStarted, InProgress, ModuleAvailable, Collected, Registered }

        public static HallState StateOf(string hallId)
        {
            if (RegisteredModules.Contains(hallId)) return HallState.Registered;
            if (CollectedModules.Contains(hallId)) return HallState.Collected;
            if (Completed.Contains(hallId)) return HallState.ModuleAvailable;
            if (CurrentHall == hallId) return HallState.InProgress;
            return HallState.NotStarted;
        }

        /// <summary>체험을 마쳤고 아직 등록하지 않은 모듈 (중앙 홀 보관대에서 다시 꺼낼 수 있다).</summary>
        public static bool HasUnregisteredModule(string hallId) => (Completed.Contains(hallId) || CollectedModules.Contains(hallId)) && !RegisteredModules.Contains(hallId);
        public static int RegisteredCount => RegisteredModules.Count(h => HallIds.Contains(h));
        public static bool AllRegistered => HallIds.All(RegisteredModules.Contains);

        public static void IssuePass() { EnsureStarted(); if (PassIssued) return; PassIssued = true; SetRecord("Quest.pass_issued_at", Time.realtimeSinceStartup.ToString("F1")); QuestChanged?.Invoke(); }
        public static void TagPass()
        {
            EnsureStarted();
            if (PassTagged) return;
            PassIssued = PassTagged = true;
            if (!Registered) { Registered = true; _registeredAt = Time.realtimeSinceStartup; VisitorRegistered?.Invoke(); }
            SetRecord("Quest.pass_tagged_at", Time.realtimeSinceStartup.ToString("F1"));
            QuestChanged?.Invoke(); Export();
        }

        /// <summary>모듈을 장치에 꽂았다. 같은 모듈은 한 번만 등록된다. 체험을 마치지 않은 모듈은 등록되지 않는다.</summary>
        public static bool RegisterModule(string hallId)
        {
            if (!HallIds.Contains(hallId) || !PassTagged) return false;
            if (!Completed.Contains(hallId) && !CollectedModules.Contains(hallId)) return false;
            CollectedModules.Add(hallId);
            if (!RegisteredModules.Add(hallId)) return false;
            SetRecord("Quest.registered_" + hallId, RegisteredCount);
            ModuleRegistered?.Invoke(hallId); ProgressChanged?.Invoke(); QuestChanged?.Invoke();
            Export();
            return true;
        }

        /// <summary>3/3 등록 후 플레이어가 전시 활성화 버튼을 눌렀다 → 회색 문 개방.</summary>
        public static bool ActivateFinal()
        {
            if (!AllRegistered || FinalActivated) return false;
            FinalActivated = true;
            SetRecord("Quest.final_activated_at", Time.realtimeSinceStartup.ToString("F1"));
            AllExhibitionsCompleted?.Invoke(); QuestChanged?.Invoke(); Export();
            return true;
        }

        /// <summary>엔딩: 관람 패스가 VISITOR → EXHIBIT 로 바뀐다.</summary>
        public static void MarkPassExhibit() { PassIsExhibit = true; QuestChanged?.Invoke(); }

        /// <summary>관람 패스 번호 — 기존 개체 번호 체계(RegistrationNo, A-0123)를 재사용한다. 엔딩의 EXHIBIT NO.도 같은 번호.
        /// 실제 기록 식별은 SessionId/VisitorId로 따로 한다.</summary>
        public static string PassNumber => RegistrationNo;

        public static int CompletedCount => Completed.Count(h => HallIds.Contains(h));

        /// <summary>
        /// While a hall's scene is not in the build yet (e.g. BODY), allow the final exhibition to open without it.
        /// Turn off once all four halls exist.
        /// </summary>
        public static bool AllowUnbuiltHalls = false;
        public static IEnumerable<string> RequiredHalls => HallIds;
        public static int RequiredCount => RequiredHalls.Count();
        /// <summary>마지막 전시실(회색 문) 개방 = 세 모듈 등록 + 활성화 버튼.</summary>
        public static bool FinalUnlocked => FinalActivated;
        public static bool AllCompleted => FinalUnlocked;
        public static string MappingString => string.Join("|", GateToHall);

        public static string SceneOf(string hallId) => hallId;   // scene names = hall ids (Weight, Body, Ability, DoNothing)

        /// <summary>
        /// 개체 식별 번호 체계 (서사 수정안 05): 상품·장비 라벨과 같은 형식 MOL-{분류}{번호}-{부서}. 관람객(플레이어)도 같은 체계로 번호가 매겨진다 — OB003 = OBJECT 003.
        /// </summary>
        public static string SerialFor(string kind, int number, string dept) => $"MOL-{kind}{number:000}-{dept}";
        /// <summary>작품 속 등록 번호 (HUMAN ARCHIVE PROJECT). 서사용 고정 번호 — 실제 기록 식별은 SessionId/VisitorId로 따로 한다.</summary>
        public const string RegistrationNo = "A-0123";
        public static string ObjectSerial => RegistrationNo;
        public static string SerialNumber => "23" + Digits(VisitorId).PadLeft(4, '0') + "0003";
        static string Digits(string s) { var d = new System.Text.StringBuilder(); if (s != null) foreach (var c in s) if (char.IsDigit(c)) d.Append(c); return d.Length > 0 ? d.ToString() : "0000"; }

        public static void SetRecord(string key, object value) { Records[key] = value == null ? "" : value.ToString(); }
        public static string Record(string key) => Records.TryGetValue(key, out var v) ? v : null;

        public static bool CanPlayDialogue(string id, int maxPlays) => maxPlays <= 0 || !DialogueCounts.TryGetValue(id, out int n) || n < maxPlays;
        public static void MarkDialogue(string id) { DialogueCounts[id] = DialogueCounts.TryGetValue(id, out int n) ? n + 1 : 1; }

        public static void SetFinalConfidence(int v) { FinalConfidence = v; FinalReflectionCompleted?.Invoke(); Export(); }

        public static void FinishMuseum()
        {
            EndTime = DateTime.Now;
            Export();
            MuseumCompleted?.Invoke();
        }

        // ───────────── export (master §44, §48) ─────────────

        [Serializable] class KV { public string key, value; public KV(string k, string v) { key = k; value = v; } }
        [Serializable]
        class Snapshot
        {
            public string sessionId, visitorId, sessionStartTime, sessionEndTime, firstExhibition;
            public int initialConfidence, finalConfidence, confidenceScale, completedExhibitionCount, requiredCount;
            public float firstChoiceSeconds;
            public bool finalExhibitionUnlocked, passTagged, passIsExhibit;
            public string[] registeredModules;
            public string[] visitOrder, completedExhibitionIds, collectedRecordModules, successfulTasks;
            public KV[] staySeconds, exhibitionRecords;
        }

        public static string ToJson()
        {
            var s = new Snapshot
            {
                sessionId = VisitId, visitorId = VisitorId,
                sessionStartTime = StartTime.ToString("s"), sessionEndTime = EndTime == default ? "" : EndTime.ToString("s"),
                firstExhibition = FirstExhibition ?? "", firstChoiceSeconds = FirstChoiceSeconds,
                initialConfidence = InitialConfidence, finalConfidence = FinalConfidence, confidenceScale = ConfidenceScale,
                completedExhibitionCount = CompletedCount, requiredCount = RequiredCount, finalExhibitionUnlocked = FinalUnlocked,
                passTagged = PassTagged, passIsExhibit = PassIsExhibit, registeredModules = RegisteredModules.ToArray(),
                visitOrder = VisitOrder.ToArray(), completedExhibitionIds = Completed.ToArray(), collectedRecordModules = CollectedModules.ToArray(),
                successfulTasks = SuccessfulTasks.ToArray(),
                staySeconds = StaySeconds.Select(kv => new KV(kv.Key, kv.Value.ToString("F1"))).ToArray(),
                exhibitionRecords = Records.Select(kv => new KV(kv.Key, kv.Value)).ToArray()
            };
            return JsonUtility.ToJson(s, true);
        }

        /// <summary>Writes ExperimentLogs/Session_<id>.json (project folder in the editor, persistentDataPath on Quest). One file per session.</summary>
        public static void Export()
        {
            if (!Started) return;
            try
            {
#if UNITY_EDITOR
                string dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ExperimentLogs");
#else
                string dir = Path.Combine(Application.persistentDataPath, "ExperimentLogs");
#endif
                if (ValidationMode) dir = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "Validation", "Sessions");
            Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, $"Session_{VisitId}.json"), ToJson());
            }
            catch (Exception e) { Debug.LogWarning("[Museum] session export failed: " + e.Message); }
        }
    }
}
