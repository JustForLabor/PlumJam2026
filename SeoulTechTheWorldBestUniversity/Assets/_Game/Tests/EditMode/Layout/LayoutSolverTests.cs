using System;
using Game.Layout;
using NUnit.Framework;
using static Game.Tests.LayoutTests.LayoutTestDevices;

namespace Game.Tests.LayoutTests
{
    public class LayoutSolverTests
    {
        private static LayoutResult SolveDefault(ScreenInfo screen) => LayoutSolver.Solve(screen, LayoutSpec.CreateDefault());

        // ── 모든 기기 공통 ─────────────────────────────────────

        [TestCaseSource(typeof(LayoutTestDevices), nameof(LayoutTestDevices.All))]
        public void Solve_AnyDevice_RegionsStackTopToBottomWithoutGapsOrOverlap(ScreenInfo screen)
        {
            LayoutResult r = SolveDefault(screen);

            Assert.That(r.Hud.YMax, Is.EqualTo(r.Column.YMax).Within(Tolerance));
            Assert.That(r.Battlefield.YMax, Is.EqualTo(r.Hud.Y).Within(Tolerance));
            Assert.That(r.TurretLine.YMax, Is.EqualTo(r.Battlefield.Y).Within(Tolerance));
            Assert.That(r.Grid.YMax, Is.EqualTo(r.TurretLine.Y).Within(Tolerance));
            Assert.That(r.ActionBar.YMax, Is.EqualTo(r.Grid.Y).Within(Tolerance));
            Assert.That(r.ActionBar.Y, Is.EqualTo(r.Column.Y).Within(Tolerance));
        }

        [TestCaseSource(typeof(LayoutTestDevices), nameof(LayoutTestDevices.All))]
        public void Solve_AnyDevice_HeightsSumToColumnHeight(ScreenInfo screen)
        {
            LayoutResult r = SolveDefault(screen);

            float sum = r.Hud.Height + r.Battlefield.Height + r.TurretLine.Height + r.Grid.Height + r.ActionBar.Height;

            Assert.That(sum, Is.EqualTo(r.Column.Height).Within(Tolerance));
        }

        [TestCaseSource(typeof(LayoutTestDevices), nameof(LayoutTestDevices.All))]
        public void Solve_AnyDevice_AllRegionsInsideColumnAndSafeArea(ScreenInfo screen)
        {
            LayoutResult r = SolveDefault(screen);

            AssertInside(r.Column, r.SafeArea, "Column");
            foreach (LayoutRegion region in new[] { LayoutRegion.Hud, LayoutRegion.Battlefield, LayoutRegion.TurretLine, LayoutRegion.Grid, LayoutRegion.ActionBar })
                AssertInside(r.Get(region), r.Column, region.ToString());
        }

        [TestCaseSource(typeof(LayoutTestDevices), nameof(LayoutTestDevices.All))]
        public void Solve_AnyDevice_GridIsSquare(ScreenInfo screen)
        {
            LayoutResult r = SolveDefault(screen);

            Assert.That(r.Grid.Width, Is.EqualTo(r.Grid.Height).Within(Tolerance));
            Assert.That(r.Grid.CenterX, Is.EqualTo(r.Column.CenterX).Within(Tolerance));
        }

        [TestCaseSource(typeof(LayoutTestDevices), nameof(LayoutTestDevices.All))]
        public void Solve_AnyDevice_HudTurretActionHeightsWithinScaledMinMax(ScreenInfo screen)
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            LayoutResult r = LayoutSolver.Solve(screen, spec);

            AssertWithinRule(r.Hud.Height, spec.Hud, r.Scale, "Hud");
            AssertWithinRule(r.TurretLine.Height, spec.TurretLine, r.Scale, "TurretLine");
            AssertWithinRule(r.ActionBar.Height, spec.ActionBar, r.Scale, "ActionBar");
        }

        [TestCaseSource(typeof(LayoutTestDevices), nameof(LayoutTestDevices.All))]
        public void Solve_DefaultSpec_NeverCompressed(ScreenInfo screen)
        {
            LayoutResult r = SolveDefault(screen);

            Assert.That(r.IsCompressed, Is.False);
            Assert.That(r.Battlefield.Height, Is.GreaterThanOrEqualTo(r.Column.Height * 0.30f - Tolerance));
        }

        // ── 기기별 ─────────────────────────────────────────────

        [Test]
        public void Solve_1080x1920_ColumnEqualsScreenWidth()
        {
            LayoutResult r = SolveDefault(Phone916);

            Assert.That(r.Column.X, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(r.Column.Width, Is.EqualTo(1080f).Within(Tolerance));
            Assert.That(r.Scale, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void Solve_1080x1920_BattlefieldIsAbout35Percent()
        {
            LayoutResult r = SolveDefault(Phone916);

            Assert.That(r.Battlefield.Height / r.Column.Height, Is.EqualTo(0.35f).Within(0.01f));
            Assert.That(r.Grid.Height / r.Column.Height, Is.EqualTo(0.40f).Within(0.01f));
        }

        [Test]
        public void Solve_1080x2400Notch_HudTopTouchesSafeAreaTop()
        {
            LayoutResult r = SolveDefault(PhoneNotch1080x2400);

            Assert.That(r.Hud.YMax, Is.EqualTo(2400f - 128f).Within(Tolerance));
        }

        [Test]
        public void Solve_1080x2400Notch_ActionBarBottomTouchesSafeAreaBottom()
        {
            LayoutResult r = SolveDefault(PhoneNotch1080x2400);

            Assert.That(r.ActionBar.Y, Is.EqualTo(63f).Within(Tolerance));
        }

        [Test]
        public void Solve_1080x2400Notch_BattlefieldAbsorbsExtraHeight()
        {
            LayoutResult baseline = SolveDefault(Phone916);
            LayoutResult r = SolveDefault(PhoneNotch1080x2400);

            float others = r.Hud.Height + r.TurretLine.Height + r.Grid.Height + r.ActionBar.Height;

            Assert.That(r.Battlefield.Height, Is.GreaterThan(baseline.Battlefield.Height));
            Assert.That(r.Battlefield.Height, Is.EqualTo(r.Column.Height - others).Within(Tolerance));
        }

        [Test]
        public void Solve_1440x3200_ScaleIsAboutOnePointThree()
        {
            LayoutResult r = SolveDefault(Phone1440x3200);

            Assert.That(r.Scale, Is.EqualTo(1440f / 1080f).Within(1e-4f));
        }

        [Test]
        public void Solve_Tablet1536x2048_ColumnWidthCappedByMaxAspect()
        {
            LayoutResult r = SolveDefault(Tablet1536x2048);

            Assert.That(r.Column.Width, Is.EqualTo(2048f * 0.625f).Within(Tolerance));
        }

        [Test]
        public void Solve_Tablet1536x2048_ColumnCenteredWithEqualMargins()
        {
            LayoutResult r = SolveDefault(Tablet1536x2048);

            float left = r.Column.X;
            float right = 1536f - r.Column.XMax;

            Assert.That(left, Is.GreaterThan(0f));
            Assert.That(left, Is.EqualTo(right).Within(Tolerance));
        }

        [Test]
        public void Solve_AsymmetricSafeArea_ColumnCenteredInSafeArea()
        {
            var screen = new ScreenInfo(1536f, 2048f, new RectF(100f, 0f, 1436f, 2048f));

            LayoutResult r = SolveDefault(screen);

            Assert.That(r.Column.CenterX, Is.EqualTo(r.SafeArea.CenterX).Within(Tolerance));
            Assert.That(r.Column.X, Is.GreaterThanOrEqualTo(100f));
        }

        [Test]
        public void Solve_Extreme1080x3000_BattlefieldGrowsAndOthersStayClamped()
        {
            LayoutResult baseline = SolveDefault(Phone916);
            LayoutResult r = SolveDefault(Extreme1080x3000);

            Assert.That(r.Hud.Height, Is.EqualTo(180f).Within(Tolerance));
            Assert.That(r.TurretLine.Height, Is.EqualTo(240f).Within(Tolerance));
            Assert.That(r.ActionBar.Height, Is.EqualTo(220f).Within(Tolerance));
            Assert.That(r.Battlefield.Height, Is.GreaterThan(baseline.Battlefield.Height));
        }

        [Test]
        public void Solve_21to9_GridSideUsesWidthRatio()
        {
            LayoutResult r = SolveDefault(Phone21by9);

            Assert.That(r.Grid.Width, Is.EqualTo(1080f * 0.92f).Within(Tolerance));
        }

        [Test]
        public void Solve_916_GridSideUsesMaxHeightRatio()
        {
            LayoutResult r = SolveDefault(Phone916);

            Assert.That(r.Grid.Width, Is.EqualTo(1920f * 0.40f).Within(Tolerance));
        }

        // ── 보정 ───────────────────────────────────────────────

        [Test]
        public void Solve_BattlefieldBelowMin_ShrinksGridFirstAndSetsIsCompressed()
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            spec.Hud = new RegionRule(0.07f, 300f, 400f); // Hud가 최소 300px로 커져 전장이 하한(576) 아래로 내려감

            LayoutResult r = LayoutSolver.Solve(Phone916, spec);

            Assert.That(r.IsCompressed, Is.True);
            Assert.That(r.Grid.Width, Is.LessThan(768f));
            Assert.That(r.Grid.Width, Is.GreaterThanOrEqualTo(1080f * 0.60f - Tolerance));
            Assert.That(r.Hud.Height, Is.EqualTo(300f).Within(Tolerance));
            Assert.That(r.Battlefield.Height, Is.EqualTo(1920f * 0.30f).Within(Tolerance));
        }

        [Test]
        public void Solve_StillBelowMinAfterGrid_ScalesOtherRegionsProportionally()
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            spec.Hud = new RegionRule(0.07f, 300f, 600f);
            spec.TurretLine = new RegionRule(0.09f, 400f, 600f);
            spec.ActionBar = new RegionRule(0.09f, 500f, 600f);

            LayoutResult r = LayoutSolver.Solve(Phone916, spec);

            Assert.That(r.IsCompressed, Is.True);
            Assert.That(r.Grid.Width, Is.EqualTo(1080f * 0.60f).Within(Tolerance));
            Assert.That(r.Hud.Height / r.ActionBar.Height, Is.EqualTo(300f / 500f).Within(1e-3f));
            Assert.That(r.TurretLine.Height / r.ActionBar.Height, Is.EqualTo(400f / 500f).Within(1e-3f));
            Assert.That(r.Battlefield.Height, Is.EqualTo(1920f * 0.30f).Within(Tolerance));
        }

        // ── 입력·결정성 ────────────────────────────────────────

        [Test]
        public void Solve_SameInputTwice_ReturnsEqualRects()
        {
            LayoutResult a = SolveDefault(PhoneNotch1080x2400);
            LayoutResult b = SolveDefault(PhoneNotch1080x2400);

            foreach (LayoutRegion region in Enum.GetValues(typeof(LayoutRegion)))
                Assert.That(a.Get(region), Is.EqualTo(b.Get(region)), region.ToString());
            Assert.That(a.TurretPoint, Is.EqualTo(b.TurretPoint));
        }

        [Test]
        public void Solve_NullSpec_ThrowsArgumentException()
        {
            Assert.Catch<ArgumentException>(() => LayoutSolver.Solve(Phone916, null));
        }

        [Test]
        public void Solve_DefaultScreenInfo_ThrowsArgumentException()
        {
            Assert.Catch<ArgumentException>(() => LayoutSolver.Solve(default, LayoutSpec.CreateDefault()));
        }

        [Test]
        public void Solve_InvalidSpec_ThrowsArgumentException()
        {
            LayoutSpec spec = LayoutSpec.CreateDefault();
            spec.ColumnWorldWidth = 0f;

            Assert.Catch<ArgumentException>(() => LayoutSolver.Solve(Phone916, spec));
        }

        // ── Get · TurretPoint ──────────────────────────────────

        [Test]
        public void Get_BleedTopLeftRight_ExtendsToScreenEdges()
        {
            LayoutResult r = SolveDefault(Tablet1536x2048);

            RectF bled = r.Get(LayoutRegion.Battlefield, EdgeBleed.Top | EdgeBleed.Left | EdgeBleed.Right);

            Assert.That(bled.X, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(bled.XMax, Is.EqualTo(1536f).Within(Tolerance));
            Assert.That(bled.YMax, Is.EqualTo(2048f).Within(Tolerance));
            Assert.That(bled.Y, Is.EqualTo(r.Battlefield.Y).Within(Tolerance));
        }

        [Test]
        public void Get_BleedNone_EqualsRegionRect()
        {
            LayoutResult r = SolveDefault(PhoneNotch1080x2400);

            Assert.That(r.Get(LayoutRegion.Grid, EdgeBleed.None), Is.EqualTo(r.Grid));
        }

        [Test]
        public void Get_UndefinedRegion_ThrowsArgumentOutOfRange()
        {
            LayoutResult r = SolveDefault(Phone916);

            Assert.Throws<ArgumentOutOfRangeException>(() => r.Get((LayoutRegion)99));
        }

        [Test]
        public void TurretPoint_Default_InsideTurretLineAtAnchor()
        {
            LayoutResult r = SolveDefault(Phone916);

            Assert.That(r.TurretLine.Contains(r.TurretPoint.x, r.TurretPoint.y), Is.True);
            Assert.That(r.TurretPoint.x, Is.EqualTo(r.TurretLine.CenterX).Within(Tolerance));
            Assert.That(r.TurretPoint.y, Is.EqualTo(r.TurretLine.Y + r.TurretLine.Height * 0.35f).Within(Tolerance));
        }

        // ── 도우미 ─────────────────────────────────────────────

        private static void AssertInside(RectF inner, RectF outer, string name)
        {
            Assert.That(inner.X, Is.GreaterThanOrEqualTo(outer.X - Tolerance), name + " left");
            Assert.That(inner.Y, Is.GreaterThanOrEqualTo(outer.Y - Tolerance), name + " bottom");
            Assert.That(inner.XMax, Is.LessThanOrEqualTo(outer.XMax + Tolerance), name + " right");
            Assert.That(inner.YMax, Is.LessThanOrEqualTo(outer.YMax + Tolerance), name + " top");
        }

        private static void AssertWithinRule(float height, RegionRule rule, float scale, string name)
        {
            Assert.That(height, Is.GreaterThanOrEqualTo(rule.MinRef * scale - Tolerance), name + " min");
            Assert.That(height, Is.LessThanOrEqualTo(rule.MaxRef * scale + Tolerance), name + " max");
        }
    }
}
