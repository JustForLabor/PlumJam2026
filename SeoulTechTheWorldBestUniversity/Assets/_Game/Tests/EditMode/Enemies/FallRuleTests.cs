using Game.Enemies;
using NUnit.Framework;

namespace Game.Tests.Enemies
{
    public class FallRuleTests
    {
        [Test] public void Step_ZeroDt_YUnchanged() => Assert.AreEqual(10, FallRule.Step(10, .08f, 20, 0));
        [TestCase(10f)] [TestCase(25f)] public void Step_SameRatioDifferentDistances_SameTimeToReachLine(float distance) => Assert.That(FallRule.Step(distance, .08f, distance, 12.5f), Is.EqualTo(0).Within(.00001f));
        [Test] public void PointContact_PivotAtLine_True() => Assert.IsTrue(new PointContactRule().HasReached(0, 1, 0));
        [Test] public void PointContact_BottomEdge_ReachesBeforePivot() { Assert.IsTrue(new PointContactRule(ContactPoint.BottomEdge).HasReached(.5f, 1, 0)); Assert.IsFalse(new PointContactRule().HasReached(.5f, 1, 0)); }
        [Test] public void PointContact_AboveLine_False() => Assert.IsFalse(new PointContactRule().HasReached(1, .5f, 0));
        [Test] public void PointContact_TopEdge_ReachesAfterPivot() { var rule = new PointContactRule(ContactPoint.TopEdge); Assert.IsFalse(rule.HasReached(0, 1, 0)); Assert.IsTrue(rule.HasReached(-1, 1, 0)); }
    }
}
