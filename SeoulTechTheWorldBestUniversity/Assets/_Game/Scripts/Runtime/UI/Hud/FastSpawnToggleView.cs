using Game.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// HUD TopBar의 빠른 진행 토글 버튼(10/5 T44). 누르면 FastSpawnToggleRequested(반대 값)를 보내고,
    /// 표시는 FastSpawnChanged(EnemySpawner가 받아들인 값, RoundStarted 때 초기값)로만 바꾼다. 켜지면 강조색.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class FastSpawnToggleView : MonoBehaviour
    {
        [SerializeField] private Graphic background;
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color offBackground = new Color(1f, 1f, 1f, 0.12f);
        [SerializeField] private Color onBackground = new Color(1f, 0.78f, 0.2f, 0.95f);
        [SerializeField] private Color offLabel = Color.white;
        [SerializeField] private Color onLabel = new Color(0.08f, 0.08f, 0.08f);

        private Button button;
        private bool on;

        /// <summary>마지막으로 받은 빠른 진행 상태.</summary>
        public bool IsOn => on;

        private void Awake()
        {
            if (!UiBindings.Required(this, background, label)) return;
            button = GetComponent<Button>();
            Apply(false);
        }

        private void OnEnable()
        {
            if (!enabled) return;
            button.onClick.AddListener(Clicked);
            EventManager.FastSpawnChanged += Apply;
        }

        private void OnDisable()
        {
            if (button != null) button.onClick.RemoveListener(Clicked);
            EventManager.FastSpawnChanged -= Apply;
        }

        private void Clicked() => EventManager.RaiseFastSpawnToggleRequested(!on);

        private void Apply(bool value)
        {
            on = value;
            background.color = on ? onBackground : offBackground;
            label.color = on ? onLabel : offLabel;
        }
    }
}
