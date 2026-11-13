using System;
using System.Collections.Generic;
using Game.Common;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// WaveData의 웨이브 일정(WaveSchedule)대로 EnemyData별 풀에서 적을 스폰한다(T14·T19). RoundStarted에 1웨이브를 시작하고 Playing일 때만 scaled dt로 진행한다.
    /// 웨이브마다 EventManager.WaveStarted(wave, isBoss)를 한 번, 그 웨이브의 스폰보다 먼저 발행한다(1웨이브는 RoundStarted 처리 중에 바로).
    /// 10/5 T44: 필드가 비었는지(EnemyRegistry.Alive)를 일정에 넘겨 소탕 → WaveCleared·WaveCountdown(쉬는 시간) → WaveStarted로 진행한다.
    /// 빠른 진행은 FastSpawnToggleRequested로 바꾸고(Playing일 때만) FastSpawnChanged로 알린다(배속 적용은 GameManager의 timeScale, 11/14). 마지막 상태는 별도 PlayerPrefs 키에 기억한다(Meta 저장과 무관, 처음엔 꺼짐).
    /// </summary>
    public sealed class EnemySpawner : MonoBehaviour, IEnemySpawner
    {
        [SerializeField] private InterfaceRef<IPlayfield> playfield;
        [SerializeField] private EnemyRegistry registry;
        [SerializeField] private WaveData waveData;
        [SerializeField] private Transform poolRoot;
        [SerializeField] private int seed;
        [SerializeField] private LineContactRuleAsset contactRule;
        [SerializeField, Min(0f)] private float spawnOffsetRatio = 0.08f;
        [Tooltip("선택. 세이브포인트 시작 웨이브(MetaService). 비우면 항상 1웨이브부터. RoundStarted 때 읽음(10/29).")]
        [SerializeField] private InterfaceRef<IStartWaveSource> startWaveSource;
        private IPlayfield field;
        private ILineContactRule contact;
        private WaveSchedule schedule;
        private readonly Dictionary<EnemyData, ComponentPool<Enemy>> pools = new Dictionary<EnemyData, ComponentPool<Enemy>>();
        private readonly Dictionary<Enemy, ComponentPool<Enemy>> owners = new Dictionary<Enemy, ComponentPool<Enemy>>();
        private readonly List<WaveEvent> events = new List<WaveEvent>();
        private readonly List<Enemy> snapshot = new List<Enemy>();
        private readonly List<ReturnItem> pending = new List<ReturnItem>();
        private bool running, configured, clearing, bossClearPending;
        private int generation;
        private int startWave = 1; // 개발 빌드·에디터의 DebugStartWave. 1이면 세이브포인트 선택(startWaveSource)을 쓴다.
        private const string FastSpawnKey = "PlumJam.FastSpawn"; // 빠른 진행 마지막 상태(1 = 켜짐). Meta SaveData와 따로 둔다(10/5 T44).
        private bool fastSpawn;
        /// <summary>빠른 진행 토글 상태(10/5 T44). 새 라운드·재시작에도 유지된다.</summary>
        public bool FastSpawn => fastSpawn;
        /// <summary>현재 웨이브(라운드 밖 0)와 보스 웨이브 여부. 이번 프레임 일정을 처리한 뒤의 값이다.</summary>
        public int Wave => schedule != null ? schedule.Wave : 0;
        public bool IsBossWave => schedule != null && schedule.IsBossWave;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>개발 빌드·에디터 전용(DevWaveJump): 다음 라운드를 이 웨이브부터 시작한다. 진행 중인 라운드는 바꾸지 않는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">(set) 1 미만</exception>
        public int DebugStartWave
        {
            get => startWave;
            set
            {
                if (value < 1) throw new ArgumentOutOfRangeException(nameof(value), value, "[Enemies] 시작 웨이브는 1 이상이어야 합니다.");
                startWave = value;
            }
        }
#endif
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
            schedule = waveData.CreateSchedule(seed == 0 ? new System.Random() : new System.Random(seed)); // Validate 포함
            contact = contactRule != null ? contactRule.Create() : new PointContactRule(); configured = true;
            fastSpawn = PlayerPrefs.GetInt(FastSpawnKey, 0) == 1;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            gameObject.AddComponent<DevWaveJump>().spawner = this; // 메뉴의 시작 웨이브 버튼(개발 전용). 씬에 저장하지 않으려고 실행 중에 붙인다.
#endif
        }
        private void OnEnable()
        {
            if (!configured) return;
            EventManager.RoundStarted += StartRound; EventManager.StateChanged += StateChanged; EventManager.FastSpawnToggleRequested += OnFastSpawnToggleRequested;
            EventManager.EnemyKilled += OnEnemyKilled;
            SetRunning(GameManager.Instance != null && GameManager.Instance.State == GameState.Playing);
        }
        private void OnDisable()
        {
            EventManager.RoundStarted -= StartRound; EventManager.StateChanged -= StateChanged; EventManager.FastSpawnToggleRequested -= OnFastSpawnToggleRequested;
            EventManager.EnemyKilled -= OnEnemyKilled;
            SetRunning(false); bossClearPending = false; if (configured) { DespawnAll(); schedule.Reset(); }
        }
        // 보스 클리어(10/29 피드백): 보스 웨이브에서 보스가 처치되면 다음 Update에 남은 적을 같이 처치하고 웨이브를 끝낸다.
        // 처치 이벤트 안에서 다른 적을 바로 처치하면 이벤트가 겹쳐 순서가 꼬이므로 표시만 하고 미룬다.
        private void OnEnemyKilled(Vector3 position, int reward, bool isBoss)
        {
            if (isBoss && running && schedule.IsBossWave && !schedule.IsIntermission) bossClearPending = true;
        }
        private void ClearBossWave()
        {
            bossClearPending = false;
            // 남은 적은 처치 처리(사망 효과·보상). ReceiveHit 중 목록이 바뀌므로 사본으로 돈다.
            snapshot.Clear(); snapshot.AddRange(registry.Alive);
            foreach (var enemy in snapshot) if (enemy != null && enemy.IsAlive) enemy.ReceiveHit(Math.Max(1, enemy.Hp));
            snapshot.Clear();
            events.Clear();
            if (!schedule.BossDefeated(events)) return;
            EventManager.RaiseBossCleared(schedule.Wave);   // WaveCleared보다 먼저: 배너가 'BOSS CLEAR!'로 띄우게
            Apply(true);
        }
        private void StartRound()
        {
            bossClearPending = false;
            DespawnAll(); schedule.Reset();
            foreach (var data in waveData.Normals) PoolFor(data);
            if (schedule.Rules.BossEvery > 0) PoolFor(waveData.Boss);
            // 1웨이브는 라운드 시작과 함께: WaveStarted(1)과 0초 스폰을 RoundStarted 안에서 바로 처리한다(RoundStats·HUD 초기값).
            // 아직 StateChanged(→Playing) 전이라 running은 보지 않는다. 개발 빌드에서 시작 웨이브를 골랐으면 그 웨이브,
            // 아니면 메뉴에서 고른 세이브포인트(10/29)가 첫 웨이브다.
            events.Clear(); schedule.Start(events, FirstWave()); Apply(false);
            EventManager.RaiseFastSpawnChanged(fastSpawn); // HUD 토글 초기값(10/5 T44)
        }
        /// <exception cref="InvalidOperationException">IStartWaveSource.SelectedStartWave가 1 미만(구현 계약 위반)</exception>
        private int FirstWave()
        {
            if (startWave > 1) return startWave;
            IStartWaveSource source = startWaveSource.Value;
            if (source == null) return 1;
            int wave = source.SelectedStartWave;
            if (wave < 1)
                throw new InvalidOperationException($"[Enemies] IStartWaveSource.SelectedStartWave가 {wave}입니다. 1 이상이어야 합니다. EnemySpawner의 startWaveSource에 연결한 구현(MetaService)을 확인하세요.");
            return wave;
        }
        // 빠른 진행 토글(10/5 T44). Playing이 아니면 무시(UI 이벤트 규칙). 바뀌면 바로 저장하고 알린다.
        private void OnFastSpawnToggleRequested(bool on)
        {
            if (!running || on == fastSpawn) return;
            fastSpawn = on;
            PlayerPrefs.SetInt(FastSpawnKey, on ? 1 : 0); PlayerPrefs.Save();
            EventManager.RaiseFastSpawnChanged(on);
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
            if (bossClearPending) ClearBossWave();
            // 필드가 비었는지는 이번 프레임 일정을 처리하기 전 값(처치·방어선 도달로 빠진 적 반영). 쉬는 시간·소탕 판정은 WaveSchedule이 한다.
            // 빠른 진행은 GameManager가 timeScale(전체 배속)로 처리한다(11/14). 스폰 시계를 따로 빠르게 하면 겹쳐서 false.
            events.Clear(); schedule.Tick(Time.deltaTime, registry.Alive.Count == 0, false, events); Apply(true);
        }
        // 일정 항목을 순서대로 처리한다(WaveStarted 발행 → 그 웨이브의 스폰). 처리 중 라운드 정리(DespawnAll)가 끼어들거나,
        // Update에서 온 경우 정지(running = false)되면 남은 항목은 버린다(T14와 같음).
        private void Apply(bool requireRunning)
        {
            int version = generation;
            for (int i = 0; i < events.Count; i++)
            {
                if (version != generation || (requireRunning && !running)) break;
                var item = events[i];
                if (item.Kind == WaveEventKind.WaveStarted) { EventManager.RaiseWaveStarted(item.Wave, item.IsBoss); continue; }
                if (item.Kind == WaveEventKind.WaveCleared) { EventManager.RaiseWaveCleared(item.Wave, item.IsBoss, schedule.IntermissionSeconds); continue; }
                if (item.Kind == WaveEventKind.Countdown) { EventManager.RaiseWaveCountdown(item.Wave, item.IsBoss, item.SecondsLeft); continue; }
                var data = item.IsBoss ? waveData.Boss : waveData.Normals[item.TypeIndex];
                Rect bounds = field.BattlefieldWorld;
                // X01 already includes the margin. Apply it once, as the public SpawnRequest contract requires.
                // 목표 HP(절대값)는 hpScale로 넘긴다. Enemy.Init이 round(data.Hp × hpScale)로 정확히 되돌린다(WaveRules.HpScale 참고).
                // 낙하 속도는 그 웨이브의 배율을 speedScale로 넘긴다(일반 적·보스 공통, 10/4).
                Spawn(data, new Vector3(bounds.xMin + bounds.width * item.X01, bounds.yMax + bounds.height * spawnOffsetRatio, 0f),
                    WaveRules.HpScale(data.Hp, item.Hp), schedule.Rules.SpeedScaleAt(item.Wave));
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
