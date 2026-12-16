using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// 마지막 전시실 (THE FINAL EXHIBIT). 세 결과 패널은 들어오자마자 켜져 있고 읽는 것은 선택 사항이다.
    /// 표지판 앞 발판 세 곳에서 해설 → 표시된 위치(유리관 안) → 관람 패스를 리더에 올려 둠 → 거울 속 마네킹 동기화 → 손 올리기 → 전시 자세 → 예고 없이 봉쇄 · 리더 위 패스 VISITOR→EXHIBIT → 유리관 봉쇄 · VISITOR→EXHIBIT → 외부 시점 → 엔딩.
    /// 실제로 수집하지 않은 데이터는 만들지 않는다 (없으면 "측정되지 않음").
    /// </summary>
    public partial class TruthRoomController : MonoBehaviour
    {
        public XRRig rig;
        public Transform marker, left, right;
        public Light spotlight, ambient;
        public GameObject room, exterior, screen, title, mannequin;
        public TMP_Text monitor;
        public AudioSource sound;

        [Header("THE FINAL EXHIBIT")]
        public MannequinSync sync;
        public Transform caseCenter;          // 외부 시점에서 마네킹이 놓일 자리 (유리관 안, 바깥을 향함)
        public HandScanner handScanner;
        public PassScanner passScanner;
        public Renderer markGlow;
        public Material markOff, markOn;
        public TMP_Text nameplate;
        public TMP_Text[] resultPanels = new TMP_Text[3];   // Weight, Ability, DoNothing — 패널 본문(실제 기록)
        public Camera exteriorCamera;
        public UnityEngine.UI.RawImage exteriorImage;
        public ChoicePanel reflection;
        [Tooltip("엔딩 외부 시점 전용: A-0117 … A-0123 유리관 행렬 (진행 중에는 꺼져 있다)")]
        public GameObject exhibitRow;
        [Header("SCENE 01–02 · 세 개의 기록 패널 (입장하자마자 정면에 나란히)")]
        public TMP_Text[] resultTitles = new TMP_Text[3];     // 상품 감별 기록 → 감각 반응 기록 …
        public Light[] resultLights = new Light[3];
        public Transform[] resultStands = new Transform[3];
        public GameObject ownerBanner;                        // SCENE 02: 하나의 관람객 번호로 통합
        public TMP_Text ownerText;
        [Header("SCENE 01 · 표지판 앞 발판 (서면 해설이 시작된다)")]
        public Renderer[] pads = new Renderer[3];
        public Material padOff, padOn, padDone;
        [Header("SCENE 03 · 거울 속 마네킹 · 손 올리기 · 전시 자세")]
        public GameObject mirrorGlow;                         // 거울 테두리 조명 (켜지면 마네킹이 비친다)
        [Tooltip("등록한 관람 패스가 놓이는 리더 위 자리")] public Transform passSlot;
        public float handsUpTimeout = 14f, poseCountdown = 3f;
        [Header("SCENE 03 · 인간을 닮은 전시물")]
        public Light mannequinLight;
        public TMP_Text mannequinPlate;
        [Header("SCENE 05 · 외부 시점 명판 + 처음과 같은 안내 방송")]
        public GameObject exteriorPlacard;
        public AudioSource broadcast;
        public AudioClip[] broadcastClips;
        public VisitorPass passPrefab;
        [Tooltip("손 스캔 후 동기화를 스스로 발견할 시간 (s). 그동안 충분히 움직이면 더 빨리 다음 단계")]
        public float discoverSeconds = 6f;

        public static string Value(string key)
        {
            if (!MuseumSession.Records.TryGetValue(key, out var v)) return "측정되지 않음 / 응답 없음";
            if (key.EndsWith("events_reacted") && string.IsNullOrEmpty(v)) return "반응 없음";
            if (key.EndsWith("first_reset") && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float seconds) && seconds < 0) return "초기화 발생 없음";
            return (string.IsNullOrWhiteSpace(v) || v=="—" || v=="미응답") ? "측정되지 않음 / 응답 없음" : v;
        }
    }
}
