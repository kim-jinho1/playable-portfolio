using UnityEngine;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 워프 한 번의 시간 흐름을 단계와 진행률로 바꾸는 클래스입니다.
    /// 줄무늬 · 번쩍임 세기도 여기서 계산하므로, 화면이나 Transform 없이 EditMode에서 돌려 볼 수 있습니다.
    /// </summary>
    public class WarpSequence
    {
        private readonly float _flashFadeRatio;    // 빠져나오기 앞 이 비율 동안 번쩍임이 걷힘

        private WarpSettings.Timing _timing;        // 지금 워프의 단계 시간
        private float _elapsed;                     // 시작한 뒤 흐른 시간
        private bool _isSwapReported;               // 이번 워프에서 교체 시점을 이미 알렸는지

        /// <summary> 지금 단계. 워프 중이 아니면 Idle </summary>
        public WarpPhaseEnum Phase { get; private set; } = WarpPhaseEnum.Idle;

        /// <summary> 지금 단계 안에서의 진행률 (0~1) </summary>
        public float PhaseProgress { get; private set; }

        /// <summary> 시작한 뒤 흐른 시간 </summary>
        public float Elapsed => _elapsed;

        /// <summary> 워프 중인지 여부 </summary>
        public bool IsRunning => Phase != WarpPhaseEnum.Idle;

        /// <summary> 별 줄무늬 세기 (0~1) </summary>
        public float StreakAmount => Phase switch
        {
            WarpPhaseEnum.Rise => 0.25f * PhaseProgress,
            WarpPhaseEnum.Tunnel => Mathf.Lerp(0.25f, 1f, PhaseProgress),
            WarpPhaseEnum.FlashIn => 1f,
            WarpPhaseEnum.Emerge => 1f - PhaseProgress,
            _ => 0f,
        };

        /// <summary> 화면 번쩍임 세기 (0~1) </summary>
        public float FlashAmount => Phase switch
        {
            WarpPhaseEnum.FlashIn => PhaseProgress,
            WarpPhaseEnum.Emerge => 1f - Mathf.Clamp01(PhaseProgress / _flashFadeRatio),
            _ => 0f,
        };

        /// <summary> 멈춘 상태로 만듭니다. </summary>
        /// <param name="flashFadeRatio"> 빠져나오기 단계 중 앞에서부터 이 비율(0~1) 동안 번쩍임이 걷힘 </param>
        public WarpSequence(float flashFadeRatio)
        {
            _flashFadeRatio = Mathf.Max(0.01f, flashFadeRatio);
        }

        /// <summary> 주어진 단계 시간으로 처음부터 시작합니다. 진행 중이면 버리고 다시 시작합니다. </summary>
        public void Start(WarpSettings.Timing timing)
        {
            _timing = timing;
            _elapsed = 0f;
            _isSwapReported = false;
            UpdatePhase();
        }

        /// <summary> 시간을 흘립니다. </summary>
        /// <returns> 이번 호출 사이에 지난 시점 (무대 교체 · 끝) </returns>
        public WarpEventsEnum Tick(float deltaTime)
        {
            if (!IsRunning)
                return WarpEventsEnum.None;

            _elapsed += deltaTime;
            var events = WarpEventsEnum.None;

            float swapTime = _timing.Rise + _timing.Tunnel + _timing.FlashIn;
            if (!_isSwapReported && _elapsed >= swapTime)
            {
                _isSwapReported = true;
                events |= WarpEventsEnum.SwapReached;
            }

            if (_elapsed >= _timing.Total)
            {
                Phase = WarpPhaseEnum.Idle;
                PhaseProgress = 0f;
                return events | WarpEventsEnum.Finished;
            }

            UpdatePhase();
            return events;
        }

        private void UpdatePhase()
        {
            float time = _elapsed;
            if (TryEnter(WarpPhaseEnum.Rise, _timing.Rise, ref time))
                return;
            if (TryEnter(WarpPhaseEnum.Tunnel, _timing.Tunnel, ref time))
                return;
            if (TryEnter(WarpPhaseEnum.FlashIn, _timing.FlashIn, ref time))
                return;

            Phase = WarpPhaseEnum.Emerge;
            PhaseProgress = Mathf.Clamp01(time / _timing.Emerge);
        }

        // 길이 0인 단계는 건너뛰도록 남은 시간이 길이보다 작을 때만 그 단계로 본다.
        private bool TryEnter(WarpPhaseEnum phase, float duration, ref float time)
        {
            if (time >= duration)
            {
                time -= duration;
                return false;
            }

            Phase = phase;
            PhaseProgress = time / duration;
            return true;
        }
    }
}
