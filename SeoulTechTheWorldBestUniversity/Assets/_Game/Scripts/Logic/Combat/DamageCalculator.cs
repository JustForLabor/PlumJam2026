using System;

namespace Game.Combat
{
    /// <summary>
    /// 위력 = 기본 데미지 × 배율표[level − 1]. 블록 숫자와 미사일 위력이 같은 계산식을 쓴다.
    /// 표보다 높은 레벨은 마지막 값에서 레벨마다 2배(블록 레벨 상한 없음, 10/3 결정).
    /// 결과가 int.MaxValue를 넘으면 int.MaxValue로 포화한다(예외 없음).
    /// </summary>
    public sealed class DamageCalculator
    {
        // 정확한 값이 int 범위를 넘었음을 나타내는 값.
        private const long Saturated = int.MaxValue + 1L;

        private readonly int[] multipliers;

        /// <exception cref="ArgumentNullException">multiplierByLevel이 null</exception>
        /// <exception cref="ArgumentException">빈 배열이거나 1 미만 원소가 있음</exception>
        public DamageCalculator(int[] multiplierByLevel)
        {
            if (multiplierByLevel == null)
                throw new ArgumentNullException(nameof(multiplierByLevel));
            if (multiplierByLevel.Length == 0)
                throw new ArgumentException("배율표가 비어 있습니다.", nameof(multiplierByLevel));
            for (int i = 0; i < multiplierByLevel.Length; i++)
            {
                if (multiplierByLevel[i] < 1)
                    throw new ArgumentException($"배율표[{i}] = {multiplierByLevel[i]}: 1 이상이어야 합니다.", nameof(multiplierByLevel));
            }
            multipliers = (int[])multiplierByLevel.Clone();
        }

        /// <summary>배율표 길이. 이 레벨까지는 표 값을 쓴다.</summary>
        public int TableLength => multipliers.Length;

        /// <summary>level ≤ 표 길이: base × table[level − 1]. 초과: base × 마지막 값 × 2^(level − 길이). 넘치면 int.MaxValue.</summary>
        /// <exception cref="ArgumentOutOfRangeException">baseDamage 또는 level이 1 미만(level 0 = 빈 칸)</exception>
        public int Calculate(int baseDamage, int level)
        {
            RequireBaseDamage(baseDamage);
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level), level, "1 이상이어야 합니다(0 = 빈 칸).");
            return (int)Math.Min(Exact(baseDamage, level), int.MaxValue);
        }

        /// <summary>1레벨부터 이 레벨까지는 포화 없이 정확한 값이 나온다. 기본 표·base 1이면 31. 1레벨부터 넘치면 0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">baseDamage가 1 미만</exception>
        public int MaxExactLevel(int baseDamage)
        {
            RequireBaseDamage(baseDamage);
            int level = 0;
            while (Exact(baseDamage, level + 1) <= int.MaxValue) level++;
            return level;
        }

        // 정확한 위력. int 범위를 넘으면 Saturated.
        private long Exact(int baseDamage, int level)
        {
            long multiplier;
            if (level <= multipliers.Length)
            {
                multiplier = multipliers[level - 1];
            }
            else
            {
                long exponent = (long)level - multipliers.Length;
                if (exponent >= 31) return Saturated; // 마지막 값 ≥ 1이라 2^31배면 반드시 넘친다.
                multiplier = (long)multipliers[multipliers.Length - 1] << (int)exponent; // < 2^61이라 long 안에 든다.
            }
            if (multiplier > int.MaxValue / baseDamage) return Saturated;
            return multiplier * baseDamage;
        }

        private static void RequireBaseDamage(int baseDamage)
        {
            if (baseDamage < 1)
                throw new ArgumentOutOfRangeException(nameof(baseDamage), baseDamage, "1 이상이어야 합니다.");
        }
    }
}
