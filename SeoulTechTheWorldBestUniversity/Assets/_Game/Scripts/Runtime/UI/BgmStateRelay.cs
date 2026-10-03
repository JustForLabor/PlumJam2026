using System;
using Game.Core;
using Game.Feedback;
using UnityEngine;

namespace Game.UI
{
    // UI owns state-to-track selection; AudioManager owns all playback and fading.
    public sealed class BgmStateRelay : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float fadeSeconds = 0.5f;
        private bool started;
        private void Awake()
        {
            if (fadeSeconds < 0 || float.IsNaN(fadeSeconds) || float.IsInfinity(fadeSeconds))
                throw new ArgumentOutOfRangeException(nameof(fadeSeconds), "BGM 전환 시간은 유한한 0 이상의 값이어야 합니다.");
        }
        private void OnEnable()
        {
            EventManager.StateChanged += Changed;
            EventManager.RoundStarted += RoundStarted;
            if (started) ReadCurrent();
        }
        private void OnDisable()
        {
            EventManager.StateChanged -= Changed;
            EventManager.RoundStarted -= RoundStarted;
        }
        private void Start() { started = true; ReadCurrent(); }
        private void ReadCurrent()
        {
            var manager = GameManager.Instance;
            if (manager == null) return;
            if (manager.State == GameState.Menu) Play(BgmId.Menu);
            else if (manager.State == GameState.Playing || manager.State == GameState.Paused || manager.State == GameState.GameOver) Play(BgmId.Battle);
        }
        private void Changed(GameState from, GameState to) { if (to == GameState.Menu) Play(BgmId.Menu); }
        private void RoundStarted() => Play(BgmId.Battle);
        private void Play(BgmId id) => AudioManager.PlayBgm(id, fadeSeconds);
    }
}
