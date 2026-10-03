using System;
using System.IO;
using Game.Layout;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BuildT16
{
    private static PlumJamArtTheme theme;
    public static object Run()
    {
        theme=AssetDatabase.LoadAssetAtPath<PlumJamArtTheme>("Assets/_Game/Data/UI/T05ArtTheme.asset");
        if(theme==null)throw new Exception("T05 prerequisite missing.");
        Directory.CreateDirectory("Assets/_Game/Prefabs/UI");Directory.CreateDirectory("Assets/Scenes");
        var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(scene);
        try
        {
        var root=Rect("UIRoot",null);root.gameObject.SetActive(false);
        root.gameObject.AddComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        root.gameObject.AddComponent<CanvasScaler>();root.gameObject.AddComponent<ColumnCanvasScaler>();root.gameObject.AddComponent<GraphicRaycaster>();
        var router=root.gameObject.AddComponent<UIScreenRouter>();
        var eventSystem=new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));eventSystem.transform.SetParent(root,false);
        var hud=Panel("Hud",root,UiScreen.Hud);
        var top=Region("TopBar",hud.transform,LayoutRegion.Hud);ImageOn(top,"TileDark",new Color(0.05f,0.05f,0.05f,0.96f));
        var hearts=Place("Hearts",top,new Vector2(0f,0.5f),new Vector2(24,0),new Vector2(300,64));hearts.pivot=new Vector2(0,0.5f);
        var horizontal=hearts.gameObject.AddComponent<HorizontalLayoutGroup>();horizontal.spacing=10;horizontal.childControlWidth=false;horizontal.childControlHeight=false;horizontal.childForceExpandWidth=false;horizontal.childForceExpandHeight=false;horizontal.childAlignment=TextAnchor.MiddleLeft;
        var heartTemplate=Place("HeartTemplate",root,Vector2.zero,Vector2.zero,new Vector2(48,48));var heartImage=ImageOn(heartTemplate,"Heart",theme.Accent);heartTemplate.gameObject.SetActive(false);
        var heartView=hearts.gameObject.AddComponent<HeartBarView>();Ref(heartView,"heartPrefab",heartImage);Ref(heartView,"container",hearts);Ref(heartView,"full",Sprite("Heart"));Ref(heartView,"empty",Sprite("Heart"));
        var wave=Label("WaveLabel",top,new Vector2(0.5f,0.5f),Vector2.zero,new Vector2(430,64),"WAVE 1",34,false);
        var waveView=wave.gameObject.AddComponent<WaveLabelView>();Ref(waveView,"label",wave);
        var pause=Button("PauseButton",top,new Vector2(1,0.5f),new Vector2(-76,0),new Vector2(88,88),"TileDark",UiAction.Pause);
        var pauseIcon=Place("PauseIcon",pause.transform,new Vector2(0.5f,0.5f),Vector2.zero,new Vector2(42,42));ImageOn(pauseIcon,"Pause",theme.Text);
        var action=Region("ActionBar",hud.transform,LayoutRegion.ActionBar);ImageOn(action,"TileDark",new Color(0.05f,0.05f,0.05f,0.97f));
        var fire=Button("FireNowButton",action,new Vector2(0.5f,0.5f),Vector2.zero,new Vector2(660,136),"TileRed",UiAction.FireNow);
        Label("FireCaption",fire.transform,new Vector2(0.5f,0.5f),new Vector2(0,36),new Vector2(560,40),"즉시 발사",26,true);
        var power=Label("LoadedPower",fire.transform,new Vector2(0.5f,0.5f),new Vector2(0,-18),new Vector2(550,76),"16",52,false);
        var empty=Place("EmptyGrid",fire.transform,new Vector2(0.5f,0.5f),new Vector2(0,-18),new Vector2(38,38));ImageOn(empty,"Plus",theme.Text);
        var loaded=power.gameObject.AddComponent<LoadedPowerView>();Ref(loaded,"label",power);Ref(loaded,"emptyGridIcon",empty.gameObject);
        var gaugeRect=Place("FireGauge",fire.transform,new Vector2(0.5f,0.5f),Vector2.zero,new Vector2(674,150));var gauge=ImageOn(gaugeRect,"TileFrame",theme.Text);gauge.type=Image.Type.Filled;gauge.fillMethod=Image.FillMethod.Radial360;gauge.fillAmount=0;
        var gaugeView=gaugeRect.gameObject.AddComponent<FireGaugeView>();Ref(gaugeView,"fill",gauge);
        var fireView=fire.gameObject.AddComponent<FireNowButtonView>();Ref(fireView,"button",fire);Ref(fireView,"flashTarget",fire.targetGraphic);
        var fireSettings=new SerializedObject(fireView);fireSettings.FindProperty("flashColor").colorValue=new Color(0.35f,0.35f,0.35f,1f);fireSettings.ApplyModifiedPropertiesWithoutUndo();
        Skill(action,0,new Vector2(0,0.5f),new Vector2(96,0),"SkillBurst");Skill(action,1,new Vector2(1,0.5f),new Vector2(-96,0),"SkillPierce");
        var queue=Label("MissileQueue",action,new Vector2(0.5f,1),new Vector2(0,-16),new Vector2(240,28),"",20,true);
        var queueView=queue.gameObject.AddComponent<MissileQueueView>();Ref(queueView,"label",queue);
        var pausePanel=Panel("PauseScreen",root,UiScreen.Pause);
        var blocker=ImageOn((RectTransform)pausePanel.transform,"TileDark",new Color(0,0,0,0.88f));blocker.raycastTarget=true;
        var content=Region("PauseContent",pausePanel.transform,LayoutRegion.Column);
        Label("PauseTitle",content,new Vector2(0.5f,0.5f),new Vector2(0,250),new Vector2(850,110),"일시정지",64,true);
        PauseChoice(content,"ResumeButton",160,"이어하기",UiAction.Resume);
        PauseChoice(content,"RestartButton",0,"다시 시작",UiAction.Restart);
        PauseChoice(content,"MenuButton",-160,"메뉴",UiAction.Menu);
        var serialized=new SerializedObject(router);var panels=serialized.FindProperty("panels");panels.arraySize=2;panels.GetArrayElementAtIndex(0).objectReferenceValue=hud;panels.GetArrayElementAtIndex(1).objectReferenceValue=pausePanel;serialized.ApplyModifiedPropertiesWithoutUndo();
        const string prefabPath="Assets/_Game/Prefabs/UI/UIRoot.prefab";
        root.gameObject.SetActive(true);var prefab=PrefabUtility.SaveAsPrefabAsset(root.gameObject,prefabPath);UnityEngine.Object.DestroyImmediate(root.gameObject);
        var layout=new GameObject("Layout");layout.SetActive(false);var screen=layout.AddComponent<ScreenLayout>();Ref(screen,"spec",AssetDatabase.LoadAssetAtPath<LayoutSpecAsset>("Assets/_Game/Data/Layout/LayoutSpec.asset"));layout.SetActive(true);
        var cameraGo=new GameObject("BackgroundCamera");var camera=cameraGo.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=theme.Background;cameraGo.transform.position=new Vector3(0,0,-10);
        var sceneRoot=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);sceneRoot.SetActive(false);
        var debug=new GameObject("HUD Debug");debug.SetActive(false);var formula=debug.AddComponent<FakePowerFormula>();var driver=debug.AddComponent<DebugEventPanel>();Ref(driver,"formula",formula);
        Ref(sceneRoot.GetComponentInChildren<LoadedPowerView>(true),"powerFormula.target",formula);
        var hintRoot=Rect("DebugHintCanvas",null);var hintCanvas=hintRoot.gameObject.AddComponent<Canvas>();hintCanvas.renderMode=RenderMode.ScreenSpaceOverlay;hintCanvas.sortingOrder=10;
        hintRoot.gameObject.AddComponent<CanvasScaler>();hintRoot.gameObject.AddComponent<ColumnCanvasScaler>();
        var hint=Label("DebugHint",hintRoot,new Vector2(0.5f,0.5f),Vector2.zero,new Vector2(800,500),"",30,true);hint.color=theme.Muted;Ref(driver,"hint",hint);
        sceneRoot.SetActive(true);debug.SetActive(true);
        const string scenePath="Assets/Scenes/Scene_goes00_T16.unity";
        EditorSceneManager.SaveScene(scene,scenePath);EditorSceneManager.CloseScene(scene,true);if(previous.IsValid())SceneManager.SetActiveScene(previous);
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();return new{success=true,prefab=prefabPath,scene=scenePath};
        }
        finally
        {
            if(scene.IsValid()&&scene.isLoaded)EditorSceneManager.CloseScene(scene,true);
            if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);
        }
    }
    private static void Skill(Transform parent,int slot,Vector2 anchor,Vector2 position,string icon)
    {
        var button=Button("SkillButton"+slot,parent,anchor,position,new Vector2(140,136),"TileDark",UiAction.Skill);var action=button.GetComponent<UiActionButton>();Int(action,"slot",slot);
        var image=Place("SkillIcon",button.transform,new Vector2(0.5f,0.5f),new Vector2(0,16),new Vector2(60,60));ImageOn(image,icon,theme.Text);
        Label("SkillCaption",button.transform,new Vector2(0.5f,0.5f),new Vector2(0,-40),new Vector2(130,32),"스킬 "+(slot+1),20,true);
        var fill=ImageOn(Place("SkillCooldown",button.transform,new Vector2(0.5f,0.5f),Vector2.zero,new Vector2(140,136)),"TileDark",new Color(0,0,0,0.6f));fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Radial360;fill.fillAmount=0;
        var view=button.gameObject.AddComponent<SkillButtonView>();Int(view,"slot",slot);Ref(view,"cooldownFill",fill);
    }
    private static void PauseChoice(Transform parent,string name,float y,string text,UiAction action)
    {
        var button=Button(name,parent,new Vector2(0.5f,0.5f),new Vector2(0,y-80),new Vector2(660,120),action==UiAction.Resume?"TileRed":"TileDark",action);
        Label(name+"Text",button.transform,new Vector2(0.5f,0.5f),Vector2.zero,new Vector2(610,100),text,38,true);
    }
    private static UIScreenPanel Panel(string name,Transform parent,UiScreen screen)
    {
        var rect=Rect(name,parent);var panel=rect.gameObject.AddComponent<UIScreenPanel>();Int(panel,"screen",(int)screen);return panel;
    }
    private static RectTransform Region(string name,Transform parent,LayoutRegion region)
    {
        var rect=Rect(name,parent);var anchor=rect.gameObject.AddComponent<UIRegionAnchor>();Int(anchor,"region",(int)region);return rect;
    }
    private static RectTransform Rect(string name,Transform parent)
    {
        var go=new GameObject(name,typeof(RectTransform));var rect=(RectTransform)go.transform;if(parent!=null)rect.SetParent(parent,false);
        rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;
    }
    private static RectTransform Place(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size)
    {var rect=Rect(name,parent);rect.anchorMin=rect.anchorMax=anchor;rect.anchoredPosition=position;rect.sizeDelta=size;return rect;}
    private static Sprite Sprite(string key)
    {
        foreach(var entry in theme.Sprites)if(entry.Key==key)return entry.Sprite;
        throw new Exception("T05 sprite missing: "+key);
    }
    private static Image ImageOn(RectTransform rect,string key,Color color)
    {var image=rect.gameObject.AddComponent<Image>();image.sprite=Sprite(key);image.color=color;image.raycastTarget=false;return image;}
    private static TMP_Text Label(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size,string text,float fontSize,bool korean)
    {
        var label=Place(name,parent,anchor,position,size).gameObject.AddComponent<TextMeshProUGUI>();label.font=korean?theme.KoreanFont:theme.DisplayFont;label.fontSize=fontSize;label.alignment=TextAlignmentOptions.Center;label.color=theme.Text;label.text=text;label.raycastTarget=false;return label;
    }
    private static Button Button(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size,string key,UiAction action)
    {
        var rect=Place(name,parent,anchor,position,size);var image=ImageOn(rect,key,Color.white);image.raycastTarget=true;image.type=Image.Type.Sliced;
        var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;
        var behavior=rect.gameObject.AddComponent<UiActionButton>();Int(behavior,"action",(int)action);return button;
    }
    private static void Ref(UnityEngine.Object target,string name,UnityEngine.Object value){var s=new SerializedObject(target);var p=s.FindProperty(name);if(p==null)throw new Exception("Missing field "+name);p.objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void Int(UnityEngine.Object target,string name,int value){var s=new SerializedObject(target);s.FindProperty(name).intValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
}
