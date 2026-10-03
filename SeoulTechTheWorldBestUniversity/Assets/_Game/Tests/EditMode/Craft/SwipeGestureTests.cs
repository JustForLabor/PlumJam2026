using System;
using Game.Core;
using Game.Craft;
using NUnit.Framework;

namespace Game.Tests.CraftTests
{
    public class SwipeGestureTests
    {
        private const float MinDistance = 0.4f;
        private const float Ratio = 1.5f;

        // 시작점을 원점이 아닌 곳에 둬서 변위가 시작점 기준인지도 함께 확인한다.
        private const float StartX = 2f;
        private const float StartY = 3f;

        private static bool Move(SwipeGesture gesture, float x, float y, out Direction dir) =>
            gesture.TryUpdate(x, y, MinDistance, Ratio, out dir);

        [Test]
        public void TryUpdate_BeforeBegin_ReturnsFalse()
        {
            var gesture = new SwipeGesture();

            bool judged = Move(gesture, 10f, 0f, out var dir);

            Assert.That(judged, Is.False);
            Assert.That(dir, Is.EqualTo(default(Direction)));
            Assert.That(gesture.IsTracking, Is.False);
        }

        [Test]
        public void TryUpdate_BelowMinDistance_ReturnsFalseAndKeepsTracking()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(StartX, StartY);

            bool judged = Move(gesture, StartX + 0.3f, StartY, out _);

            Assert.That(judged, Is.False);
            Assert.That(gesture.IsTracking, Is.True);
        }

        [TestCase(0.5f, 0f, Direction.Right)]
        [TestCase(-0.5f, 0.1f, Direction.Left)]
        [TestCase(0f, 0.5f, Direction.Up)]
        [TestCase(0.1f, -0.5f, Direction.Down)]
        public void TryUpdate_PassesThreshold_ReturnsDirectionFromStartPoint(float dx, float dy, Direction expected)
        {
            var gesture = new SwipeGesture();
            gesture.Begin(StartX, StartY);

            bool judged = Move(gesture, StartX + dx, StartY + dy, out var dir);

            Assert.That(judged, Is.True);
            Assert.That(dir, Is.EqualTo(expected));
        }

        [Test]
        public void TryUpdate_SmallStepsAddUpFromStartPoint_PassesWhenTotalReachesMinDistance()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(StartX, StartY);

            // 프레임마다 0.15씩: 직전 위치 기준이면 영원히 통과하지 못하고, 시작점 기준이면 0.45에서 통과한다.
            bool first = Move(gesture, StartX + 0.15f, StartY, out _);
            bool second = Move(gesture, StartX + 0.30f, StartY, out _);
            bool third = Move(gesture, StartX + 0.45f, StartY, out var dir);

            Assert.That(new[] { first, second, third }, Is.EqualTo(new[] { false, false, true }));
            Assert.That(dir, Is.EqualTo(Direction.Right));
        }

        [Test]
        public void TryUpdate_DiagonalThenDominant_WaitsAndJudgesLater()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(StartX, StartY);

            bool diagonal = Move(gesture, StartX + 0.5f, StartY + 0.5f, out _);
            bool dominant = Move(gesture, StartX + 0.5f, StartY + 1.5f, out var dir);

            Assert.That(diagonal, Is.False);
            Assert.That(dominant, Is.True);
            Assert.That(dir, Is.EqualTo(Direction.Up));
        }

        [Test]
        public void TryUpdate_AfterJudged_IgnoresFurtherMovementUntilEnd()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(StartX, StartY);
            Move(gesture, StartX + 0.5f, StartY, out _);

            bool further = Move(gesture, StartX + 2f, StartY, out var furtherDir);
            bool reversed = Move(gesture, StartX - 2f, StartY, out var reversedDir);

            Assert.That(further, Is.False);
            Assert.That(reversed, Is.False);
            Assert.That(furtherDir, Is.EqualTo(default(Direction)));
            Assert.That(reversedDir, Is.EqualTo(default(Direction)));
            Assert.That(gesture.IsTracking, Is.True);
        }

        [Test]
        public void End_ThenBegin_AllowsNewGesture()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(StartX, StartY);
            Move(gesture, StartX + 0.5f, StartY, out _);

            gesture.End();
            bool afterEnd = Move(gesture, StartX - 2f, StartY, out _);
            gesture.Begin(StartX, StartY);
            bool newGesture = Move(gesture, StartX, StartY - 0.5f, out var dir);

            Assert.That(afterEnd, Is.False);
            Assert.That(newGesture, Is.True);
            Assert.That(dir, Is.EqualTo(Direction.Down));
        }

        [Test]
        public void Cancel_DuringGesture_IgnoresUpdatesUntilNextBegin()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(StartX, StartY);
            Move(gesture, StartX + 0.2f, StartY, out _);

            gesture.Cancel();
            bool judged = Move(gesture, StartX + 2f, StartY, out _);

            Assert.That(judged, Is.False);
            Assert.That(gesture.IsTracking, Is.False);
        }

        [Test]
        public void Begin_WhileTracking_RestartsFromNewStartPoint()
        {
            var gesture = new SwipeGesture();
            gesture.Begin(StartX, StartY);
            Move(gesture, StartX + 0.5f, StartY, out _);

            gesture.Begin(StartX + 0.5f, StartY);
            bool atNewStart = Move(gesture, StartX + 0.5f, StartY, out _);
            bool moved = Move(gesture, StartX, StartY, out var dir);

            Assert.That(atNewStart, Is.False);
            Assert.That(moved, Is.True);
            Assert.That(dir, Is.EqualTo(Direction.Left));
        }

        [TestCase(-0.1f, 1.5f)]
        [TestCase(float.NaN, 1.5f)]
        [TestCase(0.4f, 0.99f)]
        [TestCase(0.4f, float.NaN)]
        public void TryUpdate_InvalidThreshold_ThrowsEvenWhenNotTracking(float minDistance, float dominanceRatio)
        {
            var idle = new SwipeGesture();
            var judged = new SwipeGesture();
            judged.Begin(StartX, StartY);
            judged.TryUpdate(StartX + 1f, StartY, MinDistance, Ratio, out _);

            Assert.Throws<ArgumentOutOfRangeException>(() => idle.TryUpdate(1f, 0f, minDistance, dominanceRatio, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => judged.TryUpdate(1f, 0f, minDistance, dominanceRatio, out _));
        }
    }
}
