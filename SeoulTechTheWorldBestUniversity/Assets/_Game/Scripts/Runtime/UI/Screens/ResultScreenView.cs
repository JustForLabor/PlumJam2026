using Game.Core;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public sealed class ResultScreenView : MonoBehaviour
    {
        [SerializeField] private TMP_Text wave;
        [SerializeField] private TMP_Text kills;
        [SerializeField] private TMP_Text currency;
        [SerializeField] private TMP_Text duration;
        private GameState state;
        private RoundResult cached;
        private bool hasResult;
        private bool started;

        private void Awake() => UiBindings.Required(this, wave, kills, currency, duration);
        private void OnEnable()
        {
            if (!enabled) return;
            EventManager.RoundEnded += Show;
            EventManager.StateChanged += Changed;
            if (started) ReadCurrent();
        }
        private void OnDisable()
        {
            EventManager.RoundEnded -= Show;
            EventManager.StateChanged -= Changed;
        }
        private void Start() { started = true; ReadCurrent(); }
        private void ReadCurrent()
        {
            var manager = GameManager.Instance;
            if (manager == null) return;
            state = manager.State;
            if (state == GameState.GameOver) Show(manager.LastResult);
        }
        private void Changed(GameState from, GameState to)
        {
            state = to;
            if (to == GameState.Playing || to == GameState.Menu) hasResult = false;
            Refresh();
        }
        public void Show(RoundResult result)
        {
            cached = result; hasResult = true; Refresh();
        }
        private void Refresh()
        {
            if (state != GameState.GameOver || !hasResult) return;
            wave.text = cached.Wave.ToString();
            kills.text = NumberFormat.Compact(cached.Kills);
            currency.text = NumberFormat.Compact(cached.Currency);
            duration.text = UiFormat.Duration(cached.Seconds);
        }
    }
}
