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
        [Tooltip("M.O.L.의 눈동자 — 플레이어 머리 방향을 미묘하게 따라간다 (피드백 05-A)")]
        public List<Transform> pupils = new List<Transform>();
        public float pupilRangeX = 0.011f, pupilRangeY = 0.016f;
        [Tooltip("눈(흰자) — 내부 통신 중에는 잠시 사라진다")]
        public List<Renderer> eyes = new List<Renderer>();
        readonly List<Vector3> _pupilBase = new List<Vector3>();
        /// <summary>모든 단말기의 눈을 숨기거나 다시 보인다 (프롤로그·중앙 홀 내부 통신).</summary>
        public static void SetEyesVisible(bool visible)
        {
            foreach (var t in FindObjectsByType<MolTerminal>(FindObjectsSortMode.None))
            {
                foreach (var e in t.eyes) if (e) e.enabled = visible;
                foreach (var p in t.pupils) if (p && p.TryGetComponent<Renderer>(out var r)) r.enabled = visible;
            }
        }
        void Awake() { foreach (var p in pupils) _pupilBase.Add(p ? p.localPosition : Vector3.zero); }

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
            if (status) status.text = active ? "M.O.L.  SPEAKING" : "EXIT REQUEST  ·  " + MuseumSession.RegistrationNo;
            var cam = Camera.main;
            if (cam && pupils.Count > 0)
            {
                Vector3 lp = transform.InverseTransformPoint(cam.transform.position) - new Vector3(0, 1.415f, 0);
                // terminal faces -Z: a viewer at -Z in front; map their x/y offset to a small pupil shift
                float dx = Mathf.Clamp(lp.x / Mathf.Max(0.5f, -lp.z), -1f, 1f), dy = Mathf.Clamp(lp.y / Mathf.Max(0.5f, -lp.z), -1f, 1f);
                for (int i = 0; i < pupils.Count && i < _pupilBase.Count; i++)
                {
                    if (!pupils[i]) continue;
                    var target = _pupilBase[i] + new Vector3(dx * pupilRangeX, dy * pupilRangeY, 0);
                    pupils[i].localPosition = Vector3.Lerp(pupils[i].localPosition, target, Time.unscaledDeltaTime * 2.5f);
                }
            }
        }
    }
}
