using Game.Core;
using UnityEngine;

namespace Game.UI
{
    /// <summary>방어선 위의 빛 줄. 돌파 시 깜빡이며 해상도 변경·일시정지에도 위치와 연출을 갱신한다.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class DefenseShieldView : MonoBehaviour
    {
        [SerializeField] private InterfaceRef<IPlayfield> playfield;
        [SerializeField, Min(.001f)] private float thickness = .025f;
        private SpriteRenderer line;
        private IPlayfield field;
        private float flash;
        private bool inBattle;

        private void Awake()
        {
            line = GetComponent<SpriteRenderer>();
            field = playfield.Value;
            if (line == null || field == null || line.sprite == null)
            {
                Debug.LogError("[UI] DefenseShieldView: SpriteRenderer, playfield와 실드 스프라이트를 연결하세요.", this);
                if (line != null) line.enabled = false;
                enabled = false;
            }
        }
        private void OnEnable()
        {
            EventManager.EnemyReachedLine += OnReachedLine;
            EventManager.RoundStarted += ResetFlash;
            EventManager.StateChanged += OnStateChanged;
            inBattle = GameManager.Instance == null || IsBattle(GameManager.Instance.State);
            ResetFlash();
        }
        private void OnDisable()
        {
            EventManager.EnemyReachedLine -= OnReachedLine;
            EventManager.RoundStarted -= ResetFlash;
            EventManager.StateChanged -= OnStateChanged;
            if (line != null) line.enabled = false;
            flash = 0;
        }
        private void LateUpdate()
        {
            Rect area = field.BattlefieldWorld;
            // 캐시하지 않는다: LayoutChanged 뒤 최신 방어선 위치를 사용한다.
            transform.position = new Vector3(area.center.x, field.DefenseLineY + thickness, 0);
            line.size = new Vector2(area.width, thickness);
            flash = Mathf.Max(0, flash - Time.unscaledDeltaTime);
            line.color = flash > 0
                ? new Color(1f, .35f, .3f, .4f + .6f * Mathf.Abs(Mathf.Sin(flash * 40f)))
                : new Color(.65f, .88f, 1f, .65f);
            line.enabled = inBattle && area.width > 0;
        }
        private void OnReachedLine(int damage) { if (inBattle) flash = .35f; }
        private void ResetFlash() { flash = 0; if (line != null) line.enabled = false; }
        private void OnStateChanged(GameState from, GameState to)
        { inBattle = IsBattle(to); if (!inBattle) ResetFlash(); }
        private static bool IsBattle(GameState state) => state == GameState.Playing || state == GameState.Paused;
    }
}
