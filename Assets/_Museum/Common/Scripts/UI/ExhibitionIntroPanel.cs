using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 전시실 공통 행동 지침 패널 (마스터 §21): DEPARTMENT 0N / CODE / 한글 제목 / 부서명 / ASSIGNED ROLE / YOUR TASK / HOW TO PLAY / START TASK.
    /// 모든 전시실이 같은 레이아웃을 쓰고 색·역할·게임 방법만 바뀐다. InstructionPanel을 상속해 기존 코드(Show, primaryButton)와 호환.
    /// </summary>
    public class ExhibitionIntroPanel : InstructionPanel
    {
        public Image topBar;
        public TMP_Text department, code, titleKr, deptName, role, task, howTo;
        [Tooltip("Collection-style header: hall-colour number tile + tagline under the Korean title")]
        public Image numberTile;
        public TMP_Text numberText, tagline;

        public override void SetContent(string eyebrowText, string titleText, string bodyText, Color accent, string buttonText = null)
        {
            var info = MuseumExhibitions.Get(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            if (info != null) Apply(info, bodyText, buttonText ?? "업무 시작");
            else base.SetContent(eyebrowText, titleText, bodyText, accent, buttonText);
        }

        public void Apply(ExhibitionInfo info, string howToPlay, string startLabel = "업무 시작  START TASK")
        {
            var c = info.Color;
            if (topBar) topBar.color = c;
            if (accentBar) accentBar.color = c;
            if (department) department.text = $"DEPARTMENT {info.Number}";
            if (numberTile) numberTile.color = c;
            if (numberText) numberText.text = info.Number;
            if (code) code.text = info.code;
            if (titleKr) titleKr.text = tagline ? info.titleKr : $"{info.titleKr}<size=55%>   {info.tagline}</size>";
            if (tagline) tagline.text = info.tagline;
            if (deptName) deptName.text = $"마지막 전시 · 등록된 모듈   {MuseumSession.RegisteredCount}/3";
            if (role) role.text = info.role;
            if (task) task.text = info.task;
            if (howTo) howTo.text = howToPlay;
            if (primaryButton) primaryButton.SetText(startLabel, "▶");
        }
    }
}
