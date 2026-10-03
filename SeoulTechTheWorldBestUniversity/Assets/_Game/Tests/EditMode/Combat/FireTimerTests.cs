using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class FireTimerTests
    {
        [Test]
        public void Ctor_Valid_StartsRestarted()
        {
            var timer = new FireTimer(2f, 0.5f);

            Assert.That(timer.Remaining, Is.EqualTo(2f));
            Assert.That(timer.CanFireNow, Is.True);
        }

        [TestCase(0f, 0.5f)]
        [TestCase(-1f, 0.5f)]
        [TestCase(float.NaN, 0.5f)]
        [TestCase(2f, -0.25f)]
        [TestCase(2f, float.NaN)]
        public void Ctor_InvalidArguments_ThrowsArgumentOutOfRange(float interval, float minManual)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FireTimer(interval, minManual));
        }

        [Test]
        public void Tick_BeforeInterval_ReturnsFalse()
        {
            var timer = new FireTimer(2f, 0.5f);

            Assert.That(timer.Tick(1.5f), Is.False);
            Assert.That(timer.Remaining, Is.EqualTo(0.5f));
        }

        [Test]
        public void Tick_IntervalElapsed_ReturnsTrueAndRestarts()
        {
            var timer = new FireTimer(2f, 0.5f);
            timer.Tick(1.5f);

            Assert.That(timer.Tick(0.5f), Is.True);
            Assert.That(timer.Remaining, Is.EqualTo(2f));
        }

        [Test]
        public void Tick_LargeDt_FiresAtMostOnce()
        {
            var timer = new FireTimer(2f, 0.5f);

            Assert.That(timer.Tick(10f), Is.True);
            Assert.That(timer.Remaining, Is.EqualTo(2f));
            Assert.That(timer.Tick(0f), Is.False);
        }

        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        public void Tick_NegativeOrNaNDt_ThrowsArgumentOutOfRange(float dt)
        {
            var timer = new FireTimer(2f, 0.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => timer.Tick(dt));
        }

        [Test]
        public void CanFireNow_RightAfterReset_IsFalse()
        {
            var timer = new FireTimer(2f, 0.5f);

            timer.Reset();

            Assert.That(timer.CanFireNow, Is.False);
        }

        [Test]
        public void CanFireNow_AfterMinInterval_IsTrue()
        {
            var timer = new FireTimer(2f, 0.5f);
            timer.Reset();

            timer.Tick(0.25f);
            Assert.That(timer.CanFireNow, Is.False);
            timer.Tick(0.25f);
            Assert.That(timer.CanFireNow, Is.True);
        }

        [Test]
        public void Restart_AfterFire_CanFireNowIsTrueAndRemainingFull()
        {
            var timer = new FireTimer(2f, 0.5f);
            timer.Tick(1f);
            timer.TryFireNow();

            timer.Restart();

            Assert.That(timer.CanFireNow, Is.True);
            Assert.That(timer.Remaining, Is.EqualTo(2f));
        }

        [Test]
        public void TryFireNow_RightAfterRestart_ReturnsTrue()
        {
            var timer = new FireTimer(2f, 0.5f);

            Assert.That(timer.TryFireNow(), Is.True);
            Assert.That(timer.CanFireNow, Is.False);
        }

        [Test]
        public void TryFireNow_BeforeMinInterval_ReturnsFalseAndKeepsRemaining()
        {
            var timer = new FireTimer(2f, 0.5f);
            timer.Reset();
            timer.Tick(0.25f);

            Assert.That(timer.TryFireNow(), Is.False);
            Assert.That(timer.Remaining, Is.EqualTo(1.75f));
        }

        [Test]
        public void TryFireNow_AfterMinInterval_ReturnsTrueAndResetsRemaining()
        {
            var timer = new FireTimer(2f, 0.5f);
            timer.Reset();
            timer.Tick(0.75f);

            Assert.That(timer.TryFireNow(), Is.True);
            Assert.That(timer.Remaining, Is.EqualTo(2f));
        }

        [Test]
        public void TryFireNow_AfterAutoFire_ReturnsFalseUntilMinInterval()
        {
            var timer = new FireTimer(2f, 0.5f);
            timer.Tick(2f);

            Assert.That(timer.TryFireNow(), Is.False);
            timer.Tick(0.5f);
            Assert.That(timer.TryFireNow(), Is.True);
        }

        [Test]
        public void Reset_Midway_RestoresFullInterval()
        {
            var timer = new FireTimer(2f, 0.5f);
            timer.Tick(1.25f);

            timer.Reset();

            Assert.That(timer.Remaining, Is.EqualTo(2f));
        }

        [Test]
        public void Interval_ShortenedBelowRemaining_ClampsRemaining()
        {
            var timer = new FireTimer(2f, 0.5f);
            timer.Tick(0.5f);

            timer.Interval = 1f;

            Assert.That(timer.Remaining, Is.EqualTo(1f));
        }

        [Test]
        public void Interval_Lengthened_KeepsRemaining()
        {
            var timer = new FireTimer(2f, 0.5f);
            timer.Tick(0.5f);

            timer.Interval = 4f;

            Assert.That(timer.Remaining, Is.EqualTo(1.5f));
            timer.Tick(1.5f);
            Assert.That(timer.Remaining, Is.EqualTo(4f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void Interval_NonPositiveOrNaN_ThrowsArgumentOutOfRange(float value)
        {
            var timer = new FireTimer(2f, 0.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => timer.Interval = value);
        }

        [Test]
        public void MinManualInterval_Negative_ThrowsArgumentOutOfRange()
        {
            var timer = new FireTimer(2f, 0.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => timer.MinManualInterval = -0.1f);
        }
    }
}
