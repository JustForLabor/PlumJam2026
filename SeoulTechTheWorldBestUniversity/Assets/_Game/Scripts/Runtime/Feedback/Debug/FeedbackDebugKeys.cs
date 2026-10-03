#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Feedback
{
    /// <summary>
    /// [개인 씬 전용] 키보드로 게임 이벤트를 직접 발행해 연출을 확인한다(Feedback 문서의 규칙 예외, MainScene에 넣지 않음).
    /// 1~6 Merged(레벨 2~7) · C ComboChanged(+1) · F Fired(레벨 1) · G Fired(레벨 8) · M Misfired · H EnemyHit(남은 HP 있음) · J EnemyHit(처치 타격 12345 → 노랑·1.3배 "12.3K")
    /// K EnemyKilled · B EnemyKilled(보스) · L EnemyReachedLine · W WaveStarted(2) · V WaveStarted(보스) · R RoundStarted · O StateChanged(→GameOver)
    /// X 타격 폭주(EnemyHit burstCount번을 한 프레임에) · Z AudioManager.StopAllSfx
    /// A 한 이동 병합 3건(레벨 2·3·4를 한 프레임에, 병합마다 ComboChanged +1. 머지음 순차 재생·콤보 배정 확인)
    /// </summary>
    public sealed class FeedbackDebugKeys : MonoBehaviour
    {
        [Tooltip("X 키 한 번에 보내는 EnemyHit 수(보이스 상한 확인용)")]
        [Min(1)] [SerializeField] private int burstCount = 40;

        private int _combo;

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            for (int i = 0; i < 6; i++)
            {
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
                    EventManager.RaiseMerged(i + 2);
            }

            if (keyboard.cKey.wasPressedThisFrame) EventManager.RaiseComboChanged(++_combo);
            if (keyboard.fKey.wasPressedThisFrame) EventManager.RaiseFired(1, 1);
            if (keyboard.gKey.wasPressedThisFrame) EventManager.RaiseFired(128, 8);
            if (keyboard.mKey.wasPressedThisFrame) EventManager.RaiseMisfired();
            if (keyboard.hKey.wasPressedThisFrame) EventManager.RaiseEnemyHit(Vector3.zero, 3, 5);
            if (keyboard.jKey.wasPressedThisFrame) EventManager.RaiseEnemyHit(Vector3.zero, 12345, 0);
            if (keyboard.kKey.wasPressedThisFrame) EventManager.RaiseEnemyKilled(Vector3.zero, 1, false);
            if (keyboard.bKey.wasPressedThisFrame) EventManager.RaiseEnemyKilled(Vector3.zero, 10, true);
            if (keyboard.lKey.wasPressedThisFrame) EventManager.RaiseEnemyReachedLine(1);
            if (keyboard.wKey.wasPressedThisFrame) EventManager.RaiseWaveStarted(2, false);
            if (keyboard.vKey.wasPressedThisFrame) EventManager.RaiseWaveStarted(5, true);
            if (keyboard.rKey.wasPressedThisFrame) { _combo = 0; EventManager.RaiseRoundStarted(); }
            if (keyboard.oKey.wasPressedThisFrame) EventManager.RaiseStateChanged(GameState.Playing, GameState.GameOver);
            if (keyboard.zKey.wasPressedThisFrame && AudioManager.Instance != null) AudioManager.Instance.StopAllSfx();

            if (keyboard.xKey.wasPressedThisFrame)
            {
                for (int i = 0; i < burstCount; i++)
                    EventManager.RaiseEnemyHit(Vector3.zero, 1, 5);
            }

            if (keyboard.aKey.wasPressedThisFrame)
            {
                for (int level = 2; level <= 4; level++)
                {
                    EventManager.RaiseComboChanged(++_combo);
                    EventManager.RaiseMerged(level);
                }
            }
        }
    }
}
#endif
