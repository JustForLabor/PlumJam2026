using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class FireCooldownTests
    {
        [Test]
        public void Ctor_Valid_StartsRestarted()
        {
            var cooldown = new FireCooldown(0.5f);

            Assert.That(cooldown.MinManualInterval, Is.EqualTo(0.5f));
            Assert.That(cooldown.CanFireNow, Is.True);
        }

        [TestCase(-0.25f)]
        [TestCase(float.NaN)]
        public void Ctor_NegativeOrNaN_ThrowsArgumentOutOfRange(float minManual)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FireCooldown(minManual));
        }

        [Test]
        public void Tick_LongTime_NeverFiresByItself()
        {
            var cooldown = new FireCooldown(0.5f);
            cooldown.TryFireNow();

            cooldown.Tick(100f);

            // 자동 발사가 없으므로 시간이 아무리 지나도 Reset되지 않고 발사 가능 상태로 남는다.
            Assert.That(cooldown.CanFireNow, Is.True);
            Assert.That(cooldown.TryFireNow(), Is.True);
        }

        [TestCase(-0.5f)]
        [TestCase(float.NaN)]
        public void Tick_NegativeOrNaNDt_ThrowsArgumentOutOfRange(float dt)
        {
            var cooldown = new FireCooldown(0.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => cooldown.Tick(dt));
        }

        [Test]
        public void CanFireNow_RightAfterReset_IsFalse()
        {
            var cooldown = new FireCooldown(0.5f);

            cooldown.Reset();

            Assert.That(cooldown.CanFireNow, Is.False);
        }

        [Test]
        public void CanFireNow_AfterMinInterval_IsTrue()
        {
            var cooldown = new FireCooldown(0.5f);
            cooldown.Reset();

            cooldown.Tick(0.25f);
            Assert.That(cooldown.CanFireNow, Is.False);
            cooldown.Tick(0.25f);
            Assert.That(cooldown.CanFireNow, Is.True);
        }

        [Test]
        public void CanFireNow_ZeroMinInterval_TrueRightAfterReset()
        {
            var cooldown = new FireCooldown(0f);

            cooldown.Reset();

            Assert.That(cooldown.CanFireNow, Is.True);
        }

        [Test]
        public void Restart_AfterFire_CanFireNowIsTrue()
        {
            var cooldown = new FireCooldown(0.5f);
            cooldown.TryFireNow();

            cooldown.Restart();

            Assert.That(cooldown.CanFireNow, Is.True);
        }

        [Test]
        public void TryFireNow_RightAfterRestart_ReturnsTrue()
        {
            var cooldown = new FireCooldown(0.5f);

            Assert.That(cooldown.TryFireNow(), Is.True);
            Assert.That(cooldown.CanFireNow, Is.False);
        }

        [Test]
        public void TryFireNow_BeforeMinInterval_ReturnsFalseAndKeepsElapsed()
        {
            var cooldown = new FireCooldown(0.5f);
            cooldown.Reset();
            cooldown.Tick(0.25f);

            Assert.That(cooldown.TryFireNow(), Is.False);
            // 무시된 연타는 경과 시간을 지우지 않는다: 나머지 0.25초만 지나면 가능.
            cooldown.Tick(0.25f);
            Assert.That(cooldown.TryFireNow(), Is.True);
        }

        [Test]
        public void TryFireNow_AfterMinInterval_ReturnsTrueAndResets()
        {
            var cooldown = new FireCooldown(0.5f);
            cooldown.Reset();
            cooldown.Tick(0.75f);

            Assert.That(cooldown.TryFireNow(), Is.True);
            Assert.That(cooldown.CanFireNow, Is.False);
        }

        [Test]
        public void MinManualInterval_Negative_ThrowsArgumentOutOfRange()
        {
            var cooldown = new FireCooldown(0.5f);

            Assert.Throws<ArgumentOutOfRangeException>(() => cooldown.MinManualInterval = -0.1f);
        }
    }
}
