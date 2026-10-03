using Game.Core;
using UnityEngine;

namespace Game.Layout
{
    /// <summary>
    /// IPlayfield 구현. 레이아웃 결과를 월드 좌표로 바꿔 A(포대)·C(적 스폰·이동)에 제공한다.
    /// 값은 LayoutChanged 때 바뀌므로 쓰는 쪽은 캐시하지 말고 필요할 때 읽는다.
    /// </summary>
    public sealed class PlayfieldBounds : MonoBehaviour, IPlayfield
    {
        [Tooltip("방어선 위치 규칙(Data/Layout/DefenseLine_*.asset). 비우면 기본(전장 아래 끝)")]
        [SerializeField] private DefenseLineRuleAsset defenseLineRule;

        private IDefenseLineRule _rule;
        private LayoutResult _layout;
        private Rect _battlefield;
        private float _defenseLineY;
        private Vector3 _turretPosition;

        public Rect BattlefieldWorld => _battlefield;
        public float DefenseLineY => _defenseLineY;
        public Vector3 TurretPosition => _turretPosition;

        /// <summary>첫 LayoutChanged를 받았는지. false면 위 값은 모두 0이다.</summary>
        public bool HasLayout => _layout != null;

        private void Awake()
        {
            _rule = defenseLineRule != null ? defenseLineRule.Create() : null;
            if (defenseLineRule != null && _rule == null)
                Debug.LogError($"[Layout] PlayfieldBounds: {defenseLineRule.name}.Create()가 null이라 기본 규칙을 씁니다.", this);
            if (_rule == null)
                _rule = new BattlefieldBottomRule();
        }

        private void OnEnable()
        {
            EventManager.LayoutChanged += Apply;
            if (EventManager.LastLayout != null)
                Apply(EventManager.LastLayout);
        }

        private void OnDisable()
        {
            EventManager.LayoutChanged -= Apply;
        }

        /// <summary>영역의 월드 사각형. 레이아웃 전이면 Rect.zero.</summary>
        public Rect GetWorld(LayoutRegion region)
        {
            return _layout == null ? Rect.zero : ToRect(_layout.Mapper.ToWorld(_layout.Get(region)));
        }

        /// <summary>전장 안 정규화 좌표(0,0 = 좌하단, ny = 1 상단) → 월드.</summary>
        public Vector3 PointInBattlefield(float nx, float ny)
        {
            return new Vector3(_battlefield.xMin + nx * _battlefield.width, _battlefield.yMin + ny * _battlefield.height, 0f);
        }

        private void Apply(LayoutResult layout)
        {
            WorldMapper mapper = layout.Mapper;

            RectF battlefieldWorld = mapper.ToWorld(layout.Battlefield);
            _battlefield = ToRect(battlefieldWorld);
            _defenseLineY = _rule.ResolveY(battlefieldWorld, mapper.ToWorld(layout.TurretLine));

            (float tx, float ty) = mapper.ToWorld(layout.TurretPoint.x, layout.TurretPoint.y);
            _turretPosition = new Vector3(tx, ty, 0f);

            _layout = layout;
        }

        private static Rect ToRect(RectF r) => new Rect(r.X, r.Y, r.Width, r.Height);
    }
}
