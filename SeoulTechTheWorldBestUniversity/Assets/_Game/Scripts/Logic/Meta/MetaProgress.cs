using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Meta
{
    public enum PurchaseFailure { None = 0, UnknownUpgrade = 1, MaxLevel = 2, NotEnoughCurrency = 3 }

    public sealed class MetaProgress : IUpgradeQuery
    {
        private readonly MetaRules rules;
        private readonly Dictionary<UpgradeId, int> levels = new Dictionary<UpgradeId, int>();
        public int Currency { get; private set; }
        public bool TutorialSeen { get; private set; }
        /// <summary>해금한 가장 높은 시작 웨이브(세이브포인트, 1 = 없음). 10/29.</summary>
        public int UnlockedStartWave { get; private set; } = 1;
        /// <summary>메뉴에서 고른 시작 웨이브(해금한 세이브포인트 중 하나).</summary>
        public int SelectedStartWave { get; private set; } = 1;
        public bool IsDirty { get; private set; }
        public event Action<int> CurrencyChanged;
        public event Action UpgradesChanged;

        public MetaProgress(MetaRules rules, SaveData save = null)
        {
            this.rules = rules ?? throw new ArgumentException("메타 규칙이 필요합니다.", nameof(rules));
            if (save == null) return;
            var copy = Copy(save);
            if (!SaveDataRules.IsSupportedVersion(copy.Version))
                throw new ArgumentException("지원하지 않는 저장 버전입니다.", nameof(save));
            IsDirty = SaveDataRules.Sanitize(copy, rules) > 0;
            Currency = copy.Currency;
            TutorialSeen = copy.TutorialSeen;
            UnlockedStartWave = copy.UnlockedStartWave;
            SelectedStartWave = copy.SelectedStartWave;
            foreach (var entry in copy.Upgrades) levels.Add((UpgradeId)Enum.Parse(typeof(UpgradeId), entry.Id), entry.Level);
        }

        private static SaveData Copy(SaveData source)
        {
            var result = new SaveData { Version = source.Version, Currency = source.Currency, TutorialSeen = source.TutorialSeen,
                UnlockedStartWave = source.UnlockedStartWave, SelectedStartWave = source.SelectedStartWave,
                Upgrades = source.Upgrades == null ? null : new List<UpgradeEntry>() };
            if (source.Upgrades != null)
                foreach (var entry in source.Upgrades)
                    result.Upgrades.Add(entry == null ? null : new UpgradeEntry { Id = entry.Id, Level = entry.Level });
            return result;
        }

        public int GetLevel(UpgradeId id) => rules.TryGetRule(id, out _) && levels.TryGetValue(id, out int level) ? level : 0;
        public int GetMaxLevel(UpgradeId id) => rules.GetMaxLevel(id);
        public bool IsMaxLevel(UpgradeId id) => GetLevel(id) >= GetMaxLevel(id);
        public bool TryGetNextCost(UpgradeId id, out int cost)
        {
            cost = 0;
            if (!rules.TryGetRule(id, out var rule) || IsMaxLevel(id)) return false;
            cost = rule.CostFor(GetLevel(id));
            return true;
        }

        public bool TryPurchase(UpgradeId id, out PurchaseFailure failure)
        {
            if (!rules.TryGetRule(id, out _)) { failure = PurchaseFailure.UnknownUpgrade; return false; }
            if (!TryGetNextCost(id, out int cost)) { failure = PurchaseFailure.MaxLevel; return false; }
            if (Currency < cost) { failure = PurchaseFailure.NotEnoughCurrency; return false; }
            Currency -= cost;
            levels[id] = GetLevel(id) + 1;
            IsDirty = true;
            failure = PurchaseFailure.None;
            CurrencyChanged?.Invoke(Currency);
            UpgradesChanged?.Invoke();
            return true;
        }

        public void AddCurrency(int amount)
        {
            if (amount < 0) throw new ArgumentException("적립할 재화는 0 이상이어야 합니다.", nameof(amount));
            if (amount == 0) return;
            Currency = (int)Math.Min(int.MaxValue, (long)Currency + amount);
            IsDirty = true;
            CurrencyChanged?.Invoke(Currency);
        }

        public void MarkTutorialSeen()
        {
            if (TutorialSeen) return;
            TutorialSeen = true;
            IsDirty = true;
        }

        /// <summary>웨이브 startedWave가 시작됐다. 세이브포인트(StartWaveRules.CheckpointAt)이고 지금보다 높으면 해금한다.</summary>
        /// <returns>새로 해금했으면 true</returns>
        /// <exception cref="ArgumentOutOfRangeException">startedWave &lt; 1</exception>
        public bool OnWaveStarted(int startedWave)
        {
            int checkpoint = StartWaveRules.CheckpointAt(startedWave, rules.CheckpointEvery);
            if (checkpoint <= UnlockedStartWave) return false;
            UnlockedStartWave = checkpoint;
            IsDirty = true;
            return true;
        }

        /// <summary>메뉴에서 시작 웨이브를 고른다. 해금한 세이브포인트(1, 11, 21, …)만 받는다.</summary>
        /// <exception cref="ArgumentOutOfRangeException">wave가 해금한 세이브포인트가 아님</exception>
        public void SelectStartWave(int wave)
        {
            if (!StartWaveRules.IsOption(wave, UnlockedStartWave, rules.CheckpointEvery))
                throw new ArgumentOutOfRangeException(nameof(wave), wave, $"시작 웨이브는 해금한 세이브포인트(1~{UnlockedStartWave}, {rules.CheckpointEvery}웨이브 간격)여야 합니다.");
            if (wave == SelectedStartWave) return;
            SelectedStartWave = wave;
            IsDirty = true;
        }

        public SaveData ToSaveData()
        {
            var result = new SaveData { Currency = Currency, TutorialSeen = TutorialSeen, UnlockedStartWave = UnlockedStartWave, SelectedStartWave = SelectedStartWave };
            foreach (var rule in rules.Rules) result.Upgrades.Add(new UpgradeEntry { Id = rule.Id.ToString(), Level = GetLevel(rule.Id) });
            return result;
        }

        public void MarkSaved() => IsDirty = false;
        public void ResetAll()
        {
            Currency = 0;
            levels.Clear();
            TutorialSeen = false;
            UnlockedStartWave = 1;
            SelectedStartWave = 1;
            IsDirty = true;
            CurrencyChanged?.Invoke(Currency);
            UpgradesChanged?.Invoke();
        }
    }
}
