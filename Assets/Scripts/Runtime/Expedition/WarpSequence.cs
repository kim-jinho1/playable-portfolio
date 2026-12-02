using UnityEngine;

namespace Scripts.Runtime.Expedition
{
    /// <summary>
    /// 게이트 이동 한 번의 시간 흐름을 단계와 진행률로 바꾸는 클래스입니다.
    /// 화면이나 Transform 없이 EditMode에서 돌려 볼 수 있습니다.
    /// 무대 교체 시점은 다이브가 끝나는 순간입니다.
    /// </summary>
    public class WarpSequence
    {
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

            float swapTime = _timing.EnterGate + _timing.Relay + _timing.Dive;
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
            if (TryEnter(WarpPhaseEnum.EnterGate, _timing.EnterGate, ref time))
                return;
            if (TryEnter(WarpPhaseEnum.Relay, _timing.Relay, ref time))
                return;
            if (TryEnter(WarpPhaseEnum.Dive, _timing.Dive, ref time))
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
