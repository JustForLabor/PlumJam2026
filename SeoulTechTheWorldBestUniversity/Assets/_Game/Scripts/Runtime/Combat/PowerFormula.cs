using System;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// IPowerFormula 구현. 위력 = 기본 데미지 × 배율표(DamageCalculator). 블록 숫자(B)·HUD(C)·미사일이 같은 값을 쓴다.
    /// 기본 데미지는 RoundStarted 때 강화 레벨을 읽어 갱신하고, 바뀌었을 때만 Changed를 발행한다.
    /// 다른 컴포넌트의 Awake에서 먼저 불려도 되도록 지연 초기화한다.
    /// </summary>
    public sealed class PowerFormula : MonoBehaviour, IPowerFormula
    {
        [SerializeField] private CombatConfig config;

        [Tooltip("선택. MetaService(C)를 연결. 비우면 강화 레벨 0으로 계산한다.")]
        [SerializeField] private InterfaceRef<IUpgradeQuery> upgrades;

        private DamageCalculator calculator;
        private IUpgradeQuery upgradeQuery;
        private int baseDamage;
        private int maxExactLevel;
        private bool warnedSaturation;

        /// <summary>기본 데미지가 바뀐 때만 발행(RoundStarted 시점).</summary>
        public event Action Changed;

        /// <summary>= config.BaseDamage + 강화 레벨 × config.BaseDamagePerUpgradeLevel. config가 없으면 0.</summary>
        public int BaseDamage => EnsureInitialized() ? baseDamage : 0;

        /// <summary>level ≥ 1이면 상한 없이 유효(int를 넘으면 int.MaxValue). level ≤ 0이면 LogError 후 0.</summary>
        public int PowerOf(int level)
        {
            if (!EnsureInitialized()) return 0;
            if (level < 1)
            {
                Debug.LogError($"[Combat] PowerOf({level}): level은 1 이상이어야 합니다(0 = 빈 칸).", this);
                return 0;
            }
            if (level > maxExactLevel && !warnedSaturation)
            {
                warnedSaturation = true;
                Debug.LogWarning($"[Combat] 레벨 {level}부터 위력이 int 범위를 넘어 {int.MaxValue}로 고정됩니다.", this);
            }
            return calculator.Calculate(baseDamage, level);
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
            if (!EnsureInitialized()) return;
            int next = ReadBaseDamage();
            if (next == baseDamage) return;
            SetBaseDamage(next);
            EventManager.Invoke(Changed);
        }

        private bool EnsureInitialized()
        {
            if (calculator != null) return true;
            if (config == null) return false;
            calculator = config.CreateCalculator();
            upgradeQuery = upgrades.Value;
            SetBaseDamage(ReadBaseDamage());
            return true;
        }

        private void SetBaseDamage(int value)
        {
            baseDamage = value;
            maxExactLevel = calculator.MaxExactLevel(value);
            warnedSaturation = false;
        }

        private int ReadBaseDamage()
        {
            int level = upgradeQuery != null ? Mathf.Max(0, upgradeQuery.GetLevel(UpgradeId.BaseDamage)) : 0;
            long value = config.BaseDamage + (long)level * config.BaseDamagePerUpgradeLevel;
            return (int)Math.Min(value, int.MaxValue);
        }
    }
}
