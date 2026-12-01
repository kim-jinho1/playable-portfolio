using System;
using UnityEngine;

namespace Scripts.Runtime.Probes
{
    /// <summary>
    /// 탐사선 비행의 속도 · 높이 · 회전 값을 묶은 직렬화 클래스입니다.
    /// 탐사선 인스펙터에서 조정하며, 기본값은 지금 항성계 크기(폭 약 45)에 맞춘 값입니다.
    /// </summary>
    [Serializable]
    public class ProbeFlightSettings
    {
        [field: Header("속도")]
        [field: SerializeField, Min(0.1f)] public float MaxSpeed { get; private set; } = 14f;             // 초당 거리
        [field: SerializeField, Min(0.1f)] public float Acceleration { get; private set; } = 12f;         // 초당 속도 변화, 감속에도 씀
        [field: SerializeField, Min(0.01f)] public float MinSpeed { get; private set; } = 1f;             // 감속 끝에서도 이 아래로는 안 느려짐

        [field: Header("비행 높이")]
        [field: SerializeField, Min(0f)] public float ArcHeightRatio { get; private set; } = 0.3f;        // 수평 거리에 곱해 호의 손잡이 높이로 씀
        [field: SerializeField, Min(0f)] public float MinArcHeight { get; private set; } = 6f;            // 가까운 천체끼리도 이만큼은 떠오름
        [field: SerializeField, Min(0f)] public float MaxArcHeight { get; private set; } = 12f;           // 먼 천체로 가도 이보다 높이 뜨지 않음

        [field: Header("회전")]
        [field: SerializeField, Min(1f)] public float TurnDegreesPerSecond { get; private set; } = 240f;  // 진행 방향으로 도는 최대 속도
        [field: SerializeField, Range(0f, 89f)] public float MaxPitchDegrees { get; private set; } = 30f; // 오르내릴 때 기수를 드는 최대 각도
        [field: SerializeField, Min(0.01f)] public float LandingAlignDistance { get; private set; } = 3f; // 남은 거리가 이 안이면 도착 지점 방향으로 맞춰 감

        /// <summary> 두 지점 사이 수평 거리로 호의 손잡이 높이를 구합니다. </summary>
        public float GetArcHeight(Vector3 from, Vector3 to)
        {
            Vector3 offset = to - from;
            float horizontalDistance = new Vector2(offset.x, offset.z).magnitude;
            return Mathf.Clamp(horizontalDistance * ArcHeightRatio, MinArcHeight, MaxArcHeight);
        }
    }
}
