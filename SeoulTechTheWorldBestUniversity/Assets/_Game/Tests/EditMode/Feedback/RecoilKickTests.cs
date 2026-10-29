using System;
using Game.Feedback;
using NUnit.Framework;

namespace Game.Tests.FeedbackTests
{
    public sealed class RecoilKickTests
    {
        [Test]
        public void Kick_AtStart_FullAmplitudeAlongDirection()
        {
            var kick = new RecoilKick();
            kick.Kick(0f, 2f, 0.25f, 0.15f);
            Assert.That(kick.OffsetX, Is.EqualTo(0f));
            Assert.That(kick.OffsetY, Is.EqualTo(0.25f).Within(1e-6f));
            Assert.That(kick.IsActive, Is.True);
        }

        [Test]
        public void Tick_HalfDuration_QuarterAmplitude()
        {
            var kick = new RecoilKick();
            kick.Kick(0f, 1f, 0.2f, 0.2f);
            kick.Tick(0.1f);
            Assert.That(kick.OffsetY, Is.EqualTo(0.05f).Within(1e-6f));
        }

        [Test]
        public void Tick_PastDuration_ReturnsToZero()
        {
            var kick = new RecoilKick();
            kick.Kick(1f, 0f, 0.2f, 0.1f);
            kick.Tick(0.5f);
            Assert.That(kick.IsActive, Is.False);
            Assert.That(kick.OffsetX, Is.Zero);
        }

        [Test]
        public void Kick_SmallerThanRemaining_IsIgnored()
        {
            var kick = new RecoilKick();
            kick.Kick(0f, 1f, 0.3f, 0.2f);
            kick.Kick(1f, 0f, 0.1f, 0.2f);
            Assert.That(kick.OffsetY, Is.EqualTo(0.3f).Within(1e-6f));
            Assert.That(kick.OffsetX, Is.Zero);
        }

        [Test]
        public void Kick_LargerThanRemaining_Replaces()
        {
            var kick = new RecoilKick();
            kick.Kick(0f, 1f, 0.2f, 0.2f);
            kick.Tick(0.1f);
            kick.Kick(0f, -1f, 0.25f, 0.2f);
            Assert.That(kick.OffsetY, Is.EqualTo(-0.25f).Within(1e-6f));
        }

        [Test]
        public void Clear_StopsKick()
        {
            var kick = new RecoilKick();
            kick.Kick(0f, 1f, 0.2f, 0.2f);
            kick.Clear();
            Assert.That(kick.IsActive, Is.False);
            Assert.That(kick.OffsetY, Is.Zero);
        }

        [TestCase(-0.1f, 0.1f, 0f, 1f)]
        [TestCase(0.1f, 0f, 0f, 1f)]
        [TestCase(0.1f, 0.1f, 0f, 0f)]
        [TestCase(float.NaN, 0.1f, 0f, 1f)]
        public void Kick_InvalidArguments_Throws(float amplitude, float duration, float dirX, float dirY)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecoilKick().Kick(dirX, dirY, amplitude, duration));
        }

        [Test]
        public void Tick_NegativeDt_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RecoilKick().Tick(-1f));
        }
    }
}
