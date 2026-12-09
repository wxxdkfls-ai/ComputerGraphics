using MuseumOfLies.Common;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MuseumOfLies.CentralHall
{
    /// <summary>
    /// ACT 1 · ACT 3 — 중앙 홀 (서사 기획 06·08).
    /// 인간 형태 조형물 OBJECT 001 / 002(전시 중)와 빈 OBJECT 003(등록 대기)은 끝까지 움직이지 않는다 — 대사로도 설명하지 않는다.
    /// 진행은 "M.O.L. / REGISTRATION SYSTEM" 상태 패널의 작은 정보로만 드러난다: 완료한 체험 수에 따라
    /// 호칭이 관람객 → 참여자 → 관찰 대상으로 바뀐다 (크게 강조하지 않음). 특정 체험실 순서에 의존하지 않는다.
    /// </summary>
    public class CentralHallObjects : MonoBehaviour
    {
        public TMP_Text statusEn, statusKr, count, note, voice;
        public Image[] segments = new Image[4];

        // [새 제안] 1/4–4/4 호칭·문구 (기획서는 시작 상태와 "관람객 → 참여자 → 관찰 대상" 흐름만 정의)
        static readonly string[] En = { "VISITOR", "PARTICIPANT", "PARTICIPANT", "SUBJECT", "SUBJECT" };
        static readonly string[] Kr = { "관람객", "참여자", "참여자", "관찰 대상", "관찰 대상" };
        static readonly string[] Note = { "관람 기록 대기 중", "관람 기록 1건 등록", "관람 기록 2건 등록", "관찰 기록 3건 등록", "등록 절차 준비 완료" };
        static readonly string[] Voice = { "관람하실 전시를 선택해 주십시오.", "다음 전시를 선택해 주십시오.", "기록이 정상적으로 수집되고 있습니다.", "남은 전시를 관람해 주십시오.", "마지막 전시물의 등록 절차를 시작합니다." };

        void Start()
        {
            MuseumSession.EnsureStarted();
            int n = Mathf.Clamp(MuseumSession.CompletedCount, 0, 4);
            int s = MuseumSession.FinalUnlocked ? 4 : Mathf.Min(n, 3);
            if (statusEn) statusEn.text = En[s];
            if (statusKr) statusKr.text = Kr[s];
            if (count) count.text = $"{n} / 4";
            if (note) note.text = Note[s];
            if (voice) voice.text = "ılıl  " + Voice[s];
            for (int i = 0; i < segments.Length; i++)
                if (segments[i]) segments[i].color = i < n ? MuseumPalette.Ivory : Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.2f);
            MuseumSession.SetRecord("CentralHall.status", Kr[s]);
        }
    }
}
