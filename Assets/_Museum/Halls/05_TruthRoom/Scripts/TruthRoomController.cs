using System.Collections.Generic;
using System.Linq;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>Only real records; null is displayed as unmeasured, never converted to a numeric zero.</summary>
    public class TruthRoomController : MonoBehaviour
    {
        public TMP_Text[] recordText = new TMP_Text[4];
        public MuseumButton[] inspectButtons = new MuseumButton[4];
        public ChoicePanel reflection;
        public GameObject ending;
        public TMP_Text comparison;
        public GameObject youExhibit;
        public TMP_Text youText;          // EPILOGUE: OBJECT 003 등록 카드 (관람객 번호는 실행 시 채움)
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
                    keys=new[]{"status","orders","special_products","special_selected","final_order_light_to_heavy","two_hand_products","experience_difference","experience_magnitude","experience_natural","experience_buglike"}; break;
                case "Body": condition="가상 손의 개수와 입력 연결 방식"; question="그 손은 도구였습니까, 자신의 몸이었습니까?";
                    keys=new[]{"status","max_hands","hand3_control","hand4_control","agency","ownership","before_after"}; break;
                case "Ability": condition="가상 손 위치에 대한 제한적 보정 (실제 추적 손은 변경하지 않음)"; question="그 성공은 어디까지 자신의 능력이었을까요?";
                    keys=new[]{"status","basic","boost","final","corrected_trials","correction_max_cm","self_assessment","awareness"}; break;
                default: condition="호기심과 주의 전환을 유도하는 인위적인 사건"; question="아무것도 하지 않는 동안 어떤 선택을 했습니까?";
                    keys=new[]{"status","goal","best","resets","first_reset","events_reacted","wanted","reason"}; break;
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
            ending.SetActive(false); youExhibit.SetActive(false); reflection.Hide();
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
                DialogueManager.Play("truth_finale", AskReflection);
            }
        }
        // ACT 4 → EPILOGUE (서사 기획 04): 확신 재질문 → 정체 공개 → "당신은 인간입니까?" 재질문 → OBJECT 003 전시.
        void AskReflection()
        {
            reflection.Ask("FINAL REFLECTION · 1–5", "자신의 판단을 신뢰하십니까?", new[]{"1 · 전혀 그렇지 않다","2","3","4","5 · 매우 그렇다"}, i=> {
                if(i<0) { AskReflection(); return; }
                MuseumSession.SetFinalConfidence(i+1);
                DialogueManager.Play("truth_exhibit", ()=>DialogueManager.Play("truth_final_question", AskHuman));
            });
        }
        void AskHuman()
        {
            reflection.Ask("M.O.L. / FINAL CHECK", "당신은 인간입니까?", new[]{"예","아니오"}, i=> {
                if(i<0) { AskHuman(); return; }
                string now = i==0 ? "예" : "아니오";
                MuseumSession.SetRecord("Epilogue.human", now);
                string before = MuseumSession.Record("Registration.human") ?? "응답 없음";
                string c0 = MuseumSession.InitialConfidence<1 ? "응답 없음" : MuseumSession.InitialConfidence+" / 5";
                comparison.text = $"등록 시 — 판단 신뢰 {c0}  ·  인간입니까: {before}\n지금 — 판단 신뢰 {MuseumSession.FinalConfidence} / 5  ·  인간입니까: {now}\n어떤 응답도 정상적으로 기록됩니다.";
                if (youText) youText.text = $"<b>OBJECT 003</b>\n<size=70%>등록 완료  ·  {MuseumSession.VisitorId}</size>\n\n분류 — 인간 모사 개체\n수집된 기록 — 감각, 신체, 능력, 의지\n본인 응답 — 인간입니까: {now}\n제작 — M.O.L.";
                youExhibit.SetActive(true); ending.SetActive(true);
                MuseumSession.FinishMuseum();
                DialogueManager.Play("truth_final_recorded", ()=>DialogueManager.Play("truth_goodbye"));
            });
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
