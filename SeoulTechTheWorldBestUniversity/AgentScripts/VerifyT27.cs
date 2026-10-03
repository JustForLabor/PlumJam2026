using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Game.Core;
using UnityEditor;
using UnityEngine;

// T27 Alpha 한 바퀴 시험(헤드리스 에디터, unity command run_script --entry T27Play.<단계>).
// 순서: (MainScene 열기) Setup → editor_play → Begin → Status(웨이브 10까지) → KillBoss → Defeat → Restart → HitstopPause → PauseMenu → Dup → editor_stop → editor_play → Dup(재진입 비교) → editor_stop → Restore
// Setup은 웨이브 3초·체력 999를 메모리에만 넣는다(저장 안 함). 끝나면 반드시 Restore.
public static class T27Play
{
    static List<string> logs => Get<List<string>>("t27.logs");
    static Dictionary<string, int> events => Get<Dictionary<string, int>>("t27.events");
    static List<string> trace => Get<List<string>>("t27.trace");
    static T Get<T>(string key) where T : class, new()
    {
        var d = System.AppDomain.CurrentDomain;
        if (!(d.GetData(key) is T v)) { v = new T(); d.SetData(key, v); }
        return v;
    }
    static void Add(string k) { events.TryGetValue(k, out int n); events[k] = n + 1; }

    static T Asset<T>() where T : Object => AssetDatabase.FindAssets("t:" + typeof(T).Name).Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).First();

    // 편집 모드: 웨이브 3초·체력 999(메모리만, 저장 안 함). 원래 값은 Restore에서 되돌린다.
    public static string Setup()
    {
        var wave = AssetDatabase.LoadAssetAtPath<Game.Enemies.WaveData>("Assets/_Game/Data/Enemies/WaveDefault.asset") ?? Asset<Game.Enemies.WaveData>();
        var hp = Asset<Game.Enemies.PlayerHealthData>();
        SessionState.SetString("t27.orig", $"{wave.WaveSeconds}|{hp.BaseMax}"); // Play 진입·종료 도메인 리로드에도 남는다
        wave.WaveSeconds = 3f; hp.BaseMax = 999;
        if (System.AppDomain.CurrentDomain.GetData("t27.hooked") == null)
        {
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type != LogType.Log) lock (logs) logs.Add($"[{type}] {msg.Split('\n')[0]}");
            };
            System.AppDomain.CurrentDomain.SetData("t27.hooked", "1");
        }
        lock (logs) logs.Clear();
        return $"setup {AssetDatabase.GetAssetPath(wave)} waveSeconds=3 baseMax=999";
    }

    public static string Restore()
    {
        var o = SessionState.GetString("t27.orig", "30|5").Split('|');
        var wave = AssetDatabase.LoadAssetAtPath<Game.Enemies.WaveData>("Assets/_Game/Data/Enemies/WaveDefault.asset") ?? Asset<Game.Enemies.WaveData>();
        var hp = Asset<Game.Enemies.PlayerHealthData>();
        wave.WaveSeconds = float.Parse(o[0]); hp.BaseMax = int.Parse(o[1]);
        return $"restored waveSeconds={wave.WaveSeconds} baseMax={hp.BaseMax}";
    }

    public static string Begin()
    {
        if (!EditorApplication.isPlaying) return "FAIL: not playing";
        Application.runInBackground = true;
        events.Clear(); trace.Clear();
        EventManager.StateChanged += (a, b) => { Add("StateChanged"); trace.Add($"{a}->{b}"); };
        EventManager.RoundStarted += () => Add("RoundStarted");
        EventManager.RoundEnded += r => { Add("RoundEnded"); trace.Add($"RoundEnded(wave={r.Wave},kills={r.Kills},cur={r.Currency},sec={r.Seconds:0.0})"); };
        EventManager.WaveStarted += (w, boss) => { Add("WaveStarted"); if (boss || w == 1) trace.Add($"Wave{w}{(boss ? "(boss)" : "")}"); };
        EventManager.HealthChanged += (c, m) => { Add("HealthChanged"); trace.Add($"HP{c}/{m}"); };
        EventManager.EnemyKilled += (p, r, boss) => { Add(boss ? "BossKilled" : "EnemyKilled"); };
        EventManager.PlayerDefeated += () => Add("PlayerDefeated");
        EventManager.CurrencyChanged += c => Add("CurrencyChanged");
        string before = Status();
        EventManager.RaiseStartRequested();
        return "before: " + before + "\nafter start: " + Status();
    }

    static string Panels() => string.Join(",", Object.FindObjectsByType<Game.UI.UIScreenPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None)
        .OrderBy(p => p.Screen.ToString()).Select(p => $"{p.Screen}:{(p.IsVisible ? 1 : 0)}"));

    public static string Status()
    {
        var gm = GameManager.Instance;
        var sp = Object.FindFirstObjectByType<Game.Enemies.EnemySpawner>();
        var alive = Object.FindObjectsByType<Game.Enemies.Enemy>(FindObjectsSortMode.None).Where(e => e.IsAlive).ToList();
        var boss = alive.FirstOrDefault(e => e.IsBoss);
        var sb = new StringBuilder();
        sb.Append($"t={Time.time:0.0} state={gm?.State} ts={Time.timeScale} wave={sp?.Wave} bossWave={sp?.IsBossWave} alive={alive.Count} boss={(boss ? boss.Hp + "/" + boss.MaxHp : "-")} ");
        sb.Append($"panels[{Panels()}] ");
        sb.Append("ev{" + string.Join(",", events.OrderBy(k => k.Key).Select(k => k.Key + "=" + k.Value)) + "} ");
        lock (logs) sb.Append($"logs={logs.Count}");
        return sb.ToString();
    }

    static float Trauma()
    {
        var cs = Object.FindFirstObjectByType<Game.Feedback.CameraShake>();
        return cs != null ? cs.Trauma : -1f;
    }

    public static string KillBoss()
    {
        var boss = Object.FindObjectsByType<Game.Enemies.Enemy>(FindObjectsSortMode.None).FirstOrDefault(e => e.IsAlive && e.IsBoss);
        if (boss == null) return "no boss alive; " + Status();
        var r = boss.ReceiveHit(boss.Hp);
        return $"boss hit -> {r}; trauma={Trauma():0.00} ts={Time.timeScale} popups={Object.FindObjectsByType<Game.Feedback.DamagePopup>(FindObjectsSortMode.None).Length}";
    }

    public static string Defeat()
    {
        EventManager.RaiseEnemyReachedLine(100000);
        return Status() + " | " + ResultTexts();
    }

    static string ResultTexts()
    {
        var p = Object.FindObjectsByType<Game.UI.UIScreenPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(x => x.Screen.ToString().Contains("Result"));
        if (p == null) return "no result panel";
        return "resultTexts: " + string.Join(" / ", p.GetComponentsInChildren<TMPro.TMP_Text>(true).Select(t => t.text.Replace("\n", " ")).Where(s => s.Any(char.IsDigit)));
    }

    public static string Restart()
    {
        trace.Clear();
        int rs = events.TryGetValue("RoundStarted", out var n) ? n : 0;
        EventManager.RaiseRestartRequested();
        return $"{Status()} | trace: {string.Join(" ", trace)} | roundStarted+{events["RoundStarted"] - rs}";
    }

    public static string HitstopPause()
    {
        GameManager.Instance.RequestHitStop(0.5f);
        float during = Time.timeScale;
        EventManager.RaisePauseRequested();
        float paused = Time.timeScale;
        string pstate = GameManager.Instance.State.ToString();
        EventManager.RaiseResumeRequested();
        return $"hitstop ts={during} -> paused({pstate}) ts={paused} -> resumed({GameManager.Instance.State}) ts={Time.timeScale}";
    }

    public static string PauseMenu()
    {
        int re = events.TryGetValue("RoundEnded", out var n) ? n : 0;
        EventManager.RaisePauseRequested();
        string s1 = Status();
        EventManager.RaiseMenuRequested();
        return $"paused: {s1}\nmenu: {Status()} | RoundEnded+{events.GetValueOrDefault("RoundEnded") - re}";
    }

    public static string Dup()
    {
        var t = typeof(EventManager);
        string Count(string name)
        {
            var f = t.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return $"{name}={(f?.GetValue(null) as System.Delegate)?.GetInvocationList().Length ?? 0}";
        }
        int gms = Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length;
        int listeners = Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length;
        return $"GameManagers={gms} AudioListeners={listeners} {Count("StartRequested")} {Count("Merged")} {Count("EnemyKilled")} {Count("StateChanged")} {Count("Fired")}";
    }

    public static string Logs()
    {
        lock (logs) return string.Join("\n", logs.GroupBy(x => x).Select(g => $"{g.Count()}× {g.Key}").Take(30));
    }
}

public static class T27Bg
{
    // 배경 타일 합집합과 (셰이크 없는) 카메라 시야 사이 여유(월드 단위). 셰이크 최대 오프셋보다 커야 가장자리가 안 보인다.
    public static string Margin()
    {
        var cam = Camera.main;
        var bg = GameObject.Find("Background");
        var rs = bg.GetComponentsInChildren<SpriteRenderer>();
        Bounds u = rs[0].bounds; foreach (var r in rs) u.Encapsulate(r.bounds);
        var shake = cam.GetComponent<Game.Feedback.CameraShake>();
        float h = cam.orthographicSize, w = h * cam.aspect;
        Vector3 c = cam.transform.position - cam.transform.localPosition + (cam.transform.parent != null ? Vector3.zero : Vector3.zero);
        Vector3 center = cam.transform.position; // 셰이크 오프셋 포함 가능
        return $"screen={Screen.width}x{Screen.height} aspect={cam.aspect:0.000} ortho={h:0.00} camPos={center} camLocal={cam.transform.localPosition} " +
               $"bg=[{u.min.x:0.00},{u.min.y:0.00}]~[{u.max.x:0.00},{u.max.y:0.00}] view=[{center.x - w:0.00},{center.y - h:0.00}]~[{center.x + w:0.00},{center.y + h:0.00}] " +
               $"margin L={(center.x - w) - u.min.x:0.00} R={u.max.x - (center.x + w):0.00} T={u.max.y - (center.y + h):0.00} B={(center.y - h) - u.min.y:0.00}";
    }
}

public static class T27Res
{
    // 세로 해상도별 배경 영역(Battlefield + Top·Left·Right 늘림) 월드 크기와 셰이크 여유. 여유 = 0.05 × 긴 변(위), 0.55·긴변 − 폭/2(좌우).
    public static string Check()
    {
        var sl = Object.FindFirstObjectByType<Game.Layout.ScreenLayout>(FindObjectsInactive.Include);
        var spec = (Game.Layout.LayoutSpec)typeof(Game.Layout.ScreenLayout).GetField("_spec", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(sl);
        var sb = new StringBuilder();
        foreach (var (w, h, top) in new[] { (1080, 1920, 0), (1080, 2400, 0), (1080, 2400, 110), (720, 1280, 0) })
        {
            Game.Layout.ScreenInfo.TryCreate(w, h, new Game.Layout.RectF(0, 0, w, h - top), out var s);
            var r = Game.Layout.LayoutSolver.Solve(s, spec);
            var a = r.Mapper.ToWorld(r.Get(Game.Layout.LayoutRegion.Battlefield, Game.Layout.EdgeBleed.Top | Game.Layout.EdgeBleed.Left | Game.Layout.EdgeBleed.Right));
            float L = Mathf.Max(a.Width, a.Height);
            sb.Append($"{w}x{h}{(top > 0 ? $"(notch{top})" : "")}: area {a.Width:0.00}x{a.Height:0.00} topMargin={0.05f * L:0.00} sideMargin={0.55f * L - a.Width / 2:0.00}; ");
        }
        return sb.ToString() + " shakeMax=0.3×intensity(1)";
    }
}
