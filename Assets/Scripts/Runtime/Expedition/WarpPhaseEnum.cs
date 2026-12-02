namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 게이트 이동 한 번이 지나가는 단계를 나타내는 열거형입니다.
    /// 들어가기는 네 단계를 차례로 지나고, 돌아가기는 Dive를 아주 짧게 두어 끝(교체)만 지난 뒤 Emerge(카메라가 빠짐)만 씁니다.
    /// </summary>
    public enum WarpPhaseEnum
    {
        Idle,       // 이동 중 아님
        EnterGate,  // 로버가 서 있는 행성의 게이트 입구로 들어감
        Relay,      // 우주 보기에서 출발 게이트 → 도착 게이트로 빛줄기가 감
        Dive,       // 카메라가 도착 행성으로 다이브, 끝에서 착륙 행성으로 바꿔 끼움
        Emerge,     // 바꾼 무대에서 마무리 (들어가기: 게이트에서 굴러 나옴, 돌아가기: 카메라가 빠짐)
    }
}
