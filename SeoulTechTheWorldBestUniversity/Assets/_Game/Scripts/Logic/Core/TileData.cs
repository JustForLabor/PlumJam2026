using System;

namespace Game.Core
{
    /// <summary>Craft grid 블록 한 칸의 값. Level 0 = 빈 칸, 1 이상 = 블록(레벨 상한 없음).</summary>
    public readonly struct TileData : IEquatable<TileData>
    {
        public static readonly TileData Empty = default;

        public readonly int Level;
        public readonly TileKind Kind;

        /// <exception cref="ArgumentOutOfRangeException">level &lt; 0</exception>
        public TileData(int level, TileKind kind = TileKind.Normal)
        {
            if (level < 0)
                throw new ArgumentOutOfRangeException(nameof(level), level, "Level은 0 이상이어야 합니다.");
            Level = level;
            Kind = kind;
        }

        public bool IsEmpty => Level == 0;

        public bool Equals(TileData other) => Level == other.Level && Kind == other.Kind;
        public override bool Equals(object obj) => obj is TileData other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Level, (int)Kind);
        public static bool operator ==(TileData a, TileData b) => a.Equals(b);
        public static bool operator !=(TileData a, TileData b) => !a.Equals(b);
        public override string ToString() => IsEmpty ? "Empty" : $"Lv{Level}({Kind})";
    }
}
