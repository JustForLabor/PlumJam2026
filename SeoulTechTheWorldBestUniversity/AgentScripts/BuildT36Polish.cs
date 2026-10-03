using System;
using Game.UI;
using UnityEditor;
using UnityEngine;

// EditMode 에셋 작성 전용. MainScene·UIRoot·ProjectSettings는 수정하지 않는다.
public static class BuildT36Polish
{
    public static object Run()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Play를 종료한 뒤 프리팹을 작성하세요.");
        var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        if (sprite == null) throw new InvalidOperationException("Unity 기본 흰색 스프라이트를 찾을 수 없습니다.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath("a97c105638bdf8b4a8650670310a4cd3"));
        if (material == null) throw new InvalidOperationException("프로젝트의 기본 Sprite 머티리얼을 찾을 수 없습니다.");
        var shield = new GameObject("DefenseShield");
        try
        {
            var line = Renderer(shield, sprite, material, 20);
            line.size = new Vector2(9, .025f);
            shield.AddComponent<DefenseShieldView>();
            PrefabUtility.SaveAsPrefabAsset(shield, "Assets/_Game/Prefabs/UI/DefenseShield.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(shield); }
        var warning = new GameObject("DangerWarning");
        try
        {
            var view = warning.AddComponent<DangerWarningView>();
            var binding = new SerializedObject(view);
            foreach (string name in new[] { "left", "right", "top", "bottom" })
            {
                var edge = new GameObject(name); edge.transform.SetParent(warning.transform, false);
                binding.FindProperty(name).objectReferenceValue = Renderer(edge, sprite, material, 10);
            }
            binding.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(warning, "Assets/_Game/Prefabs/UI/DangerWarning.prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(warning); }
        return new { prefabs = 2, playExecuted = false, sceneChanged = false };
    }
    private static SpriteRenderer Renderer(GameObject go, Sprite sprite, Material material, int order)
    {
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite; renderer.sharedMaterial = material;
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.sortingLayerName = "UI"; renderer.sortingOrder = order;
        renderer.enabled = false;
        return renderer;
    }
}
