using System;
using System.Linq;
using Game.Core;
using Game.Craft;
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
            var outline = go.transform.Find("LoadedOutline").GetComponent<SpriteRenderer>();
            var formula = new Formula(); view.Bind(formula);
            view.SetTile(new TileData(2)); Check(text.text == "2" && body.color == Expected(2), "level 2 number + color");
            view.SetTile(new TileData(3)); Check(text.text == "4" && body.color == Expected(4), "merge changes number + color");
            view.SetLoaded(true); Check(outline.enabled && body.color == Expected(4), "loaded outline preserves value color");
            formula.SetBase(2); Check(text.text == "8" && body.color == Expected(8) && outline.enabled, "formula change updates loaded tile");
            Check(text.color.r < .1f, "bright tile uses dark digits");
            formula.SetBase(3); Check(text.text == "12" && body.color == Expected(12), "non power-of-two upgrade color");
            go.SetActive(false); formula.SetBase(4); go.SetActive(true);
            Check(text.text == "16" && body.color == Expected(16) && outline.enabled, "reenable refreshes cached number + color");
            view.SetLoaded(false); Check(!outline.enabled && body.color == Expected(16), "unload preserves value color");
            view.Bind(new Formula()); Check(text.text == "4" && body.color == Expected(4), "rebind refreshes visible tile");
            formula.SetBase(5); Check(text.text == "4" && body.color == Expected(4), "old formula unsubscribed");
            return new { success = true, checks = 10 };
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
        Check(Application.isPlaying, "Play required");
        var formula = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IPowerFormula>().Single();
        var views = UnityEngine.Object.FindObjectsByType<TileView>(FindObjectsSortMode.None);
        Check(views.Length > 0, "actual grid has tiles");
        foreach (var view in views)
        {
            int value = formula.PowerOf(view.Tile.Level);
            Check(view.GetComponent<SpriteRenderer>().color == Expected(value), "actual grid color " + value);
            Check(view.GetComponentInChildren<TMP_Text>().text == NumberFormat.Compact(value), "actual grid number");
        }
        return new { success = true, activeTiles = views.Length, width = Screen.width, height = Screen.height };
    }
    public static async System.Threading.Tasks.Task<object> CaptureRound()
    {
        if (GameManager.Instance.State == GameState.Menu) StartRound();
        else if (GameManager.Instance.State == GameState.GameOver) EventManager.RaiseRestartRequested();
        Time.timeScale = 1;
        await System.Threading.Tasks.Task.Delay(400);
        var result = ActiveTiles();
        // 검증 캡처 동안만 화면을 고정한다. 씬·프리팹에는 저장하지 않는다.
        Time.timeScale = 0;
        return result;
    }
    public static string CaptureScreen()
    {
        string path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,
            "../Temp/theme-game-" + Screen.width + "x" + Screen.height + ".png"));
        ScreenCapture.CaptureScreenshot(path);
        return path;
    }
}
