using System;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// 카드 인식 영역. 켜져 있는(armed) 동안 관람 패스를 영역에 가까이 대면 한 번 인식한다 — 놓을 필요 없음.
    /// 인식음 + 카드를 든 손의 짧은 진동 + 램프. 실제 생체·개인 정보는 다루지 않는다 (게임 내부 위치 감지).
    /// </summary>
    public class PassScanner : MonoBehaviour
    {
        public Transform zone;
        [Tooltip("인식 반경 (m)")] public float radius = 0.13f;
        public Renderer lamp;
        public Material lampIdle, lampReady, lampDone;
        public AudioSource source;
        public bool armed;
        public event Action Tagged;
        AudioClip _beep;
        float _blink;

        void Awake() { _beep = ProceduralSfx.Ding(); Refresh(false); }

        public void Arm(bool on) { armed = on; Refresh(false); }

        void Refresh(bool done)
        {
            if (!lamp) return;
            var m = done ? lampDone : armed ? lampReady : lampIdle;
            if (m) lamp.sharedMaterial = m;
        }

        void Update()
        {
            if (!armed || !zone) return;
            var pass = PassDock.Instance ? PassDock.Instance.Pass : null;
            if (!pass || pass.AtHome) return;
            if ((pass.transform.position - zone.position).sqrMagnitude > radius * radius) return;
            armed = false;
            if (source && _beep) source.PlayOneShot(_beep, 0.8f);
            var hand = pass.HoldingHand;
            if (XRRig.Instance)
            {
                var rig = XRRig.Instance;
                Transform h = null;
                if (hand && rig.leftHand && hand.IsChildOf(rig.leftHand)) h = rig.leftHand;
                else if (hand && rig.rightHand && hand.IsChildOf(rig.rightHand)) h = rig.rightHand;
                if (h) rig.Haptic(h, 0.5f, 0.08f); else rig.HapticBoth(0.35f, 0.06f);
            }
            Refresh(true);
            Tagged?.Invoke();
        }
    }
}
