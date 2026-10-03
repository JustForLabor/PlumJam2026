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
        [SerializeField] private Button shopButton;
        // T32: UIRoot 프리팹에서 ShopScreen.Open을 연결한다(UI가 Meta 클래스를 직접 참조하지 않음).
        [SerializeField] private UnityEvent shopRequested = new UnityEvent();
        private void Awake() => UiBindings.Required(this, startButton, guideButton, shopButton);
        private void OnEnable()
        {
            if (!enabled) return;
            startButton.onClick.AddListener(StartRound);
            guideButton.onClick.AddListener(OpenGuide);
            shopButton.onClick.AddListener(OpenShop);
        }
        private void OnDisable()
        {
            if (startButton != null) startButton.onClick.RemoveListener(StartRound);
            if (guideButton != null) guideButton.onClick.RemoveListener(OpenGuide);
            if (shopButton != null) shopButton.onClick.RemoveListener(OpenShop);
        }
        private void StartRound() => EventManager.RaiseStartRequested();
        private void OpenGuide() => guideRequested.Invoke();
        private void OpenShop() => shopRequested.Invoke();
    }
}
