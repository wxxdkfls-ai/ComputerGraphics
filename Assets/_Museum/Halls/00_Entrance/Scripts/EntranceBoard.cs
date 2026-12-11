using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MuseumOfLies.Entrance
{
    /// <summary>
    /// PROLOGUE 정면 안내 화면 (통합 기획 05). 한 번에 한 페이지만, 부드러운 페이드로만 바뀐다(점멸 없음).
    /// 0 HUMAN ARCHIVE PROJECT (감각·신체·능력·행동 그래픽이 차례로) · 1 네 가지 기초 검증 · 2 등록 번호 카드.
    /// </summary>
    public class EntranceBoard : MonoBehaviour
    {
        public CanvasGroup[] pages = new CanvasGroup[0];
        public CanvasGroup[] projectItems = new CanvasGroup[0];     // 감각 · 신체 · 능력 · 행동
        public CanvasGroup[] assessmentItems = new CanvasGroup[0];  // 01–04
        int _page = -1;

        void Awake()
        {
            foreach (var p in pages) if (p) p.alpha = 0f;
            foreach (var g in projectItems) if (g) g.alpha = 0f;
            foreach (var g in assessmentItems) if (g) g.alpha = 0f;
        }

        public void Show(int page) { StopAllCoroutines(); StartCoroutine(SwitchTo(page)); }
        public void Hide() { StopAllCoroutines(); StartCoroutine(SwitchTo(-1)); }

        IEnumerator SwitchTo(int page)
        {
            if (_page >= 0 && _page < pages.Length && pages[_page]) yield return Fade(pages[_page], 0f, 0.6f);
            _page = page;
            if (page >= 0 && page < pages.Length && pages[page]) yield return Fade(pages[page], 1f, 0.9f);
        }

        /// <summary>프로젝트 그래픽(0–3) 또는 검증 항목(0–3)을 하나씩 드러낸다.</summary>
        public void RevealProject(int i) { if (i >= 0 && i < projectItems.Length) StartCoroutine(Fade(projectItems[i], 1f, 0.8f)); }
        public void RevealAssessment(int i) { if (i >= 0 && i < assessmentItems.Length) StartCoroutine(Fade(assessmentItems[i], 1f, 0.6f)); }
        public IEnumerator RevealProjectAll(float gap) { for (int i = 0; i < projectItems.Length; i++) { RevealProject(i); yield return new WaitForSeconds(gap); } }

        static IEnumerator Fade(CanvasGroup g, float to, float seconds)
        {
            if (!g) yield break;
            float from = g.alpha;
            for (float t = 0; t < seconds; t += Time.deltaTime) { g.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0, 1, t / seconds)); yield return null; }
            g.alpha = to;
        }
    }
}
