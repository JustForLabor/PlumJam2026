using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class WaitingSlotsTests
    {
        [TestCase(-0.01f)]
        [TestCase(float.NaN)]
        public void VisibleCount_NegativeOrNaNHeight_ReturnsZero(float availableHeight)
        {
            Assert.That(WaitingSlots.VisibleCount(availableHeight, 0.35f, 4), Is.EqualTo(0));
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

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void VisibleCount_NonPositiveOrNaNSpacing_ReturnsOne(float spacing)
        {
            Assert.That(WaitingSlots.VisibleCount(5f, spacing, 3), Is.EqualTo(1));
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
