using System;
using Game.Core;
using Game.Enemies;
using Game.Enemies.Debugging;
using Game.Layout;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildT14
{
    public static object Run()
    {
        var wave=ScriptableObject.CreateInstance<WaveData>();
        string dataPath="Assets/_Game/Data/Enemies/WaveDefault.asset";
        var existing=AssetDatabase.LoadAssetAtPath<WaveData>(dataPath);
        if(existing!=null){UnityEngine.Object.DestroyImmediate(wave);wave=existing;}else AssetDatabase.CreateAsset(wave,dataPath);
        wave.Normals=new[]{AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Game/Data/Enemies/NormalEnemy.asset")}; EditorUtility.SetDirty(wave);
        const string path="Assets/Scenes/Scene_goes00_T14.unity";
        const string oldPath="Assets/_Game/Scenes/Scene_goes00_T14.unity";
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(oldPath)!=null&&AssetDatabase.LoadAssetAtPath<SceneAsset>(path)==null)
        {string error=AssetDatabase.MoveAsset(oldPath,path);if(error.Length!=0)throw new InvalidOperationException(error);}
        var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.OpenScene("Assets/_Game/Scenes/Scene_goes00_T11.unity",OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
        GameObject root=null;PlayfieldBounds field=null;
        foreach(var go in scene.GetRootGameObjects()) {if(go.GetComponent<EnemyRegistry>()!=null)root=go;if(go.GetComponent<PlayfieldBounds>()!=null)field=go.GetComponent<PlayfieldBounds>();}
        root.SetActive(false);root.name="Enemies";UnityEngine.Object.DestroyImmediate(root.GetComponent<EnemyTaskDemo>());
        var registry=root.GetComponent<EnemyRegistry>();var poolRoot=new GameObject("Enemy Pool");poolRoot.transform.SetParent(root.transform,false);
        var spawner=root.AddComponent<EnemySpawner>();Set(spawner,"playfield.target",field);Set(spawner,"registry",registry);Set(spawner,"waveData",wave);Set(spawner,"poolRoot",poolRoot.transform);
        Set(spawner,"contactRule",AssetDatabase.LoadAssetAtPath<PointContactRuleAsset>("Assets/_Game/Data/Enemies/ContactPivot.asset"));
        var debug=root.AddComponent<EnemyRoundDebug>();Set(debug,"registry",registry);
        var manager=new GameObject("GameManager");manager.AddComponent<GameManager>();root.SetActive(true);
        EditorSceneManager.SaveScene(scene,path);
        }
        finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();return new{success=true,scene=path};
    }
    private static void Set(UnityEngine.Object target,string name,UnityEngine.Object value){var s=new SerializedObject(target);s.FindProperty(name).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
}
