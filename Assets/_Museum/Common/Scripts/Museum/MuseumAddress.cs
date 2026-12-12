namespace MuseumOfLies.Common
{
    /// <summary>
    /// 호칭 (통합 기획 03): 퇴실 절차 중 중립적인 호칭 유지.
    /// 최종 반전 전에는 개체·마네킹·전시물이라고 부르지 않는다. 설명하지 않고 상태 표시에만 드러낸다.
    /// </summary>
    public static class MuseumAddress
    {
        public static bool Revealed;   // 엔딩 이후 (호칭은 바꾸지 않는다 — 명판이 대신 말한다)

        public static string Kr => "귀하";
        public static string En => "VISITOR";
    }
}
