using System;

namespace Game.Core
{
    /// <summary>
    /// 상태별 Time.timeScale(11/14 빠른 진행 = 게임 전체 배속). Paused 0, Playing은 빠른 진행이면 fastScale, 나머지 1.
    /// 히트스톱은 GameManager가 따로 덮어쓰고, 끝나면 이 값으로 돌아온다.
    /// </summary>
    public static class TimeScaleRule
    {
        /// <exception cref="ArgumentOutOfRangeException">fastScale이 1 미만·NaN·무한대</exception>
        public static float For(GameState state, bool fast, float fastScale)
        {
            if (!(fastScale >= 1f) || float.IsInfinity(fastScale))
                throw new ArgumentOutOfRangeException(nameof(fastScale), fastScale, "빠른 진행 배속은 1 이상의 유한한 값이어야 합니다. GameManager 인스펙터를 확인하세요.");
            if (state == GameState.Paused) return 0f;
            return state == GameState.Playing && fast ? fastScale : 1f;
        }
    }
}
