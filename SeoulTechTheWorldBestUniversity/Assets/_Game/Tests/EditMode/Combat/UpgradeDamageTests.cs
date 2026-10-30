using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public sealed class UpgradeDamageTests
    {
        [TestCase(16, 0, 16)]
        [TestCase(16, 1, 17)]
        [TestCase(16, 5, 24)]
        [TestCase(16, 10, 32)]
        [TestCase(2, 4, 2)]
        [TestCase(2, 5, 3)]
        public void Apply_TenPercentPerLevel_AddsLinearBonusRoundedDown(int power, int level, int expected)
        {
            Assert.That(UpgradeDamage.Apply(power, level, 10), Is.EqualTo(expected));
        }

        [Test]
        public void Apply_ZeroPercent_KeepsPower()
        {
            Assert.That(UpgradeDamage.Apply(64, 7, 0), Is.EqualTo(64));
        }

        [Test]
        public void Apply_HugeValues_StopsAtIntMax()
        {
            Assert.That(UpgradeDamage.Apply(int.MaxValue, 1, 10), Is.EqualTo(int.MaxValue));
            Assert.That(UpgradeDamage.Apply(int.MaxValue, int.MaxValue, int.MaxValue), Is.EqualTo(int.MaxValue));
        }

        [TestCase(0, 0, 10)]
        [TestCase(1, -1, 10)]
        [TestCase(1, 0, -1)]
        public void Apply_InvalidArguments_Throws(int power, int level, int percent)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => UpgradeDamage.Apply(power, level, percent));
        }
    }
}
