using TMPro;
using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// EVENT 06 열리는 서랍 — 측면 서랍이 스스로 조금 열린다. "확인되지 않은 기록이 있습니다."
    /// 손으로 열면 끝까지 열리고 안의 메시지 카드가 보인 뒤 초기화.
    /// </summary>
    public class DrawerEvent : TemptationEvent
    {
        public Transform drawer;
        public Vector3 closedLocal, peekLocal, openLocal;
        public TMP_Text sign;
        [TextArea] public string signText = "확인되지 않은 기록이 있습니다.";
        public AudioSource source;

        Vector3 _target;
        AudioClip _slide;

        protected override void Awake()
        {
            _slide = DoNothingSfx.Slide(0.6f);
            base.Awake();
        }

        protected override void OnFire()
        {
            _target = peekLocal;
            if (sign) sign.text = signText;
            if (source) source.PlayOneShot(_slide);
        }

        void Update()
        {
            if (drawer) drawer.localPosition = Vector3.MoveTowards(drawer.localPosition, _target, Time.deltaTime * 0.35f);
        }

        public override float OnInteracted(Temptation t)
        {
            _target = openLocal;
            if (source) source.PlayOneShot(_slide);
            return 2.2f;
        }

        public override void ResetEvent()
        {
            Fired = false;
            _target = closedLocal;
            if (drawer) drawer.localPosition = closedLocal;
            if (sign) sign.text = "";
        }
    }
}
