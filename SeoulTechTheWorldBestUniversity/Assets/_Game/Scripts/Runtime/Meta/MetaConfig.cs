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
        [SerializeField] private int[] costs = Array.Empty<int>();
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;
        public UpgradeId Id => id;
        public int MaxLevel => maxLevel;
        public IReadOnlyList<int> Costs => costs == null ? null : Array.AsReadOnly(costs);
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        internal UpgradeRule ToRule() => new UpgradeRule(id, maxLevel, costs);
    }

    [CreateAssetMenu(menuName = "Game/Meta/MetaConfig")]
    public sealed class MetaConfig : ScriptableObject
    {
        [SerializeField] private UpgradeDefinition[] upgrades = Array.Empty<UpgradeDefinition>();
        public IReadOnlyList<UpgradeDefinition> Upgrades => upgrades == null ? null : Array.AsReadOnly(upgrades);
        public MetaRules ToRules()
        {
            if (upgrades == null) throw new ArgumentException("MetaConfig의 업그레이드 목록이 필요합니다.");
            var rules = new List<UpgradeRule>();
            foreach (var definition in upgrades)
            {
                if (definition == null) throw new ArgumentException("MetaConfig의 업그레이드 항목이 비어 있습니다.");
                rules.Add(definition.ToRule());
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
