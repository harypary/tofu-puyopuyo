using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System;

public class BuildScript
{
    public static void BuildIOS()
    {
        PlayerSettings.applicationIdentifier = "com.harypary.tofupuyopuyo";
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.iOS.buildNumber = Environment.GetEnvironmentVariable("BUILD_NUMBER") ?? "1";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;

        // Set 1024x1024 App Store icon
        // Unity 6: NamedBuildTarget を使用（BuildTargetGroup は deprecated）
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/AppIcon.png");
        if (icon != null)
        {
            var kind = UnityEditor.iOS.iOSPlatformIconKind.Application;
            var namedTarget = NamedBuildTarget.iOS;
            var icons = PlayerSettings.GetPlatformIcons(namedTarget, kind);
            for (int i = 0; i < icons.Length; i++)
                icons[i].SetTexture(icon);
            PlayerSettings.SetPlatformIcons(namedTarget, kind, icons);
        }

        var options = new BuildPlayerOptions
        {
            scenes    = GetEnabledScenes(),
            locationPathName = "Builds/iOS",
            target    = BuildTarget.iOS,
            options   = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Build failed: " + report.summary.result);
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
        var r = UnityEditor.Build.Player.PlayerBuildInterface.CompilePlayerScripts(new UnityEditor.Build.Player.ScriptCompilationSettings { target = BuildTarget.iOS, group = BuildTargetGroup.iOS }, "Temp/iosCheck");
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
