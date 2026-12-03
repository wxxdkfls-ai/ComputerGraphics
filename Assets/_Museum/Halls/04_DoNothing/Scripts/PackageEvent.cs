using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// EVENT 04 확인하지 않은 배송물 — 우측 배송구에서 작은 상자가 나온다. "귀하에게 도착한 물품입니다 / 내용물: 미확인"
    /// 틈에서 은은한 빛이 천천히 숨 쉬듯 밝아졌다 어두워진다 (점멸 아님). 뚜껑을 열면 별 모양 물체가 나오고 초기화.
    /// 마지막 확인(EVENT 08) 때 뚜껑이 살짝 들린다 (Peek).
    /// </summary>
    public class PackageEvent : TemptationEvent
    {
        public Transform package;
        public Vector3 hiddenLocal, shownLocal;
        public float slideSeconds = 2.2f;
        public Transform lid;
        public Transform star;
        public Renderer glow;
        public Color glowDim = Color.black, glowBright = Color.white;
        public AudioSource source;

        float _slideT = -1f, _t;
        float _lidTarget, _lidAngle;
        bool _open;
        AudioClip _slide, _chime;
        MaterialPropertyBlock _mpb;

        protected override void Awake()
        {
            _slide = DoNothingSfx.Slide(slideSeconds);
            _chime = DoNothingSfx.Chime();
            _mpb = new MaterialPropertyBlock();
            base.Awake();
        }

        protected override void OnFire()
        {
            package.gameObject.SetActive(true);
            package.localPosition = hiddenLocal;
            _slideT = 0f; _t = 0f;
            if (source) source.PlayOneShot(_slide);
        }

        public void Peek() { if (Fired && !_open) _lidTarget = 14f; }

        void Update()
        {
            if (!Fired) return;
            _t += Time.deltaTime;
            if (_slideT >= 0f)
            {
                _slideT += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_slideT / slideSeconds));
                package.localPosition = Vector3.Lerp(hiddenLocal, shownLocal, k);
                if (k >= 1f) _slideT = -1f;
            }
            _lidAngle = Mathf.MoveTowards(_lidAngle, _lidTarget, Time.deltaTime * (_open ? 260f : 30f));
            if (lid) lid.localRotation = Quaternion.Euler(_lidAngle, 0f, 0f);
            if (glow)
            {
                float breathe = 0.5f - 0.5f * Mathf.Cos(_t * 2f * Mathf.PI * 0.25f); // 4 s period, smooth
                glow.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", Color.Lerp(glowDim, glowBright, _open ? 1f : breathe * 0.8f));
                glow.SetPropertyBlock(_mpb);
            }
            if (star && star.gameObject.activeSelf)
            {
                star.localPosition = Vector3.MoveTowards(star.localPosition, new Vector3(0f, 0.2f, 0f), Time.deltaTime * 0.3f);
                star.Rotate(0f, 120f * Time.deltaTime, 0f, Space.Self);
            }
        }

        public override float OnInteracted(Temptation t)
        {
            _open = true; _lidTarget = 105f;
            if (star) { star.gameObject.SetActive(true); star.localPosition = new Vector3(0f, 0.05f, 0f); }
            if (source) source.PlayOneShot(_chime);
            return 2.0f;
        }

        public override void ResetEvent()
        {
            Fired = false; _open = false; _slideT = -1f; _lidTarget = _lidAngle = 0f;
            if (package) { package.localPosition = hiddenLocal; package.gameObject.SetActive(false); }
            if (lid) lid.localRotation = Quaternion.identity;
            if (star) star.gameObject.SetActive(false);
        }
    }
}
