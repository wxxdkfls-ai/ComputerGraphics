using System;
using System.Collections;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 관람 패스 발급기. 물리 버튼을 누르면 발급구에서 카드가 밀려 나온다. 이미 발급받았다면 같은 카드를 다시 불러온다(재호출).
    /// 카드를 처음 손에서 놓으면 그 뒤로는 허리 앞 보관대(PassDock)로 돌아간다.
    /// </summary>
    public class PassDispenser : MonoBehaviour
    {
        public PhysicalButton button;
        public Transform slot;            // 카드가 나오는 자리 (+Z = 밀려 나오는 방향)
        public VisitorPass prefab;
        public Renderer lamp;
        public Material lampOff, lampOn;
        public AudioSource source;
        public event Action Issued;
        bool _busy;

        void Awake() { if (button) button.Pressed += Press; }

        public void Highlight(bool on) { if (lamp && lampOn && lampOff) lamp.sharedMaterial = on ? lampOn : lampOff; }

        public void Press()
        {
            if (_busy) return;
            var dock = PassDock.Ensure(prefab);
            if (MuseumSession.PassIssued && dock.Pass)
            {
                // 재호출: 카드를 보관대로 즉시 돌려보낸다 (분실 복구)
                if (!dock.Pass.Held) dock.Pass.SetHome(dock.anchor, false);
                return;
            }
            StartCoroutine(Dispense(dock));
        }

        IEnumerator Dispense(PassDock dock)
        {
            _busy = true;
            if (source) source.PlayOneShot(ProceduralSfx.Rise(0.7f), 0.7f);
            var pass = Instantiate(prefab, slot.position, slot.rotation, slot);
            pass.name = "VisitorPass";
            MuseumSession.IssuePass();
            pass.Apply();
            pass.SetHome(slot, true);
            var start = new Vector3(0, 0, -0.06f);
            for (float t = 0; t < 0.7f; t += Time.deltaTime) { pass.transform.localPosition = Vector3.Lerp(start, Vector3.zero, Mathf.SmoothStep(0, 1, t / 0.7f)); yield return null; }
            pass.transform.localPosition = Vector3.zero;
            if (source) source.PlayOneShot(ProceduralSfx.Clink(), 0.8f);
            Highlight(false);
            pass.HighlightVisitor(3.5f);   // 처음부터 "VISITOR(관람객)" 표시를 눈에 남긴다 — 엔딩의 EXHIBIT 변환과 짝
            Issued?.Invoke();
            // 처음 집을 때까지 발급구에 머문다 → 집은 뒤 놓으면 보관대로
            while (pass && !pass.Held) yield return null;
            if (pass) dock.Adopt(pass);
            _busy = false;
        }
    }
}
