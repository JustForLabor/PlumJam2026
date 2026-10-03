using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class DamageCalculatorTests
    {
        private static readonly int[] DefaultTable = { 1, 2, 4, 8, 16, 32, 64 };

        [TestCase(1, 3)]
        [TestCase(2, 6)]
        [TestCase(3, 12)]
        [TestCase(4, 24)]
        [TestCase(5, 48)]
        [TestCase(6, 96)]
        [TestCase(7, 192)]
        public void Calculate_DefaultTable_ReturnsBaseTimesMultiplier(int level, int expected)
        {
            var calc = new DamageCalculator(DefaultTable);

            Assert.That(calc.Calculate(3, level), Is.EqualTo(expected));
        }

        [Test]
        public void Calculate_UpgradedBaseDamage_ScalesEveryLevel()
        {
            var calc = new DamageCalculator(DefaultTable);

            for (int level = 1; level <= 10; level++)
                Assert.That(calc.Calculate(5, level), Is.EqualTo(5 * calc.Calculate(1, level)), $"level {level}");
        }

        [TestCase(8, 128)]
        [TestCase(9, 256)]
        public void Calculate_LevelAboveTable_DoublesFromLastEntry(int level, int expected)
        {
            var calc = new DamageCalculator(DefaultTable);

            Assert.That(calc.Calculate(1, level), Is.EqualTo(expected));
        }

        [Test]
        public void Calculate_ResultExceedsInt_SaturatesToIntMaxValue()
        {
            var calc = new DamageCalculator(DefaultTable);

            Assert.That(calc.Calculate(1, 31), Is.EqualTo(1 << 30));
            Assert.That(calc.Calculate(1, 32), Is.EqualTo(int.MaxValue));
            Assert.That(calc.Calculate(int.MaxValue, 2), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void Calculate_ExponentAtLeast31_SaturatesWithoutOverflow()
        {
            var calc = new DamageCalculator(DefaultTable);

            Assert.That(calc.Calculate(1, 7 + 31), Is.EqualTo(int.MaxValue));
            Assert.That(calc.Calculate(1, 7 + 64), Is.EqualTo(int.MaxValue));
        }

        [Test]
        public void Calculate_IntMaxLevel_SaturatesWithoutException()
        {
            var calc = new DamageCalculator(DefaultTable);

            Assert.That(calc.Calculate(int.MaxValue, int.MaxValue), Is.EqualTo(int.MaxValue));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Calculate_LevelBelowOne_ThrowsArgumentOutOfRange(int level)
        {
            var calc = new DamageCalculator(DefaultTable);

            Assert.Throws<ArgumentOutOfRangeException>(() => calc.Calculate(1, level));
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void Calculate_NonPositiveBaseDamage_ThrowsArgumentOutOfRange(int baseDamage)
        {
            var calc = new DamageCalculator(DefaultTable);

            Assert.Throws<ArgumentOutOfRangeException>(() => calc.Calculate(baseDamage, 1));
        }

        [Test]
        public void MaxExactLevel_DefaultTableBaseOne_Returns31()
        {
            Assert.That(new DamageCalculator(DefaultTable).MaxExactLevel(1), Is.EqualTo(31));
        }

        [Test]
        public void MaxExactLevel_LargerBase_IsLower()
        {
            var calc = new DamageCalculator(DefaultTable);

            Assert.That(calc.MaxExactLevel(2), Is.EqualTo(30));
            Assert.That(calc.MaxExactLevel(int.MaxValue), Is.EqualTo(1));
        }

        [Test]
        public void MaxExactLevel_NonPositiveBaseDamage_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DamageCalculator(DefaultTable).MaxExactLevel(0));
        }

        [Test]
        public void Ctor_NullTable_ThrowsArgumentNull()
        {
            Assert.Throws<ArgumentNullException>(() => new DamageCalculator(null));
        }

        [Test]
        public void Ctor_EmptyTable_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => new DamageCalculator(new int[0]));
        }

        [Test]
        public void Ctor_NonPositiveMultiplier_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => new DamageCalculator(new[] { 1, 0, 4 }));
            Assert.Throws<ArgumentException>(() => new DamageCalculator(new[] { -2 }));
        }

        [Test]
        public void Ctor_SourceArrayMutatedLater_DoesNotChangeResult()
        {
            var table = new[] { 1, 2, 4 };
            var calc = new DamageCalculator(table);

            table[1] = 100;

            Assert.That(calc.Calculate(1, 2), Is.EqualTo(2));
            Assert.That(calc.TableLength, Is.EqualTo(3));
        }
    }
}
