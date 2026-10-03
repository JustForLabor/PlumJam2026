#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using Game.Common;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Enemies.Debugging
{
    // Personal T11 scene only. Later tasks use the production spawner and GameManager.
    public sealed class EnemyTaskDemo : MonoBehaviour
    {
        [SerializeField] private InterfaceRef<IPlayfield> playfield;
        [SerializeField] private EnemyRegistry registry;
        [SerializeField] private EnemyData data;
        private ComponentPool<Enemy> pool;
        private readonly List<Enemy> actors = new List<Enemy>();
        private void Start()
        {
            if (!gameObject.scene.name.StartsWith("Scene_") || playfield.Value == null || registry == null || data == null)
            { UnityEngine.Debug.LogError("[Enemies] Invalid personal T11 scene.", this); enabled = false; return; }
            pool = new ComponentPool<Enemy>(data.Prefab, transform, 3); registry.Running = true; ResetActors();
        }
        private void ResetActors()
        {
            foreach (var actor in actors) if (actor.IsAlive) actor.Despawn();
            pool.ReleaseAll(); actors.Clear();
            var field = playfield.Value; var bounds = field.BattlefieldWorld;
            for (int i = 0; i < 3; i++)
            {
                var position = new Vector3(bounds.xMin + bounds.width * (0.25f + i * 0.25f), bounds.yMax - i * bounds.height * 0.15f);
                var enemy = pool.Get(position, Quaternion.identity); enemy.Init(data, field, position); registry.Register(enemy); actors.Add(enemy);
            }
        }
        private void Update()
        {
            if (pool == null || Keyboard.current == null) return;
            if (Keyboard.current.spaceKey.wasPressedThisFrame && registry.TryGetFrontmost(out var target)) target.ReceiveHit(2);
            if (Keyboard.current.rKey.wasPressedThisFrame) ResetActors();
            if (Keyboard.current.pKey.wasPressedThisFrame) registry.Running = !registry.Running;
        }
        private void OnDestroy() { if (registry != null) registry.Running = false; pool?.Dispose(); }
    }
}
#endif
