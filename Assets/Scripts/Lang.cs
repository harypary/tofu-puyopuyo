using System.Globalization;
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
    static int Guess()
    {
        if (Application.systemLanguage == SystemLanguage.Japanese) return 0;
        try { return RegionInfo.CurrentRegion.TwoLetterISORegionName == "JP" ? 0 : 1; } catch { return 1; }
    }
    public static void Force(bool ja) { now = ja ? 0 : 1; }
    public static void Toggle()
    {
        now = Japanese ? 1 : 0;
        PlayerPrefs.SetInt("Lang", now); PlayerPrefs.Save();
    }
    public static string T(string ja, string en) => Japanese ? ja : en;
}
