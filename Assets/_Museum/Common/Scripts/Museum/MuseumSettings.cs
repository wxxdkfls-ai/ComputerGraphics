using System;
using UnityEngine;

namespace MuseumOfLies.Common
{
    /// <summary>
    /// ACCESSIBILITY / 체험 설정 (피드백 06). 음성 안내 속도(기본 1.25배), 이동 속도(기본 1.8 m/s). 기기에 저장(PlayerPrefs).
    /// M.O.L. 음성 파일은 1.25배 속도로 미리 생성(음높이 유지) — 다른 배속은 재생 속도로 맞춘다(음높이가 약간 변함).
    /// </summary>
    public static class MuseumSettings
    {
        public const float ClipBaseRate = 1.25f;          // speed the voice files were rendered at
        public static readonly float[] VoiceRates = { 1.0f, 1.25f, 1.5f, 2.0f };
        public static readonly float[] MoveSpeeds = { 1.2f, 1.8f, 2.4f };   // 느림 / 기본 / 빠름
        public static event Action Changed;

        public static float VoiceRate
        {
            get => PlayerPrefs.GetFloat("mol_voice_rate", 1.25f);
            set { PlayerPrefs.SetFloat("mol_voice_rate", value); Changed?.Invoke(); }
        }
        public static float MoveSpeed
        {
            get => PlayerPrefs.GetFloat("mol_move_speed", 1.8f);
            set { PlayerPrefs.SetFloat("mol_move_speed", value); Changed?.Invoke(); }
        }
        /// <summary>AudioSource.pitch for the chosen voice rate.</summary>
        public static float VoicePitch => VoiceRate / ClipBaseRate;
    }
}
