using System;
using System.Reflection;
using UnityEditor;

public static class T16GameView
{
    private static readonly Assembly Assembly=typeof(EditorWindow).Assembly;
    public static string Portrait16()=>Set(540,960);
    public static string Portrait20()=>Set(540,1200);
    private static string Set(int width,int height)
    {
        var viewType=Assembly.GetType("UnityEditor.GameView");var view=EditorWindow.GetWindow(viewType);
        var index=viewType.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
        if(!SessionState.GetBool("PlumJam.T16.ViewSaved",false))
        {SessionState.SetInt("PlumJam.T16.OriginalView",(int)index.GetValue(view));SessionState.SetBool("PlumJam.T16.ViewSaved",true);}
        var sizesType=Assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);var sizes=singleton.GetProperty("instance",BindingFlags.Static|BindingFlags.Public).GetValue(null);
        var group=sizesType.GetProperty("currentGroup",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(sizes);
        var groupType=group.GetType();var sizeType=Assembly.GetType("UnityEditor.GameViewSize");var kindType=Assembly.GetType("UnityEditor.GameViewSizeType");
        int builtin=(int)groupType.GetMethod("GetBuiltinCount").Invoke(group,null);int custom=(int)groupType.GetMethod("GetCustomCount").Invoke(group,null);
        var size=Activator.CreateInstance(sizeType,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new object[]{Enum.Parse(kindType,"FixedResolution"),width,height,"PlumJam T16 proof"},null);
        groupType.GetMethod("AddCustomSize").Invoke(group,new[]{size});index.SetValue(view,builtin+custom);view.Repaint();
        return "Game view set to "+width+"x"+height;
    }
    public static string Restore()
    {
        bool saved=SessionState.GetBool("PlumJam.T16.ViewSaved",false);
        var viewType=Assembly.GetType("UnityEditor.GameView");var view=EditorWindow.GetWindow(viewType);
        if(saved)viewType.GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(view,SessionState.GetInt("PlumJam.T16.OriginalView",0));
        var sizesType=Assembly.GetType("UnityEditor.GameViewSizes");var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes=singleton.GetProperty("instance",BindingFlags.Static|BindingFlags.Public).GetValue(null);var group=sizesType.GetProperty("currentGroup",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(sizes);
        var groupType=group.GetType();int builtin=(int)groupType.GetMethod("GetBuiltinCount").Invoke(group,null);int custom=(int)groupType.GetMethod("GetCustomCount").Invoke(group,null);
        var texts=(string[])groupType.GetMethod("GetDisplayTexts").Invoke(group,null);
        for(int i=custom-1;i>=0;i--)if(texts[builtin+i].Contains("PlumJam T16 proof"))groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{builtin+i});
        SessionState.SetBool("PlumJam.T16.ViewSaved",false);view.Repaint();return "Original Game view restored.";
    }
}
