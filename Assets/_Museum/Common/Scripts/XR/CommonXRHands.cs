using MuseumOfLies.Ability;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 모든 공간에서 같은 손 (기준: ABILITY 체험관의 보정 없는 기본 손).
    /// - 손 모델: Common/Resources/XR/CommonXRHand_Left · _Right (빌더: Museum ▸ Build Common XR Hands — ABILITY의 BuildHand 모델 + 공통 재질 MAT_Base_Ivory, 외곽선 없음)
    /// - 위치: VirtualHand가 컨트롤러 위치·회전을 그대로 따른다(오프셋 0). 체험관별 실험 보정(ABILITY 위치 보정, WEIGHT 손 모델 보정)은 각 체험관 코드가 이 위에 더한다.
    /// - 씬에 이미 그 컨트롤러를 따르는 VirtualHand가 있으면(ABILITY · WEIGHT) 새로 만들지 않는다 → 중복 없음. XR Rig는 씬마다 하나라 씬 전환 시에도 중복되지 않는다.
    /// - 컨트롤러 모델은 숨긴다. 손에는 콜라이더가 없다(물체와 물리 충돌·떨림 없음). 실제 추적·상호작용은 컨트롤러 그대로.
    /// - 잡기 물체는 MuseumGrabInteractable(손바닥 표면 잡기)을 쓴다.
    /// </summary>
    public static class CommonXRHands
    {
        public const string LeftPath = "XR/CommonXRHand_Left", RightPath = "XR/CommonXRHand_Right";

        public static void Ensure(XRRig rig)
        {
            if (rig == null) return;
            rig.Resolve();
            if (rig.origin == null) return;
            Transform root = null;
            foreach (var (controller, left) in new[] { (rig.leftHand, true), (rig.rightHand, false) })
            {
                if (controller == null || HasHand(controller)) continue;
                var prefab = Resources.Load<VirtualHand>(left ? LeftPath : RightPath);
                if (prefab == null) { Debug.LogWarning("[CommonXRHands] missing Resources/" + (left ? LeftPath : RightPath)); continue; }
                if (root == null) root = new GameObject("CommonXRHands").transform;
                var hand = Object.Instantiate(prefab, root);
                hand.name = prefab.name;
                hand.source = controller;
                hand.isLeft = left;
                hand.transform.SetPositionAndRotation(controller.position, controller.rotation);
            }
            HideControllerModels(rig);
            if (MuseumSession.PassIssued) PassDock.Ensure();   // 모든 공간에서 같은 관람 패스 홀더 (한 개)
        }

        static bool HasHand(Transform controller)
        {
            foreach (var h in Object.FindObjectsByType<VirtualHand>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (h.source == controller) return true;
            return false;
        }

        public static void HideControllerModels(XRRig rig)
        {
            foreach (var t in rig.origin.GetComponentsInChildren<Transform>(true))
                if (t.name == "Left Controller Visual" || t.name == "Right Controller Visual") t.gameObject.SetActive(false);
        }
    }
}
