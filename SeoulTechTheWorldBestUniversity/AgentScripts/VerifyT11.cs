using System;
using System.Collections.Generic;
using Game.Common;
using Game.Core;
using Game.Enemies;
using UnityEditor;
using UnityEngine;

public static class VerifyT11
{
    private sealed class Field : IPlayfield
    {
        public Rect Bounds = new Rect(-5, -5, 10, 10);
        public float Line = -5f;
        public Rect BattlefieldWorld => Bounds;
        public float DefenseLineY => Line;
        public Vector3 TurretPosition => Vector3.zero;
    }
    public static object Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Play required.");
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Game/Data/Enemies/NormalEnemy.asset");
        var root = new GameObject("T11 verification"); var registry = root.AddComponent<EnemyRegistry>(); var field = new Field();
        var pool = new ComponentPool<Enemy>(data.Prefab, root.transform, 3);
        var events = new List<string>(); Action<Vector3,int,int> hit = (p,d,h) => events.Add("hit:" + d + ":" + h);
        Action<Vector3,int,bool> killed = (p,r,b) => events.Add("kill"); Action<int> reached = d => events.Add("line:" + d);
        EventManager.EnemyHit += hit; EventManager.EnemyKilled += killed; EventManager.EnemyReachedLine += reached;
        try
        {
            Enemy Spawn(float x, float y) { var e=pool.Get(); e.Init(data, field, new Vector3(x,y)); registry.Register(e); return e; }
            var above = Spawn(0,6); Require(!registry.TryGetFrontmost(out _), "outside actors excluded");
            var first = Spawn(0,2); var second = Spawn(1,2);
            Require(registry.TryGetFrontmost(out var target) && ReferenceEquals(target, first), "registration tie");
            var result = first.ReceiveHit(int.MaxValue);
            Require(result.Damage == data.Hp && !first.IsAlive && first.Hp == 0, "actual damage");
            Require(events[0] == "hit:4:0" && events[1] == "kill", "hit before kill");
            first.ReceiveHit(1); first.Despawn(); Require(events.Count == 2, "single exit");
            Require(registry.TryGetFrontmost(out target) && ReferenceEquals(target, second), "dead removed");
            second.Step(1f / data.SpeedRatioPerSec); Require(events[2] == "line:1", "line reached");
            above.Despawn(); Require(events.Count == 3 && registry.Alive.Count == 0, "despawn silent");
            var lifeIds = new Dictionary<Enemy,int> { [above]=above.SpawnId, [first]=first.SpawnId, [second]=second.SpawnId };
            pool.ReleaseAll();
            foreach (var pair in lifeIds) Require(pair.Key.SpawnId == pair.Value, "pool release preserves life number");
            var reused = pool.Get(); int previousLife = lifeIds[reused];
            Require(!reused.IsAlive && reused.SpawnId == previousLife, "get before init is inactive and preserves life number");
            reused.Init(data, field, new Vector3(0,6)); registry.Register(reused);
            Require(reused.SpawnId == previousLife + 1, "init increments reused life number");
            Require(reused.Hp == data.Hp && reused.IsAlive, "pooled reset");
            reused.Step(0.25f / data.SpeedRatioPerSec); float oldY = reused.Position.y;
            field.Bounds = new Rect(-10,-10,20,20); field.Line = -10; reused.Step(0f);
            Require(Mathf.Approximately(reused.Position.y, oldY * 2f), "layout fraction and outside offset preserved");
            reused.ReceiveHit(1); Require(reused.IsAlive && reused.SpawnId == previousLife + 1, "life number stable during movement and nonfatal hit");
            return new { success = true, checks = 14, frame = Time.frameCount };
        }
        finally
        {
            EventManager.EnemyHit -= hit; EventManager.EnemyKilled -= killed; EventManager.EnemyReachedLine -= reached;
            pool.Dispose(); UnityEngine.Object.Destroy(root);
        }
    }
    private static void Require(bool value,string message) { if (!value) throw new InvalidOperationException(message); }
}
