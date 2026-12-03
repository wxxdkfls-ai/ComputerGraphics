using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.Ability
{
    /// <summary>반응 검정의 목표 표시 (검은 작은 화면): 색 원 + 번호 + 정답/오답 표시. 색만으로 구분하지 않는다.</summary>
    public class TargetDisplay : MonoBehaviour
    {
        public Image swatch;
        public TMP_Text number;
        public TMP_Text caption;

        public void Show(Color c, int n, string text)
        {
            if (swatch) { swatch.enabled = true; swatch.color = c; }
            if (number) number.text = n.ToString();
            if (caption) caption.text = text;
        }

        public void Clear(string text = "")
        {
            if (swatch) swatch.enabled = false;
            if (number) number.text = "";
            if (caption) caption.text = text;
        }

        public void SetCaption(string text) { if (caption) caption.text = text; }
    }
}
