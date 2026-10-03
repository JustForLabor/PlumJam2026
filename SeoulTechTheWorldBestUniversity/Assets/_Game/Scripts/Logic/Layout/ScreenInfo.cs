using System;

namespace Game.Layout
{
    /// <summary>화면 크기(px)와 Safe Area. Safe Area는 화면 안으로 교집합해서 저장한다.</summary>
    public readonly struct ScreenInfo : IEquatable<ScreenInfo>
    {
        public float Width { get; }
        public float Height { get; }
        public RectF SafeArea { get; }

        /// <exception cref="ArgumentException">크기 ≤ 0·NaN, Safe Area가 화면과 겹치지 않음</exception>
        public ScreenInfo(float width, float height, RectF safeArea)
        {
            if (!TryValidate(width, height, safeArea, out RectF clamped, out string error))
                throw new ArgumentException(error);

            Width = width;
            Height = height;
            SafeArea = clamped;
        }

        /// <summary>해상도 전환 중 0 크기처럼 예상 가능한 실패를 예외 없이 걸러낸다.</summary>
        public static bool TryCreate(float width, float height, RectF safeArea, out ScreenInfo info)
        {
            if (!TryValidate(width, height, safeArea, out _, out _))
            {
                info = default;
                return false;
            }

            info = new ScreenInfo(width, height, safeArea);
            return true;
        }

        /// <summary>default(ScreenInfo)처럼 크기가 없는 값이면 false.</summary>
        public bool IsValid => Width > 0f && Height > 0f;

        public bool Equals(ScreenInfo other) => Width == other.Width && Height == other.Height && SafeArea == other.SafeArea;
        public override bool Equals(object obj) => obj is ScreenInfo other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Width, Height, SafeArea);
        public static bool operator ==(ScreenInfo a, ScreenInfo b) => a.Equals(b);
        public static bool operator !=(ScreenInfo a, ScreenInfo b) => !a.Equals(b);
        public override string ToString() => $"{Width}x{Height} safe{SafeArea}";

        private static bool TryValidate(float width, float height, RectF safeArea, out RectF clamped, out string error)
        {
            clamped = default;

            if (!RectF.IsFinite(width) || width <= 0f)
            {
                error = $"화면 너비는 0보다 커야 합니다: {width}";
                return false;
            }

            if (!RectF.IsFinite(height) || height <= 0f)
            {
                error = $"화면 높이는 0보다 커야 합니다: {height}";
                return false;
            }

            float xMin = Math.Max(0f, safeArea.X);
            float yMin = Math.Max(0f, safeArea.Y);
            float xMax = Math.Min(width, safeArea.XMax);
            float yMax = Math.Min(height, safeArea.YMax);

            if (xMax <= xMin || yMax <= yMin)
            {
                error = $"Safe Area {safeArea}가 화면 {width}x{height}와 겹치지 않습니다.";
                return false;
            }

            clamped = new RectF(xMin, yMin, xMax - xMin, yMax - yMin);
            error = null;
            return true;
        }
    }
}
