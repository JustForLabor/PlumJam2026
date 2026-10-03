using System;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    public sealed class HealthController : MonoBehaviour
    {
        [SerializeField] private PlayerHealthData data;
        [SerializeField] private InterfaceRef<IUpgradeQuery> upgrades;
        private PlayerHealth health;
        public int Current => health?.Current ?? 0;
        public int Max => health?.Max ?? 0;
        public bool IsDead => health == null || health.IsDead;
        private void Awake()
        {
            try
            {
                if (data == null) throw new ArgumentException("Player health data is required.");
                health = new PlayerHealth(data.MaxAt(0));
            }
            catch (Exception e) { Debug.LogError("[Enemies] " + e.Message, this); enabled = false; }
        }
        private void OnEnable()
        {
            if (health == null) return;
            health.Changed += EventManager.RaiseHealthChanged; health.Died += EventManager.RaisePlayerDefeated;
            EventManager.RoundStarted += StartRound; EventManager.EnemyReachedLine += Damage;
        }
        private void OnDisable()
        {
            if (health != null) { health.Changed -= EventManager.RaiseHealthChanged; health.Died -= EventManager.RaisePlayerDefeated; }
            EventManager.RoundStarted -= StartRound; EventManager.EnemyReachedLine -= Damage;
        }
        private void StartRound() => health.Reset(data.MaxAt(upgrades.Value?.GetLevel(UpgradeId.MaxHp) ?? 0));
        private void Damage(int amount) => health.TryDamage(amount);
        public void Heal(int amount) { if (health != null) health.Heal(amount); }
    }
}
