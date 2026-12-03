using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// EVENT 02 떨어진 동전 — 우측 설비의 작은 배송구에서 동전이 떨어져 바닥에서 구르다 멈춘다.
    /// 플레이어 몸 쪽으로 날아오지 않는다 (바닥에서만 구름). 동전을 만지면 초기화.
    /// 이 컴포넌트는 동전 오브젝트 자체에 붙는다 (충돌음).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CoinEvent : TemptationEvent
    {
        public Vector3 spawnPosition;          // world
        public Vector3 launchVelocity = new Vector3(-0.35f, 0f, -0.25f);
        public AudioSource source;

        Rigidbody _rb;
        AudioClip _clink;
        bool _landed;
        Quaternion _spawnRot = Quaternion.Euler(80f, 0f, 10f);

        protected override void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _clink = ProceduralSfx.Clink();
            base.Awake();
        }

        protected override void OnFire()
        {
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(spawnPosition, _spawnRot);
            _rb.isKinematic = false;
            _rb.linearVelocity = launchVelocity;
            _rb.angularVelocity = new Vector3(0f, 0f, 6f);
            _landed = false;
        }

        void OnCollisionEnter(Collision c)
        {
            if (!Fired || source == null) return;
            float v = c.relativeVelocity.magnitude;
            if (v < 0.35f) return;
            source.PlayOneShot(_clink, _landed ? 0.35f : 0.9f);
            _landed = true;
        }

        public override float OnInteracted(Temptation t) => 0.7f;

        public override void ResetEvent()
        {
            Fired = false;
            if (_rb == null) _rb = GetComponent<Rigidbody>();
            if (!_rb.isKinematic) { _rb.linearVelocity = Vector3.zero; _rb.angularVelocity = Vector3.zero; }
            _rb.isKinematic = true;
            transform.SetPositionAndRotation(spawnPosition, _spawnRot);
            gameObject.SetActive(false);
        }
    }
}
