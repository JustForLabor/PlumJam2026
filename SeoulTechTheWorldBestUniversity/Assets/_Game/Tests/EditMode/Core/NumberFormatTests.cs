using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.CoreTests
{
    public class NumberFormatTests
    {
        [TestCase(0, "0")]
        [TestCase(7, "7")]
        [TestCase(9999, "9999")]
        public void Compact_Below10000_ReturnsRaw(int value, string expected)
        {
            Assert.That(NumberFormat.Compact(value), Is.EqualTo(expected));
        }

        [Test]
        public void Compact_12345_Returns12Point3K()
        {
            Assert.That(NumberFormat.Compact(12345), Is.EqualTo("12.3K"));
        }

        [TestCase(19999, "19.9K")]
        [TestCase(999999, "999.9K")]
        [TestCase(1999999, "1.9M")]
        public void Compact_Fraction_TruncatesInsteadOfRounding(int value, string expected)
        {
            Assert.That(NumberFormat.Compact(value), Is.EqualTo(expected));
        }

        [TestCase(10000, "10K")]
        [TestCase(10099, "10K")]
        [TestCase(250000, "250K")]
        public void Compact_ExactThousands_OmitsDecimal(int value, string expected)
        {
            Assert.That(NumberFormat.Compact(value), Is.EqualTo(expected));
        }

        [TestCase(1000000, "1M")]
        [TestCase(1500000, "1.5M")]
        [TestCase(999999999, "999.9M")]
        public void Compact_Millions_ReturnsM(int value, string expected)
        {
            Assert.That(NumberFormat.Compact(value), Is.EqualTo(expected));
        }

        [TestCase(1000000000, "1B")]
        [TestCase(int.MaxValue, "2.1B")]
        public void Compact_Billions_ReturnsB(int value, string expected)
        {
            Assert.That(NumberFormat.Compact(value), Is.EqualTo(expected));
        }

        [TestCase(-1)]
        [TestCase(int.MinValue)]
        public void Compact_Negative_ThrowsArgumentOutOfRange(int value)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => NumberFormat.Compact(value));
        }
    }
}
