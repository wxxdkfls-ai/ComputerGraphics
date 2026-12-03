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

        public void SetHeader(Color accent, string headerText, string titleText, string subtitleText, string hallNumber)
        {
            if (topBar) topBar.color = accent;
            if (header) header.text = headerText;
            if (title) title.text = titleText;
            if (subtitle) subtitle.text = subtitleText;
            if (number) { number.text = hallNumber; number.color = accent; }
            if (stampRing) stampRing.color = accent;
            if (stampText) stampText.color = accent;
        }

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

        public void SetVisitor(string id) { if (visitor) visitor.text = id; }
        public void SetStamp(string text, bool show) { if (stampText) { stampText.text = text; stampText.enabled = show; } if (stampRing) stampRing.enabled = show; }
    }
}
