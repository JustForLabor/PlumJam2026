using System;

namespace Game.Craft
{
    /// <summary>
    /// 상점 업그레이드 레벨 → Craft 설정. 그리드 크기는 레벨 1당 가로·세로 +1(4×4 → 5×5 → 6×6), 빈 그리드 리필은 레벨 1당 +1.
    /// 최대 레벨은 MetaConfig(상점)가 정하고(리필은 10/4부터 무제한), 여기서는 레벨을 그대로 더한다. 리필은 판 칸 수에서 멈춘다(RefillOnBoard).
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

        /// <summary>리필 레벨 1당 늘어나는 블록 수 기본값(10/5 T46부터 SpawnRulesAsset 값).</summary>
        public const int DefaultRefillPerLevel = 1;

        /// <summary>기본 리필 개수에 리필 레벨을 더한 개수(레벨당 1).</summary>
        /// <exception cref="ArgumentOutOfRangeException">baseRefill·level이 음수이거나 결과가 int 범위를 벗어남</exception>
        public static int RefillAt(int baseRefill, int level) => RefillAt(baseRefill, level, DefaultRefillPerLevel);

        /// <summary>기본 리필 개수 + 리필 레벨 × 레벨당 블록 수.</summary>
        /// <exception cref="ArgumentOutOfRangeException">인자가 음수이거나 결과가 int 범위를 벗어남</exception>
        public static int RefillAt(int baseRefill, int level, int perLevel)
        {
            if (perLevel < 0)
                throw new ArgumentOutOfRangeException(nameof(perLevel), perLevel, "리필 레벨당 블록 수는 0 이상이어야 합니다. SpawnRules 에셋을 확인하세요.");
            if (baseRefill < 0)
                throw new ArgumentOutOfRangeException(nameof(baseRefill), baseRefill, "기본 리필 개수는 0 이상이어야 합니다.");
            if (level < 0)
                throw new ArgumentOutOfRangeException(nameof(level), level, "리필 레벨은 0 이상이어야 합니다.");
            long total = baseRefill + (long)level * perLevel;
            if (total > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(level), level, "리필 개수가 int 범위를 벗어납니다.");

            return (int)total;
        }

        /// <summary>
        /// 판에 실제로 넣을 빈 그리드 리필 개수 = min(기본 + 레벨 × 레벨당 블록 수, 판 칸 수). 레벨당 블록 수를 생략하면 1. 리필은 판 칸 수보다 많이 놓을 수 없고(남은 생성은 버림),
        /// 상점 리필 강화는 상한이 없어(10/4) 레벨이 커도 int 범위를 넘지 않게 칸 수에서 멈춘다.
        /// </summary>
        /// <exception cref="ArgumentNullException">board가 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">baseRefill·level이 음수</exception>
        public static int RefillOnBoard(int baseRefill, int level, BoardRules board) => RefillOnBoard(baseRefill, level, board, DefaultRefillPerLevel);

        /// <exception cref="ArgumentNullException">board가 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">baseRefill·level·perLevel이 음수</exception>
        public static int RefillOnBoard(int baseRefill, int level, BoardRules board, int perLevel)
        {
            if (perLevel < 0)
                throw new ArgumentOutOfRangeException(nameof(perLevel), perLevel, "리필 레벨당 블록 수는 0 이상이어야 합니다. SpawnRules 에셋을 확인하세요.");
            if (board == null)
                throw new ArgumentNullException(nameof(board));
            if (baseRefill < 0)
                throw new ArgumentOutOfRangeException(nameof(baseRefill), baseRefill, "기본 리필 개수는 0 이상이어야 합니다.");
            if (level < 0)
                throw new ArgumentOutOfRangeException(nameof(level), level, "리필 레벨은 0 이상이어야 합니다.");

            long cells = (long)board.Width * board.Height;
            // level × perLevel이 long을 넘지 않게 칸 수 이상이면 바로 멈춘다.
            long added = perLevel == 0 ? 0 : (level >= cells ? cells : Math.Min(cells, (long)level * perLevel));
            return (int)Math.Min(Math.Min(cells, baseRefill + added), int.MaxValue);
        }
    }
}
