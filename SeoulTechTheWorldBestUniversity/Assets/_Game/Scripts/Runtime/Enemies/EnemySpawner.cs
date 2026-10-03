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
        private IPlayfield field;
        private ILineContactRule contact;
        private WaveSchedule schedule;
        private readonly Dictionary<EnemyData, ComponentPool<Enemy>> pools = new Dictionary<EnemyData, ComponentPool<Enemy>>();
        private readonly Dictionary<Enemy, ComponentPool<Enemy>> owners = new Dictionary<Enemy, ComponentPool<Enemy>>();
        private readonly List<SpawnRequest> requests = new List<SpawnRequest>();
        private readonly List<Enemy> removal = new List<Enemy>();
        private readonly List<PendingReturn> pending = new List<PendingReturn>();
        private struct PendingReturn { public Enemy Enemy; public int Frame; }
        private bool playing, clearing;
        private int generation;
        public int Wave => schedule?.Wave ?? 0;
        public bool IsBossWave => schedule != null && schedule.IsBossWave;
        private void Awake()
        {
            try
            {
                field = playfield.Value;
                if (field == null || registry == null || waveData == null) throw new ArgumentException("Playfield, registry and wave data are required.");
                contact = contactRule != null ? contactRule.Create() : new PointContactRule();
                schedule = new WaveSchedule(waveData.ToRules(), seed == 0 ? new System.Random() : new System.Random(seed));
                schedule.WaveStarted += EventManager.RaiseWaveStarted;
            }
            catch (Exception e) { Debug.LogError("[Enemies] " + e.Message, this); enabled = false; }
        }
        private void OnEnable()
        {
            if (schedule == null) return;
            EventManager.RoundStarted += StartRound; EventManager.StateChanged += StateChanged;
        }
        private void OnDisable()
        {
            EventManager.RoundStarted -= StartRound; EventManager.StateChanged -= StateChanged;
            playing = false; if (registry != null) registry.Running = false;
            DespawnAll();
        }
        private void StartRound()
        {
            DespawnAll();
            foreach (var entry in waveData.Normals) GetPool(entry.Enemy);
            foreach (var boss in waveData.Bosses) GetPool(boss);
            schedule.Reset(); schedule.Start();
        }
        private void StateChanged(GameState from, GameState to)
        {
            playing = to == GameState.Playing; registry.Running = playing;
            if (to == GameState.Menu) { schedule.Reset(); DespawnAll(); }
        }
        private void Update()
        {
            if (!playing || !schedule.IsRunning) return;
            int version = generation;
            requests.Clear(); schedule.Tick(Time.deltaTime, requests);
            foreach (var request in requests)
            {
                if (!playing || generation != version) break;
                var bounds = field.BattlefieldWorld;
                var data = request.IsBoss ? waveData.Bosses[request.TypeIndex] : waveData.Normals[request.TypeIndex].Enemy;
                Spawn(data, new Vector3(bounds.xMin + bounds.width * request.X01, bounds.yMax, 0), request.HpScale, request.SpeedScale);
            }
        }
        private ComponentPool<Enemy> GetPool(EnemyData data)
        {
            if (!pools.TryGetValue(data, out var pool))
            { data.Validate(); pool = new ComponentPool<Enemy>(data.Prefab, poolRoot != null ? poolRoot : transform, data.Prewarm); pools.Add(data, pool); }
            return pool;
        }
        public Enemy Spawn(EnemyData data, Vector3 position, float hpScale = 1, float speedScale = 1)
        {
            if (clearing) return null;
            if (field == null || data == null || !WaveRules.Positive(hpScale) || !WaveRules.Positive(speedScale)) throw new ArgumentException("Invalid spawn.");
            var pool = GetPool(data); var enemy = pool.Get(position, Quaternion.identity);
            owners.Add(enemy, pool); enemy.Ended += QueueReturn;
            enemy.Init(data, field, position, hpScale, speedScale);
            enemy.SetContactRule(contact); registry.Register(enemy);
            return enemy;
        }
        private void QueueReturn(Enemy enemy)
        { enemy.Ended -= QueueReturn; pending.Add(new PendingReturn { Enemy = enemy, Frame = Time.frameCount }); }
        private void LateUpdate()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].Frame >= Time.frameCount) continue;
                var enemy = pending[i].Enemy;
                if (owners.TryGetValue(enemy, out var pool)) { owners.Remove(enemy); pool.Release(enemy); }
                pending.RemoveAt(i);
            }
        }
        public void DespawnAll()
        {
            if (clearing) return;
            generation++; clearing = true;
            removal.Clear(); removal.AddRange(owners.Keys);
            foreach (var enemy in removal) if (enemy != null) enemy.Despawn();
            removal.Clear(); clearing = false;
            // Pending instances remain quarantined until a later frame, including round restarts.
        }
        private void OnDestroy()
        {
            foreach (var pair in owners) if (pair.Key != null) pair.Key.Ended -= QueueReturn;
            foreach (var pool in pools.Values) pool.Dispose();
            owners.Clear(); pending.Clear(); pools.Clear();
        }
    }
}
