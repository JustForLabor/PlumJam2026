using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Feedback
{
    /// <summary>
    /// 큰 한 발 화면 플래시(10/29 피드백). UIRoot Hud 맨 뒤의 전체 화면 Image에 붙인다(HUD 위젯은 그 위에 그려짐).
    /// Fired(power, level)에서 level ≥ settings.BigShotLevel이면 불투명도 BigShotFlashAlpha에서 BigShotFlashSeconds 동안 0으로 줄인다(unscaled).
    /// 셰이크·히트스톱은 FeedbackDirector가 같은 Fired로 낸다. 이벤트 구독만 하고 발행하지 않는다.
    /// 라운드 시작·메뉴에서 즉시 끈다. 입력은 막지 않는다(raycastTarget 끔).
    /// </summary>
    public sealed class ScreenFlash : MonoBehaviour
    {
        [Tooltip("FeedbackSettings 에셋(큰 한 발 레벨·불투명도·시간)")]
        [SerializeField] private FeedbackSettings settings;
        [Tooltip("전체 화면을 덮는 Image(raycastTarget 끔)")]
        [SerializeField] private Graphic graphic;
        [SerializeField] private Color color = Color.white;

        private float _peak;
        private float _remaining;

        private void Awake()
        {
            if (settings == null || graphic == null)
            {
                Debug.LogError("[Feedback] ScreenFlash: settings·graphic을 연결하세요.", this);
                enabled = false;
                return;
            }
            graphic.raycastTarget = false;
            Clear();
        }

        private void OnEnable()
        {
            if (graphic == null) return;
            EventManager.Fired += OnFired;
            EventManager.RoundStarted += Clear;
            EventManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            EventManager.Fired -= OnFired;
            EventManager.RoundStarted -= Clear;
            EventManager.StateChanged -= OnStateChanged;
            if (graphic != null) Clear();
        }

        private void OnFired(int power, int level)
        {
            if (level < settings.BigShotLevel || settings.BigShotFlashAlpha <= 0f) return;
            _peak = settings.BigShotFlashAlpha;
            _remaining = settings.BigShotFlashSeconds;
            Apply(_peak);
        }

        private void OnStateChanged(GameState from, GameState to) { if (to == GameState.Menu) Clear(); }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f) { Clear(); return; }
            Apply(_peak * (_remaining / settings.BigShotFlashSeconds));
        }

        private void Clear()
        {
            _remaining = 0f;
            Apply(0f);
        }

        private void Apply(float alpha)
        {
            graphic.color = new Color(color.r, color.g, color.b, alpha);
            graphic.enabled = alpha > 0f;
        }
    }
}
