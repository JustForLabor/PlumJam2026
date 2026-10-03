using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.CoreTests
{
    public class HitStopTimerTests
    {
        [Test]
        public void Request_PositiveSeconds_BecomesActive()
        {
            var timer = new HitStopTimer(0.3f);

            Assert.That(timer.Request(0.1f), Is.True);
            Assert.That(timer.IsActive, Is.True);
            Assert.That(timer.Remaining, Is.EqualTo(0.1f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void Request_ZeroNegativeOrNaN_IgnoredAndReturnsFalse(float seconds)
        {
            var timer = new HitStopTimer(0.3f);

            Assert.That(timer.Request(seconds), Is.False);
            Assert.That(timer.IsActive, Is.False);
        }

        [Test]
        public void Request_LongerThanMax_ClampsToMax()
        {
            var timer = new HitStopTimer(0.3f);

            timer.Request(5f);

            Assert.That(timer.Remaining, Is.EqualTo(0.3f));
        }

        [Test]
        public void Request_ShorterThanRemaining_KeepsLongerRemaining()
        {
            var timer = new HitStopTimer(0.3f);
            timer.Request(0.2f);

            Assert.That(timer.Request(0.1f), Is.False);
            Assert.That(timer.Remaining, Is.EqualTo(0.2f));
        }

        [Test]
        public void Request_LongerThanRemaining_ExtendsRemaining()
        {
            var timer = new HitStopTimer(0.3f);
            timer.Request(0.1f);

            Assert.That(timer.Request(0.25f), Is.True);
            Assert.That(timer.Remaining, Is.EqualTo(0.25f));
        }

        [Test]
        public void Tick_Elapsed_ReturnsTrueOnceAndBecomesInactive()
        {
            var timer = new HitStopTimer(0.3f);
            timer.Request(0.1f);

            Assert.That(timer.Tick(0.05f), Is.False);
            Assert.That(timer.Tick(0.06f), Is.True);
            Assert.That(timer.IsActive, Is.False);
            Assert.That(timer.Tick(0.1f), Is.False);
        }

        [Test]
        public void Tick_Inactive_ReturnsFalse()
        {
            var timer = new HitStopTimer(0.3f);

            Assert.That(timer.Tick(0.1f), Is.False);
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        public void Tick_NegativeOrNaNDt_ThrowsArgumentOutOfRange(float dt)
        {
            var timer = new HitStopTimer(0.3f);

            Assert.Throws<ArgumentOutOfRangeException>(() => timer.Tick(dt));
        }

        [Test]
        public void Cancel_Active_ZeroesRemaining()
        {
            var timer = new HitStopTimer(0.3f);
            timer.Request(0.2f);

            timer.Cancel();

            Assert.That(timer.IsActive, Is.False);
            Assert.That(timer.Remaining, Is.EqualTo(0f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void Ctor_NonPositiveOrNaNMax_ThrowsArgumentOutOfRange(float max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HitStopTimer(max));
        }
    }
}
