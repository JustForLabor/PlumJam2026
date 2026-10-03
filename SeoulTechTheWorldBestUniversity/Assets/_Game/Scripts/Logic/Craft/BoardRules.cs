using System;

namespace Game.Craft
{
    /// <summary>판 크기·최고 레벨 값 객체. MaxLevel 0 = 상한 없음(팀장 결정: 현 단계 무한 병합).</summary>
    public sealed class BoardRules
    {
        public int Width { get; }
        public int Height { get; }
        public int MaxLevel { get; }

        /// <exception cref="ArgumentOutOfRangeException">width·height &lt; 1, maxLevel &lt; 0</exception>
        public BoardRules(int width = 4, int height = 4, int maxLevel = 0)
        {
            if (width < 1) throw new ArgumentOutOfRangeException(nameof(width), width, "1 이상이어야 합니다.");
            if (height < 1) throw new ArgumentOutOfRangeException(nameof(height), height, "1 이상이어야 합니다.");
            if (maxLevel < 0) throw new ArgumentOutOfRangeException(nameof(maxLevel), maxLevel, "0(상한 없음) 이상이어야 합니다.");

            Width = width;
            Height = height;
            MaxLevel = maxLevel;
        }

        public override string ToString() => $"{Width}x{Height}, MaxLevel={(MaxLevel == 0 ? "없음" : MaxLevel.ToString())}";
    }
}
