using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.DoNothing
{
    /// <summary>정면 메인 디스플레이 (기획서 04 §13.1): 남은 시간 > 상태 > 도전 횟수·최고 기록 > 짧은 안내.</summary>
    public class DoNothingDisplay : MonoBehaviour
    {
        public TMP_Text timer;
        public TMP_Text attempt;
        public TMP_Text best;
        public TMP_Text status;
        public TMP_Text message;
        public Image statusBar;

        public void SetTime(float seconds) { if (timer) timer.text = TimerDisplay.Format(Mathf.Max(0f, seconds)); }
        public void SetRaw(string s) { if (timer) timer.text = s; }
        public void SetAttempt(int n) { if (attempt) attempt.text = n <= 0 ? "도전 —" : $"도전 {n}회"; }
        public void SetBest(float s) { if (best) best.text = $"최고 연속 {TimerDisplay.FormatElapsed(s)}"; }
        public void SetMessage(string s) { if (message) message.text = s ?? ""; }

        /// <summary>Status always has text + icon (never color alone).</summary>
        public void SetStatus(string text, Color c)
        {
            if (status) status.text = text;
            if (statusBar) statusBar.color = c;
        }
    }
}
