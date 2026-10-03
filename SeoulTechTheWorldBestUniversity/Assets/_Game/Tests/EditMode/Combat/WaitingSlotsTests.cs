using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class WaitingSlotsTests
    {
        [TestCase(1, 0, 1, 1)]
        [TestCase(1, 1, 1, 2)]
        [TestCase(1, 3, 1, 4)]
        [TestCase(2, 3, 2, 8)]
        [TestCase(1, 3, 0, 1)]
        public void CapacityAt_BasePlusLevelTimesPerLevel(int baseCapacity, int level, int perLevel, int expected)
        {
            Assert.That(WaitingSlots.CapacityAt(baseCapacity, level, perLevel), Is.EqualTo(expected));
        }

        [Test]
        public void CapacityAt_UnlimitedBase_StaysUnlimited()
        {
            Assert.That(WaitingSlots.CapacityAt(0, 3, 1), Is.EqualTo(0));
        }

        [Test]
        public void CapacityAt_Overflow_SaturatesToIntMaxValue()
        {
            Assert.That(WaitingSlots.CapacityAt(int.MaxValue - 1, 2, 1), Is.EqualTo(int.MaxValue));
        }

        [TestCase(-1, 0, 1)]
        [TestCase(1, -1, 1)]
        [TestCase(1, 1, -1)]
        public void CapacityAt_Negative_ThrowsArgumentOutOfRange(int baseCapacity, int level, int perLevel)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WaitingSlots.CapacityAt(baseCapacity, level, perLevel));
        }

        [TestCase(-0.01f)]
        [TestCase(-1000f)]
        public void VisibleCount_NegativeHeight_ReturnsZero(float availableHeight)
        {
            // 음수 = 슬롯 0부터 방어선 위라 공간이 없다(정상).
            Assert.That(WaitingSlots.VisibleCount(availableHeight, 0.35f, 4), Is.EqualTo(0));
        }

        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void VisibleCount_NaNOrInfiniteHeight_ThrowsArgumentOutOfRange(float availableHeight)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WaitingSlots.VisibleCount(availableHeight, 0.35f, 4));
        }

        [TestCase(0f, 1)]
        [TestCase(0.34f, 1)]
        [TestCase(0.35f, 2)]
        [TestCase(0.69f, 2)]
        [TestCase(0.7f, 3)]
        public void VisibleCount_HeightInRange_CountsSlotZeroPlusFittingSteps(float availableHeight, int expected)
        {
            Assert.That(WaitingSlots.VisibleCount(availableHeight, 0.35f, 10), Is.EqualTo(expected));
        }

        [TestCase(4)]
        [TestCase(0)]
        public void VisibleCount_MoreRoomThanViews_ClampsToViews(int capacityOfViews)
        {
            Assert.That(WaitingSlots.VisibleCount(100f, 0.35f, capacityOfViews), Is.EqualTo(capacityOfViews));
        }

        [Test]
        public void VisibleCount_ZeroSpacing_ReturnsOne()
        {
            // 간격 0 = 모든 슬롯이 같은 자리(정상).
            Assert.That(WaitingSlots.VisibleCount(5f, 0f, 3), Is.EqualTo(1));
        }

        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        [TestCase(float.NegativeInfinity)]
        public void VisibleCount_NegativeNaNOrInfiniteSpacing_ThrowsArgumentOutOfRange(float spacing)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WaitingSlots.VisibleCount(5f, spacing, 3));
        }

        [Test]
        public void VisibleCount_InvalidSpacingWithNoRoom_StillThrows()
        {
            // 공간이 없어(높이 음수) 답이 0이어도 잘못된 간격은 숨기지 않는다.
            Assert.Throws<ArgumentOutOfRangeException>(() => WaitingSlots.VisibleCount(-1f, float.NaN, 3));
        }

        [Test]
        public void VisibleCount_TinySpacing_ClampsWithoutOverflow()
        {
            Assert.That(WaitingSlots.VisibleCount(1e6f, 1e-30f, 3), Is.EqualTo(3));
        }

        [Test]
        public void VisibleCount_NegativeViews_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => WaitingSlots.VisibleCount(1f, 0.35f, -1));
        }
    }
}
