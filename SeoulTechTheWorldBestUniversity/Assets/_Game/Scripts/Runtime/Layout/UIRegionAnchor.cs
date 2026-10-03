using Game.Core;
using UnityEngine;

namespace Game.Layout
{
    /// <summary>
    /// RectTransform 앵커를 화면 대비 영역 비율로 맞춘다(Canvas 배율과 무관).
    /// 부모는 전체 화면 stretch여야 한다(Overlay Canvas의 직계 자식 또는 전체 화면 패널). padding은 기준 UI 단위(ColumnCanvasScaler 기준 1080 열).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class UIRegionAnchor : MonoBehaviour
    {
        [SerializeField] private LayoutRegion region = LayoutRegion.Column;
        [SerializeField] private AnchorFit fit = AnchorFit.Stretch;
        [Tooltip("Contain·Cover에 쓸 가로/세로 비")]
        [SerializeField] private float aspect = 1f;
        [Tooltip("화면 끝까지 늘릴 변(배경용)")]
        [SerializeField] private EdgeBleed bleed = EdgeBleed.None;
        [Tooltip("안쪽 여백(기준 UI 단위)")]
        [SerializeField] private float paddingLeft;
        [SerializeField] private float paddingRight;
        [SerializeField] private float paddingTop;
        [SerializeField] private float paddingBottom;

        private RectTransform _rectTransform;
        private bool _warnedAspect;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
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
            RectF area = layout.Get(region, bleed);
            float screenWidth = layout.Screen.Width;
            float screenHeight = layout.Screen.Height;

            if (fit == AnchorFit.KeepSize)
            {
                var center = new Vector2(area.CenterX / screenWidth, area.CenterY / screenHeight);
                _rectTransform.anchorMin = center;
                _rectTransform.anchorMax = center;
                _rectTransform.anchoredPosition = Vector2.zero;
                return;
            }

            if (fit == AnchorFit.Contain || fit == AnchorFit.Cover)
                area = FitAspect(area, fit == AnchorFit.Contain);

            _rectTransform.anchorMin = new Vector2(area.X / screenWidth, area.Y / screenHeight);
            _rectTransform.anchorMax = new Vector2(area.XMax / screenWidth, area.YMax / screenHeight);
            _rectTransform.offsetMin = new Vector2(paddingLeft, paddingBottom);
            _rectTransform.offsetMax = new Vector2(-paddingRight, -paddingTop);
        }

        private RectF FitAspect(RectF area, bool contain)
        {
            if (!(aspect > 0f) || area.Height <= 0f)
            {
                if (!_warnedAspect)
                {
                    _warnedAspect = true;
                    Debug.LogWarning($"[Layout] UIRegionAnchor: aspect({aspect})가 0 이하라 Stretch로 맞춥니다.", this);
                }
                return area;
            }

            bool areaIsWider = area.Width / area.Height > aspect;
            // Contain: 넓은 영역이면 높이에 맞춤. Cover: 반대.
            bool fitHeight = contain ? areaIsWider : !areaIsWider;
            float width = fitHeight ? area.Height * aspect : area.Width;
            float height = fitHeight ? area.Height : area.Width / aspect;

            return new RectF(area.CenterX - width * 0.5f, area.CenterY - height * 0.5f, width, height);
        }
    }
}
