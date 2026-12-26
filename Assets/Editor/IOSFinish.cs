#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

/// <summary>書き出した Xcode の仕上げ：日英のアプリ名・広告の確認の文・暗号の申告・ATT の部品。</summary>
public static class IOSFinish
{
    static readonly string[,] Words =
    {
        { "en", "Tofu Stack", "Your choice helps us show ads that suit you. The game plays the same either way." },
        { "ja", "おとうふつみつみ", "あなたに合った広告を出すために使います。許可しなくても、同じように遊べます。" },
    };

    [PostProcessBuild(60)]
    public static void Run(BuildTarget target, string dir)
    {
        if (target != BuildTarget.iOS) return;
        string plist = Path.Combine(dir, "Info.plist"); var d = new PlistDocument(); d.ReadFromFile(plist);
        d.root.SetString("CFBundleDevelopmentRegion", "en"); d.root.SetString("CFBundleDisplayName", Words[0, 1]);
        d.root.SetString("NSUserTrackingUsageDescription", Words[0, 2]);
        d.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
        var langs = d.root.CreateArray("CFBundleLocalizations"); for (int i = 0; i < 2; i++) langs.AddString(Words[i, 0]);
        d.WriteToFile(plist);

        string path = PBXProject.GetPBXProjectPath(dir); var p = new PBXProject(); p.ReadFromFile(path);
        for (int i = 0; i < 2; i++)
        {
            string folder = Words[i, 0] + ".lproj"; Directory.CreateDirectory(Path.Combine(dir, folder));
            File.WriteAllText(Path.Combine(dir, folder, "InfoPlist.strings"), "CFBundleDisplayName = \"" + Words[i, 1] + "\";\nNSUserTrackingUsageDescription = \"" + Words[i, 2] + "\";\n");
            p.AddFileToBuild(p.GetUnityMainTargetGuid(), p.AddFolderReference(folder, folder));
        }
        p.AddFrameworkToProject(p.GetUnityFrameworkTargetGuid(), "AppTrackingTransparency.framework", false);
        p.WriteToFile(path);
    }
}
#endif
