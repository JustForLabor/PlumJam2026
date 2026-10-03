using System;
using System.Collections.Generic;
using Game.Core;
using Game.Craft;
using NUnit.Framework;
using static Game.Tests.CraftTests.CraftTestUtil;

namespace Game.Tests.CraftTests
{
    public class ComboTrackerTests
    {
        private const float Window = 2f;

        /// <summary>바닥 줄 오른쪽 끝에 같은 레벨 블록을 놓고 왼쪽으로 밀어 병합 1건을 만든다.</summary>
        private static void MergeOnce(MergeGrid grid)
        {
            grid.Clear();
            grid.TryPlace(new Cell(0, 0), new TileData(1));
            grid.TryPlace(new Cell(3, 0), new TileData(1));
            grid.TryMove(Direction.Left);
        }

        [Test]
        public void Merged_WithinWindow_IncrementsCombo()
        {
            var grid = new MergeGrid(new BoardRules());
            var combo = new ComboTracker(grid, Window);

            MergeOnce(grid);
            combo.Tick(1.5f);
            MergeOnce(grid);

            Assert.That(combo.Combo, Is.EqualTo(2));
        }

        [Test]
        public void Merged_TwoMergesInOneMove_CountsEach()
        {
            MergeGrid grid = Grid("1 1 2 2");
            var combo = new ComboTracker(grid, Window);
            var events = new List<int>();
            combo.ComboChanged += events.Add;

            grid.TryMove(Direction.Left);

            Assert.That(events, Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void Tick_BeforeWindow_KeepsCombo()
        {
            var grid = new MergeGrid(new BoardRules());
            var combo = new ComboTracker(grid, Window);
            MergeOnce(grid);

            combo.Tick(1.99f);

            Assert.That(combo.Combo, Is.EqualTo(1));
        }

        [Test]
        public void Tick_WindowExpired_ResetsToZeroAndRaisesComboChanged()
        {
            var grid = new MergeGrid(new BoardRules());
            var combo = new ComboTracker(grid, Window);
            var events = new List<int>();
            combo.ComboChanged += events.Add;
            MergeOnce(grid);

            combo.Tick(1f);
            combo.Tick(1f);

            Assert.That(combo.Combo, Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(new[] { 1, 0 }));
        }

        [Test]
        public void Merged_AfterExpire_StartsFromOne()
        {
            var grid = new MergeGrid(new BoardRules());
            var combo = new ComboTracker(grid, Window);
            MergeOnce(grid);
            combo.Tick(Window);

            MergeOnce(grid);

            Assert.That(combo.Combo, Is.EqualTo(1));
        }

        [Test]
        public void Merged_WindowRestartsOnEachMerge()
        {
            var grid = new MergeGrid(new BoardRules());
            var combo = new ComboTracker(grid, Window);
            MergeOnce(grid);
            combo.Tick(1.5f);
            MergeOnce(grid);

            combo.Tick(1.5f);

            Assert.That(combo.Combo, Is.EqualTo(2), "마지막 병합 기준으로 다시 2초");
        }

        [Test]
        public void Reset_ActiveCombo_ReturnsZero()
        {
            var grid = new MergeGrid(new BoardRules());
            var combo = new ComboTracker(grid, Window);
            var events = new List<int>();
            combo.ComboChanged += events.Add;
            MergeOnce(grid);

            combo.Reset();

            Assert.That(combo.Combo, Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(new[] { 1, 0 }));
        }

        [Test]
        public void Reset_NoCombo_DoesNotRaise()
        {
            var combo = new ComboTracker(new MergeGrid(new BoardRules()), Window);
            int events = 0;
            combo.ComboChanged += _ => events++;

            combo.Reset();

            Assert.That(events, Is.EqualTo(0));
        }

        [Test]
        public void Dispose_AfterDispose_IgnoresMerges()
        {
            var grid = new MergeGrid(new BoardRules());
            var combo = new ComboTracker(grid, Window);

            combo.Dispose();
            combo.Dispose();
            MergeOnce(grid);

            Assert.That(combo.Combo, Is.EqualTo(0));
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void Ctor_NonPositiveWindow_ThrowsArgumentException(float window)
        {
            Assert.Catch<ArgumentException>(() => new ComboTracker(new MergeGrid(new BoardRules()), window));
        }

        [Test]
        public void Ctor_NullGrid_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new ComboTracker(null, Window));
        }

        [Test]
        public void Tick_NegativeDt_ThrowsArgumentOutOfRange()
        {
            var combo = new ComboTracker(new MergeGrid(new BoardRules()), Window);

            Assert.Throws<ArgumentOutOfRangeException>(() => combo.Tick(-1f));
        }
    }
}
