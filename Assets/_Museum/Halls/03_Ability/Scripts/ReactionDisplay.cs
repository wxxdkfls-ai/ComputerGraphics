using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.Ability
{
    /// <summary>
    /// REACTION UNIT 디스플레이 (검은 화면, 흰 글자). INPUT SEQUENCE 슬롯(색 + 기호, 현재 목표는 흰 테두리, 완료는 ✓) /
    /// SCORE / COMBO / BEST COMBO / TIME LEFT / LEVEL / 상태 + 메인 컬러 진행 바.
    /// </summary>
    public class ReactionDisplay : MonoBehaviour
    {
        [System.Serializable]
        public class Slot { public GameObject root; public Image frame; public Image swatch; public Image symbol; public TMP_Text mark; }

        public List<Slot> slots = new List<Slot>();
        public TMP_Text stage, level, time, score, combo, best, status;
        public RectTransform progressFill;

        public void ShowSequence(int[] seq, int current, Color[] colors, Sprite[] symbols)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                bool on = seq != null && i < seq.Length;
                s.root.SetActive(on);
                if (!on) continue;
                int b = seq[i];
                bool done = i < current;
                var c = colors[b];
                s.swatch.color = done ? Color.Lerp(c, Color.black, 0.6f) : c;
                s.symbol.sprite = symbols[b];
                s.symbol.color = done ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
                s.frame.enabled = i == current;
                s.mark.text = done ? "✓" : "";
            }
        }

        public void Clear()
        {
            foreach (var s in slots) s.root.SetActive(false);
        }

        public void SetStage(string s) { if (stage) stage.text = s; }
        public void SetLevel(string s) { if (level) level.text = s; }
        public void SetTime(float seconds) { if (time) time.text = seconds < 0f ? "TIME LEFT  --:--" : $"TIME LEFT  {Mathf.FloorToInt(seconds / 60f):00}:{Mathf.CeilToInt(seconds) % 60:00}"; }
        public void SetScore(int v) { if (score) score.text = $"SCORE  {v:0000}"; }
        public void SetCombo(int v) { if (combo) combo.text = v > 1 ? $"{v} COMBO" : ""; }
        public void SetBest(int v) { if (best) best.text = $"BEST COMBO  {v}"; }
        public void SetStatus(string s) { if (status) status.text = s; }
        public void SetProgress(float t) { if (progressFill) progressFill.anchorMax = new Vector2(Mathf.Clamp01(t), 1f); }
    }
}
