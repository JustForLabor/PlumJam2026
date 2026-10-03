using Game.Core;
using UnityEngine;

namespace Game.Layout
{
    /// <summary>
    /// CameraRig에 붙인다. LayoutChanged 때 직교 카메라 크기와 CameraRig 위치(x, y)를 맞춘다(열 월드 폭 고정).
    /// 카메라 자신의 localPosition은 쓰지 않으므로 셰이크(Feedback)는 Main Camera의 localPosition만 쓴다. Main Camera의 local x·y는 0으로 둔다.
    /// </summary>
    public sealed class CameraFitter : MonoBehaviour
    {
        [Tooltip("CameraRig 자식의 Main Camera")]
        [SerializeField] private Camera targetCamera;

        private void Awake()
        {
            if (targetCamera == null)
            {
                Debug.LogError("[Layout] CameraFitter: targetCamera가 비어 있습니다.", this);
                enabled = false;
                return;
            }

            targetCamera.orthographic = true;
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
            targetCamera.orthographicSize = layout.Mapper.OrthoSize;

            (float x, float y) = layout.Mapper.CameraCenter;
            Vector3 position = transform.position;
            transform.position = new Vector3(x, y, position.z);
        }
    }
}
