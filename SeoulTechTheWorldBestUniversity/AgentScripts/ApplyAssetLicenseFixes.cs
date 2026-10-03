using System;
using System.IO;
using TMPro;
using UnityEditor;

public static class ApplyAssetLicenseFixes
{
    public static string Main()
    {
        if(EditorApplication.isPlaying) throw new Exception("Stop Play mode first.");
        AssetDatabase.Refresh();
        var settings=AssetDatabase.LoadAssetAtPath<TMP_Settings>("Assets/TextMesh Pro/Resources/TMP Settings.asset");
        var so=new SerializedObject(settings);so.FindProperty("m_defaultSpriteAsset").objectReferenceValue=null;
        so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(settings);
        foreach(string path in new[]{"Assets/TextMesh Pro/Resources/Sprite Assets/EmojiOne.asset","Assets/TextMesh Pro/Sprites/EmojiOne.png","Assets/TextMesh Pro/Sprites/EmojiOne.json","Assets/TextMesh Pro/Sprites/EmojiOne Attribution.txt"})
            if(AssetDatabase.LoadMainAssetAtPath(path)!=null&&!AssetDatabase.DeleteAsset(path)) throw new Exception("Could not remove "+path);
        Rename("Pretendard-Bold SDF","PJ Korean UI SDF","PJ Korean UI");
        Rename("BlackOpsOne SDF","PJ Display SDF","PJ Display");
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        return "Unused EmojiOne artwork/fallback removed; project SDF names changed without changing source fonts or GUID references.";
    }
    private static void Rename(string original,string name,string family)
    {
        const string folder="Assets/_Game/Art/T05/Fonts/";
        string old=folder+original+".asset",path=folder+name+".asset";
        if(File.Exists(old)) { var error=AssetDatabase.MoveAsset(old,path);if(!string.IsNullOrEmpty(error)) throw new Exception(error); }
        var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if(font==null) throw new Exception("Missing font "+path);
        font.name=name;var face=font.faceInfo;face.familyName=family;font.faceInfo=face;
        font.material.name=name+" Material";
        for(int i=0;i<font.atlasTextures.Length;i++) font.atlasTextures[i].name=name+" Atlas "+i;
        EditorUtility.SetDirty(font);EditorUtility.SetDirty(font.material);
    }
}
