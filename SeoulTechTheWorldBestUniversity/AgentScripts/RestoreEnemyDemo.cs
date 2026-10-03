using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class RestoreEnemyDemo
{
    public static string Main()
    {
        var previous = SceneManager.GetSceneByPath(SessionState.GetString("Enemies.PreviousScene", ""));
        if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        var demo = SceneManager.GetSceneByPath("Assets/_Game/Scenes/EnemyModuleDemo.unity");
        if (demo.IsValid() && demo.isLoaded) EditorSceneManager.CloseScene(demo, true);
        return "Original editor scenes restored.";
    }
}
