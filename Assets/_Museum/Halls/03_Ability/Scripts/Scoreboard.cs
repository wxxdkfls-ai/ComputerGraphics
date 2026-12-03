using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MuseumOfLies.Common;

namespace MuseumOfLies.Ability
{
    /// <summary>점수판: 라운드 / 점수 / 공 10개 점 (잡음 = 공 색, 놓침 = 어두운 점) / 상태 문구.</summary>
    public class Scoreboard : MonoBehaviour
    {
        public TMP_Text roundText;
        public TMP_Text scoreText;
        public TMP_Text statusText;
        public List<Image> dots = new List<Image>();

        static Color Pending => Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.LightGray, 0.14f);
        static Color Missed => Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.LightGray, 0.38f);

        public void SetRound(string label) { if (roundText) roundText.text = label; }
        public void SetScore(int caught, int total) { if (scoreText) scoreText.text = $"{caught:00}<size=60%><color=#{ColorUtility.ToHtmlStringRGB(MuseumPalette.LightGray)}> / {total:00}</color></size>"; }
        public void SetStatus(string s) { if (statusText) statusText.text = s; }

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
