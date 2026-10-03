using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Craft
{
    /// <summary>탄약으로 소모할 블록을 고르는 기준.</summary>
    public enum AmmoConsumeRule
    {
        Highest = 0,
        Lowest = 1
    }

    /// <summary>
    /// IAmmoSource 구현. 기준(기본 최고 레벨)에 맞는 블록 중 하나를 System.Random으로 골라 그리드에서 꺼낸다.
    /// LoadedLevel = 다음에 소모될 레벨(빈 그리드 0). grid.Changed를 구독해 값이 바뀔 때만 LoadedLevelChanged 발행.
    /// </summary>
    public sealed class AmmoProvider : IAmmoSource, IDisposable
    {
        private readonly MergeGrid _grid;
        private readonly Random _rng;
        private readonly AmmoConsumeRule _rule;
        private readonly List<Cell> _candidates = new List<Cell>();
        private bool _disposed;

        public int LoadedLevel { get; private set; }

        /// <summary>LoadedLevel 값이 바뀐 때만.</summary>
        public event Action<int> LoadedLevelChanged;

        /// <exception cref="ArgumentNullException">grid 또는 rng가 null</exception>
        /// <exception cref="ArgumentOutOfRangeException">정의되지 않은 rule</exception>
        public AmmoProvider(MergeGrid grid, Random rng, AmmoConsumeRule rule = AmmoConsumeRule.Highest)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            if (!Enum.IsDefined(typeof(AmmoConsumeRule), rule))
                throw new ArgumentOutOfRangeException(nameof(rule), rule, "정의되지 않은 규칙입니다.");
            _rule = rule;

            LoadedLevel = FindTargetLevel();
            _grid.Changed += OnGridChanged;
        }

        /// <summary>후보 중 랜덤 1개를 꺼내 그 레벨을 돌려준다. 빈 그리드면 false.</summary>
        public bool TryConsume(out int level)
        {
            int target = FindTargetLevel();
            if (target == 0)
            {
                level = 0;
                return false;
            }

            _candidates.Clear();
            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    var cell = new Cell(x, y);
                    if (_grid.GetTile(cell).Level == target)
                        _candidates.Add(cell);
                }
            }

            Cell chosen = _candidates[_rng.Next(_candidates.Count)];
            _grid.TryTake(chosen, out TileData tile);
            level = tile.Level;
            return true;
        }

        /// <summary>grid.Changed 구독 해제. 여러 번 불러도 된다.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _grid.Changed -= OnGridChanged;
        }

        private void OnGridChanged()
        {
            int level = FindTargetLevel();
            if (level == LoadedLevel)
                return;

            LoadedLevel = level;
            LoadedLevelChanged?.Invoke(level);
        }

        private int FindTargetLevel()
        {
            int target = 0;
            for (int y = 0; y < _grid.Height; y++)
            {
                for (int x = 0; x < _grid.Width; x++)
                {
                    int level = _grid.GetTile(new Cell(x, y)).Level;
                    if (level == 0)
                        continue;
                    if (target == 0
                        || (_rule == AmmoConsumeRule.Highest && level > target)
                        || (_rule == AmmoConsumeRule.Lowest && level < target))
                        target = level;
                }
            }
            return target;
        }
    }
}
