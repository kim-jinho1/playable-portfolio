using Scripts.Runtime.Expedition;
using UnityEngine;

namespace Scripts.Runtime.Landing
{
    /// <summary>
    /// 탐사선이 내려 돌아다니는 큰 착륙 행성 하나를 나타내는 컴포넌트입니다.
    /// 표면은 이 오브젝트 위치를 중심으로 한 구로 보고, 모델의 울퉁불퉁함은 반지름 측정값의 평균으로 맞춥니다.
    /// </summary>
    public class LandingPlanet : MonoBehaviour
    {
        [field: SerializeField, Min(1f)] public float SurfaceRadius { get; private set; } = 12f;   // 중심에서 표면까지 거리
        [SerializeField] private Transform landingPoint;                                            // 위치 = 착륙 방향, 앞 = 로버가 볼 방향
        [field: SerializeField] public WarpGate Gate { get; private set; }                          // 로버가 나오고 돌아갈 때 들어가는 게이트

        /// <summary> 표면 구의 중심 </summary>
        public Vector3 Center => transform.position;

        /// <summary> 착륙 지점의 표면 위치 · 방향 </summary>
        public SurfacePose LandingPose => new(landingPoint.position - Center, landingPoint.forward);

        private void Awake()
        {
            Debug.Assert(landingPoint != null, $"[{nameof(LandingPlanet)}] landingPoint 연결 안 됨: {gameObject.name}", this);
            Debug.Assert(Gate != null, $"[{nameof(LandingPlanet)}] Gate 연결 안 됨: {gameObject.name}", this);
        }

        /// <summary> 표면 위치 · 방향을 월드 위치로 바꿉니다. </summary>
        public Vector3 GetPosition(SurfacePose pose)
        {
            return pose.GetPosition(Center, SurfaceRadius);
        }
    }
}
