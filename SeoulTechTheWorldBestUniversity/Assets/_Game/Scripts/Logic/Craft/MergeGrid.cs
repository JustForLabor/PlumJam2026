using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Craft
{
    /// <summary>
    /// Craft 그리드 상태. 밀기·병합(TryMove), 배치(TryPlace), 꺼내기(TryTake).
    /// 좌표는 (0,0) = 좌하단, Up = +Y. 블록 생성은 하지 않는다(TileSpawner 담당).
    /// 이벤트는 상태 갱신이 끝난 뒤 발행한다: TryMove 1회 → Merged(병합마다) → Changed(1회).
    /// </summary>
    public sealed class MergeGrid
    {
        private readonly IMergeRule _mergeRule;
        private readonly TileData[] _tiles;
        private readonly List<Cell> _emptyCells;
        private readonly List<TileMove> _lastMoves = new List<TileMove>();
        private bool _emptyCellsDirty = true;

        public int Width { get; }
        public int Height { get; }
        public int MaxLevel { get; }

        /// <summary>병합 1건마다 (병합 위치, 결과 레벨).</summary>
        public event Action<Cell, int> Merged;

        /// <summary>TryMove 성공·TryPlace·TryTake·Clear 뒤, 상태 갱신이 끝난 다음 발행.</summary>
        public event Action Changed;

        /// <summary>Classic2048MergeRule을 쓴다.</summary>
        public MergeGrid(BoardRules rules) : this(rules, new Classic2048MergeRule())
        {
        }

        /// <exception cref="ArgumentNullException">rules 또는 mergeRule이 null</exception>
        public MergeGrid(BoardRules rules, IMergeRule mergeRule)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            _mergeRule = mergeRule ?? throw new ArgumentNullException(nameof(mergeRule));

            Width = rules.Width;
            Height = rules.Height;
            MaxLevel = rules.MaxLevel;
            _tiles = new TileData[Width * Height];
            _emptyCells = new List<Cell>(_tiles.Length);
        }

        public bool IsFull => EmptyCells.Count == 0;

        /// <summary>빈 칸 목록(행 우선: y, 그다음 x 오름차순). 상태가 바뀌면 다시 만든다.</summary>
        public IReadOnlyList<Cell> EmptyCells
        {
            get
            {
                if (_emptyCellsDirty)
                    RebuildEmptyCells();
                return _emptyCells;
            }
        }

        /// <summary>마지막 TryMove의 이동 기록. 움직이지 않았으면 빈 목록.</summary>
        public IReadOnlyList<TileMove> LastMoves => _lastMoves;

        /// <summary>
        /// 성공한 TryMove 횟수(Clear와 관계없이 계속 늘어남). Merged·Changed 발행 전에 늘어난다.
        /// LastMoves는 TryPlace·TryTake 뒤에도 지난 이동 기록이 남으므로, 새 이동의 기록인지는 이 값이 바뀌었는지로 구분한다.
        /// </summary>
        public int MoveCount { get; private set; }

        /// <exception cref="ArgumentOutOfRangeException">범위 밖</exception>
        public TileData GetTile(Cell cell)
        {
            return _tiles[IndexOf(cell)];
        }

        /// <summary>미는 방향으로 밀고 병합한다. 움직임이 없으면 false(상태·이벤트 변화 없음).</summary>
        /// <exception cref="ArgumentOutOfRangeException">정의되지 않은 방향</exception>
        public bool TryMove(Direction dir)
        {
            int lineCount;
            int lineLength;
            switch (dir)
            {
                case Direction.Up:
                case Direction.Down:
                    lineCount = Width;
                    lineLength = Height;
                    break;
                case Direction.Left:
                case Direction.Right:
                    lineCount = Height;
                    lineLength = Width;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(dir), dir, "정의되지 않은 방향입니다.");
            }

            _lastMoves.Clear();
            var line = new TileData[lineLength];
            var cells = new Cell[lineLength];
            List<(Cell cell, int level)> merges = null;
            bool moved = false;

            for (int lineIndex = 0; lineIndex < lineCount; lineIndex++)
            {
                for (int k = 0; k < lineLength; k++)
                {
                    cells[k] = CellAt(dir, lineIndex, k);
                    line[k] = _tiles[IndexOf(cells[k])];
                }

                LineResult result = _mergeRule.Resolve(line, MaxLevel);
                if (result.Line == null || result.Line.Length != lineLength)
                    throw new InvalidOperationException($"[Craft] 병합 규칙 {_mergeRule.GetType().Name}이 길이 {lineLength}가 아닌 줄을 돌려줬습니다.");

                bool lineChanged = result.Moves.Count > 0;
                for (int k = 0; k < lineLength && !lineChanged; k++)
                    lineChanged = result.Line[k] != line[k];
                if (!lineChanged)
                    continue;

                moved = true;
                for (int k = 0; k < lineLength; k++)
                    _tiles[IndexOf(cells[k])] = result.Line[k];

                for (int m = 0; m < result.Moves.Count; m++)
                {
                    LineMove move = result.Moves[m];
                    _lastMoves.Add(new TileMove(cells[move.From], cells[move.To], move.Merged));

                    // 병합은 같은 To의 LineMove 2개 → 두 번째에서 한 번만 기록
                    if (move.Merged && IsSecondMergeMove(result.Moves, m))
                    {
                        merges ??= new List<(Cell, int)>();
                        merges.Add((cells[move.To], result.Line[move.To].Level));
                    }
                }
            }

            if (!moved)
                return false;

            MoveCount++;
            _emptyCellsDirty = true;
            if (merges != null)
            {
                foreach ((Cell cell, int level) in merges)
                    Merged?.Invoke(cell, level);
            }
            Changed?.Invoke();
            return true;
        }

        /// <summary>빈 칸에 블록을 놓는다. 이미 차 있으면 false.</summary>
        /// <exception cref="ArgumentOutOfRangeException">범위 밖</exception>
        /// <exception cref="ArgumentException">빈 블록, MaxLevel(&gt; 0) 초과</exception>
        public bool TryPlace(Cell cell, TileData tile)
        {
            int index = IndexOf(cell);
            if (tile.IsEmpty)
                throw new ArgumentException("빈 블록은 놓을 수 없습니다.", nameof(tile));
            if (MaxLevel > 0 && tile.Level > MaxLevel)
                throw new ArgumentException($"레벨 {tile.Level}이 MaxLevel {MaxLevel}을 넘습니다.", nameof(tile));
            if (!_tiles[index].IsEmpty)
                return false;

            _tiles[index] = tile;
            _emptyCellsDirty = true;
            Changed?.Invoke();
            return true;
        }

        /// <summary>블록을 꺼낸다(칸은 비움). 빈 칸이면 false.</summary>
        /// <exception cref="ArgumentOutOfRangeException">범위 밖</exception>
        public bool TryTake(Cell cell, out TileData tile)
        {
            int index = IndexOf(cell);
            tile = _tiles[index];
            if (tile.IsEmpty)
                return false;

            _tiles[index] = TileData.Empty;
            _emptyCellsDirty = true;
            Changed?.Invoke();
            return true;
        }

        public void Clear()
        {
            Array.Clear(_tiles, 0, _tiles.Length);
            _emptyCellsDirty = true;
            Changed?.Invoke();
        }

        private int IndexOf(Cell cell)
        {
            if (cell.X < 0 || cell.X >= Width || cell.Y < 0 || cell.Y >= Height)
                throw new ArgumentOutOfRangeException(nameof(cell), cell, $"{Width}x{Height} 판 밖입니다.");
            return cell.Y * Width + cell.X;
        }

        /// <summary>줄 lineIndex의 k번째 칸. k = 0이 미는 방향 쪽 끝.</summary>
        private Cell CellAt(Direction dir, int lineIndex, int k)
        {
            switch (dir)
            {
                case Direction.Up: return new Cell(lineIndex, Height - 1 - k);
                case Direction.Down: return new Cell(lineIndex, k);
                case Direction.Left: return new Cell(k, lineIndex);
                default: return new Cell(Width - 1 - k, lineIndex);
            }
        }

        private static bool IsSecondMergeMove(IReadOnlyList<LineMove> moves, int index)
        {
            int to = moves[index].To;
            for (int i = 0; i < index; i++)
            {
                if (moves[i].Merged && moves[i].To == to)
                    return true;
            }
            return false;
        }

        private void RebuildEmptyCells()
        {
            _emptyCells.Clear();
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_tiles[y * Width + x].IsEmpty)
                        _emptyCells.Add(new Cell(x, y));
                }
            }
            _emptyCellsDirty = false;
        }
    }
}
