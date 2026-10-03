using Game.Core;
using UnityEngine;

namespace Game.Enemies.Demo
{
    // Standalone module verification only; the integrated game owns these events.
    public sealed class EnemyModuleDemo : MonoBehaviour, IPlayfield
    {
        [SerializeField] private EnemyRegistry registry;
        [SerializeField] private EnemySpawner spawner;
        [SerializeField] private HealthController health;
        private GameState state = GameState.Boot;
        private int kills;
        public Rect BattlefieldWorld => new Rect(-4, -3, 8, 7);
        public float DefenseLineY => -3;
        public Vector3 TurretPosition => new Vector3(0, -4, 0);
        private void OnEnable() { EventManager.PlayerDefeated += Defeated; EventManager.EnemyKilled += Killed; }
        private void OnDisable() { EventManager.PlayerDefeated -= Defeated; EventManager.EnemyKilled -= Killed; }
        private void Start() { Change(GameState.Menu); }
        private void Killed(Vector3 position, int reward, bool boss) => kills++;
        private void Defeated() => Change(GameState.GameOver);
        private void Change(GameState next) { var previous = state; state = next; EventManager.RaiseStateChanged(previous, next); }
        public void Restart() { kills = 0; EventManager.RaiseRoundStarted(); Change(GameState.Playing); }
        public void Fire(int power = 4) { if (state == GameState.Playing && registry.TryGetFrontmost(out var target)) target.ReceiveHit(power); }
        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(15, 15, 300, 240), GUI.skin.box);
            GUILayout.Label("ENEMY MODULE VERIFICATION");
            GUILayout.Label($"{state} | HP {health.Current}/{health.Max}");
            GUILayout.Label($"Wave {spawner.Wave} | Boss {spawner.IsBossWave}");
            GUILayout.Label($"Alive {registry.Alive.Count} | Kills {kills}");
            if (GUILayout.Button("Start / Restart")) Restart();
            if (GUILayout.Button("Fire power 4")) Fire();
            if (GUILayout.Button("Fire power 64")) Fire(64);
            if (GUILayout.Button("Pause / Resume") && (state == GameState.Playing || state == GameState.Paused))
                Change(state == GameState.Playing ? GameState.Paused : GameState.Playing);
            if (GUILayout.Button("Menu")) Change(GameState.Menu);
            GUILayout.EndArea();
        }
        private void OnDrawGizmos() { Gizmos.color = Color.red; Gizmos.DrawLine(new Vector3(-4, -3), new Vector3(4, -3)); }
    }
}
