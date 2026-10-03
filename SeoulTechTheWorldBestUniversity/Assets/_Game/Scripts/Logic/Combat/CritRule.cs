using System;

namespace Game.Combat
{
    /// <summary>
    /// 치명타 규칙(10/4 T38). 발사 때 미사일 1발마다 한 번 판정해 그 미사일의 위력에 배율을 곱한다(명중·이월 규칙은 그대로).
    /// 확률 = 업그레이드 레벨 × 레벨당 확률(1 이상이면 항상). 난수는 호출자가 주입한다(테스트에서 결정적).
    /// </summary>
    public static class CritRule
    {
        /// <summary>레벨의 치명타 확률 [0, 1]. level × chancePerLevel이 1을 넘으면 1.</summary>
        /// <exception cref="ArgumentOutOfRangeException">level이 0 미만, chancePerLevel이 0 미만·NaN·무한대</exception>
        public static float ChanceAt(int level, float chancePerLevel)
        {
            if (level < 0)
                throw new ArgumentOutOfRangeException(nameof(level), level, "치명타 업그레이드 레벨은 0 이상이어야 합니다.");
            if (!(chancePerLevel >= 0f) || float.IsInfinity(chancePerLevel))
                throw new ArgumentOutOfRangeException(nameof(chancePerLevel), chancePerLevel, "레벨당 치명타 확률은 0 이상의 유한한 값이어야 합니다. CombatConfig를 확인하세요.");
            return (float)Math.Min(1d, (double)level * chancePerLevel);
        }

        /// <summary>
        /// 이번 발사가 치명타인가. random.NextDouble()을 항상 한 번 쓰고 그 값이 chance보다 작으면 true(0이면 항상 false, 1이면 항상 true).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">chance가 [0, 1] 밖이거나 NaN</exception>
        /// <exception cref="ArgumentNullException">random이 null</exception>
        public static bool Roll(float chance, Random random)
        {
            if (!(chance >= 0f && chance <= 1f))
                throw new ArgumentOutOfRangeException(nameof(chance), chance, "치명타 확률은 0 이상 1 이하여야 합니다.");
            if (random == null) throw new ArgumentNullException(nameof(random));
            return random.NextDouble() < chance;
        }

        /// <summary>치명타 위력 = power × multiplier. int 범위를 넘으면 int.MaxValue로 포화(DamageCalculator와 같은 규칙).</summary>
        /// <exception cref="ArgumentOutOfRangeException">power 또는 multiplier가 1 미만</exception>
        public static int Apply(int power, int multiplier)
        {
            if (power < 1)
                throw new ArgumentOutOfRangeException(nameof(power), power, "위력은 1 이상이어야 합니다.");
            if (multiplier < 1)
                throw new ArgumentOutOfRangeException(nameof(multiplier), multiplier, "치명타 배율은 1 이상이어야 합니다. CombatConfig를 확인하세요.");
            return (int)Math.Min(int.MaxValue, (long)power * multiplier);
        }
    }
}
