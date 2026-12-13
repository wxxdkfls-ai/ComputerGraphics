using TMPro;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>관람 패스 뒷면 — 앞면과 같은 글자를 따라 쓴다 (어느 쪽으로 들어도 읽힌다).</summary>
    public class PassBackPrint : MonoBehaviour
    {
        public TMP_Text role, number, kind, footer, head;
        VisitorPass _pass;
        public void Bind(TMP_Text r, TMP_Text n, TMP_Text k, TMP_Text f, TMP_Text h) { role = r; number = n; kind = k; footer = f; head = h; }
        void Awake() { _pass = GetComponent<VisitorPass>(); }
        void LateUpdate()
        {
            if (!_pass) return;
            Copy(_pass.role, role); Copy(_pass.number, number); Copy(_pass.kind, kind); Copy(_pass.footer, footer);
            if (head && _pass.role) head.color = _pass.role.color;
        }
        static void Copy(TMP_Text a, TMP_Text b) { if (a && b && b.text != a.text) { b.text = a.text; b.color = a.color; } }
    }
}
