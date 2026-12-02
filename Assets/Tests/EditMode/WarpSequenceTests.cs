using NUnit.Framework;
using Scripts.Runtime.Expedition;

namespace Tests.EditMode
{
    /// <summary>
    /// 워프 시간 흐름(WarpSequence)을 검사하는 테스트 클래스입니다.
    /// 무대 교체 · 끝 시점이 정확히 한 번씩 오고, 단계 순서가 맞는지 봅니다.
    /// </summary>
    public class WarpSequenceTests
    {
        private const float _step = 1f / 60f;

        /// <summary> R1″ · R7″: 기본 들어가기 · 돌아가기에서 교체 1번 · 끝 1번, 걸린 시간 = 단계 합. </summary>
        [Test]
        public void DefaultTimings_SwapAndFinishOnce()
        {
            var settings = new WarpSettings();
            foreach (WarpSettings.Timing timing in new[] { settings.Enter, settings.Exit })
            {
                var sequence = new WarpSequence();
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
                Assert.AreEqual(timing.EnterGate + timing.Relay + timing.Dive, swapTime, _step, "교체 시점이 다이브 끝이 아님");
            }
            Assert.That(settings.Enter.Total, Is.InRange(2.5f, 4f), "들어가기 시간이 3초 안팎이 아님");
            Assert.That(settings.Exit.Total, Is.InRange(0.8f, 1.6f), "돌아가기 시간이 1초 안팎이 아님");
        }

        /// <summary> 단계는 EnterGate → Relay → Dive → Emerge 순서로만 바뀝니다. </summary>
        [Test]
        public void Phases_AdvanceInOrder()
        {
            var sequence = new WarpSequence();
            sequence.Start(new WarpSettings().Enter);

            WarpPhaseEnum previous = sequence.Phase;
            Assert.AreEqual(WarpPhaseEnum.EnterGate, previous);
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

        /// <summary> 프레임이 길어 교체와 끝을 한 번에 지나도 둘 다 알립니다. 길이 0인 단계는 건너뜁니다. </summary>
        [Test]
        public void LongFrame_ReportsBothEvents_ZeroPhaseSkipped()
        {
            var sequence = new WarpSequence();
            sequence.Start(new WarpSettings.Timing(0f, 0.5f, 0.2f, 0.3f));
            Assert.AreEqual(WarpPhaseEnum.Relay, sequence.Phase, "길이 0인 EnterGate를 건너뛰지 않음");

            WarpEventsEnum events = sequence.Tick(5f);
            Assert.AreEqual(WarpEventsEnum.SwapReached | WarpEventsEnum.Finished, events);
            Assert.AreEqual(WarpEventsEnum.None, sequence.Tick(_step), "끝난 뒤에도 알림이 나옴");
        }
    }
}
