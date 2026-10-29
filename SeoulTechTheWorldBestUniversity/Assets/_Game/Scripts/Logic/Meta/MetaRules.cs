using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Meta
{
    /// <summary>
    /// 업그레이드 1종의 비용 규칙. maxLevel = 비용 목록 길이(목록에 적힌 레벨 수).
    /// unlimited(10/4 사용자 지시)면 레벨 상한이 없다(MaxLevel = int.MaxValue): 목록을 다 쓴 뒤의 비용은
    /// 마지막 비용 × overflowCostGrowth^(초과 레벨)을 반올림하고 int.MaxValue에서 멈춘다. 무제한 행은 비용이 1개 이상 있어야 한다.
    /// </summary>
    public sealed class UpgradeRule
    {
        public const float DefaultOverflowCostGrowth = 1.5f;
        private readonly int[] costs;
        private readonly float overflowCostGrowth;
        public UpgradeId Id { get; }
        public int MaxLevel { get; }
        public bool Unlimited { get; }
        public int ListedLevels => costs.Length;

        public UpgradeRule(UpgradeId id, int maxLevel, int[] costs, bool unlimited = false, float overflowCostGrowth = DefaultOverflowCostGrowth)
        {
            if (!Enum.IsDefined(typeof(UpgradeId), id)) throw new ArgumentException("알 수 없는 업그레이드입니다.", nameof(id));
            if (maxLevel < 0 || costs == null || costs.Length != maxLevel)
                throw new ArgumentException("최대 레벨은 0 이상이고 비용 배열 길이와 같아야 합니다.");
            foreach (int cost in costs)
                if (cost < 0) throw new ArgumentException("업그레이드 비용은 0 이상이어야 합니다.", nameof(costs));
            if (unlimited && costs.Length == 0)
                throw new ArgumentException("무제한 업그레이드는 비용이 1개 이상 있어야 합니다(목록 뒤 비용 = 마지막 비용 × 증가율).", nameof(costs));
            if (!(overflowCostGrowth >= 1f) || float.IsInfinity(overflowCostGrowth))
                throw new ArgumentException("목록 뒤 비용 증가율은 1 이상의 유한한 값이어야 합니다.", nameof(overflowCostGrowth));
            Id = id;
            Unlimited = unlimited;
            MaxLevel = unlimited ? int.MaxValue : maxLevel;
            this.costs = (int[])costs.Clone();
            this.overflowCostGrowth = overflowCostGrowth;
        }

        public int CostFor(int currentLevel)
        {
            if (currentLevel < 0 || currentLevel >= MaxLevel)
                throw new ArgumentException("현재 레벨은 0 이상, 최대 레벨 미만이어야 합니다.", nameof(currentLevel));
            if (currentLevel < costs.Length) return costs[currentLevel];
            // 목록 뒤(무제한만): 마지막 비용 × 증가율^(초과 레벨). double이 무한대가 되어도 int.MaxValue에서 멈춘다.
            double cost = costs[costs.Length - 1] * Math.Pow(overflowCostGrowth, currentLevel - costs.Length + 1);
            return cost >= int.MaxValue ? int.MaxValue : (int)Math.Round(cost, MidpointRounding.AwayFromZero);
        }
    }

    public sealed class MetaRules
    {
        public const int DefaultCheckpointEvery = 10;
        private readonly Dictionary<UpgradeId, UpgradeRule> byId = new Dictionary<UpgradeId, UpgradeRule>();
        public IReadOnlyList<UpgradeRule> Rules { get; }

        /// <summary>세이브포인트 간격(웨이브, 1 이상). StartWaveRules 참고(10/29).</summary>
        public int CheckpointEvery { get; }

        /// <exception cref="ArgumentException">rules가 null·중복이거나 checkpointEvery &lt; 1</exception>
        public MetaRules(IReadOnlyList<UpgradeRule> rules, int checkpointEvery = DefaultCheckpointEvery)
        {
            if (rules == null) throw new ArgumentException("업그레이드 규칙 목록이 필요합니다.", nameof(rules));
            if (checkpointEvery < 1) throw new ArgumentException("세이브포인트 간격은 1 이상이어야 합니다.", nameof(checkpointEvery));
            CheckpointEvery = checkpointEvery;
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
