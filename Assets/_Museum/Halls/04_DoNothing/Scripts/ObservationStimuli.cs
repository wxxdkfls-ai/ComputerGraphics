using System;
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
        public enum Kind { Cockroach, EyesLookAway, SoundBehind, RedButton, Silhouette, MonitorAnomaly, Silence }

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
            new Stimulus { id = "cockroach", kind = Kind.Cockroach, start = 3f, duration = 12f, volume = 0.25f, speed = 0.28f },
            new Stimulus { id = "eyes_look_away", kind = Kind.EyesLookAway, start = 10f, duration = 2.5f },
            new Stimulus { id = "sound_behind", kind = Kind.SoundBehind, start = 18f, duration = 1.2f, volume = 0.5f },
            new Stimulus { id = "red_button", kind = Kind.RedButton, start = 27f, duration = 28f, volume = 0.45f },
            new Stimulus { id = "silhouette", kind = Kind.Silhouette, start = 37f, duration = 5f, volume = 0.2f },
            new Stimulus { id = "monitor_anomaly", kind = Kind.MonitorAnomaly, start = 47f, duration = 3.5f },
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
                    if (cockroach && head) { if (cockroach.scuttle) cockroach.scuttle.volume = s.volume; cockroach.Run(head, s.speed); }
                    break;
                case Kind.EyesLookAway:
                    if (eyes) eyes.LookAway(new Vector2(-1f, -0.25f), s.duration);   // 플레이어 기준 왼쪽 뒤 (소리 · 실루엣과 같은 쪽)
                    break;
                case Kind.SoundBehind:
                    if (behindAudio && head)
                    {
                        var yaw = Quaternion.Euler(0f, head.eulerAngles.y, 0f);
                        var p = head.position + yaw * behindOffset; p.y = 0.1f;
                        behindAudio.transform.position = p;
                        behindAudio.PlayOneShot(DropClip(), s.volume);
                    }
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
            if (cockroach) cockroach.Stop();
            if (silhouette) silhouette.Stop();
            if (eyes) eyes.ClearStimuli();
            SetButton(false);
            if (ambience) ambience.volume = 0f;
        }

        /// <summary>행동 감지 · 측정 종료: 진행 중 자극 종료 + 남은 자극 취소.</summary>
        public void StopAll()
        {
            foreach (var s in timeline) s.fired = true;
            if (cockroach) cockroach.Stop();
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
