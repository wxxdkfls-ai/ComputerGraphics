using System;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// ACCESSIBILITY / 체험 설정 (피드백 06). 음성 안내 속도(기본 1.25배), 이동 속도(기본 보통 2.5 m/s). 기기에 저장(PlayerPrefs).
    /// M.O.L. 음성 파일은 1.25배 속도로 미리 생성(음높이 유지) — 다른 배속은 재생 속도로 맞춘다(음높이가 약간 변함).
    /// </summary>
    public static class MuseumSettings
    {
        public const float ClipBaseRate = 1.25f;          // speed the voice files were rendered at
        public static readonly float[] VoiceRates = { 1.0f, 1.25f, 1.5f, 2.0f };
        public static readonly float[] MoveSpeeds = { 1.8f, 2.5f, 3.0f };   // XRRig가 없을 때의 기본값
        public static event Action Changed;

        /// <summary>Walking is always available. Hold-to-aim teleport can be disabled in the safety menu.</summary>
        public static bool HoldToTeleport
        {
            get => PlayerPrefs.GetInt("mol_hold_to_teleport", 0) != 0;
            set { PlayerPrefs.SetInt("mol_hold_to_teleport", value ? 1 : 0); Changed?.Invoke(); }
        }

        public static float VoiceRate
        {
            get => PlayerPrefs.GetFloat("mol_voice_rate", 1.25f);
            set { PlayerPrefs.SetFloat("mol_voice_rate", value); Changed?.Invoke(); }
        }
        /// <summary>이동 속도 단계 0 느리게 / 1 보통 / 2 빠르게. 실제 m/s 값은 XRRig의 slow/normal/fastSpeed (Inspector)에서 정한다.
        /// v4: 사용자 테스트(이동이 느리다) 반영 — 기존 저장값을 버리고 모두 "보통(2.5 m/s)"에서 시작한다.</summary>
        public static int MoveLevel
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt("mol_move_level_v4", 1), 0, 2);
            set { PlayerPrefs.SetInt("mol_move_level_v4", Mathf.Clamp(value, 0, 2)); Changed?.Invoke(); }
        }
        public static float MoveSpeed => XRRig.Instance ? XRRig.Instance.SpeedFor(MoveLevel) : MoveSpeeds[MoveLevel];
    }
}
