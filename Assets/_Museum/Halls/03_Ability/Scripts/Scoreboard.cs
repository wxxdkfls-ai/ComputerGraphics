using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MuseumOfLies.Common;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// CATCH UNIT 대형 디스플레이 (기획서 03 상세 §10.3–10.5). 위계: ① 남은 시간·수행 목표 ② 점수·콤보 ③ 잡은 공·진행 ④ 부서명·장치 번호.
    /// 성공 시 점수 튀어오름 + 작은 테두리 점등. 보정 상태는 일반 UI에 표시하지 않는다 (devText는 개발자 모드만).
    /// </summary>
    public class Scoreboard : MonoBehaviour
    {
        public TMP_Text dept, stageText, testName, timeText, scoreText, comboText, caughtText, statusText, popupText, devText;
        public RectTransform progressFill;
        public Image frame;
        public Color frameNormal = Color.gray, frameLit = Color.white;

        float _popup, _pop, _flash;

        public void SetTest(string name, int stage, int total)
        {
            if (testName) testName.text = name;
            if (stageText) stageText.text = stage > 0 ? $"TEST {stage:00} / {total:00}" : "";
        }
        public void SetTime(float seconds)
        {
            if (!timeText) return;
            timeText.text = seconds < 0f ? "" : $"TIME LEFT  {Mathf.FloorToInt(Mathf.Ceil(seconds) / 60f):00}:{Mathf.CeilToInt(seconds) % 60:00}";
        }
        public void SetScore(int score, bool pop = false) { if (scoreText) scoreText.text = $"SCORE  {score:0000}"; if (pop) _pop = 0.25f; }
        public void SetCombo(int combo) { if (comboText) comboText.text = combo > 1 ? $"{combo} COMBO" : ""; }
        public void SetCaught(int caught, int total) { if (caughtText) caughtText.text = total > 0 ? $"CAUGHT  {caught:00} / {total:00}" : ""; }
        public void SetStatus(string s) { if (statusText) statusText.text = s; }
        public void SetDev(string s) { if (devText) devText.text = s; }
        public void SetProgress(float t) { if (progressFill) progressFill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f); }
        public void Flash(float seconds = 0.25f) { _flash = seconds; if (frame) frame.color = frameLit; }

        /// <summary>Short arcade popup ("3 COMBO", "NEW RECORD", "TEST COMPLETE") — inside the display, never over the view.</summary>
        public void Popup(string s, float seconds = 1.2f) { if (popupText) { popupText.text = s; _popup = seconds; } }

        void Update()
        {
            if (_popup > 0f) { _popup -= Time.deltaTime; if (_popup <= 0f && popupText) popupText.text = ""; }
            if (_flash > 0f) { _flash -= Time.deltaTime; if (_flash <= 0f && frame) frame.color = frameNormal; }
            if (scoreText)
            {
                _pop = Mathf.Max(0f, _pop - Time.deltaTime);
                scoreText.rectTransform.localScale = Vector3.one * (1f + 0.6f * _pop);
            }
        }
    }
}
