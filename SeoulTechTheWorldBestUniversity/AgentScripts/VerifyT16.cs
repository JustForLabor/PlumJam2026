using System;
using System.Collections.Generic;
using System.Reflection;
using Game.Core;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class VerifyT16
{
    private static T Find<T>() where T:UnityEngine.Object => UnityEngine.Object.FindFirstObjectByType<T>();
    private static T Field<T>(UnityEngine.Object owner,string field) where T:UnityEngine.Object => new SerializedObject(owner).FindProperty(field).objectReferenceValue as T;
    private static void Check(bool value,string message){if(!value)throw new Exception(message);}
    public static object Views()
    {
        Check(Application.isPlaying,"Play required");var router=Find<UIScreenRouter>();
        var heart=Find<HeartBarView>();var container=Field<Transform>(heart,"container");
        EventManager.RaiseHealthChanged(3,5);Check(container.childCount==5,"five hearts");
        var images=container.GetComponentsInChildren<Image>();Check(images[0].color!=images[4].color,"empty heart tint");
        EventManager.RaiseHealthChanged(4,5);Check(container.childCount==5,"heart count reuses images");
        var loaded=Find<LoadedPowerView>();var label=Field<TMP_Text>(loaded,"label");var empty=Field<GameObject>(loaded,"emptyGridIcon");var formula=Find<FakePowerFormula>();
        formula.SetBase(1);EventManager.RaiseLoadedLevelChanged(0);Check(!label.enabled&&empty.activeSelf,"empty loaded level");
        for(int level=1;level<=7;level++){EventManager.RaiseLoadedLevelChanged(level);Check(label.text==NumberFormat.Compact(1<<(level-1)),"level "+level);}
        formula.SetBase(2);Check(label.text=="128","formula change recomputes cached level");
        var wave=Find<WaveLabelView>();var waveLabel=Field<TMP_Text>(wave,"label");EventManager.RaiseWaveStarted(5,true);Check(waveLabel.text=="BOSS WAVE 5","boss wave integer label");
        var queue=Find<MissileQueueView>();EventManager.RaiseMissileQueueChanged(0);Check(queue.GetComponent<CanvasGroup>().alpha==0,"zero queue hidden");
        EventManager.RaiseMissileQueueChanged(2);Check(queue.GetComponent<CanvasGroup>().alpha==1&&Field<TMP_Text>(queue,"label").text=="대기 2","queue shown");
        var fire=Find<FireNowButtonView>();var button=Field<Button>(fire,"button");EventManager.RaiseFireNowAvailabilityChanged(false);Check(!button.interactable,"availability false");EventManager.RaiseFireNowAvailabilityChanged(true);Check(button.interactable,"availability true");
        foreach(var state in new[]{GameState.Menu,GameState.Playing,GameState.Paused,GameState.GameOver})
        {
            EventManager.RaiseStateChanged(GameState.Boot,state);Check(router.Current==UiScreenRules.Resolve(state),"screen mapping "+state);
            foreach(var panel in UnityEngine.Object.FindObjectsByType<UIScreenPanel>(FindObjectsSortMode.None))
                Check(panel.IsVisible==((router.Current&panel.Screen)!=0)&&panel.gameObject.activeSelf,"CanvasGroup panel visibility");
        }
        // Events still update while the HUD is hidden, and RoundStarted does not overwrite owner values.
        EventManager.RaiseLoadedLevelChanged(4);EventManager.RaiseHealthChanged(2,5);EventManager.RaiseRoundStarted();
        Check(loaded.Level==4&&label.text=="16","hidden HUD preserves subscriptions and ignores RoundStarted");
        EventManager.RaiseStateChanged(GameState.GameOver,GameState.Playing);
        int clicks=0;Action fireRequest=()=>clicks++;EventManager.FireNowRequested+=fireRequest;
        try{button.onClick.Invoke();Check(clicks==1,"button emits one request");}
        finally{EventManager.FireNowRequested-=fireRequest;}
        EventManager.RaiseMisfired();Check(Field<Graphic>(fire,"flashTarget").color!=Color.white,"misfire flash differs from base color");
        Check(Find<EventSystem>()!=null&&UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsSortMode.None).Length==1,"one EventSystem");
        EventManager.RaiseHealthChanged(3,5);EventManager.RaiseWaveStarted(3,false);EventManager.RaiseLoadedLevelChanged(5);formula.SetBase(1);
        return new{success=true,checks=22,frame=Time.frameCount};
    }
    public static object GaugePaused()
    {
        Time.timeScale=0f;EventManager.RaiseFireTimerReset(3f);
        var image=Field<Image>(Find<FireGaugeView>(),"fill");Check(image.fillAmount==1f,"gauge reset full");
        return new{success=true,frame=Time.frameCount,remaining01=image.fillAmount};
    }
    public static object GaugeResume()
    {
        var image=Field<Image>(Find<FireGaugeView>(),"fill");Check(image.fillAmount==1f,"scaled gauge frozen across paused frames");
        Time.timeScale=1f;EventManager.RaiseFireTimerReset(3f);SessionState.SetInt("PlumJam.T16.GaugeFrame",Time.frameCount);
        return new{success=true,frame=Time.frameCount};
    }
    public static object GaugeExpired()
    {
        var image=Field<Image>(Find<FireGaugeView>(),"fill");Check(image.fillAmount==0f,"3 second gauge expires");
        var fire=Find<FireNowButtonView>();Check(Field<Graphic>(fire,"flashTarget").color==Color.white,"misfire flash restored");
        return new{success=true,frame=Time.frameCount};
    }
    public static object BoundsAndClicks()
    {
        Canvas.ForceUpdateCanvases();EventManager.RaiseStateChanged(GameState.Menu,GameState.Playing);
        var points=new List<string>();int requests=0;Action f=()=>requests++;Action<int>s=slot=>requests++;Action p=()=>requests++;
        EventManager.FireNowRequested+=f;EventManager.SkillRequested+=s;EventManager.PauseRequested+=p;
        try
        {
            foreach(var action in UnityEngine.Object.FindObjectsByType<UiActionButton>(FindObjectsSortMode.None))
            {
                if(action.Action!=UiAction.FireNow&&action.Action!=UiAction.Skill&&action.Action!=UiAction.Pause)continue;
                var rect=(RectTransform)action.transform;var corners=new Vector3[4];rect.GetWorldCorners(corners);
                foreach(var corner in corners)Check(corner.x>=-0.5f&&corner.x<=Screen.width+0.5f&&corner.y>=-0.5f&&corner.y<=Screen.height+0.5f,"button bounds "+action.name);
                var pointer=new PointerEventData(EventSystem.current){position=(corners[0]+corners[2])*0.5f};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                Check(hits.Count>0,"button raycast "+action.name);var clickTarget=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);Check(clickTarget==action.gameObject,"topmost button hit "+action.name);
                ExecuteEvents.Execute(clickTarget,pointer,ExecuteEvents.pointerClickHandler);points.Add(action.name);
            }
            Check(requests==4,"four HUD requests");
            EventManager.RaiseStateChanged(GameState.Playing,GameState.Paused);
            foreach(var action in UnityEngine.Object.FindObjectsByType<UiActionButton>(FindObjectsSortMode.None))
            {
                if(action.Action!=UiAction.Resume&&action.Action!=UiAction.Restart&&action.Action!=UiAction.Menu)continue;
                var corners=new Vector3[4];((RectTransform)action.transform).GetWorldCorners(corners);
                foreach(var corner in corners)Check(corner.x>=-0.5f&&corner.x<=Screen.width+0.5f&&corner.y>=-0.5f&&corner.y<=Screen.height+0.5f,"pause bounds "+action.name);
            }
            EventManager.RaiseStateChanged(GameState.Paused,GameState.Playing);
            return new{success=true,width=Screen.width,height=Screen.height,buttons=points,requests,frame=Time.frameCount};
        }
        finally{EventManager.FireNowRequested-=f;EventManager.SkillRequested-=s;EventManager.PauseRequested-=p;}
    }
    public static object PauseAndSubscriptions()
    {
        EventManager.RaiseStateChanged(GameState.Playing,GameState.Paused);Canvas.ForceUpdateCanvases();
        int requests=0;Action resume=()=>requests++;Action restart=()=>requests++;Action menu=()=>requests++;
        EventManager.ResumeRequested+=resume;EventManager.RestartRequested+=restart;EventManager.MenuRequested+=menu;
        try
        {
            foreach(var action in UnityEngine.Object.FindObjectsByType<UiActionButton>(FindObjectsSortMode.None))
            {
                if(action.Action!=UiAction.Resume&&action.Action!=UiAction.Restart&&action.Action!=UiAction.Menu)continue;
                var corners=new Vector3[4];((RectTransform)action.transform).GetWorldCorners(corners);
                var pointer=new PointerEventData(EventSystem.current){position=(corners[0]+corners[2])*0.5f};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(pointer,hits);
                Check(hits.Count>0,"pause raycast");var target=ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);Check(target==action.gameObject,"pause topmost click");ExecuteEvents.Execute(target,pointer,ExecuteEvents.pointerClickHandler);
            }
            Check(requests==3,"three pause requests");
            var fire=Field<Button>(Find<FireNowButtonView>(),"button");var cornersFire=new Vector3[4];((RectTransform)fire.transform).GetWorldCorners(cornersFire);
            var behind=new PointerEventData(EventSystem.current){position=(cornersFire[0]+cornersFire[2])*0.5f};var results=new List<RaycastResult>();EventSystem.current.RaycastAll(behind,results);
            Check(results.Count>0&&ExecuteEvents.GetEventHandler<IPointerClickHandler>(results[0].gameObject)!=fire.gameObject,"pause backdrop blocks HUD touch");
            var loaded=Find<LoadedPowerView>();loaded.enabled=false;int old=loaded.Level;EventManager.RaiseLoadedLevelChanged(6);Check(loaded.Level==old,"OnDisable unsubscribes");loaded.enabled=true;EventManager.RaiseLoadedLevelChanged(5);Check(loaded.Level==5,"OnEnable subscribes once");
            return new{success=true,requests,frame=Time.frameCount};
        }
        finally{EventManager.ResumeRequested-=resume;EventManager.RestartRequested-=restart;EventManager.MenuRequested-=menu;}
    }
}
