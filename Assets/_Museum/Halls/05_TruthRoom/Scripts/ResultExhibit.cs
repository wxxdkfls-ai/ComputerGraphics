using System.Globalization;
using System.Linq;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// 진실의 방 결과 전시물 (피드백 02): 글은 최소(제목·핵심 수치·짧은 질문), 플레이어의 실제 기록으로 움직이는 그래픽.
    /// 0 감각(무게) · 1 신체 · 2 능력 · 3 행동. 기록이 없으면 "미측정"으로 표시하고 지어낸 값은 쓰지 않는다.
    /// 그래픽은 런타임에 UI Image로 그린다(점멸 없음 — 모든 변화는 부드러운 이동/페이드).
    /// </summary>
    public class ResultExhibit : MonoBehaviour
    {
        public int index;
        public RectTransform graphic;
        public TMP_Text keyText, statusText;
        public MuseumButton checkButton;
        public CanvasGroup classification;   // FINAL CLASSIFICATION overlay (장면 1)
        public TMP_FontAsset numeric, en, kr, krBold;
        public Sprite circle;

        public bool Checked { get; private set; }
        public bool HasData { get; private set; }

        Color ivory, dim, faint, accent;
        float _t;
        // weight
        RectTransform _handA, _handB, _boxA, _boxB; float _gainB = 0.4f, _gainA = 1f;
        // body
        Image[] _extra; TMP_Text[] _steps; TMP_Text _bodyCount;
        // ability
        RectTransform[] _bars; float[] _pct; Vector2[] _pathReal, _pathFix; RectTransform _dotReal, _dotFix;
        // will
        Image[] _ring; float _progress; RectTransform[] _pupils; TMP_Text _secText; float _seconds;

        static string Rec(string k) { var v = MuseumSession.Record(k); return string.IsNullOrWhiteSpace(v) || v == "—" || v == "미응답" ? null : v; }
        static float F(string s, float d = -1f) => s != null && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var f) ? f : d;

        void Start()
        {
            ivory = MuseumPalette.Ivory; dim = Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.55f); faint = Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.18f);
            accent = MuseumExhibitions.All[index].Color;
            if (classification) { classification.alpha = 0f; classification.gameObject.SetActive(false); }
            switch (index) { case 0: BuildWeight(); break; case 1: BuildBody(); break; case 2: BuildAbility(); break; default: BuildWill(); break; }
            SetChecked(false);
        }

        public void SetChecked(bool on)
        {
            Checked = on;
            if (statusText) { statusText.text = on ? "RECORD CHECKED  ·  확인 완료" : "확인 전"; statusText.color = on ? accent : dim; }
            if (checkButton) checkButton.SetText(on ? "다시 듣기" : "확인하기", "▶");
        }
        /// <summary>Restart the graphic animation (when the exhibit is played).</summary>
        public void Replay() => _t = 0f;

        // ── drawing helpers (top-left coordinates in px inside the graphic area) ──
        RectTransform R(string n, float x, float y, float w, float h, Color c, bool round = false, Transform parent = null)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent ? parent : graphic, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x + w / 2, -(y + h / 2)); rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false; if (round && circle) img.sprite = circle;
            return rt;
        }
        TMP_Text T(string s, float x, float y, float w, float h, float size, Color c, TMP_FontAsset f, TextAlignmentOptions a = TextAlignmentOptions.TopLeft)
        {
            var go = new GameObject("T", typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(graphic, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
            var t = go.AddComponent<TextMeshProUGUI>(); t.font = f; t.fontSize = size; t.color = c; t.alignment = a; t.text = s; t.raycastTarget = false; t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }
        RectTransform Line(Vector2 a, Vector2 b, float thick, Color c)
        {
            var rt = R("Line", 0, 0, 1, 1, c);
            rt.pivot = new Vector2(0, 0.5f); rt.anchoredPosition = new Vector2(a.x, -a.y);
            Vector2 d = new Vector2(b.x - a.x, -(b.y - a.y)); rt.sizeDelta = new Vector2(d.magnitude, thick);
            rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            return rt;
        }
        static void Place(RectTransform rt, float cx, float cy) => rt.anchoredPosition = new Vector2(cx, -cy);

        // ── 01 감각: 같은 손 이동, 다른 물체 이동 ──
        void BuildWeight()
        {
            var raw = Rec("Weight.special_products") ?? Rec("Weight.final_products");
            if (raw != null)
            {
                var gains = raw.Split('|').Select(p => { var g = p.Split(':').FirstOrDefault(x => x.StartsWith("gain")); return g == null ? -1f : F(g.Substring(4)); }).Where(g => g > 0).ToArray();
                if (gains.Length >= 2) { _gainA = gains.Max(); _gainB = gains.Min(); HasData = true; }
            }
            string pa = HasData ? $"{_gainA * 100f:0}%" : "—", pb = HasData ? $"{_gainB * 100f:0}%" : "—";
            for (int s = 0; s < 2; s++)
            {
                float cx = s == 0 ? 380 : 1130;
                T(s == 0 ? "PRODUCT A" : "PRODUCT B", cx - 300, 10, 600, 50, 34, dim, en, TextAlignmentOptions.Top);
                R("Floor", cx - 260, 650, 520, 3, faint);
                for (int k = 0; k < 9; k++) R("Track", cx + 170, 250 + k * 44, 3, 22, faint);            // dashed hand travel
                var hand = R("Hand", cx + 145, 0, 54, 26, dim, true); var box = R("Box", cx - 110, 0, 220, 220, s == 0 ? ivory : accent);
                var serial = T(s == 0 ? "MOL-PR\n·A" : "MOL-PR\n·B", 0, 0, 200, 80, 26, MuseumPalette.Charcoal, en, TextAlignmentOptions.Center);
                serial.rectTransform.SetParent(box, false); serial.rectTransform.anchorMin = serial.rectTransform.anchorMax = serial.rectTransform.pivot = new Vector2(0.5f, 0.5f); serial.rectTransform.anchoredPosition = Vector2.zero;
                T(s == 0 ? pa : pb, cx - 300, 680, 600, 110, 96, s == 0 ? ivory : accent, numeric, TextAlignmentOptions.Top);
                T(s == 0 ? "물체 이동 / 손 이동" : "물체 이동 / 손 이동", cx - 300, 800, 600, 40, 28, dim, kr, TextAlignmentOptions.Top);
                if (s == 0) { _handA = hand; _boxA = box; } else { _handB = hand; _boxB = box; }
            }
            keyText.text = HasData ? $"같은 손 움직임 · 물체 이동 <color=#{ColorUtility.ToHtmlStringRGB(accent)}>{_gainB * 100f:0}%</color>" : "감각 기록 미측정";
        }
        void AnimateWeight()
        {
            float c = Mathf.Repeat(_t, 4.4f), u = c < 1.8f ? Mathf.SmoothStep(0, 1, c / 1.8f) : c < 2.6f ? 1f : 1f - Mathf.SmoothStep(0, 1, (c - 2.6f) / 1.8f);
            const float lift = 360f, rest = 540f;   // box centre at rest (bottom on the floor line 700)
            float ga = HasData ? _gainA : 1f, gb = HasData ? _gainB : 0.4f;
            Place(_handA, 380 + 172, rest + 97 - u * lift); Place(_handB, 1130 + 172, rest + 97 - u * lift);
            Place(_boxA, 380, rest - u * lift * ga); Place(_boxB, 1130, rest - u * lift * gb);
        }

        // ── 02 신체: 2 → 3 → 4 → 2 ──
        void BuildBody()
        {
            var max = Rec("Body.max_hands"); HasData = max != null;
            float cx = 755, top = 40;
            R("Head", cx - 55, top, 110, 110, ivory, true);
            R("Torso", cx - 7, top + 120, 14, 250, ivory);
            Line(new Vector2(cx, top + 370), new Vector2(cx - 90, top + 600), 14, ivory); Line(new Vector2(cx, top + 370), new Vector2(cx + 90, top + 600), 14, ivory);
            Line(new Vector2(cx, top + 170), new Vector2(cx - 190, top + 320), 14, ivory); Line(new Vector2(cx, top + 170), new Vector2(cx + 190, top + 320), 14, ivory);
            var weightColor = MuseumPalette.Weight;   // 추가 구성품 = 01 체험관 색
            _extra = new[] {
                Line(new Vector2(cx, top + 215), new Vector2(cx - 230, top + 140), 14, weightColor).GetComponent<Image>(),
                Line(new Vector2(cx, top + 215), new Vector2(cx + 230, top + 140), 14, weightColor).GetComponent<Image>() };
            _steps = new TMP_Text[4]; string[] lab = { "02", "03", "04", "02" };
            for (int i = 0; i < 4; i++) _steps[i] = T(lab[i], 420 + i * 180, 700, 140, 70, 54, faint, numeric, TextAlignmentOptions.Top);
            for (int i = 0; i < 3; i++) T("→", 540 + i * 180, 708, 60, 60, 40, faint, en, TextAlignmentOptions.Top);
            _bodyCount = T("02", 60, 300, 300, 160, 140, ivory, numeric);
            T("CONFIGURATION", 60, 460, 400, 40, 26, dim, en);
            string mh = HasData ? int.TryParse(max, out int m) ? m.ToString("00") : max : "—";
            keyText.text = $"최대 신체 구성 <color=#{ColorUtility.ToHtmlStringRGB(accent)}>{mh}</color>   ·   현재 신체 구성 02";
        }
        void AnimateBody()
        {
            float c = Mathf.Repeat(_t, 8f); int stage = Mathf.Min(3, (int)(c / 2f)); float local = c - stage * 2f;
            int arms = stage == 1 ? 3 : stage == 2 ? 4 : 2;
            float fade = Mathf.SmoothStep(0, 1, Mathf.Clamp01(local / 0.7f));
            int prev = stage == 0 ? 2 : stage == 1 ? 2 : stage == 2 ? 3 : 4;
            for (int i = 0; i < 2; i++)
            {
                float target = arms >= 3 + i ? 1f : 0f, from = prev >= 3 + i ? 1f : 0f;
                var col = _extra[i].color; col.a = Mathf.Lerp(from, target, fade); _extra[i].color = col;
            }
            for (int i = 0; i < 4; i++) _steps[i].color = Color.Lerp(faint, i == stage ? ivory : faint, fade);
            _bodyCount.text = arms.ToString("00");
        }

        // ── 03 능력: 1차 / 2차(보정) / 3차 + 실제 손 경로 vs 보정된 가상 손 경로 ──
        static float Pct(string v)
        {
            if (v == null) return -1f; var p = v.Split('/');
            if (p.Length == 2 && float.TryParse(p[0].Trim(), out float a) && float.TryParse(p[1].Trim(), out float b) && b > 0) return 100f * a / b;
            return F(v.TrimEnd('%'), -1f);
        }
        void BuildAbility()
        {
            _pct = new[] { Pct(Rec("Ability.basic") ?? Rec("Ability.measure_1")), Pct(Rec("Ability.boost") ?? Rec("Ability.measure_2")), Pct(Rec("Ability.final")) };
            HasData = _pct.Any(p => p >= 0);
            bool corrected = F(Rec("Ability.corrected_trials"), 0) > 0 ||
                             F(Rec("Ability.early_assists"), 0) > 0 || F(Rec("Ability.late_assists"), 0) > 0;
            var band = R("AssistBand", 250, 60, 210, 690, accent); band.GetComponent<Image>().color = new Color(accent.r, accent.g, accent.b, 0.16f);
            T("SYSTEM\nASSISTANCE", 230, 70, 250, 80, 22, accent, en, TextAlignmentOptions.Top).textWrappingMode = TextWrappingModes.Normal;
            R("Base", 30, 720, 680, 3, faint);
            _bars = new RectTransform[3]; string[] n = { "1차", "2차", "3차" };
            for (int i = 0; i < 3; i++)
            {
                float x = 70 + i * 220;
                _bars[i] = R("Bar" + i, x, 720, 150, 1, i == 1 ? accent : ivory);
                _bars[i].pivot = new Vector2(0.5f, 0f); _bars[i].anchoredPosition = new Vector2(x + 75, -720);
                T(_pct[i] >= 0 ? $"{_pct[i]:0}%" : "—", x - 25, 160, 200, 60, 46, i == 1 ? accent : ivory, numeric, TextAlignmentOptions.Top);
                T(n[i], x, 735, 150, 50, 32, dim, kr, TextAlignmentOptions.Top);
            }
            // path panel (right half)
            var target = new Vector2(1400, 170); var start = new Vector2(860, 650);
            _pathFix = Bezier(start, new Vector2(1120, 600), target, 22);
            _pathReal = Bezier(start, new Vector2(1100, 640), new Vector2(1330, 300), 22);
            for (int i = 0; i < _pathReal.Length - 1; i += 2) Line(_pathReal[i], _pathReal[i + 1], 6, dim);           // gray dashed
            for (int i = 0; i < _pathFix.Length - 1; i++) Line(_pathFix[i], _pathFix[i + 1], 7, accent);               // green solid
            var tg = R("Target", target.x - 32, target.y - 32, 64, 64, MuseumPalette.SignalYellow, true);
            _dotReal = R("RealHand", 0, 0, 34, 34, dim, true); _dotFix = R("VirtualHand", 0, 0, 34, 34, accent, true);
            R("LegReal", 820, 770, 40, 5, dim); T("실제 손 경로", 875, 752, 300, 40, 26, dim, kr);
            R("LegFix", 1110, 770, 40, 6, accent); T("보정된 가상 손", 1165, 752, 300, 40, 26, accent, kr);
            var cm = Rec("Ability.correction_max_cm");
            T(cm != null ? $"최대 보정 {cm} cm" : "", 820, 812, 680, 40, 26, dim, kr);
            var self = Rec("Ability.self_assessment");
            var early = Rec("Ability.early_assists"); var late = Rec("Ability.late_assists");
            string timing = early != null || late != null ? $"  ·  빠른 입력 {early ?? "0"}회  /  늦은 입력 {late ?? "0"}회" : "";
            keyText.text = (self != null ? $"“{self}”  —  " : "") +
                           (corrected ? "<size=80%>시스템 보정이 적용된 구간이 있습니다.</size>" : "<size=80%>보정 개입 기록 없음</size>") + timing;
        }
        static Vector2[] Bezier(Vector2 a, Vector2 b, Vector2 c, int n)
        {
            var r = new Vector2[n]; for (int i = 0; i < n; i++) { float t = i / (n - 1f); r[i] = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c; } return r;
        }
        static Vector2 Along(Vector2[] p, float u)
        {
            float f = Mathf.Clamp01(u) * (p.Length - 1); int i = Mathf.Min(p.Length - 2, (int)f); return Vector2.Lerp(p[i], p[i + 1], f - i);
        }
        void AnimateAbility()
        {
            float g = Mathf.SmoothStep(0, 1, Mathf.Clamp01(_t / 1.6f));
            for (int i = 0; i < 3; i++) _bars[i].sizeDelta = new Vector2(150, Mathf.Max(1f, Mathf.Max(0, _pct[i]) / 100f * 520f * g));
            float c = Mathf.Repeat(_t, 3.2f), u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(c / 2.4f));
            var a = Along(_pathReal, u); var b = Along(_pathFix, u);
            Place(_dotReal, a.x, a.y); Place(_dotFix, b.x, b.y);
        }

        // ── 04 행동: 관찰 링 + 눈 ──
        void BuildWill()
        {
            _seconds = F(Rec("DoNothing.duration")); HasData = _seconds >= 0;
            _progress = HasData ? Mathf.Clamp01(_seconds / 60f) : 0f;
            float cx = 400, cy = 400, rad = 330;
            _ring = new Image[60];
            for (int i = 0; i < 60; i++)
            {
                float a = Mathf.PI / 2 - i / 60f * Mathf.PI * 2;
                var seg = R("Seg" + i, cx + Mathf.Cos(a) * rad - 9, cy - Mathf.Sin(a) * rad - 26, 18, 52, faint);
                seg.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg - 90f); _ring[i] = seg.GetComponent<Image>();
            }
            _pupils = new RectTransform[2];
            for (int s = 0; s < 2; s++)
            {
                float ex = cx + (s == 0 ? -95 : 95);
                R("Eye" + s, ex - 62, cy - 120, 124, 170, ivory, true);
                _pupils[s] = R("Pupil" + s, ex - 23, cy - 60, 46, 74, MuseumPalette.Black, true);
            }
            _secText = T("", 0, 770, 800, 90, 60, ivory, numeric, TextAlignmentOptions.Top);
            var reason = Rec("DoNothing.end_detail") ?? Rec("DoNothing.reason");
            T("OBSERVATION RECORD", 880, 140, 620, 40, 28, dim, en);
            T("관찰 종료 사유", 880, 220, 620, 50, 34, dim, kr);
            var r = T(reason ?? "미측정", 880, 280, 620, 200, 64, accent, krBold); r.textWrappingMode = TextWrappingModes.Normal;
            keyText.text = HasData ? "행동은 기록되었습니다." : "행동 기록 미측정";
        }
        void AnimateWill()
        {
            float g = Mathf.SmoothStep(0, 1, Mathf.Clamp01(_t / 3f)) * _progress;
            int lit = Mathf.RoundToInt(g * 60f);
            for (int i = 0; i < 60; i++) _ring[i].color = i < lit ? accent : faint;
            _secText.text = HasData ? $"{g * 60f:00.00} / 60.00 SEC" : "— / 60.00 SEC";
            // pupils drift slowly toward the viewer's head (no flicker)
            var cam = Camera.main; Vector2 look = Vector2.zero;
            if (cam) { var lp = graphic.InverseTransformPoint(cam.transform.position); look = new Vector2(Mathf.Clamp(lp.x / 2000f, -1, 1), Mathf.Clamp(lp.y / 2000f, -1, 1)); }
            for (int s = 0; s < 2; s++)
            {
                float ex = 400 + (s == 0 ? -95 : 95);
                var target = new Vector2(ex + look.x * 30f, -370f + look.y * 30f);
                _pupils[s].anchoredPosition = Vector2.Lerp(_pupils[s].anchoredPosition, target, Time.deltaTime * 3f);
            }
        }

        void Update()
        {
            _t += Time.deltaTime;
            switch (index) { case 0: AnimateWeight(); break; case 1: AnimateBody(); break; case 2: AnimateAbility(); break; default: AnimateWill(); break; }
        }

        /// <summary>장면 1: FINAL CLASSIFICATION 화면으로 천천히 전환.</summary>
        public System.Collections.IEnumerator ShowClassification(float seconds)
        {
            if (!classification) yield break;
            classification.gameObject.SetActive(true);
            for (float t = 0; t < seconds; t += Time.deltaTime) { classification.alpha = Mathf.SmoothStep(0, 1, t / seconds); yield return null; }
            classification.alpha = 1f;
        }
    }
}
