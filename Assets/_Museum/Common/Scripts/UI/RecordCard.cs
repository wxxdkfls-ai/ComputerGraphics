using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 공통 기록물 (VISITOR RECORD) — 네 부서의 기록표가 같은 박물관 문서처럼 보이도록 같은 레이아웃을 쓴다 (기획서 03 상세 §13.2).
    /// 아이보리 바탕 / 부서 컬러 상단 바 / 워드마크 / 전시실 번호 / 큰 숫자 행 / 얇은 구분선 / 원형 확인 도장 / 바코드 그래픽.
    /// 생성: MuseumUIBuilder.BuildRecordCard().
    /// </summary>
    public class RecordCard : MonoBehaviour
    {
        public Image topBar;
        public TMP_Text header;      // e.g. EXHIBITION 03 / OFFICIAL RECORD
        public TMP_Text title;       // e.g. ABILITY CERTIFICATE
        public TMP_Text subtitle;    // e.g. 능력 검정 기록표
        public TMP_Text number;      // big hall number "03"
        public List<TMP_Text> labels = new List<TMP_Text>();
        public List<TMP_Text> values = new List<TMP_Text>();
        public TMP_Text visitor;
        public Image stampRing;
        public TMP_Text stampText;

        /// <summary>
        /// 공통 결과서 (서사 수정안 06): 모든 전시실이 같은 형식 — "M.O.L." · 전시 번호 · 전시실 색 막대 · 실제 주제(영문) · 기록 이름.
        /// 각 전시실이 넘기는 머리말 문자열 대신 번호로 공통 형식을 채운다 (처음엔 기념 기록표처럼, 마지막엔 한 개체의 관찰 기록으로 읽히도록).
        /// </summary>
        public void SetHeader(Color accent, string headerText, string titleText, string subtitleText, string hallNumber)
        {
            ExhibitionInfo info = null;
            foreach (var e in MuseumExhibitions.All) if (e.Number == hallNumber) info = e;
            if (topBar) topBar.color = accent;
            if (header) header.text = "M.O.L.";
            if (title) title.text = info != null ? info.themeEn : titleText;
            if (subtitle) subtitle.text = info != null ? RecordName(info.id) : subtitleText;
            if (number) { number.text = hallNumber; number.color = MuseumPalette.Charcoal; }
            if (stampRing) stampRing.enabled = false;
        }

        public static string RecordName(string id) => id == "Weight" ? "감각 반응 기록" : id == "Body" ? "신체 인식 기록" : id == "Ability" ? "수행 능력 기록" : "행동 관찰 기록";

        public void SetRows(IList<string> rowLabels, IList<string> rowValues)
        {
            for (int i = 0; i < labels.Count; i++)
            {
                bool on = i < rowLabels.Count;
                labels[i].gameObject.SetActive(on);
                values[i].gameObject.SetActive(on);
                if (on) { labels[i].text = rowLabels[i]; values[i].text = rowValues[i]; }
            }
        }

        /// <summary>개체 식별 번호 — 상품·장비 라벨과 같은 체계 (MOL-OB003-…, SN …).</summary>
        public void SetVisitor(string id) { if (visitor) visitor.text = $"{MuseumSession.ObjectSerial}     SN {MuseumSession.SerialNumber}"; }
        public void SetStamp(string text, bool show) { if (stampText) { stampText.text = "RECORD COLLECTED"; stampText.enabled = true; } if (stampRing) stampRing.enabled = false; }
    }
}
