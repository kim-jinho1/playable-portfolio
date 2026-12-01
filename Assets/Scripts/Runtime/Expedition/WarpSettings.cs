using System;
using UnityEngine;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 워프 연출의 시간 · 거리 값을 묶은 직렬화 클래스입니다.
    /// 들어가기와 돌아가기는 단계 시간만 따로 두고, 나머지 값은 함께 씁니다.
    /// </summary>
    [Serializable]
    public class WarpSettings
    {
        /// <summary>
        /// 워프 한 번의 단계별 시간을 담는 클래스입니다.
        /// </summary>
        [Serializable]
        public class Timing
        {
            [field: SerializeField, Min(0f)] public float Rise { get; private set; }             // 떠오르기
            [field: SerializeField, Min(0f)] public float Tunnel { get; private set; }           // 줄무늬
            [field: SerializeField, Min(0.01f)] public float FlashIn { get; private set; }       // 번쩍임이 차오름
            [field: SerializeField, Min(0.01f)] public float Emerge { get; private set; }        // 빠져나오기

            /// <summary> 네 단계 시간(초)으로 만듭니다. </summary>
            public Timing(float rise, float tunnel, float flashIn, float emerge)
            {
                Rise = rise;
                Tunnel = tunnel;
                FlashIn = flashIn;
                Emerge = emerge;
            }

            /// <summary> 네 단계 시간의 합 </summary>
            public float Total => Rise + Tunnel + FlashIn + Emerge;
        }

        [field: Header("단계 시간 (초)")]
        [field: SerializeField] public Timing Enter { get; private set; } = new(0.4f, 0.7f, 0.2f, 0.7f);    // 행성으로 들어가기
        [field: SerializeField] public Timing Exit { get; private set; } = new(0.2f, 0.4f, 0.2f, 0.7f);     // 우주로 돌아가기
        [field: SerializeField, Range(0.05f, 1f)] public float FlashFadeRatio { get; private set; } = 0.35f; // 빠져나오기 앞 이 비율 동안 번쩍임이 걷힘

        [field: Header("들어가기")]
        [field: SerializeField, Min(0f)] public float LiftHeight { get; private set; } = 1.5f;              // 출발할 때 떠오르는 높이
        [field: SerializeField, Min(0f)] public float TunnelDistance { get; private set; } = 14f;           // 줄무늬 · 번쩍임 동안 앞으로 나아가는 거리
        [field: SerializeField, Range(0f, 1f)] public float TunnelClimb { get; private set; } = 0.35f;      // 나아가는 방향에 섞는 위쪽 비율
        [field: SerializeField, Min(0f)] public float EmergeHeight { get; private set; } = 12f;             // 착륙 행성 표면 위 빠져나오는 높이
        [field: SerializeField, Min(0f)] public float EmergeBack { get; private set; } = 10f;               // 착륙 지점 뒤로 떨어져 빠져나오는 거리

        [field: Header("돌아가기")]
        [field: SerializeField, Min(0f)] public float ExitClimb { get; private set; } = 20f;                // 번쩍임까지 표면에서 솟아오르는 높이
    }
}
