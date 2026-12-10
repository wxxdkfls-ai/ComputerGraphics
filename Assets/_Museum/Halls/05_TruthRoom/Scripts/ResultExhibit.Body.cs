using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// 02 EMBODIMENT RECORD · 신체 인식 기록 — 일반 원리 설명이 아니라 "귀하에게 어떤 신체가 지급되었고, 어떻게 쓰였고, 언제 회수되었는가"를
    /// 실제 기록으로 공개하는 내부 관찰 화면. 기록된 값만 쓰고, 없는 값은 표시·낭독하지 않는다.
    /// 진행: 호출 → 지급 과정(2→3→4) → 사용 기록 → 회수(→2) → 제어 방식·자기평가 → 기본 두 손 → 보존.
    /// </summary>
    public partial class ResultExhibit
    {
        /// <summary>한 줄의 관찰 기록. parts가 있으면 숫자를 포함한 조각 음성으로 낭독, dialogue가 있으면 고정 대사.</summary>
        public class BodyFact { public string display, spoken, dialogue; public List<string> parts; }

        public int BodyMaxHands { get; private set; }
        public readonly List<BodyFact> BodyFacts = new List<BodyFact>();
        /// <summary>"yes" | "no" | "mid" | null(미응답)</summary>
        public string BodyOwnership { get; private set; }

        CanvasGroup[] bodyRows = new CanvasGroup[4];
        TMP_Text[] bodyStatus = new TMP_Text[4], bodyControl = new TMP_Text[4], bodyHandId = new TMP_Text[4];
        Image[] bodyExtraArms = new Image[2];
        TMP_Text[] bodyArmTags = new TMP_Text[4];
        CanvasGroup bodyData, bodyStamp; TMP_Text[] bodyDataLines; TMP_Text bodyCounter;
        float[] rowTarget = new float[4]; float[] armTarget = new float[2]; float[] dataTarget; float dataGroupTarget = 1f, stampTarget;
        int bodyHighlight;   // 0 none · 1 extra control · 2 base hands

        static readonly string[] HandControl = { "왼손 움직임", "오른손 움직임", "고개 움직임", "조이스틱 입력" };
        string Hex => ColorUtility.ToHtmlStringRGB(accent);

        void BuildBody()
        {
            BodyMaxHands = int.TryParse(Rec("Body.max_hands"), out int mh) ? mh : 0;
            HasData = BodyMaxHands > 0;
            if (transform.Find("Title")?.GetComponent<TMP_Text>() is TMP_Text title) title.text = "신체 인식 기록";
            if (transform.Find("Eyebrow")?.GetComponent<TMP_Text>() is TMP_Text eyebrow) eyebrow.text = "02 / EMBODIMENT RECORD";
            if (transform.Find("Question")?.GetComponent<TMP_Text>() is TMP_Text question) question.text = "처음 지급된 두 손은 언제부터 당신의 것이었습니까?";

            T("REGISTRATION NO.  " + MuseumSession.ObjectSerial, 0, 0, 1510, 40, 28, dim, numeric);
            // figure (left)
            float cx = 270, top = 90;
            R("Head", cx - 50, top, 100, 100, ivory, true);
            R("Torso", cx - 7, top + 110, 14, 230, ivory);
            Line(new Vector2(cx, top + 340), new Vector2(cx - 80, top + 560), 14, ivory); Line(new Vector2(cx, top + 340), new Vector2(cx + 80, top + 560), 14, ivory);
            Line(new Vector2(cx, top + 160), new Vector2(cx - 170, top + 310), 14, ivory); Line(new Vector2(cx, top + 160), new Vector2(cx + 170, top + 310), 14, ivory);
            var extraColor = MuseumPalette.Weight;   // 추가 구성품 (기존 그래픽과 같은 색)
            bodyExtraArms[0] = Line(new Vector2(cx, top + 200), new Vector2(cx - 200, top + 100), 14, extraColor).GetComponent<Image>();
            bodyExtraArms[1] = Line(new Vector2(cx, top + 200), new Vector2(cx + 200, top + 100), 14, extraColor).GetComponent<Image>();
            var tagPos = new[] { new Vector2(cx - 230, top + 310), new Vector2(cx + 180, top + 310), new Vector2(cx - 250, top + 50), new Vector2(cx + 190, top + 50) };
            for (int i = 0; i < 4; i++) bodyArmTags[i] = T((i + 1).ToString("00"), tagPos[i].x, tagPos[i].y, 70, 40, 28, dim, numeric);
            bodyCounter = T("02", cx - 160, 700, 200, 120, 100, ivory, numeric);
            T("CONFIGURATION", cx + 50, 760, 260, 40, 24, dim, en);
            foreach (var a in bodyExtraArms) a.color = Alpha(a.color, 0);
            for (int i = 2; i < 4; i++) bodyArmTags[i].alpha = 0;

            // rows (right): HAND 0n · 제어 방식 · 상태
            for (int i = 0; i < 4; i++)
            {
                var g = Group("Row" + i); var keep = graphic; graphic = g.GetComponent<RectTransform>();
                float y = 70 + i * 112;
                bodyHandId[i] = T("HAND " + (i + 1).ToString("00"), 560, y, 240, 60, 40, ivory, numeric);
                bodyControl[i] = T(HandControl[i], 800, y + 6, 380, 50, 32, dim, kr);
                bodyStatus[i] = T("", 1150, y + 10, 360, 44, 26, dim, en, TextAlignmentOptions.TopRight);
                R("Rule", 560, y + 82, 950, 2, faint);
                graphic = keep; bodyRows[i] = g.GetComponent<CanvasGroup>();
            }

            // observation facts (real records only)
            BuildBodyFacts();
            var dg = Group("Data"); var k = graphic; graphic = dg.GetComponent<RectTransform>();
            T("OBSERVED", 560, 532, 400, 36, 24, dim, en);
            bodyDataLines = new TMP_Text[BodyFacts.Count];
            for (int i = 0; i < BodyFacts.Count; i++) { bodyDataLines[i] = T(BodyFacts[i].display, 560, 576 + i * 62, 950, 56, 32, ivory, kr); bodyDataLines[i].richText = true; }
            if (BodyFacts.Count == 0) T("추가 신체 사용 기록 없음", 560, 576, 950, 56, 32, dim, kr);
            graphic = k; bodyData = dg.GetComponent<CanvasGroup>(); dataTarget = new float[BodyFacts.Count];

            var sg = Group("Stamp"); k = graphic; graphic = sg.GetComponent<RectTransform>();
            var bg = R("StampBg", 560, 560, 950, 300, MuseumPalette.Black); bg.GetComponent<Image>().color = new Color(0, 0, 0, 0.85f);
            R("StampTop", 560, 560, 950, 4, accent); R("StampBottom", 560, 856, 950, 4, accent);
            T("EMBODIMENT\nRECORD PRESERVED", 560, 600, 950, 140, 54, accent, numeric, TextAlignmentOptions.Top).textWrappingMode = TextWrappingModes.Normal;
            T("신체 인식 기록 · 보존 완료", 560, 760, 950, 60, 34, ivory, kr, TextAlignmentOptions.Top);
            graphic = k; bodyStamp = sg.GetComponent<CanvasGroup>(); bodyStamp.alpha = 0f;

            ReadOwnership();
            SetBodyIdle();
        }

        void ReadOwnership()
        {
            int o3 = int.TryParse(Rec("Body.ownership_hand3"), out var a) ? a : 0, o4 = int.TryParse(Rec("Body.ownership_hand4"), out var b) ? b : 0;
            if (o3 == 0 && o4 == 0 && int.TryParse(Rec("Body.ownership"), out var c)) o3 = c;   // older record: one combined answer
            if (o3 == 0 && o4 == 0) { BodyOwnership = null; return; }
            int max = Mathf.Max(o3, o4);
            bool anyMid = o3 == 3 || o4 == 3;
            BodyOwnership = max >= 4 ? "yes" : anyMid ? "mid" : "no";
        }

        static string S1(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);
        void BuildBodyFacts()
        {
            BodyFacts.Clear();
            float lock4 = F(Rec("Body.hand4_first_lock")), lock3 = F(Rec("Body.hand3_first_lock"));
            if (lock4 >= 0) BodyFacts.Add(new BodyFact { display = $"HAND 04 지급 → 최초 상호작용  <color=#{Hex}>{S1(lock4)}초</color>",
                spoken = $"네 번째 신체가 지급된 후, 최초 상호작용까지 {S1(lock4)}초가 소요되었습니다.",
                parts = Join("p_first4_a", MolVoiceComposer.Seconds(lock4), "p_sec_spent") });
            else if (lock3 >= 0) BodyFacts.Add(new BodyFact { display = $"HAND 03 지급 → 최초 고정  <color=#{Hex}>{S1(lock3)}초</color>",
                spoken = $"세 번째 신체가 지급된 후, 최초 고정까지 {S1(lock3)}초가 소요되었습니다.",
                parts = Join("p_first3_a", MolVoiceComposer.Seconds(lock3), "p_sec_spent") });

            int moves4 = (int)F(Rec("Body.hand4_moves"), 0), moves3 = (int)F(Rec("Body.hand3_moves"), 0);
            if (moves4 > 0) BodyFacts.Add(new BodyFact { display = $"HAND 04 위치 변경  <color=#{Hex}>{moves4}회</color>",
                spoken = $"귀하는 네 번째 신체의 위치를 총 {moves4}차례 변경하셨습니다.",
                parts = Join("p_moves4_a", MolVoiceComposer.Times(moves4), "p_changed") });
            else if (moves3 > 0) BodyFacts.Add(new BodyFact { display = $"HAND 03 위치 변경  <color=#{Hex}>{moves3}회</color>",
                spoken = $"귀하는 세 번째 신체의 위치를 총 {moves3}차례 변경하셨습니다.",
                parts = Join("p_moves3_a", MolVoiceComposer.Times(moves3), "p_changed") });

            float hold3 = F(Rec("Body.hand3_lock_max")), hold4 = F(Rec("Body.hand4_lock_max"));
            bool use3 = hold3 >= hold4;
            float hold = use3 ? hold3 : hold4;
            if (hold >= 1f) BodyFacts.Add(new BodyFact { display = $"HAND {(use3 ? "03" : "04")} 최장 위치 유지  <color=#{Hex}>{S1(hold)}초</color>",
                spoken = $"{(use3 ? "세" : "네")} 번째 신체는 {S1(hold)}초 동안 동일한 위치에 유지되었습니다.",
                parts = Join(use3 ? "p_hold3_a" : "p_hold4_a", MolVoiceComposer.Seconds(hold), "p_hold_b") });

            // 같은 작업(조작 확인 1차·2차)에서 실제로 짧아진 경우에만
            foreach (var (key, name) in new[] { ("Body.hand4_practice", "HAND 04"), ("Body.hand3_practice", "HAND 03") })
            {
                var t = (Rec(key) ?? "").Split('|').Select(x => F(x)).Where(x => x > 0).ToArray();
                if (t.Length >= 2 && t[1] < t[0])
                {
                    BodyFacts.Add(new BodyFact { display = $"{name} 같은 작업  {S1(t[0])}초 → <color=#{Hex}>{S1(t[1])}초</color>", dialogue = "truth_body_adapted" });
                    break;
                }
            }
            int after = (int)F(Rec("Body.after_removal_inputs_hand3"), 0) + (int)F(Rec("Body.after_removal_inputs_hand4"), 0);
            if (after > 0) BodyFacts.Add(new BodyFact { display = $"회수 이후 추가 손 전용 입력  <color=#{Hex}>{after}회</color>", dialogue = "truth_body_after_removal" });
        }
        static List<string> Join(string a, List<string> mid, string b) { var r = new List<string> { a }; r.AddRange(mid); r.Add(b); return r; }

        RectTransform Group(string n)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(CanvasGroup));
            var rt = (RectTransform)go.transform; rt.SetParent(graphic, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            go.GetComponent<CanvasGroup>().blocksRaycasts = false;
            return rt;
        }
        static Color Alpha(Color c, float a) { c.a = a; return c; }

        // ── phases (called by TruthRoomController) ──
        /// <summary>재생 전: 최종 상태 요약 (추가 신체는 회수된 상태).</summary>
        public void SetBodyIdle()
        {
            for (int i = 0; i < 4; i++) { rowTarget[i] = i < Mathf.Max(2, BodyMaxHands) ? 1f : 0.25f; SetRowStatus(i, i < 2 ? "BASE · 유지" : i < BodyMaxHands ? "REMOVED · 회수 완료" : "NOT ISSUED · 미지급"); }
            armTarget[0] = armTarget[1] = 0; bodyHighlight = 0; stampTarget = 0; dataGroupTarget = 1f;
            for (int i = 0; i < dataTarget.Length; i++) dataTarget[i] = 0.35f;
            if (bodyCounter) bodyCounter.text = "02";
            keyText.text = HasData ? $"최대 신체 구성 <color=#{Hex}>{BodyMaxHands:00}</color>   ·   현재 신체 구성 02" : "신체 기록 미측정";
        }
        /// <summary>재생 시작: 지급 과정을 처음부터 보여주기 위해 비운다.</summary>
        public void BodyBeginPlayback()
        {
            for (int i = 0; i < 4; i++) rowTarget[i] = 0;
            for (int i = 0; i < dataTarget.Length; i++) dataTarget[i] = 0;
            armTarget[0] = armTarget[1] = 0; stampTarget = 0; bodyHighlight = 0; dataGroupTarget = 1f;
            keyText.text = "귀하의 신체 사용 기록";
        }
        /// <summary>n번째 손까지 지급 표시 (1~4).</summary>
        public void BodyIssue(int count)
        {
            for (int i = 0; i < 4; i++)
            {
                if (i < count) { rowTarget[i] = 1; SetRowStatus(i, i < 2 ? "BASE · 기본 구성" : "ISSUED · 지급"); }
                if (i >= 2) armTarget[i - 2] = i < count ? 1 : 0;
            }
            if (bodyCounter) bodyCounter.text = count.ToString("00");
            keyText.text = $"지급된 신체 구성품  <color=#{Hex}>{count:00}</color>";
        }
        public void BodyShowFact(int i) { if (i >= 0 && i < dataTarget.Length) dataTarget[i] = 1; }
        public void BodyRemoveExtras()
        {
            armTarget[0] = armTarget[1] = 0;
            for (int i = 2; i < 4; i++) if (i < BodyMaxHands) SetRowStatus(i, "REMOVED · 회수 완료");
            if (bodyCounter) bodyCounter.text = "02";
            dataGroupTarget = 0.35f;
            keyText.text = "현재 신체 구성  02";
        }
        public void BodyHighlightControl()
        {
            bodyHighlight = 1;
            keyText.text = BodyMaxHands >= 4 ? "HAND 03 — 고개 움직임   ·   HAND 04 — 조이스틱 입력" : "HAND 03 — 고개 움직임";
        }
        public void BodyShowOwnership()
        {
            string o3 = Rec("Body.ownership_hand3") ?? "—", o4 = Rec("Body.ownership_hand4") ?? "—";
            keyText.text = BodyMaxHands >= 4 ? $"자기평가 · 신체 소유감   HAND 03 <color=#{Hex}>{o3}</color> / 5   ·   HAND 04 <color=#{Hex}>{o4}</color> / 5"
                                             : $"자기평가 · 신체 소유감   HAND 03 <color=#{Hex}>{o3}</color> / 5";
        }
        public void BodyHighlightBase()
        {
            bodyHighlight = 2;
            keyText.text = "HAND 01  ·  HAND 02";
        }
        public void BodyPreserve()
        {
            stampTarget = 1; bodyHighlight = 0;
            keyText.text = $"<color=#{Hex}>EMBODIMENT RECORD PRESERVED</color>";
        }
        void SetRowStatus(int i, string s) { if (bodyStatus[i]) bodyStatus[i].text = s; }

        void AnimateBody()
        {
            float k = 1f - Mathf.Exp(-Time.deltaTime * 3f);   // smooth fades only, no flashing
            for (int i = 0; i < 4; i++)
            {
                if (bodyRows[i]) bodyRows[i].alpha = Mathf.Lerp(bodyRows[i].alpha, rowTarget[i], k);
                bool hl = bodyHighlight == 1 ? i >= 2 : bodyHighlight == 2 ? i < 2 : false;
                bool lowered = bodyHighlight == 2 && i >= 2;
                if (bodyControl[i]) bodyControl[i].color = Color.Lerp(bodyControl[i].color, hl ? accent : lowered ? faint : dim, k);
                if (bodyHandId[i]) bodyHandId[i].color = Color.Lerp(bodyHandId[i].color, hl ? accent : lowered ? faint : ivory, k);
                if (bodyStatus[i]) bodyStatus[i].color = Color.Lerp(bodyStatus[i].color, bodyStatus[i].text.StartsWith("REMOVED") ? accent : dim, k);
            }
            for (int a = 0; a < 2; a++)
            {
                if (bodyExtraArms[a]) bodyExtraArms[a].color = Alpha(bodyExtraArms[a].color, Mathf.Lerp(bodyExtraArms[a].color.a, armTarget[a], k));
                if (bodyArmTags[a + 2]) bodyArmTags[a + 2].alpha = Mathf.Lerp(bodyArmTags[a + 2].alpha, armTarget[a], k);
            }
            for (int i = 0; i < 2; i++) if (bodyArmTags[i]) bodyArmTags[i].color = Color.Lerp(bodyArmTags[i].color, bodyHighlight == 2 ? accent : dim, k);
            if (bodyDataLines != null) for (int i = 0; i < bodyDataLines.Length; i++) bodyDataLines[i].alpha = Mathf.Lerp(bodyDataLines[i].alpha, dataTarget[i], k);
            if (bodyData) bodyData.alpha = Mathf.Lerp(bodyData.alpha, stampTarget > 0 ? 0f : dataGroupTarget, k);
            if (bodyStamp) bodyStamp.alpha = Mathf.Lerp(bodyStamp.alpha, stampTarget, k);
        }
    }
}
