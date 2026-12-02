using System;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 워프 진행을 한 번 흘렸을 때 그 사이에 지난 시점을 알리는 열거형입니다.
    /// 프레임이 길면 두 시점을 한꺼번에 지날 수 있어 비트 플래그로 둡니다.
    /// </summary>
    [Flags]
    public enum WarpEventsEnum
    {
        None = 0,
        SwapReached = 1 << 0,   // 다이브 끝 — 작은 행성과 착륙 행성을 바꿔 끼울 때
        Finished = 1 << 1,      // 워프가 끝남
    }
}
