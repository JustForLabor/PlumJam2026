using System;
using System.Linq;
using Game.Core;
using Game.Craft;
using Game.UI;
using Game.Feedback;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class VerifyReferenceTheme
{
    private sealed class Formula : IPowerFormula
    {
        public int Base = 1;
        public int PowerOf(int level) => Base * (1 << (level - 1));
        public event Action Changed;
        public void SetBase(int value) { Base = value; Changed?.Invoke(); }
    }
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    private static Color Expected(int number)
    { int rgb = TilePalette.RgbFor(number); return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }
    public static object Colors()
    {
        Check(Application.isPlaying, "Play required");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Craft/Tile.prefab");
        var go = UnityEngine.Object.Instantiate(prefab, new Vector3(1000, 1000, 0), Quaternion.identity);
        try
        {
            var view = go.GetComponent<TileView>(); var body = go.GetComponent<SpriteRenderer>();
            var text = go.GetComponentInChildren<TMP_Text>();
            Check(go.transform.Find("LoadedOutline") == null, "loaded border removed");
            var marker = go.transform.Find("LoadedMarker").GetComponent<SpriteRenderer>();
            var formula = new Formula(); view.Bind(formula);
            view.SetTile(new TileData(2)); Check(text.text == "2" && body.color == Expected(2), "level 2 number + color");
            view.SetTile(new TileData(3)); Check(text.text == "4" && body.color == Expected(4), "merge changes number + color");
            view.SetLoaded(true); Check(body.color == Expected(4) && marker.enabled, "loaded tile preserves value color and shows marker");
            formula.SetBase(2); Check(text.text == "8" && body.color == Expected(8), "formula change updates loaded tile");
            Check(text.color.r < .1f, "bright tile uses dark digits");
            Check(marker.enabled && marker.color == text.color, "bright loaded tile uses contrasting marker");
            formula.SetBase(3); Check(text.text == "12" && body.color == Expected(12), "non power-of-two upgrade color");
            go.SetActive(false); formula.SetBase(4); go.SetActive(true);
            Check(text.text == "16" && body.color == Expected(16) && marker.enabled, "reenable refreshes number, color and loaded marker");
            view.SetLoaded(false); Check(body.color == Expected(16) && !marker.enabled, "unload hides marker and preserves value color");
            view.Bind(new Formula()); Check(text.text == "4" && body.color == Expected(4), "rebind refreshes visible tile");
            formula.SetBase(5); Check(text.text == "4" && body.color == Expected(4), "old formula unsubscribed");
            view.SetLoaded(true); view.SetTile(default); Check(!marker.enabled && text.text == string.Empty, "empty tile hides marker and number");
            return new { success = true, checks = 13 };
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }
    public static object StartRound()
    {
        Check(Application.isPlaying, "Play required");
        var start = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Single(b => b.name == "StartButton");
        start.onClick.Invoke();
        Check(GameManager.Instance.State == GameState.Playing, "real Start button enters Playing");
        return new { success = true, state = GameManager.Instance.State.ToString() };
    }
    public static object ActiveTiles()
    {
        var formula = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IPowerFormula>().Single();
        var views = UnityEngine.Object.FindObjectsByType<TileView>(FindObjectsSortMode.None);
        Check(views.Length > 0, "actual grid has tiles");
        foreach (var view in views)
        {
            int value = formula.PowerOf(view.Tile.Level);
            Check(view.GetComponent<SpriteRenderer>().color == Expected(value), "actual grid color " + value);
            Check(view.GetComponentInChildren<TMP_Text>().text == NumberFormat.Compact(value), "actual grid number");
            Check(view.transform.Find("LoadedMarker").GetComponent<SpriteRenderer>().enabled == view.IsLoaded, "only loaded grid tile has a marker");
        }
        return new { success = true, activeTiles = views.Length, width = Screen.width, height = Screen.height };
    }
    public static object Boundary()
    {
        Check(Application.isPlaying, "Play required");
        Check(Camera.main.clearFlags == CameraClearFlags.SolidColor, "solid camera fallback");
        Check(Camera.main.backgroundColor == (Color)new Color32(9, 10, 10, 255), "no blue camera fallback");
        var divider = UnityEngine.Object.FindFirstObjectByType<BattleCraftDivider>();
        Check(divider != null && !divider.raycastTarget, "boundary is visible and does not intercept inputs");
        var scroller = UnityEngine.Object.FindFirstObjectByType<BackgroundScroller>();
        var tiles = scroller.GetComponentsInChildren<SpriteRenderer>();
        Check(tiles.Length == 2 && tiles.All(tile => tile.maskInteraction == SpriteMaskInteraction.VisibleInsideMask), "both scrolling tiles stay within the battlefield mask");
        Check(UnityEngine.Object.FindObjectsByType<SpriteMask>(FindObjectsSortMode.None).Any(mask => mask.transform.parent != null && mask.transform.parent.name == "BackgroundMask" && mask.enabled), "static battlefield mask is present");
        var loaded = UnityEngine.Object.FindFirstObjectByType<LoadedPowerView>();
        Check(loaded.transform.parent == divider.transform, "POWER is bound at the boundary");
        var rect = (RectTransform)divider.transform; var corners = new Vector3[4]; rect.GetWorldCorners(corners);
        var formula = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IPowerFormula>().Single();
        var text = loaded.GetComponent<TMP_Text>();
        if (loaded.Level > 0) Check(text.text == NumberFormat.Compact(formula.PowerOf(loaded.Level)), "boundary POWER shows actual loaded value");
        return new { success = true, checks = 7, width = Screen.width, height = Screen.height, boundaryBottom = corners[0].y, boundaryTop = corners[1].y };
    }
}
