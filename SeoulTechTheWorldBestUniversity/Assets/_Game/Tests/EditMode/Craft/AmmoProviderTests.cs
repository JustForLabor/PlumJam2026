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

        // ── 장전 칸(T23): 화면 강조 = 실제 소모 ─────────────────

        [Test]
        public void TryGetLoadedCell_EmptyGrid_ReturnsFalse()
        {
            var ammo = new AmmoProvider(new MergeGrid(new BoardRules()), new Random(1));

            Assert.That(ammo.TryGetLoadedCell(out _), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void TryConsume_TiedHighest_TakesReportedLoadedCell(int pick)
        {
            MergeGrid grid = Grid("3 0", "0 3");
            var ammo = new AmmoProvider(grid, new FixedRandom(pick));

            ammo.TryGetLoadedCell(out Cell loaded);
            ammo.TryConsume(out int level);

            Assert.That(level, Is.EqualTo(3));
            Assert.That(grid.GetTile(loaded).IsEmpty, Is.True);
            Assert.That(CountTiles(grid), Is.EqualTo(1));
        }

        [Test]
        public void TryGetLoadedCell_OtherCellsChange_KeepsSameTiedCell()
        {
            // 후보 (1,0)·(0,1) 중 (0,1)을 고른 뒤에는 다른 칸이 바뀌어도 다시 고르지 않는다(다시 고르면 (1,0))
            MergeGrid grid = Grid("3 0 0", "0 3 0");
            var ammo = new AmmoProvider(grid, new FixedRandom(1, 0));

            grid.TryPlace(new Cell(2, 0), new TileData(1));
            grid.TryPlace(new Cell(2, 1), new TileData(3));
            grid.TryTake(new Cell(2, 0), out _);

            Assert.That(ammo.TryGetLoadedCell(out Cell cell), Is.True);
            Assert.That(cell, Is.EqualTo(new Cell(0, 1)));
        }

        [Test]
        public void TryGetLoadedCell_LoadedTileSlides_FollowsTile()
        {
            // 후보 (0,0)·(1,1) 중 (1,1)을 고른 뒤 왼쪽으로 밀면 그 블록은 (0,1)로 간다(다시 고르면 (0,0))
            MergeGrid grid = Grid("0 3", "3 0");
            var ammo = new AmmoProvider(grid, new FixedRandom(1, 0));

            grid.TryMove(Direction.Left);

            Assert.That(ammo.TryGetLoadedCell(out Cell cell), Is.True);
            Assert.That(cell, Is.EqualTo(new Cell(0, 1)));
        }

        [Test]
        public void TryGetLoadedCell_LoadedTileMerges_FollowsToMergedCell()
        {
            // (1,1)을 고른 뒤 왼쪽 → 두 줄이 모두 병합해 레벨 3이 (0,0)·(0,1) 동률. 장전 블록이 합쳐진 (0,1)을 따라간다
            MergeGrid grid = Grid("2 2", "2 2");
            var ammo = new AmmoProvider(grid, new FixedRandom(3, 0));

            grid.TryMove(Direction.Left);

            Assert.That(ammo.TryGetLoadedCell(out Cell cell), Is.True);
            Assert.That(cell, Is.EqualTo(new Cell(0, 1)));
            Assert.That(ammo.LoadedLevel, Is.EqualTo(3));
        }

        [Test]
        public void TryGetLoadedCell_AskedBeforeAmmoSeesChanged_IsUpToDateAndRaisesOnce()
        {
            // grid.Changed를 AmmoProvider보다 먼저 구독한 쪽에서 물어도 최신 칸이고, LoadedLevelChanged는 한 번만
            var grid = new MergeGrid(new BoardRules(2, 1));
            AmmoProvider ammo = null;
            Cell seen = default;
            bool seenLoaded = false;
            grid.Changed += () => seenLoaded = ammo.TryGetLoadedCell(out seen);
            ammo = new AmmoProvider(grid, new Random(1));
            var events = new List<int>();
            ammo.LoadedLevelChanged += events.Add;

            grid.TryPlace(new Cell(1, 0), new TileData(2));

            Assert.That(seenLoaded, Is.True);
            Assert.That(seen, Is.EqualTo(new Cell(1, 0)));
            Assert.That(events, Is.EqualTo(new[] { 2 }));
        }

        [Test]
        public void TryConsume_RandomPlay_AlwaysTakesReportedLoadedCell()
        {
            // 이동·생성·발사를 섞어도 TryConsume이 꺼내는 블록 = 직전 TryGetLoadedCell(최고 레벨 중 하나)
            var grid = new MergeGrid(new BoardRules());
            var ammo = new AmmoProvider(grid, new Random(7));
            var spawner = new TileSpawner(grid, new SpawnRules(), new Random(11));
            var dice = new Random(3);
            spawner.FillStart();

            for (int step = 0; step < 500; step++)
            {
                if (dice.Next(3) > 0)
                {
                    if (grid.TryMove((Direction)dice.Next(4)))
                        spawner.OnMoved();
                    continue;
                }

                bool loaded = ammo.TryGetLoadedCell(out Cell cell);
                int expected = loaded ? grid.GetTile(cell).Level : 0;
                int highest = 0;
                for (int y = 0; y < grid.Height; y++)
                    for (int x = 0; x < grid.Width; x++)
                        highest = Math.Max(highest, grid.GetTile(new Cell(x, y)).Level);

                bool consumed = ammo.TryConsume(out int level);

                Assert.That(consumed, Is.EqualTo(loaded), $"step {step}");
                Assert.That(expected, Is.EqualTo(highest), $"step {step}");
                Assert.That(level, Is.EqualTo(expected), $"step {step}");
                if (loaded)
                    Assert.That(grid.GetTile(cell).IsEmpty, Is.True, $"step {step}");
                spawner.OnTileTaken();
            }
        }

        [Test]
        public void TryConsumeAndTryGetLoadedCell_AfterDispose_ThrowObjectDisposed()
        {
            var ammo = new AmmoProvider(Grid("0 2"), new Random(1));

            ammo.Dispose();

            Assert.Throws<ObjectDisposedException>(() => ammo.TryConsume(out _));
            Assert.Throws<ObjectDisposedException>(() => ammo.TryGetLoadedCell(out _));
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
