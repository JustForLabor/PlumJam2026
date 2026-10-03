using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class ShowT05ArtPreview
{
    public static string Main()
    {
        if(EditorApplication.isPlaying) throw new Exception("Stop Play mode before opening preview.");
        for(int i=0;i<SceneManager.sceneCount;i++)
            if(SceneManager.GetSceneAt(i).isDirty) throw new Exception("An open scene has unsaved changes; preview assets are ready but scene switching was skipped.");
        SessionState.SetString("T05.PreviousScene",SceneManager.GetActiveScene().path);
        EditorSceneManager.OpenScene("Assets/_Game/Scenes/Scene_goes00_T05ArtPreview.unity",OpenSceneMode.Single);
        return "T05 art preview opened. Use a portrait Game view (9:19.5). No game input is connected in this static asset preview.";
    }
}
