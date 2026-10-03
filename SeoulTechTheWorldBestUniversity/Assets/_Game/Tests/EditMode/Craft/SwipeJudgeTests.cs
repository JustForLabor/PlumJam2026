using System;
using Game.Core;
using Game.Craft;
using NUnit.Framework;

namespace Game.Tests.CraftTests
{
    public class SwipeJudgeTests
    {
        private const float MinDistance = 0.4f;
        private const float Ratio = 1.5f;

        [TestCase(0.3f, 0f)]
        [TestCase(0f, -0.39f)]
        [TestCase(0.25f, 0.25f)]
        public void TryJudge_BelowMinDistance_ReturnsFalse(float dx, float dy)
        {
            bool judged = SwipeJudge.TryJudge(dx, dy, MinDistance, Ratio, out var dir);

            Assert.That(judged, Is.False);
            Assert.That(dir, Is.EqualTo(default(Direction)));
        }

        [TestCase(1f, 1f)]
        [TestCase(-1f, 0.8f)]
        [TestCase(1.2f, -1f)]
        [TestCase(-0.7f, -1f)]
        public void TryJudge_AmbiguousDiagonal_ReturnsFalse(float dx, float dy)
        {
            bool judged = SwipeJudge.TryJudge(dx, dy, MinDistance, Ratio, out var dir);

            Assert.That(judged, Is.False);
            Assert.That(dir, Is.EqualTo(default(Direction)));
        }

        [TestCase(1f, 0f, Direction.Right)]
        [TestCase(-1f, 0.2f, Direction.Left)]
        [TestCase(0.1f, 1f, Direction.Up)]
        [TestCase(0f, -1f, Direction.Down)]
        public void TryJudge_DominantAxis_ReturnsExpectedDirection(float dx, float dy, Direction expected)
        {
            bool judged = SwipeJudge.TryJudge(dx, dy, MinDistance, Ratio, out var dir);

            Assert.That(judged, Is.True);
            Assert.That(dir, Is.EqualTo(expected));
        }

        [TestCase(0.5f, 0f, Direction.Right)]
        [TestCase(0f, -0.5f, Direction.Down)]
        public void TryJudge_ExactlyMinDistance_Passes(float dx, float dy, Direction expected)
        {
            bool judged = SwipeJudge.TryJudge(dx, dy, 0.5f, Ratio, out var dir);

            Assert.That(judged, Is.True);
            Assert.That(dir, Is.EqualTo(expected));
        }

        [TestCase(1.5f, -1f, Direction.Right)]
        [TestCase(-1f, 1.5f, Direction.Up)]
        public void TryJudge_ExactlyDominanceRatio_Passes(float dx, float dy, Direction expected)
        {
            bool judged = SwipeJudge.TryJudge(dx, dy, MinDistance, Ratio, out var dir);

            Assert.That(judged, Is.True);
            Assert.That(dir, Is.EqualTo(expected));
        }

        [TestCase(0f, 0f)]
        [TestCase(-1f, 1f)]
        public void TryJudge_ZeroOrExactDiagonal_ReturnsFalseEvenWithLoosestThresholds(float dx, float dy)
        {
            Assert.That(SwipeJudge.TryJudge(dx, dy, 0f, 1f, out _), Is.False);
        }

        [TestCase(float.NaN, 1f)]
        [TestCase(1f, float.NaN)]
        public void TryJudge_NaNDisplacement_ReturnsFalse(float dx, float dy)
        {
            bool judged = SwipeJudge.TryJudge(dx, dy, MinDistance, Ratio, out var dir);

            Assert.That(judged, Is.False);
            Assert.That(dir, Is.EqualTo(default(Direction)));
        }

        [TestCase(-0.1f, 1.5f)]
        [TestCase(float.NaN, 1.5f)]
        [TestCase(0.4f, 0.99f)]
        [TestCase(0.4f, 0f)]
        [TestCase(0.4f, float.NaN)]
        public void TryJudge_InvalidThreshold_ThrowsArgumentOutOfRange(float minDistance, float dominanceRatio)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => SwipeJudge.TryJudge(1f, 0f, minDistance, dominanceRatio, out _));
        }
    }
}
