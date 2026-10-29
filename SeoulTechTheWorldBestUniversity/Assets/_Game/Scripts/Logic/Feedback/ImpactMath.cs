using System;

namespace Game.Feedback
{
    /// <summary>
    /// 타격감 강화(10/29 피드백): 피해량에 비례한 화면 흔들림.
    /// trauma = min(max, perDoubling × log2(피해 + 1)). 피해가 2배가 될 때마다 약 perDoubling씩 커지고 max에서 멈춘다(진폭은 trauma²).
    /// 예(0.03, 상한 0.4): 피해 2 → 0.048, 16 → 0.12, 128 → 0.21, 1024 → 0.30.
    /// </summary>
    public static class ImpactMath
    {
        /// <exception cref="ArgumentOutOfRangeException">damage &lt; 1, perDoubling·max가 음수·NaN·무한대</exception>
        public static float HitTrauma(int damage, float perDoubling, float max)
        {
            if (damage < 1) throw new ArgumentOutOfRangeException(nameof(damage), damage, "피해는 1 이상이어야 합니다.");
            RequireNonNegative(perDoubling, nameof(perDoubling));
            RequireNonNegative(max, nameof(max));
            double trauma = perDoubling * Math.Log((double)damage + 1d, 2d);
            return (float)Math.Min(max, trauma);
        }

        private static void RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
                throw new ArgumentOutOfRangeException(name, value, $"{name}는 0 이상의 유한한 값이어야 합니다.");
        }
    }
}
