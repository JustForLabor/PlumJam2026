using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class PrepareEnemyDemo
{
    public static string Main()
    {
        SessionState.SetString("Enemies.PreviousScene", SceneManager.GetActiveScene().path);
        var scene = EditorSceneManager.OpenScene("Assets/_Game/Scenes/EnemyModuleDemo.unity", OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        return "Demo opened additively; existing scenes retained.";
    }
}
