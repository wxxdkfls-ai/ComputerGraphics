using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>M.O.L. 안내 단말기 (검은 화면 + 음성 파형 + 상태 표시등). DialogueManager의 음성 레벨을 따라 파형이 움직인다.</summary>
    public class MolTerminal : MonoBehaviour
    {
        public List<Transform> bars = new List<Transform>();
        public TMP_Text status;
        public Renderer lamp;
        public Material lampIdle, lampActive;

        void Update()
        {
            var dm = DialogueManager.Instance;
            float v = dm ? dm.VoiceLevel : 0f;
            for (int i = 0; i < bars.Count; i++)
            {
                float k = Mathf.Clamp01(v * (0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * (8f + i * 1.7f) + i * 0.9f)));
                var s = bars[i].localScale; s.y = 0.08f + 0.92f * k; bars[i].localScale = s;
            }
            bool active = dm && dm.IsPlaying;
            if (lamp && lampIdle && lampActive) lamp.sharedMaterial = active ? lampActive : lampIdle;
            if (status) status.text = active ? "M.O.L.  SPEAKING" : "M.O.L.  STANDBY";
        }
    }
}
