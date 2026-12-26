using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

/// <summary>
/// 開発用ボット。 -autotest 保存先 -runs 40 -pick rand|low|center [-hard] [-shots] [-lang en] [-seed 1]
/// rand=適当に落とす / low=低い所をねらう / center=真ん中へ積む
/// </summary>
public class AutoTest : MonoBehaviour
{
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    static string dir, pick = "rand"; static int runs = 20, seed = 1; static bool shop, trace, shots, hard, quitMid, relay; static string vs; static int games = 2, hires = 0, vsAt = 4; static bool store;
    public static void ReadArgs()
    {
        var a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length; i++)
        {
            string v = i + 1 < a.Length ? a[i + 1] : "";
            if (a[i] == "-autotest") dir = v; if (a[i] == "-runs") runs = int.Parse(v);
            if (a[i] == "-pick") pick = v; if (a[i] == "-hard") hard = true; if (a[i] == "-shots") shots = true;
            if (a[i] == "-vs") vs = v; if (a[i] == "-trace") trace = true; if (a[i] == "-shop") shop = true; if (a[i] == "-relay") relay = true; if (a[i] == "-quitmid") quitMid = true; if (a[i] == "-games") games = int.Parse(v); if (a[i] == "-port") NetLine.TestPort = ushort.Parse(v);
            if (a[i] == "-steady") GameConfig.Steady = float.Parse(v, CultureInfo.InvariantCulture); if (a[i] == "-hires") hires = int.Parse(v); if (a[i] == "-store") store = true; if (a[i] == "-vsat") vsAt = int.Parse(v); if (a[i] == "-land") Phone.TestLand(v);
            if (a[i] == "-user") NetLine.TestUser = v; /* 1台で2人分を試す時 */
            if (a[i] == "-seed") seed = int.Parse(v); if (a[i] == "-lang") Lang.Force(v != "en");
        }
        if (dir == null) return;
        GameManager.Prefix = "bot" + seed + "_" + pick + "_";
        Random.InitState(seed);
    }
    public static void Attach() { if (dir != null) new GameObject("AutoTest").AddComponent<AutoTest>(); }

    GameManager G => GameManager.Instance;
    Tofu cur; float wait, age;

    IEnumerator Start()
    {
        Directory.CreateDirectory(dir);
        PlayerPrefs.DeleteKey(GameManager.Prefix + "BestScore");
        if (vs != null) { yield return Vs(); Application.Quit(); yield break; }
        QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; Time.captureDeltaTime = 1f / 60;
        if (hard != G.Hard) { int keep = PlayerPrefs.GetInt("GameMode", 1); G.SetMode(hard); PlayerPrefs.SetInt("GameMode", keep); }
        yield return null;
        if (store) { yield return StoreShots(); Application.Quit(); yield break; }
        if (shots) { Time.captureDeltaTime = 1f / 30; yield return Shots(); Application.Quit(); yield break; }
        var w = new StreamWriter(Path.Combine(dir, "bot_" + pick + "_" + (hard ? "_hard" : "") + "_" + seed + ".csv")) { AutoFlush = true };
        w.WriteLine("run,sec,score,height");
        for (int r = 0; r < runs; r++)
        {
            G.StartGame(); float t0 = Time.time, top = 0;
            while (G.State == GameState.Playing && Time.time - t0 < 1200) { Step(); if (trace) Trace(r); if (G.spawner.Current != null) top = Mathf.Max(top, G.TopY); yield return null; }
            w.WriteLine(string.Join(",", r, (Time.time - t0).ToString("0.0"), G.Score, top.ToString("0.0", CultureInfo.InvariantCulture)));
            if (G.State == GameState.Playing) G.ReturnToTitle();
            yield return new WaitForSeconds(1.5f);
        }
        w.Close(); Application.Quit();
    }
    // -trace：全部の豆腐の位置・速さを0.1秒ごとに書く
    float nextTrace;
    void Trace(int run)
    {
        if (Time.time < nextTrace) return; nextTrace = Time.time + .1f; int i = 0;
        foreach (var t in G.Tower) if (t != null) { var p = t.transform.position; Debug.Log(string.Format(CultureInfo.InvariantCulture, "TR {0} {1:0.0} {2} {3:0.00} {4:0.00} {5:0.00} v{6:0.0} up{7:0.00} s{8}", run, Time.time, i++, p.x, p.y, p.z, t.rb.linearVelocity.magnitude, t.transform.up.y, G.Score)); }
    }
    void Step()
    {
        var s = G.spawner; if (!s.Ready) return;
        if (s.Current != cur) { cur = s.Current; wait = Random.Range(.25f, 1.6f); age = 0; }
        age += Time.deltaTime; if (age < .25f) return;
        var p = cur.transform.position; bool go;
        if (pick == "none") go = false; else if (pick == "rand") go = age > wait;
        else if (pick == "center") go = new Vector2(p.x, p.z).magnitude < .35f + age * .06f;
        else
        {
            // 人が影を見て低い所をねらうのに近い
            float here = Height(p.x, p.z), low = 99; for (int i = -3; i <= 3; i++) for (int k = -3; k <= 3; k++) low = Mathf.Min(low, Height(i * .5f, k * .5f));
            go = here < low + .2f + age * .25f;
        }
        if (go) s.Release();
    }
    static float Height(float x, float z)
    {
        float h = -9; foreach (var d in new[] { new Vector2(0, 0), new Vector2(.6f, .6f), new Vector2(-.6f, .6f), new Vector2(.6f, -.6f), new Vector2(-.6f, -.6f) })
            if (Physics.Raycast(new Vector3(x + d.x, GameManager.Instance.spawner.Y - .6f, z + d.y), Vector3.down, out var hit, 99)) h = Mathf.Max(h, hit.point.y); return h;
    }
    // 2つの窓で対戦する。 -vs host|guest [-relay] [-quitmid] [-games 2]
    IEnumerator Vs()
    {
        bool host = vs == "host"; var v = Versus.Instance; string code = Path.Combine(dir, "code.txt");
        var w = new StreamWriter(Path.Combine(dir, "vs_" + vs + ".txt")) { AutoFlush = true };
        NetLine.LocalTest = !relay; NetLine.TestUser = vs;
        yield return new WaitForSecondsRealtime(host ? .5f : 1.5f);
        UIManager.Instance.OpenRoom();
        if (shots) { yield return new WaitForSecondsRealtime(.6f); yield return Shot("vs_" + vs + "_1menu"); }
        float t0 = Time.realtimeSinceStartup; string c = "TEST12";
        if (!host && relay) { while (!File.Exists(code) && Time.realtimeSinceStartup - t0 < 30) yield return null; yield return new WaitForSecondsRealtime(.3f); c = File.Exists(code) ? File.ReadAllText(code) : "NOCODE"; }
        v.Open(host, c);
        while (v.Line.Error == NetLine.Trouble.None && v.Line.Code == "") yield return null;
        if (host && relay) File.WriteAllText(code, v.Line.Code);
        if (host && shots) { yield return null; yield return null; yield return Shot("vs_host_2code"); }
        while (v.Line.Error == NetLine.Trouble.None && !v.Line.Joined && Time.realtimeSinceStartup - t0 < 45) yield return null;
        w.WriteLine("join " + v.Line.Joined + " err " + v.Line.Error);
        for (int g = 0; g < games && v.Line != null && v.Line.Error == NetLine.Trouble.None && v.Line.Joined; g++)
        {
            yield return new WaitForSecondsRealtime(host ? .5f : 1.2f); v.Ready();
            float t = Time.realtimeSinceStartup; while (!v.Fighting && v.Line.Error == NetLine.Trouble.None && Time.realtimeSinceStartup - t < 15) yield return null;
            if (!v.Fighting) { w.WriteLine("game " + g + " did not start"); break; }
            bool sm = false; int lastTurn = 0; t = Time.realtimeSinceStartup;
            while (v.Fighting && Time.realtimeSinceStartup - t < 150)
            {
                Time.timeScale = 2.5f; Step();
                if (shots && !sm && G.Score >= vsAt && v.MyTurn && G.spawner.Ready) { sm = true; yield return new WaitForSecondsRealtime(.4f); yield return Shot("vs_" + vs + "_3play"); }
                if (G.Score != lastTurn) { lastTurn = G.Score; string at = ""; foreach (var o in G.Tower) { var p = o.transform.position; at += string.Format(CultureInfo.InvariantCulture, " {0:0.00},{1:0.00},{2:0.00}", p.x, p.y, p.z); } w.WriteLine("T " + g + " " + G.Score + at); }
                if (quitMid && !host && G.Score >= 1) { w.WriteLine("quit"); w.Close(); System.Diagnostics.Process.GetCurrentProcess().Kill(); }
                yield return null;
            }
            Time.timeScale = 1;
            yield return new WaitForSecondsRealtime(.6f);
            w.WriteLine($"game {g} round {v.Me.round} seed {v.Me.seed} result {v.Result} count {G.Score} {(v.MyTurn2 ? "mover" : "watcher")} dropped {v.Dropped} end {v.Me.end}/{v.You.end} sec {(Time.realtimeSinceStartup - t).ToString("0", CultureInfo.InvariantCulture)} err {v.Line.Error}");
            if (shots) yield return Shot("vs_" + vs + "_5result");
        }
        yield return new WaitForSecondsRealtime(1); if (shots && v.Line != null && v.Line.Error != NetLine.Trouble.None) yield return Shot("vs_" + vs + "_6lost");
        w.WriteLine("end"); w.Close(); yield return new WaitForSecondsRealtime(host ? 1 : 2); v.Leave();
    }
    // -hires N：画面のN倍の大きさで、文字もくっきり描いて保存する
    IEnumerator Shot(string n)
    {
        if (hires <= 1) { yield return Plain(n); yield break; }
        var cam = Camera.main; var cv = GameObject.Find("Canvas").GetComponent<Canvas>(); float ts = Time.timeScale; Time.timeScale = 0;
        int w = Screen.width * hires, h = Screen.height * hires; var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
        cam.targetTexture = rt; cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 1.5f;
        yield return null; yield return null; yield return new WaitForEndOfFrame();
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(dir, n + ".png"), t.EncodeToPNG()); Destroy(t);
        cam.targetTexture = null; cv.renderMode = RenderMode.ScreenSpaceOverlay; rt.Release(); Destroy(rt); Time.timeScale = ts; yield return null;
    }
    // 紹介用・課金の審査用・アイコンの場面を作って撮る。 -store -hires 3 -lang ja -land JPN
    IEnumerator StoreShots()
    {
        string K(string s) => GameManager.Prefix + s; foreach (var x in new[] { "Own_starter", "Own_noads", "Tx", "StatSay", "Results" }) PlayerPrefs.DeleteKey(K(x)); for (int i = 0; i < 9; i++) PlayerPrefs.DeleteKey(K("Bg" + i));
        PlayerPrefs.SetInt(K("BgNow"), 0); PlayerPrefs.SetInt(K("Coins"), 320); PlayerPrefs.SetInt(K("BestScore"), 24); PlayerPrefs.SetInt(K("DailyDay"), 99999999); StaminaManager.Instance.RecoverFull();
        UIManager.Instance.Rebuild(); G.ShowTitle(); UIManager.Instance.OpenStore(); yield return new WaitForSeconds(1); yield return Shot("iap");
        for (int i = 1; i < 6; i++) PlayerPrefs.SetInt(K("Bg" + i), 1); PlayerPrefs.SetInt(K("Own_starter"), 1);
        G.ShowTitle(); yield return new WaitForSeconds(2); yield return Shot("title");
        yield return Tower(0, 6, 6, false); yield return Shot("day"); yield return Tower(1, 31, 31, false); yield return Shot("sunset"); yield return Tower(4, 40, 40, false); yield return new WaitForSeconds(2.2f); yield return Shot("festival");
        yield return Tower(3, 10, 10, true); yield return Shot("hard"); yield return Tower(6, 14, 14, false); yield return Shot("moon");
        G.ShowTitle(); PlayerPrefs.SetInt(K("Bg5"), 0); PlayerPrefs.SetInt(K("Coins"), 1240); UIManager.Instance.OpenShop(); for (int i = 0; i < 5; i++) UIManager.Instance.Turn(1); yield return new WaitForSeconds(3); yield return Shot("scenes");
        // アイコン：豆腐だけを単色の前で撮る（背景は tools/make_icon.py で描く）
        G.ShowTitle(); PlayerPrefs.SetInt(K("BgNow"), 0); G.ShowTitle(); GameObject.Find("Canvas").SetActive(false); foreach (var t in FindObjectsByType<Tofu>(FindObjectsSortMode.None)) t.gameObject.SetActive(false);
        float[] ox = { 0, .32f, -.22f, .3f }; for (int i = 0; i < ox.Length; i++) { var t = Tofu.Create(new Vector3(ox[i], Backdrop.BoardTop + GameConfig.SizeY * (i + .5f), 0), false); t.transform.rotation = Quaternion.Euler(0, ox[i] * 60, i == 3 ? -5 : 0); }
        yield return new WaitForSeconds(.5f); GameEffect.Instance.enabled = false; var c = Camera.main; c.fieldOfView = 24; c.transform.position = new Vector3(0, 4.4f, -14.5f); c.transform.LookAt(new Vector3(0, .95f, 0));
        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.GetComponentInParent<Tofu>() == null) r.enabled = false; c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0, 1, 0);
        var rt = new RenderTexture(2048, 2048, 24) { antiAliasing = 4 }; c.targetTexture = rt; yield return null; yield return new WaitForEndOfFrame();
        var tex = new Texture2D(2048, 2048, TextureFormat.RGB24, false); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 2048, 2048), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(Path.Combine(dir, "icon.png"), tex.EncodeToPNG());
    }
    IEnumerator Tower(int bg, int score, int blocks, bool tilt)
    {
        PlayerPrefs.SetInt(GameManager.Prefix + "BgNow", bg); PlayerPrefs.SetInt(GameManager.Prefix + "BestScore", 58); if (G.Hard != tilt) G.SetMode(tilt);
        G.ShowTitle(); G.StartGame(); var r = new System.Random(bg * 7 + 3); float x = 0, z = 0; blocks = Mathf.Min(blocks, 40);
        for (int i = 0; i < blocks; i++)
        {
            var t = Tofu.Create(new Vector3(x, Backdrop.BoardTop + GameConfig.SizeY * (i + .5f), z), false); t.transform.rotation = Quaternion.Euler(0, (float)r.NextDouble() * 24 - 12, 0);
            x = Mathf.Clamp(x + (float)r.NextDouble() * .9f - .45f, -.6f, .6f); z = Mathf.Clamp(z + (float)r.NextDouble() * .6f - .3f, -.4f, .4f);
        }
        float top = Backdrop.BoardTop + GameConfig.SizeY * blocks; G.spawner.SetY(Mathf.Max(GameConfig.SpawnHeight, top + GameConfig.SpawnClearance)); GameEffect.Instance.Snap(G.spawner.Y + GameConfig.CamAboveSpawn);
        typeof(GameManager).GetProperty("Score").SetValue(G, score); Backdrop.Instance.SetTime(score, true); UIManager.Instance.RefreshHud(false); yield return new WaitForSeconds(1.2f);
        if (tilt && G.spawner.Current != null) { var f = Tofu.Create(new Vector3(.5f, top + 2.1f, 0), false); f.transform.rotation = Quaternion.Euler(20, 15, 34); G.spawner.Clear(); yield return null; }
    }
    IEnumerator Plain(string n) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, n + ".png"), t.EncodeToPNG()); Destroy(t); }
    static void Check(bool ok, string what) { Debug.Log((ok ? "CHECK OK " : "CHECK NG ") + what); }
    void Fell(int score) { while (G.Score < score) typeof(GameManager).GetProperty("Score").SetValue(G, score); var t = Tofu.Create(new Vector3(20, 0, 0)); G.OnFell(t); }
    // 高く積んでからくずれた後のつづき：残った塔が画面に入る高さまで下がる
    IEnumerator Lower()
    {
        int c = Wallet.Coins; var g = typeof(GameManager); G.StartGame(); yield return null; float board = Backdrop.BoardTop;
        for (int i = 0; i < 3; i++) { var t = Tofu.Create(new Vector3(i * .1f, board + GameConfig.SizeY * (i + .5f), 0)); t.id = i; t.Drop(false, Vector3.zero); t.MarkLanded(); ((System.Collections.Generic.List<Tofu>)G.Tower).Add(t); }
        G.spawner.SetY(30); GameEffect.Instance.Snap(32); yield return new WaitForSeconds(.5f); Fell(0); yield return new WaitForSeconds(1.2f);
        G.ContinueGame(); yield return null; yield return null;
        var v = Camera.main.WorldToViewportPoint(new Vector3(0, G.TopY, 0)); Check(G.spawner.Y < 7 && v.y > .15f && v.y < .8f, "くずれた後は塔が見える高さへ y=" + G.spawner.Y.ToString("0.0") + " 画面=" + v.y.ToString("0.00")); yield return Shot("s0_lower");
        G.spawner.SetY(12); GameEffect.Instance.Follow(14); G.spawner.Clear(); yield return new WaitForSeconds(5.5f); Check(G.spawner.Y < 7, "遊んでいる間も下がる"); yield return Shot("s0_lower2");
        G.ShowTitle(); PlayerPrefs.SetInt(GameManager.Prefix + "Coins", c);
    }
    /// <summary>お店とコインの確かめ（全背景を撮る）。 -shots -shop</summary>
    IEnumerator Shop()
    {
        string K(string s) => GameManager.Prefix + s; PlayerPrefs.DeleteKey(K("Coins")); PlayerPrefs.DeleteKey(K("BgNow")); for (int i = 0; i < 9; i++) PlayerPrefs.DeleteKey(K("Bg" + i)); foreach (var x in new[] { "Own_starter", "Own_noads", "Tx", "DailyDay", "ShopAdDay", "ShopAds", "Results" }) PlayerPrefs.DeleteKey(K(x)); PlayerPrefs.SetInt(K("BestScore"), 5);
        StaminaManager.Instance.RecoverFull();
        G.ShowTitle(); yield return new WaitForSeconds(1); yield return Shot("s0_daily"); Wallet.TakeDaily(3); Wallet.TakeDaily(3); Check(Wallet.Coins == 60, "毎日のごほうびは1日1回 " + Wallet.Coins); PlayerPrefs.SetInt(K("Coins"), 0);
        // 勝手に止まらない・自分で押した時だけ止まる
        G.StartGame(); yield return null; foreach (var o in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) { if (o is UnityEngine.EventSystems.EventSystem) continue; o.SendMessage("OnApplicationFocus", false, SendMessageOptions.DontRequireReceiver); o.SendMessage("OnApplicationPause", true, SendMessageOptions.DontRequireReceiver); }
        yield return null; Check(!G.Paused && Time.timeScale == 1, "窓を切りかえても止まらない");
        G.SetPaused(true); yield return null; var q = G.spawner.Current; G.spawner.Release(); Check(G.Paused && Time.timeScale == 0 && G.spawner.Current == q, "押すと止まる"); yield return Shot("s0_pause");
        G.SetPaused(false); Check(!G.Paused && Time.timeScale == 1, "つづける"); G.SetPaused(true); G.ReturnToTitle(); Check(!G.Paused && Time.timeScale == 1, "止めたままタイトルへ"); yield return new WaitForSeconds(.3f);
        Check(!Wallet.Buy(1) && Wallet.Coins == 0 && !Wallet.Has(1), "0枚では買えない");
        G.StartGame(); yield return null; Fell(12); Check(Wallet.Coins == 12 && G.CoinsGot == 12, "12個で12枚 " + Wallet.Coins);
        yield return new WaitForSeconds(2.2f); yield return Shot("s0_over");
        G.ContinueGame(); yield return null; Fell(12); Check(G.State == GameState.Playing, "つづきの直後は、くずれ残りが落ちても終わらない"); yield return new WaitForSeconds(.8f); G.spawner.Release(); yield return null; Fell(15); Check(G.State == GameState.GameOver && Wallet.Coins == 15, "つづきは増えた分だけ " + Wallet.Coins);
        yield return new WaitForSeconds(1.2f); G.CoinBonus(); G.CoinBonus(); Check(Wallet.Coins == 35 && G.CoinsGot == 35, "広告は1回だけ・最低20枚 " + Wallet.Coins);
        G.StartGame(); yield return null; typeof(GameManager).GetProperty("Score").SetValue(G, 7); G.ReturnToTitle(); Check(Wallet.Coins == 42, "途中でやめても積んだ分 " + Wallet.Coins);
        yield return Lower();
        yield return new WaitForSeconds(1); UIManager.Instance.OpenShop(); yield return new WaitForSeconds(.5f);
        for (int i = 0; i < Backdrop.Themes.Length; i++) { yield return new WaitForSeconds(3); yield return Shot("s1_" + i); UIManager.Instance.Turn(1); }
        int all = 0; foreach (var t in Backdrop.Themes) all += t.price; for (int i = 0; i < 8; i++) Wallet.ShopAd(); Check(Wallet.Coins == 42 + 150, "お店の広告は1日5回 " + Wallet.Coins); PlayerPrefs.SetInt(K("Coins"), 42);
        Wallet.Try(4); G.StartGame(); Check(Backdrop.Instance.Now == 4 && !Wallet.Has(4), "ためしの背景で始まる"); yield return null; Fell(1); yield return new WaitForSeconds(1.2f); G.StartGame(); Check(Backdrop.Instance.Now == 0, "ためしは1回で終わる"); G.ReturnToTitle(); Check(Wallet.Coins == 43, "ためしの回もコイン"); PlayerPrefs.SetInt(K("Coins"), 42);
         Wallet.Add(all); G.ShowTitle(); yield return new WaitForSeconds(.4f); yield return Shot("s2_title");
        for (int i = 1; i < Backdrop.Themes.Length; i++) if (!Backdrop.Themes[i].pack) { Check(Wallet.Buy(i) && Wallet.Selected == i && !Wallet.Buy(i), "買える " + Backdrop.Themes[i].ja); G.ShowTitle(); Check(Backdrop.Instance.Now == i, "使われる"); }
        Check(Wallet.Coins == 42 && !Wallet.CanBuyAny, "ちょうど引かれる " + Wallet.Coins);
        Check(!AdManager.FullTurn(5, 5, 999) && !AdManager.FullTurn(9, 2, 999) && !AdManager.FullTurn(9, 3, 89) && AdManager.FullTurn(6, 3, 90), "全画面広告の番");
        foreach (bool rw in new[] { true, false }) { bool closed = false; UIManager.Instance.TrialAd(rw, () => closed = true); yield return null; if (!rw) yield return Shot("s2_trialad"); GameObject.Find("TrialAd").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); Check(closed, "仮の広告が閉じる"); yield return null; }
        // 課金
        UIManager.Instance.OpenStore(); yield return new WaitForSeconds(.5f); yield return Shot("s2_store");
        var st = Store.All; int pt = Backdrop.PackTheme; Check(!Wallet.Has(pt) && !Wallet.Buy(pt), "限定の背景はコインで買えない");
        Store.Instance.Buy(st[2]); Check(Wallet.Coins == 642, "コイン600 " + Wallet.Coins); Store.Instance.Buy(st[3]); Store.Instance.Buy(st[4]); Check(Wallet.Coins == 7142, "コイン2000・4500 " + Wallet.Coins);
        Check(Store.Give(st[2], "same", false) && !Store.Give(st[2], "same", false) && !Store.Give(st[2], "x", true) && Wallet.Coins == 7742, "同じ取引は2回渡さない " + Wallet.Coins);
        Store.Instance.Buy(st[0]); Store.Instance.Buy(st[0]); Check(Wallet.Coins == 8742 && Wallet.Has(pt) && Wallet.Selected == pt && Backdrop.Instance.Now == pt, "スタートパック " + Wallet.Coins);
        PlayerPrefs.DeleteKey(K("Own_starter")); Check(Store.Give(st[0], "old", true) && Wallet.Coins == 8742, "復元ではコインが増えない");
        int be = StaminaManager.Instance.Current; Store.Instance.Buy(st[1]); Check(Store.NoAds, "広告を消す"); yield return new WaitForSeconds(3); yield return Shot("s2_store2");
        G.StartGame(); Check(StaminaManager.Instance.Current == be, "まめが減らない"); yield return null; Fell(3); yield return new WaitForSeconds(2); yield return Shot("s2_over_noads"); G.ShowTitle(); yield return new WaitForSeconds(.5f); yield return Shot("s2_title_noads");
        // 記録の質問・プライバシー
        PlayerPrefs.DeleteKey(K("StatSay")); Stat.Refresh(); /* 前の回の答えを忘れる */ PlayerPrefs.SetInt(K("Results"), 2); G.ShowTitle(); Check(!Stat.ShouldAsk && !UIManager.Instance.Asking, "2回までは聞かない");
        PlayerPrefs.SetInt(K("Results"), 3); int c0 = Stat.Count; G.StartGame(); yield return null; G.ReturnToTitle(); Check(UIManager.Instance.Asking && Stat.Count == c0, "3回で聞く・答える前は送らない"); yield return new WaitForSeconds(.4f); yield return Shot("s2_ask");
        Stat.Answer(false); G.ShowTitle(); G.StartGame(); yield return null; G.ReturnToTitle(); Check(!UIManager.Instance.Asking && Stat.Count == c0, "送らない"); Stat.Answer(true); G.StartGame(); yield return null; Fell(2); Check(Stat.Count > c0, "送る " + (Stat.Count - c0));
        G.ShowTitle(); UIManager.Instance.OpenPrivacy(); yield return new WaitForSeconds(.4f); yield return Shot("s2_privacy"); G.ShowTitle();
        // 高く積んだ時の景色（夕方・夜）
        for (int i = 0; i < Backdrop.Themes.Length; i++)
        {
            Wallet.Select(i); G.ShowTitle(); GameEffect.Instance.Snap(15); Backdrop.Instance.SetTime(24, true); yield return new WaitForSeconds(3); yield return Shot("s3_" + i);
            GameEffect.Instance.Snap(38); Backdrop.Instance.SetTime(45, true); yield return new WaitForSeconds(3); yield return Shot("s4_" + i);
        }
    }
    IEnumerator Shots()
    {
        if (shop) { yield return Shop(); yield break; }
        yield return new WaitForSeconds(1.2f); yield return Shot("01_title");
        pick = "center"; G.StartGame(); yield return new WaitForSeconds(.6f); yield return Shot("02_start");
        int next = 3; float t0 = Time.time; bool air = false;
        while (Time.time - t0 < 260 && G.Score < 45)
        {
            if (G.State == GameState.GameOver) { yield return new WaitForSeconds(1.5f); if (G.CanContinue) G.ContinueGame(); else break; }
            Step(); yield return null;
            if (!air && G.Score == 2 && G.spawner.Current == null) { air = true; yield return new WaitForSeconds(.7f); yield return Shot("03_drop"); }
            if (G.Score >= next) { yield return new WaitForSeconds(.25f); yield return Shot("1_" + next.ToString("00")); next += next < 10 ? 7 : 10; }
        }
        pick = "rand"; t0 = Time.time; while (G.State == GameState.Playing && Time.time - t0 < 150) { Step(); yield return null; }
        yield return new WaitForSeconds(2.5f); yield return Shot("22_over");
    }
#else
    public static void ReadArgs() { }
    public static void Attach() { }
#endif
}
