using System;
using Game.UI;
using NUnit.Framework;

namespace Game.Tests.UI
{
    public sealed class HeartDisplayRulesTests
    {
        [TestCase(0)]
        [TestCase(5)]
        [TestCase(10)]
        public void UseCount_UpToIconLimit_ReturnsFalse(int max)
        {
            Assert.That(HeartDisplayRules.UseCount(max), Is.False);
        }

        [TestCase(11)]
        [TestCase(25)]
        [TestCase(99)]
        public void UseCount_AboveIconLimit_ReturnsTrue(int max)
        {
            Assert.That(HeartDisplayRules.UseCount(max), Is.True);
        }

        [Test]
        public void UseCount_NegativeMax_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HeartDisplayRules.UseCount(-1));
        }

        [TestCase(18, 25, "× 18/25")]
        [TestCase(0, 11, "× 0/11")]
        [TestCase(99, 99, "× 99/99")]
        public void CountLabel_ValidValues_FormatsCurrentOverMax(int current, int max, string expected)
        {
            Assert.That(HeartDisplayRules.CountLabel(current, max), Is.EqualTo(expected));
        }

        [TestCase(-1, 10)]
        [TestCase(11, 10)]
        [TestCase(0, -1)]
        public void CountLabel_OutOfRange_Throws(int current, int max)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => HeartDisplayRules.CountLabel(current, max));
        }
    }
}
