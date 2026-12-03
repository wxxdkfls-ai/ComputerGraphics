using UnityEngine;

namespace MuseumOfLies.Ability
{
    /// <summary>책상 위 큰 아케이드 버튼. 보이는 손(가상 손) 검지 끝으로 누른다.</summary>
    public class ConsoleButton : MonoBehaviour
    {
        public Transform cap;                 // moves down when pressed
        public float pressDepth = 0.018f;
        public float radius = 0.08f;
        [Tooltip("Cap half height (top surface above the cap pivot)")] public float capHalfHeight = 0.022f;
        public VirtualHand[] hands;
        public System.Action Pressed;
        public bool armed;

        Vector3 _capRest;
        float _cooldown;

        void Awake() { if (cap) _capRest = cap.localPosition; }

        void Update()
        {
            if (_cooldown > 0f) _cooldown -= Time.deltaTime;
            float push = 0f;
            Vector3 top = cap ? cap.parent.TransformPoint(_capRest + Vector3.up * capHalfHeight) : transform.position;
            foreach (var h in hands)
            {
                if (h == null || h.indexTip == null) continue;
                var local = transform.InverseTransformPoint(h.indexTip.position);
                var topLocal = transform.InverseTransformPoint(top);
                float horiz = new Vector2(local.x - topLocal.x, local.z - topLocal.z).magnitude;
                if (horiz > radius) continue;
                float below = topLocal.y + 0.01f - local.y;
                if (below > 0f && below < 0.12f) push = Mathf.Max(push, below);
            }
            float d = Mathf.Clamp(push, 0f, pressDepth);
            if (cap) cap.localPosition = _capRest - Vector3.up * d;
            if (armed && push >= pressDepth * 0.8f && _cooldown <= 0f)
            {
                _cooldown = 1f;
                armed = false;
                Pressed?.Invoke();
            }
        }
    }
}
