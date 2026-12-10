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
                case "Weight": condition="상품별 손 추종 비율, 들기 저항, 속도 제한과 피드백"; question=ResultExhibit.WeightResearchQuestion;
                    keys=new[]{"status","orders","special_products","special_selected","final_order_light_to_heavy","two_hand_products","twin_recheck","experience_difference","experience_magnitude","experience_natural","experience_buglike"}; break;
                case "Body": condition="가상 손의 개수와 입력 연결 방식"; question="그 손은 도구였습니까, 자신의 몸이었습니까?";
                    keys=new[]{"status","spec_check","max_hands","hand3_control","hand4_control","mid_proficiency","mid_ownership","agency","ownership","before_after"}; break;
                case "Ability": condition="가상 손 위치에 대한 제한적 보정 (실제 추적 손은 변경하지 않음)"; question="그 성공은 어디까지 자신의 능력이었을까요?";
                    keys=new[]{"status","basic","boost","final","measure_1","measure_2","corrected_trials","early_assists","late_assists","correction_max_cm","self_assessment","awareness"}; break;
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
                case "early_assists": return "조기 입력 보정 횟수"; case "late_assists": return "지연 입력 보정 횟수";
                case "self_assessment": return "자기평가"; case "awareness": return "보정 인지 응답";
                case "duration": return "관찰 지속 시간(초)"; case "end_detail": return "종료 사유 상세"; case "stimuli_heard": return "경험한 자극";
                case "measure_1": return "1차 측정"; case "measure_2": return "2차 측정"; case "spec_check": return "기본 사양 확인";
                case "mid_proficiency": return "추가 구성품 숙련(1–5)"; case "mid_ownership": return "추가 구성품 신체 소유감(1–5)"; case "twin_recheck": return "상품 재확인 요청";
                case "goal": return "목표(초)"; case "best": return "최고 연속 기록(초)"; case "resets": return "초기화 횟수";
                case "first_reset": return "첫 초기화까지(초, -1은 발생 없음)"; case "events_reacted": return "자극별 반응";
                case "wanted": return "확인하고 싶었던 것"; case "reason": return "행동 이유";
                case "experience_difference": return "체감 차이 응답"; case "experience_magnitude": return "체감 무게 차이(1–5)"; case "experience_natural": return "조작 자연스러움(1–5)"; case "experience_buglike": return "지연·오류처럼 느낌"; case "two_hand_products": return "양손으로 든 상품"; case "experience_feeling": return "느낌 응답";
                default: return k;
            }
        }
        [Header("B. 결과 전시물 + RECORD REVIEW (피드백 02·03)")]
        public ResultExhibit[] exhibits = new ResultExhibit[4];
        public TMP_Text reviewCount, reviewMessage;
        public UnityEngine.UI.Image[] reviewCards = new UnityEngine.UI.Image[4];
        public TMP_Text[] reviewCardText = new TMP_Text[4];
        public float approachDistance = 2.4f;
        public TMP_Text identitySerial;
        [Header("FINAL REFLECTION")]
        public Light[] finalLights;
        int active = -1;
        float[] _lightIntensity;

        void Start()
        {
            MuseumSession.EnsureStarted();
            for(int i=0;i<4;i++) {
                int n=i;
                if (recordText[i]) recordText[i].text=PanelText(MuseumSession.HallIds[i]);
                if (inspectButtons[i]) inspectButtons[i].Button.onClick.AddListener(()=>Inspect(n));
                if (exhibits[i] && exhibits[i].checkButton) exhibits[i].checkButton.Button.onClick.AddListener(()=>Inspect(n));
            }
            ending.SetActive(false); if (youExhibit) youExhibit.SetActive(false); if (reflection) reflection.Hide();
            if (mirrorAvatar) mirrorAvatar.gameObject.SetActive(false);
            if (signContent) signContent.SetActive(false);
            if (signBoard && signOff) signBoard.sharedMaterial = signOff;
            if (finalPanel) finalPanel.SetActive(false);
            if (yesButton) yesButton.Button.onClick.AddListener(()=>AnswerHuman(true));
            if (noButton) noButton.Button.onClick.AddListener(()=>AnswerHuman(false));
            _lightIntensity = finalLights==null ? new float[0] : finalLights.Select(l=>l ? l.intensity : 0f).ToArray();
            if (finalLights!=null) foreach (var l in finalLights) if (l) { l.intensity=0f; l.enabled=false; }
            RefreshReview();
            MuseumAddress.Revealed = false;
            if (identitySerial) identitySerial.text = MuseumSession.ObjectSerial;
            DialogueManager.Play("truth_enter");
        }

        // 다가가면 재생 (음성이 겹치지 않음 — 다른 음성이 끝난 뒤에만)
        void Update()
        {
            if (finalStarted || active>=0 || DialogueManager.Instance && DialogueManager.Instance.IsPlaying) return;
            var head = XRRig.Instance ? XRRig.Instance.head : Camera.main ? Camera.main.transform : null; if (!head) return;
            for (int i=0;i<4;i++) {
                var e=exhibits[i]; if (!e || viewed.Contains(i)) continue;
                Vector3 to=e.transform.position-head.position; to.y=0;
                if (to.magnitude<approachDistance && Vector3.Dot(head.forward, to.normalized)>0.5f) { Inspect(i); return; }
            }
        }

        public void Inspect(int i)
        {
            if (active==i) { DialogueManager.Skip(); return; }
            if (active>=0 && active!=i) return;          // 한 번에 하나의 전시물만 (음성 겹침 방지)
            if (finalStarted && viewed.Count==4) { PlayExhibit(i, null); return; }          // 재생 중 버튼 = 건너뛰기
            PlayExhibit(i, ()=>MarkChecked(i));
        }
        void PlayExhibit(int i, System.Action done)
        {
            active=i; if (exhibits[i]) exhibits[i].Replay();
            if (i == 0 && exhibits[i])
            {
                StartCoroutine(PlayWeightObservation(exhibits[i], done));
                return;
            }
            if (i == 1 && exhibits[i] && exhibits[i].BodyMaxHands >= 3)
            {
                StartCoroutine(PlayBodyObservation(exhibits[i], done));
                return;
            }
            string id=MuseumSession.HallIds[i];
            bool has= MuseumSession.Records.Keys.Any(k=>k.StartsWith(id+"."));
            string dialogue = i==3 ? "truth_will" : "truth_"+id.ToLowerInvariant();
            if (!has) dialogue = i==1 ? "truth_body_missing" : "truth_missing";
            else if(i==1 && int.TryParse(MuseumSession.Record("Body.max_hands"),out int count) && count<3) dialogue="truth_body_no_extension";
            else if(i==2 && Value("Ability.corrected_trials")=="0" && Value("Ability.early_assists")=="0" && Value("Ability.late_assists")=="0") dialogue="truth_ability_no_intervention";
            else if(i==3 && MuseumSession.Record("DoNothing.reason")=="관찰 완료") dialogue="truth_will_full";
            DialogueManager.Play(dialogue, ()=>{ active=-1; done?.Invoke(); });
        }
        IEnumerator PlayWeightObservation(ResultExhibit exhibit, System.Action done)
        {
            exhibit.SetWeightPhase(0);
            if (!exhibit.HasData)
                yield return Speak("truth_missing");
            else
            {
                yield return Speak("truth_weight");
                exhibit.SetWeightPhase(1);
                if (exhibit.HasWeightSelection)
                    yield return Speak(exhibit.HasWeightJudgment ? "truth_weight_choice" : "truth_weight_selection");
                else yield return new WaitForSecondsRealtime(1.2f);
                exhibit.SetWeightPhase(2);
                yield return Speak(exhibit.HasRepeatedWeightLift ? "truth_weight_repeated" : "truth_weight_behavior");
                yield return new WaitForSecondsRealtime(0.8f);
                exhibit.SetWeightPhase(3);
                yield return Speak("truth_weight_conditions");
                exhibit.SetWeightPhase(4);
                yield return Speak("truth_weight_real");
                yield return new WaitForSecondsRealtime(1.2f);
                exhibit.SetWeightPhase(5);
                yield return Speak("truth_weight_known");
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Speak("truth_weight_products");
                yield return new WaitForSecondsRealtime(2.2f);
                yield return Speak("truth_weight_judgment");
                exhibit.SetWeightPhase(6);
                yield return Speak("truth_weight_preserved");
            }
            active = -1;
            done?.Invoke();
        }

        // 02 EMBODIMENT RECORD — 신체 기록 호출 → 지급 과정 → 실제 사용 기록 → 회수 → 제어 방식·자기평가 → 기본 두 손 → 보존.
        // 관찰 기록·반전 대사는 느리게 녹음되어 있고(1.0× / 0.92×), 문장 사이 정적을 둔다. 카메라·손 모델은 건드리지 않는다.
        IEnumerator PlayBodyObservation(ResultExhibit e, System.Action done)
        {
            e.BodyBeginPlayback();
            yield return Speak("truth_body_call");
            e.BodyIssue(2); yield return new WaitForSeconds(1.0f);
            e.BodyIssue(3); yield return new WaitForSeconds(1.0f);
            if (e.BodyMaxHands >= 4) { e.BodyIssue(4); yield return new WaitForSeconds(0.8f); }
            yield return Speak(e.BodyMaxHands >= 4 ? "truth_body_issued_4" : "truth_body_issued_3");
            yield return new WaitForSeconds(0.6f);
            int spoken = 0;
            for (int k = 0; k < e.BodyFacts.Count; k++)
            {
                var f = e.BodyFacts[k]; e.BodyShowFact(k);
                bool must = f.dialogue == "truth_body_after_removal";
                if (spoken >= 3 && !must) { yield return new WaitForSeconds(0.8f); continue; }   // 모든 수치를 읽지 않는다 — 화면에만 표시
                if (f.dialogue != null) yield return Speak(f.dialogue);
                else yield return SpeakComposed("truth_body_fact_" + k, f.spoken, f.parts);
                spoken++;
                yield return new WaitForSeconds(0.5f);
            }
            yield return new WaitForSeconds(0.8f);
            e.BodyRemoveExtras();
            yield return Speak("truth_body_removed");
            yield return new WaitForSeconds(1.5f);
            yield return Speak("truth_body_base_only");
            yield return new WaitForSeconds(2.0f);
            e.BodyHighlightControl();
            yield return Speak("truth_body_control_3");
            if (e.BodyMaxHands >= 4) { yield return Speak("truth_body_control_4"); yield return Speak("truth_body_both_issued"); }
            if (e.BodyOwnership != null)
            {
                e.BodyShowOwnership();
                yield return Speak("truth_body_own_" + e.BodyOwnership);
                yield return Speak("truth_body_keep");
            }
            yield return new WaitForSeconds(1.8f);                 // 잠시 정적
            e.BodyHighlightBase();
            yield return Speak("truth_body_question");
            yield return new WaitForSeconds(3.5f);                 // 자신의 손을 내려다볼 시간 (강제 없음)
            e.BodyPreserve();
            yield return Speak("truth_body_preserved");
            active = -1;
            done?.Invoke();
        }
        IEnumerator SpeakComposed(string id, string text, System.Collections.Generic.List<string> parts)
        {
            bool finished = false;
            var clip = parts != null ? MolVoiceComposer.Compose(parts) : null;
            DialogueManager.PlayComposed(id, text, clip, () => finished = true);
            float t = 0f; while (!finished && t < 30f) { t += Time.deltaTime; yield return null; }
        }

        void MarkChecked(int i)
        {
            if (viewed.Add(i)) MuseumSession.SetRecord("Truth.checked_"+MuseumSession.HallIds[i], Time.timeSinceLevelLoad.ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
            if (exhibits[i]) exhibits[i].SetChecked(true);
            RefreshReview();
            if (viewed.Count==4 && !finalStarted) { finalStarted=true; StartCoroutine(FinalReflection()); }   // 4/4 → 다음 버튼 없이 자동 시작
        }
        void RefreshReview()
        {
            if (reviewCount) reviewCount.text = $"{viewed.Count} / 4";
            for (int i=0;i<4;i++) {
                var c=MuseumExhibitions.All[i].Color; bool on=viewed.Contains(i);
                if (reviewCards[i]) reviewCards[i].color = on ? c : new Color(c.r,c.g,c.b,0.18f);
                if (reviewCardText[i]) reviewCardText[i].color = on ? MuseumPalette.Black : MuseumPalette.Ivory;
            }
            if (reviewMessage) reviewMessage.text = viewed.Count<4 ? "모든 검증 결과를 확인해 주십시오." : "모든 검증 결과가 확인되었습니다.";
        }

        IEnumerator Speak(string id, float timeout=30f)
        {
            bool done=false; if (!DialogueManager.Play(id, ()=>done=true)) done=true;
            float t=0; while(!done && t<timeout) { t+=Time.deltaTime; yield return null; }
        }

        // FINAL REFLECTION (피드백 04): 긴 철학 문장 없이, 플레이어가 스스로 깨닫게 한다. 위치·카메라 강제 없음 — 빛과 음성으로만 안내.
        IEnumerator FinalReflection()
        {
            yield return new WaitForSeconds(1.5f);
            // 장면 1 — 네 디스플레이가 FINAL CLASSIFICATION으로 바뀐다
            foreach (var e in exhibits) if (e) StartCoroutine(e.ShowClassification(2.5f));
            yield return new WaitForSeconds(2.5f);
            yield return Speak("truth_final_class");
            yield return Speak("truth_archive_reveal");
            RevealArchivedObjectRecords();
            yield return new WaitForSeconds(1.5f);
            // 장면 2 — 최종 공간 조명이 켜지고 거울(장치) 공개, 안에 마네킹
            if (finalLights!=null) foreach (var l in finalLights) if (l) l.enabled=true;
            for (float t=0;t<3f;t+=Time.deltaTime) {
                float k=Mathf.SmoothStep(0,1,t/3f);
                for (int i=0;i<_lightIntensity.Length;i++) if (finalLights[i]) finalLights[i].intensity=_lightIntensity[i]*k;
                yield return null;
            }
            if (mirrorAvatar) mirrorAvatar.gameObject.SetActive(true);
            if (mirrorCover) {
                Vector3 a=mirrorCover.localPosition, b=a+Vector3.up*2.4f;
                for(float t=0;t<3f;t+=Time.deltaTime) { mirrorCover.localPosition=Vector3.Lerp(a,b,Mathf.SmoothStep(0,1,t/3f)); yield return null; }
                mirrorCover.gameObject.SetActive(false);
            }
            // 플레이어가 거울 쪽으로 오기를 기다린다 (최대 20초, 강제 이동 없음)
            var rig=XRRig.Instance; float wait=0f;
            while (rig && rig.head && wait<20f && !(mirrorPlaneZ-rig.head.position.z<3.2f && Mathf.Abs(rig.head.position.x)<1.8f)) { wait+=Time.deltaTime; yield return null; }
            yield return Speak("truth_mirror_right");
            float w=0f; while (mirrorAvatar && !mirrorAvatar.RightRaised && w<12f) { w+=Time.deltaTime; yield return null; }
            bool right = mirrorAvatar && mirrorAvatar.RightRaised;
            yield return new WaitForSeconds(0.8f);
            yield return Speak("truth_mirror_left");
            w=0f; while (mirrorAvatar && !mirrorAvatar.LeftRaised && w<12f) { w+=Time.deltaTime; yield return null; }
            bool left = mirrorAvatar && mirrorAvatar.LeftRaised;
            MuseumSession.SetRecord("Epilogue.mirror_right_raised", right ? "yes" : "no");
            MuseumSession.SetRecord("Epilogue.mirror_left_raised", left ? "yes" : "no");
            yield return new WaitForSeconds(0.8f);
            yield return Speak("truth_mirror_sync");
            yield return Speak("identity_operational");
            yield return new WaitForSeconds(2.5f);                                   // 2–3초 정적
            // 장면 3 — OBJECT 003 신원 카드 (VISITOR → EXHIBIT)
            if (signBoard && signOn) signBoard.sharedMaterial=signOn;
            if (signContent) signContent.SetActive(true);
            MuseumAddress.Revealed = true;
            yield return new WaitForSeconds(1.5f);
            yield return Speak("truth_identity");
            yield return new WaitForSeconds(2.5f);                                   // 정적
            // 장면 4 — FINAL REFLECTION: 당신은 인간입니까?
            if (finalPanel) finalPanel.SetActive(true);
        }

        // Fictional archive entries are scene props, kept separate from actual visitor/session data.
        static void RevealArchivedObjectRecords()
        {
            RevealArchivedObject("A-0117", "001");
            RevealArchivedObject("A-0118", "002");
        }

        static void RevealArchivedObject(string archiveId, string objectNumber)
        {
            var archive = GameObject.Find("A_Archive");
            var label = archive ? archive.transform.Find("Case_" + archiveId + "/Label") : null;
            if (!label) return;

            var id = label.Find("Id") ? label.Find("Id").GetComponent<TMP_Text>() : null;
            var status = label.Find("Status") ? label.Find("Status").GetComponent<TMP_Text>() : null;
            var records = label.Find("Records") ? label.Find("Records").GetComponent<TMP_Text>() : null;
            if (id) id.text = "OBJECT " + objectNumber + "  ·  HUMAN REPLICA";
            if (status) status.text = "인간 반응 수집 — 완료";
            if (records) records.text = "최종 자기인식 응답\n“나는 인간이다.”\n전시 등록 — 완료";
        }
        void AnswerHuman(bool yes)
        {
            if (finalPanel==null || !finalPanel.activeSelf) return;
            finalPanel.SetActive(false);
            string now = yes ? "예" : "아니오";
            MuseumSession.SetRecord("Epilogue.human", now);
            string before = MuseumSession.Record("Registration.human") ?? "응답 없음";
            comparison.text = $"등록 시 — 당신은 인간입니까: {before}\n마지막 — 당신은 인간입니까: {now}";
            MuseumSession.FinishMuseum();
            StartCoroutine(EndFlow());
        }
        IEnumerator EndFlow()
        {
            // 어떤 답이든 같은 응답 → 화면이 천천히 어두워짐 → 타이틀 → (쿠키) 처음과 같은 목소리 → 종료 메뉴
            yield return Speak("truth_answered");
            if (endingSequence) yield return endingSequence.Run(done => { if (!DialogueManager.Play("cookie_awake", done)) done(); });
            ending.SetActive(true);
        }
        public void Review() { foreach(var t in recordText) if (t) t.gameObject.SetActive(true); }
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
