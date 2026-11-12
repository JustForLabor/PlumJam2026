using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.UI
{
    /// <summary>
    /// PC 키보드 단축키(10/29 피드백). UIRoot 루트에 붙인다. 버튼과 같은 요청 이벤트만 보낸다(발행 경로만 하나 더 생김).
    ///   Space = 발사(FireNowRequested), Esc·P = 일시정지(PauseRequested) / 일시정지 중이면 재개(ResumeRequested),
    ///   F = 빠른 진행 토글(FastSpawnToggleRequested, HUD ▶▶ 버튼과 같음, 10/30).
    /// 상태별 판정은 KeyboardShortcutRules(Logic). Menu·상점·결과 화면에서는 아무것도 보내지 않아 기존 Esc 동작(메뉴 뒤로가기·상점 닫기)과 겹치지 않는다.
    /// 블록 이동(방향키·WASD)은 Craft의 SwipeInput이 맡는다.
    /// 상태는 StateChanged로, 빠른 진행 현재 값은 FastSpawnChanged로 받고, 켜질 때 GameManager.State를 한 번 읽는다(늦게 켜진 구독자 초기값).
    /// Android 뒤로 버튼은 Keyboard.current.escapeKey로 들어오므로 게임 중 뒤로 = 일시정지, 일시정지 중 뒤로 = 재개가 된다(의도한 동작, 10/30 PR #88 리뷰).
    /// 일시정지 화면에 '메뉴' 버튼이 있어 거기서 메인 메뉴로 나갈 수 있다. 실제 키보드가 없는 폰에서 Space·P·F 등은 들어오지 않는다.
    /// </summary>
    public sealed class KeyboardShortcuts : MonoBehaviour
    {
        private GameState state = GameState.Boot;
        private bool fastOn;

        private void OnEnable()
        {
            EventManager.StateChanged += OnStateChanged;
            EventManager.FastSpawnChanged += OnFastSpawnChanged;
            GameManager manager = GameManager.Instance;
            state = manager != null ? manager.State : GameState.Boot;
        }

        private void OnDisable()
        {
            EventManager.StateChanged -= OnStateChanged;
            EventManager.FastSpawnChanged -= OnFastSpawnChanged;
        }

        private void OnStateChanged(GameState from, GameState to) => state = to;

        // EnemySpawner가 받아들인 값(RoundStarted 때 초기값 포함). F는 이 값의 반대를 요청한다(▶▶ 버튼과 같은 방식).
        private void OnFastSpawnChanged(bool on) => fastOn = on;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            bool fire = keyboard.spaceKey.wasPressedThisFrame;
            bool pause = keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame;
            bool fast = keyboard.fKey.wasPressedThisFrame;
            switch (KeyboardShortcutRules.Resolve(state, fire, pause, fast))
            {
                case KeyboardCommand.FireNow: EventManager.RaiseFireNowRequested(); break;
                case KeyboardCommand.Pause: EventManager.RaisePauseRequested(); break;
                case KeyboardCommand.Resume: EventManager.RaiseResumeRequested(); break;
                case KeyboardCommand.ToggleFast: EventManager.RaiseFastSpawnToggleRequested(!fastOn); break;
            }
        }
    }
}
