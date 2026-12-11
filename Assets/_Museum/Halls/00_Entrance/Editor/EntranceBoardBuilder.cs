using MuseumOfLies.Common;
using MuseumOfLies.EditorTools;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.Entrance.EditorTools
{
    /// <summary>PROLOGUE 정면 안내 화면 — 기관 모니터처럼 어두운 화면에 세 페이지 (HUMAN ARCHIVE PROJECT · 네 가지 검증 · 등록 번호).</summary>
    public static class EntranceBoardBuilder
    {
        const float W = 1200, H = 720;
        static readonly string[] ProjectKr = { "감각", "신체", "능력", "행동" };
        static readonly string[] ProjectEn = { "PERCEPTION", "EMBODIMENT", "AGENCY", "VOLITION" };
        static readonly string[] AssessEn = { "01  /  SENSORY ASSESSMENT", "02  /  PHYSICAL ADAPTATION", "03  /  PERFORMANCE ASSESSMENT", "04  /  BEHAVIORAL REGULATION" };
        static readonly string[] AssessKr = { "감각 판단 능력", "신체 적응 능력", "과업 수행 능력", "행동 조절 능력" };

        public static EntranceBoard Build(Transform parent, Vector3 localPos)
        {
            var root = MuseumUIBuilder.WorldCanvas("ArchiveBoard", W, H, false);
            root.SetParent(parent, false); root.localPosition = localPos; root.localRotation = Quaternion.identity;
            MuseumUIBuilder.Stretch(MuseumUIBuilder.Img("Screen", root, MuseumPalette.Charcoal).rectTransform);
            var board = root.gameObject.AddComponent<EntranceBoard>();
            var dim = Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.55f);
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            CanvasGroup Page(string n) { var p = MuseumUIBuilder.Img(n, root, new Color(0, 0, 0, 0)); MuseumUIBuilder.Stretch(p.rectTransform); return p.gameObject.AddComponent<CanvasGroup>(); }
            TMP_Text T(Transform p, string n, string s, TMP_FontAsset f, float size, Color c, float x, float y, float w, float h, TextAlignmentOptions al = TextAlignmentOptions.TopLeft)
            { var t = MuseumUIBuilder.Text(n, p, f, size, c, al, s); MuseumUIBuilder.TopLeft(t.rectTransform, x, y, w, h); return t; }
            Image Box(Transform p, string n, Color c, float x, float y, float w, float h, bool round = false)
            { var i = MuseumUIBuilder.Img(n, p, c); if (round) i.sprite = knob; MuseumUIBuilder.TopLeft(i.rectTransform, x, y, w, h); return i; }

            // 0 — HUMAN ARCHIVE PROJECT
            var p0 = Page("Page_Project");
            T(p0.transform, "Eyebrow", "M.O.L.  /  REGISTRATION SYSTEM", MuseumUIBuilder.EnRegular, 26, dim, 70, 60, 1060, 40);
            T(p0.transform, "Title", "HUMAN ARCHIVE PROJECT", MuseumUIBuilder.EnBold, 72, MuseumPalette.Ivory, 70, 110, 1060, 100);
            T(p0.transform, "TitleKr", "인간 기록 보존 프로젝트", MuseumUIBuilder.KrBold, 40, MuseumPalette.Ivory, 70, 210, 1060, 60);
            Box(p0.transform, "Rule", Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.25f), 70, 300, 1060, 2);
            var items = new CanvasGroup[4];
            for (int i = 0; i < 4; i++)
            {
                var col = MuseumExhibitions.All[i].Color;
                var g = MuseumUIBuilder.Img("Item" + i, p0.transform, new Color(0, 0, 0, 0)); MuseumUIBuilder.TopLeft(g.rectTransform, 70 + i * 270, 350, 240, 300);
                items[i] = g.gameObject.AddComponent<CanvasGroup>();
                var t = g.transform;
                Box(t, "Frame", Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Black, 0.4f), 0, 0, 240, 190);
                // 간결한 상징 — 감각: 원 · 신체: 두 손 · 능력: 오르는 막대 · 행동: 정지선
                if (i == 0) Box(t, "G", col, 80, 55, 80, 80, true);
                if (i == 1) { Box(t, "G1", col, 78, 45, 32, 100, true); Box(t, "G2", col, 130, 45, 32, 100, true); }
                if (i == 2) { Box(t, "G1", col, 70, 110, 28, 35); Box(t, "G2", col, 106, 80, 28, 65); Box(t, "G3", col, 142, 50, 28, 95); }
                if (i == 3) { Box(t, "G1", col, 50, 92, 140, 8); Box(t, "G2", col, 112, 70, 16, 52); }
                T(t, "En", ProjectEn[i], MuseumUIBuilder.EnRegular, 24, dim, 0, 205, 240, 34);
                T(t, "Kr", ProjectKr[i], MuseumUIBuilder.KrBold, 38, MuseumPalette.Ivory, 0, 240, 240, 52);
            }
            board.projectItems = items;

            // 1 — 네 가지 기초 검증 (상세한 조작 방식은 공개하지 않는다)
            var p1 = Page("Page_Assessments");
            T(p1.transform, "Eyebrow", "APPLICANT REGISTRATION  /  BASIC ASSESSMENTS", MuseumUIBuilder.EnRegular, 26, dim, 70, 60, 1060, 40);
            T(p1.transform, "Title", "네 가지 기초 검증", MuseumUIBuilder.KrBold, 56, MuseumPalette.Ivory, 70, 110, 1060, 80);
            var rows = new CanvasGroup[4];
            for (int i = 0; i < 4; i++)
            {
                var g = MuseumUIBuilder.Img("Row" + i, p1.transform, new Color(0, 0, 0, 0)); MuseumUIBuilder.TopLeft(g.rectTransform, 70, 230 + i * 110, 1060, 90);
                rows[i] = g.gameObject.AddComponent<CanvasGroup>();
                Box(g.transform, "Dot", MuseumExhibitions.All[i].Color, 0, 30, 24, 24, true);
                T(g.transform, "En", AssessEn[i], MuseumUIBuilder.Numeric, 32, MuseumPalette.Ivory, 50, 18, 650, 50);
                T(g.transform, "Kr", AssessKr[i], MuseumUIBuilder.KrRegular, 34, dim, 720, 18, 340, 50, TextAlignmentOptions.TopRight);
                Box(g.transform, "Rule", Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.18f), 0, 88, 1060, 2);
            }
            board.assessmentItems = rows;

            // 2 — 등록 번호 (이후 모든 기록·명판에서 같은 번호)
            var p2 = Page("Page_Registration");
            T(p2.transform, "Eyebrow", "HUMAN ARCHIVE PROJECT", MuseumUIBuilder.EnRegular, 28, dim, 70, 60, 1060, 40);
            T(p2.transform, "Label", "REGISTRATION NO.", MuseumUIBuilder.EnRegular, 34, MuseumPalette.Ivory, 70, 140, 1060, 50);
            T(p2.transform, "Number", MuseumSession.RegistrationNo, MuseumUIBuilder.Numeric, 170, MuseumPalette.Ivory, 60, 190, 1080, 210);
            Box(p2.transform, "Rule", Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.25f), 70, 440, 1060, 2);
            T(p2.transform, "Class", "CLASSIFICATION:  APPLICANT", MuseumUIBuilder.Numeric, 34, MuseumPalette.Ivory, 70, 480, 1060, 50);
            T(p2.transform, "Status", "STATUS:  ASSESSMENT PENDING", MuseumUIBuilder.Numeric, 34, dim, 70, 540, 1060, 50);

            board.pages = new[] { p0, p1, p2 };
            return board;
        }
    }
}
