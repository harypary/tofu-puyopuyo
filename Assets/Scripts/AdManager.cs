using System;
using UnityEngine;
// Google Mobile Ads Unity Plugin を入れたビルドだけ ADMOB_ENABLED を付ける
#if ADMOB_ENABLED
using GoogleMobileAds.Api;
#endif

public enum AdSpot { Stamina, Continue, Coin }

/// <summary>ごほうび広告。見終わった時だけ onReward、閉じたら必ず onClosed を呼ぶ。準備できていない時は Ready=false（ボタンは押せない）。</summary>
public class AdManager : MonoBehaviour
{
    public static AdManager Instance;
    // AdSpot の順。コインの広告ユニットは AdMob で作ってから入れる（空の間はボタンが出ない）
    static readonly string[] Units = { "ca-app-pub-8388601065600220/3217124301", "ca-app-pub-8388601065600220/5807958197", "" };

    // 全画面：結果3回に1回・90秒あける・最初の5回と対戦では出さない。ID が空の間は何もしない
    const string FullUnit = ""; const int FullEvery = 3, FullSkipFirst = 5; const float FullGap = 90;
    float lastAd; int since;
    /// <summary>結果の画面から次へ進む時に呼ぶ。出す番なら全画面広告のあとで next</summary>
    public void Between(Action next)
    {
        int n = PlayerPrefs.GetInt(GameManager.Prefix + "Results", 0) + 1; PlayerPrefs.SetInt(GameManager.Prefix + "Results", n); since++;
        if (Store.NoAds || !FullTurn(n, since, Time.realtimeSinceStartup - lastAd)) { next(); return; }
#if ADMOB_ENABLED
        if (showing || full == null || !full.CanShowAd()) { if (full != null) { full.Destroy(); full = null; } LoadFull(); next(); return; }
        var ad = full; full = null; bool gone = false; showing = true;
        void Done() => UnityMainThreadDispatcher.Enqueue(() => { if (gone) return; gone = true; showing = false; Seen(); ad.Destroy(); LoadFull(); next(); });
        ad.OnAdFullScreenContentClosed += Done; ad.OnAdFullScreenContentFailed += _ => Done(); ad.Show();
#elif UNITY_EDITOR || UNITY_STANDALONE
        Seen(); if (GameManager.Prefix != "") next(); else UIManager.Instance.TrialAd(false, next);
#else
        next();
#endif
    }
    public static bool FullTurn(int results, int since, float gap) => results > FullSkipFirst && since >= FullEvery && gap >= FullGap;
    void Seen() { lastAd = Time.realtimeSinceStartup; since = 0; }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        UnityMainThreadDispatcher.Enqueue(() => { }); // 受け皿を本スレッドで先に作る
#if ADMOB_ENABLED
        MobileAds.Initialize(_ => UnityMainThreadDispatcher.Enqueue(() => { for (int i = 0; i < Units.Length; i++) Load(i); LoadFull(); }));
#endif
    }

#if ADMOB_ENABLED
    readonly RewardedAd[] ads = new RewardedAd[3]; readonly bool[] loading = new bool[3]; readonly float[] retry = new float[3]; bool showing;

    // 非パーソナライズ広告（npa=1）
    static AdRequest NonPersonalizedRequest() { var req = new AdRequest(); req.Extras.Add("npa", "1"); return req; }
    void Load(int i)
    {
        if (Units[i] == "" || loading[i]) return; loading[i] = true; ads[i]?.Destroy(); ads[i] = null;
        RewardedAd.Load(Units[i], NonPersonalizedRequest(), (ad, err) => UnityMainThreadDispatcher.Enqueue(() =>
        {
            loading[i] = false;
            if (err != null || ad == null) { Debug.LogWarning("[Ad] load failed " + (AdSpot)i + " " + err); retry[i] = Time.unscaledTime + 30; return; }
            ads[i] = ad;
        }));
    }
    InterstitialAd full; bool fullLoading; float fullRetry;
    void LoadFull()
    {
        if (FullUnit == "" || fullLoading || full != null || Store.NoAds) return; fullLoading = true;
        InterstitialAd.Load(FullUnit, NonPersonalizedRequest(), (ad, err) => UnityMainThreadDispatcher.Enqueue(() => { fullLoading = false; if (err != null || ad == null) fullRetry = Time.unscaledTime + 60; else full = ad; }));
    }
    void Update() { if (fullRetry > 0 && Time.unscaledTime > fullRetry) { fullRetry = 0; LoadFull(); } for (int i = 0; i < 3; i++) if (retry[i] > 0 && Time.unscaledTime > retry[i]) { retry[i] = 0; Load(i); } }
#endif

    public bool Ready(AdSpot s)
    {
        if (Store.NoAds) return true;
#if ADMOB_ENABLED
        var a = ads[(int)s]; return !showing && a != null && a.CanShowAd();
#elif UNITY_EDITOR || UNITY_STANDALONE
        return true; // 試作：広告なしで、すぐごほうび
#else
        return false;
#endif
    }
    public void Show(AdSpot s, Action onReward, Action onClosed = null)
    {
        if (!Ready(s)) { onClosed?.Invoke(); return; }
        if (Store.NoAds) { onReward?.Invoke(); onClosed?.Invoke(); return; }
#if ADMOB_ENABLED
        int i = (int)s; var ad = ads[i]; bool got = false; showing = true;
        void Done() => UnityMainThreadDispatcher.Enqueue(() => { if (!showing) return; showing = false; lastAd = Time.realtimeSinceStartup; if (got) onReward?.Invoke(); onClosed?.Invoke(); Load(i); });
        ad.OnAdFullScreenContentClosed += Done; ad.OnAdFullScreenContentFailed += _ => Done();
        ad.Show(_ => got = true);
#elif UNITY_EDITOR || UNITY_STANDALONE
        lastAd = Time.realtimeSinceStartup; void Done() { onReward?.Invoke(); onClosed?.Invoke(); }
        if (GameManager.Prefix != "") Done(); else UIManager.Instance.TrialAd(true, Done);
#endif
    }
}

/// <summary>広告の合図を本スレッドで受け取る</summary>
public class UnityMainThreadDispatcher : MonoBehaviour
{
    static readonly System.Collections.Generic.Queue<Action> queue = new System.Collections.Generic.Queue<Action>();
    static UnityMainThreadDispatcher inst;

    public static void Enqueue(Action action)
    {
        if (inst == null) { var go = new GameObject("MainThreadDispatcher"); DontDestroyOnLoad(go); inst = go.AddComponent<UnityMainThreadDispatcher>(); }
        lock (queue) queue.Enqueue(action);
    }
    void Update()
    {
        while (true) { Action a; lock (queue) { if (queue.Count == 0) return; a = queue.Dequeue(); } a?.Invoke(); }
    }
}
