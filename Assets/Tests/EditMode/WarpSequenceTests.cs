using NUnit.Framework;
using Scripts.Runtime.Expedition;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>
    /// 워프 시간 흐름(WarpSequence)을 검사하는 테스트 클래스입니다.
    /// 무대 교체 · 끝 시점이 정확히 한 번씩 오고, 단계 순서 · 세기 값이 맞는지 봅니다.
    /// </summary>
    public class WarpSequenceTests
    {
        private const float _step = 1f / 60f;

        /// <summary> R2·R7: 기본 들어가기 · 돌아가기에서 교체 1번 · 끝 1번, 걸린 시간 = 단계 합 (들어가기 2초 안팎). </summary>
        [Test]
        public void DefaultTimings_SwapAndFinishOnce()
        {
            var settings = new WarpSettings();
            foreach (WarpSettings.Timing timing in new[] { settings.Enter, settings.Exit })
            {
                var sequence = new WarpSequence(settings.FlashFadeRatio);
                sequence.Start(timing);

                int swaps = 0;
                int finishes = 0;
                float elapsed = 0f;
                float swapTime = -1f;
                while (sequence.IsRunning && elapsed < 10f)
                {
                    WarpEventsEnum events = sequence.Tick(_step);
                    elapsed += _step;
                    if ((events & WarpEventsEnum.SwapReached) != 0)
                    {
                        swaps++;
                        swapTime = elapsed;
                    }
                    if ((events & WarpEventsEnum.Finished) != 0)
                    {
                        finishes++;
                    }
                }

                Assert.AreEqual(1, swaps, "교체가 한 번이 아님");
                Assert.AreEqual(1, finishes, "끝이 한 번이 아님");
                Assert.AreEqual(timing.Total, elapsed, _step, "걸린 시간이 단계 합과 다름");
                Assert.AreEqual(timing.Rise + timing.Tunnel + timing.FlashIn, swapTime, _step, "교체 시점이 번쩍임 끝이 아님");
            }
            Assert.That(settings.Enter.Total, Is.InRange(1.5f, 2.5f), "들어가기가 2초 안팎이 아님");
        }

        /// <summary> 단계는 Rise → Tunnel → FlashIn → Emerge 순서로만 바뀝니다. </summary>
        [Test]
        public void Phases_AdvanceInOrder()
        {
            var sequence = new WarpSequence(0.35f);
            sequence.Start(new WarpSettings().Enter);

            WarpPhaseEnum previous = sequence.Phase;
            Assert.AreEqual(WarpPhaseEnum.Rise, previous);
            while (sequence.IsRunning)
            {
                sequence.Tick(_step);
                if (sequence.IsRunning)
                {
                    Assert.GreaterOrEqual((int)sequence.Phase, (int)previous, "단계가 뒤로 감");
                    Assert.That(sequence.PhaseProgress, Is.InRange(0f, 1f));
                    previous = sequence.Phase;
                }
            }
            Assert.AreEqual(WarpPhaseEnum.Emerge, previous, "마지막 단계가 Emerge가 아님");
            Assert.AreEqual(WarpPhaseEnum.Idle, sequence.Phase);
        }

        /// <summary> 번쩍임은 교체 순간 가장 밝고(1), 빠져나오는 동안 걷혀 끝에는 0입니다. 줄무늬도 끝에 0입니다. </summary>
        [Test]
        public void FlashPeaksAtSwap_FadesOut()
        {
            var sequence = new WarpSequence(0.35f);
            var timing = new WarpSettings.Timing(0.4f, 0.7f, 0.2f, 0.7f);
            sequence.Start(timing);

            float maxFlashBeforeSwap = 0f;
            float flashAfterSwap = -1f;
            while (sequence.IsRunning)
            {
                WarpEventsEnum events = sequence.Tick(_step);
                if ((events & WarpEventsEnum.SwapReached) != 0)
                {
                    flashAfterSwap = sequence.FlashAmount;
                }
                else if (flashAfterSwap < 0f)
                {
                    maxFlashBeforeSwap = Mathf.Max(maxFlashBeforeSwap, sequence.FlashAmount);
                }
            }

            Assert.Greater(maxFlashBeforeSwap, 0.9f, "교체 전에 번쩍임이 거의 차오르지 않음");
            Assert.Greater(flashAfterSwap, 0.9f, "교체 직후 번쩍임이 이미 걷힘");
            Assert.AreEqual(0f, sequence.FlashAmount);
            Assert.AreEqual(0f, sequence.StreakAmount);
        }

        /// <summary> 프레임이 길어 교체와 끝을 한 번에 지나도 둘 다 알립니다. 길이 0인 단계는 건너뜁니다. </summary>
        [Test]
        public void LongFrame_ReportsBothEvents_ZeroPhaseSkipped()
        {
            var sequence = new WarpSequence(0.35f);
            sequence.Start(new WarpSettings.Timing(0f, 0.5f, 0.2f, 0.3f));
            Assert.AreEqual(WarpPhaseEnum.Tunnel, sequence.Phase, "길이 0인 Rise를 건너뛰지 않음");

            WarpEventsEnum events = sequence.Tick(5f);
            Assert.AreEqual(WarpEventsEnum.SwapReached | WarpEventsEnum.Finished, events);
            Assert.AreEqual(WarpEventsEnum.None, sequence.Tick(_step), "끝난 뒤에도 알림이 나옴");
        }
    }
}
