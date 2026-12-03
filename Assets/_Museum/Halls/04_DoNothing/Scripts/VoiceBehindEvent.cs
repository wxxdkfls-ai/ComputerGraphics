using UnityEngine;

namespace MuseumOfLies.DoNothing
{
    /// <summary>
    /// EVENT 05 뒤에서 들리는 목소리 — 플레이어 뒤에서 정중한 목소리 "실례합니다. 잠시 확인해 주시겠습니까?"
    /// NPC 모델 없음. 3D AudioSource만. 고개를 허용 범위 이상 돌리면 초기화(머리 판정이 처리).
    /// </summary>
    public class VoiceBehindEvent : TemptationEvent
    {
        public AudioSource source;
        public AudioClip clip;

        protected override void OnFire()
        {
            if (source && clip) { source.clip = clip; source.Play(); }
        }

        public override void ResetEvent()
        {
            Fired = false;
            if (source) source.Stop();
        }
    }
}
