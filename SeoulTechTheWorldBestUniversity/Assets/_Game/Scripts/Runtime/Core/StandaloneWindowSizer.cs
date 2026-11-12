#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Windows 단독 실행에서 시작할 때 창 크기를 모니터에 맞춘다: 높이 = 모니터 높이 × 85%, 너비는 450:960 비율 유지(WindowSizing).
    /// 고정 크기(Player Settings 450×960)는 배율 200% 화면에서 너무 작고, 키운 고정 값은 1080p 화면을 넘기 때문이다.
    /// 모니터 해상도를 읽지 못하면 Player Settings 기본 창을 그대로 두고 경고를 한 번 남긴다. 에디터·Android에서는 컴파일되지 않는다.
    /// </summary>
    public static class StandaloneWindowSizer
    {
        // FullscreenToggle이 창으로 돌아갈 때 같은 크기를 쓴다.
        internal const float HeightRatio = 0.85f;
        internal const int AspectWidth = 450;
        internal const int AspectHeight = 960;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            Display display = Display.main;
            if (!WindowSizing.TryFit(display.systemWidth, display.systemHeight, HeightRatio, AspectWidth, AspectHeight,
                    out int width, out int height))
            {
                Debug.LogWarning(
                    $"[Core] 모니터 해상도({display.systemWidth}×{display.systemHeight})를 읽지 못해 Player Settings 기본 창 크기를 그대로 씁니다.");
                return;
            }

            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            Debug.Log($"[Core] 창 크기 {width}×{height} (모니터 {display.systemWidth}×{display.systemHeight})");
        }
    }
}
#endif
