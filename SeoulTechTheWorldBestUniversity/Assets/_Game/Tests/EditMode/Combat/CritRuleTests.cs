using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class CritRuleTests
    {
        [TestCase(0, 0.05f, 0f)]
        [TestCase(1, 0.05f, 0.05f)]
        [TestCase(5, 0.05f, 0.25f)]
        [TestCase(30, 0.05f, 1f)]
        [TestCase(3, 0f, 0f)]
        public void ChanceAt_LevelTimesPerLevel_ClampedToOne(int level, float perLevel, float expected)
        {
            Assert.That(CritRule.ChanceAt(level, perLevel), Is.EqualTo(expected).Within(1e-6f));
        }

        [Test]
        public void ChanceAt_NegativeLevel_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CritRule.ChanceAt(-1, 0.05f));
        }

        [TestCase(-0.01f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void ChanceAt_InvalidPerLevel_ThrowsArgumentOutOfRange(float perLevel)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CritRule.ChanceAt(1, perLevel));
        }

        [Test]
        public void Roll_ZeroChance_NeverCrits()
        {
            var random = new Random(1);
            for (int i = 0; i < 1000; i++) Assert.That(CritRule.Roll(0f, random), Is.False);
        }

        [Test]
        public void Roll_FullChance_AlwaysCrits()
        {
            var random = new Random(1);
            for (int i = 0; i < 1000; i++) Assert.That(CritRule.Roll(1f, random), Is.True);
        }

        [Test]
        public void Roll_QuarterChance_MatchesSameSeedDraws()
        {
            // 판정 = NextDouble() < chance. 같은 시드의 난수열로 기대값을 만들어 비교한다(결정적).
            var random = new Random(42);
            var reference = new Random(42);
            int crits = 0;
            for (int i = 0; i < 4000; i++)
            {
                bool expected = reference.NextDouble() < 0.25;
                bool actual = CritRule.Roll(0.25f, random);
                Assert.That(actual, Is.EqualTo(expected), "판정 " + i);
                if (actual) crits++;
            }
            Assert.That(crits, Is.InRange(900, 1100), "25% 근처");
        }

        [TestCase(-0.1f)]
        [TestCase(1.1f)]
        [TestCase(float.NaN)]
        public void Roll_ChanceOutOfRange_ThrowsArgumentOutOfRange(float chance)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CritRule.Roll(chance, new Random(1)));
        }

        [Test]
        public void Roll_NullRandom_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => CritRule.Roll(0.25f, null));
        }

        [TestCase(4, 2, 8)]
        [TestCase(1, 1, 1)]
        [TestCase(7, 3, 21)]
        public void Apply_MultipliesPower(int power, int multiplier, int expected)
        {
            Assert.That(CritRule.Apply(power, multiplier), Is.EqualTo(expected));
        }

        [Test]
        public void Apply_Overflow_SaturatesToIntMaxValue()
        {
            Assert.That(CritRule.Apply(int.MaxValue / 2 + 1, 2), Is.EqualTo(int.MaxValue));
        }

        [TestCase(0, 2)]
        [TestCase(4, 0)]
        [TestCase(-1, 2)]
        public void Apply_PowerOrMultiplierBelowOne_ThrowsArgumentOutOfRange(int power, int multiplier)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CritRule.Apply(power, multiplier));
        }
    }
}
