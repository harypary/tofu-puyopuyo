using UnityEngine;

/// <summary>コインと、持っている背景。豆腐1個＝1枚。</summary>
public static class Wallet
{
    public const int AdCoins = 30, AdBonusMin = 20, ShopAdsPerDay = 5, Daily = 20; // お店の広告1本／結果の広告の最低保証
    static string K(string s) => GameManager.Prefix + s;
    public static int Coins => PlayerPrefs.GetInt(K("Coins"), 0);
    public static void Add(int n) { if (n <= 0) return; PlayerPrefs.SetInt(K("Coins"), Coins + n); PlayerPrefs.Save(); }
    public static bool Has(int i) => i == 0 || Backdrop.Themes[i].pack ? i == 0 || Store.Owns("starter") : PlayerPrefs.GetInt(K("Bg" + i), 0) == 1;
    public static int Selected { get { int i = PlayerPrefs.GetInt(K("BgNow"), 0); return i >= 0 && i < Backdrop.Themes.Length && Has(i) ? i : 0; } }
    public static void Select(int i) { if (!Has(i)) return; PlayerPrefs.SetInt(K("BgNow"), i); PlayerPrefs.Save(); }
    public static bool Buy(int i)
    {
        int p = Backdrop.Themes[i].price; if (Has(i) || Backdrop.Themes[i].pack || Coins < p) return false;
        PlayerPrefs.SetInt(K("Coins"), Coins - p); PlayerPrefs.SetInt(K("Bg" + i), 1); Select(i); Stat.Buy(Backdrop.Themes[i].en, p); return true;
    }
    // ── 広告で1回だけためせる背景 ──
    static int trial = -1; static bool trialOn;
    public static int Scene => trial >= 0 ? trial : Selected;
    public static void Try(int i) { trial = i; trialOn = false; }
    /// <summary>遊び始め：ためす回なら使う。前の回でためし終わっていたら元に戻す</summary>
    public static void TrialStart() { if (trial < 0) return; if (trialOn) TrialEnd(); else trialOn = true; }
    public static void TrialEnd() { trial = -1; trialOn = false; }

    // ── 日ごと ──
    static int Today { get { var d = System.DateTime.Now; return d.Year * 10000 + d.Month * 100 + d.Day; } }
    public static bool DailyReady => Today > PlayerPrefs.GetInt(K("DailyDay"), 0);
    public static void TakeDaily(int times) { if (!DailyReady) return; PlayerPrefs.SetInt(K("DailyDay"), Today); Add(Daily * times); }
    public static int ShopAdsLeft => Today != PlayerPrefs.GetInt(K("ShopAdDay"), 0) ? ShopAdsPerDay : Mathf.Max(0, ShopAdsPerDay - PlayerPrefs.GetInt(K("ShopAds"), 0));
    public static void ShopAd() { int left = ShopAdsLeft; if (left <= 0) return; PlayerPrefs.SetInt(K("ShopAdDay"), Today); PlayerPrefs.SetInt(K("ShopAds"), ShopAdsPerDay - left + 1); Add(AdCoins); }

    /// <summary>いま買える背景があるか（題名のボタンに印を出す）</summary>
    public static bool CanBuyAny { get { for (int i = 0; i < Backdrop.Themes.Length; i++) if (!Has(i) && !Backdrop.Themes[i].pack && Coins >= Backdrop.Themes[i].price) return true; return false; } }
}
