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
