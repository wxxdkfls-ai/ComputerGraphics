using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// 초기화 대상 게임 오브젝트 (기획서 04 §15.4). 손(컨트롤러)이 접촉 영역에 닿거나, 컨트롤러로 선택(그립/트리거)하면 접촉.
    /// - 오브젝트가 스스로 움직이는 중(등장·굴러옴)에 손에 닿은 것은 의도적 접촉으로 보지 않는다.
    /// - 벽·바닥·UI·종료 버튼은 Temptation이 아니므로 초기화 대상이 아니다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Temptation : MonoBehaviour
    {
        public string id = "object";
        public string displayName = "물체";
        [Tooltip("Hand distance (m) to the collider surface that counts as touching")]
        public float touchRadius = 0.05f;
        [Tooltip("While the object itself moves faster than this (m/s), a touch is not counted — it moved into the hand")]
        public float movingThreshold = 0.12f;
        public TemptationEvent owner;

        Collider _col;
        bool _selected;
        Vector3 _prev;
        float _speed;

        void Awake()
        {
            _col = GetComponent<Collider>();
            var interactable = GetComponent<XRSimpleInteractable>();
            if (interactable != null) interactable.selectEntered.AddListener(_ => _selected = true);
            _prev = transform.position;
        }

        void LateUpdate()
        {
            var p = transform.position;
            if (Time.deltaTime > 0f) _speed = (p - _prev).magnitude / Time.deltaTime;
            _prev = p;
        }

        public bool IsActive => isActiveAndEnabled && _col != null && _col.enabled;
        public bool Moving => _speed > movingThreshold;

        /// <summary>True once if touched/selected since the last call. hand = the touching hand (null for a ray select).</summary>
        public bool ConsumeTouch(Transform leftHand, Transform rightHand, out Transform hand)
        {
            hand = null;
            if (!IsActive) { _selected = false; return false; }
            if (_selected) { _selected = false; return true; }
            if (Moving) return false;
            if (Near(leftHand, touchRadius)) { hand = leftHand; return true; }
            if (Near(rightHand, touchRadius)) { hand = rightHand; return true; }
            return false;
        }

        /// <summary>Is a hand still close (used to avoid a second reset from the same touch).</summary>
        public bool HandNear(Transform leftHand, Transform rightHand, float extra)
            => IsActive && (Near(leftHand, touchRadius + extra) || Near(rightHand, touchRadius + extra));

        bool Near(Transform hand, float r)
        {
            if (hand == null || !hand.gameObject.activeInHierarchy) return false;
            Vector3 p = hand.position;
            return (_col.ClosestPoint(p) - p).sqrMagnitude <= r * r;
        }

        public void ClearSelection() { _selected = false; }
    }
}
