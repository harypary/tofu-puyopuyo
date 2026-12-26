using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;

public class BuildScript
{
    public const string Bundle = "com.harypary.tofupuyopuyo";
    static string Env(string k) => Environment.GetEnvironmentVariable(k) ?? "";

    /// <summary>ビルドしても無駄になる抜けを先に見つける</summary>
    static System.Collections.Generic.List<string> Missing()
    {
        var l = new System.Collections.Generic.List<string>();
        void Need(bool ok, string what) { if (!ok) l.Add(what); }
        bool Id(string s, char mark) => System.Text.RegularExpressions.Regex.IsMatch(s ?? "", "^ca-app-pub-8388601065600220" + mark + "\\d{10}$");
        var set = System.IO.File.ReadAllText("Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset");
        Need(Id(System.Text.RegularExpressions.Regex.Match(set, @"adMobIOSAppId: *(\S*)").Groups[1].Value, '~'), "AdMob のアプリ ID");
        foreach (var u in AdManager.Units) Need(Id(u, '/'), "ごほうび広告の ID"); Need(Id(AdManager.FullUnit, '/'), "全画面広告の ID");
        Need(Application.cloudProjectId.Length == 36, "Unity Cloud の ID");
        foreach (var g in Store.All) Need(g.Sku == Bundle + "." + g.id, "課金の ID " + g.id);
        foreach (var f in new[] { "Fonts/TofuFont.ttf", "Shaders/TofuSky.shader", "Shaders/TofuToon.shader" }) Need(System.IO.File.Exists("Assets/Resources/" + f), f);
        Need(System.IO.Directory.Exists("Assets/Plugins/iOS/unity-plugin-library.xcframework"), "広告の iOS 部品");
        Need(GetEnabledScenes().Length > 0, "シーン");
        return l;
    }

    public static void BuildIOS()
    {
        var lack = Missing(); foreach (var x in lack) Debug.LogError("TOFU_LACK " + x);
        if (lack.Count > 0) throw new Exception("足りない物があります: " + string.Join("、", lack));

        var ios = NamedBuildTarget.iOS;
        PlayerSettings.SetApplicationIdentifier(ios, Bundle);
        PlayerSettings.productName = "TofuStack"; // 端末に出る名前は IOSFinish（日英）
        PlayerSettings.bundleVersion = Env("APP_VERSION") == "" ? "1.1" : Env("APP_VERSION");
        int.TryParse(Env("CM_BUILD_NUMBER") == "" ? Env("BUILD_NUMBER") : Env("CM_BUILD_NUMBER"), out int n); int.TryParse(Env("BUILD_NUMBER_BASE"), out int up);
        PlayerSettings.iOS.buildNumber = n > 0 ? (n + up).ToString() : DateTime.UtcNow.ToString("yyMMdd.HHmm");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
        PlayerSettings.iOS.targetOSVersionString = "15.0";
        PlayerSettings.iOS.appleEnableAutomaticSigning = false;
        PlayerSettings.SplashScreen.show = false;
        // 広告の部品を使う／課金の部品がレシートを分析へ送るのを止める
        PlayerSettings.SetScriptingDefineSymbols(ios, "ADMOB_ENABLED;DISABLE_RUNTIME_IAP_ANALYTICS");
        Debug.Log("TOFU_NUMBER " + PlayerSettings.bundleVersion + " (" + PlayerSettings.iOS.buildNumber + ")");

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AppIcon.png");
        if (icon == null || icon.width != 1024) throw new Exception("アイコンがありません（1024×1024）");
        var kind = UnityEditor.iOS.iOSPlatformIconKind.Application;
        var icons = PlayerSettings.GetPlatformIcons(ios, kind);
        for (int i = 0; i < icons.Length; i++) icons[i].SetTexture(icon);
        PlayerSettings.SetPlatformIcons(ios, kind, icons);

        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = GetEnabledScenes(), locationPathName = "Builds/iOS", target = BuildTarget.iOS, options = BuildOptions.None });
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
        Debug.Log("TOFU_IOS_OK");
    }

    /// <summary>手元で確かめる Windows 版</summary>
    public static void BuildWindows()
    {
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 450; PlayerSettings.defaultScreenHeight = 974;
        PlayerSettings.resizableWindow = true;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = GetEnabledScenes(), locationPathName = "Builds/Win/Tofu.exe", target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development });
        if (r.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + r.summary.result);
    }

    /// <summary>iOS 用のコードが通るかだけ確かめる（書き出しはしない）</summary>
    public static void CheckIOSCode()
    {
        var r = UnityEditor.Build.Player.PlayerBuildInterface.CompilePlayerScripts(new UnityEditor.Build.Player.ScriptCompilationSettings { target = BuildTarget.iOS, group = BuildTargetGroup.iOS, extraScriptingDefines = new[] { "ADMOB_ENABLED", "DISABLE_RUNTIME_IAP_ANALYTICS" } }, "Temp/iosCheck");
        bool ok = false; foreach (var a in r.assemblies) if (a == "Assembly-CSharp.dll") ok = true;
        Debug.Log(ok ? "IOS CODE OK" : "IOS CODE NG"); if (!ok) throw new Exception("iOS code");
    }

    static string[] GetEnabledScenes()
    {
        var list = new System.Collections.Generic.List<string>();
        foreach (var s in EditorBuildSettings.scenes)
            if (s.enabled) list.Add(s.path);
        return list.ToArray();
    }
}
