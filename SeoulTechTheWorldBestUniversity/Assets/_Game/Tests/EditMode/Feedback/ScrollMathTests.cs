using System;
using System.Collections.Generic;
using Game.Feedback;
using NUnit.Framework;

namespace Game.Tests.FeedbackTests
{
    public class ScrollMathTests
    {
        // Starfield.png 2유닛 × 덮기 배율 1.1(변마다 5%)
        private const float Height = 2.2f;

        [Test]
        public void TileY_PhaseZero_FirstAtCenterSecondAbove()
        {
            Assert.That(ScrollMath.TileY(0f, Height, 0), Is.EqualTo(0f));
            Assert.That(ScrollMath.TileY(0f, Height, 1), Is.EqualTo(Height));
        }

        [Test]
        public void TileY_AfterOneTile_LowerTileJumpsAboveTheOther()
        {
            float half = ScrollMath.Advance(0f, Height * 0.5f, Height);
            Assert.That(ScrollMath.TileY(half, Height, 0), Is.EqualTo(-Height * 0.5f).Within(1e-5f), "둘 다 같은 거리만큼 내려감");
            Assert.That(ScrollMath.TileY(half, Height, 1), Is.EqualTo(Height * 0.5f).Within(1e-5f));

            float one = ScrollMath.Advance(half, Height * 0.5f, Height);
            Assert.That(ScrollMath.TileY(one, Height, 1), Is.EqualTo(0f).Within(1e-5f), "타일 1이 가운데로");
            Assert.That(ScrollMath.TileY(one, Height, 0), Is.EqualTo(Height).Within(1e-5f), "아래로 빠진 타일 0은 타일 1 바로 위로");
        }

        [Test]
        public void Advance_WrapsAtTwoTilesAndHandlesLongFrames()
        {
            Assert.That(ScrollMath.Advance(0f, 0f, Height), Is.EqualTo(0f), "거리 0(일시정지) = 그대로");
            Assert.That(ScrollMath.Advance(Height * 1.5f, Height, Height), Is.EqualTo(Height * 0.5f).Within(1e-5f), "2h를 넘으면 처음으로");
            Assert.That(ScrollMath.Advance(0f, Height * 2f, Height), Is.EqualTo(0f).Within(1e-5f));
            Assert.That(ScrollMath.Advance(0f, Height * 7.25f, Height), Is.EqualTo(Height * 1.25f).Within(1e-4f), "한 번에 여러 바퀴");
        }

        [Test]
        public void TileY_AnyPhase_TwoTilesOneHeightApartCoverCenterBand()
        {
            // 위상을 고르게 돌며: 한 장은 (−h, 0], 다른 한 장은 정확히 h 위 → [−h/2, h/2]를 빈틈없이 덮는다.
            const int steps = 997;
            float phase = 0f;
            for (int i = 0; i < steps; i++)
            {
                float a = ScrollMath.TileY(phase, Height, 0);
                float b = ScrollMath.TileY(phase, Height, 1);
                float lower = Math.Min(a, b);
                float upper = Math.Max(a, b);

                Assert.That(lower, Is.GreaterThan(-Height).And.LessThanOrEqualTo(1e-5f), $"phase {phase}");
                Assert.That(upper - lower, Is.EqualTo(Height).Within(1e-4f), $"phase {phase}");
                Assert.That(lower - Height * 0.5f, Is.LessThanOrEqualTo(-Height * 0.5f + 1e-5f), "아래 끝");
                Assert.That(upper + Height * 0.5f, Is.GreaterThanOrEqualTo(Height * 0.5f), "위 끝");

                phase = ScrollMath.Advance(phase, Height * 2f / steps * 3f, Height);
                Assert.That(phase, Is.GreaterThanOrEqualTo(0f).And.LessThan(Height * 2f));
            }
        }

        [Test]
        public void CoverScale_AddsMarginOnBothSides()
        {
            Assert.That(ScrollMath.CoverScale(0f), Is.EqualTo(1f));
            Assert.That(ScrollMath.CoverScale(0.05f), Is.EqualTo(1.1f).Within(1e-6f), "변마다 5%");
        }

        private static IEnumerable<TestCaseData> InvalidCalls()
        {
            yield return Invalid("AdvanceZeroHeight", () => ScrollMath.Advance(0f, 0.1f, 0f));
            yield return Invalid("AdvanceNaNHeight", () => ScrollMath.Advance(0f, 0.1f, float.NaN));
            yield return Invalid("AdvanceNegativeDistance", () => ScrollMath.Advance(0f, -0.1f, Height));
            yield return Invalid("AdvanceInfiniteDistance", () => ScrollMath.Advance(0f, float.PositiveInfinity, Height));
            yield return Invalid("AdvanceNegativePhase", () => ScrollMath.Advance(-0.1f, 0.1f, Height));
            yield return Invalid("AdvancePhaseAtTwoTiles", () => ScrollMath.Advance(Height * 2f, 0.1f, Height));
            yield return Invalid("AdvanceNaNPhase", () => ScrollMath.Advance(float.NaN, 0.1f, Height));
            yield return Invalid("TileYIndexTwo", () => ScrollMath.TileY(0f, Height, 2));
            yield return Invalid("TileYNegativeIndex", () => ScrollMath.TileY(0f, Height, -1));
            yield return Invalid("TileYPhaseOutOfRange", () => ScrollMath.TileY(Height * 3f, Height, 0));
            yield return Invalid("CoverScaleNegative", () => ScrollMath.CoverScale(-0.05f));
            yield return Invalid("CoverScaleNaN", () => ScrollMath.CoverScale(float.NaN));
        }

        private static TestCaseData Invalid(string name, TestDelegate call) =>
            new TestCaseData(call).SetName("InvalidArguments_ThrowArgumentOutOfRange_" + name);

        [TestCaseSource(nameof(InvalidCalls))]
        public void InvalidArguments_ThrowArgumentOutOfRange(TestDelegate call)
        {
            Assert.That(call, Throws.TypeOf<ArgumentOutOfRangeException>());
        }
    }
}
