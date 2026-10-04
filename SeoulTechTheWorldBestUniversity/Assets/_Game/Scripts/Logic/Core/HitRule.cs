using System;

namespace Game.Core
{
    /// <summary>
    /// 피격 규칙(T01 확정).
    /// 위력 ≥ HP → 처치, 남는 위력은 Overflow로 알려 주되 기본은 증발.
    /// 위력 &lt; HP → HP에서 max(1, floor(위력 × 약한 탄 피해 비율))만 깎는다. 비율 기본 0.5 = 지금의 max(1, 위력 ÷ 2)(반감)와 정수 결과까지 같다.
    /// 비율은 10/5 T46부터 에셋 값(EnemyData.WeakHitRatio)으로 바꿀 수 있다.
    /// </summary>
    public static class HitRule
    {
        /// <summary>약한 탄(위력 &lt; HP) 피해 비율 기본값. 0.5 = 반감(T01).</summary>
        public const float DefaultWeakHitRatio = 0.5f;

        /// <summary>반감 비율 0.5로 처리한다(Resolve(power, hp, DefaultWeakHitRatio)와 같다).</summary>
        /// <exception cref="ArgumentOutOfRangeException">power &lt; 1 또는 hp &lt; 1</exception>
        public static HitResult Resolve(int power, int hp) => Resolve(power, hp, DefaultWeakHitRatio);

        /// <param name="weakHitRatio">위력 &lt; HP일 때 피해 = max(1, floor(위력 × 이 값)). 0 이상 1 이하. 인스펙터에 보이는 값(소수 7자리)으로 곱한다.</param>
        /// <exception cref="ArgumentOutOfRangeException">power &lt; 1, hp &lt; 1, 또는 weakHitRatio가 0~1 밖·NaN</exception>
        public static HitResult Resolve(int power, int hp, float weakHitRatio)
        {
            if (!(weakHitRatio >= 0f && weakHitRatio <= 1f))
                throw new ArgumentOutOfRangeException(nameof(weakHitRatio), weakHitRatio, "약한 탄 피해 비율은 0 이상 1 이하여야 합니다. EnemyData를 확인하세요.");
            if (power < 1)
                throw new ArgumentOutOfRangeException(nameof(power), power, "위력은 1 이상이어야 합니다.");
            if (hp < 1)
                throw new ArgumentOutOfRangeException(nameof(hp), hp, "HP는 1 이상이어야 합니다.");

            if (power >= hp)
                return new HitResult(hp, true, power - hp);

            // decimal로 곱해 0.7f(0.69999999) 같은 값도 인스펙터 값 그대로 쓴다. 0.5 × 정수는 정확해 위력 ÷ 2(내림)와 같다.
            int damage = (int)Math.Floor((decimal)weakHitRatio * power);
            return new HitResult(Math.Max(1, damage), false, 0);
        }
    }
}
