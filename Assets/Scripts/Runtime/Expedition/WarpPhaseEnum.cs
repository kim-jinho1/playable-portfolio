namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 워프 한 번이 지나가는 단계를 나타내는 열거형입니다.
    /// 들어가기와 돌아가기가 같은 단계를 쓰고, 단계마다 무엇을 보여 줄지는 시간 설정이 정합니다.
    /// </summary>
    public enum WarpPhaseEnum
    {
        Idle,       // 워프 중 아님
        Rise,       // 떠오르며 방향을 잡음
        Tunnel,     // 별이 줄무늬로 늘어남
        FlashIn,    // 화면이 하얗게 차오름, 끝에서 무대를 바꿈
        Emerge,     // 바뀐 무대에서 빠져나옴, 번쩍임이 걷힘
    }
}
