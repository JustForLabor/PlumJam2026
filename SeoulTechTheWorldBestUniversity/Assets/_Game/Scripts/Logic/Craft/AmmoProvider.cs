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
    /// IAmmoSource 구현. 기준(기본 최고 레벨)에 맞는 블록 하나를 장전 칸(다음에 소모될 칸)으로 미리 정해 두고, TryConsume은 그 칸을 꺼낸다.
    /// 장전 칸은 그리드가 바뀔 때마다 맞춘다: 장전 블록이 밀리면 따라가고(LastMoves, 병합이면 병합 칸), 여전히 기준 레벨이면 그대로 둔다.
    /// 기준 레벨 블록이 아니게 됐을 때만 후보 중 하나를 System.Random으로 새로 고른다(동률 사이에서 튀지 않음).
    /// 그래서 화면의 장전 강조(TryGetLoadedCell) = 실제로 소모될 블록(T23).
    /// LoadedLevel = 다음에 소모될 레벨(빈 그리드 0). grid.Changed를 구독해 값이 바뀔 때만 LoadedLevelChanged 발행.
    /// </summary>
    public sealed class AmmoProvider : IAmmoSource, IDisposable
    {
        private readonly MergeGrid _grid;
        private readonly Random _rng;
        private readonly AmmoConsumeRule _rule;
        private readonly List<Cell> _candidates = new List<Cell>();
        private Cell _loadedCell;   // LoadedLevel > 0일 때만 의미 있음
        private int _seenMoveCount; // 마지막으로 맞췄을 때의 grid.MoveCount. 다르면 LastMoves가 새 이동 기록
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

            _seenMoveCount = _grid.MoveCount;
            Reload();
            _grid.Changed += OnGridChanged;
        }

        /// <summary>장전 칸(TryGetLoadedCell과 같은 칸)의 블록을 꺼내 그 레벨을 돌려준다. 빈 그리드면 false.</summary>
        /// <exception cref="ObjectDisposedException">Dispose 뒤(그리드 변화를 더 이상 따라가지 않아 장전 칸을 믿을 수 없음)</exception>
        public bool TryConsume(out int level)
        {
            if (!TryGetLoadedCell(out Cell cell))
            {
                level = 0;
                return false;
            }

            _grid.TryTake(cell, out TileData tile);
            level = tile.Level;
            return true;
        }

        /// <summary>
        /// 다음 TryConsume이 꺼낼 칸(장전 칸). 빈 그리드면 false. 화면의 장전 강조용.
        /// 먼저 그리드에 맞추므로 grid.Changed 구독 순서·이벤트 발행 도중 호출과 관계없이 TryConsume과 같은 칸이다
        /// (이미 맞으면 아무 일 없음. 맞추다 LoadedLevel이 바뀌면 그때 LoadedLevelChanged 발행).
        /// </summary>
        /// <exception cref="ObjectDisposedException">Dispose 뒤</exception>
        public bool TryGetLoadedCell(out Cell cell)
        {
            if (_disposed)
                throw new ObjectDisposedException(nameof(AmmoProvider), "Dispose 뒤에는 그리드 변화를 따라가지 않아 장전 칸을 알 수 없습니다.");

            Sync();
            bool loaded = LoadedLevel > 0;
            cell = loaded ? _loadedCell : default;
            return loaded;
        }

        /// <summary>grid.Changed 구독 해제. 여러 번 불러도 된다.</summary>
        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _grid.Changed -= OnGridChanged;
        }

        private void OnGridChanged() => Sync();

        /// <summary>장전 칸·LoadedLevel을 그리드에 맞추고, LoadedLevel이 바뀌었으면 LoadedLevelChanged 발행.</summary>
        private void Sync()
        {
            int before = LoadedLevel;
            Reload();
            if (LoadedLevel != before)
                LoadedLevelChanged?.Invoke(LoadedLevel);
        }

        /// <summary>
        /// 장전 칸을 정한다. ① 새 이동이 있었으면 장전 블록을 따라간다 ② 그 칸이 기준 레벨이면 그대로 ③ 아니면 후보 중 새로 고른다.
        /// 이미 맞는 상태에서 다시 불러도 결과가 같고 랜덤도 쓰지 않는다.
        /// </summary>
        private void Reload()
        {
            int target = FindTargetLevel();
            bool hadCell = LoadedLevel > 0;
            Cell cell = _loadedCell;
            if (hadCell && _grid.MoveCount != _seenMoveCount)
                cell = Follow(cell);
            _seenMoveCount = _grid.MoveCount;

            if (target == 0)
            {
                LoadedLevel = 0;
                return;
            }

            if (!hadCell || _grid.GetTile(cell).Level != target)
                cell = PickCandidate(target);
            _loadedCell = cell;
            LoadedLevel = target;
        }

        /// <summary>마지막 이동에서 from 칸 블록이 도착한 칸(병합이면 병합 칸). 움직이지 않았으면 from 그대로.</summary>
        private Cell Follow(Cell from)
        {
            IReadOnlyList<TileMove> moves = _grid.LastMoves;
            for (int i = 0; i < moves.Count; i++)
            {
                if (moves[i].From == from)
                    return moves[i].To;
            }
            return from;
        }

        /// <summary>target 레벨 블록 중 하나. 여럿이면 System.Random으로 고른다(후보 순서: y 오름차순 → x 오름차순).</summary>
        private Cell PickCandidate(int target)
        {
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

            return _candidates.Count == 1 ? _candidates[0] : _candidates[_rng.Next(_candidates.Count)];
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
