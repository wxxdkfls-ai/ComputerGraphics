using UnityEngine;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// 실제로 눌리는 버튼 (PhysicalButton). 보이는 손(가상 손)의 검지 끝으로 누른다.
    /// 눌림은 손가락을 떼었다가 다시 눌러야 한 번 더 인정된다. 정답 시 테두리 점등(Flash).
    /// </summary>
    public class ConsoleButton : MonoBehaviour
    {
        public int index;
        public Transform cap;
        public float pressDepth = 0.016f;
        public float radius = 0.07f;
        [Tooltip("Cap half height (top surface above the cap pivot)")] public float capHalfHeight = 0.02f;
        public VirtualHand[] hands;
        public Renderer ring;
        public Material ringNormal, ringLit;
        public System.Action<ConsoleButton> Pressed;
        public bool armed;

        Vector3 _capRest;
        bool _down;
        float _flash;

        void Awake() { if (cap) _capRest = cap.localPosition; }

        public void Flash(float seconds = 0.3f) { _flash = seconds; if (ring && ringLit) ring.sharedMaterial = ringLit; }

        void Update()
        {
            if (_flash > 0f) { _flash -= Time.deltaTime; if (_flash <= 0f && ring && ringNormal) ring.sharedMaterial = ringNormal; }
            float push = 0f;
            Vector3 top = cap ? cap.parent.TransformPoint(_capRest + Vector3.up * capHalfHeight) : transform.position;
            var topLocal = transform.InverseTransformPoint(top);
            foreach (var h in hands)
            {
                if (h == null || h.indexTip == null) continue;
                var local = transform.InverseTransformPoint(h.indexTip.position);
                if (new Vector2(local.x - topLocal.x, local.z - topLocal.z).magnitude > radius) continue;
                float below = topLocal.y + 0.008f - local.y;
                if (below > 0f && below < 0.12f) push = Mathf.Max(push, below);
            }
            if (cap) cap.localPosition = _capRest - Vector3.up * Mathf.Clamp(push, 0f, pressDepth);
            bool down = push >= pressDepth * 0.75f;
            if (down && !_down && armed) Pressed?.Invoke(this);
            if (!down && push < pressDepth * 0.3f) _down = false;
            else if (down) _down = true;
        }
    }
}
