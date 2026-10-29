using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Meta
{
    [Serializable]
    public sealed class UpgradeDefinition
    {
        [Tooltip("어떤 강화인지(코드가 이 id로 레벨을 읽음). 목록 안에서 겹치면 안 됨")]
        [SerializeField] private UpgradeId id;
        [Tooltip("비용 목록에 적힌 레벨 수(예 5). costs 길이와 같아야 함. 0 = 팔지 않음(상점에 줄이 안 생김). 시작(Awake) 때 읽음")]
        [SerializeField, Min(0)] private int maxLevel;
        [Tooltip("켜면 레벨 상한 없음. 비용 목록을 다 쓴 뒤 비용 = 마지막 비용 × MetaConfig.overflowCostGrowth^(초과 레벨), int 상한에서 멈춤. 팔지 않는 행(최대 0)은 끈다")]
        [SerializeField] private bool unlimited;
        [Tooltip("레벨별 구매 비용(재화, 각 0 이상). costs[0] = 0→1레벨, costs[1] = 1→2레벨 … 예 {15, 30, 50}. 시작(Awake) 때 복사해 씀")]
        [SerializeField] private int[] costs = Array.Empty<int>();
        [Tooltip("상점 줄에 보이는 이름(예 \"기본 데미지\"). 비우면 id 이름. 상점 화면을 만들 때(Awake) 읽음")]
        [SerializeField] private string displayName;
        [Tooltip("설명 문구. 현재 상점 UI는 표시하지 않음(기획 메모용)")]
        [SerializeField, TextArea] private string description;
        [Tooltip("아이콘. 현재 상점 UI는 표시하지 않음")]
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
        [Header("상점 강화 목록")]
        [Tooltip("상점에 파는 강화(한 id당 한 줄). 순서 = 상점 줄 순서. MetaService·상점 화면 시작(Awake) 때 읽음 — 플레이 중 변경은 다음 실행부터")]
        [SerializeField] private UpgradeDefinition[] upgrades = Array.Empty<UpgradeDefinition>();
        [Tooltip("무제한 행의 목록 뒤 비용 증가율(배, 1 이상, 예 1.5). 비용 = 마지막 비용 × 이 값^(초과 레벨). 시작(Awake) 때 읽음")]
        [SerializeField, Min(1f)] private float overflowCostGrowth = UpgradeRule.DefaultOverflowCostGrowth;
        public float OverflowCostGrowth => overflowCostGrowth;
        [Header("세이브포인트")]
        [Tooltip("세이브포인트 간격(웨이브, 1 이상, 예 10). 이 간격의 웨이브(10·20…)를 넘겨 다음 웨이브가 시작되면 다음 판부터 그 웨이브(11·21…)에서 시작할 수 있다. 보스 주기(WaveData.BossEvery)와 맞춘다. 시작(Awake) 때 읽음")]
        [SerializeField, Min(1)] private int checkpointEvery = MetaRules.DefaultCheckpointEvery;
        public int CheckpointEvery => checkpointEvery;
        [Tooltip("세이브포인트에서 시작할 때 처음 블록 레벨 = 1 + 이 값 × 지나온 세이브포인트 수(예 2: W11 → 레벨 3, W21 → 5). 0이면 항상 보통 시작. 라운드 시작 때 읽음")]
        [SerializeField, Min(0)] private int startBlockLevelsPerCheckpoint = 2;
        public int StartBlockLevelsPerCheckpoint => startBlockLevelsPerCheckpoint;
        [Tooltip("세이브포인트에서 시작한 판 동안 새 블록 레벨에 더할 값 = 이 값 × 지나온 세이브포인트 수(예 1: W11 → 새 블록 레벨 1·2가 2·3, W21 → 3·4). 0이면 보통. 라운드 시작 때 읽음")]
        [SerializeField, Min(0)] private int spawnLevelsPerCheckpoint = 1;
        public int SpawnLevelsPerCheckpoint => spawnLevelsPerCheckpoint;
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
            return new MetaRules(rules, checkpointEvery);
        }
        private void OnValidate()
        {
            try { ToRules(); }
            catch (ArgumentException error) { Debug.LogWarning("[Meta] MetaConfig를 확인하세요. " + error.Message, this); }
        }
    }
}
