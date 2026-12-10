using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.DoNothing
{
    /// <summary>M.O.L. / OBSERVATION REPORT 04 — 행동 관찰 결과서. 점수·등급 없음: 1초 만에 행동하든 60초를 채우든 같은 형식으로 보존된다.</summary>
    public class ObservationReport : MonoBehaviour
    {
        public TMP_Text duration, reason, serial;
        public Image barFill;
        public float barWidth = 1060f;
        public MuseumButton confirm;

        public void Show(float seconds, float goal, string endReason)
        {
            gameObject.SetActive(true);
            if (duration) duration.text = seconds.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
            if (reason) reason.text = endReason;
            if (serial) serial.text = MuseumSession.ObjectSerial;
            if (barFill) { var r = barFill.rectTransform; r.sizeDelta = new Vector2(barWidth * Mathf.Clamp01(seconds / goal), r.sizeDelta.y); }
        }
    }
}
