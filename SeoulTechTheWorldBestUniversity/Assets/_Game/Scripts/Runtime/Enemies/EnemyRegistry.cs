using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    public sealed class EnemyRegistry : MonoBehaviour, ITargetProvider
    {
        private readonly List<Enemy> alive = new List<Enemy>();
        private readonly List<Enemy> stepping = new List<Enemy>();
        private IReadOnlyList<Enemy> readOnly;
        public IReadOnlyList<Enemy> Alive => readOnly ?? (readOnly = alive.AsReadOnly());
        public bool Running { get; set; }
        public void Register(Enemy enemy)
        {
            if (enemy == null) throw new ArgumentNullException(nameof(enemy));
            if (!enemy.IsAlive || alive.Contains(enemy)) return;
            alive.Add(enemy); enemy.Ended += OnEnded;
        }
        private void OnEnded(Enemy enemy) { enemy.Ended -= OnEnded; alive.Remove(enemy); }
        private void Update()
        {
            if (!Running) return;
            // A hook may spawn or remove other enemies. Newly registered actors wait for the next frame.
            stepping.Clear(); stepping.AddRange(alive);
            for (int i = stepping.Count - 1; i >= 0; --i)
                if (stepping[i] != null && stepping[i].IsAlive) stepping[i].Step(Time.deltaTime);
            stepping.Clear();
        }
        public bool TryGetFrontmost(out ITarget target)
        {
            target = null; float lowest = float.PositiveInfinity;
            foreach (var enemy in alive)
                if (enemy != null && enemy.IsTargetable && enemy.Position.y < lowest)
                { target = enemy; lowest = enemy.Position.y; }
            return target != null;
        }
        private void OnDestroy()
        {
            foreach (var enemy in alive) if (enemy != null) enemy.Ended -= OnEnded;
            alive.Clear(); stepping.Clear();
        }
    }
}
