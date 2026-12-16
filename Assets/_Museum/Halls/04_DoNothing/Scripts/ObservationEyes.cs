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
        // 자극 이벤트: 시선 돌리기 · 이상 현상 (밝기 변화 · 점멸 없음)
        Vector2 _awayDir; float _awayT = -1f, _awayHold;
        float _anomalyT = -1f, _anomalyDur, _size = 1f, _pupilScale = 1f;
        Vector2 _eyeLBase, _eyeRBase;

        /// <summary>눈동자가 dir 방향(디스플레이 기준, -1~1; x&lt;0 = 플레이어 기준 왼쪽 뒤)을 hold초 동안 바라본 뒤 다시 플레이어에게.</summary>
        public void LookAway(Vector2 dir, float hold) { _awayDir = dir; _awayHold = Mathf.Max(0.5f, hold); _awayT = 0f; }
        /// <summary>눈이 천천히 커지고 눈동자가 작아지며, 짧은 가로 어긋남(화면 왜곡)이 몇 번. 전체 화면 섬광 없음.</summary>
        public void Anomaly(float seconds) { _anomalyDur = Mathf.Max(1f, seconds); _anomalyT = 0f; }
        /// <summary>모든 자극 연출을 즉시 정리 (측정 종료 · 55초 정적).</summary>
        public void ClearStimuli() { _awayT = -1f; _anomalyT = -1f; }

        void Start()
        {
            if (lookTarget == null && XRRig.Instance) lookTarget = XRRig.Instance.head;
            if (eyeL) _eyeLBase = eyeL.anchoredPosition;
            if (eyeR) _eyeRBase = eyeR.anchoredPosition;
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
            // 이상 현상: 크기 · 눈동자 · 짧은 가로 어긋남
            float sizeGoal = 1f, pupilGoal = 1f; Vector2 glitch = Vector2.zero;
            if (_anomalyT >= 0f)
            {
                _anomalyT += Time.deltaTime;
                float u = _anomalyT / _anomalyDur;
                float env = Mathf.Clamp01(Mathf.Min(u * 4f, (1f - u) * 4f));
                sizeGoal = 1f + 0.38f * env; pupilGoal = 1f - 0.45f * env;
                float seg = Mathf.Repeat(_anomalyT, 0.9f);
                if (seg < 0.14f && env > 0.3f) glitch = new Vector2(Mathf.Sin(_anomalyT * 90f) * 26f, 0f);   // 0.14초짜리 어긋남, 밝기는 그대로
                if (u >= 1f) _anomalyT = -1f;
            }
            _size = Mathf.Lerp(_size, sizeGoal, 1f - Mathf.Exp(-4f * Time.deltaTime));
            _pupilScale = Mathf.Lerp(_pupilScale, pupilGoal, 1f - Mathf.Exp(-4f * Time.deltaTime));
            foreach (var e in new[] { eyeL, eyeR }) if (e) e.localScale = new Vector3(_size, Mathf.Max(0.02f, k) * _size, 1f);
            if (eyeL) eyeL.anchoredPosition = _eyeLBase + glitch;
            if (eyeR) eyeR.anchoredPosition = _eyeRBase - glitch * 0.6f;
            foreach (var pp in new[] { pupilL, pupilR }) if (pp) pp.localScale = Vector3.one * _pupilScale;

            if (lookTarget)
            {
                Vector3 local = transform.InverseTransformPoint(lookTarget.position) * transform.lossyScale.x;   // metres in display space
                var goal = new Vector2(Mathf.Clamp(local.x / 1.6f, -1f, 1f), Mathf.Clamp(local.y / 1.2f, -1f, 1f)) * pupilRange;
                float speed = 2.5f;
                if (_awayT >= 0f)
                {
                    _awayT += Time.deltaTime;
                    if (_awayT < _awayHold) { goal = _awayDir * pupilRange * 1.9f; speed = 5f; }   // 갑자기 옆 · 뒤를 본다
                    else if (_awayT > _awayHold + 1.5f) _awayT = -1f;
                }
                _pupil = Vector2.Lerp(_pupil, goal, 1f - Mathf.Exp(-speed * Time.deltaTime));
            }
            if (pupilL) pupilL.anchoredPosition = _pupil;
            if (pupilR) pupilR.anchoredPosition = _pupil;
        }

        void ScheduleBlink() { _nextBlink = Time.time + Random.Range(3f, 7f); }
    }
}
