using System;
using System.Collections.Generic;
using Game.Core;
using Game.Craft;
using NUnit.Framework;
using static Game.Tests.CraftTests.CraftTestUtil;

namespace Game.Tests.CraftTests
{
    public class TileSpawnerTests
    {
        private static MergeGrid EmptyGrid(int width = 4, int height = 4, int maxLevel = 0) => new MergeGrid(new BoardRules(width, height, maxLevel));

        [Test]
        public void FillStart_DefaultRules_PlacesStartCountTiles()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules(), new Random(1));

            int placed = spawner.FillStart();

            Assert.That(placed, Is.EqualTo(2));
            Assert.That(CountTiles(grid), Is.EqualTo(2));
        }

        [Test]
        public void FillStart_MoreThanCapacity_PlacesUntilFullAndDiscardsRest()
        {
            MergeGrid grid = EmptyGrid(2, 2);
            var spawner = new TileSpawner(grid, new SpawnRules { StartCount = 10 }, new Random(1));

            int placed = spawner.FillStart();

            Assert.That(placed, Is.EqualTo(4));
            Assert.That(grid.IsFull, Is.True);
        }

        [Test]
        public void OnMoved_DefaultRules_PlacesOneTile()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules(), new Random(1));

            spawner.OnMoved();

            Assert.That(CountTiles(grid), Is.EqualTo(1));
        }

        [Test]
        public void OnMoved_PerMoveZero_PlacesNothing()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules { PerMove = 0 }, new Random(1));

            spawner.OnMoved();

            Assert.That(CountTiles(grid), Is.EqualTo(0));
        }

        [Test]
        public void OnMoved_FullGrid_PlacesNothingAndDoesNotThrow()
        {
            MergeGrid grid = Grid("1 2", "3 4");
            var spawner = new TileSpawner(grid, new SpawnRules { PerMove = 3 }, new Random(1));
            int spawned = 0;
            spawner.Spawned += (_, __) => spawned++;

            Assert.DoesNotThrow(() => spawner.OnMoved());
            Assert.That(spawned, Is.EqualTo(0));
            Assert.That(Rows(grid), Is.EqualTo(new[] { "1 2", "3 4" }));
        }

        [Test]
        public void Tick_IntervalZero_NeverSpawns()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules { Interval = 0f }, new Random(1));

            spawner.Tick(100f);

            Assert.That(CountTiles(grid), Is.EqualTo(0));
        }

        [Test]
        public void Tick_IntervalElapsed_SpawnsPerTimerTiles()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules { Interval = 1f, PerTimer = 2 }, new Random(1));

            spawner.Tick(0.5f);
            int afterHalf = CountTiles(grid);
            spawner.Tick(0.5f);
            int afterOne = CountTiles(grid);
            spawner.Tick(2f);
            int afterThree = CountTiles(grid);

            Assert.That(afterHalf, Is.EqualTo(0));
            Assert.That(afterOne, Is.EqualTo(2));
            Assert.That(afterThree, Is.EqualTo(6));
        }

        [Test]
        public void Reset_PartialTimer_StartsFromZero()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules { Interval = 1f }, new Random(1));
            spawner.Tick(0.9f);

            spawner.Reset();
            spawner.Tick(0.5f);

            Assert.That(CountTiles(grid), Is.EqualTo(0));
        }

        [TestCase(-0.1f)]
        [TestCase(float.NaN)]
        public void Tick_InvalidDt_ThrowsArgumentOutOfRange(float dt)
        {
            var spawner = new TileSpawner(EmptyGrid(), new SpawnRules(), new Random(1));

            Assert.Throws<ArgumentOutOfRangeException>(() => spawner.Tick(dt));
        }

        [Test]
        public void OnEnemyKilled_PerKillZero_PlacesNothing()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules(), new Random(1));

            spawner.OnEnemyKilled();

            Assert.That(CountTiles(grid), Is.EqualTo(0));
        }

        [Test]
        public void OnEnemyKilled_PerKillTwo_PlacesTwoTiles()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules { PerKill = 2 }, new Random(1));

            spawner.OnEnemyKilled();

            Assert.That(CountTiles(grid), Is.EqualTo(2));
        }

        [Test]
        public void Spawn_SameSeed_IsDeterministic()
        {
            MergeGrid a = EmptyGrid();
            MergeGrid b = EmptyGrid();
            var rules = new SpawnRules { StartCount = 6 };

            new TileSpawner(a, rules, new Random(42)).FillStart();
            new TileSpawner(b, rules, new Random(42)).FillStart();

            Assert.That(Rows(a), Is.EqualTo(Rows(b)));
        }

        [Test]
        public void Spawn_WeightedLevels_OnlyUsesConfiguredLevels()
        {
            MergeGrid grid = EmptyGrid();
            var rules = new SpawnRules
            {
                StartCount = 16,
                Levels = new[] { new WeightedLevel(1, 0), new WeightedLevel(3, 1), new WeightedLevel(5, 1) }
            };

            new TileSpawner(grid, rules, new Random(7)).FillStart();

            var seen = new HashSet<int>();
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    seen.Add(grid.GetTile(new Cell(x, y)).Level);
            Assert.That(seen, Is.SubsetOf(new[] { 3, 5 }));
            Assert.That(grid.IsFull, Is.True);
        }

        [Test]
        public void Spawn_Placed_RaisesSpawnedEvent()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules { StartCount = 3 }, new Random(3));
            var spawned = new List<(Cell cell, TileData tile)>();
            spawner.Spawned += (cell, tile) => spawned.Add((cell, tile));

            spawner.FillStart();

            Assert.That(spawned.Count, Is.EqualTo(3));
            foreach ((Cell cell, TileData tile) in spawned)
                Assert.That(grid.GetTile(cell), Is.EqualTo(tile));
        }

        [Test]
        public void OnTileTaken_GridBecameEmpty_RefillsEmptyRefillCountAtRandomCells()
        {
            MergeGrid grid = Grid("0 0 0 0", "0 0 0 0", "0 0 0 0", "0 0 0 4");
            var spawner = new TileSpawner(grid, new SpawnRules(), new Random(5));
            grid.TryTake(new Cell(3, 0), out _);

            spawner.OnTileTaken();

            Assert.That(CountTiles(grid), Is.EqualTo(2));
        }

        [Test]
        public void OnTileTaken_RefillCountZero_PlacesNothing()
        {
            MergeGrid grid = EmptyGrid();
            var spawner = new TileSpawner(grid, new SpawnRules { EmptyRefillCount = 0 }, new Random(5));

            spawner.OnTileTaken();

            Assert.That(CountTiles(grid), Is.EqualTo(0));
        }

        [Test]
        public void OnTileTaken_GridNotEmpty_PlacesNothing()
        {
            MergeGrid grid = Grid("1 0", "0 0");
            var spawner = new TileSpawner(grid, new SpawnRules(), new Random(5));

            spawner.OnTileTaken();

            Assert.That(CountTiles(grid), Is.EqualTo(1));
        }

        [Test]
        public void Ctor_MaxLevelZero_AllowsAnySpawnLevel()
        {
            MergeGrid grid = EmptyGrid(maxLevel: 0);
            var rules = new SpawnRules { StartCount = 1, Levels = new[] { new WeightedLevel(50, 1) } };

            var spawner = new TileSpawner(grid, rules, new Random(1));
            spawner.FillStart();

            Assert.That(CountTiles(grid), Is.EqualTo(1));
            Assert.That(grid.GetTile(FindTile(grid)).Level, Is.EqualTo(50));
        }

        [Test]
        public void Ctor_RulesModifiedAfterCreate_SpawnerUsesCopy()
        {
            MergeGrid grid = EmptyGrid();
            var rules = new SpawnRules { PerMove = 1 };
            var spawner = new TileSpawner(grid, rules, new Random(1));

            rules.PerMove = 5;
            spawner.OnMoved();

            Assert.That(CountTiles(grid), Is.EqualTo(1));
        }

        private static readonly object[] InvalidRules =
        {
            new object[] { "PerMove 음수", new SpawnRules { PerMove = -1 } },
            new object[] { "Interval 음수", new SpawnRules { Interval = -1f } },
            new object[] { "Interval NaN", new SpawnRules { Interval = float.NaN } },
            new object[] { "StartCount 음수", new SpawnRules { StartCount = -1 } },
            new object[] { "EmptyRefillCount 음수", new SpawnRules { EmptyRefillCount = -1 } },
            new object[] { "Levels 비어 있음", new SpawnRules { Levels = new WeightedLevel[0] } },
            new object[] { "Levels null", new SpawnRules { Levels = null } },
            new object[] { "가중치 합 0", new SpawnRules { Levels = new[] { new WeightedLevel(1, 0) } } },
            new object[] { "기본값 레벨 0", new SpawnRules { Levels = new[] { default(WeightedLevel) } } },
            new object[] { "MaxLevel 초과", new SpawnRules { Levels = new[] { new WeightedLevel(4, 1) } } }
        };

        [TestCaseSource(nameof(InvalidRules))]
        public void Ctor_InvalidSpawnRules_ThrowsArgumentException(string reason, SpawnRules rules)
        {
            MergeGrid grid = EmptyGrid(maxLevel: 3);

            Assert.Catch<ArgumentException>(() => new TileSpawner(grid, rules, new Random(1)), reason);
        }

        [Test]
        public void Ctor_NullArguments_ThrowsArgumentNullException()
        {
            MergeGrid grid = EmptyGrid();

            Assert.Throws<ArgumentNullException>(() => new TileSpawner(null, new SpawnRules(), new Random(1)));
            Assert.Throws<ArgumentNullException>(() => new TileSpawner(grid, null, new Random(1)));
            Assert.Throws<ArgumentNullException>(() => new TileSpawner(grid, new SpawnRules(), null));
        }

        [Test]
        public void WeightedLevel_InvalidValues_ThrowsArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeightedLevel(0, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new WeightedLevel(1, -1));
        }

        [Test]
        public void SpawnRules_Clone_ModifyCopyKeepsOriginal()
        {
            var original = new SpawnRules();

            SpawnRules copy = original.Clone();
            copy.PerMove = 9;
            copy.Levels[0] = new WeightedLevel(7, 1);

            Assert.That(original.PerMove, Is.EqualTo(1));
            Assert.That(original.Levels[0].Level, Is.EqualTo(1));
        }

        private static Cell FindTile(MergeGrid grid)
        {
            for (int y = 0; y < grid.Height; y++)
                for (int x = 0; x < grid.Width; x++)
                    if (!grid.GetTile(new Cell(x, y)).IsEmpty)
                        return new Cell(x, y);
            throw new InvalidOperationException("블록이 없습니다.");
        }
    }
}
