using System;

namespace Game.Core
{
    /// <summary>
    /// Windows 단독 실행 창 크기 계산(순수 로직). 창 높이 = 모니터 높이 × heightRatio, 너비는 기준 비율(aspectWidth:aspectHeight)을 유지한다.
    /// 세로로 긴 모니터처럼 너비가 모니터 너비 × heightRatio를 넘으면 너비 기준으로 다시 맞춘다.
    /// 모니터 해상도는 외부 환경 값이라 0 이하이면 false를 돌려 호출자가 기본 창을 쓰게 하고, 호출자가 정하는 상수는 잘못되면 예외로 막는다.
    /// </summary>
    public static class WindowSizing
    {
        public static bool TryFit(int monitorWidth, int monitorHeight, float heightRatio, int aspectWidth, int aspectHeight,
            out int width, out int height)
        {
            if (!(heightRatio > 0f && heightRatio <= 1f))
                throw new ArgumentOutOfRangeException(nameof(heightRatio), heightRatio, "[Core] heightRatio는 0 초과 1 이하여야 합니다.");
            if (aspectWidth <= 0)
                throw new ArgumentOutOfRangeException(nameof(aspectWidth), aspectWidth, "[Core] aspectWidth는 1 이상이어야 합니다.");
            if (aspectHeight <= 0)
                throw new ArgumentOutOfRangeException(nameof(aspectHeight), aspectHeight, "[Core] aspectHeight는 1 이상이어야 합니다.");

            width = 0;
            height = 0;
            if (monitorWidth <= 0 || monitorHeight <= 0) return false;

            double h = monitorHeight * (double)heightRatio;
            double w = h * aspectWidth / aspectHeight;
            double maxWidth = monitorWidth * (double)heightRatio;
            if (w > maxWidth)
            {
                w = maxWidth;
                h = w * aspectHeight / aspectWidth;
            }

            width = Math.Max(1, (int)Math.Round(w, MidpointRounding.AwayFromZero));
            height = Math.Max(1, (int)Math.Round(h, MidpointRounding.AwayFromZero));
            return true;
        }
    }
}
