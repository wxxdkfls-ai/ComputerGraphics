using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 직접 조작하는 게임 오브젝트(큐브·공·타깃·레버)의 공통 원색. 인스펙터에서 Signal을 고르면 MAT_Interaction_*가 적용된다.
    /// 외형이 같아야 하는 비교 물체(무게 특수 상품, 능력 공 등)는 같은 Signal을 유지한다.
    /// </summary>
    public class InteractionColor : MonoBehaviour
    {
        public MuseumPalette.Signal signal = MuseumPalette.Signal.Blue;
        public Renderer[] targets;
        public Material[] signalMats = new Material[4];

        void OnValidate() => Apply();
        void Awake() => Apply();

        public void Apply()
        {
            if (signalMats == null || signalMats.Length < 4 || !signalMats[(int)signal] || targets == null) return;
            foreach (var r in targets) if (r) r.sharedMaterial = signalMats[(int)signal];
        }
    }
}
