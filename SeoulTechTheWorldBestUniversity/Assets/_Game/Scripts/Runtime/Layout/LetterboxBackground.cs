using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Layout
{
    /// <summary>
    /// PC 레터박스 배경(10/29 피드백 7). 화면이 게임 열(Column)보다 넓으면 양옆을 반복 무늬로 덮고, 무늬를 사선(기본 왼쪽 아래)으로 끝없이 흘린다.
    /// 같은 오브젝트의 Screen Space - Overlay 캔버스(UIRoot보다 낮은 sortingOrder)에 RawImage 2개를 둔다: 월드(전장 배경의 양옆 늘림)는 덮고 UI 아래에 깔린다.
    /// 무늬는 LetterboxPattern으로 실행 중에 만든다(그림 에셋 없음). 일시정지·히트스톱과 무관하게 unscaledTime으로 흐른다.
    /// 캔버스에 CanvasScaler를 두지 않는다(1 = 1px, LayoutResult와 같은 단위).
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class LetterboxBackground : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("열 왼쪽 패널(RawImage, 좌하단 앵커·피벗)")]
        [SerializeField] private RawImage leftPanel;
        [Tooltip("열 오른쪽 패널(RawImage, 좌하단 앵커·피벗)")]
        [SerializeField] private RawImage rightPanel;

        [Header("무늬")]
        [Tooltip("생성할 타일 텍스처 한 변(px, 8 이상). 시작(Awake) 때 읽음")]
        [Min(8)] [SerializeField] private int textureSize = 64;
        [Tooltip("화면에 그릴 타일 한 장 크기 = 화면 높이 × 이 값(예 0.08 → 1080p에서 86px)")]
        [Min(0.01f)] [SerializeField] private float tileHeightRatio = 0.08f;
        [Tooltip("바탕색(카메라 배경보다 살짝 밝게). 시작(Awake) 때 읽음")]
        [SerializeField] private Color backgroundColor = new Color(0.055f, 0.06f, 0.065f, 1f);
        [Tooltip("무늬 테두리색. 사각형 안쪽은 바탕색과 이 색을 LetterboxPattern.FillStrength만큼 섞음. 시작(Awake) 때 읽음")]
        [SerializeField] private Color patternColor = new Color(0.11f, 0.12f, 0.13f, 1f);

        [Header("스크롤")]
        [Tooltip("무늬가 움직이는 방향·속도(타일/초). 기본 왼쪽 아래로 느리게(-0.1, -0.1)")]
        [SerializeField] private Vector2 velocity = new Vector2(-0.1f, -0.1f);

        private Texture2D _texture;
        private RectF _left;
        private RectF _right;
        private float _tilePixels;
        private bool _hasLayout;

        private void Awake()
        {
            bool ok = true;
            if (leftPanel == null) { Debug.LogError("[Layout] LetterboxBackground: leftPanel이 비어 있습니다.", this); ok = false; }
            if (rightPanel == null) { Debug.LogError("[Layout] LetterboxBackground: rightPanel이 비어 있습니다.", this); ok = false; }
            if (!ok)
            {
                enabled = false;
                return;
            }

            _texture = CreateTexture();
            leftPanel.texture = _texture;
            rightPanel.texture = _texture;
            leftPanel.raycastTarget = false;
            rightPanel.raycastTarget = false;
            SetVisible(leftPanel, false);
            SetVisible(rightPanel, false);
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

        private void OnDestroy()
        {
            if (_texture != null)
                Destroy(_texture);
        }

        private Texture2D CreateTexture()
        {
            var texture = new Texture2D(textureSize, textureSize, TextureFormat.RGBA32, false)
            {
                name = "LetterboxPattern",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[textureSize * textureSize];
            for (int y = 0; y < textureSize; y++)
            for (int x = 0; x < textureSize; x++)
                pixels[y * textureSize + x] = Color.Lerp(backgroundColor, patternColor, LetterboxPattern.Strength(x, y, textureSize));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void Apply(LayoutResult layout)
        {
            float width = layout.Screen.Width;
            float height = layout.Screen.Height;
            _left = LetterboxRules.LeftPanel(layout.Column, width, height);
            _right = LetterboxRules.RightPanel(layout.Column, width, height);
            _tilePixels = Mathf.Max(1f, height * tileHeightRatio);
            _hasLayout = true;

            Place(leftPanel, _left);
            Place(rightPanel, _right);
            Scroll();
        }

        private void Update()
        {
            if (_hasLayout)
                Scroll();
        }

        private void Scroll()
        {
            (float u, float v) offset = LetterboxRules.ScrollOffset(Time.unscaledTimeAsDouble, velocity.x, velocity.y);
            SetUv(leftPanel, _left, offset);
            SetUv(rightPanel, _right, offset);
        }

        private void SetUv(RawImage image, RectF panel, (float u, float v) offset)
        {
            if (!image.enabled)
                return;
            (float x, float y, float w, float h) = LetterboxRules.PanelUv(panel, _tilePixels, offset);
            image.uvRect = new Rect(x, y, w, h);
        }

        private static void Place(RawImage image, RectF panel)
        {
            bool visible = panel.Width >= 1f && panel.Height >= 1f;
            SetVisible(image, visible);
            if (!visible)
                return;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(panel.X, panel.Y);
            rect.sizeDelta = new Vector2(panel.Width, panel.Height);
        }

        private static void SetVisible(RawImage image, bool visible)
        {
            if (image.enabled != visible)
                image.enabled = visible;
        }
    }
}
