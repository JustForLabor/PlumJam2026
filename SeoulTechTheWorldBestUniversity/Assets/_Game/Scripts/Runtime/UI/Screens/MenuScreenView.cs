using Game.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Game.UI
{
    // 상점 Update가 같은 뒤로가기 입력으로 오버레이를 닫기 전에 입력을 차단한다.
    [DefaultExecutionOrder(-10)]
    public sealed class MenuScreenView : MonoBehaviour
    {
        [SerializeField] private Button startButton;
        [SerializeField] private Button guideButton;
        // T26 connects the tutorial overlay here; this screen owns no tutorial persistence.
        [SerializeField] private UnityEvent guideRequested = new UnityEvent();
        [SerializeField] private Button shopButton;
        // T32: UIRoot 프리팹에서 ShopScreen.Open을 연결한다(UI가 Meta 클래스를 직접 참조하지 않음).
        [SerializeField] private UnityEvent shopRequested = new UnityEvent();
        [Tooltip("선택. PC 조작키 안내 문구(11/13). 모바일(Application.isMobilePlatform)에서는 숨긴다")]
        [SerializeField] private GameObject pcKeyHint;
        private readonly DoubleBackExit backExit = new DoubleBackExit();
        private UIScreenPanel menuPanel;
        private CanvasGroup[] overlayGroups;
        private void Awake()
        {
            menuPanel = GetComponentInParent<UIScreenPanel>();
            var canvas = GetComponentInParent<Canvas>();
            overlayGroups = canvas != null ? canvas.GetComponentsInChildren<CanvasGroup>(true) : new CanvasGroup[0];
            UiBindings.Required(this, startButton, guideButton, shopButton, menuPanel);
            if (pcKeyHint != null) pcKeyHint.SetActive(!Application.isMobilePlatform);
        }
        private void OnEnable()
        {
            if (!enabled) return;
            startButton.onClick.AddListener(StartRound);
            guideButton.onClick.AddListener(OpenGuide);
            shopButton.onClick.AddListener(OpenShop);
            EventManager.StateChanged += ResetBackExit;
        }
        private void OnDisable()
        {
            if (startButton != null) startButton.onClick.RemoveListener(StartRound);
            if (guideButton != null) guideButton.onClick.RemoveListener(OpenGuide);
            if (shopButton != null) shopButton.onClick.RemoveListener(OpenShop);
            EventManager.StateChanged -= ResetBackExit;
            backExit.Reset();
        }
        private void Update()
        {
            if (!menuPanel.IsVisible || (GameManager.Instance != null && GameManager.Instance.State != GameState.Menu) || HasBlockingOverlay())
            { backExit.Reset(); return; }
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (backExit.Press(Time.realtimeSinceStartupAsDouble)) Application.Quit();
            else ShowExitHint();
        }
        private bool HasBlockingOverlay()
        {
            foreach (var group in overlayGroups)
            {
                if (group == null || !group.gameObject.activeInHierarchy || transform.IsChildOf(group.transform)) continue;
                if (IsBlocking(group)) return true;
            }
            return false;
        }
        private static bool IsBlocking(CanvasGroup group)
        {
            if (group.alpha <= 0 || !group.blocksRaycasts) return false;
            if (group.ignoreParentGroups) return true;
            for (var parent = group.transform.parent; parent != null; parent = parent.parent)
            {
                var ancestor = parent.GetComponent<CanvasGroup>();
                if (ancestor == null) continue;
                if (ancestor.alpha <= 0 || !ancestor.blocksRaycasts) return false;
                if (ancestor.ignoreParentGroups) break;
            }
            return true;
        }
        private void ResetBackExit(GameState from, GameState to) => backExit.Reset();
        private void OnApplicationPause(bool paused)
        { if (paused) backExit.Reset(); }
        private static void ShowExitHint()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                try
                {
                    activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                    {
                        try
                        {
                            using (var toastClass = new AndroidJavaClass("android.widget.Toast"))
                            using (var toast = toastClass.CallStatic<AndroidJavaObject>("makeText", activity, "뒤로가기를 한 번 더 누르면 종료됩니다.", 0))
                                toast.Call("show");
                        }
                        finally { activity.Dispose(); }
                    }));
                }
                catch { activity.Dispose(); throw; }
            }
#endif
        }
        private void StartRound() => EventManager.RaiseStartRequested();
        private void OpenGuide() => guideRequested.Invoke();
        private void OpenShop() => shopRequested.Invoke();
    }
}
