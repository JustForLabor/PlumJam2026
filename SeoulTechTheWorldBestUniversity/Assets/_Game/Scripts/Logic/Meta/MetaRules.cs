using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Meta
{
    public sealed class UpgradeRule
    {
        private readonly int[] costs;
        public UpgradeId Id { get; }
        public int MaxLevel { get; }

        public UpgradeRule(UpgradeId id, int maxLevel, int[] costs)
        {
            if (!Enum.IsDefined(typeof(UpgradeId), id)) throw new ArgumentException("알 수 없는 업그레이드입니다.", nameof(id));
            if (maxLevel < 0 || costs == null || costs.Length != maxLevel)
                throw new ArgumentException("최대 레벨은 0 이상이고 비용 배열 길이와 같아야 합니다.");
            foreach (int cost in costs)
                if (cost < 0) throw new ArgumentException("업그레이드 비용은 0 이상이어야 합니다.", nameof(costs));
            Id = id;
            MaxLevel = maxLevel;
            this.costs = (int[])costs.Clone();
        }

        public int CostFor(int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= MaxLevel)
                throw new ArgumentException("현재 레벨은 0 이상, 최대 레벨 미만이어야 합니다.", nameof(currentLevel));
            return costs[currentLevel];
        }
    }

    public sealed class MetaRules
    {
        private readonly Dictionary<UpgradeId, UpgradeRule> byId = new Dictionary<UpgradeId, UpgradeRule>();
        public IReadOnlyList<UpgradeRule> Rules { get; }

        public MetaRules(IReadOnlyList<UpgradeRule> rules)
        {
            if (rules == null) throw new ArgumentException("업그레이드 규칙 목록이 필요합니다.", nameof(rules));
            var copy = new List<UpgradeRule>();
            foreach (var rule in rules)
            {
                if (rule == null || byId.ContainsKey(rule.Id))
                    throw new ArgumentException("규칙은 null이거나 같은 업그레이드가 중복될 수 없습니다.", nameof(rules));
                byId.Add(rule.Id, rule);
                copy.Add(rule);
            }
            Rules = copy.AsReadOnly();
        }

        public bool TryGetRule(UpgradeId id, out UpgradeRule rule) => byId.TryGetValue(id, out rule);
        public int GetMaxLevel(UpgradeId id) => TryGetRule(id, out var rule) ? rule.MaxLevel : 0;
    }
}
