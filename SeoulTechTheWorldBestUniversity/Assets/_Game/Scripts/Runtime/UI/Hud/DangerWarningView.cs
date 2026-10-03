using Game.Core;
using UnityEngine;

namespace Game.UI
{
    /// <summary>가장 앞 적이 방어선에서 전장 높이의 20% 안에 들어오면 화면 가장자리를 붉게 깜빡인다.</summary>
    public sealed class DangerWarningView : MonoBehaviour
    {
        [SerializeField] private InterfaceRef<IPlayfield> playfield;
        [SerializeField] private InterfaceRef<ITargetProvider> targets;
        [SerializeField] private SpriteRenderer left;
        [SerializeField] private SpriteRenderer right;
        [SerializeField] private SpriteRenderer top;
        [SerializeField] private SpriteRenderer bottom;
        private IPlayfield field;
        private ITargetProvider provider;
        private float phase;
        private bool inBattle;

        private void Awake()
        {
            field = playfield.Value; provider = targets.Value;
            if (field == null || provider == null || left == null || right == null || top == null || bottom == null)
            {
                Debug.LogError("[UI] DangerWarningView: playfield, targets와 가장자리 렌더러 4개를 연결하세요.", this);
                ResetWarning(); enabled = false;
            }
        }
        private void OnEnable()
        {
            EventManager.RoundStarted += ResetWarning;
            EventManager.StateChanged += OnStateChanged;
            inBattle = GameManager.Instance == null || IsBattle(GameManager.Instance.State);
            ResetWarning();
        }
        private void OnDisable()
        {
            EventManager.RoundStarted -= ResetWarning;
            EventManager.StateChanged -= OnStateChanged;
            ResetWarning();
        }
        private void LateUpdate()
        {
            Rect area = field.BattlefieldWorld;
            bool danger = inBattle && area.height > 0 && provider.TryGetFrontmost(out var target)
                && target != null && target.IsAlive && target.Position.y - field.DefenseLineY <= area.height * .2f;
            if (!danger) { ResetWarning(); return; }

            // 전체 열 가장자리를 사용한다. 개인 씬에 Layout이 없으면 전장 가장자리로 표시한다.
            var layout = EventManager.LastLayout;
            if (layout != null)
            {
                var world = layout.Mapper.ToWorld(layout.Column);
                area = new Rect(world.X, world.Y, world.Width, world.Height);
            }
            float width = area.width * .018f;
            phase += Time.unscaledDeltaTime;
            var tint = new Color(1f, .08f, .06f, .12f + .28f * (.5f + .5f * Mathf.Cos(phase * Mathf.PI * 5f)));
            Place(left, new Vector2(area.xMin + width * .5f, area.center.y), new Vector2(width, area.height), tint);
            Place(right, new Vector2(area.xMax - width * .5f, area.center.y), new Vector2(width, area.height), tint);
            Place(top, new Vector2(area.center.x, area.yMax - width * .5f), new Vector2(area.width - 2 * width, width), tint);
            Place(bottom, new Vector2(area.center.x, area.yMin + width * .5f), new Vector2(area.width - 2 * width, width), tint);
        }
        private static void Place(SpriteRenderer edge, Vector2 center, Vector2 size, Color tint)
        { edge.transform.position = new Vector3(center.x, center.y, 0); edge.size = size; edge.color = tint; edge.enabled = true; }
        private void ResetWarning()
        {
            phase = 0;
            if (left != null) left.enabled = false;
            if (right != null) right.enabled = false;
            if (top != null) top.enabled = false;
            if (bottom != null) bottom.enabled = false;
        }
        private void OnStateChanged(GameState from, GameState to)
        { inBattle = IsBattle(to); if (!inBattle) ResetWarning(); }
        private static bool IsBattle(GameState state) => state == GameState.Playing || state == GameState.Paused;
    }
}
