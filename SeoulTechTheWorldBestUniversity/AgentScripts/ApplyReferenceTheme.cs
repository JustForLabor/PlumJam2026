using System;
using System.Linq;
using Game.Craft;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

// 테마만 적용한다. RectTransform·레이아웃 설정·UI 구성·게임 규칙은 그대로 둔다.
public static class ApplyReferenceTheme
{
    private static PlumJamArtTheme theme;
    public static object Run()
    {
        theme = AssetDatabase.LoadAssetAtPath<PlumJamArtTheme>("Assets/_Game/Data/UI/T05ArtTheme.asset");
        Edit("Assets/_Game/Prefabs/Craft/Tile.prefab", root =>
        {
            var body = root.GetComponent<SpriteRenderer>();
            body.sprite = Sprite("TileLight"); body.color = Color.white;
            var label = root.GetComponentInChildren<TextMeshPro>(true);
            label.font = theme.DisplayFont; label.fontSharedMaterial = theme.DisplayFont.material;
            var child = root.transform.Find("LoadedOutline");
            if (child == null) { child = new GameObject("LoadedOutline").transform; child.SetParent(root.transform, false); }
            var outline = child.GetComponent<SpriteRenderer>();
            if (outline == null) outline = child.gameObject.AddComponent<SpriteRenderer>();
            outline.sprite = Sprite("TileFrame"); outline.drawMode = body.drawMode;
            outline.size = body.size * 1.07f; outline.color = Color.white;
            outline.sortingLayerID = body.sortingLayerID; outline.sortingOrder = body.sortingOrder + 2;
            outline.enabled = false;
            var s = new SerializedObject(root.GetComponent<TileView>());
            s.FindProperty("loadedOutline").objectReferenceValue = outline; s.ApplyModifiedPropertiesWithoutUndo();
        });
        Edit("Assets/_Game/Prefabs/Craft/CraftGrid.prefab", root =>
        {
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (renderer.name.StartsWith("Cell_", StringComparison.Ordinal))
                { renderer.sprite = Sprite("TileEmpty"); renderer.color = Color.white; }
                else if (renderer.name == "Background") renderer.color = new Color32(12, 13, 14, 255);
            }
        });
        Edit("Assets/_Game/Prefabs/UI/UIRoot.prefab", root =>
        {
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name != "LoadedPower" && label.name != "MissileQueue" && label.name != "WaveLabel") continue;
                label.font = theme.DisplayFont; label.fontSharedMaterial = theme.DisplayFont.material;
            }
        });
        return new { success = true, reusedArt = "T05", changedPrefabs = 3, layoutChanged = false };
    }
    private static Sprite Sprite(string name) => theme.Sprites.First(entry => entry.Key == name).Sprite;
    private static void Edit(string path, Action<GameObject> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try { edit(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    public static string Refresh() { AssetDatabase.Refresh(); return "AssetDatabase refreshed"; }
}
