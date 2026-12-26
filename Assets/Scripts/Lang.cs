using UnityEngine;

public static class Lang
{
    static int now = -1; // 0=日本語 1=英語
    public static bool Japanese
    {
        get
        {
            if (now < 0) now = PlayerPrefs.GetInt("Lang", Guess());
            return now == 0;
        }
    }
    /// <summary>はじめての言語は App Store の国で決める（あとは題名のボタンで変えられる）</summary>
    static int Guess() => Phone.InJapan ? 0 : 1;
    public static void Force(bool ja) { now = ja ? 0 : 1; }
    public static void Toggle()
    {
        now = Japanese ? 1 : 0;
        PlayerPrefs.SetInt("Lang", now); PlayerPrefs.Save(); Stat.Set("lang", now == 0 ? "ja" : "en");
    }
    public static string T(string ja, string en) => Japanese ? ja : en;
}
