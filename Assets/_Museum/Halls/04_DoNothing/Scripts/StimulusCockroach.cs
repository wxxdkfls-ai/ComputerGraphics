using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 이벤트 01 — 바퀴벌레. 모니터 아래에서 나와 바닥을 따라 플레이어 발 앞쪽까지 다가와 잠시 멈추고(더듬이), 옆 캐비닛 밑으로 사라진다.
    /// 얼굴로 뛰어들거나 몸에 닿지 않는다: 바닥 위에만 있고 발에서 approachDistance 이상 떨어진다. 다리는 삼각 보행으로 움직인다.
    /// 모델·재질은 빌더가 만든다 (런타임 기본 재질 없음).
    /// </summary>
    public class StimulusCockroach : MonoBehaviour
    {
        public Transform body;
        public Transform[] legs = new Transform[6];      // 0-2 왼쪽 앞→뒤, 3-5 오른쪽
        public Transform[] antennae = new Transform[2];
        public Transform emerge, hide;                   // 나오는 곳(모니터 아래) · 숨는 곳(캐비닛 밑)
        [Tooltip("이동 속도 (m/s)")] public float speed = 0.28f;
        [Tooltip("플레이어 발에서 이 거리보다 가까이 오지 않는다 (m)")] public float approachDistance = 0.45f;
        [Tooltip("다가온 뒤 멈춰 있는 시간 (s)")] public float pause = 1.6f;
        public AudioSource scuttle;

        enum Phase { Off, ToPlayer, Pause, ToHide }
        Phase _phase = Phase.Off;
        Vector3 _goal; float _t, _gait;
        Transform _feet;
        Quaternion[] _legRest, _antRest;
        float _bodyY;

        public bool Active => _phase != Phase.Off;

        void Awake()
        {
            if (body) _bodyY = body.localPosition.y;
            _legRest = new Quaternion[legs.Length]; for (int i = 0; i < legs.Length; i++) if (legs[i]) _legRest[i] = legs[i].localRotation;
            _antRest = new Quaternion[antennae.Length]; for (int i = 0; i < antennae.Length; i++) if (antennae[i]) _antRest[i] = antennae[i].localRotation;
            if (scuttle && !scuttle.clip) scuttle.clip = DoNothingSfx.Scuttle();
            gameObject.SetActive(false);
        }

        /// <summary>feet = 플레이어 머리(바닥에 투영해서 발 위치로 쓴다).</summary>
        public void Run(Transform feet, float moveSpeed)
        {
            _feet = feet; speed = moveSpeed > 0f ? moveSpeed : speed;
            gameObject.SetActive(true);
            transform.position = emerge.position;
            var f = Flat(feet.position);
            var dir = (f - emerge.position); dir.y = 0f;
            // 발 앞쪽 오른편에 멈춘다 (발등을 넘지 않는다)
            _goal = f - dir.normalized * approachDistance + Vector3.Cross(Vector3.up, dir.normalized) * 0.18f;
            _goal.y = emerge.position.y;
            _phase = Phase.ToPlayer; _t = 0f;
            if (scuttle) scuttle.Play();
        }

        public void Stop() { _phase = Phase.Off; if (scuttle) scuttle.Stop(); gameObject.SetActive(false); }

        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        void Update()
        {
            if (_phase == Phase.Off) return;
            float dt = Time.deltaTime;
            bool moving = _phase != Phase.Pause;
            if (_phase == Phase.Pause) { _t += dt; if (_t >= pause) { _phase = Phase.ToHide; _goal = hide.position; if (scuttle) scuttle.Play(); } }
            else
            {
                var to = _goal - transform.position; to.y = 0f;
                // 살짝 지그재그 (진짜 벌레처럼) — 진행 방향 옆으로 작은 흔들림
                var dir = to.normalized;
                var wiggle = Vector3.Cross(Vector3.up, dir) * Mathf.Sin(Time.time * 7f) * 0.25f;
                var heading = (dir + wiggle).normalized;
                if (heading.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading), 1f - Mathf.Exp(-10f * dt));
                float step = Mathf.Min(speed * dt, to.magnitude);
                transform.position += transform.forward * step;
                if (to.magnitude < 0.02f)
                {
                    if (_phase == Phase.ToPlayer) { _phase = Phase.Pause; _t = 0f; if (scuttle) scuttle.Stop(); }
                    else Stop();
                }
            }
            // 삼각 보행: 왼0·오른1·왼2 / 오른0·왼1·오른2 가 번갈아
            _gait += dt * (moving ? 22f : 0f);
            for (int i = 0; i < legs.Length; i++)
            {
                if (!legs[i]) continue;
                int side = i < 3 ? 0 : 1, idx = i % 3;
                float phase = ((idx + side) % 2 == 0) ? 0f : Mathf.PI;
                float swing = moving ? Mathf.Sin(_gait + phase) * 28f : 0f;
                legs[i].localRotation = _legRest[i] * Quaternion.Euler(0f, swing, 0f);
            }
            for (int i = 0; i < antennae.Length; i++)
                if (antennae[i]) antennae[i].localRotation = _antRest[i] * Quaternion.Euler(Mathf.Sin(Time.time * (moving ? 9f : 4f) + i) * 12f, Mathf.Sin(Time.time * 5f + i * 2f) * 10f, 0f);
            if (body) body.localPosition = new Vector3(0f, _bodyY + (moving ? Mathf.Abs(Mathf.Sin(_gait)) * 0.0015f : 0f), 0f);   // 쉬는 높이 기준 (누적 없음)
        }
    }
}
