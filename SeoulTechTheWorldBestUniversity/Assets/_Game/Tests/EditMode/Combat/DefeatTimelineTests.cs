using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public sealed class DefeatTimelineTests
    {
        private static DefeatTimeline Timeline() => new DefeatTimeline(0.8f, 0.6f, 0.3f);

        [TestCase(0f, DefeatPhase.Shake)]
        [TestCase(0.79f, DefeatPhase.Shake)]
        [TestCase(0.8f, DefeatPhase.Shatter)]
        [TestCase(1.39f, DefeatPhase.Shatter)]
        [TestCase(1.41f, DefeatPhase.Hold)]
        [TestCase(1.7f, DefeatPhase.Done)]
        [TestCase(10f, DefeatPhase.Done)]
        public void PhaseAt_ReturnsPhaseByElapsed(float elapsed, DefeatPhase expected)
        {
            Assert.That(Timeline().PhaseAt(elapsed), Is.EqualTo(expected));
        }

        [Test]
        public void TotalSeconds_SumsPhases()
        {
            Assert.That(Timeline().TotalSeconds, Is.EqualTo(1.7f).Within(1e-5f));
        }

        [TestCase(0f, 0f)]
        [TestCase(0.4f, 0.025f)]
        [TestCase(0.79f, 0.0975f)]
        [TestCase(0.8f, 0f)]
        public void ShakeAmplitude_GrowsQuadraticallyThenStops(float elapsed, float expected)
        {
            Assert.That(Timeline().ShakeAmplitude(elapsed, 0.1f), Is.EqualTo(expected).Within(1e-3f));
        }

        [TestCase(0.5f, 0f)]
        [TestCase(1.1f, 0.5f)]
        [TestCase(2f, 1f)]
        public void ShatterProgress_GoesZeroToOneDuringShatter(float elapsed, float expected)
        {
            Assert.That(Timeline().ShatterProgress(elapsed), Is.EqualTo(expected).Within(1e-5f));
        }

        [TestCase(0f, 0.6f, 0.3f)]
        [TestCase(0.8f, 0f, 0.3f)]
        [TestCase(0.8f, 0.6f, -0.1f)]
        [TestCase(float.NaN, 0.6f, 0.3f)]
        public void Constructor_InvalidSeconds_Throws(float shake, float shatter, float hold)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DefeatTimeline(shake, shatter, hold));
        }

        [Test]
        public void PhaseAt_NegativeElapsed_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Timeline().PhaseAt(-0.1f));
        }

        [Test]
        public void DefeatPhase_NumbersAreFixed()
        {
            Assert.That((int)DefeatPhase.Shake, Is.EqualTo(0));
            Assert.That((int)DefeatPhase.Shatter, Is.EqualTo(1));
            Assert.That((int)DefeatPhase.Hold, Is.EqualTo(2));
            Assert.That((int)DefeatPhase.Done, Is.EqualTo(3));
        }
    }
}
