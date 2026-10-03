using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    public sealed class EnemyRegistry : MonoBehaviour, ITargetProvider
    {
        private readonly List<Enemy> alive = new List<Enemy>();
        private readonly List<Enemy> stepping = new List<Enemy>();
        public IReadOnlyList<Enemy> Alive => alive;
        public bool Running { get; set; }
        public void Register(Enemy enemy)
        {
            if (enemy == null || !enemy.IsAlive || alive.Contains(enemy)) return;
            alive.Add(enemy); enemy.Ended += Remove;
        }
        private void Remove(Enemy enemy) { enemy.Ended -= Remove; alive.Remove(enemy); }
        public bool TryGetFrontmost(out ITarget target)
        {
            target = null;
            foreach (var enemy in alive)
                if (enemy != null && enemy.IsAlive && (target == null || enemy.Position.y < target.Position.y)) target = enemy;
            return target != null;
        }
        private void Update()
        {
            if (!Running) return;
            // Exit hooks may spawn or clear enemies; snapshot avoids skipped/double steps.
            stepping.Clear(); stepping.AddRange(alive);
            for (int i = stepping.Count - 1; i >= 0 && Running; i--)
                if (stepping[i] != null && stepping[i].IsAlive) stepping[i].Step(Time.deltaTime);
            stepping.Clear();
        }
        private void OnDestroy() { foreach (var enemy in alive) if (enemy != null) enemy.Ended -= Remove; alive.Clear(); }
    }
}
