using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>おみせ（課金）・毎日のごほうび・お知らせの一言・ためしの広告。</summary>
public partial class UIManager
{
    static string PolicyUrl => "https://harypary.github.io/tofu-puyopuyo/" + (Lang.Japanese ? "?ja" : "en.html") + "#privacy";
    GameObject storeP, daily, toast; Button[] buys; Text toastT; Coroutine toastRun;

    /// <summary>広告を消した人には「広告を見て」と書かない</summary>
    static string Ad(string ja, string en) => Store.NoAds ? Lang.T(ja, en) : Lang.T("広告を見て " + ja, "Watch ad: " + en);

    void BuildStore()
    {
        storeP = Page("Store", root, true);
        var c = Img(storeP.transform, ToonArt.Panel(Cream), new Vector2(.5f, .5f), new Vector2(0, -20), new Vector2(366, 598)).transform;
        var h = Label(c, Lang.T("おみせ", "Store"), 27, C(0xFF5A3C), 0); Place(h.rectTransform, new Vector2(.5f, 1), new Vector2(0, -38), new Vector2(200, 40));
        buys = new Button[Store.All.Length];
        for (int i = 0; i < buys.Length; i++)
        {
            var g = Store.All[i]; bool note = g.noteJa != null;
            var r = Img(c, ToonArt.Round(), new Vector2(.5f, 1), new Vector2(0, -104 - i * 84), new Vector2(336, 76)); r.color = C(i == 0 ? 0xFFD98A : 0xFFF7DE); r.pixelsPerUnitMultiplier = 2;
            var ic = Img(r.transform, i == 0 ? ToonArt.Star() : i == 1 ? ToonArt.Leaf() : ToonArt.Coin(), new Vector2(0, .5f), new Vector2(28, 0), new Vector2(38, 38)); if (i == 0) ic.color = C(0xFFC928); if (i == 1) ic.color = C(0x6FD63C);
            var n = Label(r.transform, Lang.T(g.ja, g.en), 17, ToonArt.Ink, 0, TextAnchor.MiddleLeft); Place(n.rectTransform, new Vector2(0, .5f), new Vector2(141, note ? 17 : 0), new Vector2(180, 26));
            if (note) { var d = Label(r.transform, Lang.T(g.noteJa, g.noteEn), 12, C(0x7A5A48), 0, TextAnchor.MiddleLeft); d.horizontalOverflow = HorizontalWrapMode.Wrap; Place(d.rectTransform, new Vector2(0, .5f), new Vector2(139, -14), new Vector2(176, 36)); }
            buys[i] = Btn(r.transform, "", 16, Orange, new Vector2(1, .5f), new Vector2(-56, 0), new Vector2(100, 54), () => { SoundKit.Play(Sfx.Tap); Store.Instance.Buy(g); });
            var bt = buys[i].GetComponentInChildren<Text>(); bt.resizeTextForBestFit = true; bt.resizeTextMinSize = 9; bt.resizeTextMaxSize = 16; bt.horizontalOverflow = HorizontalWrapMode.Wrap; bt.rectTransform.offsetMin = new Vector2(8, 5); bt.rectTransform.offsetMax = new Vector2(-8, 0);
        }
        Btn(c, Lang.T("復元", "Restore"), 14, Blue, new Vector2(.5f, 0), new Vector2(-118, 46), new Vector2(102, 50), () => { SoundKit.Play(Sfx.Tap); Store.Instance.Restore(); });
        Btn(c, Lang.T("プライバシー", "Privacy"), 13, Purple, new Vector2(.5f, 0), new Vector2(-4, 46), new Vector2(118, 50), () => { OpenPrivacy(); });
        Btn(c, Lang.T("とじる", "Close"), 14, Gray, new Vector2(.5f, 0), new Vector2(112, 46), new Vector2(106, 50), () => { SoundKit.Play(Sfx.Tap); Store.Instance.CancelWait(); storeP.SetActive(false); });

        // ── 毎日のごほうび ──
        daily = Page("Daily", root, true);
        var k = Img(daily.transform, ToonArt.Panel(Cream), new Vector2(.5f, .5f), Vector2.zero, new Vector2(320, 340)).transform;
        var dt = Label(k, Lang.T("きょうのごほうび", "Daily gift"), 25, C(0xFF5A3C), 0); Place(dt.rectTransform, new Vector2(.5f, 1), new Vector2(0, -44), new Vector2(300, 40));
        var ci = Img(k, ToonArt.Coin(), new Vector2(.5f, 1), new Vector2(0, -114), new Vector2(76, 76)); ci.gameObject.AddComponent<Bob>().scale = .06f;
        dailyAd = Btn(k, Ad("コイン+" + Wallet.Daily * 3, "+" + Wallet.Daily * 3 + " coins"), 18, Yellow, new Vector2(.5f, 0), new Vector2(0, 140), new Vector2(276, 66), () => AdManager.Instance.Show(AdSpot.Coin, "daily", () => TakeDaily(3)));
        dailyB = Btn(k, Lang.T("コイン+" + Wallet.Daily + " うけとる", "Take +" + Wallet.Daily), 16, Gray, new Vector2(.5f, 0), new Vector2(0, 62), new Vector2(220, 56), () => TakeDaily(1));

        toast = Img(canvas.transform, ToonArt.Panel(C(0xFFF7DE)), new Vector2(.5f, .5f), new Vector2(0, 0), new Vector2(330, 84)).gameObject; toast.GetComponent<Image>().raycastTarget = false;
        toastT = Label(toast.transform, "", 16, ToonArt.Ink, 0); toastT.horizontalOverflow = HorizontalWrapMode.Wrap; Full(toastT.rectTransform); toastT.rectTransform.offsetMin = new Vector2(16, 6); toastT.rectTransform.offsetMax = new Vector2(-16, -6); toast.SetActive(false);
        RefreshStore();
    }
    Button dailyAd, dailyB;
    void TakeDaily(int times)
    {
        if (!Wallet.DailyReady) { daily.SetActive(false); return; }
        var from = dailyB.transform.position; Wallet.TakeDaily(times); daily.SetActive(false); ask.SetActive(G.State == GameState.Title && Stat.ShouldAsk); SoundKit.Play(Sfx.Fanfare); CoinFly(from);
    }
    void ListenStore()
    {
        Store.Instance.Priced += RefreshStore;
        Store.Instance.Came += g =>
        {
            SoundKit.Play(Sfx.Fanfare); bool shown = storeP.activeSelf;
            if (g.id == "noads" && G.State != GameState.Playing) { bool sh = shop.activeSelf; Build(); if (sh) OpenShop(); storeP.SetActive(shown); }
            if (g.id == "starter" && G.State == GameState.Title) { Wallet.Select(Backdrop.PackTheme); if (shop.activeSelf) { look = Backdrop.PackTheme; RefreshShop(); } Backdrop.Instance.Show(Backdrop.PackTheme); }
            RefreshStore(); if (shown && g.coins > 0) CoinFly(storeP.transform.position); Toast(Lang.T("「" + g.ja + "」を受け取りました", g.en + " received!"));
        };
        Store.Instance.Told += s =>
        {
            RefreshStore();
            Toast(s == Store.Say.Looking ? Lang.T("お店につないでいます…", "Connecting to the store…") : s == Store.Say.NoNet ? Lang.T("ネットにつながっていません", "No internet connection") : s == Store.Say.NotReady ? Lang.T("App Store から返事がありません。\n少し待って、もう一度押してください", "The App Store did not respond.\nPlease try again shortly.")
                : s == Store.Say.Failed ? Lang.T("買えませんでした", "Purchase failed") : s == Store.Say.Pending ? Lang.T("承認を待っています。\n承認されると届きます", "Waiting for approval.\nIt will arrive once approved.") : s == Store.Say.Restored ? Lang.T("復元しました", "Purchases restored") : Lang.T("復元できませんでした", "Could not restore"));
        };
    }
    public void OpenStore() { SoundKit.Play(Sfx.Tap); storeP.SetActive(true); RefreshStore(); Stat.Screen("store"); }
    void RefreshStore()
    {
        if (buys == null || buys[0] == null) return;
        for (int i = 0; i < buys.Length; i++) { var g = Store.All[i]; bool own = g.keep && Store.Owns(g.id); buys[i].interactable = !own; buys[i].GetComponentInChildren<Text>().text = own ? Lang.T("購入ずみ", "Owned") : g.Price; }
    }
    /// <summary>短いお知らせ（いつも一番手前）</summary>
    public void Toast(string s) { toastT.text = s; toast.SetActive(true); toast.transform.SetAsLastSibling(); if (toastRun != null) StopCoroutine(toastRun); toastRun = StartCoroutine(ToastRun()); }
    IEnumerator ToastRun() { var t = toast; yield return new WaitForSecondsRealtime(2.4f); if (t != null) t.SetActive(false); }

#if UNITY_EDITOR || UNITY_STANDALONE
    /// <summary>手元の版だけ：広告が入る場所がわかる仮の画面（押すと閉じる）</summary>
    public void TrialAd(bool reward, Action done)
    {
        var p = Page("TrialAd", canvas.transform, false); p.SetActive(true); var bg = p.AddComponent<Image>(); bg.color = C(0x2B2F3A);
        var l = Label(p.transform, reward ? "ここに ごほうび広告が出ます\n（ためし版・押すと閉じる）" : "ここに 全画面広告が出ます\n（ためし版・押すと閉じる）", 20, Color.white, 0); Full(l.rectTransform);
        var b = p.AddComponent<Button>(); b.targetGraphic = bg; b.onClick.AddListener(() => { Destroy(p); done(); });
    }
#endif
}
