using System;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// ACCESSIBILITY / 체험 설정 (피드백 06). 음성 안내 속도(기본 1.25배), 이동 속도(기본 1.35 m/s). 기기에 저장(PlayerPrefs).
    /// M.O.L. 음성 파일은 1.25배 속도로 미리 생성(음높이 유지) — 다른 배속은 재생 속도로 맞춘다(음높이가 약간 변함).
    /// </summary>
    public static class MuseumSettings
    {
        public const float ClipBaseRate = 1.25f;          // speed the voice files were rendered at
        public static readonly float[] VoiceRates = { 1.0f, 1.25f, 1.5f, 2.0f };
        public static readonly float[] MoveSpeeds = { 1.0f, 1.35f, 1.6f };   // 스틱 이동 선택 시에만 사용
        public static event Action Changed;

        /// <summary>Walking is always available. Hold-to-aim teleport can be disabled in the safety menu.</summary>
        public static bool HoldToTeleport
        {
            get => PlayerPrefs.GetInt("mol_hold_to_teleport", 1) != 0;
            set { PlayerPrefs.SetInt("mol_hold_to_teleport", value ? 1 : 0); Changed?.Invoke(); }
        }

        public static float VoiceRate
        {
            get => PlayerPrefs.GetFloat("mol_voice_rate", 1.25f);
            set { PlayerPrefs.SetFloat("mol_voice_rate", value); Changed?.Invoke(); }
        }
        public static float MoveSpeed
        {
            get
            {
                if (PlayerPrefs.HasKey("mol_move_speed_v2"))
                    return Mathf.Clamp(PlayerPrefs.GetFloat("mol_move_speed_v2"), MoveSpeeds[0], MoveSpeeds[2]);
                float prior = PlayerPrefs.GetFloat("mol_move_speed", 1.0f);
                return prior < 0.9f ? MoveSpeeds[0] : prior > 1.1f ? MoveSpeeds[2] : MoveSpeeds[1];
            }
            set { PlayerPrefs.SetFloat("mol_move_speed_v2", Mathf.Clamp(value, MoveSpeeds[0], MoveSpeeds[2])); Changed?.Invoke(); }
        }
    }
}
