using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Game.Core;
using Game.Meta;
using TMPro;
using UnityEditor;
using UnityEngine;

// Outside Assets: deterministic Runtime/PlayerPrefs verification without changing the Logic-only test asmdef.
// Prepare/Finish preserve the user's real save across Play restarts. Always call Finish after Stop.
public static class VerifyT31
{
    private const string Backup = "PlumJam.VerifyT31.";
    public static object Assets()
    {
        var config=AssetDatabase.LoadAssetAtPath<MetaConfig>("Assets/_Game/Data/Meta/MetaConfig.asset");
        Require(config!=null&&config.ToRules().Rules.Count==4,"four unpriced upgrade definitions");
        Require(config.ToRules().Rules.All(x=>x.MaxLevel==0)&&config.Upgrades.All(x=>x.Id!=UpgradeId.CarryOver),"unpriced upgrades disabled and CarryOver excluded");
        var verification=AssetDatabase.LoadAssetAtPath<MetaConfig>("Assets/_Game/Data/Meta/T31VerificationConfig.asset");
        Require(verification.ToRules().GetMaxLevel(UpgradeId.BaseDamage)==2,"verification fixture");
        var guids=new Dictionary<string,string>();
        foreach(string path in AssetDatabase.GetAllAssetPaths().Where(x=>x.StartsWith("Assets/")))
        {
            string guid=AssetDatabase.AssetPathToGUID(path);if(string.IsNullOrEmpty(guid))continue;
            Require(!guids.ContainsKey(guid),"unique meta GUID: "+path);guids.Add(guid,path);
        }
        return new{pass=true,definitions=4,carryOver="excluded",uniqueGuids=guids.Count};
    }
    public static object Prepare()
    {
        Require(!Application.isPlaying,"Prepare in EditMode");
        Require(!SessionState.GetBool(Backup+"Active",false),"Finish the previous verification first");
        foreach(var key in new[]{SaveSystem.Key,SaveSystem.Key+".Corrupt"})
        {
            SessionState.SetBool(Backup+key+".Exists",PlayerPrefs.HasKey(key));
            SessionState.SetString(Backup+key,PlayerPrefs.GetString(key));
        }
        SessionState.SetBool(Backup+"Active",true);
        SaveSystem.Delete();
        int warnings=0,errors=0;
        Application.LogCallback capture=(message,stack,type)=>{if(type==LogType.Warning)warnings++;if(type==LogType.Error||type==LogType.Exception)errors++;};
        Application.logMessageReceived+=capture;
        var invalid=new[]{"{abc","{}","{\"Version\":0}","{\"Version\":99}","null"};
        try
        {
            Require(!SaveSystem.TryLoad(out var initial)&&initial!=null&&initial.Currency==0,"first run defaults");
            foreach(string raw in invalid)
            {
                PlayerPrefs.SetString(SaveSystem.Key,raw);PlayerPrefs.Save();
                Require(!SaveSystem.TryLoad(out var data)&&data.Currency==0&&data.Version==1,"corrupt/future defaults");
                Require(PlayerPrefs.GetString(SaveSystem.Key+".Corrupt")==raw,"corrupt backup exact");
            }
            Require(!SaveSystem.TrySave(null),"null save rejected");
            Require(warnings==invalid.Length&&errors==1,"expected diagnostic counts only");
            SaveSystem.Delete();
            var fixture=new SaveData {Currency=50,Upgrades=new List<UpgradeEntry>{new UpgradeEntry{Id="BaseDamage",Level=1}}};
            Require(SaveSystem.TrySave(fixture)&&SaveSystem.TryLoad(out var loaded)&&loaded.Currency==50&&loaded.Upgrades[0].Level==1,"JSON round trip");
            // Recovery is dirty so the next normal save writes the sanitized values.
            var bad=new SaveData {Currency=-1,Upgrades=new List<UpgradeEntry>{new UpgradeEntry{Id="BaseDamage",Level=99}}};
            var config=AssetDatabase.LoadAssetAtPath<MetaConfig>("Assets/_Game/Data/Meta/T31VerificationConfig.asset");
            var progress=new MetaProgress(config.ToRules(),bad);
            Require(progress.Currency==0&&progress.GetLevel(UpgradeId.BaseDamage)==2&&progress.IsDirty,"repair dirty");
            return new{pass=true,corruptCases=invalid.Length,expectedWarnings=warnings,expectedErrors=errors,roundTrip=true};
        }
        finally{Application.logMessageReceived-=capture;}
    }
    public static void ClearExpectedDiagnostics()
    {
        Require(!Application.isPlaying&&SessionState.GetBool(Backup+"Active",false),"after Prepare only");
        var logs=typeof(Editor).Assembly.GetType("UnityEditor.LogEntries");
        logs.GetMethod("Clear",BindingFlags.Static|BindingFlags.Public).Invoke(null,null);
    }
    public static async Task<object> Flow()
    {
        Require(Application.isPlaying,"Play required");
        var service=UnityEngine.Object.FindFirstObjectByType<MetaService>();
        Require(service.Currency==50&&service.GetLevel(UpgradeId.BaseDamage)==1&&service.ShouldShow,"restore at boot");
        var label=service.gameObject.scene.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<TMP_Text>(true)).First(x=>x.name=="MetaCurrency");
        Require(label.text=="CURRENCY 50","menu label current value");
        Require(service.TryPurchase(UpgradeId.BaseDamage,out var failure)&&failure==PurchaseFailure.None,"purchase");
        Require(Saved().Currency==30&&Saved().Upgrades.First(x=>x.Id=="BaseDamage").Level==2,"purchase saves immediately");
        service.MarkSeen();Require(!service.ShouldShow&&Saved().TutorialSeen,"MarkSeen immediate save");
        EventManager.RaiseStartRequested();EventManager.RaiseEnemyKilled(Vector3.zero,7,false);EventManager.RaiseEnemyKilled(Vector3.one,3,true);
        Require(service.Currency==40&&Saved().Currency==30,"kill increments memory without per-kill save");
        EventManager.RaisePlayerDefeated();
        Require(GameManager.Instance.LastResult.Currency==10&&service.Currency==40&&Saved().Currency==40,"RoundEnded saves without duplicate reward");
        EventManager.RaiseMenuRequested();Require(label.text=="CURRENCY 40","late enabled label refresh");
        EventManager.RaiseStartRequested();EventManager.RaiseEnemyKilled(Vector3.zero,5,false);
        EventManager.RaisePauseRequested();EventManager.RaiseMenuRequested();
        Require(service.Currency==45&&Saved().Currency==45,"abandoned round keeps earnings");
        service.DebugAddCurrency(2);Invoke(service,"OnApplicationPause",true);
        Require(Saved().Currency==47,"background callback saves dirty progress");
        service.enabled=false;EventManager.RaiseEnemyKilled(Vector3.zero,99,false);Require(service.Currency==47,"disabled event subscription removed");
        service.enabled=true;service.enabled=false;service.enabled=true;
        EventManager.RaiseEnemyKilled(Vector3.zero,1,false);Require(service.Currency==48,"reenable subscribes once");
        Invoke(service,"OnApplicationQuit");Require(Saved().Currency==48,"quit saves");
        await Task.Delay(50);
        return new{pass=true,currency=48,level=2,tutorialSeen=true,roundResult=10,flow="purchase, mark, kills, result, abandon, background, unsubscribe, quit"};
    }
    public static object Reload()
    {
        Require(Application.isPlaying,"second Play required");
        var service=UnityEngine.Object.FindFirstObjectByType<MetaService>();
        Require(service.Currency==48&&service.GetLevel(UpgradeId.BaseDamage)==2&&!service.ShouldShow,"Play restart persistence");
        return new{pass=true,currency=service.Currency,level=service.GetLevel(UpgradeId.BaseDamage),tutorialSeen=!service.ShouldShow};
    }
    public static object Finish()
    {
        Require(!Application.isPlaying,"Stop before restoring user save");
        if(!SessionState.GetBool(Backup+"Active",false))return new{restored=false};
        foreach(var key in new[]{SaveSystem.Key,SaveSystem.Key+".Corrupt"})
        {
            if(SessionState.GetBool(Backup+key+".Exists",false))PlayerPrefs.SetString(key,SessionState.GetString(Backup+key,""));
            else PlayerPrefs.DeleteKey(key);
            SessionState.EraseString(Backup+key);SessionState.EraseBool(Backup+key+".Exists");
        }
        PlayerPrefs.Save();SessionState.EraseBool(Backup+"Active");return new{restored=true};
    }
    private static SaveData Saved(){Require(SaveSystem.TryLoad(out var data),"saved data");return data;}
    private static void Invoke(object target,string method,params object[] args)=>target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,args);
    private static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException("T31: "+message);}
}
