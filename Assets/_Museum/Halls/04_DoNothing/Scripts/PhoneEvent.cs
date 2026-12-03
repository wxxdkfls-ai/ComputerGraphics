using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// EVENT 03 받지 않아도 되는 전화 — 좌측 받침대의 전화가 울린다. 안내 방송 "전화가 도착했습니다. 응답하실 의무는 없습니다."
    /// 수화기를 잡으면 "연결되었습니다. 확인해 주셔서 감사합니다." 후 초기화.
    /// </summary>
    public class PhoneEvent : TemptationEvent
    {
        public Transform handset;
        public float liftHeight = 0.12f;
        public AudioSource ringSource;     // at the phone
        public AudioSource voiceSource;    // in the handset
        public AudioClip arriveClip;       // facility PA
        public AudioClip connectedClip;    // through the handset
        [TextArea] public string arriveText = "전화가 도착했습니다.\n응답하실 의무는 없습니다.";
        public float ringSeconds = 15f;

        Vector3 _rest;
        float _ringT;
        bool _lifted;

        protected override void Awake()
        {
            if (handset) _rest = handset.localPosition;
            if (ringSource) { ringSource.clip = DoNothingSfx.PhoneRing(); ringSource.loop = true; }
            base.Awake();
        }

        protected override void OnFire()
        {
            _ringT = 0f;
            if (ringSource) ringSource.Play();
            Game.Announce(arriveClip, arriveText);
        }

        void Update()
        {
            if (!Fired) return;
            _ringT += Time.deltaTime;
            if (ringSource && ringSource.isPlaying && _ringT > ringSeconds) ringSource.Stop();
            if (handset) handset.localPosition = Vector3.MoveTowards(handset.localPosition, _lifted ? _rest + Vector3.up * liftHeight : _rest, Time.deltaTime * 0.6f);
        }

        public override float OnInteracted(Temptation t)
        {
            _lifted = true;
            if (ringSource) ringSource.Stop();
            if (voiceSource && connectedClip) { voiceSource.clip = connectedClip; voiceSource.Play(); }
            return connectedClip ? connectedClip.length + 0.4f : 1.5f;
        }

        public override void ResetEvent()
        {
            Fired = false; _lifted = false;
            if (ringSource) ringSource.Stop();
            if (voiceSource) voiceSource.Stop();
            if (handset) handset.localPosition = _rest;
        }
    }
}
