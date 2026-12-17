using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 앞뒤 구분 보조: 프로젝트에 HRTF 공간화 플러그인이 없어서 3D 소리는 좌우로만 갈린다.
    /// 소리가 머리 뒤쪽에 있으면 고음을 깎아(머리 그림자처럼) 먹먹하게, 앞쪽이면 그대로 둔다. 같은 오브젝트의 AudioLowPassFilter를 쓴다.
    /// </summary>
    [RequireComponent(typeof(AudioLowPassFilter))]
    public class BehindCue : MonoBehaviour
    {
        [Tooltip("정면일 때 차단 주파수 (Hz)")] public float frontCutoff = 22000f;
        [Tooltip("바로 뒤일 때 차단 주파수 (Hz)")] public float behindCutoff = 3200f;
        AudioLowPassFilter _lp;
        void Awake() => _lp = GetComponent<AudioLowPassFilter>();
        void Update()
        {
            var rig = MuseumOfLies.Common.XRRig.Instance;
            var head = rig ? rig.head : (Camera.main ? Camera.main.transform : null);
            if (!head || !_lp) return;
            var to = transform.position - head.position; to.y = 0f;
            var f = head.forward; f.y = 0f;
            if (to.sqrMagnitude < 1e-4f || f.sqrMagnitude < 1e-4f) return;
            float front = Vector3.Dot(to.normalized, f.normalized);       // 1 앞 · −1 뒤
            float k = Mathf.Clamp01(-front);                               // 옆까지는 그대로, 뒤로 갈수록 먹먹
            _lp.cutoffFrequency = Mathf.Lerp(frontCutoff, behindCutoff, k * k);
        }
    }
}
