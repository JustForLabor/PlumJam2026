using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.CoreTests
{
    public class HitRuleTests
    {
        [Test]
        public void Resolve_PowerEqualsHp_KillsWithNoOverflow()
        {
            HitResult result = HitRule.Resolve(16, 16);

            Assert.That(result.Killed, Is.True);
            Assert.That(result.Damage, Is.EqualTo(16));
            Assert.That(result.Overflow, Is.EqualTo(0));
        }

        [Test]
        public void Resolve_PowerAboveHp_KillsWithOverflow()
        {
            HitResult result = HitRule.Resolve(64, 32);

            Assert.That(result.Killed, Is.True);
            Assert.That(result.Damage, Is.EqualTo(32));
            Assert.That(result.Overflow, Is.EqualTo(32));
        }

        [Test]
        public void Resolve_PowerBelowHp_DealsHalfPower()
        {
            HitResult result = HitRule.Resolve(8, 32);

            Assert.That(result.Killed, Is.False);
            Assert.That(result.Damage, Is.EqualTo(4));
            Assert.That(result.Overflow, Is.EqualTo(0));
        }

        [Test]
        public void Resolve_PowerOneBelowHp_DealsAtLeastOne()
        {
            HitResult result = HitRule.Resolve(1, 5);

            Assert.That(result.Killed, Is.False);
            Assert.That(result.Damage, Is.EqualTo(1));
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(100)]
        public void Resolve_PowerJustBelowHp_NeverKills(int hp)
        {
            HitResult result = HitRule.Resolve(hp - 1, hp);

            Assert.That(result.Killed, Is.False);
            Assert.That(result.Damage, Is.LessThan(hp));
        }

        [TestCase(7, 32, 3)]
        [TestCase(3, 10, 1)]
        [TestCase(31, 64, 15)]
        public void Resolve_OddPowerBelowHp_FloorsHalf(int power, int hp, int expectedDamage)
        {
            HitResult result = HitRule.Resolve(power, hp);

            Assert.That(result.Killed, Is.False);
            Assert.That(result.Damage, Is.EqualTo(expectedDamage));
        }

        [Test]
        public void Resolve_PowerBelowHp_NeverKills()
        {
            // 범위 전수: 1 ≤ power < hp ≤ 200이면 처치 못 하고, 깎는 양은 max(1, power / 2) < hp, 초과분 없음.
            for (int hp = 2; hp <= 200; hp++)
            {
                for (int power = 1; power < hp; power++)
                {
                    HitResult result = HitRule.Resolve(power, hp);
                    Assert.That(result.Killed, Is.False, $"power {power}, hp {hp}");
                    Assert.That(result.Damage, Is.EqualTo(Math.Max(1, power / 2)).And.LessThan(hp), $"power {power}, hp {hp}");
                    Assert.That(result.Overflow, Is.EqualTo(0), $"power {power}, hp {hp}");
                }
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Resolve_PowerBelowOne_ThrowsArgumentOutOfRange(int power)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HitRule.Resolve(power, 10));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Resolve_HpBelowOne_ThrowsArgumentOutOfRange(int hp)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HitRule.Resolve(10, hp));
        }
    }
}
