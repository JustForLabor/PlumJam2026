using System;

namespace Game.Combat
{
    /// <summary>
    /// 상점 기본 데미지 강화의 위력 보너스(10/29 피드백): 강화 단계마다 모든 블록 위력 +percentPerLevel%(선형, 소수점 버림).
    /// 위력 = floor(위력 × (100 + 단계 × percentPerLevel) / 100). 결과는 원래 위력 이상이고 int 상한에서 멈춘다.
    /// 예(10%): 위력 16 → 1단계 17, 5단계 24, 10단계 32.
    /// </summary>
    public static class UpgradeDamage
    {
        /// <exception cref="ArgumentOutOfRangeException">power &lt; 1, upgradeLevel &lt; 0 또는 percentPerLevel &lt; 0</exception>
        public static int Apply(int power, int upgradeLevel, int percentPerLevel)
        {
            if (power < 1) throw new ArgumentOutOfRangeException(nameof(power), power, "위력은 1 이상이어야 합니다.");
            if (upgradeLevel < 0) throw new ArgumentOutOfRangeException(nameof(upgradeLevel), upgradeLevel, "강화 단계는 0 이상이어야 합니다.");
            if (percentPerLevel < 0) throw new ArgumentOutOfRangeException(nameof(percentPerLevel), percentPerLevel, "단계당 퍼센트는 0 이상이어야 합니다.");

            long factor = 100L + (long)upgradeLevel * percentPerLevel;   // int × int라 long을 넘지 않음
            if (factor > long.MaxValue / power) return int.MaxValue;
            long value = power * factor / 100L;
            return (int)Math.Min(value, int.MaxValue);
        }
    }
}
