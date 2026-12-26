using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>iPhone・iPad だけの機能の窓口（中身は Plugins/iOS/TofuPhone.mm）。ほかでは何もしないか、近い動きをする。</summary>
public static class Phone
{
#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void TofuTrackStart();
    [DllImport("__Internal")] [return: MarshalAs(UnmanagedType.I1)] static extern bool TofuTrackAnswered();
    [DllImport("__Internal")] [return: MarshalAs(UnmanagedType.I1)] static extern bool TofuFromTestFlight();
    [DllImport("__Internal")] static extern string TofuCountry();
    [DllImport("__Internal")] static extern void TofuSend(string text);

    public static void TrackStart() => TofuTrackStart();
    public static bool TrackAnswered => TofuTrackAnswered();
    static bool? test;
    /// <summary>開発版か TestFlight：広告はテスト用、記録には印を付ける</summary>
    public static bool Testing { get { if (test == null) test = Debug.isDebugBuild || TofuFromTestFlight(); return test.Value; } }
    /// <summary>App Store の国（JPN など）か、端末の地域（JP など）</summary>
    public static string Country { get { try { return TofuCountry() ?? ""; } catch { return ""; } } }
    static void Sheet(string s) => TofuSend(s);
#else
    public static void TestLand(string s) => land = s; // 撮影用
    public static void TrackStart() { }
    public static bool TrackAnswered => true;
    public static bool Testing => true;
    static string land; // 文化を固定する前（GameBootstrap）に読んだものを使う
    public static string Country { get { if (land == null) try { land = System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName; } catch { land = ""; } return land; } }
    static void Sheet(string s) { }
#endif
    public static bool InJapan { get { string c = Country; return c == "JPN" || c == "JP"; } }
    /// <summary>「送る」画面を出す。コピーもしておく</summary>
    public static void Share(string s) { GUIUtility.systemCopyBuffer = s; Sheet(s); }
}
