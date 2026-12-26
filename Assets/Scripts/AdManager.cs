using System;
using System.Collections;
using UnityEngine;
// 広告の部品は iPhone・iPad のビルドだけで使う（ADMOB_ENABLED は BuildScript が付ける）
#if ADMOB_ENABLED
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
#endif

public enum AdSpot { Stamina, Continue, Coin }

/// <summary>
/// 広告。順番：同意（UMP）→ トラッキングの確認（ATT）→ AdMob を始める → 先に読んでおく。
/// ごほうび広告は見終わった時だけ onReward、閉じたら必ず onClosed。準備できていない時は Ready=false（ボタンは出ない）。
/// </summary>
public class AdManager : MonoBehaviour
{
    public static AdManager Instance;
    /// <summary>同意とトラッキングの画面が終わった（記録の質問はこのあと）</summary>
    public static bool Asked { get; private set; }

    // AdSpot の順。App Store から入れた版だけが使う
    public static readonly string[] Units = { "ca-app-pub-8388601065600220/3217124301", "ca-app-pub-8388601065600220/5807958197", "ca-app-pub-8388601065600220/7660709880" };
    public const string FullUnit = "ca-app-pub-8388601065600220/2890443989";

    // 全画面：結果3回に1回・90秒あける・最初の5回と対戦では出さない
    const int FullEvery = 3, FullSkipFirst = 5; const float FullGap = 90;
    float lastAd; int since;
    /// <summary>結果の画面から次へ進む時に呼ぶ。出す番なら全画面広告のあとで next</summary>
    public void Between(Action next)
    {
        int n = PlayerPrefs.GetInt(GameManager.Prefix + "Results", 0) + 1; PlayerPrefs.SetInt(GameManager.Prefix + "Results", n); since++;
        if (Store.NoAds || !FullTurn(n, since, Time.realtimeSinceStartup - lastAd)) { next(); return; }
#if ADMOB_ENABLED
        if (showing || full == null || !full.CanShowAd()) { Stat.Ad("full", "none"); next(); return; }
        var ad = full; full = null; bool gone = false; showing = true; AudioListener.pause = true;
        void Done(bool shown) => UnityMainThreadDispatcher.Enqueue(() =>
        {
            if (gone) return; gone = true; showing = false; AudioListener.pause = false; if (shown) Seen();
            Stat.Ad("full", shown ? "shown" : "failed"); ad.Destroy(); LoadFull(); next();
        });
        ad.OnAdFullScreenContentClosed += () => Done(true); ad.OnAdFullScreenContentFailed += _ => Done(false); ad.Show();
#elif UNITY_EDITOR || UNITY_STANDALONE
        Seen(); Stat.Ad("full", "shown"); if (GameManager.Prefix != "") next(); else UIManager.Instance.TrialAd(false, next);
#else
        next();
#endif
    }
    public static bool FullTurn(int results, int since, float gap) => results > FullSkipFirst && since >= FullEvery && gap >= FullGap;
    void Seen() { lastAd = Time.realtimeSinceStartup; since = 0; }

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this; Asked = false;
        UnityMainThreadDispatcher.Enqueue(() => { }); // 受け皿を本スレッドで先に作る
    }

#if ADMOB_ENABLED
    const string TestGift = "ca-app-pub-3940256099942544/1712485313", TestFull = "ca-app-pub-3940256099942544/4411468910"; // Google 公式のテスト用
    readonly RewardedAd[] ads = new RewardedAd[3]; readonly bool[] loading = new bool[3]; readonly float[] retry = new float[3]; readonly int[] miss = new int[3]; bool showing, on;
    InterstitialAd full; bool fullLoading; float fullRetry; int fullMiss;

    IEnumerator Start()
    {
        // 返事が来ない時は8秒で先へ進む。同意の画面が出ている間は待つ
        yield return Consent(8);
        if (!Store.NoAds) { Phone.TrackStart(); while (!Phone.TrackAnswered) yield return null; }
        Asked = true; Stat.Refresh();
        // 起動した時に圏外だった・同意がまだ：題名の画面にいる時に、30秒おきに確かめ直す
        while (!ConsentInformation.CanRequestAds())
        {
            yield return new WaitForSecondsRealtime(30);
            var g = GameManager.Instance;
            if (g != null && g.State == GameState.Title && Versus.Instance.Line == null && Application.internetReachability != NetworkReachability.NotReachable) { yield return Consent(20); Stat.Refresh(); }
        }
        MobileAds.Initialize(_ => UnityMainThreadDispatcher.Enqueue(() => on = true));
    }
    // 起動のたびに同意の状態を取り直し、いる地域の人にだけ画面を出す
    IEnumerator Consent(float limit)
    {
        bool done = false, form = false, late = false; float t = 0;
        ConsentInformation.Update(new ConsentRequestParameters(), e => UnityMainThreadDispatcher.Enqueue(() =>
        {
            if (late) return;
            if (e != null) { Debug.LogWarning("[Ad] consent " + e.Message); done = true; return; }
            form = true; ConsentForm.LoadAndShowConsentFormIfRequired(x => UnityMainThreadDispatcher.Enqueue(() => { if (x != null) Debug.LogWarning("[Ad] form " + x.Message); done = true; }));
        }));
        while (!done && (form || t < limit)) { t += Time.unscaledDeltaTime; yield return null; }
        late = !done;
    }
    /// <summary>同意をやり直すボタンがいる地域か</summary>
    public static bool CanRedo => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
    public static void Redo() => ConsentForm.ShowPrivacyOptionsForm(e => UnityMainThreadDispatcher.Enqueue(() => { if (e != null) Debug.LogWarning("[Ad] options " + e.Message); Stat.Refresh(); }));

    static float Wait(int n) => Time.unscaledTime + Mathf.Min(300, 15 << Mathf.Min(n - 1, 5)); // 15秒から、続けて失敗したら最長5分
    void Load(int i)
    {
        if (Store.NoAds || loading[i]) return; loading[i] = true; ads[i]?.Destroy(); ads[i] = null;
        RewardedAd.Load(Phone.Testing ? TestGift : Units[i], new AdRequest(), (ad, err) => UnityMainThreadDispatcher.Enqueue(() =>
        {
            loading[i] = false;
            if (err != null || ad == null) { Debug.LogWarning("[Ad] load failed " + (AdSpot)i + " " + err); retry[i] = Wait(++miss[i]); return; }
            miss[i] = 0; ads[i] = ad;
        }));
    }
    void LoadFull()
    {
        if (Store.NoAds || fullLoading) return; fullLoading = true; full?.Destroy(); full = null;
        InterstitialAd.Load(Phone.Testing ? TestFull : FullUnit, new AdRequest(), (ad, err) => UnityMainThreadDispatcher.Enqueue(() =>
        {
            fullLoading = false;
            if (err != null || ad == null) { fullRetry = Wait(++fullMiss); return; }
            fullMiss = 0; full = ad;
        }));
    }
    // 無い・期限が切れた広告を読み直す
    void Update()
    {
        if (!on || showing || Store.NoAds) return; float now = Time.unscaledTime;
        for (int i = 0; i < ads.Length; i++) if (!loading[i] && now >= retry[i] && (ads[i] == null || !ads[i].CanShowAd())) Load(i);
        if (!fullLoading && now >= fullRetry && (full == null || !full.CanShowAd())) LoadFull();
    }
#else
    void Start() { Asked = true; Stat.Refresh(); }
    public static bool CanRedo => false;
    public static void Redo() { }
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
    /// <summary>place は記録用の場所の名前</summary>
    public void Show(AdSpot s, string place, Action onReward, Action onClosed = null)
    {
        if (!Ready(s)) { Stat.Ad(place, "none"); onClosed?.Invoke(); return; }
        if (Store.NoAds) { Stat.Ad(place, "free"); onReward?.Invoke(); onClosed?.Invoke(); return; }
#if ADMOB_ENABLED
        int i = (int)s; var ad = ads[i]; ads[i] = null; bool got = false, over = false; showing = true; AudioListener.pause = true;
        void Done(bool shown) => UnityMainThreadDispatcher.Enqueue(() => { if (over) return; over = true; StartCoroutine(Finish(shown)); });
        IEnumerator Finish(bool shown)
        {
            for (int k = 0; k < 20 && shown && !got; k++) yield return null; // 見終わった知らせが、閉じた後に届くことがある
            showing = false; AudioListener.pause = false; if (shown) lastAd = Time.realtimeSinceStartup; ad.Destroy(); Load(i);
            Stat.Ad(place, got ? "earned" : shown ? "closed" : "failed");
            if (got) onReward?.Invoke(); onClosed?.Invoke();
        }
        ad.OnAdFullScreenContentClosed += () => Done(true); ad.OnAdFullScreenContentFailed += _ => Done(false);
        ad.Show(_ => got = true);
#elif UNITY_EDITOR || UNITY_STANDALONE
        lastAd = Time.realtimeSinceStartup; void Done() { Stat.Ad(place, "earned"); onReward?.Invoke(); onClosed?.Invoke(); }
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
        lock (queue) queue.Enqueue(action);
        if (inst is null) { var go = new GameObject("MainThreadDispatcher"); DontDestroyOnLoad(go); inst = go.AddComponent<UnityMainThreadDispatcher>(); }
    }
    void Update()
    {
        while (true) { Action a; lock (queue) { if (queue.Count == 0) return; a = queue.Dequeue(); } try { a?.Invoke(); } catch (Exception e) { Debug.LogException(e); } }
    }
}
