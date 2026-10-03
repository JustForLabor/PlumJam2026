using System;
using System.IO;
using Game.Core;
using Game.Enemies;
using Game.Enemies.Debugging;
using Game.Layout;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildEnemyTasks
{
    const string DataRoot = "Assets/_Game/Data/Enemies/";
    const string PrefabRoot = "Assets/_Game/Prefabs/Enemies/";
    public static object T11()
    {
        Directory.CreateDirectory(DataRoot); Directory.CreateDirectory(PrefabRoot);
        Enemy normal = MakeEnemy("NormalEnemy", "Assets/_Game/Prefabs/Enemies/T05NormalDiamond.prefab");
        Enemy boss = MakeEnemy("BossEnemy", "Assets/_Game/Prefabs/Enemies/T05BossHex.prefab");
        var normalData = Data<EnemyData>("NormalEnemy"); normalData.Prefab = normal;
        var bossData = Data<EnemyData>("BossEnemy"); bossData.Prefab = boss; bossData.IsBoss = true;
        EditorUtility.SetDirty(normalData); EditorUtility.SetDirty(bossData);
        var rule = Data<PointContactRuleAsset>("ContactPivot"); EditorUtility.SetDirty(rule);
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var layout = new GameObject("Layout"); layout.SetActive(false);
        Set(layout.AddComponent<ScreenLayout>(), "spec", AssetDatabase.LoadAssetAtPath<LayoutSpecAsset>("Assets/_Game/Data/Layout/LayoutSpec.asset"));
        var field = layout.AddComponent<PlayfieldBounds>();
        var cameraRig = new GameObject("CameraRig"); cameraRig.SetActive(false);
        var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera"; camGo.transform.SetParent(cameraRig.transform, false);
        camGo.transform.localPosition = new Vector3(0, 0, -10); var camera = camGo.AddComponent<Camera>();
        camera.orthographic = true; camera.backgroundColor = new Color(0.035f, 0.035f, 0.035f); camera.clearFlags = CameraClearFlags.SolidColor;
        var fitter = cameraRig.AddComponent<CameraFitter>(); Set(fitter, "targetCamera", camera);
        var root = new GameObject("T11 Enemies"); root.SetActive(false); var registry = root.AddComponent<EnemyRegistry>();
        var demo = root.AddComponent<EnemyTaskDemo>(); Set(demo, "playfield.target", field); Set(demo, "registry", registry); Set(demo, "data", normalData);
        layout.SetActive(true); cameraRig.SetActive(true); root.SetActive(true);
        string path = "Assets/_Game/Scenes/Scene_goes00_T11.unity"; EditorSceneManager.SaveScene(scene, path);
        EditorSceneManager.CloseScene(scene, true); if (previous.IsValid()) SceneManager.SetActiveScene(previous);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return new { success = true, scene = path, prefabs = 2 };
    }
    private static Enemy MakeEnemy(string name, string artPath)
    {
        var art = AssetDatabase.LoadAssetAtPath<GameObject>(artPath);
        if (art == null) throw new InvalidOperationException("T05 art prerequisite missing: " + artPath);
        var root = UnityEngine.Object.Instantiate(art); root.name = name; root.SetActive(false);
        var enemy = root.AddComponent<Enemy>();
        Set(enemy, "visual", root.GetComponentInChildren<SpriteRenderer>(true)); Set(enemy, "hpLabel", root.GetComponentInChildren<TMP_Text>(true));
        root.SetActive(true);
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabRoot + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root); return prefab.GetComponent<Enemy>();
    }
    public static T Data<T>(string name) where T : ScriptableObject
    {
        string path = DataRoot + name + ".asset"; var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); }
        return asset;
    }
    public static void Set(UnityEngine.Object target, string name, UnityEngine.Object value)
    {
        var serialized = new SerializedObject(target); var property = serialized.FindProperty(name);
        if (property == null) throw new ArgumentException("Serialized field missing: " + name);
        property.objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
