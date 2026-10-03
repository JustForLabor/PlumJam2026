using System;

namespace Game.Feedback
{
    /// <summary>
    /// 배경 세로 스크롤(T25): 같은 높이 h의 타일 2장을 위아래로 이어 붙여 아래로 흘리고, 아래로 빠진 타일을 다른 타일 위로 옮긴다(교대).
    /// 상태는 위상 하나(0 이상 2h 미만, 지금까지 내려간 거리를 2h로 되돌린 값)뿐이고 두 타일의 위치는 위상에서 바로 나온다.
    ///   타일 0: 처음 가운데(0), 타일 1: 처음 위(h). 둘 다 위상만큼 내려가고 −h 이하로 빠지면 2h 위로(다른 타일 바로 위) 옮긴다.
    ///   그래서 언제나 한 장의 중심은 (−h, 0], 다른 한 장은 그보다 정확히 h 위라 두 장이 [−h/2, h/2]를 빈틈없이 덮는다.
    /// 거리 단위는 호출자가 정한다(BackgroundScroller는 타일의 부모 로컬 단위). 시간은 호출자가 거리로 바꿔 넘긴다.
    /// </summary>
    public static class ScrollMath
    {
        /// <summary>위상을 distance만큼 진행하고 [0, 2 × tileHeight)로 되돌린다.</summary>
        /// <param name="phase">지금 위상(0 이상 2 × tileHeight 미만)</param>
        /// <param name="distance">이번에 내려갈 거리(0 이상). 한 번에 2h를 넘어도 된다(긴 프레임)</param>
        /// <param name="tileHeight">타일 한 장의 높이(0보다 큼)</param>
        /// <exception cref="ArgumentOutOfRangeException">tileHeight가 0 이하·NaN·무한대, distance가 음수·NaN·무한대, phase가 범위 밖·NaN</exception>
        public static float Advance(float phase, float distance, float tileHeight)
        {
            RequirePhase(phase, tileHeight);
            ShakeChecks.NonNegative(distance, nameof(distance));
            // 양수끼리의 %는 정확한 나머지라 결과가 항상 [0, 2h)다.
            return (phase + distance) % (2f * tileHeight);
        }

        /// <summary>타일 index(0 또는 1)의 세로 위치(중심, −tileHeight 초과 tileHeight 이하). 위상 0에서 타일 0 = 0, 타일 1 = tileHeight.</summary>
        /// <exception cref="ArgumentOutOfRangeException">index가 0·1이 아님, tileHeight가 0 이하·NaN·무한대, phase가 범위 밖·NaN</exception>
        public static float TileY(float phase, float tileHeight, int index)
        {
            if (index != 0 && index != 1)
                throw new ArgumentOutOfRangeException(nameof(index), index, "index는 0 또는 1이어야 합니다(타일 2장).");
            RequirePhase(phase, tileHeight);
            float y = index * tileHeight - phase;
            return y <= -tileHeight ? y + 2f * tileHeight : y;
        }

        /// <summary>
        /// 셰이크 여유를 넣은 타일 배율 = 1 + 2 × marginPerSide. 덮을 영역의 긴 변에 딱 맞춘 타일(Cover)을 변마다 marginPerSide × 긴 변만큼 키운다.
        /// 예: 열 폭 9유닛·0.05 → 변마다 0.45유닛(셰이크 최대 이동 0.3보다 크게, Feedback 문서).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">marginPerSide가 음수·NaN·무한대</exception>
        public static float CoverScale(float marginPerSide)
        {
            ShakeChecks.NonNegative(marginPerSide, nameof(marginPerSide));
            return 1f + 2f * marginPerSide;
        }

        /// <exception cref="ArgumentOutOfRangeException">tileHeight가 0 이하·NaN·무한대, phase가 [0, 2 × tileHeight) 밖·NaN</exception>
        private static void RequirePhase(float phase, float tileHeight)
        {
            ShakeChecks.Positive(tileHeight, nameof(tileHeight));
            if (!(phase >= 0f && phase < 2f * tileHeight))
                throw new ArgumentOutOfRangeException(nameof(phase), phase, $"phase는 0 이상 2 × tileHeight({2f * tileHeight}) 미만이어야 합니다.");
        }
    }
}
