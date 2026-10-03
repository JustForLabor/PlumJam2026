using System;
using Game.Feedback;
using NUnit.Framework;

namespace Game.Tests.FeedbackTests
{
    public class SfxThrottleTests
    {
        private const int Hit = 0;
        private const int Fire = 1;

        [Test]
        public void TryAcquire_FirstCall_ReturnsTrue()
        {
            var throttle = new SfxThrottle(2);

            Assert.That(throttle.TryAcquire(Hit, 0.1f, 0.05f, 4), Is.True);
        }

        [Test]
        public void TryAcquire_WithinMinInterval_ReturnsFalse()
        {
            var throttle = new SfxThrottle(2);
            throttle.TryAcquire(Hit, 0.1f, 0.05f, 4);

            throttle.Tick(0.04f);

            Assert.That(throttle.TryAcquire(Hit, 0.1f, 0.05f, 4), Is.False);
        }

        [Test]
        public void TryAcquire_AfterMinInterval_ReturnsTrue()
        {
            var throttle = new SfxThrottle(2);
            throttle.TryAcquire(Hit, 0.1f, 0.05f, 4);

            throttle.Tick(0.05f);

            Assert.That(throttle.TryAcquire(Hit, 0.1f, 0.05f, 4), Is.True);
        }

        [Test]
        public void TryAcquire_MaxVoicesReached_ReturnsFalse()
        {
            var throttle = new SfxThrottle(2);
            Assert.That(throttle.TryAcquire(Hit, 1f, 0f, 2), Is.True);
            Assert.That(throttle.TryAcquire(Hit, 1f, 0f, 2), Is.True);

            Assert.That(throttle.TryAcquire(Hit, 1f, 0f, 2), Is.False);
        }

        [Test]
        public void TryAcquire_VoiceFinished_FreesSlot()
        {
            var throttle = new SfxThrottle(2);
            throttle.TryAcquire(Hit, 0.5f, 0f, 1);
            throttle.Tick(0.4f);
            Assert.That(throttle.TryAcquire(Hit, 0.5f, 0f, 1), Is.False);

            throttle.Tick(0.1f);

            Assert.That(throttle.TryAcquire(Hit, 0.5f, 0f, 1), Is.True);
        }

        [Test]
        public void TryAcquire_DifferentIds_HaveIndependentLimits()
        {
            var throttle = new SfxThrottle(2);
            throttle.TryAcquire(Hit, 1f, 1f, 1);

            Assert.That(throttle.TryAcquire(Fire, 1f, 1f, 1), Is.True);
            Assert.That(throttle.TryAcquire(Hit, 1f, 1f, 1), Is.False);
        }

        [Test]
        public void TryAcquire_ZeroLimits_NeverBlocks()
        {
            var throttle = new SfxThrottle(2);

            for (int i = 0; i < 50; i++)
                Assert.That(throttle.TryAcquire(Hit, 10f, 0f, 0), Is.True, $"{i}번째");
        }

        [TestCase(-1)]
        [TestCase(2)]
        public void TryAcquire_IdOutOfRange_ThrowsArgumentException(int id)
        {
            var throttle = new SfxThrottle(2);

            Assert.That(() => throttle.TryAcquire(id, 0.1f, 0f, 0), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCase(-0.1f, 0f, 0)]
        [TestCase(float.NaN, 0f, 0)]
        [TestCase(float.PositiveInfinity, 0f, 0)]
        [TestCase(0.1f, -0.1f, 0)]
        [TestCase(0.1f, float.NaN, 0)]
        [TestCase(0.1f, 0f, -1)]
        public void TryAcquire_InvalidLimits_ThrowsAndKeepsState(float duration, float minInterval, int maxVoices)
        {
            var throttle = new SfxThrottle(2);

            Assert.That(() => throttle.TryAcquire(Hit, duration, minInterval, maxVoices), Throws.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(throttle.TryAcquire(Hit, 1f, 1f, 1), Is.True, "실패한 호출이 기록을 남기면 안 됨");
        }

        [Test]
        public void Reset_AfterAcquire_AllowsImmediateReacquire()
        {
            var throttle = new SfxThrottle(2);
            throttle.TryAcquire(Hit, 1f, 1f, 1);

            throttle.Reset();

            Assert.That(throttle.TryAcquire(Hit, 1f, 1f, 1), Is.True);
        }

        [TestCase(-0.01f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Tick_NegativeDt_ThrowsArgumentException(float dt)
        {
            var throttle = new SfxThrottle(2);

            Assert.That(() => throttle.Tick(dt), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Ctor_NonPositiveCount_ThrowsArgumentException(int count)
        {
            Assert.That(() => new SfxThrottle(count), Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
