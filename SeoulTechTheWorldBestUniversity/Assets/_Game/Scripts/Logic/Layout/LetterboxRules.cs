using System;

namespace Game.Layout
{
    /// <summary>
    /// PC 레터박스 배경(10/29 피드백 7) 계산. 게임 열(Column) 양옆 패널 영역과, 패널에 그릴 반복 무늬의 UV를 정한다.
    /// 두 패널은 화면 전체에 깔린 한 장의 무늬를 열 부분만 가린 것처럼 보이도록 같은 화면 좌표로 UV를 잡는다. 사각형은 픽셀, 좌하단 원점.
    /// </summary>
    public static class LetterboxRules
    {
        /// <summary>열 왼쪽 패널(화면 왼쪽 끝 ~ 열 왼쪽, 위아래 끝까지). 열이 화면 끝에 붙으면 너비 0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">screenWidth·screenHeight가 0 이하이거나 유한하지 않음</exception>
        public static RectF LeftPanel(RectF column, float screenWidth, float screenHeight)
        {
            RequireScreen(screenWidth, screenHeight);
            float width = Clamp(column.X, 0f, screenWidth);
            return new RectF(0f, 0f, width, screenHeight);
        }

        /// <summary>열 오른쪽 패널(열 오른쪽 ~ 화면 오른쪽 끝, 위아래 끝까지). 열이 화면 끝에 붙으면 너비 0.</summary>
        /// <exception cref="ArgumentOutOfRangeException">screenWidth·screenHeight가 0 이하이거나 유한하지 않음</exception>
        public static RectF RightPanel(RectF column, float screenWidth, float screenHeight)
        {
            RequireScreen(screenWidth, screenHeight);
            float x = Clamp(column.XMax, 0f, screenWidth);
            return new RectF(x, 0f, screenWidth - x, screenHeight);
        }

        /// <summary>
        /// 무늬가 시간에 따라 흐른 양(타일 단위, 0 이상 1 미만). velocity는 화면에서 무늬가 움직이는 방향·속도(타일/초, 예 왼쪽 아래 = (-0.1, -0.1)).
        /// UV 원점을 반대로 옮겨야 그림이 velocity 방향으로 움직이므로 -velocity × time을 0~1로 감는다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">값이 유한하지 않음</exception>
        public static (float u, float v) ScrollOffset(double time, float velocityX, float velocityY)
        {
            if (double.IsNaN(time) || double.IsInfinity(time)) throw new ArgumentOutOfRangeException(nameof(time), time, "유한한 값이어야 합니다.");
            if (!RectF.IsFinite(velocityX)) throw new ArgumentOutOfRangeException(nameof(velocityX), velocityX, "유한한 값이어야 합니다.");
            if (!RectF.IsFinite(velocityY)) throw new ArgumentOutOfRangeException(nameof(velocityY), velocityY, "유한한 값이어야 합니다.");
            return (Wrap(-velocityX * time), Wrap(-velocityY * time));
        }

        /// <summary>
        /// 패널(px)에 그릴 UV 사각형(x, y, 너비, 높이). 타일 한 장 = tilePixels px. 텍스처는 Repeat로 감는다.
        /// 화면 좌표 기준이라 왼쪽·오른쪽 패널의 무늬가 열을 사이에 두고 이어진다.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">tilePixels가 0 이하이거나 유한하지 않음</exception>
        public static (float x, float y, float width, float height) PanelUv(RectF panel, float tilePixels, (float u, float v) offset)
        {
            if (!RectF.IsFinite(tilePixels) || tilePixels <= 0f) throw new ArgumentOutOfRangeException(nameof(tilePixels), tilePixels, "0보다 큰 유한한 값이어야 합니다.");
            return (panel.X / tilePixels + offset.u, panel.Y / tilePixels + offset.v, panel.Width / tilePixels, panel.Height / tilePixels);
        }

        private static float Wrap(double value)
        {
            double f = value - Math.Floor(value);
            // 아주 작은 음수가 1.0으로 반올림되는 경우를 0으로 돌린다.
            return f >= 1.0 ? 0f : (float)f;
        }

        private static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;

        private static void RequireScreen(float width, float height)
        {
            if (!RectF.IsFinite(width) || width <= 0f) throw new ArgumentOutOfRangeException(nameof(width), width, "화면 너비는 0보다 커야 합니다.");
            if (!RectF.IsFinite(height) || height <= 0f) throw new ArgumentOutOfRangeException(nameof(height), height, "화면 높이는 0보다 커야 합니다.");
        }
    }
}
