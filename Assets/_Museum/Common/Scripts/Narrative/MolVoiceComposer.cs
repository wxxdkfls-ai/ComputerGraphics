using System.Collections.Generic;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 실제 기록 수치를 포함한 M.O.L. 문장을 미리 녹음한 조각(Resources/MOLParts)으로 이어 붙인다.
    /// 예: p_first4_a + num_12 + dec_6 + p_sec_spent → "네 번째 신체가 지급된 후, 최초 상호작용까지 12.6초가 소요되었습니다."
    /// 조각이 없거나 형식이 다르면 null — 그때는 자막만 표시된다(값을 지어내지 않는다).
    /// </summary>
    public static class MolVoiceComposer
    {
        const string Dir = "MOLParts/";
        static readonly Dictionary<string, AudioClip> Cache = new Dictionary<string, AudioClip>();

        static AudioClip Part(string name)
        {
            if (!Cache.TryGetValue(name, out var c)) { c = Resources.Load<AudioClip>(Dir + name); Cache[name] = c; }
            return c;
        }

        /// <summary>0–999 정수 → 조각 이름 (백 단위 + 0–99)</summary>
        public static List<string> Number(int n)
        {
            n = Mathf.Clamp(n, 0, 999);
            var r = new List<string>();
            if (n >= 100) r.Add("hun_" + n / 100);
            if (n < 100 || n % 100 > 0) r.Add("num_" + n % 100);
            return r;
        }
        /// <summary>초 (소수 첫째 자리): 12.6 → 십이 · 점 육</summary>
        public static List<string> Seconds(float v)
        {
            int tenth = Mathf.RoundToInt(Mathf.Max(0f, v) * 10f);
            var r = Number(tenth / 10);
            if (tenth % 10 > 0) r.Add("dec_" + tenth % 10);
            return r;
        }
        /// <summary>횟수: 1–60 = "일곱 차례", 그 이상 = "육십일 회"</summary>
        public static List<string> Times(int n)
        {
            if (n >= 1 && n <= 60) return new List<string> { "times_" + n };
            var r = Number(n); r.Add("times_unit"); return r;
        }

        public static AudioClip Compose(IEnumerable<string> parts, float gapSeconds = 0.05f)
        {
            var clips = new List<AudioClip>();
            foreach (var p in parts) { var c = Part(p); if (c == null) { Debug.LogWarning("[MolVoiceComposer] missing part " + p); return null; } clips.Add(c); }
            if (clips.Count == 0) return null;
            int freq = clips[0].frequency, ch = clips[0].channels, gap = Mathf.RoundToInt(gapSeconds * freq) * ch;
            var data = new List<float>();
            foreach (var c in clips)
            {
                if (c.frequency != freq || c.channels != ch) return null;
                if (c.loadState != AudioDataLoadState.Loaded) c.LoadAudioData();
                var buf = new float[c.samples * c.channels];
                if (!c.GetData(buf, 0)) return null;
                if (data.Count > 0) data.AddRange(new float[gap]);
                data.AddRange(buf);
            }
            var clip = AudioClip.Create("MOL_composed", data.Count / ch, ch, freq, false);
            clip.SetData(data.ToArray(), 0);
            return clip;
        }
    }
}
