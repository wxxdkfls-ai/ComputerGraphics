#if UNITY_EDITOR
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
        // 호칭 (피드백 05-C): 관람객님 → 관람객님 → 참여자님 → 귀하 → 등록 대상 — MuseumAddress
        [Tooltip("[새 제안·선택] 체험관에서 돌아올 때마다 고개 방향이 미묘하게 달라지는 마네킹 머리 (눈앞에서는 절대 움직이지 않음)")]
        public Transform[] heads = new Transform[0];   // (이전 방식 — 미사용)
        [Tooltip("완료한 검증 수(0–4)별 자세. 홀에 들어올 때 하나만 켜진다 — 눈앞에서는 바뀌지 않는다")]
        public GameObject[] poses001 = new GameObject[0], poses002 = new GameObject[0];
        static readonly string[] Note = { "검증 기록 대기 중", "검증 기록 1건 확보", "검증 기록 2건 확보", "검증 기록 3건 확보", "최종 등록 준비 완료" };
        static readonly string[] Voice = { "원하시는 검증실부터 진행해 주십시오.", "나머지 검증도 자유롭게 진행해 주십시오.", "귀하에 관한 정보가 조금 더 구체화되었습니다.", "최종 등록을 위한 준비를 시작하겠습니다.", "최종 등록에 앞서 검증 결과를 확인해 주십시오." };

        void Start()
        {
            MuseumSession.EnsureStarted();
            int n = Mathf.Clamp(MuseumSession.CompletedCount, 0, 4);
            int s = MuseumSession.FinalUnlocked ? 4 : Mathf.Min(n, 3);
            if (statusEn) statusEn.text = MuseumAddress.En;
            if (statusKr) statusKr.text = MuseumAddress.Kr;
            // 씬을 불러올 때 한 번만 적용 — 플레이어 앞에서 움직이는 모습은 보이지 않는다
            float[] yaw = { 0f, 9f, 9f, 16f, 16f }, yaw2 = { 0f, 0f, -8f, -8f, -14f };
            foreach (var set in new[] { poses001, poses002 })
                for (int i = 0; i < set.Length; i++) if (set[i]) set[i].SetActive(i == Mathf.Min(n, set.Length - 1));
            for (int i = 0; i < heads.Length; i++)
                if (heads[i]) heads[i].localRotation *= Quaternion.Euler(i == 0 ? 3f * Mathf.Min(n, 2) : 0f, i == 0 ? yaw[n] : yaw2[n], 0f);
            if (count) count.text = $"{n} / 4";
            if (note) note.text = Note[s];
            if (voice) voice.text = "ılıl  " + Voice[s];
            for (int i = 0; i < segments.Length; i++)
                if (segments[i]) segments[i].color = i < n ? MuseumPalette.Ivory : Color.Lerp(MuseumPalette.Charcoal, MuseumPalette.Ivory, 0.2f);
            MuseumSession.SetRecord("CentralHall.status", MuseumAddress.Kr);
        }
    }
}
#endif
