using System;
using Game.Core;

namespace Game.Combat
{
    /// <summary>유도탄이 목표에 도착해 ReceiveHit한 뒤 할 일.</summary>
    public enum MissileHitOutcome
    {
        /// <summary>이미 죽은 적이었다(Damage 0). 소멸하지 않고 목표를 비워 다음 Step에서 다시 고른다. 위력 그대로.</summary>
        Retarget,

        /// <summary>이월: 남은 위력(Overflow)으로 다음 목표를 바로 고른다. 다음 목표가 없으면 소멸(복귀하지 않음, 10/3 결정).</summary>
        CarryOver,

        /// <summary>소멸(풀 반환).</summary>
        Expire
    }

    /// <summary>
    /// 피격 뒤 유도탄 처리 규칙(T12, 10/3 결정). 위에서부터 처음 맞는 것:
    ///   Damage == 0(이미 죽은 적, ITarget.ReceiveHit이 default를 돌려줌) → Retarget, 다음 위력 = 지금 위력.
    ///   이월 강화를 샀고 처치했고 Overflow &gt; 0 → CarryOver, 다음 위력 = Overflow.
    ///   그 밖(처치 못 함·딱 맞게 처치·이월 강화 없음) → Expire, 다음 위력 = 0.
    /// HitResult는 HitRule.Resolve만 만들므로 Killed·Damage·Overflow는 서로 어긋나지 않는다.
    /// </summary>
    public static class MissileHit
    {
        /// <param name="carryOverEnabled">이월 강화를 샀는지(FireController가 라운드 시작 때 읽어 둔 값)</param>
        /// <param name="power">ReceiveHit에 넘긴 지금 위력</param>
        /// <param name="hit">ReceiveHit 결과</param>
        /// <param name="nextPower">Retarget = power, CarryOver = Overflow, Expire = 0</param>
        /// <exception cref="ArgumentOutOfRangeException">power가 1 미만</exception>
        public static MissileHitOutcome Resolve(bool carryOverEnabled, int power, HitResult hit, out int nextPower)
        {
            if (power < 1)
                throw new ArgumentOutOfRangeException(nameof(power), power, "1 이상이어야 합니다.");

            if (hit.Damage == 0)
            {
                nextPower = power;
                return MissileHitOutcome.Retarget;
            }
            if (carryOverEnabled && hit.Killed && hit.Overflow > 0)
            {
                nextPower = hit.Overflow;
                return MissileHitOutcome.CarryOver;
            }
            nextPower = 0;
            return MissileHitOutcome.Expire;
        }
    }
}
