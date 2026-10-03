using System;
using Game.Layout;
using NUnit.Framework;

namespace Game.Tests.LayoutTests
{
    public class DefenseLineRuleTests
    {
        // 1080×1920 기본 레이아웃의 월드 값: 전장 y 9.28~14.88, 포대선 y 7.84~9.28
        private static readonly RectF Battlefield = new RectF(-4.5f, 9.28f, 9f, 5.6f);
        private static readonly RectF TurretLine = new RectF(-4.5f, 7.84f, 9f, 1.44f);

        [Test]
        public void BattlefieldBottom_ReturnsBattlefieldYMin()
        {
            var rule = new BattlefieldBottomRule();

            float y = rule.ResolveY(Battlefield, TurretLine);

            Assert.That(y, Is.EqualTo(Battlefield.Y));
        }

        [Test]
        public void Offset_PositiveRatio_MovesUp()
        {
            var rule = new OffsetDefenseLineRule(0.1f);

            float y = rule.ResolveY(Battlefield, TurretLine);

            Assert.That(y, Is.EqualTo(Battlefield.Y + Battlefield.Height * 0.1f).Within(1e-4f));
            Assert.That(y, Is.GreaterThan(Battlefield.Y));
        }

        [Test]
        public void Offset_NegativeRatio_MovesIntoTurretLine()
        {
            var rule = new OffsetDefenseLineRule(-0.1f);

            float y = rule.ResolveY(Battlefield, TurretLine);

            Assert.That(y, Is.LessThan(Battlefield.Y));
            Assert.That(TurretLine.Contains(0f, y), Is.True);
        }

        [Test]
        public void Offset_ZeroRatio_EqualsBattlefieldBottom()
        {
            var rule = new OffsetDefenseLineRule(0f);

            Assert.That(rule.ResolveY(Battlefield, TurretLine), Is.EqualTo(Battlefield.Y));
        }

        [TestCase(1.01f)]
        [TestCase(-1.01f)]
        [TestCase(float.NaN)]
        public void Offset_OutOfRange_ThrowsArgumentException(float ratio)
        {
            Assert.Throws<ArgumentException>(() => new OffsetDefenseLineRule(ratio));
        }

        [TestCase(1f)]
        [TestCase(-1f)]
        public void Offset_BoundaryRatio_DoesNotThrow(float ratio)
        {
            Assert.DoesNotThrow(() => new OffsetDefenseLineRule(ratio));
        }

        [TestCaseSource(typeof(LayoutTestDevices), nameof(LayoutTestDevices.All))]
        public void BattlefieldBottom_AnyDevice_EqualsTurretLineTopInWorld(ScreenInfo screen)
        {
            LayoutResult layout = LayoutSolver.Solve(screen, LayoutSpec.CreateDefault());
            RectF battlefield = layout.Mapper.ToWorld(layout.Battlefield);
            RectF turretLine = layout.Mapper.ToWorld(layout.TurretLine);

            float y = new BattlefieldBottomRule().ResolveY(battlefield, turretLine);

            Assert.That(y, Is.EqualTo(turretLine.YMax).Within(1e-3f));
        }
    }
}
