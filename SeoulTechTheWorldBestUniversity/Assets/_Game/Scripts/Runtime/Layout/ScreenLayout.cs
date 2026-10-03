using System;
using Game.Core;
using UnityEngine;

namespace Game.Layout
{
    /// <summary>
    /// 화면 크기·Safe Area를 매 프레임 비교해 바뀌면 다시 계산하고 LayoutChanged를 발행한다. 씬에 1개(A가 MainScene에 배치).
    /// Layout 모듈 밖에서는 Screen.width·safeArea를 직접 읽지 말고 이 결과(IPlayfield·LastLayout)를 쓴다.
    /// 실행 순서 -200(10/3 결정): ScreenLayout -200 → MetaService -150 → GameManager -100. 화면 계산을 가장 먼저 한다.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class ScreenLayout : MonoBehaviour
    {
        [SerializeField] private LayoutSpecAsset spec;

        private LayoutSpec _spec;
        private int _lastWidth;
        private int _lastHeight;
        private Rect _lastSafeArea;

        /// <summary>마지막 계산 결과. 첫 계산(Awake) 전이거나 화면 크기가 0이었다면 null.</summary>
        public LayoutResult Current { get; private set; }

        private void Awake()
        {
            if (spec == null)
            {
                Debug.LogError("[Layout] ScreenLayout: spec(LayoutSpecAsset)이 비어 있습니다.", this);
                enabled = false;
                return;
            }

            _spec = spec.ToSpec();
            try
            {
                _spec.Validate();
            }
            catch (ArgumentException e)
            {
                Debug.LogException(e, this);
                enabled = false;
                return;
            }

            Recompute(true);
        }

        private void Update()
        {
            if (Screen.width != _lastWidth || Screen.height != _lastHeight || Screen.safeArea != _lastSafeArea)
                Recompute(false);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus && enabled && _spec != null)
                Recompute(true);
        }

        /// <summary>강제 재계산·재발행(값이 같아도 발행).</summary>
        public void Refresh()
        {
            if (_spec == null)
            {
                Debug.LogWarning("[Layout] ScreenLayout: 초기화 전이라 Refresh를 건너뜁니다.", this);
                return;
            }

            Recompute(true);
        }

        private void Recompute(bool force)
        {
            int width = Screen.width;
            int height = Screen.height;
            Rect safeArea = Screen.safeArea;
            _lastWidth = width;
            _lastHeight = height;
            _lastSafeArea = safeArea;

            // 해상도 전환 중 0 크기 등은 이전 레이아웃을 유지한다.
            if (safeArea.width <= 0f || safeArea.height <= 0f)
                return;
            if (!ScreenInfo.TryCreate(width, height, new RectF(safeArea.x, safeArea.y, safeArea.width, safeArea.height), out ScreenInfo screen))
                return;
            if (!force && Current != null && Current.Screen == screen)
                return;

            Current = LayoutSolver.Solve(screen, _spec);
            if (Current.IsCompressed)
                Debug.LogWarning($"[Layout] 전장 최소 높이를 맞추려고 영역을 줄였습니다: {Current}", this);

            EventManager.RaiseLayoutChanged(Current);
        }
    }
}
