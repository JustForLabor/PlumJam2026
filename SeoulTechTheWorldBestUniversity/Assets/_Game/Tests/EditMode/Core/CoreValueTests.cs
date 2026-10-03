using System;
using Game.Core;
using NUnit.Framework;

namespace Game.Tests.CoreTests
{
    public class CoreValueTests
    {
        [Test]
        public void TileData_NegativeLevel_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TileData(-1));
        }

        [Test]
        public void TileData_Empty_IsEmptyWithLevelZero()
        {
            Assert.That(TileData.Empty.IsEmpty, Is.True);
            Assert.That(TileData.Empty.Level, Is.EqualTo(0));
            Assert.That(new TileData(0), Is.EqualTo(TileData.Empty));
        }

        [Test]
        public void TileData_SameLevelAndKind_AreEqual()
        {
            var a = new TileData(3);
            var b = new TileData(3, TileKind.Normal);

            Assert.That(a == b, Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
        }

        [Test]
        public void TileData_DifferentLevel_AreNotEqual()
        {
            Assert.That(new TileData(2) != new TileData(3), Is.True);
        }

        [Test]
        public void Cell_SameCoordinates_AreEqualWithSameHash()
        {
            var a = new Cell(1, 2);
            var b = new Cell(1, 2);

            Assert.That(a == b, Is.True);
            Assert.That(a.GetHashCode(), Is.EqualTo(b.GetHashCode()));
        }

        [Test]
        public void Cell_SwappedCoordinates_AreNotEqual()
        {
            Assert.That(new Cell(1, 2) != new Cell(2, 1), Is.True);
        }

        [Test]
        public void RoundResult_Ctor_StoresValuesInOrder()
        {
            var result = new RoundResult(5, 42, 17, 93.5f);

            Assert.That(result.Wave, Is.EqualTo(5));
            Assert.That(result.Kills, Is.EqualTo(42));
            Assert.That(result.Currency, Is.EqualTo(17));
            Assert.That(result.Seconds, Is.EqualTo(93.5f));
        }

        [Test]
        public void RoundResult_NegativeKills_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new RoundResult(1, -1, 0, 0f));
        }
    }
}
