using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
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
    public static object ResolutionTiming()
    {
        EventManager.RaiseStartRequested(); EventManager.RaisePauseRequested();
        var spawner=UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();
        var field=UnityEngine.Object.FindFirstObjectByType<PlayfieldBounds>();
        var data=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Game/Data/Enemies/NormalEnemy.asset");
        Rect bounds=field.BattlefieldWorld;
        float start=bounds.yMax+bounds.height*0.08f;
        var enemy=spawner.Spawn(data,new Vector3(bounds.center.x,start));
        Require(Mathf.Approximately(enemy.Position.y,start),"above-screen spawn formula");
        float half=0.5f/data.SpeedRatioPerSec;
        enemy.Step(half);
        Require(enemy.IsAlive&&Mathf.Approximately(enemy.Position.y,Mathf.Lerp(start,field.DefenseLineY,0.5f)),"halfway position");
        int reached=0; Action<int> listener=d=>reached++; EventManager.EnemyReachedLine+=listener;
        try { enemy.Step(half); Require(!enemy.IsAlive&&reached==1,"reaches line once at reciprocal speed"); }
        finally { EventManager.EnemyReachedLine-=listener; }
        // Leave a live actor to exercise unordered Unity destruction on Play stop.
        spawner.Spawn(data,new Vector3(bounds.center.x,bounds.center.y));
        return new {success=true,width=Screen.width,height=Screen.height,battlefieldHeight=bounds.height,seconds=half*2f,checks=3};
    }
    public static async Task<object> HookGuards()
    {
        var spawner=UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();
        var registry=UnityEngine.Object.FindFirstObjectByType<EnemyRegistry>();
        var field=UnityEngine.Object.FindFirstObjectByType<PlayfieldBounds>();
        var data=AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Game/Data/Enemies/NormalEnemy.asset");
        EventManager.RaiseStartRequested(); EventManager.RaisePauseRequested(); spawner.DespawnAll();
        var position=new Vector3(field.BattlefieldWorld.center.x,field.BattlefieldWorld.center.y);
        var first=spawner.Spawn(data,position); var second=spawner.Spawn(data,position);
        var hook=new SpawnOnEveryExit(); Attach(first,hook);
        int exceptions=0;
        // Match the exact Korean message emitted by Enemy.NotifyExit's LogException isolation.
        Application.LogCallback listener=(message,stack,type)=> { if(type==LogType.Exception&&message.Contains("라운드 정리(DespawnAll)"))exceptions++; };
        Application.logMessageReceived+=listener;
        try
        {
            int frame=Time.frameCount; spawner.DespawnAll();
            Require(hook.Rejected==1&&exceptions==1,"illegal hook throws and logs once");
            Require(registry.Alive.Count==0&&!first.IsAlive&&!second.IsAlive,"clear completes despite hook exception");
            Require(first.gameObject.activeSelf&&second.gameObject.activeSelf,"returns deferred in exit frame");
            for(int i=0;i<100&&(Time.frameCount<=frame||first.gameObject.activeSelf||second.gameObject.activeSelf);i++)await Task.Delay(10);
            Require(Time.frameCount>frame&&!first.gameObject.activeSelf&&!second.gameObject.activeSelf,"both returned next frame");
            // Test-only hook removal: the prefab and product hook discovery remain unchanged.
            Detach(first,hook);
            var victim=spawner.Spawn(data,position); var killedHook=new SpawnOnEveryExit(); Attach(victim,killedHook);
            try
            {
                victim.ReceiveHit(int.MaxValue);
                Require(killedHook.Spawned!=null&&killedHook.Spawned.IsAlive&&registry.Alive.Count==1,"Killed hook can spawn normally");
                Require(killedHook.Rejected==0&&exceptions==1,"Killed adds no exception");
            }
            finally { Detach(victim,killedHook); spawner.DespawnAll(); }
            return new {success=true,checks=6,expectedLogExceptions=exceptions,frame=Time.frameCount};
        }
        finally { Application.logMessageReceived-=listener; Detach(first,hook); }
    }
    public static object SettingsValidation()
    {
        var go=new GameObject("T14 temporary settings verification"); go.SetActive(false);
        var test=go.AddComponent<EnemySpawner>(); var wave=ScriptableObject.CreateInstance<WaveData>();
        var awake=typeof(EnemySpawner).GetMethod("Awake",BindingFlags.Instance|BindingFlags.NonPublic);
        int errors=0; Application.LogCallback listener=(message,stack,type)=> { if(type==LogType.Error&&message.Contains("Spawner의"))errors++; };
        Application.logMessageReceived+=listener;
        try
        {
            awake.Invoke(test,null); Require(!test.enabled&&errors==1,"missing inspector references log once and disable");
            var serialized=new SerializedObject(test);
            serialized.FindProperty("playfield").FindPropertyRelative("target").objectReferenceValue=UnityEngine.Object.FindFirstObjectByType<PlayfieldBounds>();
            serialized.FindProperty("registry").objectReferenceValue=UnityEngine.Object.FindFirstObjectByType<EnemyRegistry>();
            serialized.FindProperty("waveData").objectReferenceValue=wave;
            serialized.FindProperty("poolRoot").objectReferenceValue=go.transform;
            serialized.ApplyModifiedPropertiesWithoutUndo(); test.enabled=true;
            bool propagated=false;
            try { awake.Invoke(test,null); }
            catch(TargetInvocationException exception) { propagated=exception.InnerException is ArgumentException; if(!propagated)throw; }
            Require(propagated&&test.enabled&&errors==1,"invalid WaveData exception propagates rather than LogError disable");
            return new {success=true,checks=2,expectedLogErrors=errors};
        }
        finally { Application.logMessageReceived-=listener; UnityEngine.Object.DestroyImmediate(go); UnityEngine.Object.DestroyImmediate(wave); }
    }
    private static List<IEnemyHook> Hooks(Enemy enemy)=>(List<IEnemyHook>)typeof(Enemy).GetField("hooks",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(enemy);
    private static void Attach(Enemy enemy,IEnemyHook hook)=>Hooks(enemy).Add(hook);
    private static void Detach(Enemy enemy,IEnemyHook hook){if(enemy!=null)Hooks(enemy).Remove(hook);}
    private sealed class SpawnOnEveryExit : IEnemyHook
    {
        public Enemy Spawned; public int Rejected;
        public void OnSpawned(Enemy enemy){}
        public void OnHit(Enemy enemy,HitResult hit){}
        public void OnExit(Enemy enemy,EnemyExit reason)
        {
            try { Spawned=enemy.Spawner.Spawn(enemy.Data,enemy.Position); }
            catch(InvalidOperationException){Rejected++;throw;}
        }
    }
    private static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
