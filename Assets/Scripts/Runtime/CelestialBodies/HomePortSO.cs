using UnityEngine;

namespace Scripts.Runtime.CelestialBodies
{
    /// <summary>
    /// 탐사선이 출발하는 모항(자기소개 거점) 데이터 ScriptableObject입니다.
    /// 지금은 일반 행성과 같은 칸을 쓰고, 모항 전용 칸이 생기면 여기에 둡니다.
    /// </summary>
    [CreateAssetMenu(fileName = "HomePort", menuName = "Playable Portfolio/Home Port")]
    public class HomePortSO : AbstractCelestialBodySO
    {
        public override CelestialKindEnum Kind => CelestialKindEnum.HomePort;
    }
}
