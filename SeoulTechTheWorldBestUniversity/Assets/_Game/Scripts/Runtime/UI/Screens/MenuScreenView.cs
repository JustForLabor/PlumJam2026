using Game.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Game.UI
{
    public sealed class MenuScreenView : MonoBehaviour
    {
        [SerializeField] private Button startButton;
        [SerializeField] private Button guideButton;
        // T26 connects the tutorial overlay here; this screen owns no tutorial persistence.
        [SerializeField] private UnityEvent guideRequested = new UnityEvent();
        private void Awake() => UiBindings.Required(this, startButton, guideButton);
        private void OnEnable()
        {
            if (!enabled) return;
            startButton.onClick.AddListener(StartRound);
            guideButton.onClick.AddListener(OpenGuide);
        }
        private void OnDisable()
        {
            if (startButton != null) startButton.onClick.RemoveListener(StartRound);
            if (guideButton != null) guideButton.onClick.RemoveListener(OpenGuide);
        }
        private void StartRound() => EventManager.RaiseStartRequested();
        private void OpenGuide() => guideRequested.Invoke();
    }
}
