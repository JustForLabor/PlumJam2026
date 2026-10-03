using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Craft
{
    /// <summary>
    /// 블록 생성 "조건" 처리. 위치는 랜덤 빈 칸, 레벨은 SpawnRules.Levels 가중치로 고른다.
    /// 가득 차면 WhenFull(PauseSpawn)에 따라 남은 생성을 버린다.
    /// </summary>
    public sealed class TileSpawner
    {
        private readonly MergeGrid _grid;
        private readonly SpawnRules _rules;
        private readonly Random _rng;
        private readonly int _weightSum;
        private float _timer;

        /// <summary>블록 1개가 생성될 때마다(뷰의 생성 연출용).</summary>
        public event Action<Cell, TileData> Spawned;

        /// <param name="rules">복사본을 저장한다(이후 원본을 바꿔도 영향 없음).</param>
        /// <exception cref="ArgumentNullException">인자가 null</exception>
        /// <exception cref="ArgumentException">rules.Validate(grid.MaxLevel) 실패</exception>
        public TileSpawner(MergeGrid grid, SpawnRules rules, Random rng)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));

            rules.Validate(grid.MaxLevel);
            _rules = rules.Clone();
            foreach (WeightedLevel entry in _rules.Levels)
                _weightSum += entry.Weight;
        }

        /// <summary>StartCount개 생성. 실제로 생성한 수를 돌려준다.</summary>
        public int FillStart() => Spawn(_rules.StartCount);

        /// <summary>Interval &gt; 0일 때만 누적, 주기마다 PerTimer개.</summary>
        /// <exception cref="ArgumentOutOfRangeException">dt가 음수·NaN</exception>
        public void Tick(float dt)
        {
            if (!(dt >= 0f) || float.IsInfinity(dt))
                throw new ArgumentOutOfRangeException(nameof(dt), dt, "0 이상의 유한한 값이어야 합니다.");
            if (_rules.Interval <= 0f)
                return;

            _timer += dt;
            while (_timer >= _rules.Interval)
            {
                _timer -= _rules.Interval;
                Spawn(_rules.PerTimer);
            }
        }

        /// <summary>유효 이동 1회당 PerMove개.</summary>
        public void OnMoved() => Spawn(_rules.PerMove);

        /// <summary>적 처치 1회당 PerKill개.</summary>
        public void OnEnemyKilled() => Spawn(_rules.PerKill);

        /// <summary>발사로 블록이 빠진 뒤 호출. 그리드가 완전히 비었으면 EmptyRefillCount개 생성.</summary>
        public void OnTileTaken()
        {
            if (_grid.EmptyCells.Count == _grid.Width * _grid.Height)
                Spawn(_rules.EmptyRefillCount);
        }

        /// <summary>타이머 누적을 0으로.</summary>
        public void Reset()
        {
            _timer = 0f;
        }

        private int Spawn(int count)
        {
            int placed = 0;
            for (int i = 0; i < count; i++)
            {
                IReadOnlyList<Cell> empty = _grid.EmptyCells;
                if (empty.Count == 0)
                    break; // WhenFullPolicy.PauseSpawn: 남은 생성은 버림

                Cell cell = empty[_rng.Next(empty.Count)];
                var tile = new TileData(PickLevel());
                if (!_grid.TryPlace(cell, tile))
                    continue;

                placed++;
                Spawned?.Invoke(cell, tile);
            }
            return placed;
        }

        private int PickLevel()
        {
            int roll = _rng.Next(_weightSum);
            foreach (WeightedLevel entry in _rules.Levels)
            {
                if (roll < entry.Weight)
                    return entry.Level;
                roll -= entry.Weight;
            }
            return _rules.Levels[_rules.Levels.Length - 1].Level;
        }
    }
}
