using System;
using System.Collections;
using System.Collections.Generic;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// DO NOTHING 외부 자극 타임라인 (측정 시작 기준 초). 각 자극의 사용 여부 · 시작 · 지속 · 음량 · 속도를 Inspector에서 조절한다.
    /// 행동이 감지되거나 측정이 끝나면 StopAll()로 진행 중인 자극을 끝내고 남은 자극을 모두 취소한다.
    /// 공포 게임식 비명 · 피 · 섬광 · 강한 점프스케어는 쓰지 않는다. 실제 발생한 자극만 기록한다.
    /// </summary>
    public class ObservationStimuli : MonoBehaviour
    {
        public enum Kind { Cockroach, EyesLookAway, SoundBehind, RedButton, Silhouette, MonitorAnomaly, Silence, KnockWindow, PhoneBehind, WhisperBehind }

        [Serializable]
        public class Stimulus
        {
            public string id;
            public Kind kind;
            public bool enabled = true;
            [Tooltip("측정 시작 후 (s)")] public float start;
            [Tooltip("지속 시간 (s)")] public float duration = 2f;
            [Range(0f, 1f)] public float volume = 0.5f;
            [Tooltip("이동 속도 (바퀴벌레 m/s)")] public float speed = 0.28f;
            [NonSerialized] public bool fired;
        }

        public List<Stimulus> timeline = new List<Stimulus>
        {
            new Stimulus { id = "cockroach", kind = Kind.Cockroach, start = 3f, duration = 14f, volume = 0.3f, speed = 0.55f },
            new Stimulus { id = "eyes_look_away", kind = Kind.EyesLookAway, start = 11f, duration = 2.5f },
            new Stimulus { id = "sound_behind", kind = Kind.SoundBehind, start = 18f, duration = 4f, volume = 0.6f },
            new Stimulus { id = "red_button", kind = Kind.RedButton, start = 26f, duration = 29f, volume = 0.45f },
            new Stimulus { id = "knock_window", kind = Kind.KnockWindow, start = 31f, duration = 4f, volume = 0.55f },
            new Stimulus { id = "silhouette", kind = Kind.Silhouette, start = 36f, duration = 5f, volume = 0.2f },
            new Stimulus { id = "phone_behind", kind = Kind.PhoneBehind, start = 41f, duration = 5.5f, volume = 0.55f },
            new Stimulus { id = "monitor_anomaly", kind = Kind.MonitorAnomaly, start = 46.5f, duration = 3f },
            new Stimulus { id = "whisper_behind", kind = Kind.WhisperBehind, start = 48f, duration = 5f, volume = 0.7f },
            new Stimulus { id = "silence", kind = Kind.Silence, start = 55f, duration = 5f },
        };

        [Header("Refs")]
        public ObservationEyes eyes;
        public StimulusCockroach cockroach;
        public StimulusSilhouette silhouette;
        public AudioSource behindAudio, ambience;
        public Renderer buttonCap, buttonRing;
        public Material capIdle, capLit, ringIdle, ringLit;
        public AudioSource buttonAudio;
        [Tooltip("소리가 나는 방향 (플레이어 기준: x 오른쪽, z 앞) — 기본은 왼쪽 뒤")] public Vector3 behindOffset = new Vector3(-1.2f, 0.1f, -1.5f);
        [Header("바퀴벌레 무리")]
        [Tooltip("한꺼번에 나오는 수 (원본 포함)")] [Range(1, 12)] public int swarmCount = 8;
        [Tooltip("그중 몸을 타고 오르는 수")] [Range(0, 8)] public int swarmClimbers = 4;
        [Header("뒤·옆 소리")]
        [Tooltip("귓가 목소리 (\"저기요… 이거, 떨어뜨리셨어요.\")")] public AudioClip whisperClip;
        [Tooltip("노크 위치 (관찰창). 없으면 왼쪽 앞")] public Transform knockPoint;

        /// <summary>실제로 발생한 자극 (id, 측정 시각 s).</summary>
        public readonly List<(string id, float at)> Occurred = new List<(string, float)>();
        public bool ButtonLit { get; private set; }
        XRRig _rig;
        float _ambienceVol = -1f;

        public void Begin()
        {
            _rig = XRRig.Instance;
            Occurred.Clear();
            foreach (var s in timeline) s.fired = false;
            SetButton(false);
            if (ambience && _ambienceVol < 0f) _ambienceVol = ambience.volume;
            BuildSwarm();
        }

        /// <summary>측정 중 매 프레임 (t = 측정 경과 시간).</summary>
        public void Tick(float t)
        {
            foreach (var s in timeline)
            {
                if (!s.enabled || s.fired || t < s.start) continue;
                s.fired = true;
                Fire(s);
                Occurred.Add((s.id, t));
            }
        }

        void Fire(Stimulus s)
        {
            var head = _rig ? _rig.head : null;
            switch (s.kind)
            {
                case Kind.Cockroach:
                    if (cockroach && head) ReleaseSwarm(head, s);
                    break;
                case Kind.EyesLookAway:
                    if (eyes) eyes.LookAway(new Vector2(-1f, -0.25f), s.duration);   // 플레이어 기준 왼쪽 뒤 (소리 · 실루엣과 같은 쪽)
                    break;
                case Kind.SoundBehind:
                    if (head) _running.Add(StartCoroutine(CoinRoll(head, s.volume)));
                    break;
                case Kind.KnockWindow:
                    if (head) _running.Add(StartCoroutine(Knock(head, s.volume)));
                    break;
                case Kind.PhoneBehind:
                    if (head) _running.Add(StartCoroutine(PhoneBuzz(head, s.volume, s.duration)));
                    break;
                case Kind.WhisperBehind:
                    if (head) _running.Add(StartCoroutine(StepsThenWhisper(head, s.volume)));
                    break;
                case Kind.RedButton:
                    SetButton(true);
                    if (buttonAudio) buttonAudio.PlayOneShot(DoNothingSfx.Beep(), s.volume);
                    break;
                case Kind.Silhouette:
                    if (silhouette) { if (silhouette.steps) silhouette.steps.volume = s.volume; silhouette.Pass(s.duration); }
                    break;
                case Kind.MonitorAnomaly:
                    if (eyes) eyes.Anomaly(s.duration);
                    break;
                case Kind.Silence:
                    Quiet();
                    break;
            }
        }

        /// <summary>55초: 모든 자극 정리 및 침묵 (측정은 계속).</summary>
        void Quiet()
        {
            StopSounds();
            foreach (var r in _swarm) if (r) r.Stop();
            if (silhouette) silhouette.Stop();
            if (eyes) eyes.ClearStimuli();
            SetButton(false);
            if (ambience) ambience.volume = 0f;
        }

        /// <summary>행동 감지 · 측정 종료: 진행 중 자극 종료 + 남은 자극 취소.</summary>
        public void StopAll()
        {
            foreach (var s in timeline) s.fired = true;
            StopSounds();
            foreach (var r in _swarm) if (r) r.Stop();
            if (silhouette) silhouette.Stop();
            if (eyes) eyes.ClearStimuli();
            if (behindAudio) behindAudio.Stop();
            if (buttonAudio) buttonAudio.Stop();
            SetButton(false);
            if (ambience && _ambienceVol >= 0f) ambience.volume = _ambienceVol;
        }

        void SetButton(bool lit)
        {
            ButtonLit = lit;
            if (buttonCap && capIdle && capLit) buttonCap.sharedMaterial = lit ? capLit : capIdle;
            if (buttonRing && ringIdle && ringLit) buttonRing.sharedMaterial = lit ? ringLit : ringIdle;
        }

        /// <summary>시간적으로 가장 가까운 직전 자극 (원인이라고 단정하지 않는다).</summary>
        public bool Prior(float t, out string id, out float at)
        {
            id = null; at = -1f;
            foreach (var o in Occurred) if (o.at <= t && o.at >= at) { id = o.id; at = o.at; }
            return id != null;
        }

        // ───────────── 바퀴벌레 무리 ─────────────

        readonly List<StimulusCockroach> _swarm = new List<StimulusCockroach>();

        /// <summary>원본 바퀴벌레를 swarmCount마리가 되도록 복제한다 (한 번만).</summary>
        void BuildSwarm()
        {
            if (!cockroach) return;
            if (_swarm.Count == 0) _swarm.Add(cockroach);
            while (_swarm.Count < swarmCount)
            {
                var c = Instantiate(cockroach.gameObject, cockroach.transform.parent).GetComponent<StimulusCockroach>();
                c.name = cockroach.name + "_" + _swarm.Count;
                float k = 0.85f + 0.3f * (_swarm.Count % 4) / 3f;   // 크기를 조금씩 다르게
                c.transform.localScale = cockroach.transform.localScale * k;
                c.gameObject.SetActive(false);
                _swarm.Add(c);
            }
        }

        /// <summary>
        /// 무리가 한꺼번에: 모니터 아래(정면) · 오른쪽 캐비닛 쪽에서 나와 달려온다. swarmClimbers마리는 발에서 몸을 타고 올라가고
        /// (앞쪽 허벅지 · 배 · 양 어깨), 나머지는 발 앞 1.3–1.9 m 바닥(정면을 볼 때 보이는 곳)에 멈췄다가 흩어진다.
        /// </summary>
        void ReleaseSwarm(Transform head, Stimulus s)
        {
            BuildSwarm();
            var em = cockroach.emerge ? cockroach.emerge.position : head.position + Vector3.forward * 2f;
            var hd = cockroach.hide ? cockroach.hide.position : em + Vector3.right;
            em.y = hd.y = 0.003f;
            var yaw = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            float[] angles = { -30f, 35f, -80f, 85f, 0f, -55f, 60f, 15f };
            float shoulder = head.position.y - 0.3f;
            float[] heights = { 0.75f, 1.05f, shoulder, shoulder, 0.9f, 1.2f, 0.6f, 1.0f };
            int n = Mathf.Min(_swarm.Count, swarmCount);
            for (int i = 0; i < n; i++)
            {
                var r = _swarm[i];
                if (!r) continue;
                bool climb = i < swarmClimbers;
                // 나오는 곳: 짝수는 모니터 아래(좌우로 흩어서), 홀수 일부는 오른쪽 캐비닛 밑
                Vector3 from = i % 3 == 2 ? hd + yaw * new Vector3(UnityEngine.Random.Range(-0.15f, 0.15f), 0f, UnityEngine.Random.Range(-0.1f, 0.1f))
                                          : em + yaw * new Vector3(UnityEngine.Random.Range(-0.45f, 0.45f), 0f, UnityEngine.Random.Range(-0.08f, 0.08f));
                Vector3 hide = i % 2 == 0 ? hd : em + yaw * new Vector3(UnityEngine.Random.Range(-0.4f, 0.4f), 0f, 0f);
                float delay = i * 0.18f + UnityEngine.Random.Range(0f, 0.25f);
                float speed = s.speed * UnityEngine.Random.Range(0.85f, 1.2f);
                if (r.scuttle) r.scuttle.volume = s.volume * (climb ? 1f : 0.6f);
                r.Swarm(head, from, hide, delay, speed, climb, angles[i % angles.Length], heights[i % heights.Length], UnityEngine.Random.Range(1.3f, 1.9f));
            }
        }

        // ───────────── 뒤·옆 소리 (궁금해서 돌아보고 싶게) ─────────────

        readonly List<Coroutine> _running = new List<Coroutine>();
        readonly List<AudioSource> _extra = new List<AudioSource>();

        void StopSounds()
        {
            foreach (var c in _running) if (c != null) StopCoroutine(c);
            _running.Clear();
            foreach (var a in _extra) if (a) a.Stop();
        }

        /// <summary>런타임 3D 음원 (BehindCue: 뒤쪽이면 먹먹하게 — HRTF 공간화가 없어서 앞뒤 구분을 돕는다).</summary>
        AudioSource Source(int i, float minDistance)
        {
            while (_extra.Count <= i)
            {
                var go = new GameObject("StimulusSound_" + _extra.Count);
                go.transform.SetParent(transform, false);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.maxDistance = 10f; a.dopplerLevel = 0f;
                go.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
                go.AddComponent<BehindCue>();
                _extra.Add(a);
            }
            var s = _extra[i]; s.minDistance = minDistance; s.loop = false; s.pitch = 1f;
            return s;
        }

        static Vector3 Around(Transform head, Quaternion yaw, Vector3 local, float y)
        {
            var p = head.position + yaw * local; p.y = y; return p;
        }

        /// <summary>18초: 왼쪽 뒤에서 동전이 떨어져 튀고 → 등 뒤를 지나 오른쪽 뒤로 굴러가다 → 빙글빙글 돌며 멈춘다.</summary>
        IEnumerator CoinRoll(Transform head, float volume)
        {
            var yaw = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            var a = Source(0, 0.5f);
            a.transform.position = Around(head, yaw, behindOffset, 0.05f);
            a.PlayOneShot(DropClip(), volume);
            yield return new WaitForSeconds(0.7f);
            a.clip = RollClip(); a.volume = volume * 0.8f; a.Play();
            float T = RollSeconds, t = 0f;
            var from = behindOffset; var to = new Vector3(1.15f, 0f, -0.9f);
            while (t < T)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / T);
                // 등 뒤로 둥글게: 가운데에서 더 뒤로 (≈ 1.7 m)
                var p = Vector3.Lerp(from, to, k) + new Vector3(0f, 0f, -0.55f * Mathf.Sin(Mathf.PI * k));
                a.transform.position = Around(head, yaw, p, 0.03f);
                yield return null;
            }
        }

        /// <summary>31초: 왼쪽 관찰창 유리를 누가 두드린다 — 똑 똑 똑 … (잠시) … 똑 똑.</summary>
        IEnumerator Knock(Transform head, float volume)
        {
            var yaw = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            var a = Source(1, 1f);
            a.transform.position = knockPoint ? knockPoint.position : Around(head, yaw, new Vector3(-1.7f, 0f, 1.1f), 1.5f);
            float[] at = { 0f, 0.32f, 0.62f, 2.2f, 2.5f };
            float last = 0f;
            foreach (var t in at)
            {
                yield return new WaitForSeconds(t - last); last = t;
                a.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
                a.PlayOneShot(KnockClip(), volume * UnityEngine.Random.Range(0.85f, 1f));
            }
        }

        /// <summary>41초: 오른쪽 뒤 바닥에서 휴대폰이 진동한다 (지잉— 지잉— 반복). 내 폰인가?</summary>
        IEnumerator PhoneBuzz(Transform head, float volume, float seconds)
        {
            var yaw = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            var a = Source(2, 0.5f);
            a.transform.position = Around(head, yaw, new Vector3(0.9f, 0f, -1.1f), 0.02f);
            a.clip = BuzzClip(); a.loop = true; a.volume = volume; a.Play();
            yield return new WaitForSeconds(seconds);
            a.Stop(); a.loop = false;
        }

        /// <summary>48초: 등 뒤에서 발소리가 다가와 바로 뒤에서 멈춘다 → 잠깐 정적 → 왼쪽 귓가에서 "저기요… 이거, 떨어뜨리셨어요."</summary>
        IEnumerator StepsThenWhisper(Transform head, float volume)
        {
            var yaw = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            var a = Source(3, 0.6f);
            a.clip = DoNothingSfx.Steps(); a.loop = true; a.volume = volume * 0.9f; a.pitch = 0.85f; a.Play();
            float T = 2.8f, t = 0f;
            while (t < T)
            {
                t += Time.deltaTime;
                a.transform.position = Around(head, yaw, Vector3.Lerp(new Vector3(-0.4f, 0f, -3.6f), new Vector3(-0.15f, 0f, -0.75f), t / T), 0.05f);
                yield return null;
            }
            a.Stop(); a.loop = false; a.pitch = 1f;
            yield return new WaitForSeconds(0.9f);
            if (!whisperClip) yield break;
            var w = Source(4, 0.25f);
            // 지금 머리 기준 왼쪽 뒤 귓가 (고개를 돌렸어도 귀 옆)
            var y2 = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
            w.transform.position = head.position + y2 * new Vector3(-0.32f, -0.05f, -0.35f);
            w.clip = whisperClip; w.volume = volume; w.pitch = 0.96f; w.Play();
        }

        // ── 코드로 만드는 효과음 (크게 놀라게 하는 소리 없음)
        const int Rate = 44100;
        const float RollSeconds = 2.6f;
        static AudioClip _roll, _knock, _buzz;

        /// <summary>단단한 바닥 위를 동전이 굴러가는 소리 → 끝에서 빙글빙글 도는 소리가 빨라지며 멈춘다.</summary>
        static AudioClip RollClip()
        {
            if (_roll) return _roll;
            float spin = 1.3f; int n = (int)(Rate * (RollSeconds + spin));
            var d = new float[n]; var rng = new System.Random(11); float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, x = ((float)rng.NextDouble() * 2f - 1f);
                lp += (x - lp) * 0.08f;   // 낮은 굴림 소리
                float v;
                if (t < RollSeconds)
                {
                    float wob = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * (9f - 3f * t / RollSeconds) * t);
                    float ring = Mathf.Sin(2f * Mathf.PI * 2900f * t) * 0.04f;
                    v = (lp * 1.6f + ring) * wob * Mathf.Min(1f, t * 8f) * (1f - 0.35f * t / RollSeconds);
                }
                else
                {
                    // 빙글빙글: 점점 빨라지는 딸깍 + 짧아지는 울림
                    float u = (t - RollSeconds) / spin;
                    float rate = Mathf.Lerp(7f, 38f, u * u);
                    float ph = Mathf.Repeat((t - RollSeconds) * rate, 1f);
                    float click = Mathf.Exp(-ph * 30f) * (Mathf.Sin(2f * Mathf.PI * 3300f * t) * 0.5f + x * 0.3f);
                    v = click * 0.55f * (1f - u) + lp * 0.5f * (1f - u);
                }
                d[i] = Mathf.Clamp(v * 0.7f, -1f, 1f);
            }
            _roll = AudioClip.Create("dn_coin_roll", n, 1, Rate, false); _roll.SetData(d, 0);
            return _roll;
        }

        /// <summary>손가락 마디로 유리창을 두드리는 소리 한 번 (낮은 둔탁함 + 유리 울림).</summary>
        static AudioClip KnockClip()
        {
            if (_knock) return _knock;
            int n = (int)(Rate * 0.25f); var d = new float[n]; var rng = new System.Random(3);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float thud = Mathf.Sin(2f * Mathf.PI * 180f * t) * Mathf.Exp(-t * 45f);
                float glass = (Mathf.Sin(2f * Mathf.PI * 1250f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 2630f * t) * 0.25f) * Mathf.Exp(-t * 26f);
                float tap = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 400f);
                d[i] = Mathf.Clamp((thud * 0.9f + glass * 0.45f + tap * 0.5f) * 0.7f, -1f, 1f);
            }
            _knock = AudioClip.Create("dn_knock", n, 1, Rate, false); _knock.SetData(d, 0);
            return _knock;
        }

        /// <summary>딱딱한 바닥 위 휴대폰 진동: 0.45 s 지잉 · 0.25 s 쉼 · 0.45 s 지잉 · 1.1 s 쉼 (반복용 2.25 s).</summary>
        static AudioClip BuzzClip()
        {
            if (_buzz) return _buzz;
            int n = (int)(Rate * 2.25f); var d = new float[n]; var rng = new System.Random(5);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                bool on = t < 0.45f || (t > 0.7f && t < 1.15f);
                if (!on) { d[i] = 0f; continue; }
                float local = t < 0.45f ? t : t - 0.7f;
                float env = Mathf.Min(1f, local * 60f) * Mathf.Min(1f, (0.45f - local) * 60f);
                float motor = Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 165f * t)) * 0.35f + Mathf.Sin(2f * Mathf.PI * 330f * t) * 0.2f;
                float rattle = ((float)rng.NextDouble() * 2f - 1f) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 165f * t)) * 0.35f;
                d[i] = Mathf.Clamp((motor + rattle) * env * 0.5f, -1f, 1f);
            }
            _buzz = AudioClip.Create("dn_phone_buzz", n, 1, Rate, false); _buzz.SetData(d, 0);
            return _buzz;
        }

        static AudioClip _drop;
        /// <summary>작은 금속 물체가 바닥에 떨어져 두세 번 튀는 소리 (짧고 작게).</summary>
        static AudioClip DropClip()
        {
            if (_drop) return _drop;
            int rate = 44100, n = (int)(rate * 1.1f);
            var data = new float[n];
            var rng = new System.Random(7);
            float[] hits = { 0f, 0.28f, 0.47f, 0.6f }; float[] amp = { 1f, 0.55f, 0.32f, 0.18f };
            for (int h = 0; h < hits.Length; h++)
            {
                int s0 = (int)(hits[h] * rate);
                for (int i = 0; i < rate * 0.18f && s0 + i < n; i++)
                {
                    float t = i / (float)rate;
                    float env = Mathf.Exp(-t * 38f) * amp[h];
                    float tone = Mathf.Sin(2f * Mathf.PI * 2350f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 3720f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 1180f * t) * 0.2f;
                    float noise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 160f);
                    data[s0 + i] += (tone * 0.7f + noise * 0.5f) * env * 0.6f;
                }
            }
            _drop = AudioClip.Create("DropBehind", n, 1, rate, false);
            _drop.SetData(data, 0);
            return _drop;
        }
    }
}
