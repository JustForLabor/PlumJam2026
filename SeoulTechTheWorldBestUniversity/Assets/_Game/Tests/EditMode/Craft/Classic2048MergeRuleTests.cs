using System;
using Game.Core;
using Game.Craft;
using NUnit.Framework;
using static Game.Tests.CraftTests.CraftTestUtil;

namespace Game.Tests.CraftTests
{
    public class Classic2048MergeRuleTests
    {
        private readonly Classic2048MergeRule _rule = new Classic2048MergeRule();

        // line[0] = 미는 방향 쪽 끝. moves: "From>To", m = 병합
        [TestCase("0,0,0,0", "0,0,0,0", "")]
        [TestCase("1,2,3,4", "1,2,3,4", "")]
        [TestCase("0,0,0,1", "1,0,0,0", "3>0")]
        [TestCase("1,0,1,0", "2,0,0,0", "0>0m,2>0m")]
        [TestCase("1,1,1,1", "2,2,0,0", "0>0m,1>0m,2>1m,3>1m")]
        [TestCase("1,1,2,0", "2,2,0,0", "0>0m,1>0m,2>1")]
        [TestCase("2,1,1,0", "2,2,0,0", "1>1m,2>1m")]
        [TestCase("0,2,2,2", "3,2,0,0", "1>0m,2>0m,3>1")]
        [TestCase("1,1,1,0", "2,1,0,0", "0>0m,1>0m,2>1")]
        public void Resolve_PatternTable_ReturnsExpectedLineAndMoves(string input, string expectedLine, string expectedMoves)
        {
            LineResult result = _rule.Resolve(Line(input), 0);

            Assert.That(LineText(result.Line), Is.EqualTo(expectedLine));
            Assert.That(MovesText(result.Moves), Is.EqualTo(expectedMoves));
        }

        [Test]
        public void Resolve_SameInputTwice_ReturnsSameResult()
        {
            TileData[] input = Line("1,1,2,2");

            LineResult a = _rule.Resolve(input, 0);
            LineResult b = _rule.Resolve(input, 0);

            Assert.That(a.Line, Is.EqualTo(b.Line));
            Assert.That(a.Moves, Is.EqualTo(b.Moves));
            Assert.That(LineText(input), Is.EqualTo("1,1,2,2"), "입력을 바꾸지 않아야 함");
        }

        [Test]
        public void Resolve_AtMaxLevel_KeepsTilesSeparate()
        {
            LineResult result = _rule.Resolve(Line("7,7,0"), 7);

            Assert.That(LineText(result.Line), Is.EqualTo("7,7,0"));
            Assert.That(result.Moves, Is.Empty);
        }

        [Test]
        public void Resolve_MaxLevelZero_MergesAboveLevelSeven()
        {
            LineResult result = _rule.Resolve(Line("7,7,0"), 0);

            Assert.That(LineText(result.Line), Is.EqualTo("8,0,0"));
        }

        [Test]
        public void Resolve_NullLine_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _rule.Resolve(null, 0));
        }

        [Test]
        public void Resolve_NegativeMaxLevel_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _rule.Resolve(Line("1,1"), -1));
        }
    }
}
