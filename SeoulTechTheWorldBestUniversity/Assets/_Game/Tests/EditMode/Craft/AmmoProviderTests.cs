using System;
using System.Collections.Generic;
using Game.Core;
using Game.Craft;
using NUnit.Framework;
using static Game.Tests.CraftTests.CraftTestUtil;

namespace Game.Tests.CraftTests
{
    public class AmmoProviderTests
    {
        [Test]
        public void TryConsume_EmptyGrid_ReturnsFalse()
        {
            var grid = new MergeGrid(new BoardRules());
            var ammo = new AmmoProvider(grid, new Random(1));

            bool consumed = ammo.TryConsume(out int level);

            Assert.That(consumed, Is.False);
            Assert.That(level, Is.EqualTo(0));
        }

        [Test]
        public void TryConsume_HighestRule_RemovesAndReturnsHighestLevel()
        {
            MergeGrid grid = Grid("1 3", "2 1");
            var ammo = new AmmoProvider(grid, new Random(1));

            bool consumed = ammo.TryConsume(out int level);

            Assert.That(consumed, Is.True);
            Assert.That(level, Is.EqualTo(3));
            Assert.That(Rows(grid), Is.EqualTo(new[] { "1 0", "2 1" }));
        }

        [Test]
        public void TryConsume_LowestRule_RemovesAndReturnsLowestLevel()
        {
            MergeGrid grid = Grid("3 2", "4 0");
            var ammo = new AmmoProvider(grid, new Random(1), AmmoConsumeRule.Lowest);

            ammo.TryConsume(out int level);

            Assert.That(level, Is.EqualTo(2));
            Assert.That(Rows(grid), Is.EqualTo(new[] { "3 0", "4 0" }));
        }

        [TestCase(0, 1, 0, 0, 1)]
        [TestCase(1, 0, 1, 1, 0)]
        public void TryConsume_TiedHighest_PicksViaInjectedRandom(int pick, int takenX, int takenY, int keptX, int keptY)
        {
            // 후보 순서: y 오름차순 → x 오름차순. (1,0) 다음 (0,1)
            MergeGrid grid = Grid("3 0", "0 3");
            var ammo = new AmmoProvider(grid, new FixedRandom(pick));

            ammo.TryConsume(out int level);

            Assert.That(level, Is.EqualTo(3));
            Assert.That(grid.GetTile(new Cell(takenX, takenY)).IsEmpty, Is.True);
            Assert.That(grid.GetTile(new Cell(keptX, keptY)).Level, Is.EqualTo(3));
        }

        [Test]
        public void LoadedLevel_EmptyGrid_ReturnsZero()
        {
            var ammo = new AmmoProvider(new MergeGrid(new BoardRules()), new Random(1));

            Assert.That(ammo.LoadedLevel, Is.EqualTo(0));
        }

        [Test]
        public void LoadedLevel_FilledGridAtCreate_ComputedWithoutEvent()
        {
            MergeGrid grid = Grid("1 4", "2 0");

            var ammo = new AmmoProvider(grid, new Random(1));

            Assert.That(ammo.LoadedLevel, Is.EqualTo(4));
        }

        [Test]
        public void LoadedLevel_GridChanged_RaisesEventOnlyWhenValueChanges()
        {
            var grid = new MergeGrid(new BoardRules());
            var ammo = new AmmoProvider(grid, new Random(1));
            var events = new List<int>();
            ammo.LoadedLevelChanged += events.Add;

            grid.TryPlace(new Cell(0, 0), new TileData(2));
            grid.TryPlace(new Cell(1, 0), new TileData(1));
            grid.TryPlace(new Cell(2, 0), new TileData(5));
            grid.TryTake(new Cell(2, 0), out _);

            Assert.That(events, Is.EqualTo(new[] { 2, 5, 2 }));
            Assert.That(ammo.LoadedLevel, Is.EqualTo(2));
        }

        [Test]
        public void LoadedLevel_AfterConsumeLastTile_BecomesZero()
        {
            MergeGrid grid = Grid("0 3");
            var ammo = new AmmoProvider(grid, new Random(1));
            var events = new List<int>();
            ammo.LoadedLevelChanged += events.Add;

            ammo.TryConsume(out _);

            Assert.That(ammo.LoadedLevel, Is.EqualTo(0));
            Assert.That(events, Is.EqualTo(new[] { 0 }));
        }

        [Test]
        public void Dispose_AfterDispose_NoLongerReactsToGridChanged()
        {
            var grid = new MergeGrid(new BoardRules());
            var ammo = new AmmoProvider(grid, new Random(1));
            int events = 0;
            ammo.LoadedLevelChanged += _ => events++;

            ammo.Dispose();
            ammo.Dispose();
            grid.TryPlace(new Cell(0, 0), new TileData(3));

            Assert.That(events, Is.EqualTo(0));
        }

        [Test]
        public void Ctor_NullArguments_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => new AmmoProvider(null, new Random(1)));
            Assert.Throws<ArgumentNullException>(() => new AmmoProvider(new MergeGrid(new BoardRules()), null));
        }

        [Test]
        public void Ctor_UndefinedRule_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new AmmoProvider(new MergeGrid(new BoardRules()), new Random(1), (AmmoConsumeRule)99));
        }

        [Test]
        public void AmmoProvider_ImplementsCoreAmmoSource()
        {
            IAmmoSource source = new AmmoProvider(Grid("0 2"), new Random(1));

            Assert.That(source.TryConsume(out int level), Is.True);
            Assert.That(level, Is.EqualTo(2));
        }
    }
}
