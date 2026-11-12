using System;

namespace Game.Combat
{
    /// <summary>
    /// 전투 파티클 크기(10/29 피드백): 피해가 클수록 명중·처치 효과를 크게.
    /// 배율 = clamp(1 + perDoubling × log2(피해), 1, max). 예(0.12, 상한 2.2): 피해 1 → 1, 2 → 1.12, 16 → 1.48, 128 → 1.84, 1024 → 2.2.
    /// </summary>
    public static class VfxScale
    {
        /// <exception cref="ArgumentOutOfRangeException">damage &lt; 1, perDoubling이 음수·NaN·무한대, max가 1 미만·NaN·무한대</exception>
        public static float For(int damage, float perDoubling, float max)
        {
            if (damage < 1) throw new ArgumentOutOfRangeException(nameof(damage), damage, "피해는 1 이상이어야 합니다.");
            if (!(perDoubling >= 0f) || float.IsInfinity(perDoubling))
                throw new ArgumentOutOfRangeException(nameof(perDoubling), perDoubling, "perDoubling은 0 이상의 유한한 값이어야 합니다.");
            if (!(max >= 1f) || float.IsInfinity(max))
                throw new ArgumentOutOfRangeException(nameof(max), max, "max는 1 이상의 유한한 값이어야 합니다.");
            double scale = 1d + perDoubling * Math.Log(damage, 2d);
            return (float)Math.Max(1d, Math.Min(max, scale));
        }
    }
}
