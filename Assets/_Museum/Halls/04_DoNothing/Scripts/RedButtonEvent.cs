using MuseumOfLies.Common;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// EVENT 01 누르지 마시오 — 정면 받침대에서 빨간 버튼이 천천히 올라온다. 잠시 뒤 문구가 바뀐다.
    /// 누르면 실제로 내려가고 전자음 + "입력이 정상적으로 확인되었습니다." 후 초기화.
    /// EVENT 07 보상 제안 / EVENT 08 마지막 확인은 같은 버튼의 표시를 바꿔서 쓴다 (SetMode).
    /// </summary>
    public class RedButtonEvent : TemptationEvent
    {
        public enum Mode { Normal, Offer, Final }

        public Transform assembly;            // pedestal + cap + label
        public Vector3 hiddenLocal, shownLocal;
        public float riseSeconds = 2.5f;
        public Transform cap;
        public float pressDepth = 0.018f;
        public TMP_Text label;                // small electronic sign on the pedestal
        [TextArea] public string labelInitial = "누르지 마시오\n<size=60%>DO NOT PRESS</size>";
        [TextArea] public string labelChanged = "누르면 어떤 일이\n발생하는지 궁금하십니까?";
        public float changeAfter = 10f;
        public GameObject souvenir;
        public AudioSource source;

        Mode _mode;
        float _riseT = -1f, _since;
        bool _pressed, _changed;
        Vector3 _capRest;
        AudioClip _rise, _beep, _chime;

        protected override void Awake()
        {
            _rise = ProceduralSfx.Rise(riseSeconds);
            _beep = DoNothingSfx.Beep();
            _chime = DoNothingSfx.Chime();
            if (cap) _capRest = cap.localPosition;
            base.Awake();
        }

        protected override void OnFire()
        {
            assembly.gameObject.SetActive(true);
            assembly.localPosition = hiddenLocal;
            _riseT = 0f; _since = 0f;
            if (source) source.PlayOneShot(_rise);
        }

        public bool Visible => Fired && assembly.gameObject.activeSelf;

        public void SetMode(Mode m, string text)
        {
            if (!Visible || _pressed) return;
            _mode = m; _changed = true;
            if (label) label.text = text;
            if (source) source.PlayOneShot(_beep, 0.5f);
        }

        void Update()
        {
            if (!Fired) return;
            _since += Time.deltaTime;
            if (_riseT >= 0f)
            {
                _riseT += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_riseT / riseSeconds));
                assembly.localPosition = Vector3.Lerp(hiddenLocal, shownLocal, k);
                if (k >= 1f) _riseT = -1f;
            }
            if (!_changed && !_pressed && _mode == Mode.Normal && _since >= changeAfter)
            {
                _changed = true;
                if (label) label.text = labelChanged;
            }
            if (cap) cap.localPosition = Vector3.MoveTowards(cap.localPosition, _pressed ? _capRest - Vector3.up * pressDepth : _capRest, Time.deltaTime * 0.3f);
        }

        public override float OnInteracted(Temptation t)
        {
            _pressed = true;
            if (source) source.PlayOneShot(_beep);
            switch (_mode)
            {
                case Mode.Offer:
                    if (souvenir) souvenir.SetActive(true);
                    if (source) source.PlayOneShot(_chime);
                    if (label) label.text = "기념품이 지급되었습니다.\n<size=60%>SOUVENIR No.04</size>";
                    return 2.4f;
                case Mode.Final:
                    if (label) label.text = "확인되었습니다.";
                    return 1.6f;
                default:
                    if (label) label.text = "입력이 정상적으로\n확인되었습니다.";
                    return 1.6f;
            }
        }

        public override void ResetEvent()
        {
            Fired = false; _pressed = false; _changed = false; _mode = Mode.Normal; _riseT = -1f;
            if (assembly) { assembly.localPosition = hiddenLocal; assembly.gameObject.SetActive(false); }
            if (cap) cap.localPosition = _capRest;
            if (label) label.text = labelInitial;
            if (souvenir) souvenir.SetActive(false);
        }
    }
}
