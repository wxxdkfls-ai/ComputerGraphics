using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// M.O.L. 자막 패널. 얼굴에 고정된 HUD가 아니라 시선 아래쪽 공간에 떠 있다가 고개를 크게 돌리면 천천히 따라온다(태그-얼롱).
    /// 화자명 + 문장 + 음성 파형 막대 + (건너뛰기 가능 시) A/X 안내.
    /// </summary>
    public class SubtitleDisplay : MonoBehaviour
    {
        public TMP_Text speaker, text, hint;
        public List<RectTransform> bars = new List<RectTransform>();
        public CanvasGroup group;
        public float distance = 1.35f, drop = 0.42f, followAngle = 28f, followSpeed = 2.5f;

        Transform _head;
        Vector3 _target;
        float _alpha;
        bool _visible;

        void Start()
        {
            var rig = XRRig.Instance ? XRRig.Instance : FindFirstObjectByType<XRRig>();
            _head = rig && rig.head ? rig.head : (Camera.main ? Camera.main.transform : null);
            if (group) group.alpha = 0f;
            Place(true);
        }

        public void Show(string who, string line, bool canSkip, int index, int count)
        {
            if (speaker) speaker.text = who;
            if (text) text.text = line;
            if (hint) hint.text = canSkip ? (count > 1 ? $"{index}/{count}   ·   A / X  다음" : "A / X  넘기기") : (count > 1 ? $"{index}/{count}" : "");
            if (!_visible) Place(true);
            _visible = true;
        }

        public void Hide() { _visible = false; }

        public void HideImmediately()
        {
            _visible = false;
            _alpha = 0f;
            if (group) group.alpha = 0f;
        }

        public void SetLevel(float v)
        {
            for (int i = 0; i < bars.Count; i++)
            {
                float k = Mathf.Clamp01(v * (0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * (9f + i * 2.3f) + i)));
                bars[i].localScale = new Vector3(1f, 0.15f + 0.85f * k, 1f);
            }
        }

        void Place(bool snap)
        {
            if (!_head) return;
            var f = _head.forward; f.y = 0f;
            if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
            f.Normalize();
            var want = _head.position + f * distance + Vector3.down * drop;
            var cur = transform.position - _head.position; cur.y = 0f;
            if (snap || Vector3.Angle(cur, f) > followAngle) _target = want;
            _target.y = want.y;
        }

        void LateUpdate()
        {
            if (!_head) return;
            Place(false);
            transform.position = Vector3.Lerp(transform.position, _target, 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime));
            var look = transform.position - _head.position; look.y = 0f;
            if (look.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(look);
            _alpha = Mathf.MoveTowards(_alpha, _visible ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            if (group) group.alpha = _alpha;
        }
    }
}
