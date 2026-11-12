using System;
using Game.Layout;
using NUnit.Framework;

namespace Game.Tests.LayoutTests
{
    public class LetterboxTests
    {
        // 1920×1080 전체화면: 열 675px가 가운데(622.5 ~ 1297.5).
        private static readonly RectF WideColumn = new RectF(622.5f, 0f, 675f, 1080f);

        // ── LetterboxRules 패널 ──

        [Test]
        public void LeftPanel_WideScreen_CoversLeftOfColumn()
        {
            Assert.That(LetterboxRules.LeftPanel(WideColumn, 1920f, 1080f), Is.EqualTo(new RectF(0f, 0f, 622.5f, 1080f)));
        }

        [Test]
        public void RightPanel_WideScreen_CoversRightOfColumn()
        {
            Assert.That(LetterboxRules.RightPanel(WideColumn, 1920f, 1080f), Is.EqualTo(new RectF(1297.5f, 0f, 622.5f, 1080f)));
        }

        [Test]
        public void Panels_ColumnFillsScreen_ZeroWidth()
        {
            var column = new RectF(0f, 0f, 1080f, 1920f);
            Assert.That(LetterboxRules.LeftPanel(column, 1080f, 1920f).Width, Is.Zero);
            Assert.That(LetterboxRules.RightPanel(column, 1080f, 1920f).Width, Is.Zero);
        }

        [Test]
        public void Panels_ColumnOutsideScreen_ClampedToScreen()
        {
            var column = new RectF(-10f, 0f, 2000f, 1080f);
            Assert.That(LetterboxRules.LeftPanel(column, 1920f, 1080f).Width, Is.Zero);
            RectF right = LetterboxRules.RightPanel(column, 1920f, 1080f);
            Assert.That(right.X, Is.EqualTo(1920f));
            Assert.That(right.Width, Is.Zero);
        }

        [TestCase(0f, 1080f)]
        [TestCase(1920f, 0f)]
        [TestCase(float.NaN, 1080f)]
        [TestCase(1920f, float.PositiveInfinity)]
        public void Panels_InvalidScreen_Throws(float width, float height)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LetterboxRules.LeftPanel(WideColumn, width, height));
            Assert.Throws<ArgumentOutOfRangeException>(() => LetterboxRules.RightPanel(WideColumn, width, height));
        }

        // ── LetterboxRules 스크롤 ──

        [Test]
        public void ScrollOffset_TimeZero_IsZero()
        {
            Assert.That(LetterboxRules.ScrollOffset(0, -0.1f, -0.1f), Is.EqualTo((0f, 0f)));
        }

        [Test]
        public void ScrollOffset_LeftDown_UvMovesUpRight()
        {
            (float u, float v) = LetterboxRules.ScrollOffset(2, -0.1f, -0.1f);
            Assert.That(u, Is.EqualTo(0.2f).Within(1e-5f));
            Assert.That(v, Is.EqualTo(0.2f).Within(1e-5f));
        }

        [Test]
        public void ScrollOffset_LongTime_WrapsBelowOne()
        {
            (float u, float v) = LetterboxRules.ScrollOffset(1005, -0.1f, 0.3f);
            Assert.That(u, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
            Assert.That(v, Is.GreaterThanOrEqualTo(0f).And.LessThan(1f));
            Assert.That(u, Is.EqualTo(0.5f).Within(1e-3f));
        }

        [Test]
        public void ScrollOffset_PositiveVelocity_WrapsNegativeIntoRange()
        {
            (float u, _) = LetterboxRules.ScrollOffset(1, 0.25f, 0f);
            Assert.That(u, Is.EqualTo(0.75f).Within(1e-5f));
        }

        [Test]
        public void ScrollOffset_NonFinite_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LetterboxRules.ScrollOffset(double.NaN, 0f, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => LetterboxRules.ScrollOffset(1, float.NaN, 0f));
            Assert.Throws<ArgumentOutOfRangeException>(() => LetterboxRules.ScrollOffset(1, 0f, float.PositiveInfinity));
        }

        // ── LetterboxRules UV ──

        [Test]
        public void PanelUv_ScreenCoordinates_InTilesPlusOffset()
        {
            var panel = new RectF(1300f, 0f, 600f, 1000f);
            (float x, float y, float w, float h) = LetterboxRules.PanelUv(panel, 100f, (0.25f, 0.5f));
            Assert.That(x, Is.EqualTo(13.25f).Within(1e-5f));
            Assert.That(y, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(w, Is.EqualTo(6f).Within(1e-5f));
            Assert.That(h, Is.EqualTo(10f).Within(1e-5f));
        }

        [Test]
        public void PanelUv_LeftAndRight_ShareOnePattern()
        {
            // 화면 좌표 기준: 오른쪽 패널의 UV 시작 = 왼쪽 패널 시작 + 오른쪽 패널 x / 타일.
            RectF left = LetterboxRules.LeftPanel(WideColumn, 1920f, 1080f);
            RectF right = LetterboxRules.RightPanel(WideColumn, 1920f, 1080f);
            var offset = (0.3f, 0.1f);
            float leftX = LetterboxRules.PanelUv(left, 86.4f, offset).x;
            float rightX = LetterboxRules.PanelUv(right, 86.4f, offset).x;
            Assert.That(rightX - leftX, Is.EqualTo(1297.5f / 86.4f).Within(1e-4f));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void PanelUv_InvalidTile_Throws(float tile)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LetterboxRules.PanelUv(WideColumn, tile, (0f, 0f)));
        }

        // ── LetterboxPattern ──

        [Test]
        public void Strength_Corner_IsBackground()
        {
            Assert.That(LetterboxPattern.Strength(0, 0, 64), Is.Zero);
            Assert.That(LetterboxPattern.Strength(63, 63, 64), Is.Zero);
        }

        [Test]
        public void Strength_Center_IsFill()
        {
            Assert.That(LetterboxPattern.Strength(32, 32, 64), Is.EqualTo(LetterboxPattern.FillStrength));
        }

        [Test]
        public void Strength_BoxEdge_IsBorder()
        {
            // 여백 0.16 × 64 = 10.24px → x = 11 픽셀 중심(11.5/64 - 0.5 = -0.32)은 테두리 안쪽 0.06 이내.
            Assert.That(LetterboxPattern.Strength(11, 32, 64), Is.EqualTo(1f));
            Assert.That(LetterboxPattern.Strength(32, 52, 64), Is.EqualTo(1f));
        }

        [Test]
        public void Strength_IsSymmetric()
        {
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float s = LetterboxPattern.Strength(x, y, 32);
                Assert.That(LetterboxPattern.Strength(31 - x, y, 32), Is.EqualTo(s));
                Assert.That(LetterboxPattern.Strength(x, 31 - y, 32), Is.EqualTo(s));
            }
        }

        [Test]
        public void Strength_TileEdges_AllBackground()
        {
            // 이웃 타일과 이어 붙여도 테두리가 끊기지 않게 가장자리 한 줄은 모두 바탕.
            for (int i = 0; i < 64; i++)
            {
                Assert.That(LetterboxPattern.Strength(i, 0, 64), Is.Zero);
                Assert.That(LetterboxPattern.Strength(0, i, 64), Is.Zero);
            }
        }

        [TestCase(7, 0, 0)]
        [TestCase(64, -1, 0)]
        [TestCase(64, 64, 0)]
        [TestCase(64, 0, 64)]
        public void Strength_InvalidArguments_Throws(int size, int x, int y)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LetterboxPattern.Strength(x, y, size));
        }
    }
}
