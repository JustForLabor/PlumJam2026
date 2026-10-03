using System;
using Game.Core;
using Game.Enemies;
using UnityEngine;

public static class VerifyT15
{
    public static void Initial()
    {
        var health = UnityEngine.Object.FindFirstObjectByType<HealthController>();
        var panel = UnityEngine.Object.FindFirstObjectByType<HealthDebugPanel>();
        Require(GameManager.Instance.State == GameState.Menu, "real manager boots to Menu");
        EventManager.RaiseStartRequested();
        Require(GameManager.Instance.State == GameState.Playing, "StartRequested starts actual manager");
        Require(health.Current == 5 && health.Max == 5 && !health.IsDead, "RoundStarted restores default 5 HP");
        Require(panel.HealthEvents == 1, "initial HealthChanged exactly once");
        var actor = panel.DropEnemy();
        Require(actor != null && actor.Data.LineDamage == 1, "real Enemy created");
        actor.Step(10f);
        Require(health.Current == 4 && !actor.IsAlive, "Enemy.Step reaches defense line and removes 1 HP");
        health.Heal(2); Require(health.Current == 5, "Heal clamps max");
        Debug.Log("T15 INITIAL PASS");
    }
    public static void DeathAndRestart()
    {
        var health = UnityEngine.Object.FindFirstObjectByType<HealthController>();
        var panel = UnityEngine.Object.FindFirstObjectByType<HealthDebugPanel>();
        for (int i = 4; i >= 0; i--)
        {
            var actor = panel.DropEnemy(); actor.Step(10f);
            Require(health.Current == i, "real enemy arrival applies its LineDamage");
        }
        Require(health.IsDead && GameManager.Instance.State == GameState.GameOver, "death enters real GameOver");
        Require(panel.Defeats == 1 && panel.RoundEnds == 1, "PlayerDefeated and RoundEnded exactly once");
        int oldHealthEvents = panel.HealthEvents;
        EventManager.RaiseEnemyReachedLine(1); health.Heal(2);
        Require(health.Current == 0 && panel.HealthEvents == oldHealthEvents && panel.Defeats == 1 && panel.RoundEnds == 1, "dead damage and heal do nothing");
        EventManager.RaiseRestartRequested();
        Require(GameManager.Instance.State == GameState.Playing && health.Current == 5 && !health.IsDead, "real Restart restores full HP");
        Require(panel.HealthEvents == oldHealthEvents + 1, "restart initial HealthChanged once");
        EventManager.RaisePauseRequested();
        Require(GameManager.Instance.State == GameState.Paused, "real Pause");
        EventManager.RaiseRestartRequested();
        Require(GameManager.Instance.State == GameState.Playing && health.Current == 5, "restart while paused resets full HP");
        Require(panel.RoundEnds == 1, "restart does not emit abandoned RoundEnded");
        Debug.Log("T15 DEATH RESTART PASS");
    }
    public static void SecondRoundAndSubscriptions()
    {
        var health = UnityEngine.Object.FindFirstObjectByType<HealthController>();
        var panel = UnityEngine.Object.FindFirstObjectByType<HealthDebugPanel>();
        health.enabled = false;
        EventManager.RaiseEnemyReachedLine(1); Require(health.Current == 5, "OnDisable unsubscribes");
        health.enabled = true;
        var first = panel.DropEnemy(); first.Step(10f); Require(health.Current == 4, "OnEnable subscribes once");
        for (int i = 0; i < 4; i++) { var actor = panel.DropEnemy(); actor.Step(10f); }
        Require(panel.Defeats == 2 && panel.RoundEnds == 2 && GameManager.Instance.State == GameState.GameOver, "second round defeat exactly once again");
        EventManager.RaiseRestartRequested();
        var active = panel.DropEnemy(); Require(active != null && active.IsAlive, "active pool actor ready for Play stop");
        Debug.Log("T15 SECOND ROUND SUBSCRIPTIONS PASS; active pooled enemy left for teardown.");
    }
    public static void UpgradeChecks()
    {
        var data = ScriptableObject.CreateInstance<PlayerHealthData>();
        Require(data.MaxAt(0) == 5 && data.MaxAt(3) == 8, "MaxAt default and upgrade level");
        Require(data.MaxAt(int.MaxValue) == int.MaxValue, "MaxAt overflow saturates");
        bool rejected = false; try { data.MaxAt(-1); } catch (ArgumentOutOfRangeException) { rejected = true; }
        Require(rejected, "negative upgrade rejected");
        var query = ScriptableObject.CreateInstance<VerifyHealthUpgradeQuery>(); query.Level = 3;
        var go = new GameObject("T15 upgrade verification"); go.SetActive(false);
        var controller = go.AddComponent<HealthController>();
        var serialized = new UnityEditor.SerializedObject(controller);
        serialized.FindProperty("data").objectReferenceValue = data;
        serialized.FindProperty("upgrades").FindPropertyRelative("target").objectReferenceValue = query;
        serialized.ApplyModifiedPropertiesWithoutUndo(); go.SetActive(true);
        EventManager.RaisePauseRequested(); EventManager.RaiseRestartRequested();
        Require(controller.Current == 8 && controller.Max == 8, "RoundStarted reads IUpgradeQuery MaxHp level 3");
        query.Level = 4;
        EventManager.RaisePauseRequested(); EventManager.RaiseRestartRequested();
        Require(controller.Current == 9 && controller.Max == 9, "each round rereads upgrade level");
        UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(query); UnityEngine.Object.DestroyImmediate(data);
        Debug.Log("T15 UPGRADE PASS");
    }
    public static void InspectorFailures()
    {
        int errors = 0;
        Application.LogCallback capture = (message, trace, type) => { if (type == LogType.Error && message.StartsWith("[Enemies] HealthController")) errors++; };
        GameObject missing = null, invalid = null;
        var data = ScriptableObject.CreateInstance<PlayerHealthData>();
        Application.logMessageReceived += capture;
        try
        {
            missing = new GameObject("T15 expected missing data");
            var first = missing.AddComponent<HealthController>();
            Require(!first.enabled, "missing data logs and disables");
            bool uninitialized = false; try { int unused = first.Current; } catch (InvalidOperationException) { uninitialized = true; }
            Require(uninitialized, "missing initialization throws on public access");
            data.BaseMax = 0;
            invalid = new GameObject("T15 expected invalid data"); invalid.SetActive(false);
            var second = invalid.AddComponent<HealthController>();
            var serialized = new UnityEditor.SerializedObject(second); serialized.FindProperty("data").objectReferenceValue = data; serialized.ApplyModifiedPropertiesWithoutUndo();
            invalid.SetActive(true);
            Require(!second.enabled && errors == 2, "invalid data logs and disables exactly once");
            data.BaseMax = 5; data.MaxPerUpgradeLevel = -1;
            bool rejected = false; try { data.MaxAt(0); } catch (ArgumentOutOfRangeException) { rejected = true; }
            Require(rejected, "negative increment rejected with range exception");
        }
        finally
        {
            Application.logMessageReceived -= capture;
            if (missing != null) UnityEngine.Object.DestroyImmediate(missing);
            if (invalid != null) UnityEngine.Object.DestroyImmediate(invalid);
            UnityEngine.Object.DestroyImmediate(data);
        }
        Debug.Log("T15 INSPECTOR FAILURE PASS: two expected LogErrors and disabled controllers.");
    }
    public static void GameOverProof()
    {
        var health = UnityEngine.Object.FindFirstObjectByType<HealthController>();
        var panel = UnityEngine.Object.FindFirstObjectByType<HealthDebugPanel>();
        while (!health.IsDead) { var actor = panel.DropEnemy(); actor.Step(10f); }
        Require(GameManager.Instance.State == GameState.GameOver, "GameOver proof state");
    }
    public static void ActiveStopProof()
    {
        EventManager.RaiseRestartRequested();
        var panel = UnityEngine.Object.FindFirstObjectByType<HealthDebugPanel>();
        var actor = panel.DropEnemy(0.001f);
        Require(actor != null && actor.IsAlive, "slow active pooled actor ready for Play stop");
        Debug.Log("T15 ACTIVE STOP READY");
    }
    private static void Require(bool pass, string description) { if (!pass) throw new InvalidOperationException("T15 FAIL: " + description); }
}

public sealed class VerifyHealthUpgradeQuery : ScriptableObject, IUpgradeQuery
{
    public int Level;
    public int GetLevel(UpgradeId id) => id == UpgradeId.MaxHp ? Level : 0;
}