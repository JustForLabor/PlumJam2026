using System;
using Game.Combat;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class MissileHitTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void Resolve_DeadTargetDefaultResult_RetargetsWithSamePower(bool carryOverEnabled)
        {
            // 이미 죽은 적의 ReceiveHit은 default(Damage 0)를 돌려준다.
            MissileHitOutcome outcome = MissileHit.Resolve(carryOverEnabled, 8, default(HitResult), out int nextPower);

            Assert.That(outcome, Is.EqualTo(MissileHitOutcome.Retarget));
            Assert.That(nextPower, Is.EqualTo(8));
        }

        [Test]
        public void Resolve_KilledWithOverflowAndCarryOver_CarriesOverflow()
        {
            MissileHitOutcome outcome = MissileHit.Resolve(true, 64, HitRule.Resolve(64, 24), out int nextPower);

            Assert.That(outcome, Is.EqualTo(MissileHitOutcome.CarryOver));
            Assert.That(nextPower, Is.EqualTo(40));
        }

        [Test]
        public void Resolve_KilledWithOverflowWithoutCarryOver_Expires()
        {
            MissileHitOutcome outcome = MissileHit.Resolve(false, 64, HitRule.Resolve(64, 24), out int nextPower);

            Assert.That(outcome, Is.EqualTo(MissileHitOutcome.Expire));
            Assert.That(nextPower, Is.EqualTo(0));
        }

        [Test]
        public void Resolve_KilledExactly_ExpiresEvenWithCarryOver()
        {
            MissileHitOutcome outcome = MissileHit.Resolve(true, 16, HitRule.Resolve(16, 16), out int nextPower);

            Assert.That(outcome, Is.EqualTo(MissileHitOutcome.Expire));
            Assert.That(nextPower, Is.EqualTo(0));
        }

        [TestCase(8, 32)]
        [TestCase(1, 5)]
        public void Resolve_NotKilled_ExpiresEvenWithCarryOver(int power, int hp)
        {
            MissileHitOutcome outcome = MissileHit.Resolve(true, power, HitRule.Resolve(power, hp), out int nextPower);

            Assert.That(outcome, Is.EqualTo(MissileHitOutcome.Expire));
            Assert.That(nextPower, Is.EqualTo(0));
        }

        [Test]
        public void Resolve_ChainedCarryOver_EndsWhenOverflowRunsOut()
        {
            // 위력 100으로 HP 30·50·40을 차례로 맞히면 30 → 50 처치 후 남은 20이 40을 반감(10)하고 소멸.
            int power = 100;
            Assert.That(MissileHit.Resolve(true, power, HitRule.Resolve(power, 30), out power), Is.EqualTo(MissileHitOutcome.CarryOver));
            Assert.That(MissileHit.Resolve(true, power, HitRule.Resolve(power, 50), out power), Is.EqualTo(MissileHitOutcome.CarryOver));
            Assert.That(power, Is.EqualTo(20));
            Assert.That(MissileHit.Resolve(true, power, HitRule.Resolve(power, 40), out power), Is.EqualTo(MissileHitOutcome.Expire));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Resolve_PowerBelowOne_ThrowsArgumentOutOfRange(int power)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MissileHit.Resolve(true, power, default(HitResult), out _));
        }
    }
}
