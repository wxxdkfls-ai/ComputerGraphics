using System.Collections.Generic;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.Entrance
{
    /// <summary>
    /// PROLOGUE — 최초 등록 설문 "관람 전 확인 절차" (M.O.L. / REGISTRATION 01 — 05).
    /// 01–04: 1–5 척도, 05: "당신은 인간입니까?" 예 / 아니오. 한 화면에 한 문항씩 (VR 가독성).
    /// 어떤 답을 골라도 M.O.L.은 같은 대사로 응답하며, 인간임을 인증했다는 표현은 쓰지 않는다.
    /// 실명·연락처 등 개인정보는 받지 않는다.
    /// </summary>
    public class RegistrationPanel : MonoBehaviour
    {
        public static readonly string[] Questions =
        {
            "지금 보고 있는 것을 신뢰하십니까?",
            "지금 움직이는 손이 당신의 것이라고 생각하십니까?",
            "자신의 판단을 신뢰하십니까?",
            "자신의 행동은 스스로 결정한다고 생각하십니까?",
        };
        public static readonly string[] RecordKeys = { "trust_vision", "hand_ownership", "trust_judgement", "self_determination" };
        public const string HumanQuestion = "당신은 인간입니까?";

        public TMP_Text page, question, low, high;
        public List<MuseumButton> scale = new List<MuseumButton>();    // 1..5
        public List<MuseumButton> binary = new List<MuseumButton>();   // 예, 아니오
        public MuseumButton next;
        public System.Action Registered;

        public readonly int[] Answers = { -1, -1, -1, -1 };
        public string HumanAnswer { get; private set; }
        int _page, _choice = -1;

        void Awake()
        {
            for (int i = 0; i < scale.Count; i++) { int v = i + 1; scale[i].Button.onClick.AddListener(() => { _choice = v; Refresh(); }); }
            for (int i = 0; i < binary.Count; i++) { int v = i; binary[i].Button.onClick.AddListener(() => { _choice = v; Refresh(); }); }
            next.Button.onClick.AddListener(Next);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            MuseumSession.EnsureStarted();
            _page = 0; _choice = -1;
            Refresh();
        }

        void Next()
        {
            if (_choice < 0) return;
            if (_page < 4) { Answers[_page] = _choice; _page++; _choice = -1; Refresh(); return; }
            HumanAnswer = _choice == 0 ? "예" : "아니오";
            gameObject.SetActive(false);
            Registered?.Invoke();
        }

        void Refresh()
        {
            bool last = _page == 4;
            if (page) page.text = $"{_page + 1:00} — 05";
            if (question)
            {
                question.text = last ? $"<b>5. {HumanQuestion}</b>" : $"{_page + 1:00}. {Questions[_page]}";
                question.fontSize = last ? 64 : 40;
            }
            if (low) low.gameObject.SetActive(!last);
            if (high) high.gameObject.SetActive(!last);
            for (int i = 0; i < scale.Count; i++)
            {
                scale[i].gameObject.SetActive(!last);
                scale[i].SetStyle(_choice == i + 1 ? MuseumButton.Style.Primary : MuseumButton.Style.Secondary);
            }
            for (int i = 0; i < binary.Count; i++)
            {
                binary[i].gameObject.SetActive(last);
                binary[i].SetStyle(_choice == i ? MuseumButton.Style.Primary : MuseumButton.Style.Secondary);
            }
            next.SetText(last ? "제출" : "다음", last ? "✓" : "→");
            next.SetStyle(_choice >= 0 ? MuseumButton.Style.Primary : MuseumButton.Style.Disabled);
        }
    }
}
