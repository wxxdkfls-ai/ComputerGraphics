using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 이벤트 01 — 바퀴벌레. 무리(ObservationStimuli가 복제)로 모니터 아래·옆에서 한꺼번에 나와 플레이어 쪽으로 달려온다.
    /// - 바닥 무리: 발 앞 1.3–1.9 m(정면을 볼 때 아래 시야 안)에 멈춰 더듬이를 움직이다 흩어진다.
    /// - 오르는 무리: 발까지 와서 다리 → 몸통 앞·옆을 타고 올라가(얼굴까지는 오지 않는다, 최고 어깨 높이)
    ///   잠시 머물다 떨어져 흩어진다. 몸에 붙어 있는 동안 그쪽 컨트롤러에 아주 약한 톡톡 진동 + 몸 가까이서 다리 소리.
    ///   몸 모델이 없으므로 머리 위치에서 추정한 원기둥(다리 반지름 약 10–14 cm, 몸통 약 16 cm) 표면을 따라 움직인다.
    /// 모델·재질은 빌더가 만든다 (런타임 기본 재질 없음). Run()은 이전(한 마리) 방식 호환.
    /// </summary>
    public class StimulusCockroach : MonoBehaviour
    {
        public Transform body;
        public Transform[] legs = new Transform[6];      // 0-2 왼쪽 앞→뒤, 3-5 오른쪽
        public Transform[] antennae = new Transform[2];
        public Transform emerge, hide;                   // 나오는 곳(모니터 아래) · 숨는 곳(캐비닛 밑)
        [Tooltip("이동 속도 (m/s)")] public float speed = 0.28f;
        [Tooltip("플레이어 발에서 이 거리보다 가까이 오지 않는다 (바닥 무리, m)")] public float approachDistance = 0.45f;
        [Tooltip("다가온 뒤 멈춰 있는 시간 (s)")] public float pause = 1.6f;
        [Tooltip("몸을 타고 오르는 속도 (m/s)")] public float climbSpeed = 0.26f;
        [Tooltip("몸에 붙어 있는 동안 컨트롤러 진동")] public bool crawlHaptics = true;
        public AudioSource scuttle;

        enum Phase { Off, Wait, ToPlayer, Pause, ToFeet, Climb, Linger, Fall, ToHide }
        Phase _phase = Phase.Off;
        Vector3 _goal, _hidePos, _vel; float _t, _gait, _wait;
        Transform _head;
        Quaternion[] _legRest, _antRest;
        float _bodyY; bool _init, _starting, _climber;
        // 몸 위 좌표: 높이 h(바닥 기준 m) · 몸 정면 기준 각도 a(도, + = 오른쪽)
        float _h, _a, _goalH, _goalA, _linger, _hapticAt, _yaw, _seed;

        public bool Active => _phase != Phase.Off;
        public bool OnBody => _phase == Phase.Climb || _phase == Phase.Linger;
        public float BodyHeight => OnBody ? _h : 0f;

        void Init()
        {
            if (_init) return; _init = true;
            if (body) _bodyY = body.localPosition.y;
            _legRest = new Quaternion[legs.Length]; for (int i = 0; i < legs.Length; i++) if (legs[i]) _legRest[i] = legs[i].localRotation;
            _antRest = new Quaternion[antennae.Length]; for (int i = 0; i < antennae.Length; i++) if (antennae[i]) _antRest[i] = antennae[i].localRotation;
            if (scuttle && !scuttle.clip) scuttle.clip = DoNothingSfx.Scuttle();
        }

        void Awake()
        {
            Init();
            if (!_starting) gameObject.SetActive(false);   // 복제본은 Activate 중에 처음 깨어나므로 끄지 않는다
        }

        void Activate(Vector3 from)
        {
            _starting = true; gameObject.SetActive(true); _starting = false; Init();
            transform.position = from; _seed = Random.value * 100f;
        }

        /// <summary>(이전 방식) 한 마리: 모니터 아래에서 나와 발 앞 approachDistance에서 멈췄다가 숨는다.</summary>
        public void Run(Transform head, float moveSpeed)
        {
            _head = head; speed = moveSpeed > 0f ? moveSpeed : speed; _climber = false;
            Activate(emerge.position);
            _yaw = head.eulerAngles.y;
            var f = Flat(head.position);
            var dir = (f - emerge.position); dir.y = 0f;
            _goal = f - dir.normalized * approachDistance + Vector3.Cross(Vector3.up, dir.normalized) * 0.18f;
            _goal.y = emerge.position.y; _hidePos = hide.position;
            _phase = Phase.ToPlayer; _t = 0f;
            if (scuttle) scuttle.Play();
        }

        /// <summary>
        /// 무리의 한 마리. from = 나오는 곳, delay = 출발 지연(s). climb = 몸을 타고 오른다(아니면 발 앞 stopDistance 바닥에 멈춘다).
        /// angle = 몸 정면 기준 오르는 각도(도, + 오른쪽) · topHeight = 올라갈 높이(바닥 기준 m, 눈높이 −0.3 m로 제한).
        /// </summary>
        public void Swarm(Transform head, Vector3 from, Vector3 hidePos, float delay, float moveSpeed, bool climb, float angle, float topHeight, float stopDistance)
        {
            _head = head; speed = moveSpeed > 0f ? moveSpeed : speed;
            Activate(from);
            _hidePos = hidePos; _wait = delay; _yaw = head.eulerAngles.y;
            _goalA = angle; _goalH = Mathf.Min(topHeight, head.position.y - 0.3f);
            approachDistance = stopDistance; _climber = climb;
            _phase = Phase.Wait; _t = 0f;
        }

        public void Stop() { _phase = Phase.Off; if (scuttle) scuttle.Stop(); if (_init) gameObject.SetActive(false); }

        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        // ── 추정한 몸 (머리 바로 아래 원기둥)
        Quaternion BodyYaw => Quaternion.Euler(0f, _yaw, 0f);
        Vector3 BodyCenter => Flat(_head.position) - BodyYaw * Vector3.forward * 0.07f;
        static float Radius(float h) => h < 0.85f ? Mathf.Lerp(0.10f, 0.14f, h / 0.85f) : Mathf.Lerp(0.15f, 0.17f, Mathf.Clamp01((h - 0.85f) / 0.4f));
        Vector3 Radial(float a) => BodyYaw * Quaternion.Euler(0f, a, 0f) * Vector3.forward;
        Vector3 OnBodyPoint(float h, float a) => BodyCenter + Radial(a) * (Radius(h) + 0.006f) + Vector3.up * h;

        void Update()
        {
            if (_phase == Phase.Off || !_head) return;
            float dt = Time.deltaTime;
            // 몸 방향은 머리 방향을 천천히 따라간다 (고개를 잠깐 돌려도 벌레가 휙 돌지 않게)
            _yaw = Mathf.LerpAngle(_yaw, _head.eulerAngles.y, 1f - Mathf.Exp(-1.5f * dt));
            bool moving = true;
            switch (_phase)
            {
                case Phase.Wait:
                    moving = false; _wait -= dt;
                    if (_wait <= 0f) { _phase = _climber ? Phase.ToFeet : Phase.ToPlayer; GoalFromPlayer(); if (scuttle) scuttle.Play(); }
                    break;
                case Phase.ToPlayer:
                    if (FloorMove(_goal, dt)) { _phase = Phase.Pause; _t = 0f; if (scuttle) scuttle.Stop(); }
                    break;
                case Phase.Pause:
                    moving = false; _t += dt;
                    if (_t >= pause) { _phase = Phase.ToHide; if (scuttle) scuttle.Play(); }
                    break;
                case Phase.ToFeet:
                    _goal = OnBodyPoint(0f, _goalA * 0.6f); _goal.y = 0.003f;
                    if (FloorMove(_goal, dt, 0.05f)) { _phase = Phase.Climb; _h = 0.01f; _a = _goalA * 0.6f; _hapticAt = 0f; }
                    break;
                case Phase.Climb:
                {
                    float wob = Mathf.Sin(Time.time * 3.1f + _seed) * 14f;
                    float prevH = _h, prevA = _a;
                    _h = Mathf.MoveTowards(_h, _goalH, climbSpeed * (0.8f + 0.4f * Mathf.PerlinNoise(_seed, Time.time * 2f)) * dt);
                    _a = Mathf.MoveTowards(_a, _goalA + wob, 40f * dt);
                    PlaceOnBody(prevH, prevA, dt);
                    Tickle(dt, 0.07f, 0.16f);
                    if (Mathf.Abs(_h - _goalH) < 0.01f) { _phase = Phase.Linger; _linger = Random.Range(1.8f, 3.2f); }
                    break;
                }
                case Phase.Linger:
                {
                    // 제자리에서 조금씩 더듬으며 움직인다
                    float prevH = _h, prevA = _a;
                    _a = Mathf.MoveTowards(_a, _goalA + Mathf.Sin(Time.time * 1.7f + _seed) * 18f, 40f * dt);
                    _h = Mathf.MoveTowards(_h, _goalH + Mathf.Sin(Time.time * 1.1f + _seed * 2f) * 0.04f, 0.1f * dt);
                    PlaceOnBody(prevH, prevA, dt);
                    moving = Mathf.Abs(_a - prevA) > 0.05f || Mathf.Abs(_h - prevH) > 0.0002f;
                    Tickle(dt, 0.12f, 0.3f);
                    _linger -= dt;
                    if (_linger <= 0f) { _phase = Phase.Fall; _vel = Radial(_a) * 0.6f + Vector3.up * 0.4f; }
                    break;
                }
                case Phase.Fall:
                    _vel += Physics.gravity * dt;
                    transform.position += _vel * dt;
                    transform.Rotate(new Vector3(540f, 0f, 300f) * dt, Space.Self);
                    if (transform.position.y <= 0.003f)
                    {
                        var p = transform.position; p.y = 0.003f; transform.position = p;
                        var away = Flat(p - BodyCenter).normalized;
                        transform.rotation = Quaternion.LookRotation(away.sqrMagnitude > 0.01f ? away : Vector3.forward, Vector3.up);
                        _phase = Phase.ToHide;
                    }
                    break;
                case Phase.ToHide:
                    if (FloorMove(_hidePos, dt)) { Stop(); return; }
                    break;
            }
            Animate(moving, dt);
        }

        void GoalFromPlayer()
        {
            var f = Flat(_head.position);
            var dir = f - Flat(transform.position);
            var side = Vector3.Cross(Vector3.up, dir.normalized);
            _goal = f - dir.normalized * approachDistance + side * Random.Range(-0.35f, 0.35f);
            _goal.y = 0.003f;
        }

        /// <summary>바닥 위 이동 (살짝 지그재그). 도착하면 true.</summary>
        bool FloorMove(Vector3 goal, float dt, float arrive = 0.02f)
        {
            var to = goal - transform.position; to.y = 0f;
            var dir = to.normalized;
            var wiggle = Vector3.Cross(Vector3.up, dir) * Mathf.Sin(Time.time * 7f + _seed) * 0.25f;
            var heading = (dir + wiggle).normalized;
            if (heading.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(heading, Vector3.up), 1f - Mathf.Exp(-10f * dt));
            float step = Mathf.Min(speed * dt, to.magnitude);
            var fwd = transform.forward; fwd.y = 0f;
            transform.position += (fwd.sqrMagnitude > 1e-4f ? fwd.normalized : dir) * step;
            var p = transform.position; p.y = Mathf.MoveTowards(p.y, 0.003f, dt); transform.position = p;
            return to.magnitude < arrive;
        }

        /// <summary>몸 표면에 붙여 놓는다: 배는 몸 쪽, 머리는 움직이는 방향(주로 위).</summary>
        void PlaceOnBody(float prevH, float prevA, float dt)
        {
            var p = OnBodyPoint(_h, _a);
            var move = p - OnBodyPoint(prevH, prevA);
            var outward = Radial(_a);
            var fwd = Vector3.ProjectOnPlane(move.sqrMagnitude > 1e-8f ? move : Vector3.up, outward);
            if (fwd.sqrMagnitude < 1e-6f) fwd = Vector3.up;
            transform.position = p;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fwd.normalized, outward), 1f - Mathf.Exp(-12f * dt));
        }

        /// <summary>몸에 붙어 있는 동안: 그쪽 컨트롤러에 아주 약한 톡톡 진동 (불규칙 간격).</summary>
        void Tickle(float dt, float minGap, float maxGap)
        {
            if (!crawlHaptics) return;
            _hapticAt -= dt;
            if (_hapticAt > 0f) return;
            _hapticAt = Random.Range(minGap, maxGap);
            var rig = XRRig.Instance;
            if (!rig) return;
            var hand = Mathf.DeltaAngle(0f, _a) >= 0f ? rig.rightHand : rig.leftHand;
            if (hand) rig.Haptic(hand, Random.Range(0.05f, 0.14f), 0.015f);
        }

        void Animate(bool moving, float dt)
        {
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
                if (antennae[i]) antennae[i].localRotation = _antRest[i] * Quaternion.Euler(Mathf.Sin(Time.time * (moving ? 9f : 4f) + i + _seed) * 12f, Mathf.Sin(Time.time * 5f + i * 2f + _seed) * 10f, 0f);
            if (body) body.localPosition = new Vector3(0f, _bodyY + (moving ? Mathf.Abs(Mathf.Sin(_gait)) * 0.0015f : 0f), 0f);   // 쉬는 높이 기준 (누적 없음)
        }
    }
}
