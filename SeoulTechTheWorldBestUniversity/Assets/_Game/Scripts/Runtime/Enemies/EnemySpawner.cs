using System;
using System.Collections.Generic;
using Game.Common;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    public sealed class EnemySpawner : MonoBehaviour, IEnemySpawner
    {
        [SerializeField] private InterfaceRef<IPlayfield> playfield;
        [SerializeField] private EnemyRegistry registry;
        [SerializeField] private WaveData waveData;
        [SerializeField] private Transform poolRoot;
        [SerializeField] private int seed;
        [SerializeField] private LineContactRuleAsset contactRule;
        [SerializeField, Min(0f)] private float spawnOffsetRatio = 0.08f;
        private IPlayfield field;
        private ILineContactRule contact;
        private SpawnSchedule schedule;
        private readonly Dictionary<EnemyData, ComponentPool<Enemy>> pools = new Dictionary<EnemyData, ComponentPool<Enemy>>();
        private readonly Dictionary<Enemy, ComponentPool<Enemy>> owners = new Dictionary<Enemy, ComponentPool<Enemy>>();
        private readonly List<BasicSpawn> requests = new List<BasicSpawn>();
        private readonly List<Enemy> snapshot = new List<Enemy>();
        private readonly List<ReturnItem> pending = new List<ReturnItem>();
        private bool running, configured, clearing;
        private int generation;
        public int Wave => schedule != null && schedule.IsRunning ? 1 : 0;
        public bool IsBossWave => false;
        private readonly struct ReturnItem
        {
            public readonly Enemy Enemy; public readonly ComponentPool<Enemy> Pool; public readonly int Frame;
            public ReturnItem(Enemy enemy, ComponentPool<Enemy> pool) { Enemy = enemy; Pool = pool; Frame = Time.frameCount; }
        }
        private void Awake()
        {
            field = playfield.Value;
            if (field == null || registry == null || waveData == null || poolRoot == null)
            {
                Debug.LogError("[Enemies] Spawner의 playfield, registry, waveData, poolRoot 연결을 확인하세요.", this);
                enabled = false; return;
            }
            if (spawnOffsetRatio < 0f || float.IsNaN(spawnOffsetRatio) || float.IsInfinity(spawnOffsetRatio))
                throw new ArgumentOutOfRangeException(nameof(spawnOffsetRatio), "출발 높이 비율은 유한한 0 이상의 값이어야 합니다.");
            waveData.Validate(); contact = contactRule != null ? contactRule.Create() : new PointContactRule();
            schedule = new SpawnSchedule(waveData.StartSpawnInterval, waveData.XMargin01, waveData.Normals.Length,
                seed == 0 ? new System.Random() : new System.Random(seed)); configured = true;
        }
        private void OnEnable()
        {
            if (!configured) return;
            EventManager.RoundStarted += StartRound; EventManager.StateChanged += StateChanged;
            SetRunning(GameManager.Instance != null && GameManager.Instance.State == GameState.Playing);
        }
        private void OnDisable()
        {
            EventManager.RoundStarted -= StartRound; EventManager.StateChanged -= StateChanged;
            SetRunning(false); if (configured) { DespawnAll(); schedule.Reset(); }
        }
        private void StartRound()
        {
            DespawnAll(); schedule.Reset();
            foreach (var data in waveData.Normals) PoolFor(data);
            schedule.Start(); EventManager.RaiseWaveStarted(1, false);
        }
        private void StateChanged(GameState from, GameState to)
        {
            SetRunning(to == GameState.Playing);
            if (to == GameState.Menu) { DespawnAll(); schedule.Reset(); }
        }
        private void SetRunning(bool value) { running = value; if (registry != null) registry.Running = value; }
        private void Update()
        {
            if (!running || !configured) return;
            requests.Clear(); schedule.Tick(Time.deltaTime, requests); int version = generation;
            foreach (var request in requests)
            {
                if (!running || version != generation) break;
                Rect bounds = field.BattlefieldWorld;
                // X01 already includes the margin. Apply it once, as the public SpawnRequest contract requires.
                Spawn(waveData.Normals[request.TypeIndex], new Vector3(bounds.xMin + bounds.width * request.X01,
                    bounds.yMax + bounds.height * spawnOffsetRatio, 0f));
            }
        }
        public Enemy Spawn(EnemyData data, Vector3 position, float hpScale = 1f, float speedScale = 1f)
        {
            if (!configured) throw new InvalidOperationException("Spawner is not configured.");
            if (clearing) throw new InvalidOperationException("라운드 정리(DespawnAll) 중에는 Spawn할 수 없습니다. 훅의 OnExit에서 reason이 Despawned인지 확인하세요.");
            if (data == null) throw new ArgumentNullException(nameof(data)); data.Validate();
            var pool = PoolFor(data); var enemy = pool.Get(position, Quaternion.identity);
            owners.Add(enemy, pool); enemy.Ended += OnEnded; enemy.Spawner = this;
            try
            {
                enemy.Init(data, field, position, hpScale, speedScale); enemy.SetContactRule(contact); registry.Register(enemy); return enemy;
            }
            catch
            {
                if (owners.Remove(enemy)) { enemy.Ended -= OnEnded; pool.Release(enemy); }
                throw;
            }
        }
        private ComponentPool<Enemy> PoolFor(EnemyData data)
        {
            if (!pools.TryGetValue(data, out var pool)) { pool = new ComponentPool<Enemy>(data.Prefab, poolRoot, data.Prewarm); pools.Add(data, pool); }
            return pool;
        }
        private void OnEnded(Enemy enemy)
        {
            enemy.Ended -= OnEnded;
            if (!owners.TryGetValue(enemy, out var pool)) return;
            owners.Remove(enemy); pending.Add(new ReturnItem(enemy, pool));
        }
        private void LateUpdate()
        {
            for (int i = pending.Count - 1; i >= 0; --i)
            {
                var item = pending[i]; if (item.Frame >= Time.frameCount) continue;
                item.Pool.Release(item.Enemy); pending.RemoveAt(i);
            }
        }
        public void DespawnAll()
        {
            if (clearing) return; generation++; clearing = true;
            try
            {
                snapshot.Clear(); snapshot.AddRange(owners.Keys);
                foreach (var enemy in snapshot) if (enemy != null) enemy.Despawn();
            }
            finally { snapshot.Clear(); clearing = false; }
        }
        private void OnDestroy()
        {
            foreach (var owner in owners) if (owner.Key != null) owner.Key.Ended -= OnEnded;
            owners.Clear(); pending.Clear(); foreach (var pool in pools.Values) pool.Dispose(); pools.Clear();
        }
    }
}
