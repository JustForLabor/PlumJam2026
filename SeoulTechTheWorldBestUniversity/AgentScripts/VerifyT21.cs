using System;
using System.Collections.Generic;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class VerifyT21
{
    private static T Find<T>() where T:UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    private static void Check(bool value,string message){if(!value)throw new Exception(message);}
    private static TMP_Text Label(string field)=>new SerializedObject(Find<ResultScreenView>()).FindProperty(field).objectReferenceValue as TMP_Text;
    private static Button Button(string name)=>GameObject.Find(name).GetComponent<Button>();
    private static void Click(string name)
    {
        Canvas.ForceUpdateCanvases();var button=Button(name);var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
        foreach(var corner in corners)Check(corner.x>=-.5f&&corner.x<=Screen.width+.5f&&corner.y>=-.5f&&corner.y<=Screen.height+.5f,"bounds "+name);
        var p=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=(corners[0]+corners[2])*.5f};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(p,hits);
        Check(hits.Count>0&&ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)==button.gameObject,"raycast "+name);
        ExecuteEvents.Execute(button.gameObject,p,ExecuteEvents.pointerClickHandler);
    }
    public static object Menu()
    {
        Check(GameManager.Instance.State==GameState.Menu,"Boot -> Menu");Check(Find<UIScreenRouter>().Current==UiScreen.Menu,"Menu visible");
        int requests=0;Action h=()=>requests++;EventManager.StartRequested+=h;
        try {Click("GuideButton");Check(requests==0,"guide never starts round");Click("StartButton");Check(requests==1,"one start request");}
        finally{EventManager.StartRequested-=h;}
        Check(GameManager.Instance.State==GameState.Playing,"Menu -> Playing");
        EventManager.RaiseWaveStarted(3,false);EventManager.RaiseEnemyKilled(Vector3.zero,5,false);EventManager.RaiseEnemyKilled(Vector3.zero,7,false);
        return new{success=true,frame=Time.frameCount,width=Screen.width,height=Screen.height};
    }
    public static object Finish()
    {
        EventManager.RaisePlayerDefeated();var result=GameManager.Instance.LastResult;
        Check(result.Wave==3&&result.Kills==2&&result.Currency==12&&result.Seconds>0,"RoundStats result");
        Check(Find<UIScreenRouter>().Current==UiScreen.Result,"GameOver hides HUD");Match(result);
        return new{success=true,wave=result.Wave,kills=result.Kills,currency=result.Currency,seconds=result.Seconds,duration=Label("duration").text,frame=Time.frameCount};
    }
    private static void Match(RoundResult r)
    {
        Check(Label("wave").text==r.Wave.ToString()&&Label("kills").text==NumberFormat.Compact(r.Kills)&&Label("currency").text==NumberFormat.Compact(r.Currency)&&Label("duration").text==UiFormat.Duration(r.Seconds),"four result labels");
    }
    public static object RoutesAndCache()
    {
        var view=Find<ResultScreenView>();view.enabled=false;Label("wave").text="stale";view.enabled=true;Match(GameManager.Instance.LastResult);
        // Both delivery orders work independently of the manager's normal StateChanged -> RoundEnded order.
        var first=new RoundResult(9,21,40,90);
        EventManager.RaiseStateChanged(GameState.GameOver,GameState.Playing);EventManager.RaiseRoundEnded(first);EventManager.RaiseStateChanged(GameState.Playing,GameState.GameOver);Match(first);
        var second=new RoundResult(2,1,6,61.8f);
        EventManager.RaiseStateChanged(GameState.GameOver,GameState.Playing);EventManager.RaiseStateChanged(GameState.Playing,GameState.GameOver);EventManager.RaiseRoundEnded(second);Match(second);
        // Repeated subscriptions must not duplicate button requests.
        var menu=Find<MenuScreenView>();menu.enabled=false;menu.enabled=true;
        Click("ResultRestartButton");Check(GameManager.Instance.State==GameState.Playing,"result restart");
        var router=Find<UIScreenRouter>();router.enabled=false;EventManager.RaisePauseRequested();router.enabled=true;
        Check(router.Current==(UiScreen.Hud|UiScreen.Pause),"reenabled router reads current state");EventManager.RaiseResumeRequested();
        EventManager.RaiseWaveStarted(1,false);EventManager.RaiseEnemyKilled(Vector3.zero,2,false);EventManager.RaisePlayerDefeated();
        Check(GameManager.Instance.LastResult.Wave==1&&GameManager.Instance.LastResult.Kills==1&&GameManager.Instance.LastResult.Currency==2,"new round resets stats");Match(GameManager.Instance.LastResult);
        Click("ResultMenuButton");Check(GameManager.Instance.State==GameState.Menu,"result menu");Click("GuideButton");Click("StartButton");
        int ended=0;Action<RoundResult> count=r=>ended++;EventManager.RoundEnded+=count;
        try{EventManager.RaisePauseRequested();Click("MenuButton");Check(GameManager.Instance.State==GameState.Menu&&ended==0&&Time.timeScale==1f,"paused menu abandons without result");}
        finally{EventManager.RoundEnded-=count;}
        return new{success=true,width=Screen.width,height=Screen.height,frame=Time.frameCount};
    }
    public static object PreviewResult()
    {
        if(GameManager.Instance.State==GameState.GameOver)Click("ResultMenuButton");
        if(GameManager.Instance.State==GameState.Menu)Click("StartButton");
        EventManager.RaiseWaveStarted(3,false);EventManager.RaiseEnemyKilled(Vector3.zero,12,false);EventManager.RaisePlayerDefeated();
        Find<ResultScreenView>().Show(new RoundResult(3,12,120,90));return new{success=true};
    }
    public static string ClearConsole()
    {typeof(EditorWindow).Assembly.GetType("UnityEditor.LogEntries").GetMethod("Clear").Invoke(null,null);return "Console cleared before final run.";}
}
