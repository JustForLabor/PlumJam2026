using System;

namespace Game.Layout
{
    /// <summary>
    /// 픽셀 ↔ 월드 변환과 카메라 값 계산. Camera API를 쓰지 않는다.
    /// 월드 원점 = Column 하단 중앙, 1유닛 = Column.Width / ColumnWorldWidth px, y 위쪽 +.
    /// </summary>
    public sealed class WorldMapper
    {
        private readonly float _originX;
        private readonly float _originY;

        public float PixelsPerUnit { get; }

        /// <summary>= Screen.Height / (2 × PixelsPerUnit). 화면 전체가 viewport.</summary>
        public float OrthoSize { get; }

        /// <summary>화면 중심의 월드 좌표 = 카메라 위치.</summary>
        public (float x, float y) CameraCenter { get; }

        /// <exception cref="ArgumentException">columnWorldWidth ≤ 0, 너비 0인 열, 잘못된 화면</exception>
        internal WorldMapper(ScreenInfo screen, RectF column, float columnWorldWidth)
        {
            if (!screen.IsValid) throw new ArgumentException("화면 크기가 없습니다.", nameof(screen));
            if (!RectF.IsFinite(columnWorldWidth) || columnWorldWidth <= 0f)
                throw new ArgumentException($"columnWorldWidth는 0보다 커야 합니다: {columnWorldWidth}", nameof(columnWorldWidth));
            if (column.Width <= 0f) throw new ArgumentException("열 너비가 0입니다.", nameof(column));

            _originX = column.CenterX;
            _originY = column.Y;
            PixelsPerUnit = column.Width / columnWorldWidth;
            OrthoSize = screen.Height / (2f * PixelsPerUnit);
            CameraCenter = ToWorld(screen.Width * 0.5f, screen.Height * 0.5f);
        }

        public (float x, float y) ToWorld(float px, float py) => ((px - _originX) / PixelsPerUnit, (py - _originY) / PixelsPerUnit);

        public (float x, float y) ToPixel(float wx, float wy) => (wx * PixelsPerUnit + _originX, wy * PixelsPerUnit + _originY);

        /// <summary>픽셀 사각형 → 월드 사각형(반환 RectF는 월드 단위).</summary>
        public RectF ToWorld(RectF pixelRect)
        {
            (float x, float y) = ToWorld(pixelRect.X, pixelRect.Y);
            return new RectF(x, y, pixelRect.Width / PixelsPerUnit, pixelRect.Height / PixelsPerUnit);
        }
    }
}
