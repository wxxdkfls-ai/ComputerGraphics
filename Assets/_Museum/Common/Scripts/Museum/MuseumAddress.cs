namespace MuseumOfLies.Common
{
    /// <summary>
    /// 호칭 변화 (피드백 05-C) — 설명하지 않고 음성·작은 상태 정보로만 드러낸다.
    /// 최초 입장/검증 1개 관람객님 → 2개 참여자님 → 3개 귀하 → 4개 등록 대상 → 최종 반전 전시 개체.
    /// </summary>
    public static class MuseumAddress
    {
        public static bool Revealed;   // set by the truth room at the identity reveal
        static int N => MuseumSession.CompletedCount;
        public static string Kr => Revealed ? "전시 개체" : N <= 1 ? "관람객님" : N == 2 ? "참여자님" : N == 3 ? "귀하" : "등록 대상";
        public static string En => Revealed ? "EXHIBIT" : N <= 1 ? "VISITOR" : N == 2 ? "PARTICIPANT" : N == 3 ? "SUBJECT" : "REGISTRANT";
    }
}
