using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    [Serializable]
    public sealed class UpgradeDefinition
    {
        [SerializeField] private UpgradeId id;
        [SerializeField, Min(0)] private int maxLevel;
        [Tooltip("켜면 레벨 상한 없음. 비용 목록을 다 쓴 뒤 비용 = 마지막 비용 × MetaConfig.overflowCostGrowth^(초과 레벨), int 상한에서 멈춤. 팔지 않는 행(최대 0)은 끈다")]
        [SerializeField] private bool unlimited;
        [SerializeField] private int[] costs = Array.Empty<int>();
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;
        public UpgradeId Id => id;
        public int MaxLevel => maxLevel;
        public bool Unlimited => unlimited;
        public IReadOnlyList<int> Costs => costs == null ? null : Array.AsReadOnly(costs);
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        internal UpgradeRule ToRule(float overflowCostGrowth) => new UpgradeRule(id, maxLevel, costs, unlimited, overflowCostGrowth);
    }

    [CreateAssetMenu(menuName = "Game/Meta/MetaConfig")]
    public sealed class MetaConfig : ScriptableObject
    {
        [SerializeField] private UpgradeDefinition[] upgrades = Array.Empty<UpgradeDefinition>();
        [Tooltip("무제한 행의 목록 뒤 비용 증가율(1 이상). 비용 = 마지막 비용 × 이 값^(초과 레벨)")]
        [SerializeField, Min(1f)] private float overflowCostGrowth = UpgradeRule.DefaultOverflowCostGrowth;
        public float OverflowCostGrowth => overflowCostGrowth;
        public IReadOnlyList<UpgradeDefinition> Upgrades => upgrades == null ? null : Array.AsReadOnly(upgrades);
        public MetaRules ToRules()
        {
            if (upgrades == null) throw new ArgumentException("MetaConfig의 업그레이드 목록이 필요합니다.");
            var rules = new List<UpgradeRule>();
            foreach (var definition in upgrades)
            {
                if (definition == null) throw new ArgumentException("MetaConfig의 업그레이드 항목이 비어 있습니다.");
                rules.Add(definition.ToRule(overflowCostGrowth));
            }
            return new MetaRules(rules);
        }
        private void OnValidate()
        {
            try { ToRules(); }
            catch (ArgumentException error) { Debug.LogWarning("[Meta] MetaConfig를 확인하세요. " + error.Message, this); }
        }
    }
}
