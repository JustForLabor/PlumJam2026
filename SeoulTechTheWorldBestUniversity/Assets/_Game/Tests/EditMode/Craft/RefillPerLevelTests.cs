using System;
using Game.Craft;
using NUnit.Framework;

namespace Game.Tests.CraftTests
{
    // 10/5 T46: 리필 레벨당 블록 수를 SpawnRules 에셋 값으로 뺐다. 기본 1은 예전 규칙(기본 + 레벨)과 같다.
    public class RefillPerLevelTests
    {
        // ⓑ 레벨당 값 반영
        [TestCase(2, 0, 2, 2)] [TestCase(2, 1, 2, 4)] [TestCase(2, 3, 2, 8)] [TestCase(2, 5, 0, 2)] [TestCase(0, 4, 3, 12)]
        public void RefillAt_PerLevel(int baseRefill, int level, int perLevel, int expected)
            => Assert.That(CraftUpgradeRules.RefillAt(baseRefill, level, perLevel), Is.EqualTo(expected));

        [TestCase(2, 3, 2, 8)] [TestCase(2, 7, 2, 16)] [TestCase(2, 100, 3, 16)] [TestCase(2, int.MaxValue, int.MaxValue, 16)] [TestCase(2, 9, 0, 2)]
        public void RefillOnBoard_PerLevel_CapsAtCells(int baseRefill, int level, int perLevel, int expected)
            => Assert.That(CraftUpgradeRules.RefillOnBoard(baseRefill, level, new BoardRules(4, 4, 0), perLevel), Is.EqualTo(expected));

        // 기본값 1 = 예전 규칙(레벨 0~40 × 기본 0~5)
        [Test] public void DefaultPerLevel_SameAsOldRule()
        {
            Assert.That(CraftUpgradeRules.DefaultRefillPerLevel, Is.EqualTo(1));
            var board = new BoardRules(4, 4, 0);
            for (int b = 0; b <= 5; b++)
                for (int level = 0; level <= 40; level++)
                {
                    Assert.That(CraftUpgradeRules.RefillAt(b, level, 1), Is.EqualTo(b + level));
                    Assert.That(CraftUpgradeRules.RefillAt(b, level), Is.EqualTo(b + level));
                    Assert.That(CraftUpgradeRules.RefillOnBoard(b, level, board, 1), Is.EqualTo(Math.Min(16, b + level)));
                    Assert.That(CraftUpgradeRules.RefillOnBoard(b, level, board), Is.EqualTo(Math.Min(16, b + level)));
                }
        }

        [Test] public void NegativePerLevel_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CraftUpgradeRules.RefillAt(2, 1, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => CraftUpgradeRules.RefillOnBoard(2, 1, new BoardRules(4, 4, 0), -1));
        }

        [Test] public void RefillAt_Overflow_Throws()
            => Assert.Throws<ArgumentOutOfRangeException>(() => CraftUpgradeRules.RefillAt(2, int.MaxValue, 2));
    }
}
