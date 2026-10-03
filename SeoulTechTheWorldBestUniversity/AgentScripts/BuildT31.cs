using Game.Core;
using Game.Meta;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildT31
{
    public static object Run()
    {
        AssetDatabase.Refresh();
        if (!AssetDatabase.IsValidFolder("Assets/_Game/Data/Meta")) AssetDatabase.CreateFolder("Assets/_Game/Data", "Meta");
        var config = MakeConfig("Assets/_Game/Data/Meta/MetaConfig.asset", false);
        var debugConfig = MakeConfig("Assets/_Game/Data/Meta/T31VerificationConfig.asset", true);
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Scene_goes00_T26.unity", OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        try
        {
            var meta = new GameObject("Meta"); meta.SetActive(false);
            var service = meta.AddComponent<MetaService>(); SetRef(service, "config", debugConfig);
            MenuScreenView menu = null;
            // Resolve only in the personal scene, rather than a component in another loaded scene.
            foreach (var root in scene.GetRootGameObjects())
            {
                var candidate = root.GetComponentInChildren<MenuScreenView>(true);
                if (candidate != null) { menu = candidate; break; }
            }
            var labelGo = new GameObject("MetaCurrency", typeof(RectTransform));
            labelGo.transform.SetParent(menu.transform, false);
            var label = labelGo.AddComponent<TextMeshProUGUI>();
            var template = menu.GetComponentInChildren<TMP_Text>(true);
            label.font = template.font; label.fontSize = 36; label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;
            var rect = (RectTransform)labelGo.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f,.5f);
            rect.anchoredPosition = new Vector2(0,-340); rect.sizeDelta = new Vector2(700,80);
            var view = labelGo.AddComponent<CurrencyLabelView>(); SetRef(view,"service",service);SetRef(view,"label",label);
            meta.SetActive(true);
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Scene_goes00_T31.unity");
        }
        finally { EditorSceneManager.CloseScene(scene,true); if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous); }
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        return new{success=true,config="unpriced upgrades disabled",verificationConfig="personal scene only: BaseDamage 10/20, MaxHp 15"};
    }
    private static MetaConfig MakeConfig(string path,bool debug)
    {
        var config=AssetDatabase.LoadAssetAtPath<MetaConfig>(path);
        if(config!=null)return config;
        config=ScriptableObject.CreateInstance<MetaConfig>();
        var so=new SerializedObject(config);var entries=so.FindProperty("upgrades");
        var ids=new[]{UpgradeId.BaseDamage,UpgradeId.MaxHp,UpgradeId.SkillArea,UpgradeId.SkillPierce};
        entries.arraySize=ids.Length;
        for(int i=0;i<ids.Length;i++)
        {
            var entry=entries.GetArrayElementAtIndex(i);entry.FindPropertyRelative("id").intValue=(int)ids[i];
            int max=debug?(i==0?2:i==1?1:0):0;
            entry.FindPropertyRelative("maxLevel").intValue=max;
            var costs=entry.FindPropertyRelative("costs");costs.arraySize=max;
            for(int j=0;j<max;j++)costs.GetArrayElementAtIndex(j).intValue=i==0?(j+1)*10:15;
            entry.FindPropertyRelative("displayName").stringValue=ids[i].ToString();
            entry.FindPropertyRelative("description").stringValue=debug?"개인 씬 검증용 임시값":"최대 레벨·비용 확정 전 비활성";
        }
        so.ApplyModifiedPropertiesWithoutUndo();AssetDatabase.CreateAsset(config,path);return config;
    }
    private static void SetRef(Object target,string name,Object value)
    { var so=new SerializedObject(target);so.FindProperty(name).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo(); }
}
