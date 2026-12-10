using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// ACT 4 진실의 방 → EPILOGUE (서사 기획 09·10). A 이전 전시 개체 보관소 → B 개체 반응 기록(실제 기록만, 없으면 미측정으로 표시)
    /// → 확신 재질문(연구 기록) → M.O.L. "인간의 외형을 재현하는 것은…" → 정적 → "마지막 전시물을 공개합니다" → C 전신 거울:
    /// 거울 속 마네킹이 플레이어의 움직임을 그대로 따라함 → 거울 옆 안내판 "HUMAN" 점등 → "전시되어 주셔서 감사합니다" →
    /// M.O.L. / FINAL REGISTRATION "당신은 인간입니까?" → 엔딩 검은 화면 → (쿠키) "안녕하세요. 정상적으로 깨어나셨군요." → 종료 메뉴.
    /// 정체가 밝혀지는 순간에도 조명·목소리는 변하지 않는다. 카메라를 움직이지 않는다.
    /// </summary>
    public class TruthRoomController : MonoBehaviour
    {
        public TMP_Text[] recordText = new TMP_Text[4];
        public MuseumButton[] inspectButtons = new MuseumButton[4];
        public ChoicePanel reflection;
        public GameObject ending;
        public TMP_Text comparison;
        public GameObject youExhibit;     // legacy (unused when null)
        public TMP_Text youText;          // legacy

        [Header("C. 마지막 전시물")]
        public Transform mirrorCover;     // slides up into the wall when the exhibit is revealed
        public MirrorAvatar mirrorAvatar;
        public float mirrorPlaneZ = 8.9f;
        public Renderer signBoard;
        public Material signOff, signOn;
        public GameObject signContent;
        public GameObject finalPanel;
        public MuseumButton yesButton, noButton;
        public EndingSequence endingSequence;

        readonly HashSet<int> viewed = new HashSet<int>();
        bool finalStarted;
        public static string Value(string key)
        {
            if (!MuseumSession.Records.TryGetValue(key, out var v)) return "측정되지 않음 / 응답 없음";
            if (key.EndsWith("events_reacted") && string.IsNullOrEmpty(v)) return "반응 없음";
            if (key.EndsWith("first_reset") && float.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float seconds) && seconds < 0) return "초기화 발생 없음";
            return (string.IsNullOrWhiteSpace(v) || v=="—" || v=="미응답") ? "측정되지 않음 / 응답 없음" : v;
        }
        public static string PanelText(string id)
        {
            string[] keys; string condition, question;
            switch(id)
            {
                case "Weight": condition="가상 물체가 실제 손을 따라오는 이동 비율·들어 올리기 저항·속도 제한 (실제 무게는 모두 같음)"; question="당신은 무엇을 기준으로 무게를 판단했습니까?";
                    keys=new[]{"status","orders","special_products","special_selected","final_order_light_to_heavy","two_hand_products","twin_recheck","experience_difference","experience_magnitude","experience_natural","experience_buglike"}; break;
                case "Body": condition="가상 손의 개수와 입력 연결 방식"; question="그 손은 도구였습니까, 자신의 몸이었습니까?";
                    keys=new[]{"status","spec_check","max_hands","hand3_control","hand4_control","mid_proficiency","mid_ownership","agency","ownership","before_after"}; break;
                case "Ability": condition="가상 손 위치에 대한 제한적 보정 (실제 추적 손은 변경하지 않음)"; question="그 성공은 어디까지 자신의 능력이었을까요?";
                    keys=new[]{"status","basic","boost","final","measure_1","measure_2","corrected_trials","correction_max_cm","self_assessment","awareness"}; break;
                default: condition="1분 동안 M.O.L.의 눈을 바라보기 — 약한 자극(깜빡임·뒤쪽 소리·질문·환풍기 정지), 행동하면 즉시 관찰 종료"; question="아무것도 하지 않는 동안 어떤 선택을 했습니까?";
                    keys=new[]{"status","duration","goal","end_detail","reason","stimuli_heard"}; break;
            }
            var lines = keys.Select(k => Label(k) + ": " + Value(id+"."+k));
            var info = MuseumExhibitions.Get(id);
            string reveal = info != null ? $"공개 제목 「{info.titleKr}」 — 실제 전시 주제: {info.themeKr} {info.themeEn}\n\n" : "";
            return reveal + "박물관이 제공한 조건\n"+condition+"\n\n당신의 실제 기록\n"+string.Join("\n",lines)+"\n\n"+question;
        }
        static string Label(string k)
        {
            switch(k) {
                case "max_hands": return "최대 등록 손"; case "hand3_control": return "HMD 방향 + X 조작(초)"; case "hand4_control": return "양손 중점 + A 조작(초)"; case "agency": return "행위 주체감 응답";
                case "stage_times": return "단계별 수행 시간"; case "errors": return "조작 오류"; case "ownership": return "신체 소유감 응답"; case "before_after": return "초기 / 재검정 시간(초)";
                case "status": return "수행 상태"; case "orders": return "배송 주문"; case "special_products": return "비교 상품 / 이동 비율·손·물체 이동";
                case "special_selected": return "선택한 상품"; case "final_order_light_to_heavy": return "가벼움 → 무거움 정렬";
                case "basic": return "보정 전 성공률"; case "boost": return "보정 중 성공률"; case "final": return "보정 제거 후 성공률";
                case "corrected_trials": return "보정 개입 시행 수"; case "correction_max_cm": return "최대 보정(cm)";
                case "self_assessment": return "자기평가"; case "awareness": return "보정 인지 응답";
                case "duration": return "관찰 지속 시간(초)"; case "end_detail": return "종료 사유 상세"; case "stimuli_heard": return "경험한 자극";
                case "measure_1": return "1차 측정"; case "measure_2": return "2차 측정"; case "spec_check": return "기본 사양 확인";
                case "mid_proficiency": return "추가 구성품 숙련(1–5)"; case "mid_ownership": return "추가 구성품 신체 소유감(1–5)"; case "twin_recheck": return "동일 상품 재확인";
                case "goal": return "목표(초)"; case "best": return "최고 연속 기록(초)"; case "resets": return "초기화 횟수";
                case "first_reset": return "첫 초기화까지(초, -1은 발생 없음)"; case "events_reacted": return "자극별 반응";
                case "wanted": return "확인하고 싶었던 것"; case "reason": return "행동 이유";
                case "experience_difference": return "체감 차이 응답"; case "experience_magnitude": return "체감 무게 차이(1–5)"; case "experience_natural": return "조작 자연스러움(1–5)"; case "experience_buglike": return "지연·오류처럼 느낌"; case "two_hand_products": return "양손으로 든 상품"; case "experience_feeling": return "느낌 응답";
                default: return k;
            }
        }
        void Start()
        {
            MuseumSession.EnsureStarted();
            for(int i=0;i<4;i++) {
                int n=i; recordText[i].text=PanelText(MuseumSession.HallIds[i]);
                inspectButtons[i].Button.onClick.AddListener(()=>Inspect(n));
            }
            ending.SetActive(false); if (youExhibit) youExhibit.SetActive(false); reflection.Hide();
            if (mirrorAvatar) mirrorAvatar.gameObject.SetActive(false);
            if (signContent) signContent.SetActive(false);
            if (signBoard && signOff) signBoard.sharedMaterial = signOff;
            if (finalPanel) finalPanel.SetActive(false);
            if (yesButton) yesButton.Button.onClick.AddListener(()=>AnswerHuman(true));
            if (noButton) noButton.Button.onClick.AddListener(()=>AnswerHuman(false));
            DialogueManager.Play("truth_enter");
        }
        public void Inspect(int i)
        {
            viewed.Add(i);
            inspectButtons[i].SetText("✓ 관람 확인 / 다시 듣기");
            string id=MuseumSession.HallIds[i];
            bool has= MuseumSession.Records.Keys.Any(k=>k.StartsWith(id+"."));
            if (has) {
                string dialogue=i==3 ? "truth_will" : "truth_"+id.ToLowerInvariant();
                if(i==1 && int.TryParse(MuseumSession.Record("Body.max_hands"),out int count) && count<3) dialogue="truth_body_no_extension";
                if(i==2 && Value("Ability.corrected_trials")=="0") dialogue="truth_ability_no_intervention";
                DialogueManager.Play(dialogue);
            }
            else if(i==1) DialogueManager.Play("truth_body_missing");
            if(viewed.Count==4 && !finalStarted) {
                finalStarted=true;
                AskReflection();
            }
        }
        // 연구 기록: 등록 03번과 같은 질문으로 입장 전/후 확신 비교
        void AskReflection()
        {
            reflection.Ask("FINAL REFLECTION · 1–5", "자신의 판단을 신뢰하십니까?", new[]{"1 · 전혀 그렇지 않다","2","3","4","5 · 매우 그렇다"}, i=> {
                if(i<0) { AskReflection(); return; }
                MuseumSession.SetFinalConfidence(i+1);
                DialogueManager.Play("truth_finale", ()=>StartCoroutine(Reveal()));
            });
        }
        IEnumerator Reveal()
        {
            yield return new WaitForSeconds(2.5f);                       // 잠시 정적이 흐른다
            bool spoken=false; DialogueManager.Play("truth_integrated", ()=>spoken=true);
            float wait=0f; while(!spoken && wait<20f) { wait+=Time.deltaTime; yield return null; }
            if (mirrorAvatar) mirrorAvatar.gameObject.SetActive(true);
            if (mirrorCover) {
                Vector3 a=mirrorCover.localPosition, b=a+Vector3.up*2.4f;
                for(float t=0;t<3f;t+=Time.deltaTime) { mirrorCover.localPosition=Vector3.Lerp(a,b,Mathf.SmoothStep(0,1,t/3f)); yield return null; }
                mirrorCover.gameObject.SetActive(false);
            }
            // 플레이어가 거울 앞으로 다가가 스스로 움직여 확인 — "전시 개체의 신체를 확인해 주십시오." → 손을 들면 마네킹도 든다 → "동기화가 확인되었습니다."
            var rig=XRRig.Instance; float near=0f; bool raised=false, prompted=false;
            while(rig && rig.head) {
                float d=mirrorPlaneZ-rig.head.position.z;
                if(d<2.6f && Mathf.Abs(rig.head.position.x)<1.6f) {
                    near+=Time.deltaTime;
                    if(!prompted && near>2f) { prompted=true; DialogueManager.Play("truth_mirror_prompt"); }
                    if(prompted && mirrorAvatar && mirrorAvatar.HandRaised) raised=true;
                    if((raised && near>4f) || near>16f) break;
                }
                yield return null;
            }
            MuseumSession.SetRecord("Epilogue.mirror_seconds", near.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            MuseumSession.SetRecord("Epilogue.mirror_hand_raised", raised ? "yes" : "no");
            yield return new WaitForSeconds(1f);
            if (signBoard && signOn) signBoard.sharedMaterial=signOn;          // 거울 옆 전시물 안내판이 켜진다
            if (signContent) signContent.SetActive(true);
            yield return new WaitForSeconds(2.5f);
            DialogueManager.Play("truth_exhibit", ()=>{ if(finalPanel) finalPanel.SetActive(true); });
        }
        void AnswerHuman(bool yes)
        {
            if (finalPanel==null || !finalPanel.activeSelf) return;
            finalPanel.SetActive(false);
            string now = yes ? "예" : "아니오";
            MuseumSession.SetRecord("Epilogue.human", now);
            string before = MuseumSession.Record("Registration.human") ?? "응답 없음";
            string c0 = MuseumSession.InitialConfidence<1 ? "응답 없음" : MuseumSession.InitialConfidence+" / 5";
            comparison.text = $"등록 시 — 판단 신뢰 {c0}  ·  당신은 인간입니까: {before}\n마지막 — 판단 신뢰 {MuseumSession.FinalConfidence} / 5  ·  당신은 인간입니까: {now}";
            MuseumSession.FinishMuseum();
            StartCoroutine(EndFlow());
        }
        IEnumerator EndFlow()
        {
            // 엔딩 검은 화면 → 쿠키: 검은 화면이 유지된 채 처음과 같은 목소리 "안녕하세요. 정상적으로 깨어나셨군요." → 종료 메뉴
            if (endingSequence) yield return endingSequence.Run(done => { if (!DialogueManager.Play("cookie_awake", done)) done(); });
            ending.SetActive(true);
        }
        public void Review() { foreach(var t in recordText) t.gameObject.SetActive(true); }
        public void ReturnHall() { SceneTransition.Load("CentralHall"); }
        public void NewVisit() { MuseumSession.FinishMuseum(); MuseumSession.Begin(); SceneTransition.Load("Entrance"); }
        public void Exit() {
            MuseumSession.FinishMuseum(); Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#endif
        }
    }
}
