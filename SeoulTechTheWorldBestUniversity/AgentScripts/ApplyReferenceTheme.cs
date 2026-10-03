using System;
using System.Linq;
using Game.Craft;
using Game.Layout;
using Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

// T05 테마 및 슈팅·Craft 구분선. 버튼 배치·레이아웃 설정·게임 규칙은 그대로 둔다.
public static class ApplyReferenceTheme
{
    private static PlumJamArtTheme theme;
    public static object Run()
    {
        theme = AssetDatabase.LoadAssetAtPath<PlumJamArtTheme>("Assets/_Game/Data/UI/T05ArtTheme.asset");
        Edit("Assets/_Game/Prefabs/Layout/CameraRig.prefab", root =>
        {
            var camera = root.GetComponentInChildren<Camera>(true);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(9, 10, 10, 255);
        });
        Edit("Assets/_Game/Prefabs/Craft/Tile.prefab", root =>
        {
            var body = root.GetComponent<SpriteRenderer>();
            body.sprite = Sprite("TileLight"); body.color = Color.white;
            var label = root.GetComponentInChildren<TextMeshPro>(true);
            label.font = theme.DisplayFont; label.fontSharedMaterial = theme.DisplayFont.material;
            var child = root.transform.Find("LoadedOutline");
            if (child != null) UnityEngine.Object.DestroyImmediate(child.gameObject);
            ConfigureLoadedMarker(root);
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
            // 정지 상태에도 내장 CanvasScaler가 열 너비와 같은 배율로 미리보기한다.
            // Play에서는 ColumnCanvasScaler.Awake가 기존 ConstantPixelSize 방식으로 전환한다.
            var spec = AssetDatabase.LoadAssetAtPath<LayoutSpecAsset>("Assets/_Game/Data/Layout/LayoutSpec.asset").ToSpec();
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(spec.ReferenceWidth, spec.ReferenceWidth / spec.MaxColumnAspect);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (label.name != "LoadedPower" && label.name != "MissileQueue" && label.name != "WaveLabel") continue;
                label.font = theme.DisplayFont; label.fontSharedMaterial = theme.DisplayFont.material;
            }
            var hud = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Hud");
            var region = Rect(hud, "CraftBoundaryRegion");
            var anchor = region.GetComponent<UIRegionAnchor>();
            if (anchor == null) anchor = region.gameObject.AddComponent<UIRegionAnchor>();
            var binding = new SerializedObject(anchor);
            binding.FindProperty("region").intValue = (int)LayoutRegion.TurretLine;
            binding.ApplyModifiedPropertiesWithoutUndo();
            var row = Rect(region, "CraftBoundary");
            row.anchorMin = new Vector2(0, 0); row.anchorMax = new Vector2(1, 0);
            row.pivot = new Vector2(.5f, 0); row.anchoredPosition = new Vector2(0, 10); row.sizeDelta = new Vector2(0, 44);
            var divider = row.GetComponent<BattleCraftDivider>();
            if (row.GetComponent<CanvasRenderer>() == null) row.gameObject.AddComponent<CanvasRenderer>();
            if (divider == null) divider = row.gameObject.AddComponent<BattleCraftDivider>();
            divider.color = new Color32(184, 187, 189, 255); divider.raycastTarget = false;
            var caption = Rect(row, "PowerCaption");
            Place(caption, new Vector2(-42, 0), new Vector2(130, 44));
            var text = caption.GetComponent<TextMeshProUGUI>();
            if (text == null) text = caption.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = theme.DisplayFont; text.fontSharedMaterial = theme.DisplayFont.material;
            text.text = "POWER"; text.fontSize = 28; text.alignment = TextAlignmentOptions.Center;
            text.color = new Color32(147, 150, 153, 255); text.raycastTarget = false;
            var power = root.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == "LoadedPower");
            power.transform.SetParent(row, false);
            Place(power.rectTransform, new Vector2(75, 0), new Vector2(100, 44));
            power.fontSize = 28; power.color = theme.Accent;
            var empty = root.GetComponentsInChildren<Transform>(true).Single(t => t.name == "EmptyGrid");
            empty.SetParent(row, false); Place((RectTransform)empty, new Vector2(75, 0), new Vector2(32, 32));
            var fireCaption = root.GetComponentsInChildren<TMP_Text>(true).Single(t => t.name == "FireCaption");
            fireCaption.rectTransform.anchoredPosition = Vector2.zero;
        });
        return new { success = true, reusedArt = "T05", changedPrefabs = 4, buttonsMoved = false, blueCameraBackgroundRemoved = true };
    }
    private static Sprite Sprite(string name) => theme.Sprites.First(entry => entry.Key == name).Sprite;
    private static RectTransform Rect(Transform parent, string name)
    {
        var existing = parent.Find(name); if (existing != null) return (RectTransform)existing;
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
    }
    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    { rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = size; }
    private static void Edit(string path, Action<GameObject> edit)
    {
        var root = PrefabUtility.LoadPrefabContents(path);
        try { edit(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
    public static string Refresh() { AssetDatabase.Refresh(); return "AssetDatabase refreshed"; }
    // Tile만 수정하는 PR 피드백 적용 경로. UIRoot와 상점 UI를 다시 작성하지 않는다.
    public static object LoadedMarker()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Play를 종료한 뒤 장전 표식을 작성하세요.");
        Edit("Assets/_Game/Prefabs/Craft/Tile.prefab", ConfigureLoadedMarker);
        return new { success = true, changedPrefabs = 1 };
    }
    private static void ConfigureLoadedMarker(GameObject root)
    {
        var child = root.transform.Find("LoadedMarker");
        if (child == null) { child = new GameObject("LoadedMarker").transform; child.SetParent(root.transform, false); }
        child.localPosition = new Vector3(0, -.34f, 0);
        child.localScale = Vector3.one;
        var marker = child.GetComponent<SpriteRenderer>();
        if (marker == null) marker = child.gameObject.AddComponent<SpriteRenderer>();
        var body = root.GetComponent<SpriteRenderer>();
        marker.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        marker.sharedMaterial = body.sharedMaterial;
        marker.drawMode = SpriteDrawMode.Sliced; marker.size = new Vector2(.24f, .035f);
        marker.sortingLayerID = body.sortingLayerID; marker.sortingOrder = body.sortingOrder + 2;
        marker.color = Color.white; marker.enabled = false;
        var binding = new SerializedObject(root.GetComponent<TileView>());
        binding.FindProperty("loadedMarker").objectReferenceValue = marker;
        binding.ApplyModifiedPropertiesWithoutUndo();
    }
}
