using System;
using Game.Core;
using Game.Enemies;
using Game.Layout;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildT15
{
    public static void Build()
    {
        const string dataPath = "Assets/_Game/Data/Enemies/DefaultHealth.asset";
        var data = AssetDatabase.LoadAssetAtPath<PlayerHealthData>(dataPath);
        if (data == null) { data = ScriptableObject.CreateInstance<PlayerHealthData>(); AssetDatabase.CreateAsset(data, dataPath); }
        data.BaseMax = 5; data.MaxPerUpgradeLevel = 1; EditorUtility.SetDirty(data);
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        try
        {
            SceneManager.SetActiveScene(scene);
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera"; camera.orthographic = true; camera.orthographicSize = 10;
            camera.transform.position = new Vector3(0, 0, -10); camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            var layoutObject = new GameObject("Layout"); layoutObject.SetActive(false);
            var layout = layoutObject.AddComponent<ScreenLayout>();
            Assign(layout, "spec", AssetDatabase.LoadAssetAtPath<LayoutSpecAsset>("Assets/_Game/Data/Layout/LayoutSpec.asset"));
            var field = layoutObject.AddComponent<PlayfieldBounds>(); layoutObject.SetActive(true);
            new GameObject("GameManager").AddComponent<GameManager>();
            var healthObject = new GameObject("PlayerHealth"); healthObject.SetActive(false);
            var health = healthObject.AddComponent<HealthController>(); Assign(health, "data", data); healthObject.SetActive(true);
            var panelObject = new GameObject("T15 Personal Debug"); panelObject.SetActive(false);
            var panel = panelObject.AddComponent<HealthDebugPanel>();
            Assign(panel, "health", health); Assign(panel, "field", field);
            Assign(panel, "enemyData", AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/_Game/Data/Enemies/NormalEnemy.asset"));
            panelObject.SetActive(true);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Scene_goes00_T15.unity"); AssetDatabase.SaveAssets();
        }
        finally { EditorSceneManager.CloseScene(scene, true); if (previous.IsValid()) SceneManager.SetActiveScene(previous); }
        Debug.Log("T15 artifacts built: DefaultHealth and personal scene.");
    }
    private static void Assign(UnityEngine.Object target, string field, UnityEngine.Object value)
    {
        if (value == null) throw new InvalidOperationException("Missing asset for " + field);
        var serialized = new SerializedObject(target); serialized.FindProperty(field).objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
