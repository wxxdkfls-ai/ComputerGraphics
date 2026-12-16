using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 박물관 공통 잡기 (XRGrabInteractable 확장). 잡을 때 물체가 손바닥을 통과하거나 손 안에 묻혀 보이지 않게 한다.
    /// 원인: XRI 기본 Attach는 물체 중심(Attach Transform)을 컨트롤러 = 공통 손의 손바닥 중심에 붙인다 → 물체가 손 안에 겹친다.
    /// 해결: Dynamic Attach(잡은 순간의 손–물체 상대 위치 유지) + XRI가 그 상대 위치를 저장하기 직전(InitializeDynamicAttachPose)에
    /// 손바닥 구가 콜라이더 안이거나 너무 가까우면 물체를 손바닥 바깥 방향으로만 밀어 표면을 쥔 자세로 만든다.
    /// 손에는 콜라이더가 없다(충돌 떨림·튕김 없음). 이동 방식·던지기 등 나머지는 XRGrabInteractable 그대로.
    /// </summary>
    public class MuseumGrabInteractable : XRGrabInteractable
    {
        [Header("Museum · 손바닥 표면 잡기")]
        [Tooltip("손바닥 반두께 + 여유 (m)")]
        public float palmRadius = HandGrabFit.PalmRadius;

        protected override void Awake()
        {
            base.Awake();
            useDynamicAttach = true;
            matchAttachPosition = true;
            matchAttachRotation = true;
            snapToColliderVolume = false;
        }

        protected override void InitializeDynamicAttachPose(IXRSelectInteractor interactor, Transform dynamicAttachTransform)
        {
            base.InitializeDynamicAttachPose(interactor, dynamicAttachTransform);
            var push = HandGrabFit.Separation(colliders, HandGrabFit.Palm(interactor), palmRadius);
            if (push.sqrMagnitude > 1e-8f) dynamicAttachTransform.position -= push;   // 물체가 push만큼 손바닥 바깥에 놓인다
        }
    }
}
