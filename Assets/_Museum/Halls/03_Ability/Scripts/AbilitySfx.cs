using UnityEngine;

namespace MuseumOfLies.Ability
{
    /// <summary>3관 전용 코드 생성 효과음 (외부 음원 없음).</summary>
    public static class AbilitySfx
    {
        const int Rate = 44100;

        static AudioClip Make(string name, float seconds, System.Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static readonly System.Random Rng = new System.Random(3);
        static float Noise() => (float)(Rng.NextDouble() * 2.0 - 1.0);

        /// <summary>Launcher: soft pneumatic "pof".</summary>
        public static AudioClip Launch() => Make("ab_launch", 0.35f, t =>
        {
            float env = Mathf.Exp(-t * 18f);
            return (Mathf.Sin(2f * Mathf.PI * (140f - 90f * t) * t) * 0.6f + Noise() * 0.35f * Mathf.Exp(-t * 40f)) * env * 0.8f;
        });

        /// <summary>Ball in hand: short dull "thock".</summary>
        public static AudioClip Catch() => Make("ab_catch", 0.18f, t =>
        {
            float env = Mathf.Exp(-t * 35f);
            return (Mathf.Sin(2f * Mathf.PI * 230f * t) * 0.7f + Noise() * 0.25f) * env;
        });

        /// <summary>Ball bouncing on the floor.</summary>
        public static AudioClip Bounce() => Make("ab_bounce", 0.15f, t =>
            Mathf.Sin(2f * Mathf.PI * 170f * t) * Mathf.Exp(-t * 40f) * 0.5f);

        /// <summary>Console button click.</summary>
        public static AudioClip Click() => Make("ab_click", 0.08f, t =>
            (Noise() * 0.5f + Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.4f) * Mathf.Exp(-t * 90f));

        /// <summary>Countdown beep (pitch: 0 = low, 1 = go).</summary>
        public static AudioClip Beep(bool go) => Make(go ? "ab_go" : "ab_beep", go ? 0.35f : 0.15f, t =>
            Mathf.Sin(2f * Mathf.PI * (go ? 880f : 660f) * t) * Mathf.Min(1f, t * 200f) * Mathf.Exp(-t * (go ? 6f : 14f)) * 0.45f);
    }
}
