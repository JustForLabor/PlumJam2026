using System;

namespace Game.Craft
{
    /// <summary>
    /// 상점 업그레이드 레벨 → Craft 설정. 그리드 크기는 레벨 1당 가로·세로 +1(4×4 → 5×5 → 6×6), 빈 그리드 리필은 레벨 1당 +1.
    /// 최대 레벨은 MetaConfig(상점)가 정하고, 여기서는 레벨을 그대로 더한다.
    /// </summary>
    public static class CraftUpgradeRules
    {
        /// <summary>기본 판 규칙에 그리드 크기 레벨을 더한 판 규칙(MaxLevel은 그대로).</summary>
        /// <exception cref="ArgumentNullException">baseRules가 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">level이 음수이거나 결과 크기가 int 범위를 벗어남</exception>
        public static BoardRules BoardAt(BoardRules baseRules, int level)
        {
            if (baseRules == null)
                throw new ArgumentNullException(nameof(baseRules));
            if (level < 0)
                throw new ArgumentOutOfRangeException(nameof(level), level, "그리드 크기 레벨은 0 이상이어야 합니다.");
            if (level > int.MaxValue - Math.Max(baseRules.Width, baseRules.Height))
                throw new ArgumentOutOfRangeException(nameof(level), level, "그리드 크기가 int 범위를 벗어납니다.");

            return new BoardRules(baseRules.Width + level, baseRules.Height + level, baseRules.MaxLevel);
        }

        /// <summary>기본 리필 개수에 리필 레벨을 더한 개수.</summary>
        /// <exception cref="ArgumentOutOfRangeException">baseRefill·level이 음수이거나 결과가 int 범위를 벗어남</exception>
        public static int RefillAt(int baseRefill, int level)
        {
            if (baseRefill < 0)
                throw new ArgumentOutOfRangeException(nameof(baseRefill), baseRefill, "기본 리필 개수는 0 이상이어야 합니다.");
            if (level < 0)
                throw new ArgumentOutOfRangeException(nameof(level), level, "리필 레벨은 0 이상이어야 합니다.");
            if (level > int.MaxValue - baseRefill)
                throw new ArgumentOutOfRangeException(nameof(level), level, "리필 개수가 int 범위를 벗어납니다.");

            return baseRefill + level;
        }
    }
}
