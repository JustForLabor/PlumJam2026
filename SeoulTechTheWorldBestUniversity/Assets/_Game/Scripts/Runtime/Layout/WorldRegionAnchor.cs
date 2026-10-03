using Game.Core;
using UnityEngine;

namespace Game.Layout
{
    /// <summary>
    /// 월드 오브젝트를 영역 안 기준점에 놓고 크기를 맞춘다. 부모는 스케일 1·원점 기준이라고 가정하고 transform.position·localScale을 쓴다.
    /// 크기 맞춤의 기준 크기 = nativeSize(배율 1일 때 월드 크기). 0이면 SpriteRenderer.sprite.bounds.size.
    /// </summary>
    public sealed class WorldRegionAnchor : MonoBehaviour
    {
        [SerializeField] private LayoutRegion region = LayoutRegion.Battlefield;
        [Tooltip("영역 안 기준점(정규화, 0,0 = 좌하단)")]
        [SerializeField] private Vector2 anchor = new Vector2(0.5f, 0.5f);
        [Tooltip("기준점에서 더할 거리(월드 유닛)")]
        [SerializeField] private Vector2 offset;
        [SerializeField] private AnchorFit fit = AnchorFit.KeepSize;
        [Tooltip("화면 끝까지 늘릴 변(배경용)")]
        [SerializeField] private EdgeBleed bleed = EdgeBleed.None;
        [Tooltip("배율 1일 때의 월드 크기. 0이면 SpriteRenderer.sprite.bounds.size")]
        [SerializeField] private Vector2 nativeSize;

        private SpriteRenderer _spriteRenderer;
        private bool _warnedNoSize;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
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

        private void Apply(LayoutResult layout)
        {
            RectF area = layout.Mapper.ToWorld(layout.Get(region, bleed));

            (float x, float y) = area.PointAt(anchor.x, anchor.y);
            transform.position = new Vector3(x + offset.x, y + offset.y, transform.position.z);

            if (fit == AnchorFit.KeepSize)
                return;

            if (!TryGetNativeSize(out Vector2 size))
                return;

            float sx = area.Width / size.x;
            float sy = area.Height / size.y;
            switch (fit)
            {
                case AnchorFit.Contain:
                    sx = sy = Mathf.Min(sx, sy);
                    break;
                case AnchorFit.Cover:
                    sx = sy = Mathf.Max(sx, sy);
                    break;
            }

            transform.localScale = new Vector3(sx, sy, transform.localScale.z);
        }

        private bool TryGetNativeSize(out Vector2 size)
        {
            size = nativeSize;
            if (size.x > 0f && size.y > 0f)
                return true;

            if (_spriteRenderer != null && _spriteRenderer.sprite != null)
            {
                size = _spriteRenderer.sprite.bounds.size;
                if (size.x > 0f && size.y > 0f)
                    return true;
            }

            if (!_warnedNoSize)
            {
                _warnedNoSize = true;
                Debug.LogWarning($"[Layout] WorldRegionAnchor: {fit}에 쓸 기준 크기가 없습니다(nativeSize 또는 SpriteRenderer.sprite 필요). 위치만 맞춥니다.", this);
            }

            return false;
        }
    }
}
