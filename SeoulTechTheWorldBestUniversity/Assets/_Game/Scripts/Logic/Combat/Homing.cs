using System;

namespace Game.Combat
{
    /// <summary>Homing.Step 한 번의 결과(2D, 월드 유닛).</summary>
    public readonly struct HomingStep
    {
        public readonly float X;
        public readonly float Y;

        /// <summary>새 진행 방향(도). (−180, 180], 0 = 위(+Y), 양수 = 반시계(Unity Z 회전과 같음).</summary>
        public readonly float HeadingDeg;

        /// <summary>목표에 도착했는지. 터널링 판정으로 도착했으면 X·Y = 목표 위치. dt = 0이면 항상 false.</summary>
        public readonly bool Arrived;

        internal HomingStep(float x, float y, float headingDeg, bool arrived)
        {
            X = x;
            Y = y;
            HeadingDeg = headingDeg;
            Arrived = arrived;
        }

        public override string ToString() => $"({X}, {Y}) {HeadingDeg}° Arrived={Arrived}";
    }

    /// <summary>
    /// 유도탄 한 프레임 이동 규칙(2D, z 무시). 방향은 도 단위로 0 = 위(+Y), 양수 = 반시계(Unity Z 회전과 같다).
    /// 순서(T12, 10/3 결정):
    ///   ① dt = 0이면 그대로(이동·선회 없음, 도착 거리 안이어도 도착 아님). 일시정지·히트스톱 프레임은 아무 일도 일어나지 않는다.
    ///   ② 이미 도착 거리 안이면 움직이지 않고 도착.
    ///   ③ 목표 쪽으로 최대 turnDegPerSec × dt만큼 돌린다(Mathf.MoveTowardsAngle과 같다: 가까운 쪽, 정반대면 반시계).
    ///   ④ 이번 이동량 = speed × dt가 남은 거리 이상이면 목표 위치에서 도착(한 프레임에 지나쳐 버리는 터널링 방지).
    ///      방향이 목표를 향하지 않아도 이동량만 보고 도착으로 친다.
    ///   ⑤ 아니면 새 방향으로 이동량만큼 전진하고, 전진한 자리가 도착 거리 안이면 도착.
    /// 선회가 느리면 가까운 목표 주위를 맴돌 수 있다(선회 반경 = 속도 / 각속도, CombatConfig 참고).
    /// 대기 위치로 복귀할 때도 목표만 바꿔 같은 규칙을 쓴다.
    /// </summary>
    public static class Homing
    {
        private const double DegToRad = Math.PI / 180d;
        private const double RadToDeg = 180d / Math.PI;

        /// <param name="speed">초당 이동 거리(월드 유닛)</param>
        /// <param name="turnDegPerSec">초당 최대 선회 각도(도)</param>
        /// <param name="arriveDistance">이 거리 안이면 도착(월드 유닛)</param>
        /// <param name="dt">경과 시간(초). scaled dt. 0이면 위치·방향 그대로이고 도착하지 않는다</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// 인자 중 NaN·무한대가 있거나, speed·turnDegPerSec·arriveDistance·dt가 0 미만
        /// </exception>
        public static HomingStep Step(float x, float y, float headingDeg, float targetX, float targetY,
                                      float speed, float turnDegPerSec, float arriveDistance, float dt)
        {
            RequireFinite(x, nameof(x));
            RequireFinite(y, nameof(y));
            RequireFinite(headingDeg, nameof(headingDeg));
            RequireFinite(targetX, nameof(targetX));
            RequireFinite(targetY, nameof(targetY));
            RequireNonNegative(speed, nameof(speed));
            RequireNonNegative(turnDegPerSec, nameof(turnDegPerSec));
            RequireNonNegative(arriveDistance, nameof(arriveDistance));
            RequireNonNegative(dt, nameof(dt));

            double heading = Normalize(headingDeg);

            // ① 시간이 흐르지 않았다. 도착 판정도 하지 않는다(멈춘 동안 피격이 일어나지 않게).
            if (dt == 0f) return new HomingStep(x, y, (float)heading, false);

            double dx = (double)targetX - x;
            double dy = (double)targetY - y;
            double remaining = Math.Sqrt(dx * dx + dy * dy);

            // ② 이미 도착 거리 안. 남은 거리 0도 여기서 끝나므로 아래에서 방향을 구할 수 없는 경우가 없다.
            if (remaining <= arriveDistance) return new HomingStep(x, y, (float)heading, true);

            // ③ 선회. 목표 방향 = 위(+Y)에서 반시계로 잰 각도 = Vector2.SignedAngle(Vector2.up, 목표 − 위치).
            double desired = Math.Atan2(-dx, dy) * RadToDeg;
            double maxTurn = (double)turnDegPerSec * dt;
            double delta = DeltaAngle(heading, desired);
            heading = Math.Abs(delta) <= maxTurn ? desired : Normalize(heading + Math.Sign(delta) * maxTurn);

            // ④ 터널링 방지.
            double travel = (double)speed * dt;
            if (travel >= remaining) return new HomingStep(targetX, targetY, (float)heading, true);

            // ⑤ 전진. 방향 θ의 단위 벡터 = (−sin θ, cos θ).
            double rad = heading * DegToRad;
            double nx = x - Math.Sin(rad) * travel;
            double ny = y + Math.Cos(rad) * travel;
            double ndx = targetX - nx;
            double ndy = targetY - ny;
            bool arrived = Math.Sqrt(ndx * ndx + ndy * ndy) <= arriveDistance;
            return new HomingStep((float)nx, (float)ny, (float)heading, arrived);
        }

        // (−180, 180]로 맞춘다. C#의 %는 피제수 부호를 따른다.
        private static double Normalize(double degrees)
        {
            double d = degrees % 360d;
            if (d > 180d) d -= 360d;
            else if (d <= -180d) d += 360d;
            return d;
        }

        // current에서 target까지 가장 짧게 도는 각도(−180, 180]. Mathf.DeltaAngle과 같이 정반대(180)는 양수(반시계).
        private static double DeltaAngle(double current, double target)
        {
            double d = (target - current) % 360d;
            if (d < 0d) d += 360d;
            if (d > 180d) d -= 360d;
            return d;
        }

        private static void RequireFinite(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, "유한한 값이어야 합니다.");
        }

        // 무한대도 막는다(0 × 무한대 = NaN이 위치로 번지지 않게).
        private static void RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, "0 이상의 유한한 값이어야 합니다.");
        }
    }
}
