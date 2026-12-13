using System;
using MuseumOfLies.Common;
using UnityEngine;

namespace MuseumOfLies.TruthRoom
{
    /// <summary>
    /// 손 스캐너 — 게임 내부 위치 감지일 뿐 실제 생체 정보는 수집하지 않는다.
    /// 켜진 동안 어느 한 손(컨트롤러)을 패드 위 영역에 0.6초 두면 스캔 완료.
    /// </summary>
    public class HandScanner : MonoBehaviour
    {
        public Transform zone;
        public Vector3 halfSize = new Vector3(0.14f, 0.12f, 0.12f);
        public Renderer lamp, pad;
        public Material lampOff, lampOn, lampDone, padIdle, padActive;
        public AudioSource source;
        public float holdSeconds = 0.6f;
        public bool armed;
        public event Action Scanned;
        float _hold;

        public void Arm(bool on) { armed = on; _hold = 0f; if (lamp) lamp.sharedMaterial = on ? lampOn : lampOff; if (pad) pad.sharedMaterial = on ? padActive : padIdle; }

        bool Inside(Transform t)
        {
            if (!t) return false;
            var p = zone.InverseTransformPoint(t.position);
            return Mathf.Abs(p.x) < halfSize.x && p.y > -0.02f && p.y < halfSize.y * 2f && Mathf.Abs(p.z) < halfSize.z;
        }

        void Update()
        {
            if (!armed || !zone || !XRRig.Instance) return;
            var rig = XRRig.Instance;
            Transform hand = Inside(rig.leftHand) ? rig.leftHand : Inside(rig.rightHand) ? rig.rightHand : null;
            if (!hand) { _hold = 0f; return; }
            _hold += Time.deltaTime;
            rig.Haptic(hand, 0.12f, 0.02f);
            if (_hold < holdSeconds) return;
            armed = false;
            if (source) source.PlayOneShot(ProceduralSfx.Rise(0.6f), 0.7f);
            rig.Haptic(hand, 0.5f, 0.1f);
            if (lamp && lampDone) lamp.sharedMaterial = lampDone;
            if (pad && padIdle) pad.sharedMaterial = padIdle;
            Scanned?.Invoke();
        }
    }
}
