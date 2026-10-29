using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// 화면 패널이 보이게 되는 순간 content를 위에서 내려오게 한다(10/29 피드백: 결과 창). 결과 화면 패널(UIScreenPanel)에 붙인다.
    /// 시작 위치 = 원래 위치 + (0, distance), seconds 동안 ease-out으로 원래 위치까지(unscaled). 숨겨지면 원래 위치로 되돌린다.
    /// UIScreenPanel은 CanvasGroup만 바꾸므로 IsVisible이 false → true로 바뀌는 순간을 매 프레임(LateUpdate) 비교해 잡는다.
    /// </summary>
    public sealed class PanelSlideIn : MonoBehaviour
    {
        [SerializeField] private UIScreenPanel panel;
        [Tooltip("내려올 내용(결과 화면의 ResultContent)")]
        [SerializeField] private RectTransform content;
        [Tooltip("시작할 때 원래 위치보다 위로 얼마나 떨어져 있을지(캔버스 단위, 1920 기준 화면 높이)")]
        [Min(0f)] [SerializeField] private float distance = 1920f;
        [Min(0.01f)] [SerializeField] private float seconds = 0.4f;

        private Vector2 rest;
        private bool wasVisible;
        private float elapsed = -1f;

        private void Awake()
        {
            if (!UiBindings.Required(this, panel, content)) return;
            rest = content.anchoredPosition;
        }

        private void OnDisable()
        {
            if (content != null) content.anchoredPosition = rest;
            wasVisible = false;
            elapsed = -1f;
        }

        // LateUpdate: 같은 프레임 Update에서 라우터가 패널을 켜도 그리기 전에 시작 위치로 옮겨 한 프레임 깜빡임이 없게.
        private void LateUpdate()
        {
            bool visible = panel.IsVisible;
            if (visible && !wasVisible) elapsed = 0f;
            else if (!visible && wasVisible) { elapsed = -1f; content.anchoredPosition = rest; }
            wasVisible = visible;
            if (elapsed < 0f) return;

            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / seconds);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            content.anchoredPosition = rest + new Vector2(0f, distance * (1f - eased));
            if (t >= 1f) elapsed = -1f;
        }
    }
}
