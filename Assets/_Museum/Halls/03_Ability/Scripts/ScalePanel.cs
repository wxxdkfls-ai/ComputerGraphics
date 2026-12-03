using System.Collections.Generic;
using TMPro;
using UnityEngine;
using MuseumOfLies.Common;

namespace MuseumOfLies.Ability
{
    /// <summary>숫자 하나를 고르는 질문 패널 (0–10 예측, 1–7 척도 공용). 레이로 고르고 [확인].</summary>
    public class ScalePanel : MonoBehaviour
    {
        public TMP_Text eyebrow;
        public TMP_Text title;
        public TMP_Text body;
        public TMP_Text minLabel;
        public TMP_Text maxLabel;
        public UnityEngine.UI.Image accentBar;
        public List<MuseumButton> buttons = new List<MuseumButton>(); // up to 11
        public MuseumButton confirmButton;

        int _min, _choice = int.MinValue;
        System.Action<int> _onAnswer;

        void Awake()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                int idx = i;
                buttons[i].Button.onClick.AddListener(() => { _choice = _min + idx; Refresh(); });
            }
            if (confirmButton) confirmButton.Button.onClick.AddListener(Confirm);
        }

        public void Ask(string eyebrowText, string titleText, string bodyText, int min, int max, string minText, string maxText, Color accent, System.Action<int> onAnswer)
        {
            gameObject.SetActive(true);
            if (eyebrow) eyebrow.text = eyebrowText;
            if (title) title.text = titleText;
            if (body) body.text = bodyText;
            if (minLabel) minLabel.text = minText;
            if (maxLabel) maxLabel.text = maxText;
            if (accentBar) accentBar.color = accent;
            _min = min; _choice = int.MinValue; _onAnswer = onAnswer;
            for (int i = 0; i < buttons.Count; i++)
            {
                bool on = min + i <= max;
                buttons[i].gameObject.SetActive(on);
                if (on) buttons[i].SetText((min + i).ToString());
            }
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < buttons.Count; i++)
                buttons[i].SetStyle(_choice == _min + i ? MuseumButton.Style.Primary : MuseumButton.Style.Secondary);
            if (confirmButton) confirmButton.SetStyle(_choice != int.MinValue ? MuseumButton.Style.Primary : MuseumButton.Style.Disabled);
        }

        void Confirm()
        {
            if (_choice == int.MinValue) return;
            gameObject.SetActive(false);
            var cb = _onAnswer; _onAnswer = null;
            cb?.Invoke(_choice);
        }

        public void Hide() { gameObject.SetActive(false); _onAnswer = null; }
    }
}
