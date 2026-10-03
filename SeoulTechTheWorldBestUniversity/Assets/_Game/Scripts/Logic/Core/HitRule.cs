using System;

namespace Game.Core
{
    /// <summary>
    /// 피격 규칙(T01 확정).
    /// 위력 ≥ HP → 처치, 남는 위력은 Overflow로 알려 주되 기본은 증발.
    /// 위력 &lt; HP → HP에서 max(1, 위력 ÷ 2)만 깎는다(반감).
    /// </summary>
    public static class HitRule
    {
        /// <exception cref="ArgumentOutOfRangeException">power &lt; 1 또는 hp &lt; 1</exception>
        public static HitResult Resolve(int power, int hp)
        {
            if (power < 1)
                throw new ArgumentOutOfRangeException(nameof(power), power, "위력은 1 이상이어야 합니다.");
            if (hp < 1)
                throw new ArgumentOutOfRangeException(nameof(hp), hp, "HP는 1 이상이어야 합니다.");

            if (power >= hp)
                return new HitResult(hp, true, power - hp);

            return new HitResult(Math.Max(1, power / 2), false, 0);
        }
    }
}
