using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>공용 짧은 질문 패널: 보기(최대 8개) 하나를 고르거나 건너뛴다 (-1). 생성: MuseumUIBuilder.ChoicePanel().</summary>
    public class ChoicePanel : MonoBehaviour
    {
        public TMP_Text eyebrow;
        public TMP_Text title;
        public List<MuseumButton> options = new List<MuseumButton>();
        public MuseumButton skipButton;
        System.Action<int> _cb;

        void Awake()
        {
            for (int i = 0; i < options.Count; i++)
            {
                int idx = i;
                options[i].Button.onClick.AddListener(() => Answer(idx));
            }
            if (skipButton) skipButton.Button.onClick.AddListener(() => Answer(-1));
        }

        public void Ask(string eyebrowText, string titleText, IList<string> choices, System.Action<int> cb)
        {
            gameObject.SetActive(true);
            if (eyebrow) eyebrow.text = eyebrowText;
            if (title) title.text = titleText;
            _cb = cb;
            for (int i = 0; i < options.Count; i++)
            {
                bool on = i < choices.Count;
                options[i].gameObject.SetActive(on);
                if (on) { options[i].SetText(choices[i]); options[i].SetStyle(MuseumButton.Style.Secondary); }
            }
        }

        void Answer(int i)
        {
            var cb = _cb; _cb = null;
            gameObject.SetActive(false);
            cb?.Invoke(i);
        }

        public void Hide() { _cb = null; gameObject.SetActive(false); }
    }
}
