#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// 개발 빌드·에디터 전용: 메뉴 화면 Safe Area 왼쪽 아래에 시작 웨이브 버튼(W1·W5·W9·W10)을 그린다.
    /// 고른 웨이브는 다음 '시작'부터 적용된다(EnemySpawner.DebugStartWave). 보스·후반 난이도를 바로 확인하기 위한 것.
    /// MainScene을 고치지 않도록 EnemySpawner.Awake가 같은 오브젝트에 붙인다(같은 #if 블록, Find·정적 구독 없음). 일반 빌드에는 컴파일되지 않는다.
    /// IMGUI 기본 글꼴은 한글이 없을 수 있어 글자는 영어만 쓴다.
    /// </summary>
    public sealed class DevWaveJump : MonoBehaviour
    {
        private static readonly int[] Waves = { 1, 5, 9, 10 };

        /// <summary>붙인 EnemySpawner(EnemySpawner.Awake가 넣는다).</summary>
        internal EnemySpawner spawner;

        private void OnGUI()
        {
            if (spawner == null) return; // EnemySpawner.Awake가 넣기 전(직접 붙인 경우)
            GameManager manager = GameManager.Instance;
            if (manager == null || manager.State != GameState.Menu) return;

            // 기준 160dpi로 키워 폰에서도 누를 수 있는 크기. IMGUI 좌표는 왼쪽 위 원점, safeArea는 왼쪽 아래 원점.
            float scale = Mathf.Max(1f, Screen.dpi / 160f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Rect safe = Screen.safeArea;
            float x = safe.x / scale + 8f;
            float y = (Screen.height - safe.y) / scale - 72f;

            GUI.Label(new Rect(x, y, 240f, 24f), $"DEV start wave: {spawner.DebugStartWave}");
            for (int i = 0; i < Waves.Length; i++)
            {
                if (GUI.Button(new Rect(x + i * 56f, y + 26f, 52f, 40f), "W" + Waves[i]))
                    spawner.DebugStartWave = Waves[i];
            }
        }
    }
}
#endif
