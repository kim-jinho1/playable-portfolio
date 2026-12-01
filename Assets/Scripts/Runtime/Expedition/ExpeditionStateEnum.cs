namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 탐사 흐름(우주 보기 → 워프 → 착륙 → 워프 → 우주 보기)의 상태를 나타내는 열거형입니다.
    /// </summary>
    public enum ExpeditionStateEnum
    {
        InSpace,        // 항성계 전체 보기, 천체를 고를 수 있음
        WarpingIn,      // 고른 천체의 착륙 행성으로 워프 중
        Landed,         // 착륙 행성 위에 서 있음
        WarpingOut,     // 우주 보기로 워프 중
    }
}
