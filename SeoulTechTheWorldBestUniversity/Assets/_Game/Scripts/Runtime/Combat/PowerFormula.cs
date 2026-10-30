using System;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// IPowerFormula 구현. 위력 = 기본 데미지 × 배율표(DamageCalculator)에 기본 데미지 강화 보너스(단계당 +N%, UpgradeDamage)를 더한 값.
    /// 블록 숫자(B)·HUD(C)·미사일이 같은 값을 쓴다.
    /// 강화 레벨은 RoundStarted 때 읽어 갱신하고, 위력이 바뀌었을 때만 Changed를 발행한다.
    /// 다른 컴포넌트의 Awake에서 먼저 불려도 되도록 처음 쓸 때 초기화한다.
    /// 잘못된 값은 숨기지 않고 예외로 막는다: level &lt; 1 → ArgumentOutOfRangeException,
    /// config가 비어 있거나 IUpgradeQuery.GetLevel이 음수 → InvalidOperationException.
    /// </summary>
    public sealed class PowerFormula : MonoBehaviour, IPowerFormula
    {
        [SerializeField] private CombatConfig config;

        [Tooltip("선택. MetaService(C)를 연결. 비우면 강화 레벨 0으로 계산한다.")]
        [SerializeField] private InterfaceRef<IUpgradeQuery> upgrades;

        private DamageCalculator calculator;
        private IUpgradeQuery upgradeQuery;
        private int baseDamage;
        private int upgradeLevel;
        private int bonusPercent;
        private int maxExactLevel;
        private bool warnedSaturation;

        /// <summary>기본 데미지가 바뀐 때만 발행(RoundStarted 시점).</summary>
        public event Action Changed;

        /// <summary>= config.BaseDamage + 강화 레벨 × config.BaseDamagePerUpgradeLevel(1 이상, int를 넘으면 int.MaxValue).</summary>
        /// <exception cref="InvalidOperationException">config가 비어 있거나 IUpgradeQuery.GetLevel(BaseDamage)가 음수</exception>
        public int BaseDamage
        {
            get
            {
                EnsureInitialized();
                return baseDamage;
            }
        }

        /// <summary>
        /// floor(기본 데미지 × 배율표[level − 1] × (100 + 강화 레벨 × config.DamageBonusPercentPerUpgradeLevel) / 100).
        /// level ≥ 1이면 상한 없이 유효하고 1 이상을 돌려준다(int를 넘으면 int.MaxValue).
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">level이 1 미만(0 = 빈 칸이라 위력이 없다)</exception>
        /// <exception cref="InvalidOperationException">config가 비어 있거나 IUpgradeQuery.GetLevel(BaseDamage)가 음수</exception>
        public int PowerOf(int level)
        {
            if (level < 1)
                throw new ArgumentOutOfRangeException(nameof(level), level,
                    "[Combat] PowerOf의 level은 1 이상이어야 합니다(0 = 빈 칸이라 위력이 없음). 빈 칸의 레벨을 넘기지 않았는지 호출하는 쪽을 확인하세요.");
            EnsureInitialized();
            if (level > maxExactLevel && !warnedSaturation)
            {
                warnedSaturation = true;
                Debug.LogWarning($"[Combat] 레벨 {level}부터 위력이 int 범위를 넘어 {int.MaxValue}로 고정됩니다.", this);
            }
            return UpgradeDamage.Apply(calculator.Calculate(baseDamage, level), upgradeLevel, bonusPercent);
        }

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogError("[Combat] PowerFormula: config가 비어 있습니다.", this);
                enabled = false;
                return;
            }
            EnsureInitialized();
        }

        private void OnEnable() => EventManager.RoundStarted += OnRoundStarted;

        private void OnDisable() => EventManager.RoundStarted -= OnRoundStarted;

        private void OnRoundStarted()
        {
            EnsureInitialized();
            int nextLevel = ReadUpgradeLevel();
            int nextBase = config.BaseDamageAt(nextLevel);
            int nextPercent = config.DamageBonusPercentPerUpgradeLevel;
            if (nextBase == baseDamage && nextLevel == upgradeLevel && nextPercent == bonusPercent) return;
            Set(nextBase, nextLevel, nextPercent);
            EventManager.Invoke(Changed);
        }

        // 처음 쓸 때 초기화. 강화 레벨을 읽다 예외가 나면 초기화되지 않은 채로 남아 다음 호출에서 다시 검사한다.
        private void EnsureInitialized()
        {
            if (calculator != null) return;
            if (config == null)
                throw new InvalidOperationException(
                    "[Combat] PowerFormula: config가 비어 있어 위력을 계산할 수 없습니다. 인스펙터에서 CombatConfig(Data/Combat/CombatConfig.asset)를 연결하세요.");
            upgradeQuery = upgrades.Value;
            DamageCalculator created = config.CreateCalculator();
            int level = ReadUpgradeLevel();
            calculator = created;
            Set(config.BaseDamageAt(level), level, config.DamageBonusPercentPerUpgradeLevel);
        }

        // config.BaseDamage ≥ 1·BaseDamagePerUpgradeLevel ≥ 0·퍼센트 ≥ 0은 CombatConfig.OnValidate가 보장하므로 기본 데미지는 1 이상이다.
        private void Set(int value, int level, int percent)
        {
            baseDamage = value;
            upgradeLevel = level;
            bonusPercent = percent;
            maxExactLevel = calculator.MaxExactLevel(value);
            warnedSaturation = false;
        }

        private int ReadUpgradeLevel()
        {
            int level = upgradeQuery != null ? upgradeQuery.GetLevel(UpgradeId.BaseDamage) : 0;
            if (level < 0)
                throw new InvalidOperationException(
                    $"[Combat] IUpgradeQuery.GetLevel(BaseDamage)가 {level}입니다. 강화 레벨은 0 이상이어야 합니다(구매하지 않았으면 0). " +
                    "PowerFormula의 upgrades에 연결한 구현(MetaService)을 확인하세요.");
            return level;
        }
    }
}
