using System;
using Game.Craft;
using NUnit.Framework;

namespace Game.Tests.CraftTests
{
    public class SpawnLevelBonusTests
    {
        [Test]
        public void WithLevelBonus_One_RaisesEachLevelAndKeepsWeights()
        {
            var rules = new SpawnRules();

            SpawnRules raised = rules.WithLevelBonus(1, 0);

            Assert.That(raised.Levels[0].Level, Is.EqualTo(2));
            Assert.That(raised.Levels[0].Weight, Is.EqualTo(90));
            Assert.That(raised.Levels[1].Level, Is.EqualTo(3));
            Assert.That(raised.Levels[1].Weight, Is.EqualTo(10));
        }

        [Test]
        public void WithLevelBonus_Any_LeavesOriginalUnchanged()
        {
            var rules = new SpawnRules();

            rules.WithLevelBonus(2, 0);

            Assert.That(rules.Levels[0].Level, Is.EqualTo(1));
            Assert.That(rules.Levels[1].Level, Is.EqualTo(2));
        }

        [Test]
        public void WithLevelBonus_Zero_ReturnsEqualCopy()
        {
            var rules = new SpawnRules { EmptyRefillCount = 3 };

            SpawnRules copy = rules.WithLevelBonus(0, 0);

            Assert.That(copy, Is.Not.SameAs(rules));
            Assert.That(copy.Levels, Is.EqualTo(rules.Levels));
            Assert.That(copy.EmptyRefillCount, Is.EqualTo(3));
        }

        [Test]
        public void WithLevelBonus_AboveMaxLevel_StopsAtMaxLevel()
        {
            SpawnRules raised = new SpawnRules().WithLevelBonus(5, 4);

            Assert.That(raised.Levels[0].Level, Is.EqualTo(4));
            Assert.That(raised.Levels[1].Level, Is.EqualTo(4));
            Assert.DoesNotThrow(() => raised.Validate(4));
        }

        [Test]
        public void WithLevelBonus_HugeBonus_StopsAtIntMax()
        {
            SpawnRules raised = new SpawnRules().WithLevelBonus(int.MaxValue, 0);

            Assert.That(raised.Levels[1].Level, Is.EqualTo(int.MaxValue));
        }

        [TestCase(-1, 0)]
        [TestCase(1, -1)]
        public void WithLevelBonus_NegativeArguments_Throws(int bonus, int maxLevel)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SpawnRules().WithLevelBonus(bonus, maxLevel));
        }

        [Test]
        public void WithLevelBonus_NullLevels_Throws()
        {
            var rules = new SpawnRules { Levels = null };

            Assert.Throws<ArgumentException>(() => rules.WithLevelBonus(1, 0));
        }
    }
}
