using System;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Resets HP on RoundStarted; relays HP and death through Enemies events.</summary>
    public sealed class HealthController : MonoBehaviour
    {
        [SerializeField] private PlayerHealthData data;
        [SerializeField] private InterfaceRef<IUpgradeQuery> upgrades;
        private IUpgradeQuery upgradeQuery;
        private PlayerHealth health;
        private bool roundStarted;
        public int Current => RequireHealth().Current;
        public int Max => RequireHealth().Max;
        public bool IsDead => RequireHealth().IsDead;
        private PlayerHealth RequireHealth() => health ?? throw new InvalidOperationException("HealthController has not initialized.");
        private void Awake()
        {
            if (data == null)
            {
                Debug.LogError("[Enemies] HealthController requires PlayerHealthData.", this);
                enabled = false; return;
            }
            upgradeQuery = upgrades.Value;
            try { health = new PlayerHealth(data.MaxAt(0)); }
            catch (ArgumentException exception)
            {
                Debug.LogError("[Enemies] HealthController has invalid PlayerHealthData: " + exception.Message, this);
                enabled = false; return;
            }
            health.Changed += EventManager.RaiseHealthChanged;
            health.Died += EventManager.RaisePlayerDefeated;
        }
        private void OnEnable()
        {
            if (health == null) return;
            EventManager.RoundStarted += OnRoundStarted;
            EventManager.EnemyReachedLine += OnEnemyReachedLine;
        }
        private void OnDisable()
        {
            EventManager.RoundStarted -= OnRoundStarted;
            EventManager.EnemyReachedLine -= OnEnemyReachedLine;
        }
        private void OnRoundStarted()
        {
            int max = data.MaxAt(upgradeQuery?.GetLevel(UpgradeId.MaxHp) ?? 0);
            roundStarted = true;
            health.Reset(max);
        }
        private void OnEnemyReachedLine(int damage)
        {
            if (roundStarted) health.TryDamage(damage);
        }
        public void Heal(int amount) => RequireHealth().Heal(amount);
    }
}
