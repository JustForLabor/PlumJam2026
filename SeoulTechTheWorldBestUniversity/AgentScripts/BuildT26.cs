using System;
using Game.Core;
using Game.Feedback;
using Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BuildT26
{
    public static object Run()
    {
        const string prefabPath="Assets/_Game/Prefabs/UI/UIRoot.prefab";
        var root=PrefabUtility.LoadPrefabContents(prefabPath);
        int clicks=0;
        try
        {
            if(root.GetComponent<BgmStateRelay>()==null)root.AddComponent<BgmStateRelay>();
            foreach(var button in root.GetComponentsInChildren<Button>(true))
            {
                var action=button.GetComponent<UiActionButton>();
                // Fire/skills already have gameplay sounds; menus and pause controls get UI clicks.
                if(action!=null&&(action.Action==UiAction.FireNow||action.Action==UiAction.Skill))continue;
                if(button.GetComponent<UiClickSound>()==null)button.gameObject.AddComponent<UiClickSound>();
                clicks++;
            }
            PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        var previous=SceneManager.GetActiveScene();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Scene_goes00_T21.unity",OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            // The personal scene proves B's public API without changing B's Feedback prefab.
            var audioGo=new GameObject("AudioManager");audioGo.SetActive(false);
            var audio=audioGo.AddComponent<AudioManager>();
            var serialized=new SerializedObject(audio);
            serialized.FindProperty("sfxLibrary").objectReferenceValue=AssetDatabase.LoadAssetAtPath<SfxLibrary>("Assets/_Game/Data/Feedback/SfxLibrary.asset");
            var bgms=serialized.FindProperty("bgms");bgms.arraySize=2;
            string[] names={"MenuBgm","BattleBgm"};
            for(int i=0;i<2;i++)
            {
                var entry=bgms.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("id").intValue=i+1;
                entry.FindPropertyRelative("clip").objectReferenceValue=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Art/T26/Audio/"+names[i]+".wav");
                entry.FindPropertyRelative("volume").floatValue=.65f;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();audioGo.SetActive(true);
            var listenerGo=new GameObject("AudioListener");listenerGo.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/Scene_goes00_T26.unity");
        }
        finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();return new{success=true,uiClickButtons=clicks};
    }
}
