using System;
using NUnit.Framework;

namespace Game.Enemies.Tests
{
    public sealed class FallRuleTests
    {
        [TestCase(ContactPoint.Pivot, 0)]
        [TestCase(ContactPoint.BottomEdge, 1)]
        [TestCase(ContactPoint.TopEdge, 2)]
        public void ContactPoint_SerializedValue_StaysFixed(ContactPoint point, int expected)
            => Assert.That((int)point, Is.EqualTo(expected));

        [Test] public void ZeroDt_KeepsProgress() => Assert.That(FallRule.Advance(0.3f, 0.08f, 0f), Is.EqualTo(0.3f));
        [Test] public void DifferentDistances_ReachLineAtSameTime()
        {
            float p = FallRule.Advance(0f, 0.1f, 10f);
            Assert.That(FallRule.ToWorldY(p, 10f, -5f), Is.EqualTo(-5f));
            Assert.That(FallRule.ToWorldY(p, 30f, 8f), Is.EqualTo(8f));
        }
        [Test] public void LayoutChange_PreservesFraction()
        {
            Assert.That(FallRule.ToWorldY(0.25f, 20f, 0f), Is.EqualTo(15f));
            Assert.That(FallRule.ToWorldY(0.25f, 40f, 20f), Is.EqualTo(35f));
        }
        [TestCase(ContactPoint.Pivot, 0f, true)]
        [TestCase(ContactPoint.Pivot, 0.1f, false)]
        [TestCase(ContactPoint.BottomEdge, 1f, true)]
        [TestCase(ContactPoint.TopEdge, -1f, true)]
        public void Contact_UsesSelectedEdge(ContactPoint point, float y, bool expected)
            => Assert.That(new PointContactRule(point).HasReached(y, 1f, 0f), Is.EqualTo(expected));
        [TestCase(-1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void InvalidDelta_Throws(float dt) => Assert.Throws<ArgumentOutOfRangeException>(() => FallRule.Advance(0f, 1f, dt));
    }
}
