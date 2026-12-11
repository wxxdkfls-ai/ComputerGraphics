namespace MuseumOfLies.Common
{
    /// <summary>
    /// 호칭 (통합 기획 03): 초반 지원자님 → 중반 귀하 → 후반 등록 번호 A-0123.
    /// 최종 반전 전에는 개체·마네킹·전시물이라고 부르지 않는다. 설명하지 않고 상태 표시에만 드러낸다.
    /// </summary>
    public static class MuseumAddress
    {
        public static bool Revealed;   // 엔딩 이후 (호칭은 바꾸지 않는다 — 명판이 대신 말한다)
        static int N => MuseumSession.CompletedCount;
        public static string Kr => N <= 1 ? "지원자님" : N == 2 ? "귀하" : MuseumSession.RegistrationNo;
        public static string En => N <= 1 ? "APPLICANT" : N == 2 ? "APPLICANT  ·  " + MuseumSession.RegistrationNo : MuseumSession.RegistrationNo;
    }
}
