using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class HomingTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void Step_DtZero_KeepsPositionAndHeading()
        {
            HomingStep step = Homing.Step(1f, 2f, 30f, 5f, 9f, 10f, 90f, 0.3f, 0f);

            Assert.That(step.X, Is.EqualTo(1f));
            Assert.That(step.Y, Is.EqualTo(2f));
            Assert.That(step.HeadingDeg, Is.EqualTo(30f).Within(Tolerance));
            Assert.That(step.Arrived, Is.False);
        }

        [TestCase(0.1f, 0.1f)]
        [TestCase(0f, 0f)]
        public void Step_DtZeroWithinArriveDistance_StaysWithoutArriving(float targetX, float targetY)
        {
            // 히트스톱·일시정지(dt = 0) 동안은 도착 거리 안이어도(목표 위치 그대로여도) 도착하지 않는다(10/3 결정).
            HomingStep step = Homing.Step(0f, 0f, 30f, targetX, targetY, 10f, 90f, 0.3f, 0f);

            Assert.That(step.Arrived, Is.False);
            Assert.That(step.X, Is.EqualTo(0f));
            Assert.That(step.Y, Is.EqualTo(0f));
            Assert.That(step.HeadingDeg, Is.EqualTo(30f).Within(Tolerance));
        }

        [TestCase(0f, 10f, 0f, 0f, 1f)]
        [TestCase(10f, 10f, -45f, 0.70710677f, 0.70710677f)]
        public void Step_TurnWithinRate_FacesTargetAndMovesBySpeedTimesDt(
            float targetX, float targetY, float expectedHeading, float expectedX, float expectedY)
        {
            // 최대 선회 180 × 0.5 = 90도 안이라 목표 쪽을 바로 향하고, 2 × 0.5 = 1만큼 전진한다.
            HomingStep step = Homing.Step(0f, 0f, 0f, targetX, targetY, 2f, 180f, 0.3f, 0.5f);

            Assert.That(step.HeadingDeg, Is.EqualTo(expectedHeading).Within(Tolerance));
            Assert.That(step.X, Is.EqualTo(expectedX).Within(Tolerance));
            Assert.That(step.Y, Is.EqualTo(expectedY).Within(Tolerance));
            Assert.That(step.Arrived, Is.False);
        }

        [Test]
        public void Step_TargetBehind_TurnsAtMostRateCounterClockwise()
        {
            // 정반대(180도)는 반시계로 돈다. 최대 90 × 0.5 = 45도만 돌고 그 방향으로 1만큼 전진한다.
            HomingStep step = Homing.Step(0f, 0f, 0f, 0f, -10f, 2f, 90f, 0.3f, 0.5f);

            Assert.That(step.HeadingDeg, Is.EqualTo(45f).Within(Tolerance));
            Assert.That(step.X, Is.EqualTo(-0.70710677f).Within(Tolerance));
            Assert.That(step.Y, Is.EqualTo(0.70710677f).Within(Tolerance));
        }

        [Test]
        public void Step_ShortWayCrosses180_TurnsThatWayAndWraps()
        {
            // 목표 방향 ≈ −174.3도. 170도에서 +15.7도가 가까운 쪽이고, 10도만 돌아 180도가 된다.
            HomingStep step = Homing.Step(0f, 0f, 170f, 1f, -10f, 0f, 10f, 0.3f, 1f);

            Assert.That(step.HeadingDeg, Is.EqualTo(180f).Within(Tolerance));
        }

        [Test]
        public void Step_TravelAtLeastRemaining_ArrivesAtTargetWithoutOvershoot()
        {
            // 이동량 10 × 0.5 = 5가 남은 거리 1보다 크다(터널링 방지).
            HomingStep step = Homing.Step(0f, 0f, 0f, 0f, 1f, 10f, 90f, 0.3f, 0.5f);

            Assert.That(step.Arrived, Is.True);
            Assert.That(step.X, Is.EqualTo(0f));
            Assert.That(step.Y, Is.EqualTo(1f));
        }

        [TestCase(0.01f)]
        [TestCase(1f)]
        public void Step_AlreadyWithinArriveDistance_ArrivesWithoutMoving(float dt)
        {
            HomingStep step = Homing.Step(0f, 0f, 30f, 0.1f, 0.1f, 10f, 90f, 0.3f, dt);

            Assert.That(step.Arrived, Is.True);
            Assert.That(step.X, Is.EqualTo(0f));
            Assert.That(step.Y, Is.EqualTo(0f));
            Assert.That(step.HeadingDeg, Is.EqualTo(30f).Within(Tolerance));
        }

        [TestCase(0.3f, true)]
        [TestCase(0.1f, false)]
        public void Step_EndsWithinArriveDistance_Arrives(float arriveDistance, bool expected)
        {
            // 0.8만큼 전진해 남은 거리 0.2.
            HomingStep step = Homing.Step(0f, 0f, 0f, 0f, 1f, 1f, 90f, arriveDistance, 0.8f);

            Assert.That(step.Y, Is.EqualTo(0.8f).Within(Tolerance));
            Assert.That(step.Arrived, Is.EqualTo(expected));
        }

        [TestCase(float.NaN, 0f, 1f, 90f, 0.3f, 0.1f)]
        [TestCase(0f, float.PositiveInfinity, 1f, 90f, 0.3f, 0.1f)]
        [TestCase(0f, 0f, -1f, 90f, 0.3f, 0.1f)]
        [TestCase(0f, 0f, float.PositiveInfinity, 90f, 0.3f, 0.1f)]
        [TestCase(0f, 0f, 1f, float.NaN, 0.3f, 0.1f)]
        [TestCase(0f, 0f, 1f, 90f, -0.1f, 0.1f)]
        [TestCase(0f, 0f, 1f, 90f, 0.3f, -0.1f)]
        [TestCase(0f, 0f, 1f, 90f, 0.3f, float.NaN)]
        [TestCase(0f, 0f, 1f, 90f, 0.3f, float.PositiveInfinity)]
        public void Step_InvalidArguments_ThrowsArgumentOutOfRange(
            float x, float headingDeg, float speed, float turnDegPerSec, float arriveDistance, float dt)
        {
            Assert.Throws<ArgumentOutOfRangeException>(
                () => Homing.Step(x, 0f, headingDeg, 0f, 5f, speed, turnDegPerSec, arriveDistance, dt));
        }
    }
}
