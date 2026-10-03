using System;
using System.Collections.Generic;
using Game.Core;
using Game.Craft;
using NUnit.Framework;
using static Game.Tests.CraftTests.CraftTestUtil;

namespace Game.Tests.CraftTests
{
    public class MergeGridTests
    {
        // ── 밀기·병합 ──────────────────────────────────────────

        [Test]
        public void TryMove_TwoEqualAdjacent_MergesToNextLevel()
        {
            MergeGrid grid = Grid("1 1 0 0");

            bool moved = grid.TryMove(Direction.Left);

            Assert.That(moved, Is.True);
            Assert.That(Rows(grid), Is.EqualTo(new[] { "2 0 0 0" }));
        }

        [Test]
        public void TryMove_FourEqualInRow_MergesTwoPairsOnly()
        {
            MergeGrid grid = Grid("1 1 1 1");

            grid.TryMove(Direction.Left);

            Assert.That(Rows(grid), Is.EqualTo(new[] { "2 2 0 0" }));
        }

        [Test]
        public void TryMove_PairThenHigher_MergesLeadingPairOnly()
        {
            MergeGrid grid = Grid("1 1 2 0");

            grid.TryMove(Direction.Left);

            Assert.That(Rows(grid), Is.EqualTo(new[] { "2 2 0 0" }));
        }

        [Test]
        public void TryMove_MergedResult_DoesNotMergeAgainInSameMove()
        {
            MergeGrid grid = Grid("2 1 1 0");

            grid.TryMove(Direction.Left);

            Assert.That(Rows(grid), Is.EqualTo(new[] { "2 2 0 0" }));
        }

        [Test]
        public void TryMove_NoMovement_ReturnsFalseAndKeepsState()
        {
            MergeGrid grid = Grid("1 2 0 0", "3 0 0 0");
            int changed = 0;
            grid.Changed += () => changed++;

            bool moved = grid.TryMove(Direction.Left);

            Assert.That(moved, Is.False);
            Assert.That(Rows(grid), Is.EqualTo(new[] { "1 2 0 0", "3 0 0 0" }));
            Assert.That(changed, Is.EqualTo(0));
        }

        [Test]
        public void TryMove_NoMovement_ClearsLastMoves()
        {
            MergeGrid grid = Grid("0 1 0 0");
            grid.TryMove(Direction.Left);
            Assume.That(grid.LastMoves.Count, Is.GreaterThan(0));

            grid.TryMove(Direction.Left);

            Assert.That(grid.LastMoves, Is.Empty);
        }

        [TestCase(Direction.Up, 1, 3)]
        [TestCase(Direction.Down, 1, 0)]
        [TestCase(Direction.Left, 0, 1)]
        [TestCase(Direction.Right, 3, 1)]
        public void TryMove_AllFourDirections_PushToCorrectEdge(Direction dir, int expectedX, int expectedY)
        {
            var grid = new MergeGrid(new BoardRules());
            grid.TryPlace(new Cell(1, 1), new TileData(3));

            grid.TryMove(dir);

            Assert.That(grid.GetTile(new Cell(expectedX, expectedY)), Is.EqualTo(new TileData(3)));
            Assert.That(CountTiles(grid), Is.EqualTo(1));
        }

        [TestCase(Direction.Up, "4 0", "0 0")]
        [TestCase(Direction.Down, "0 0", "4 0")]
        public void TryMove_VerticalMerge_UsesColumns(Direction dir, string expectedTop, string expectedBottom)
        {
            MergeGrid grid = Grid("3 0", "3 0");

            grid.TryMove(dir);

            Assert.That(Rows(grid), Is.EqualTo(new[] { expectedTop, expectedBottom }));
        }

        [Test]
        public void TryMove_Merge_RaisesMergedWithResultLevelAndChangedOnce()
        {
            MergeGrid grid = Grid("0 0 0 0", "1 1 2 2");
            var merged = new List<(Cell cell, int level)>();
            int changed = 0;
            grid.Merged += (cell, level) => merged.Add((cell, level));
            grid.Changed += () => changed++;

            grid.TryMove(Direction.Left);

            Assert.That(merged, Is.EqualTo(new List<(Cell, int)> { (new Cell(0, 0), 2), (new Cell(1, 0), 3) }));
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void TryMove_Valid_RecordsLastMovesWithMergedFlag()
        {
            MergeGrid grid = Grid("0 1 0 1", "0 0 0 2");

            grid.TryMove(Direction.Left);

            Assert.That(grid.LastMoves, Is.EquivalentTo(new[]
            {
                new TileMove(new Cell(3, 0), new Cell(0, 0), false),
                new TileMove(new Cell(1, 1), new Cell(0, 1), true),
                new TileMove(new Cell(3, 1), new Cell(0, 1), true)
            }));
        }

        [Test]
        public void TryMove_MergeInPlace_RecordsMergedTileWithSameFromAndTo()
        {
            MergeGrid grid = Grid("1 1 0 0");

            grid.TryMove(Direction.Left);

            Assert.That(grid.LastMoves, Does.Contain(new TileMove(new Cell(0, 0), new Cell(0, 0), true)));
            Assert.That(grid.LastMoves, Does.Contain(new TileMove(new Cell(1, 0), new Cell(0, 0), true)));
        }

        [Test]
        public void MoveCount_SuccessfulMoveOnly_Increments()
        {
            MergeGrid grid = Grid("1 0");

            bool blocked = grid.TryMove(Direction.Left);
            grid.TryMove(Direction.Right);
            grid.TryPlace(new Cell(0, 0), new TileData(1));
            grid.TryTake(new Cell(0, 0), out _);
            grid.Clear();

            Assert.That(blocked, Is.False);
            Assert.That(grid.MoveCount, Is.EqualTo(1));
        }

        [Test]
        public void MoveCount_InMergedAndChangedHandlers_AlreadyIncremented()
        {
            MergeGrid grid = Grid("1 1");
            int atMerged = -1;
            int atChanged = -1;
            grid.Merged += (cell, level) => atMerged = grid.MoveCount;
            grid.Changed += () => atChanged = grid.MoveCount;

            grid.TryMove(Direction.Left);

            Assert.That(atMerged, Is.EqualTo(1));
            Assert.That(atChanged, Is.EqualTo(1));
        }

        [Test]
        public void TryMove_MaxLevelZero_MergesWithoutCap()
        {
            MergeGrid grid = Grid("20 20");

            grid.TryMove(Direction.Left);

            Assert.That(Rows(grid), Is.EqualTo(new[] { "21 0" }));
        }

        [Test]
        public void TryMove_MaxLevelSet_DoesNotMergeAtCap()
        {
            MergeGrid grid = Grid(3, "0 3 3");

            bool moved = grid.TryMove(Direction.Left);

            Assert.That(moved, Is.True);
            Assert.That(Rows(grid), Is.EqualTo(new[] { "3 3 0" }));
        }

        [Test]
        public void TryMove_CustomMergeRule_UsesInjectedRule()
        {
            var grid = new MergeGrid(new BoardRules(4, 1), new SlideOnlyRule());
            Fill(grid, "0 1 0 1");

            grid.TryMove(Direction.Left);

            Assert.That(Rows(grid), Is.EqualTo(new[] { "1 1 0 0" }));
        }

        [Test]
        public void TryMove_RuleReturnsWrongLength_ThrowsInvalidOperation()
        {
            var grid = new MergeGrid(new BoardRules(4, 1), new BrokenRule());
            Fill(grid, "1 0 0 0");

            Assert.Throws<InvalidOperationException>(() => grid.TryMove(Direction.Left));
        }

        // ── 배치·꺼내기 ────────────────────────────────────────

        [Test]
        public void TryPlace_OccupiedCell_ReturnsFalse()
        {
            MergeGrid grid = Grid("1 0");

            bool placed = grid.TryPlace(new Cell(0, 0), new TileData(2));

            Assert.That(placed, Is.False);
            Assert.That(grid.GetTile(new Cell(0, 0)).Level, Is.EqualTo(1));
        }

        [TestCase(-1, 0)]
        [TestCase(0, -1)]
        [TestCase(4, 0)]
        [TestCase(0, 4)]
        public void TryPlace_OutOfRange_ThrowsArgumentException(int x, int y)
        {
            var grid = new MergeGrid(new BoardRules());

            Assert.Catch<ArgumentException>(() => grid.TryPlace(new Cell(x, y), new TileData(1)));
        }

        [Test]
        public void TryPlace_EmptyTile_ThrowsArgumentException()
        {
            var grid = new MergeGrid(new BoardRules());

            Assert.Catch<ArgumentException>(() => grid.TryPlace(new Cell(0, 0), TileData.Empty));
        }

        [Test]
        public void TryPlace_AboveMaxLevel_ThrowsArgumentException()
        {
            var grid = new MergeGrid(new BoardRules(4, 4, 5));

            Assert.Catch<ArgumentException>(() => grid.TryPlace(new Cell(0, 0), new TileData(6)));
        }

        [Test]
        public void TryPlace_Valid_RaisesChanged()
        {
            var grid = new MergeGrid(new BoardRules());
            int changed = 0;
            grid.Changed += () => changed++;

            grid.TryPlace(new Cell(2, 3), new TileData(1));

            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void TryTake_OccupiedCell_ReturnsTileAndEmptiesCell()
        {
            MergeGrid grid = Grid("0 5");
            int changed = 0;
            grid.Changed += () => changed++;

            bool taken = grid.TryTake(new Cell(1, 0), out TileData tile);

            Assert.That(taken, Is.True);
            Assert.That(tile.Level, Is.EqualTo(5));
            Assert.That(grid.GetTile(new Cell(1, 0)).IsEmpty, Is.True);
            Assert.That(changed, Is.EqualTo(1));
        }

        [Test]
        public void TryTake_EmptyCell_ReturnsFalse()
        {
            var grid = new MergeGrid(new BoardRules());
            int changed = 0;
            grid.Changed += () => changed++;

            bool taken = grid.TryTake(new Cell(0, 0), out TileData tile);

            Assert.That(taken, Is.False);
            Assert.That(tile.IsEmpty, Is.True);
            Assert.That(changed, Is.EqualTo(0));
        }

        [Test]
        public void GetTile_OutOfRange_ThrowsArgumentException()
        {
            var grid = new MergeGrid(new BoardRules());

            Assert.Catch<ArgumentException>(() => grid.GetTile(new Cell(4, 4)));
        }

        [Test]
        public void EmptyCells_PartiallyFilled_ReturnsOnlyEmptyCells()
        {
            MergeGrid grid = Grid("1 0", "0 2");

            IReadOnlyList<Cell> empty = grid.EmptyCells;

            Assert.That(empty, Is.EquivalentTo(new[] { new Cell(0, 0), new Cell(1, 1) }));
            Assert.That(grid.IsFull, Is.False);
        }

        [Test]
        public void EmptyCells_AfterMove_ReflectsNewState()
        {
            MergeGrid grid = Grid("0 1");
            Assume.That(grid.EmptyCells, Is.EquivalentTo(new[] { new Cell(0, 0) }));

            grid.TryMove(Direction.Left);

            Assert.That(grid.EmptyCells, Is.EquivalentTo(new[] { new Cell(1, 0) }));
        }

        [Test]
        public void IsFull_AllCellsFilled_ReturnsTrue()
        {
            MergeGrid grid = Grid("1 2", "3 4");

            Assert.That(grid.IsFull, Is.True);
            Assert.That(grid.EmptyCells, Is.Empty);
        }

        [Test]
        public void Clear_FilledGrid_EmptiesAllAndRaisesChanged()
        {
            MergeGrid grid = Grid("1 2", "3 4");
            int changed = 0;
            grid.Changed += () => changed++;

            grid.Clear();

            Assert.That(Rows(grid), Is.EqualTo(new[] { "0 0", "0 0" }));
            Assert.That(grid.EmptyCells.Count, Is.EqualTo(4));
            Assert.That(changed, Is.EqualTo(1));
        }

        [TestCase(0, 4, 0)]
        [TestCase(4, 0, 0)]
        [TestCase(4, 4, -1)]
        public void Ctor_InvalidBoardRules_ThrowsArgumentException(int width, int height, int maxLevel)
        {
            Assert.Catch<ArgumentException>(() => new MergeGrid(new BoardRules(width, height, maxLevel)));
        }

        [Test]
        public void Ctor_NullRulesOrMergeRule_ThrowsArgumentException()
        {
            Assert.Catch<ArgumentException>(() => new MergeGrid(null));
            Assert.Catch<ArgumentException>(() => new MergeGrid(new BoardRules(), null));
        }

        [Test]
        public void Ctor_NonSquareBoard_UsesWidthAndHeight()
        {
            var grid = new MergeGrid(new BoardRules(5, 3));

            Assert.That(grid.Width, Is.EqualTo(5));
            Assert.That(grid.Height, Is.EqualTo(3));
            Assert.That(grid.EmptyCells.Count, Is.EqualTo(15));
        }

        // ── 테스트용 규칙 ──────────────────────────────────────

        private sealed class SlideOnlyRule : IMergeRule
        {
            public LineResult Resolve(IReadOnlyList<TileData> line, int maxLevel)
            {
                var result = new TileData[line.Count];
                var moves = new List<LineMove>();
                int write = 0;
                for (int i = 0; i < line.Count; i++)
                {
                    if (line[i].IsEmpty) continue;
                    if (i != write) moves.Add(new LineMove(i, write, false));
                    result[write++] = line[i];
                }
                return new LineResult(result, moves);
            }
        }

        private sealed class BrokenRule : IMergeRule
        {
            public LineResult Resolve(IReadOnlyList<TileData> line, int maxLevel) => new LineResult(new TileData[1], new List<LineMove>());
        }
    }
}
