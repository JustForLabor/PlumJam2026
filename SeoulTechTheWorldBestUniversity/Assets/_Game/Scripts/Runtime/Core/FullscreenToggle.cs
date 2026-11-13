#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// Windows 단독 실행 전체화면(10/29 피드백 7). F11로 전체화면 ↔ 창을 바꾸고, Alt+Enter(Unity 기본)로 바뀐 경우에도 해상도를 고친다(FullscreenRules).
    /// 전체화면은 모니터 해상도로 그려 게임 열 양옆에 레터박스 배경(LetterboxBackground)이 보이게 하고, 창은 StandaloneWindowSizer와 같은 크기로 되돌린다.
    /// F11은 창 메시지(OnGUI KeyDown)로 받는다: 11/13 빌드에서 Input System Keyboard에는 F11이 안 들어오고 창 메시지에는 들어왔다(Alt+Enter와 같은 경로).
    /// 씬 연결 없이 스스로 생긴다. 에디터·Android에서는 컴파일되지 않는다.
    /// </summary>
    public sealed class FullscreenToggle : MonoBehaviour
    {
        private bool _lastFullScreen;
        private bool _f11Pressed;
        private bool _f11Held;   // 키를 누르고 있을 때 반복 KeyDown을 한 번으로

        private void OnGUI()
        {
            Event e = Event.current;
            if (e.keyCode != KeyCode.F11) return;
            if (e.type == EventType.KeyDown && !_f11Held) { _f11Held = true; _f11Pressed = true; }
            else if (e.type == EventType.KeyUp) _f11Held = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject(nameof(FullscreenToggle));
            DontDestroyOnLoad(go);
            go.AddComponent<FullscreenToggle>();
        }

        private void Start() => _lastFullScreen = Screen.fullScreen;

        private void Update()
        {
            Display display = Display.main;
            if (_f11Pressed)
            {
                _f11Pressed = false;
                if (FullscreenRules.TryToggle(Screen.fullScreen, display.systemWidth, display.systemHeight,
                        StandaloneWindowSizer.HeightRatio, StandaloneWindowSizer.AspectWidth, StandaloneWindowSizer.AspectHeight,
                        out bool next, out int width, out int height))
                {
                    Screen.SetResolution(width, height, next ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
                    _lastFullScreen = next;
                }
                else
                {
                    Debug.LogWarning($"[Core] 모니터 해상도({display.systemWidth}×{display.systemHeight})를 읽지 못해 전체화면을 바꾸지 않습니다.");
                }
                return;
            }

            // Alt+Enter 등 다른 경로로 바뀐 때만 한 번 고친다(SetResolution이 다음 프레임에 반영되므로 매 프레임 고치지 않음).
            bool fullScreen = Screen.fullScreen;
            if (fullScreen == _lastFullScreen)
                return;
            _lastFullScreen = fullScreen;
            if (FullscreenRules.TryCorrect(fullScreen, Screen.width, Screen.height, display.systemWidth, display.systemHeight,
                    StandaloneWindowSizer.HeightRatio, StandaloneWindowSizer.AspectWidth, StandaloneWindowSizer.AspectHeight,
                    out int w, out int h))
                Screen.SetResolution(w, h, fullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
#endif
