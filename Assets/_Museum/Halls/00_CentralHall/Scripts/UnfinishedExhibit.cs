#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.CentralHall
{
    /// <summary>
    /// 미완성 전시대 (마스터 §17): 슬롯 4개(번호·전시 색 테두리). 완료한 전시의 기록 모듈이 슬롯에 놓이고,
    /// 이번 복귀로 새로 도착한 모듈은 위에서 천천히 내려와 등록된다. 상태 표시: COLLECTED n / REQUIRED / FINAL EXHIBITION.
    /// 모듈 오브젝트를 잃어버렸어도 완료 데이터(MuseumSession)를 기준으로 자동 등록된다.
    /// </summary>
    public class UnfinishedExhibit : MonoBehaviour
    {
        public Transform[] slots = new Transform[4];          // Weight, Body, Ability, DoNothing
        public Renderer[] slotLamps = new Renderer[4];
        public Material lampOff, lampOn;
        public RecordModule modulePrefab;
        public TMP_Text title, collected, finalState;
        public Renderer coreGlow;
        public Material coreIdle, coreActive;
        public AudioSource source;
        public AudioClip registerClip;

        readonly List<RecordModule> _shown = new List<RecordModule>();

        public void Refresh(string newlyArrived)
        {
            foreach (var m in _shown) if (m) Destroy(m.gameObject);
            _shown.Clear();
            for (int i = 0; i < 4; i++)
            {
                var info = MuseumExhibitions.All[i];
                bool have = MuseumSession.Completed.Contains(info.id) || MuseumSession.CollectedModules.Contains(info.id);
                if (slotLamps[i] && lampOn && lampOff) slotLamps[i].sharedMaterial = have ? lampOn : lampOff;
                if (!have || !modulePrefab || !slots[i]) continue;
                var m = Instantiate(modulePrefab, slots[i].position, slots[i].rotation, slots[i]);
                m.Setup(info, $"{info.code.Replace(" ", "")}-{MuseumSession.VisitorId}", true);
                _shown.Add(m);
                if (info.id == newlyArrived) StartCoroutine(Arrive(m.transform));
            }
            int n = MuseumSession.CompletedCount;
            if (collected) collected.text = $"RECORDS REQUIRED: 4\nCOLLECTED: {n}";
            bool open = MuseumSession.FinalUnlocked;
            if (finalState) finalState.text = open ? "FINAL EXHIBITION: AVAILABLE" : "FINAL EXHIBITION: LOCKED";
            if (title) title.text = open ? "SPECIAL EXHIBITION\n<size=70%>특별 전시 — 준비 완료</size>" : "UNFINISHED EXHIBITION\n<size=70%>미완성 전시</size>";
            if (coreGlow && coreIdle && coreActive) coreGlow.sharedMaterial = open ? coreActive : coreIdle;
        }

        IEnumerator Arrive(Transform t)
        {
            var end = t.localPosition; var start = end + Vector3.up * 0.35f;
            float k = 0f;
            t.localPosition = start;
            yield return new WaitForSeconds(0.8f);
            while (k < 1f) { k += Time.deltaTime / 1.2f; t.localPosition = Vector3.Lerp(start, end, Mathf.SmoothStep(0f, 1f, k)); yield return null; }
            if (source && registerClip) source.PlayOneShot(registerClip);
        }
    }
}
#endif
