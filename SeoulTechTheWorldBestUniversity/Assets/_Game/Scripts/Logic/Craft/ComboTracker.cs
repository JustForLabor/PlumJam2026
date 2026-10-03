using System;
using Game.Core;

namespace Game.Craft
{
    /// <summary>
    /// 연속 병합 수. 병합 1건당 +1, 마지막 병합 후 window초 안에 다음 병합이 없으면 0(10/3 결정).
    /// 시간은 Tick(dt)으로 주입한다.
    /// </summary>
    public sealed class ComboTracker : IDisposable
    {
        private readonly MergeGrid _grid;
        private readonly float _window;
        private float _sinceLastMerge;
        private bool _disposed;

        public int Combo { get; private set; }

        /// <summary>콤보 수가 바뀜. 0 = 콤보 종료.</summary>
        public event Action<int> ComboChanged;

        /// <exception cref="ArgumentNullException">grid가 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">window ≤ 0 또는 NaN·무한대</exception>
        public ComboTracker(MergeGrid grid, float window)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (!(window > 0f) || float.IsInfinity(window))
                throw new ArgumentOutOfRangeException(nameof(window), window, "0보다 큰 유한한 값이어야 합니다.");
            _window = window;

            _grid.Merged += OnMerged;
        }

        /// <exception cref="ArgumentOutOfRangeException">dt가 음수·NaN</exception>
        public void Tick(float dt)
        {
            if (!(dt >= 0f) || float.IsInfinity(dt))
                throw new ArgumentOutOfRangeException(nameof(dt), dt, "0 이상의 유한한 값이어야 합니다.");
            if (Combo == 0)
                return;

            _sinceLastMerge += dt;
            if (_sinceLastMerge >= _window)
                SetCombo(0);
        }

        /// <summary>콤보를 0으로(값이 바뀌었으면 ComboChanged(0)).</summary>
        public void Reset()
        {
            _sinceLastMerge = 0f;
            SetCombo(0);
        }

        /// <summary>grid.Merged 구독 해제. 여러 번 불러도 된다.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _grid.Merged -= OnMerged;
        }

        private void OnMerged(Cell cell, int level)
        {
            _sinceLastMerge = 0f;
            SetCombo(Combo + 1);
        }

        private void SetCombo(int value)
        {
            if (Combo == value)
                return;
            Combo = value;
            ComboChanged?.Invoke(value);
        }
    }
}
