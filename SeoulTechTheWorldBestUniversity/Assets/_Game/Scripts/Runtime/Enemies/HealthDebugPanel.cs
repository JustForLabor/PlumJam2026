#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using Game.Common;
using Game.Core;
using Game.Layout;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Personal T15 scene only: real GameManager and enemies, no synthetic game states.</summary>
    public sealed class HealthDebugPanel : MonoBehaviour
    {
        [SerializeField] private HealthController health;
        [SerializeField] private PlayfieldBounds field;
        [SerializeField] private EnemyData enemyData;
        private ComponentPool<Enemy> pool;
        private EnemyData runtimeData;
        private readonly List<Enemy> actors = new List<Enemy>();
        private readonly List<Enemy> ended = new List<Enemy>();
        private int endedFrame;
        public int Defeats { get; private set; }
        public int RoundEnds { get; private set; }
        public int HealthEvents { get; private set; }
        private void Awake() => pool = new ComponentPool<Enemy>(enemyData.Prefab, transform, 0);
        private void OnEnable()
        {
            EventManager.PlayerDefeated += OnDefeat;
            EventManager.RoundEnded += OnRoundEnd;
            EventManager.HealthChanged += OnHealthChanged;
            EventManager.RoundStarted += ClearActors;
        }
        private void OnDisable()
        {
            EventManager.PlayerDefeated -= OnDefeat;
            EventManager.RoundEnded -= OnRoundEnd;
            EventManager.HealthChanged -= OnHealthChanged;
            EventManager.RoundStarted -= ClearActors;
        }
        private void OnDestroy() { pool?.Dispose(); if (runtimeData != null) Destroy(runtimeData); }
        private void Start()
        {
            // Keep the shared SO untouched; only this personal scene accelerates falling.
            runtimeData = Instantiate(enemyData);
            runtimeData.SpeedRatioPerSec = 0.7f;
        }
        private void OnDefeat() => Defeats++;
        private void OnRoundEnd(RoundResult result) => RoundEnds++;
        private void OnHealthChanged(int current, int max) => HealthEvents++;
        public Enemy DropEnemy(float speedScale = 1f)
        {
            if (GameManager.Instance.State != GameState.Playing) return null;
            var bounds = field.BattlefieldWorld;
            var actor = pool.Get();
            actor.Init(runtimeData, field, new Vector3(bounds.center.x, bounds.yMax + 0.1f * bounds.height, 0f), 1f, speedScale);
            actor.Ended += OnEnded;
            actors.Add(actor);
            return actor;
        }
        private void OnEnded(Enemy actor) { ended.Add(actor); endedFrame = Time.frameCount; }
        private void Update()
        {
            if (GameManager.Instance.State != GameState.Playing) return;
            for (int i = actors.Count - 1; i >= 0; i--) if (actors[i].IsAlive) actors[i].Step(Time.deltaTime);
        }
        private void LateUpdate()
        {
            if (Time.frameCount <= endedFrame) return;
            foreach (var actor in ended) { actors.Remove(actor); pool.Release(actor); }
            ended.Clear();
        }
        private void ClearActors()
        {
            foreach (var actor in actors) { actor.Ended -= OnEnded; actor.Despawn(); }
            actors.Clear(); ended.Clear(); pool.ReleaseAll();
        }
        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12, 12, 360, 360), GUI.skin.box);
            GUILayout.Label("T15 / real GameManager: " + GameManager.Instance.State);
            GUILayout.Label("HP " + health.Current + " / " + health.Max + "   defeated " + Defeats + "   ended " + RoundEnds);
            if (GUILayout.Button("Start")) EventManager.RaiseStartRequested();
            if (GUILayout.Button("Drop enemy (1 damage)")) DropEnemy();
            if (GUILayout.Button("Heal 2")) health.Heal(2);
            if (GUILayout.Button("Pause")) EventManager.RaisePauseRequested();
            if (GUILayout.Button("Resume")) EventManager.RaiseResumeRequested();
            if (GUILayout.Button("Restart")) EventManager.RaiseRestartRequested();
            if (GUILayout.Button("Menu")) EventManager.RaiseMenuRequested();
            GUILayout.EndArea();
        }
    }
}
#endif
