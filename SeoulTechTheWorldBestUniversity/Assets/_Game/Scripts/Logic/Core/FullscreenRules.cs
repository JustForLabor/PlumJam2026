namespace Game.Core
{
    /// <summary>
    /// Windows 단독 실행 전체화면 해상도 규칙(10/29 피드백 7). 전체화면은 모니터 해상도 그대로 그려야 게임 열 양옆에 레터박스 배경이 보인다
    /// (창 해상도 450:960으로 전체화면이 되면 Unity가 검은 띠로 늘려 배경이 안 보임). 창으로 돌아오면 WindowSizing 크기로 되돌린다.
    /// 모니터 해상도는 외부 환경 값이라 0 이하이면 false(바꾸지 않음). 비율 상수가 잘못되면 WindowSizing이 예외를 낸다.
    /// </summary>
    public static class FullscreenRules
    {
        /// <summary>F11: 지금 상태의 반대(전체화면 ↔ 창)로 갈 해상도. 전체화면 = 모니터 해상도, 창 = WindowSizing.TryFit.</summary>
        public static bool TryToggle(bool fullScreen, int monitorWidth, int monitorHeight, float heightRatio, int aspectWidth, int aspectHeight,
            out bool nextFullScreen, out int width, out int height)
        {
            nextFullScreen = !fullScreen;
            return TryTarget(nextFullScreen, monitorWidth, monitorHeight, heightRatio, aspectWidth, aspectHeight, out width, out height);
        }

        /// <summary>
        /// 다른 경로(Alt+Enter)로 전체화면·창이 바뀐 뒤 해상도를 고쳐야 하는지. 전체화면인데 모니터 해상도가 아니면 모니터 해상도로,
        /// 창인데 모니터 해상도 그대로면(전체화면에서 막 나옴) 창 크기로. 이미 맞으면 false.
        /// </summary>
        public static bool TryCorrect(bool fullScreen, int currentWidth, int currentHeight, int monitorWidth, int monitorHeight,
            float heightRatio, int aspectWidth, int aspectHeight, out int width, out int height)
        {
            width = 0;
            height = 0;
            if (monitorWidth <= 0 || monitorHeight <= 0) return false;
            bool atMonitorSize = currentWidth == monitorWidth && currentHeight == monitorHeight;
            if (fullScreen == atMonitorSize) return false;
            return TryTarget(fullScreen, monitorWidth, monitorHeight, heightRatio, aspectWidth, aspectHeight, out width, out height);
        }

        private static bool TryTarget(bool fullScreen, int monitorWidth, int monitorHeight, float heightRatio, int aspectWidth, int aspectHeight,
            out int width, out int height)
        {
            if (!fullScreen)
                return WindowSizing.TryFit(monitorWidth, monitorHeight, heightRatio, aspectWidth, aspectHeight, out width, out height);

            // 비율 상수 검증은 창 크기 계산과 같게 한다(잘못된 상수를 전체화면 쪽에서 숨기지 않음).
            WindowSizing.TryFit(1, 1, heightRatio, aspectWidth, aspectHeight, out _, out _);
            width = monitorWidth;
            height = monitorHeight;
            return monitorWidth > 0 && monitorHeight > 0;
        }
    }
}
