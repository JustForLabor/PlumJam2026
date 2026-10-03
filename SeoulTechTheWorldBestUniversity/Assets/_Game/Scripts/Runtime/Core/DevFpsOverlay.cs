#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using UnityEngine;

namespace Game.Core
{
    /// <summary>
    /// 실기기 Development Build에서만 화면 위쪽(Safe Area 안)에 프레임을 표시한다. 씬 연결 없이 스스로 생긴다.
    /// 0.5초마다 평균 fps와 그 구간의 가장 긴 프레임(ms)을 갱신한다. timeScale과 무관하게 unscaledDeltaTime으로 잰다.
    /// 일반(Release) 빌드와 에디터에서는 컴파일되지 않는다.
    /// </summary>
    public sealed class DevFpsOverlay : MonoBehaviour
    {
        private const float Window = 0.5f;

        private float elapsed;
        private int frames;
        private float worst;
        private string text = "";
        private GUIStyle style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var go = new GameObject(nameof(DevFpsOverlay));
            DontDestroyOnLoad(go);
            go.AddComponent<DevFpsOverlay>();
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            elapsed += dt;
            frames++;
            if (dt > worst) worst = dt;
            if (elapsed < Window) return;
            text = $"{frames / elapsed:0} fps  max {worst * 1000f:0} ms";
            elapsed = 0f;
            frames = 0;
            worst = 0f;
        }

        private void OnGUI()
        {
            style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height * 0.018f) };
            Rect safe = Screen.safeArea;
            // safeArea는 아래가 원점, GUI는 위가 원점이다.
            var rect = new Rect(safe.x + 8f, Screen.height - safe.yMax + 4f, safe.width, style.fontSize * 1.6f);
            GUI.color = Color.black;
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            GUI.color = Color.yellow;
            GUI.Label(rect, text, style);
        }
    }
}
#endif
