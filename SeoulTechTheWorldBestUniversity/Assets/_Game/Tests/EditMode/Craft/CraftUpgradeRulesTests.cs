using System;
using Game.Craft;
using NUnit.Framework;

namespace Game.Tests.CraftTests
{
    public class CraftUpgradeRulesTests
    {
        [Test]
        public void BoardAt_LevelZero_KeepsBaseSize()
        {
            BoardRules board = CraftUpgradeRules.BoardAt(new BoardRules(4, 4, 0), 0);

            Assert.That(board.Width, Is.EqualTo(4));
            Assert.That(board.Height, Is.EqualTo(4));
        }

        [TestCase(1, 5)]
        [TestCase(2, 6)]
        public void BoardAt_Level_AddsLevelToEachSide(int level, int expected)
        {
            BoardRules board = CraftUpgradeRules.BoardAt(new BoardRules(4, 4, 0), level);

            Assert.That(board.Width, Is.EqualTo(expected));
            Assert.That(board.Height, Is.EqualTo(expected));
        }

        [Test]
        public void BoardAt_KeepsMaxLevel()
        {
            Assert.That(CraftUpgradeRules.BoardAt(new BoardRules(4, 4, 11), 2).MaxLevel, Is.EqualTo(11));
        }

        [TestCase(-1)]
        [TestCase(int.MaxValue)]
        public void BoardAt_InvalidLevel_ThrowsArgumentOutOfRange(int level)
        {
            Assert.That(() => CraftUpgradeRules.BoardAt(new BoardRules(4, 4, 0), level), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void BoardAt_NullBase_ThrowsArgumentNull()
        {
            Assert.That(() => CraftUpgradeRules.BoardAt(null, 1), Throws.TypeOf<ArgumentNullException>());
        }

        [TestCase(2, 0, 2)]
        [TestCase(2, 1, 3)]
        [TestCase(2, 2, 4)]
        [TestCase(0, 2, 2)]
        public void RefillAt_Level_AddsLevel(int baseRefill, int level, int expected)
        {
            Assert.That(CraftUpgradeRules.RefillAt(baseRefill, level), Is.EqualTo(expected));
        }

        [TestCase(-1, 0)]
        [TestCase(2, -1)]
        [TestCase(2, int.MaxValue)]
        public void RefillAt_InvalidInput_ThrowsArgumentOutOfRange(int baseRefill, int level)
        {
            Assert.That(() => CraftUpgradeRules.RefillAt(baseRefill, level), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [TestCase(2, 0, 2)]
        [TestCase(2, 3, 5)]
        [TestCase(2, 14, 16)]           // 4×4 = 16칸에 딱 맞음
        [TestCase(2, 100, 16)]          // 칸 수에서 멈춤
        [TestCase(2, int.MaxValue, 16)] // 넘침 없이 칸 수
        public void RefillOnBoard_Level_AddsLevelUpToCellCount(int baseRefill, int level, int expected)
        {
            Assert.That(CraftUpgradeRules.RefillOnBoard(baseRefill, level, new BoardRules(4, 4, 0)), Is.EqualTo(expected));
        }

        [TestCase(-1, 0)]
        [TestCase(2, -1)]
        public void RefillOnBoard_NegativeInput_ThrowsArgumentOutOfRange(int baseRefill, int level)
        {
            Assert.That(() => CraftUpgradeRules.RefillOnBoard(baseRefill, level, new BoardRules(4, 4, 0)), Throws.TypeOf<ArgumentOutOfRangeException>());
        }

        [Test]
        public void RefillOnBoard_NullBoard_ThrowsArgumentNull()
        {
            Assert.That(() => CraftUpgradeRules.RefillOnBoard(2, 1, null), Throws.TypeOf<ArgumentNullException>());
        }
    }
}
