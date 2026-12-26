using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>背景のお店：うしろの景色をそのまま見ながら選ぶ。コインの表示と飛ぶ演出も。</summary>
public partial class UIManager
{
    GameObject shop, shopDot; Text shopName, coinT; Button buyB, coinAd, tryB; RectTransform coinBar; Image[] dots; int look; float coinShown = -1;

    void BuildShop()
    {
        shop = Page("Shop", root, false); var t = shop.transform;
        Btn(t, Lang.T("もどる", "Back"), 16, Gray, new Vector2(0, 1), new Vector2(66, -40), new Vector2(104, 48), () => { SoundKit.Play(Sfx.Tap); CloseShop(); });
        var c = Img(t, ToonArt.Panel(Cream), new Vector2(.5f, 0), new Vector2(0, 140), new Vector2(362, 254)).transform;
        shopName = Label(c, "", 25, ToonArt.Ink, 0); Place(shopName.rectTransform, new Vector2(.5f, 1), new Vector2(0, -44), new Vector2(220, 31));
        shopName.horizontalOverflow = HorizontalWrapMode.Overflow;
        Btn(c, "<", 26, Blue, new Vector2(0, 1), new Vector2(40, -44), new Vector2(56, 56), () => Turn(-1)); Btn(c, ">", 26, Blue, new Vector2(1, 1), new Vector2(-40, -44), new Vector2(56, 56), () => Turn(1));
        dots = new Image[Backdrop.Themes.Length];
        for (int i = 0; i < dots.Length; i++) dots[i] = Img(c, ToonArt.Disc(), new Vector2(.5f, 1), new Vector2((i - (dots.Length - 1) / 2f) * 18, -80), new Vector2(11, 11));
        buyB = Btn(c, "", 21, Orange, new Vector2(.5f, 0), new Vector2(0, 124), new Vector2(290, 66), Buy);
        coinAd = Btn(c, "", 13, Yellow, new Vector2(.5f, 0), new Vector2(76, 52), new Vector2(148, 62), () =>
            AdManager.Instance.Show(AdSpot.Coin, "shop_coin", () => { var at = coinAd.transform.position; Wallet.ShopAd(); SoundKit.Play(Sfx.Fanfare); CoinFly(at); RefreshShop(); }));
        tryB = Btn(c, Store.NoAds ? Lang.T("1回ためす", "Try once") : Lang.T("広告を見て\n1回ためす", "Watch ad:\ntry once"), 15, Green, new Vector2(.5f, 0), new Vector2(-76, 52), new Vector2(148, 62), () =>
            AdManager.Instance.Show(AdSpot.Coin, "try_scene", () => { Wallet.Try(look); SoundKit.Play(Sfx.Fanfare); UpdateUI(); Toast(Lang.T("つぎの1回は この背景で遊べます", "Your next game uses this scene")); }));
        // コインの枚数（題名・お店・結果で出す）
        coinBar = Img(root, ToonArt.Panel(Cream), new Vector2(.5f, 1), new Vector2(0, -40), new Vector2(140, 46)).rectTransform; coinBar.gameObject.AddComponent<Button>().onClick.AddListener(OpenStore);
        var pl = Img(coinBar, ToonArt.Disc(), new Vector2(1, .5f), new Vector2(-19, 0), new Vector2(24, 24)); pl.color = Green; pl.raycastTarget = false; Full(Label(pl.transform, "+", 20, Color.white, 0).rectTransform);
        Img(coinBar, ToonArt.Coin(), new Vector2(0, .5f), new Vector2(25, 0), new Vector2(30, 30)).raycastTarget = false;
        coinT = Label(coinBar, "", 19, ToonArt.Ink, 0); Place(coinT.rectTransform, new Vector2(.5f, .5f), new Vector2(3, 0), new Vector2(70, 36)); coinT.resizeTextForBestFit = true; coinT.resizeTextMaxSize = 19; coinT.resizeTextMinSize = 11; coinT.horizontalOverflow = HorizontalWrapMode.Wrap; coinShown = -1;
    }
    public void OpenShop() { SoundKit.Play(Sfx.Tap); title.SetActive(false); shop.SetActive(true); look = Wallet.Selected; RefreshShop(); Stat.Screen("scenes"); }
    void CloseShop() { Backdrop.Instance.Show(Wallet.Scene); UpdateUI(); }
    public void Turn(int d) { SoundKit.Play(Sfx.Tap); look = (look + d + dots.Length) % dots.Length; Backdrop.Instance.Show(look); RefreshShop(); }
    void Buy()
    {
        if (Backdrop.Themes[look].pack && !Wallet.Has(look)) { OpenStore(); return; }
        Wallet.TrialEnd();
        if (Wallet.Has(look)) { if (Wallet.Selected != look) { Wallet.Select(look); SoundKit.Play(Sfx.Land); } }
        else if (Wallet.Buy(look)) { SoundKit.Play(Sfx.Fanfare); foreach (var t in FindObjectsByType<TitleTofu>(FindObjectsSortMode.None)) t.GetComponent<Tofu>().Jiggle(6); }
        else SoundKit.Play(Sfx.Tap);
        RefreshShop();
    }
    void RefreshShop()
    {
        var k = Backdrop.Themes[look]; shopName.text = k.Name; shopName.fontSize = k.Name.Length > 11 ? 19 : 25; // 長い英語も1行に
        for (int i = 0; i < dots.Length; i++) dots[i].color = i == look ? C(0xFF7A2E) : Wallet.Has(i) ? C(0x35C46A) : C(0xCDB896);
        int need = k.price - Wallet.Coins; bool has = Wallet.Has(look), pack = k.pack && !has, use = Wallet.Selected == look;
        buyB.GetComponentInChildren<Text>().text = pack ? Lang.T("スタートパックで もらえる", "In the Starter Pack") : use ? Lang.T("使っています", "In use") : has ? Lang.T("これにする", "Use this") : need <= 0 ? Lang.T("コイン" + k.price + "で買う", "Buy: " + k.price + " coins") : Lang.T(k.price + "枚（あと" + need + "枚）", k.price + " coins (" + need + " more)");
        buyB.interactable = pack || !use && (has || need <= 0);
        int left = Wallet.ShopAdsLeft; string gain = Lang.T("コイン+" + Wallet.AdCoins, "+" + Wallet.AdCoins + " coins");
        coinAd.GetComponentInChildren<Text>().text = (Store.NoAds ? "" : Lang.T("広告を見て\n", "Watch ad:\n")) + gain + (Store.NoAds ? "\n" : " ") + Lang.T("(あと" + left + ")", "(" + left + ")"); coinAd.interactable = left > 0;
        ((RectTransform)coinAd.transform).anchoredPosition = new Vector2(has ? 0 : 76, 52);
    }
    void TickCoins()
    {
        bool on = G.State != GameState.Playing && !G.InVersus && !room.activeSelf && !(G.State == GameState.GameOver && !over.activeSelf); if (coinBar.gameObject.activeSelf != on) coinBar.gameObject.SetActive(on);
        int w = Wallet.Coins; if (coinShown < 0 || w < coinShown) coinShown = w;
        if (Time.unscaledTime > coinHold) coinShown = Mathf.MoveTowards(coinShown, w, Mathf.Max(12, (w - coinShown) * 5) * Time.unscaledDeltaTime);
        coinT.text = ((int)coinShown).ToString();
        if (coinAd.gameObject.activeSelf != AdManager.Instance.Ready(AdSpot.Coin)) coinAd.gameObject.SetActive(!coinAd.gameObject.activeSelf);
        bool tr = !Wallet.Has(look) && AdManager.Instance.Ready(AdSpot.Coin); if (tryB.gameObject.activeSelf != tr) tryB.gameObject.SetActive(tr);
        dailyAd.gameObject.SetActive(AdManager.Instance.Ready(AdSpot.Coin));
        if (over.activeSelf) { oAd.gameObject.SetActive(G.CanContinue && AdManager.Instance.Ready(AdSpot.Continue)); oCoinAd.gameObject.SetActive(!G.CoinAdUsed && AdManager.Instance.Ready(AdSpot.Coin)); }
    }
    float coinHold;
    /// <summary>コインが数字の所へ飛んでいく</summary>
    void CoinFly(Vector3 from) { coinHold = Time.unscaledTime + .55f; for (int i = 0; i < 9; i++) StartCoroutine(Fly(from, i * .04f)); }
    IEnumerator Fly(Vector3 from, float wait)
    {
        var i = Img(root, ToonArt.Coin(), new Vector2(.5f, .5f), Vector2.zero, new Vector2(34, 34)); i.raycastTarget = false; var r = i.rectTransform; r.position = from;
        Vector2 a = r.anchoredPosition, side = Random.insideUnitCircle * 90; r.localScale = Vector3.zero; yield return new WaitForSecondsRealtime(wait);
        if (r == null) yield break; // 言葉の切りかえ・購入で画面を作り直した時
        r.position = coinBar.position; var b = r.anchoredPosition;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .6f) { if (r == null) yield break; r.anchoredPosition = Vector2.Lerp(a, b, t * t) + side * Mathf.Sin(t * Mathf.PI); r.localScale = Vector3.one * Mathf.Min(1, t * 6); yield return null; }
        if (r != null) Destroy(r.gameObject);
    }
}
