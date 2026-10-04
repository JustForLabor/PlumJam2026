using System;

namespace Game.Combat
{
    /// <summary>
    /// 유도탄이 같은 대상을 오래 쫓을수록 선회력을 올리는 규칙(10/5 T43). Homing.Step에 넘길 선회값(°/s)을 정한다.
    /// 선회 반경(속도 ÷ 각속도)이 도착 거리보다 크면 옆에 있는 대상 주위를 끝없이 맴돌 수 있어서,
    ///   ① 선회값 = 기본 선회 + 선회 가속 × 쫓은 시간(맴돌던 원이 나선으로 좁혀진다)
    ///   ② 쫓은 시간 ≥ 직진 전환 시간이면 이번 프레임에 목표 방향으로 곧장 꺾을 수 있는 값(180° ÷ dt 이상)
    /// 으로 피격 지연의 상한을 보장한다. 쫓은 시간 0이면 기본 선회 그대로라 정면 목표의 궤적은 바뀌지 않는다.
    /// </summary>
    public static class HomingTurn
    {
        /// <summary>
        /// 이번 프레임 선회값(°/s). 결과는 float 범위에서 멈춘다.
        /// directSteerAfterSec = 0이면 처음부터 곧장 꺾는다. dt = 0이면(움직이지 않는 프레임) ②를 적용하지 않는다.
        /// </summary>
        /// <param name="baseTurnDegPerSec">기본 선회(CombatConfig.MissileTurnDegPerSec)</param>
        /// <param name="turnAccelDegPerSec2">쫓은 시간 1초당 늘어나는 선회(CombatConfig.MissileTurnAccelDegPerSec2). 0이면 가속 없음</param>
        /// <param name="directSteerAfterSec">이 시간 이상 쫓으면 곧장 꺾는다(CombatConfig.MissileDirectSteerAfterSec)</param>
        /// <param name="chaseTime">지금 대상을 쫓은 시간(초, ChaseTimer.Elapsed)</param>
        /// <param name="dt">이번 프레임 시간(초)</param>
        /// <exception cref="ArgumentOutOfRangeException">인자가 음수·NaN·무한대</exception>
        public static float TurnDegPerSec(float baseTurnDegPerSec, float turnAccelDegPerSec2, float directSteerAfterSec,
                                          float chaseTime, float dt)
        {
            RequireNonNegative(baseTurnDegPerSec, nameof(baseTurnDegPerSec));
            RequireNonNegative(turnAccelDegPerSec2, nameof(turnAccelDegPerSec2));
            RequireNonNegative(directSteerAfterSec, nameof(directSteerAfterSec));
            RequireNonNegative(chaseTime, nameof(chaseTime));
            RequireNonNegative(dt, nameof(dt));

            double turn = baseTurnDegPerSec + (double)turnAccelDegPerSec2 * chaseTime;
            // ② 한 프레임에 최대 180°를 돌 수 있으면 어느 방향이든 목표 방향으로 바로 맞춰진다(Homing.Step ③).
            if (dt > 0f && chaseTime >= directSteerAfterSec) turn = Math.Max(turn, 180d / dt);
            return (float)Math.Min(turn, float.MaxValue);
        }

        private static void RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, "0 이상의 유한한 값이어야 합니다. CombatConfig 미사일 값을 확인하세요.");
        }
    }

    /// <summary>
    /// 유도탄이 지금 대상을 쫓은 시간(10/5 T43). 쫓는 대상이 실제로 바뀔 때만 0으로 돌린다.
    /// 대상 = (오브젝트, 생애 번호). null은 '대기 위치로 복귀'이고, 같은 오브젝트라도 생애 번호가 다르면 풀에서 다시 나온 다른 적이다.
    /// 복귀 중에는 매 프레임 다시 골라도 계속 null이므로(null → null) 시간이 이어진다.
    /// </summary>
    public sealed class ChaseTimer
    {
        private object target;
        private int targetSpawnId;

        /// <summary>지금 대상을 쫓은 시간(초).</summary>
        public float Elapsed { get; private set; }

        /// <summary>새로 출격: 대상과 시간을 모두 비운다(대상 null·0초).</summary>
        public void Reset()
        {
            target = null;
            targetSpawnId = 0;
            Elapsed = 0f;
        }

        /// <summary>
        /// 쫓을 대상을 알린다. 지금 대상과 다르면(오브젝트가 다르거나 생애 번호가 다름) 0초부터, 같으면 그대로 이어 잰다.
        /// null(복귀)이면 spawnId는 무시한다. 바뀌었으면 true.
        /// </summary>
        public bool Follow(object next, int spawnId)
        {
            int nextId = next != null ? spawnId : 0;
            if (ReferenceEquals(next, target) && nextId == targetSpawnId) return false;
            target = next;
            targetSpawnId = nextId;
            Elapsed = 0f;
            return true;
        }

        /// <summary>쫓은 시간을 dt만큼 늘린다. float 범위에서 멈춘다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 음수·NaN·무한대</exception>
        public void Tick(float dt)
        {
            if (!(dt >= 0f) || float.IsInfinity(dt))
                throw new ArgumentOutOfRangeException(nameof(dt), dt, "0 이상의 유한한 값이어야 합니다.");
            Elapsed = (float)Math.Min((double)Elapsed + dt, float.MaxValue);
        }
    }
}
