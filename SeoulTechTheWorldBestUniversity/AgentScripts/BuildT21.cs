using System;
using Game.Core;
using Game.Layout;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public static class BuildT21
{
    private static PlumJamArtTheme theme;
    public static object Run()
    {
        theme=AssetDatabase.LoadAssetAtPath<PlumJamArtTheme>("Assets/_Game/Data/UI/T05ArtTheme.asset");
        const string path="Assets/_Game/Prefabs/UI/UIRoot.prefab";
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach (var name in new[] { "MenuScreen", "ResultScreen" })
            {
                var old=root.transform.Find(name);if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            var menu=MakePanel("MenuScreen",root.transform,UiScreen.Menu);
            var content=Region("MenuContent",menu.transform,LayoutRegion.Column);
            Label("Title",content,new Vector2(.5f,.5f),new Vector2(0,280),new Vector2(900,150),"PLUM JAM",82,false);
            Label("Subtitle",content,new Vector2(.5f,.5f),new Vector2(0,140),new Vector2(850,80),"합치고 발사하고 살아남으세요",32,true);
            var start=Choice(content,"StartButton",-10,"시작",UiAction.FireNow,true);
            var guide=Choice(content,"GuideButton",-170,"조작 안내",UiAction.FireNow,true);
            var view=menu.gameObject.AddComponent<MenuScreenView>();Ref(view,"startButton",start);Ref(view,"guideButton",guide);
            var result=MakePanel("ResultScreen",root.transform,UiScreen.Result);
            var rc=Region("ResultContent",result.transform,LayoutRegion.Column);
            Label("ResultTitle",rc,new Vector2(.5f,.5f),new Vector2(0,450),new Vector2(900,110),"라운드 결과",62,true);
            var rv=result.gameObject.AddComponent<ResultScreenView>();
            string[] names={"wave","kills","currency","duration"};string[] captions={"도달 웨이브","처치 수","획득 재화","플레이 시간"};
            for(int i=0;i<4;i++)
            {
                float y=290-i*115;
                Label(names[i]+"Caption",rc,new Vector2(.5f,.5f),new Vector2(-220,y),new Vector2(450,85),captions[i],34,true);
                var value=Label(names[i]+"Value",rc,new Vector2(.5f,.5f),new Vector2(235,y),new Vector2(380,85),i==3?"0:00":"0",46,false);Ref(rv,names[i],value);
            }
            Choice(rc,"ResultRestartButton",-260,"다시 시작",UiAction.Restart,false);
            Choice(rc,"ResultMenuButton",-420,"메뉴",UiAction.Menu,false);
            var router=root.GetComponent<UIScreenRouter>();var s=new SerializedObject(router);var panels=s.FindProperty("panels");
            var all=root.GetComponentsInChildren<UIScreenPanel>(true);panels.arraySize=all.Length;for(int i=0;i<all.Length;i++)panels.GetArrayElementAtIndex(i).objectReferenceValue=all[i];s.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally {PrefabUtility.UnloadPrefabContents(root);}
        var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene("Assets/Scenes/Scene_goes00_T16.unity",OpenSceneMode.Additive);SceneManager.SetActiveScene(scene);
        try
        {
            foreach(var go in scene.GetRootGameObjects())
            {
                if(go.name=="DebugHintCanvas"){UnityEngine.Object.DestroyImmediate(go);continue;}
                var driver=go.GetComponent<DebugEventPanel>();if(driver!=null)UnityEngine.Object.DestroyImmediate(driver);
            }
            new GameObject("GameManager").AddComponent<GameManager>();
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Scene_goes00_T21.unity");
        }
        finally {EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);}
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();return new {success=true,panels=4};
    }
    private static UIScreenPanel MakePanel(string name,Transform parent,UiScreen screen)
    {
        var rect=Rect(name,parent);var panel=rect.gameObject.AddComponent<UIScreenPanel>();Int(panel,"screen",(int)screen);
        var blocker=ImageOn(rect,"TileDark",new Color(.015f,.015f,.015f,1));blocker.raycastTarget=true;return panel;
    }
    private static Button Choice(Transform parent,string name,float y,string text,UiAction action,bool menu)
    {
        var button=Button(name,parent,new Vector2(.5f,.5f),new Vector2(0,y),new Vector2(660,120),name=="StartButton"||action==UiAction.Restart?"TileRed":"TileDark",action);
        if(menu)UnityEngine.Object.DestroyImmediate(button.GetComponent<UiActionButton>());
        Label(name+"Text",button.transform,new Vector2(.5f,.5f),Vector2.zero,new Vector2(610,100),text,38,true);return button;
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
