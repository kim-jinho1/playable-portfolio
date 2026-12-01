using UnityEngine;

namespace Scripts.Runtime.CelestialBodies
{
    /// <summary>
    /// 프로젝트 하나를 소개하는 일반 행성 데이터 ScriptableObject입니다.
    /// 공통 칸만 쓰며 추가 칸이 없습니다.
    /// </summary>
    [CreateAssetMenu(fileName = "Planet", menuName = "Playable Portfolio/Planet")]
    public class PlanetSO : AbstractCelestialBodySO
    {
        public override CelestialKindEnum Kind => CelestialKindEnum.Planet;
    }
}
