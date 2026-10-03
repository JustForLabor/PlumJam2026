using System;
using Game.Layout;
using NUnit.Framework;

namespace Game.Tests.LayoutTests
{
    public class DefenseLineRuleTests
    {
        [TestCaseSource(typeof(LayoutTestDevices), nameof(LayoutTestDevices.All))]
        public void ResolvePixelY_BattlefieldBottomRule_ReturnsBattlefieldBottom(ScreenInfo screen)
        {
            LayoutResult layout = LayoutSolver.Solve(screen, LayoutSpec.CreateDefault());
            var rule = new BattlefieldBottomDefenseLineRule();

            float y = rule.ResolvePixelY(layout);

            Assert.That(y, Is.EqualTo(layout.Battlefield.Y));
            Assert.That(y, Is.EqualTo(layout.TurretLine.YMax).Within(LayoutTestDevices.Tolerance));
        }

        [Test]
        public void ResolvePixelY_NullLayout_ThrowsArgumentNullException()
        {
            var rule = new BattlefieldBottomDefenseLineRule();

            Assert.Throws<ArgumentNullException>(() => rule.ResolvePixelY(null));
        }
    }
}
