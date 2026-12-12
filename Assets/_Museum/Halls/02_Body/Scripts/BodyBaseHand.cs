#if UNITY_EDITOR
using System.Collections.Generic;
using MuseumOfLies.Ability;
using MuseumOfLies.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace MuseumOfLies.Body
{
    /// <summary>
    /// HAND 01 / HAND 02 — 기존 손. 지정된 장치(스위치) 위에 손을 올리고 그립을 잠시 누르고 있으면 가상 손이 그 장치에 고정된다.
    /// 고정되면 가상 손은 컨트롤러 추적에서 분리되고(실제 추적 데이터는 그대로), 그 컨트롤러의 잡기·누르기·레이 입력이 꺼진다 —
    /// 하나의 컨트롤러 입력이 두 손에 동시에 적용되지 않게. 해제(회수·종료·씬 전환) 때 모두 원래대로 돌려놓는다.
    /// </summary>
    public class BodyBaseHand
    {
        public enum HandState { Active, Locked, Returning }
        public readonly int number;            // 1 = 왼손, 2 = 오른손
        public readonly VirtualHand hand;
        public readonly Transform controller;
        public HandState State { get; private set; } = HandState.Active;
        public BodyHoldSwitch LockedOn { get; private set; }
        public float LockedAt { get; private set; } = -1f;     // BodyGame 경과 시간
        public float UnlockedAt { get; private set; } = -1f;
        public float LockedSeconds { get; private set; }
        public float LockProgress { get; private set; }        // 0–1 (그립 유지 진행률)
        readonly InputAction _grip;
        readonly List<GameObject> _disabled = new List<GameObject>();
        const float LockHold = 0.6f, LockReach = 0.13f;

        public BodyBaseHand(int number, VirtualHand hand, Transform controller)
        {
            this.number = number; this.hand = hand; this.controller = controller;
            _grip = new InputAction("BaseGrip" + number, InputActionType.Value, number == 1 ? "<XRController>{LeftHand}/grip" : "<XRController>{RightHand}/grip");
            _grip.Enable();
        }
        public void Dispose() { Unlock(); _grip?.Dispose(); }

        /// <summary>실제 손이 스위치 위에 있고 그립을 LockHold초 유지하면 고정. 고정되면 true 한 번.</summary>
        public bool TickLock(BodyHoldSwitch target, float dt)
        {
            if (State == HandState.Locked) { LockedSeconds += dt; return false; }
            if (!target) return false;   // (고정 시간 누적만)
            if (!controller) { LockProgress = 0f; return false; }
            var p = hand ? hand.CatchPoint : controller.position;
            bool near = Vector3.Distance(p, target.contact.position) < LockReach || Vector3.Distance(controller.position, target.contact.position) < LockReach;
            bool gripping = _grip.ReadValue<float>() > 0.55f;
            LockProgress = near && gripping ? LockProgress + dt / LockHold : 0f;
            target.SetLockProgress(number, near ? Mathf.Clamp01(LockProgress) : -1f);
            if (LockProgress < 1f) return false;
            return true;
        }

        public void Lock(BodyHoldSwitch target, float elapsed)
        {
            if (State == HandState.Locked) return;
            State = HandState.Locked; LockedOn = target; LockedAt = elapsed; LockProgress = 0f;
            // 플레이어가 올려 둔 그 자세 그대로, 손바닥 중심이 스위치 위에 오도록 맞춰 고정
            if (hand)
            {
                var t = hand.transform;
                var shift = target.contact.position + Vector3.up * 0.035f - hand.CatchPoint;
                hand.Pin(t.position + shift, t.rotation);
            }
            SetControllerInput(false);
            target.SetLocked(number, true);
        }

        public void Unlock(float elapsed = -1f)
        {
            if (State != HandState.Locked) return;
            State = HandState.Returning;
            if (LockedOn) LockedOn.SetLocked(number, false);
            LockedOn = null; UnlockedAt = elapsed;
            if (hand) hand.Unpin();
            SetControllerInput(true);
            State = HandState.Active;
        }

        /// <summary>고정된 동안 그 컨트롤러의 잡기·누르기·레이를 끈다 (버튼의 Poke Point 포함). 해제 때 꺼 둔 것만 다시 켠다.</summary>
        void SetControllerInput(bool on)
        {
            if (!controller) return;
            if (!on)
            {
                _disabled.Clear();
                foreach (var i in controller.GetComponentsInChildren<XRBaseInteractor>(false))
                    if (i.gameObject.activeSelf) { _disabled.Add(i.gameObject); i.gameObject.SetActive(false); }
                foreach (var t in controller.GetComponentsInChildren<Transform>(false))
                    if (t.name == "Poke Point" && t.gameObject.activeSelf) { _disabled.Add(t.gameObject); t.gameObject.SetActive(false); }
            }
            else
            {
                foreach (var g in _disabled) if (g) g.SetActive(true);
                _disabled.Clear();
            }
        }
    }
}
#endif
