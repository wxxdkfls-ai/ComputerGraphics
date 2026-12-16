using MuseumOfLies.Ability;
using MuseumOfLies.Ability.EditorTools;
using UnityEditor;
using UnityEngine;

namespace MuseumOfLies.EditorTools
{
    /// <summary>
    /// Menu: Museum ▸ Build Common XR Hands — 모든 공간의 기본 손 (CommonXRHand_Left / _Right).
    /// 기준 = ABILITY 체험관의 손: 같은 모델 코드(AbilitySceneBuilder.BuildHand), 공통 재질 MAT_Base_Ivory(외곽선 없음 — 팀 결정),
    /// 같은 손가락 애니메이션(VirtualHand: Grip → 주먹), 컨트롤러 오프셋 0. 새 외곽선 시스템을 만들지 않는다.
    /// 프리팹은 Resources에 두어 XRRig가 씬마다 자동으로 붙인다(CommonXRHands). 손 디자인을 바꾸면 이 메뉴를 다시 실행한다.
    /// </summary>
    public static class MuseumHandKit
    {
        public const string Dir = "Assets/_Museum/Common/Resources/XR/";
        public const string HandMaterial = "Assets/_Museum/Common/Materials/MAT_Base_Ivory.mat";   // 외곽선 없는 손 (팀 결정 2026-12-16)

        public static Material Material => AssetDatabase.LoadAssetAtPath<Material>(HandMaterial);

        [MenuItem("Museum/Build Common XR Hands")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Museum/Common/Resources")) AssetDatabase.CreateFolder("Assets/_Museum/Common", "Resources");
            if (!AssetDatabase.IsValidFolder(Dir.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/_Museum/Common/Resources", "XR");
            var mat = Material;
            if (mat == null) { Debug.LogError("[Museum] " + HandMaterial + " not found"); return; }
            foreach (bool left in new[] { true, false })
            {
                var hand = AbilitySceneBuilder.BuildHand(null, left, null, mat);
                hand.name = left ? "CommonXRHand_Left" : "CommonXRHand_Right";
                PrefabUtility.SaveAsPrefabAsset(hand.gameObject, Dir + hand.name + ".prefab");
                Object.DestroyImmediate(hand.gameObject);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Museum] Common XR hands built: " + Dir);
        }

        public static VirtualHand Prefab(bool left) => AssetDatabase.LoadAssetAtPath<VirtualHand>(Dir + (left ? "CommonXRHand_Left" : "CommonXRHand_Right") + ".prefab");
    }
}
