using System;
using UnityEngine;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 게이트 이동 연출의 시간 · 거리 값을 묶은 직렬화 클래스입니다.
    /// 들어가기와 돌아가기는 단계 시간만 따로 두고, 나머지 값은 함께 씁니다.
    /// </summary>
    [Serializable]
    public class WarpSettings
    {
        /// <summary>
        /// 이동 한 번의 단계별 시간을 담는 클래스입니다.
        /// </summary>
        [Serializable]
        public class Timing
        {
            [field: SerializeField, Min(0f)] public float EnterGate { get; private set; }        // 게이트 입구로 들어가기
            [field: SerializeField, Min(0f)] public float Relay { get; private set; }            // 게이트 사이 빛줄기
            [field: SerializeField, Min(0.01f)] public float Dive { get; private set; }          // 도착 행성으로 다이브
            [field: SerializeField, Min(0.01f)] public float Emerge { get; private set; }        // 바꾼 무대에서 마무리

            /// <summary> 네 단계 시간(초)으로 만듭니다. </summary>
            public Timing(float enterGate, float relay, float dive, float emerge)
            {
                EnterGate = enterGate;
                Relay = relay;
                Dive = dive;
                Emerge = emerge;
            }

            /// <summary> 네 단계 시간의 합 </summary>
            public float Total => EnterGate + Relay + Dive + Emerge;
        }

        [field: Header("단계 시간 (초)")]
        [field: SerializeField] public Timing Enter { get; private set; } = new(1.3f, 0.7f, 0.9f, 1.0f);    // 다른 행성으로 가기
        [field: SerializeField] public Timing Exit { get; private set; } = new(0f, 0f, 0.01f, 1.2f);        // 우주 보기로 카메라만 빠지기

        [field: Header("게이트 통과")]
        [field: SerializeField, Min(0f)] public float GateDepth { get; private set; } = 0.8f;               // 들어갈 때 입구 너머까지 · 나올 때 입구 안쪽에서 시작하는 거리 (로버 크기 1 기준)
        [field: SerializeField, Range(0f, 0.9f)] public float LandingTurnRatio { get; private set; } = 0.15f; // 나오기 끝의 이 비율 동안 제자리에서 착륙 방향으로 돎

        [field: Header("입구로 들어가기")]
        [field: SerializeField, Min(0f)] public float RoverHalfHeight { get; private set; } = 0.66f;        // 로버 바닥에서 몸 가운데까지 높이 (크기 1 기준). 몸 가운데가 입구 가운데를 지남
        [field: SerializeField, Min(0f)] public float EntryRunUp { get; private set; } = 3f;                // 입구 앞에서 축을 따라 곧게 다가가는 거리 (게이트 크기 1 기준)
        [field: SerializeField, Range(0f, 120f)] public float EntrySwingAngle { get; private set; } = 70f;  // 출발할 때 옆으로 틀어 크게 돌아가는 각도
        [field: SerializeField] public Vector3 EntryCameraOffset { get; private set; } = new(1.5f, 4f, -8f);  // 게이트로 가는 장면 카메라 자리: 입구 기준 (옆, 위, 입구 축 앞쪽 -), 게이트 크기 1 기준
        [field: SerializeField, Min(0f)] public float EntryCameraBlendSeconds { get; private set; } = 0.5f; // 우주 보기 → 게이트로 가는 장면 카메라 블렌드
        [field: SerializeField, Range(0f, 1f)] public float EntryCameraLookShift { get; private set; } = 0.4f;  // 그 카메라가 보는 점: 입구(0) → 로버 출발점(1) 사이 비율
        [field: SerializeField, Min(0f)] public float EntrySwingLength { get; private set; } = 0.6f;       // 옆으로 도는 크기: 출발점 ~ 입구 너머 거리에 곱함 (아래는 EntryRunUp)
        [field: SerializeField, Range(0.05f, 1f)] public float GateGlowRiseRatio { get; private set; } = 0.5f; // 게이트로 가기 중 이 비율까지 게이트 빛이 차오름
        [field: SerializeField, Min(0f)] public float EmergeBend { get; private set; } = 0.5f;             // 나오는 길이 착륙 방향으로 굽는 정도: 입구 앞 ~ 착륙 지점 거리에 곱함

        [field: Header("빛줄기 · 다이브")]
        [field: SerializeField, Min(0f)] public float RelayArcHeight { get; private set; } = 6f;            // 빛줄기 호가 가장 높이 뜨는 높이
        [field: SerializeField, Range(0.05f, 1f)] public float RelayPullOutRatio { get; private set; } = 0.7f; // 빛줄기 단계 중 이 비율 동안 카메라가 우주 보기로 빠짐
        [field: SerializeField, Range(0f, 1f)] public float BeamHideRatio { get; private set; } = 0.5f;    // 다이브가 이 진행률을 넘으면 빛줄기를 끔
        [field: SerializeField, Min(0f)] public float LandedBlendSeconds { get; private set; } = 0.6f;      // 다이브 카메라 → 착륙 카메라 블렌드
        [field: SerializeField, Range(0f, 0.95f)] public float RestoreSizeFrom { get; private set; } = 0.7f;  // 돌아가기에서 이 진행률부터(카메라가 멀어진 뒤) 게이트 · 로버를 평소 크기로 되돌림
        [field: SerializeField] public Vector3 LandedCameraOffset { get; private set; } = new(0f, 6.5f, -7f); // 착륙 카메라와 같은 로버 기준 위치 (다이브 끝 자세 계산용)
        [field: SerializeField, Min(0f)] public float LandedLookAhead { get; private set; } = 2.5f;         // 착륙 카메라가 보는 로버 앞 거리
        [field: SerializeField, Range(1f, 120f)] public float LandedFieldOfView { get; private set; } = 50f; // 착륙 카메라 시야각
    }
}
