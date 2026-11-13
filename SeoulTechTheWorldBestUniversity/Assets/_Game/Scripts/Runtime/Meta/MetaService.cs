using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    /// <summary>
    /// 적 처치로만 재화를 적립한다. 구매·안내 확인·시작 웨이브 선택은 즉시, 라운드 종료·메뉴·앱 중단은 저장 시점이다.
    /// 세이브포인트(10/29): WaveStarted로 세이브포인트 웨이브(11·21…)가 시작되면 해금하고, 메뉴에서 고른 시작 웨이브를 IStartWaveSource로 알려 준다.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    public sealed class MetaService : MonoBehaviour, IUpgradeQuery, IStartWaveSource, Game.UI.ITutorialGate
    {
        [SerializeField] private MetaConfig config;
        private MetaRules rules;
        private MetaProgress progress;
        private bool missingConfig;
        private int roundCurrency;
        private static readonly IReadOnlyList<UpgradeRule> emptyRules = Array.AsReadOnly(Array.Empty<UpgradeRule>());

        private bool EnsureInitialized()
        {
            if (progress != null) return true;
            if (missingConfig) return false;
            if (config == null)
            {
                missingConfig = true;
                Debug.LogError("[Meta] MetaConfig 연결이 없습니다. MetaService 인스펙터를 확인하세요.", this);
                enabled = false;
                return false;
            }
            // 잘못된 설정 값은 호출 오류다. 연결 누락과 달리 예외를 숨기지 않는다.
            rules = config.ToRules();
            SaveSystem.TryLoad(out var data);
            progress = new MetaProgress(rules, data);
            if (progress.IsDirty) Debug.LogWarning("[Meta] 저장 데이터의 불량 값을 복구했습니다. 다음 저장 시 반영합니다.", this);
            progress.CurrencyChanged += ForwardCurrency;
            progress.UpgradesChanged += ForwardUpgrades;
            return true;
        }

        public int Currency => EnsureInitialized() ? progress.Currency : 0;
        public int GetLevel(UpgradeId id) => EnsureInitialized() ? progress.GetLevel(id) : 0;
        public int GetMaxLevel(UpgradeId id) => EnsureInitialized() ? progress.GetMaxLevel(id) : 0;
        public bool IsMaxLevel(UpgradeId id) => !EnsureInitialized() || progress.IsMaxLevel(id);
        public bool ShouldShow => EnsureInitialized() && !progress.TutorialSeen;
        public IReadOnlyList<UpgradeRule> Rules => EnsureInitialized() ? rules.Rules : emptyRules;
        public bool TryGetNextCost(UpgradeId id, out int cost)
        {
            cost = 0;
            return EnsureInitialized() && progress.TryGetNextCost(id, out cost);
        }
        public bool CanPurchase(UpgradeId id) => TryGetNextCost(id, out int cost) && Currency >= cost;
        /// <summary>해금한 가장 높은 시작 웨이브(1 = 세이브포인트 없음).</summary>
        public int UnlockedStartWave => EnsureInitialized() ? progress.UnlockedStartWave : 1;
        public int SelectedStartWave => EnsureInitialized() ? progress.SelectedStartWave : 1;
        public int CheckpointEvery => EnsureInitialized() ? rules.CheckpointEvery : MetaRules.DefaultCheckpointEvery;
        /// <summary>고른 시작 웨이브에서 처음 놓이는 블록 레벨(StartWaveRules.StartBlockLevel). 1 = 보통 시작.</summary>
        public int StartBlockLevel => EnsureInitialized()
            ? StartWaveRules.StartBlockLevel(progress.SelectedStartWave, rules.CheckpointEvery, config.StartBlockLevelsPerCheckpoint)
            : 1;
        /// <summary>고른 시작 웨이브에서 그 판 동안 새 블록 레벨에 더할 값(StartWaveRules.SpawnLevelBonus). 0 = 보통.</summary>
        public int SpawnLevelBonus => EnsureInitialized()
            ? StartWaveRules.SpawnLevelBonus(progress.SelectedStartWave, rules.CheckpointEvery, config.SpawnLevelsPerCheckpoint)
            : 0;
        /// <summary>시작 웨이브를 고르고 바로 저장한다(메뉴 선택기).</summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 해금한 세이브포인트가 아님</exception>
        public void SelectStartWave(int wave)
        {
            if (!EnsureInitialized() || wave == progress.SelectedStartWave) return;
            progress.SelectStartWave(wave);
            SaveNow();
        }
        public bool TryPurchase(UpgradeId id, out PurchaseFailure failure)
        {
            failure = PurchaseFailure.UnknownUpgrade;
            if (!EnsureInitialized() || !progress.TryPurchase(id, out failure)) return false;
            SaveNow();
            return true;
        }
        public void MarkSeen()
        {
            if (!EnsureInitialized() || progress.TutorialSeen) return;
            progress.MarkTutorialSeen();
            SaveNow();
        }
        public bool SaveNow()
        {
            if (!EnsureInitialized() || !SaveSystem.TrySave(progress.ToSaveData())) return false;
            progress.MarkSaved();
            return true;
        }

        private void Awake() => EnsureInitialized();
        private void OnEnable()
        {
            if (!EnsureInitialized()) return;
            EventManager.EnemyKilled += OnEnemyKilled;
            EventManager.RoundStarted += OnRoundStarted;
            EventManager.RoundEnded += OnRoundEnded;
            EventManager.StateChanged += OnStateChanged;
            EventManager.WaveStarted += OnWaveStarted;
        }
        private void OnDisable()
        {
            EventManager.EnemyKilled -= OnEnemyKilled;
            EventManager.RoundStarted -= OnRoundStarted;
            EventManager.RoundEnded -= OnRoundEnded;
            EventManager.StateChanged -= OnStateChanged;
            EventManager.WaveStarted -= OnWaveStarted;
        }
        // 세이브포인트 해금은 저장 표시만 하고, 저장은 라운드 종료·메뉴·앱 중단 때 한다(재화와 같음).
        private void OnWaveStarted(int wave, bool isBoss)
        {
            if (wave < 1) { Debug.LogWarning($"[Meta] WaveStarted의 웨이브가 {wave}입니다. EnemySpawner를 확인하세요.", this); return; }
            if (progress.OnWaveStarted(wave)) EventManager.RaiseCheckpointUnlocked(wave);
        }
        private void OnDestroy()
        {
            if (progress == null) return;
            progress.CurrencyChanged -= ForwardCurrency;
            progress.UpgradesChanged -= ForwardUpgrades;
        }
        private void Start() { if (EnsureInitialized()) EventManager.RaiseCurrencyChanged(progress.Currency); }
        private void ForwardCurrency(int total) => EventManager.RaiseCurrencyChanged(total);
        private void ForwardUpgrades() => EventManager.RaiseUpgradesChanged();
        private void OnEnemyKilled(Vector3 position, int reward, bool isBoss)
        {
            if (reward < 0) { Debug.LogWarning("[Meta] 적 보상이 음수입니다. EnemyData.Reward를 확인하세요.", this); return; }
            if (reward == 0) return;
            roundCurrency = (int)Math.Min(int.MaxValue, (long)roundCurrency + reward);
            progress.AddCurrency(reward);
        }
        private void OnRoundStarted() => roundCurrency = 0;
        private void OnRoundEnded(RoundResult result)
        {
            if (roundCurrency != result.Currency)
                Debug.LogWarning("[Meta] 적 처치 적립 합계와 라운드 결과 재화가 다릅니다. 보상 이벤트를 확인하세요.", this);
            SaveNow();
        }
        private void OnStateChanged(GameState from, GameState to) { if (to == GameState.Menu) SaveDirty(); }
        private void SaveDirty() { if (progress != null && progress.IsDirty) SaveNow(); }
        private void OnApplicationPause(bool paused) { if (paused) SaveDirty(); }
        private void OnApplicationQuit() { if (progress != null) SaveNow(); }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void DebugAddCurrency(int amount) { if (EnsureInitialized()) progress.AddCurrency(amount); }
        [ContextMenu("Debug/Add Currency")]
        private void AddDebugCurrency() => DebugAddCurrency(100);
        [ContextMenu("Debug/Reset Save")]
        public void DebugResetSave()
        {
            SaveSystem.Delete();
            if (!Application.isPlaying || !EnsureInitialized()) return;
            progress.ResetAll();
            roundCurrency = 0;
        }
#endif
    }
}
