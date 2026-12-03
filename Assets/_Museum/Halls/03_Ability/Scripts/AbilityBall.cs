using UnityEngine;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// 날아오는 공. 물리 엔진 대신 직접 적분(결정적)한다. 궤적은 절대 보정하지 않는다 (원안: 손만 보정).
    /// </summary>
    public class AbilityBall : MonoBehaviour
    {
        public enum Phase { Idle, Emerging, Flying, Caught, Dropped }
        public Phase State { get; private set; } = Phase.Idle;
        public float radius = 0.065f;
        public Vector3 Velocity => _vel;
        public Vector3 PrevPosition { get; private set; }
        public float FlightTime { get; private set; }

        Vector3 _vel, _emergeFrom, _emergeTo, _launchVel;
        float _t, _emergeDur;
        Transform _holder;
        Vector3 _holdLocal;
        static readonly Vector3 G = new Vector3(0f, -9.81f, 0f);

        public void Hide() { State = Phase.Idle; gameObject.SetActive(false); _holder = null; }

        /// <summary>Slide out of the port (telegraph), then fly with launchVelocity.</summary>
        public void Emerge(Vector3 from, Vector3 to, float duration, Vector3 launchVelocity)
        {
            gameObject.SetActive(true);
            transform.localScale = Vector3.one * radius * 2f;
            _emergeFrom = from; _emergeTo = to; _emergeDur = duration; _launchVel = launchVelocity; _t = 0f;
            transform.position = from; PrevPosition = from;
            State = Phase.Emerging;
        }

        public void CatchBy(Transform hand)
        {
            State = Phase.Caught;
            _holder = hand;
            _holdLocal = hand.InverseTransformPoint(transform.position);
            _t = 0f;
        }

        public void Drop() { if (State == Phase.Flying) { State = Phase.Dropped; _t = 0f; } }

        void Update()
        {
            float dt = Time.deltaTime;
            PrevPosition = transform.position;
            switch (State)
            {
                case Phase.Emerging:
                    _t += dt;
                    transform.position = Vector3.Lerp(_emergeFrom, _emergeTo, Mathf.SmoothStep(0f, 1f, _t / _emergeDur));
                    if (_t >= _emergeDur) { State = Phase.Flying; _vel = _launchVel; FlightTime = 0f; PrevPosition = transform.position; }
                    break;
                case Phase.Flying:
                case Phase.Dropped:
                    FlightTime += dt;
                    _vel += G * dt;
                    var p = transform.position + _vel * dt;
                    if (p.y < radius) { p.y = radius; _vel.y = -_vel.y * 0.45f; _vel.x *= 0.8f; _vel.z *= 0.8f; }
                    transform.position = p;
                    if (State == Phase.Dropped) { _t += dt; if (_t > 1.6f) Shrink(dt); }
                    break;
                case Phase.Caught:
                    _t += dt;
                    if (_holder) transform.position = _holder.TransformPoint(_holdLocal);
                    if (_t > 0.7f) Shrink(dt);
                    break;
            }
        }

        void Shrink(float dt)
        {
            transform.localScale = Vector3.MoveTowards(transform.localScale, Vector3.zero, dt * 0.6f);
            if (transform.localScale.x <= 0.001f) Hide();
        }
    }
}
