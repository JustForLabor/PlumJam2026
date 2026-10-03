using System;
using System.Threading.Tasks;
using Game.Core;
using Game.Enemies;
using Game.Enemies.Demo;
using UnityEngine;

public static class VerifyEnemyRuntime
{
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    public static async Task<string> Main()
    {
        var demo = UnityEngine.Object.FindFirstObjectByType<EnemyModuleDemo>();
        var registry = demo.GetComponent<EnemyRegistry>();
        var spawner = demo.GetComponent<EnemySpawner>();
        var health = demo.GetComponent<HealthController>();
        demo.Restart();
        int initialFrame = Time.frameCount;
        await Task.Delay(250);
        Check(Time.frameCount > initialFrame, "Player loop frozen.");
        Check(registry.Alive.Count > 0, "No immediate normal spawn.");
        var first = registry.Alive[0];
        float oldY = first.Position.y;
        await Task.Delay(200);
        Check(first.Position.y < oldY, "Enemy does not fall.");
        var data = first.Data;
        var low = spawner.Spawn(data, new Vector3(1, 0));
        var high = spawner.Spawn(data, new Vector3(-1, 2));
        Check(registry.TryGetFrontmost(out var target) && ReferenceEquals(target, low), "Wrong target order.");
        var tie = spawner.Spawn(data, low.Position);
        Check(registry.TryGetFrontmost(out target) && ReferenceEquals(target, low), "Tie order changed.");
        int killed = 0, damage = 0, defeat = 0;
        Action<Vector3, int, bool> onKilled = (p, r, b) => killed++;
        Action<int> onLine = d => damage += d;
        Action onDefeat = () => defeat++;
        EventManager.EnemyKilled += onKilled;
        EventManager.EnemyReachedLine += onLine;
        EventManager.PlayerDefeated += onDefeat;
        try
        {
            var hit = low.ReceiveHit(1);
            Check(hit.Damage == 1 && low.Hp == 3, "Partial hit failed.");
            low.ReceiveHit(64);
            Check(!low.IsAlive && !low.gameObject.activeSelf && killed == 1, "Kill lifecycle failed.");
            Check(registry.TryGetFrontmost(out target) && ReferenceEquals(target, tie), "Dead target retained.");
            low.ReceiveHit(64); Check(killed == 1, "Duplicate kill reward.");
            var sameFrame = spawner.Spawn(data, new Vector3(0, 3));
            Check(!ReferenceEquals(sameFrame, low), "Dead target recycled in same frame.");
            await Task.Delay(150);
            var reused = spawner.Spawn(data, new Vector3(0, 3));
            Check(ReferenceEquals(reused, low) && reused.Hp == data.Hp && reused.IsAlive, "Pool did not reset/reuse enemy.");
            var label = reused.GetComponentInChildren<TMPro.TMP_Text>();
            Check(label != null && label.text == "4", "HP label was not reset.");
            int hp = health.Current;
            high.Step(100);
            Check(!high.IsAlive && health.Current == hp - data.LineDamage && damage == data.LineDamage, "Line damage failed.");
            EventManager.RaiseStateChanged(GameState.Playing, GameState.Paused);
            oldY = reused.Position.y;
            await Task.Delay(150);
            Check(reused.Position.y == oldY && !registry.Running, "Pause does not stop enemies.");
            EventManager.RaiseStateChanged(GameState.Paused, GameState.Playing);
            demo.Restart();
            Check(health.Current == health.Max && registry.Alive.Count == 0, "Restart failed.");
            var lethal = spawner.Spawn(data, new Vector3(0, 4));
            EventManager.RaiseEnemyReachedLine(health.Max);
            Check(health.IsDead && defeat == 1 && !registry.Running, "Defeat failed.");
            EventManager.RaiseEnemyReachedLine(1); Check(defeat == 1, "Duplicate defeat.");
            int savedDamage = damage;
            spawner.DespawnAll();
            Check(registry.Alive.Count == 0 && damage == savedDamage && killed == 1, "Despawn awarded reward or damage.");
            return "PASS: advancing frames, falling, targeting/ties, partial/lethal hits, immediate target removal, deferred pooling, reset HP label, line damage, pause, restart, single defeat and reward-free despawn.";
        }
        finally
        {
            EventManager.EnemyKilled -= onKilled; EventManager.EnemyReachedLine -= onLine;
            EventManager.PlayerDefeated -= onDefeat;
        }
    }
}
