using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>4관 전용 코드 생성 효과음 — 크게 놀라게 하는 소리는 만들지 않는다 (기획서 04 §14).</summary>
    public static class DoNothingSfx
    {
        const int Rate = 44100;
        static readonly System.Random Rng = new System.Random(4);
        static float Noise() => (float)(Rng.NextDouble() * 2.0 - 1.0);

        static AudioClip Make(string name, float seconds, System.Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var c = AudioClip.Create(name, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        /// <summary>Office phone: 2 short rings then silence (loopable, 3 s).</summary>
        public static AudioClip PhoneRing() => Make("dn_ring", 3f, t =>
        {
            bool on = (t < 0.4f) || (t > 0.6f && t < 1.0f);
            if (!on) return 0f;
            float trem = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 20f * t);
            return (Mathf.Sin(2f * Mathf.PI * 440f * t) + Mathf.Sin(2f * Mathf.PI * 480f * t)) * 0.22f * trem;
        });

        /// <summary>Electronic input beep (button pressed).</summary>
        public static AudioClip Beep() => Make("dn_beep", 0.22f, t =>
            Mathf.Sin(2f * Mathf.PI * 1320f * t) * Mathf.Min(1f, t * 300f) * Mathf.Exp(-t * 9f) * 0.4f);

        /// <summary>Drawer sliding a little.</summary>
        public static AudioClip Slide(float seconds = 0.6f) => Make("dn_slide", seconds, t =>
        {
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / seconds));
            return Noise() * 0.18f * env * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 31f * t));
        });

        /// <summary>Soft chime (package opened / souvenir).</summary>
        public static AudioClip Chime() => Make("dn_chime", 1.4f, t =>
            (Mathf.Sin(2f * Mathf.PI * 1046f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1568f * t) * 0.3f) * Mathf.Exp(-t * 3.5f) * 0.35f);

        /// <summary>Tiny dry clicks of insect legs on a hard floor (loopable, quiet).</summary>
        public static AudioClip Scuttle() => Make("dn_scuttle", 1.2f, t =>
        {
            float tick = Mathf.Repeat(t * 23f, 1f);
            float env = Mathf.Exp(-tick * 40f) * (0.6f + 0.4f * Mathf.Sin(t * 13f));
            return Noise() * 0.12f * env;
        });

        /// <summary>Soft distant footsteps beyond a wall (loopable).</summary>
        public static AudioClip Steps() => Make("dn_steps", 1.1f, t =>
        {
            float local = Mathf.Repeat(t, 0.55f);
            return (Mathf.Sin(2f * Mathf.PI * 70f * local) * 0.6f + Noise() * 0.25f) * Mathf.Exp(-local * 28f) * 0.35f;
        });

        /// <summary>Facility PA attention tone before an announcement.</summary>
        public static AudioClip PaTone() => Make("dn_pa", 0.9f, t =>
        {
            float f = t < 0.35f ? 784f : 659f;
            float local = t < 0.35f ? t : t - 0.35f;
            return Mathf.Sin(2f * Mathf.PI * f * t) * Mathf.Min(1f, local * 200f) * Mathf.Exp(-local * 5f) * 0.3f;
        });
    }
}
