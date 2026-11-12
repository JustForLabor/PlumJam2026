using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Feedback
{
    /// <summary>
    /// 큰 한 발 화면 플래시(10/29 피드백). UIRoot Hud 맨 뒤의 전체 화면 Image에 붙인다(HUD 위젯은 그 위에 그려짐).
    /// Fired(power, level)에서 level ≥ settings.BigShotLevel이면 불투명도 BigShotFlashAlpha에서 BigShotFlashSeconds 동안 0으로 줄인다(unscaled).
    /// BossCleared(10/29)면 BossClearFlashAlpha에서 BossClearFlashSeconds 동안.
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
        private float _duration;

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
            EventManager.BossCleared += OnBossCleared;
            EventManager.RoundStarted += Clear;
            EventManager.StateChanged += OnStateChanged;
        }

        private void OnDisable()
        {
            EventManager.Fired -= OnFired;
            EventManager.BossCleared -= OnBossCleared;
            EventManager.RoundStarted -= Clear;
            EventManager.StateChanged -= OnStateChanged;
            if (graphic != null) Clear();
        }

        private void OnFired(int power, int level)
        {
            if (level >= settings.BigShotLevel) Flash(settings.BigShotFlashAlpha, settings.BigShotFlashSeconds);
        }

        // 보스 클리어(10/29): 큰 한 발보다 진하고 길게.
        private void OnBossCleared(int wave) => Flash(settings.BossClearFlashAlpha, settings.BossClearFlashSeconds);

        // 지금 남은 플래시보다 밝을 때만 새로 시작한다(약한 플래시가 강한 플래시를 덮어 끊지 않게).
        private void Flash(float alpha, float seconds)
        {
            if (alpha <= 0f || seconds <= 0f) return;
            float current = _remaining > 0f ? _peak * (_remaining / _duration) : 0f;
            if (alpha < current) return;
            _peak = alpha;
            _duration = seconds;
            _remaining = seconds;
            Apply(_peak);
        }

        private void OnStateChanged(GameState from, GameState to) { if (to == GameState.Menu) Clear(); }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f) { Clear(); return; }
            Apply(_peak * (_remaining / _duration));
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
