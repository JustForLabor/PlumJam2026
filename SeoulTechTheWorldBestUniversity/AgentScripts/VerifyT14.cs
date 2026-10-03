using System;
using Game.Core;
using Game.Enemies;
using Game.Layout;
using UnityEditor;
using UnityEngine;

public static class VerifyT14
{
    public static object First()
    {
        if(!Application.isPlaying)throw new Exception("Play required.");
        var spawner=UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();var registry=UnityEngine.Object.FindFirstObjectByType<EnemyRegistry>();var field=UnityEngine.Object.FindFirstObjectByType<PlayfieldBounds>();
        var data=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Game/Data/Enemies/NormalEnemy.asset");
        EventManager.RaiseStartRequested(); Require(spawner.Wave==1,"round starts wave 1; GM="+(GameManager.Instance==null?"null":GameManager.Instance.State.ToString())+"; enabled="+spawner.enabled);EventManager.RaisePauseRequested();Require(!registry.Running,"pause stops registry");
        Rect bounds=field.BattlefieldWorld;Vector3 position=new Vector3(bounds.center.x,bounds.center.y);
        var first=spawner.Spawn(data,position);Require(ReferenceEquals(first.Spawner,spawner),"spawner hook context");
        first.ReceiveHit(int.MaxValue);Require(!first.IsAlive,"dead stale target");
        var next=spawner.Spawn(data,position);Require(!ReferenceEquals(first,next),"same frame reuse prevented");
        SessionState.SetInt("PlumJam.T14.DeadId",first.GetInstanceID());
        return new{success=true,checks=4,frame=Time.frameCount};
    }
    public static object Later()
    {
        var spawner=UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();var registry=UnityEngine.Object.FindFirstObjectByType<EnemyRegistry>();var field=UnityEngine.Object.FindFirstObjectByType<PlayfieldBounds>();
        var data=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Game/Data/Enemies/NormalEnemy.asset");
        var dead=EditorUtility.InstanceIDToObject(SessionState.GetInt("PlumJam.T14.DeadId",0)) as Enemy;
        Require(dead!=null && !dead.gameObject.activeSelf,"returned on later frame");
        var reused=spawner.Spawn(data,new Vector3(field.BattlefieldWorld.center.x,field.BattlefieldWorld.center.y));
        Require(ReferenceEquals(dead,reused)&&reused.IsAlive&&reused.Hp==data.Hp,"pool reuse reset");
        int gameplay=0;Action<Vector3,int,bool> kill=(p,r,b)=>gameplay++;Action<int> line=d=>gameplay++;
        EventManager.EnemyKilled+=kill;EventManager.EnemyReachedLine+=line;
        try{spawner.DespawnAll();Require(registry.Alive.Count==0&&gameplay==0,"clear silent and immediate");}
        finally{EventManager.EnemyKilled-=kill;EventManager.EnemyReachedLine-=line;}
        EventManager.RaiseRestartRequested();Require(spawner.Wave==1&&registry.Running,"restart");
        return new{success=true,checks=4,frame=Time.frameCount};
    }
    public static object Automatic()
    {
        var registry=UnityEngine.Object.FindFirstObjectByType<EnemyRegistry>();var field=UnityEngine.Object.FindFirstObjectByType<PlayfieldBounds>();
        Require(registry.Alive.Count>0,"automatic spawn");
        var data=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Game/Data/Enemies/NormalEnemy.asset");
        var spawner=UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();
        var above=spawner.Spawn(data,new Vector3(field.BattlefieldWorld.center.x,field.BattlefieldWorld.yMax+field.BattlefieldWorld.height*0.08f));
        Require(above.Position.y>field.BattlefieldWorld.yMax,"spawn above battlefield");
        Require(!registry.TryGetFrontmost(out var target)||!ReferenceEquals(target,above),"above screen excluded");
        EventManager.RaisePauseRequested();EventManager.RaiseMenuRequested();Require(registry.Alive.Count==0,"menu clears actors");
        return new{success=true,checks=4,frame=Time.frameCount};
    }
    private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
