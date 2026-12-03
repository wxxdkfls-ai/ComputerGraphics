using System.Collections.Generic;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.Entrance
{
    /// <summary>
    /// VISITOR REGISTRATION (마스터 §13): 자동 생성 관람객 번호, 진행 0/4, 접근 등급, 최종 전시 잠금 + 확신도 질문(5단계).
    /// 실명·연락처 등 개인정보는 받지 않는다.
    /// </summary>
    public class RegistrationPanel : MonoBehaviour
    {
        public TMP_Text visitorId, status, access, final;
        public List<MuseumButton> scale = new List<MuseumButton>();   // 1..5
        public MuseumButton confirm;
        public System.Action<int> Registered;
        int _choice = -1;

        void Awake()
        {
            for (int i = 0; i < scale.Count; i++) { int v = i + 1; scale[i].Button.onClick.AddListener(() => { _choice = v; Refresh(); }); }
            confirm.Button.onClick.AddListener(() => { if (_choice > 0) { gameObject.SetActive(false); Registered?.Invoke(_choice); } });
        }

        public void Open()
        {
            gameObject.SetActive(true);
            MuseumSession.EnsureStarted();
            if (visitorId) visitorId.text = MuseumSession.VisitorId;
            if (status) status.text = $"{MuseumSession.CompletedCount} / 4";
            if (access) access.text = "VISITOR";
            if (final) final.text = "LOCKED";
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < scale.Count; i++) scale[i].SetStyle(_choice == i + 1 ? MuseumButton.Style.Primary : MuseumButton.Style.Secondary);
            confirm.SetStyle(_choice > 0 ? MuseumButton.Style.Primary : MuseumButton.Style.Disabled);
        }
    }
}
