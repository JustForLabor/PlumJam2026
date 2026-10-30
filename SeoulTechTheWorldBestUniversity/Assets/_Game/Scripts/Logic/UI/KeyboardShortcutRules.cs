using Game.Core;

namespace Game.UI
{
    /// <summary>키보드 단축키가 보낼 요청. 값은 저장하지 않지만 enum 규칙대로 번호를 적는다.</summary>
    public enum KeyboardCommand
    {
        None = 0,
        FireNow = 1,
        Pause = 2,
        Resume = 3,
        ToggleFast = 4,
    }

    /// <summary>
    /// PC 키보드 단축키(10/29 피드백): 발사 키(Space)·일시정지 키(Esc·P)·빠른 진행 키(F, 10/30)를 현재 상태에 맞는 요청으로 바꾼다.
    /// Playing: 일시정지 키 → Pause, 발사 키 → FireNow, 빠른 진행 키 → ToggleFast. Paused: 일시정지 키 → Resume. 그 밖의 상태는 None
    /// (Menu·상점의 Esc는 각 화면이 따로 처리한다). 한 프레임에 여러 키가 눌리면 일시정지 → 발사 → 빠른 진행 순으로 하나만.
    /// 최소 발사 간격·전환 가능 여부는 받는 쪽(FireController·GameManager·EnemySpawner)이 다시 검사한다.
    /// </summary>
    public static class KeyboardShortcutRules
    {
        public static KeyboardCommand Resolve(GameState state, bool firePressed, bool pausePressed) =>
            Resolve(state, firePressed, pausePressed, false);

        public static KeyboardCommand Resolve(GameState state, bool firePressed, bool pausePressed, bool fastPressed)
        {
            if (pausePressed)
            {
                if (state == GameState.Playing) return KeyboardCommand.Pause;
                if (state == GameState.Paused) return KeyboardCommand.Resume;
                return KeyboardCommand.None;
            }
            if (state != GameState.Playing) return KeyboardCommand.None;
            if (firePressed) return KeyboardCommand.FireNow;
            if (fastPressed) return KeyboardCommand.ToggleFast;
            return KeyboardCommand.None;
        }
    }
}
