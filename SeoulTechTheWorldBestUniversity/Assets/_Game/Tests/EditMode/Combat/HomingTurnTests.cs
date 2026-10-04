using System;
using Game.Combat;
using NUnit.Framework;

namespace Game.Tests.CombatTests
{
    public class HomingTurnTests
    {
        // CombatConfig 기본값(10/5): 속도 1.5 × 전장 높이, 기본 선회 720°/s, 선회 가속 2880°/s², 직진 전환 1.2초, 도착 거리 0.3.
        private const float SpeedRatio = 1.5f;
        private const float BaseTurn = 720f;
        private const float Accel = 2880f;
        private const float DirectAfter = 1.2f;
        private const float Arrive = 0.3f;
        private const float Dt = 1f / 60f;

        // ⓐ 적이 미사일 바로 옆(진행 방향에서 90°), 선회 반경 안쪽·위(정지). 지금 값(가속 0·안전망 없음)이면 선회 원 중심 근처라 영원히 맴돈다.
        [TestCase(10f, 1f)] [TestCase(10f, 0.6f)] [TestCase(10f, 0.3f)] [TestCase(14f, 1f)] [TestCase(14f, 0.5f)]
        public void SideTarget_OldRuleCirclesTwoSeconds_NewRuleHitsWithinDirectSteerPlusOne(float battlefieldHeight, float radiusFactor)
        {
            float speed = SpeedRatio * battlefieldHeight;
            float radius = speed / (BaseTurn * (float)Math.PI / 180f); // 선회 반경 = 속도 ÷ 각속도(rad/s)
            float targetX = radius * radiusFactor;                    // 위(+Y)를 보고 출발, 적은 오른쪽 90°

            Assert.That(HitTime(speed, targetX, 0f, 0f, float.MaxValue, 2f), Is.Null, "지금 값: 2초 안에 못 맞힘(맴돌기)");
            float? hit = HitTime(speed, targetX, 0f, Accel, DirectAfter, DirectAfter + 1f);
            Assert.That(hit, Is.Not.Null, "새 규칙: 직진 전환 + 1초 안에 명중");
            Assert.That(hit.Value, Is.LessThanOrEqualTo(DirectAfter + 1f));
        }

        // 가속만으로도(안전망 없이) 나선으로 좁혀져 맞힌다.
        [Test]
        public void SideTarget_AccelerationAlone_SpiralsIn()
        {
            float speed = SpeedRatio * 10f;
            float radius = speed / (BaseTurn * (float)Math.PI / 180f);
            Assert.That(HitTime(speed, radius, 0f, Accel, float.MaxValue, 2f), Is.Not.Null);
        }

        // ⓑ 목표가 정면이면 선회할 일이 없어 가속·안전망이 궤적을 바꾸지 않는다.
        [TestCase(0f, 5f)] [TestCase(0f, 12f)] [TestCase(0.01f, 8f)]
        public void FrontTarget_SameTrajectoryAsOldRule(float targetX, float targetY)
        {
            float speed = SpeedRatio * 10f;
            float oldX = 0f, oldY = 0f, oldH = 0f, newX = 0f, newY = 0f, newH = 0f;
            for (int i = 0; i < 600; i++)
            {
                float chase = i * Dt;
                HomingStep a = Homing.Step(oldX, oldY, oldH, targetX, targetY, speed, BaseTurn, Arrive, Dt);
                HomingStep b = Homing.Step(newX, newY, newH, targetX, targetY, speed,
                                           HomingTurn.TurnDegPerSec(BaseTurn, Accel, DirectAfter, chase, Dt), Arrive, Dt);
                Assert.That(b.X, Is.EqualTo(a.X), $"step {i}");
                Assert.That(b.Y, Is.EqualTo(a.Y), $"step {i}");
                Assert.That(b.HeadingDeg, Is.EqualTo(a.HeadingDeg), $"step {i}");
                Assert.That(b.Arrived, Is.EqualTo(a.Arrived), $"step {i}");
                if (a.Arrived) return;
                oldX = a.X; oldY = a.Y; oldH = a.HeadingDeg; newX = b.X; newY = b.Y; newH = b.HeadingDeg;
            }
            Assert.Fail("정면 목표에 도착하지 못함");
        }

        [TestCase(0f, 720f)] [TestCase(0.25f, 1440f)] [TestCase(0.5f, 2160f)] [TestCase(1f, 3600f)]
        public void TurnDegPerSec_BeforeDirectSteer_IsBasePlusAccelTimesChase(float chase, float expected)
            => Assert.That(HomingTurn.TurnDegPerSec(BaseTurn, Accel, DirectAfter, chase, Dt), Is.EqualTo(expected).Within(1e-3f));

        [TestCase(1.2f)] [TestCase(5f)]
        public void TurnDegPerSec_AfterDirectSteer_CanTurn180InOneFrame(float chase)
            => Assert.That(HomingTurn.TurnDegPerSec(BaseTurn, Accel, DirectAfter, chase, Dt) * Dt, Is.GreaterThanOrEqualTo(180f));

        [Test]
        public void DirectSteer_HeadingSnapsToTarget()
        {
            // 목표가 정반대(뒤)여도 한 프레임에 목표 방향을 본다.
            float turn = HomingTurn.TurnDegPerSec(BaseTurn, 0f, DirectAfter, DirectAfter, Dt);
            HomingStep step = Homing.Step(0f, 0f, 0f, 0f, -5f, 15f, turn, Arrive, Dt);
            Assert.That(Math.Abs(step.HeadingDeg), Is.EqualTo(180f).Within(1e-3f));
        }

        [Test]
        public void TurnDegPerSec_ZeroAccel_NoSafety_IsBase()
            => Assert.That(HomingTurn.TurnDegPerSec(BaseTurn, 0f, float.MaxValue, 100f, Dt), Is.EqualTo(BaseTurn));

        [Test]
        public void TurnDegPerSec_ZeroDt_NoDirectSteer()
            => Assert.That(HomingTurn.TurnDegPerSec(BaseTurn, 0f, 0f, 5f, 0f), Is.EqualTo(BaseTurn));

        [Test]
        public void TurnDegPerSec_Huge_SaturatesToFloatMax()
            => Assert.That(HomingTurn.TurnDegPerSec(float.MaxValue, float.MaxValue, 10f, 1e30f, Dt), Is.EqualTo(float.MaxValue));

        [TestCase(-1f, 0f, 0f, 0f, 0.1f)] [TestCase(720f, -1f, 0f, 0f, 0.1f)] [TestCase(720f, 0f, -1f, 0f, 0.1f)]
        [TestCase(720f, 0f, 0f, -1f, 0.1f)] [TestCase(720f, 0f, 0f, 0f, -0.1f)]
        [TestCase(float.NaN, 0f, 0f, 0f, 0.1f)] [TestCase(720f, float.PositiveInfinity, 0f, 0f, 0.1f)] [TestCase(720f, 0f, float.NaN, 0f, 0.1f)]
        public void TurnDegPerSec_InvalidArgument_Throws(float baseTurn, float accel, float directAfter, float chase, float dt)
            => Assert.Throws<ArgumentOutOfRangeException>(() => HomingTurn.TurnDegPerSec(baseTurn, accel, directAfter, chase, dt));

        // ⓒ 쫓은 시간은 대상이 실제로 바뀔 때만 0으로.
        [Test]
        public void ChaseTimer_ResetsOnlyWhenTargetChanges()
        {
            var timer = new ChaseTimer();
            object enemyA = new object(), enemyB = new object();

            Assert.That(timer.Follow(null, 0), Is.False, "출격 직후 복귀(null) = 처음 상태와 같음");
            timer.Tick(0.5f);
            Assert.That(timer.Follow(null, 0), Is.False, "복귀 중 null → null은 유지");
            Assert.That(timer.Follow(null, 7), Is.False, "null이면 생애 번호는 무시");
            Assert.That(timer.Elapsed, Is.EqualTo(0.5f));

            Assert.That(timer.Follow(enemyA, 1), Is.True, "대기 위치 → 적");
            Assert.That(timer.Elapsed, Is.EqualTo(0f));
            timer.Tick(0.3f);
            Assert.That(timer.Follow(enemyA, 1), Is.False, "같은 적·같은 생애");
            Assert.That(timer.Elapsed, Is.EqualTo(0.3f));

            Assert.That(timer.Follow(enemyA, 2), Is.True, "같은 오브젝트라도 풀에서 다시 나온 다른 적");
            timer.Tick(0.2f);
            Assert.That(timer.Follow(enemyB, 5), Is.True, "다른 적(이월·목표 사망 뒤 재지정)");
            Assert.That(timer.Elapsed, Is.EqualTo(0f));
            timer.Tick(0.4f);
            Assert.That(timer.Follow(null, 0), Is.True, "적 → 대기 위치");
            Assert.That(timer.Elapsed, Is.EqualTo(0f));
        }

        [Test]
        public void ChaseTimer_Reset_ClearsTargetAndTime()
        {
            var timer = new ChaseTimer();
            object enemy = new object();
            timer.Follow(enemy, 1); timer.Tick(1f);
            timer.Reset();
            Assert.That(timer.Elapsed, Is.EqualTo(0f));
            Assert.That(timer.Follow(enemy, 1), Is.True, "Reset 뒤에는 같은 적도 새 대상");
        }

        [TestCase(-0.1f)] [TestCase(float.NaN)] [TestCase(float.PositiveInfinity)]
        public void ChaseTimer_InvalidDt_Throws(float dt)
            => Assert.Throws<ArgumentOutOfRangeException>(() => new ChaseTimer().Tick(dt));

        [Test]
        public void ChaseTimer_Saturates()
        {
            var timer = new ChaseTimer();
            timer.Tick(float.MaxValue); timer.Tick(float.MaxValue);
            Assert.That(timer.Elapsed, Is.EqualTo(float.MaxValue));
        }

        // (0, 0)에서 위를 보고 출발해 정지한 목표를 쫓는다. maxSeconds 안에 도착하면 그 시각, 아니면 null.
        private static float? HitTime(float speed, float targetX, float targetY, float accel, float directAfter, float maxSeconds)
        {
            float x = 0f, y = 0f, heading = 0f;
            int steps = (int)Math.Round(maxSeconds / Dt);
            for (int i = 0; i < steps; i++)
            {
                float turn = HomingTurn.TurnDegPerSec(BaseTurn, accel, directAfter, i * Dt, Dt);
                HomingStep step = Homing.Step(x, y, heading, targetX, targetY, speed, turn, Arrive, Dt);
                if (step.Arrived) return (i + 1) * Dt;
                x = step.X; y = step.Y; heading = step.HeadingDeg;
            }
            return null;
        }
    }
}
