using System;
using Game.Core;

namespace Game.Combat
{
    /// <summary>유도탄이 살아 있는 목표에 도착해 ReceiveHit한 뒤 할 일.</summary>
    public enum MissileHitOutcome
    {
        /// <summary>이월: 남은 위력(Overflow)으로 다음 목표를 바로 고른다. 다음 목표가 없으면 소멸(복귀하지 않음, 10/3 결정).</summary>
        CarryOver,

        /// <summary>소멸(풀 반환).</summary>
        Expire
    }

    /// <summary>
    /// 피격 뒤 유도탄 처리 규칙(T12, 10/3 결정). 위에서부터 처음 맞는 것:
    ///   이월이 켜졌고 처치했고 Overflow &gt; 0 → CarryOver, 다음 위력 = Overflow.
    ///   그 밖(처치 못 함·딱 맞게 처치·이월 꺼짐) → Expire, 다음 위력 = 0.
    /// hit는 살아 있는 대상의 결과(HitRule.Resolve, Damage ≥ 1)여야 한다. Missile은 Step 시작에서 목표 생존을 확인하고
    /// 그 사이 다른 코드가 끼지 않으므로 죽은 대상의 결과(default, Damage 0)가 오는 것은 호출 쪽 오류다.
    /// HitResult는 HitRule.Resolve만 만들므로 Killed·Damage·Overflow는 서로 어긋나지 않는다.
    /// </summary>
    public static class MissileHit
    {
        /// <param name="carryOverEnabled">이월이 켜졌는지(CombatConfig 기본 켜짐 또는 이월 강화, FireController가 라운드 시작 때 읽어 둔 값)</param>
        /// <param name="power">ReceiveHit에 넘긴 지금 위력</param>
        /// <param name="hit">살아 있는 대상의 ReceiveHit 결과</param>
        /// <param name="nextPower">CarryOver = Overflow, Expire = 0</param>
        /// <exception cref="ArgumentOutOfRangeException">power가 1 미만</exception>
        /// <exception cref="ArgumentException">hit.Damage가 1 미만(죽은 대상의 결과)</exception>
        public static MissileHitOutcome Resolve(bool carryOverEnabled, int power, HitResult hit, out int nextPower)
        {
            if (power < 1)
                throw new ArgumentOutOfRangeException(nameof(power), power, "1 이상이어야 합니다.");
            if (hit.Damage < 1)
                throw new ArgumentException(
                    $"[Combat] 피격 결과의 Damage가 {hit.Damage}입니다. 살아 있는 대상의 결과(HitRule.Resolve)는 1 이상입니다. " +
                    "죽은 대상의 결과(default)를 넘기지 않았는지, ReceiveHit 전에 목표 생존을 확인했는지 보세요.", nameof(hit));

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
