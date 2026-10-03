using System;

namespace Game.Layout
{
    /// <summary>
    /// 사각형 값 타입(Unity Rect 대체). 좌하단 원점, y 위쪽 +.
    /// LayoutResult에서는 픽셀(Screen.safeArea와 같은 좌표계), WorldMapper.ToWorld 결과에서는 월드 단위.
    /// </summary>
    public readonly struct RectF : IEquatable<RectF>
    {
        public float X { get; }
        public float Y { get; }
        public float Width { get; }
        public float Height { get; }

        /// <exception cref="ArgumentOutOfRangeException">NaN·무한대, 음수 너비·높이</exception>
        public RectF(float x, float y, float width, float height)
        {
            if (!IsFinite(x)) throw new ArgumentOutOfRangeException(nameof(x), x, "유한한 값이어야 합니다.");
            if (!IsFinite(y)) throw new ArgumentOutOfRangeException(nameof(y), y, "유한한 값이어야 합니다.");
            if (!IsFinite(width) || width < 0f) throw new ArgumentOutOfRangeException(nameof(width), width, "0 이상의 유한한 값이어야 합니다.");
            if (!IsFinite(height) || height < 0f) throw new ArgumentOutOfRangeException(nameof(height), height, "0 이상의 유한한 값이어야 합니다.");

            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public float XMax => X + Width;
        public float YMax => Y + Height;
        public float CenterX => X + Width * 0.5f;
        public float CenterY => Y + Height * 0.5f;

        /// <summary>경계 포함.</summary>
        public bool Contains(float x, float y) => x >= X && x <= XMax && y >= Y && y <= YMax;

        /// <summary>영역 안 정규화 좌표(0,0 = 좌하단, 1,1 = 우상단) → 같은 단위의 좌표.</summary>
        public (float x, float y) PointAt(float nx, float ny) => (X + nx * Width, Y + ny * Height);

        public bool Equals(RectF other) => X == other.X && Y == other.Y && Width == other.Width && Height == other.Height;
        public override bool Equals(object obj) => obj is RectF other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y, Width, Height);
        public static bool operator ==(RectF a, RectF b) => a.Equals(b);
        public static bool operator !=(RectF a, RectF b) => !a.Equals(b);
        public override string ToString() => $"(x:{X:0.##}, y:{Y:0.##}, w:{Width:0.##}, h:{Height:0.##})";

        internal static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);
    }
}
