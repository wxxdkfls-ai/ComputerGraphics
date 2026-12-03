using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MuseumOfLies.Common;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// 검정 진행 디스플레이 (검은 화면, 기획서 03 §14): 검정 이름 / TEST 0N / 04 / 남은 시간 / 점수 / 콤보 / 잡은 공 / 상태 문구 / 공 점.
    /// 보정 활성화 여부는 일반 관람 UI에 표시하지 않는다 (개발자 모드에서만 devText).
    /// </summary>
    public class Scoreboard : MonoBehaviour
    {
        public TMP_Text testName;
        public TMP_Text stageText;
        public TMP_Text timeText;
        public TMP_Text scoreText;
        public TMP_Text comboText;
        public TMP_Text countText;
        public TMP_Text statusText;
        public TMP_Text popupText;
        public TMP_Text devText;
        public List<Image> dots = new List<Image>();

        float _popup;
        static Color Pending => Color.Lerp(MuseumPalette.Black, MuseumPalette.LightGray, 0.16f);
        static Color Missed => Color.Lerp(MuseumPalette.Black, MuseumPalette.LightGray, 0.38f);

        public void SetTest(string name, int stage, int total)
        {
            if (testName) testName.text = name;
            if (stageText) stageText.text = stage > 0 ? $"TEST {stage:00} / {total:00}" : "";
        }
        public void SetTime(float seconds) { if (timeText) timeText.text = seconds < 0f ? "" : $"{Mathf.CeilToInt(seconds):00}s"; }
        public void SetScore(int score) { if (scoreText) scoreText.text = score.ToString("0000"); }
        public void SetCombo(int combo) { if (comboText) comboText.text = combo > 1 ? $"{combo} COMBO" : ""; }
        public void SetCount(string s) { if (countText) countText.text = s; }
        public void SetStatus(string s) { if (statusText) statusText.text = s; }
        public void SetDev(string s) { if (devText) devText.text = s; }

        /// <summary>Short arcade popup ("3 COMBO", "NEW RECORD") — small, doesn't cover the view.</summary>
        public void Popup(string s, float seconds = 1.2f) { if (popupText) { popupText.text = s; _popup = seconds; } }

        void Update()
        {
            if (_popup > 0f) { _popup -= Time.deltaTime; if (_popup <= 0f && popupText) popupText.text = ""; }
        }

        public void ResetDots(int count)
        {
            for (int i = 0; i < dots.Count; i++)
            {
                dots[i].gameObject.SetActive(i < count);
                dots[i].color = Pending;
                dots[i].rectTransform.localScale = Vector3.one * 0.55f;
            }
        }

        public void MarkDot(int index, bool caught, Color ballColor)
        {
            if (index < 0 || index >= dots.Count) return;
            dots[index].color = caught ? ballColor : Missed;
            dots[index].rectTransform.localScale = Vector3.one * (caught ? 1f : 0.55f);
        }

        public void HighlightDot(int index)
        {
            if (index < 0 || index >= dots.Count) return;
            dots[index].color = MuseumPalette.Ivory;
            dots[index].rectTransform.localScale = Vector3.one * 0.55f;
        }
    }
}
