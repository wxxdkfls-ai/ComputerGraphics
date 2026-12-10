using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 정면 디스플레이 "M.O.L. / OBSERVATION" — 기하학적인 두 눈 + 타이머 + 진행 막대 + 한 줄 안내 + 녹화 표시.
    /// 눈동자는 플레이어 머리 위치를 아주 미세하게 따라간다 (내가 움직이지 않아도 계속 보고 있다는 느낌). 깜빡임·감기는 1초 이상의 느린 움직임.
    /// </summary>
    public class ObservationEyes : MonoBehaviour
    {
        public RectTransform eyeL, eyeR, pupilL, pupilR;
        public TMP_Text timer, caption;
        public Image progressFill;
        public float progressWidth = 2680f;
        public float pupilRange = 46f;     // px — subtle
        public Transform lookTarget;       // head; resolved at runtime

        float _open, _openTarget, _openSpeed = 1f, _blink = -1f, _nextBlink;
        bool _fixedStare;
        Vector2 _pupil;

        void Start()
        {
            if (lookTarget == null && XRRig.Instance) lookTarget = XRRig.Instance.head;
            SetOpen(0f, 0.01f);
            ScheduleBlink();
        }

        public void SetOpen(float target, float seconds) { _openTarget = target; _openSpeed = 1f / Mathf.Max(0.01f, seconds); }
        public void Blink() { _blink = 0f; }
        public void SetFixedStare(bool fixedStare) { _fixedStare = fixedStare; if (fixedStare) _blink = -1f; else ScheduleBlink(); }
        public void SetCaption(string s) { if (caption) caption.text = s ?? ""; }
        public void SetTime(float remaining, float goal)
        {
            if (timer) timer.text = TimerDisplay.Format(Mathf.Max(0f, remaining));
            if (progressFill) { var r = progressFill.rectTransform; r.sizeDelta = new Vector2(progressWidth * Mathf.Clamp01(1f - remaining / goal), r.sizeDelta.y); }
        }

        void Update()
        {
            _open = Mathf.MoveTowards(_open, _openTarget, _openSpeed * Time.deltaTime);
            if (!_fixedStare && _open > 0.95f && _blink < 0f && Time.time >= _nextBlink) Blink();
            float k = _open;
            if (_blink >= 0f)
            {
                _blink += Time.deltaTime / 0.24f;                // brief, eyelid-like motion; no whole-screen flash
                k *= Mathf.Clamp01(Mathf.Abs(Mathf.Cos(_blink * Mathf.PI)));
                if (_blink >= 1f) { _blink = -1f; ScheduleBlink(); }
            }
            foreach (var e in new[] { eyeL, eyeR }) if (e) e.localScale = new Vector3(1f, Mathf.Max(0.02f, k), 1f);

            if (lookTarget)
            {
                Vector3 local = transform.InverseTransformPoint(lookTarget.position) * transform.lossyScale.x;   // metres in display space
                var goal = new Vector2(Mathf.Clamp(local.x / 1.6f, -1f, 1f), Mathf.Clamp(local.y / 1.2f, -1f, 1f)) * pupilRange;
                _pupil = Vector2.Lerp(_pupil, goal, 1f - Mathf.Exp(-2.5f * Time.deltaTime));
            }
            if (pupilL) pupilL.anchoredPosition = _pupil;
            if (pupilR) pupilR.anchoredPosition = _pupil;
        }

        void ScheduleBlink() { _nextBlink = Time.time + Random.Range(3f, 7f); }
    }
}
