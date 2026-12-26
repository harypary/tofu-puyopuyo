using System;
using System.Linq;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine.UnityConsent;
#endif

/// <summary>
/// 遊び方の記録（Unity Analytics）。「送る」と答えた人の分だけ送り、答える前の分はためない。
/// イベントと項目の一覧は store/data.md（Event Manager に登録していないものは捨てられる）。
/// </summary>
public static class Stat
{
    static string K(string s) => GameManager.Prefix + s;
    /// <summary>1=送る -1=送らない 0=まだ答えていない</summary>
    static int Say { get => PlayerPrefs.GetInt(K("StatSay"), 0); set { PlayerPrefs.SetInt(K("StatSay"), value); PlayerPrefs.Save(); } }
    public static bool Yes => Say > 0;
    // ヨーロッパなどの同意画面で「端末への保存」を断った人には、聞かないし送らない
    static bool Refused => PlayerPrefs.GetInt("IABTCF_gdprApplies", 0) == 1 && !PlayerPrefs.GetString("IABTCF_PurposeConsents", "").StartsWith("1");
    public static bool Blocked => Refused;
    public static bool ShouldAsk => Say == 0 && AdManager.Asked && !Refused && PlayerPrefs.GetInt(K("Results"), 0) >= 3;
    public static void Answer(bool yes) { Say = yes ? 1 : -1; Refresh(); }
    static bool live; public static int Count { get; private set; } // Count は自動テスト用

    public static void Ad(string target, string result) => Log("ad_view", ("target", target), ("result", result));
    public static void Shop(string target, string result) => Log("shop_step", ("target", target), ("result", result));
    public static void Versus(string target, string result, int score = 0, int secs = 0) => Log("vs_step", ("target", target), ("result", result), ("score_num", score), ("secs", secs));
    public static void Buy(string target, int coins) => Log("coin_buy", ("target", target), ("coins", coins));
    public static void Screen(string target) => Log("screen_view", ("target", target));
    public static void Set(string target, string result) => Log("setting_change", ("target", target), ("result", result));

    // ── 1回の遊びのまとめ ──
    static float began, shownAt; static string waits = "", offs = ""; static Vector3 last;
    public static void RunBegin() { began = Time.time; waits = offs = ""; last = Vector3.zero; }
    public static void Shown() => shownAt = Time.time;
    /// <summary>落とすまで迷った時間（0.1秒）</summary>
    public static void Dropped() { if (waits.Length < 240) waits += (waits == "" ? "" : ",") + Mathf.RoundToInt((Time.time - shownAt) * 10); }
    /// <summary>1つ前の豆腐からの横のずれ（cm）</summary>
    public static void Placed(Vector3 p) { if (offs.Length < 240) offs += (offs == "" ? "" : ",") + Mathf.RoundToInt(new Vector2(p.x - last.x, p.z - last.z).magnitude * 100); last = p; }
    public static void RunEnd(string why, GameManager g, int continues)
    {
        if (!live) return; int nth = PlayerPrefs.GetInt(K("RunNo"), 0) + 1; PlayerPrefs.SetInt(K("RunNo"), nth);
        Log("run_end", ("mode", g.Hard ? "hard" : "normal"), ("why", why), ("score_num", g.Score), ("best_num", g.BestScore), ("secs", Mathf.RoundToInt(Time.time - began)), ("conts", continues), ("nth", nth), ("coins", Wallet.Coins),
            ("detail", "{\"bg\":\"" + Backdrop.Themes[Backdrop.Instance.Now].en + "\",\"wait\":[" + waits + "],\"off\":[" + offs + "]}"));
    }

#if UNITY_IOS && !UNITY_EDITOR
    static bool opening;
    static void Permit(bool on) => EndUserConsent.SetConsentState(new ConsentState { AnalyticsIntent = on ? ConsentStatus.Granted : ConsentStatus.Denied, AdsIntent = ConsentStatus.Denied });
    /// <summary>答えと同意に合わせて、始める・やめる・消すよう頼む</summary>
    public static async void Refresh()
    {
        if (!AdManager.Asked || opening) return;
        bool want = Yes && !Refused;
        if (!want) { live = false; Permit(false); if (PlayerPrefs.GetInt("StatSent", 0) == 0) return; } // 一度も送っていない
        opening = true;
        try
        {
            if (want) Permit(true);
            if (UnityServices.State != ServicesInitializationState.Initialized) await UnityServices.InitializeAsync();
            if (want) { PlayerPrefs.SetInt("StatSent", 1); live = true; }
            else if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                // やめた人は、これまでの分も消すよう頼む。届くまで起動のたびに頼み直す（2＝届いた）
                if (PlayerPrefs.GetInt("unity.services.analytics.data_deletion_status", 0) == 2) PlayerPrefs.DeleteKey("StatSent");
                else AnalyticsService.Instance.RequestDataDeletion();
            }
        }
        catch (Exception e) { Debug.LogWarning("[Stat] " + e.GetType().Name); }
        opening = false; if (want != (Yes && !Refused)) Refresh();
    }
    static void Log(string name, params (string k, object v)[] a)
    {
        if (!live) return;
        try { var e = new CustomEvent(name); foreach (var (k, v) in a) e.Add(k, v); if (Phone.Testing) e.Add("tf", 1); AnalyticsService.Instance.RecordEvent(e); } catch (Exception x) { Debug.LogWarning("[Stat] " + x.GetType().Name); }
    }
#else
    public static void Refresh() { live = Yes && AdManager.Asked && !Refused; }
    static void Log(string name, params (string k, object v)[] a) { if (!live) return; Count++; Debug.Log("STAT " + name + " " + string.Join(" ", a.Select(z => z.k + "=" + z.v))); }
#endif
}
