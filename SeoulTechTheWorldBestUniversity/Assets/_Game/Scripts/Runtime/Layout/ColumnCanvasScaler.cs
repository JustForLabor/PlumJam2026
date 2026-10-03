using Game.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Layout
{
    /// <summary>
    /// 같은 오브젝트의 CanvasScaler를 Constant Pixel Size로 고정하고 scaleFactor = 열 너비 / 기준 폭(1080)으로 맞춘다.
    /// 기기마다 열 안 UI 크기가 같아진다(태블릿에서 열보다 커지지 않음).
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class ColumnCanvasScaler : MonoBehaviour
    {
        private CanvasScaler _scaler;

        private void Awake()
        {
            _scaler = GetComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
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
            _scaler.scaleFactor = layout.Scale;
        }
    }
}
