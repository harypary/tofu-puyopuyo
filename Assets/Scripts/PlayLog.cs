using System.IO;
using System.Text;
using UnityEngine;

/// <summary>開発用の記録（Windows版とエディタだけ）。1ゲーム1ファイル。</summary>
public static class PlayLog
{
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
    static StringBuilder sb; static float t0;
    static string F(float v) => v.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
    static void Row(string e, string p, GameManager g) => sb?.Append(F(Time.time - t0)).Append(',').Append(e).Append(',').Append(p).Append(',').Append(g == null ? 0 : g.Score).Append('\n');
    public static void Begin(bool hard) { sb = new StringBuilder("time,event,x,y,z,score\n"); t0 = Time.time; Row(hard ? "start_hard" : "start", ",,", null); }
    public static void Land(Vector3 p, GameManager g) => Row("land", F(p.x) + "," + F(p.y) + "," + F(p.z), g);
    public static void End(string why, GameManager g)
    {
        if (sb == null) return; Row(why, ",,", g);
        if (GameManager.Prefix == "")
            try { string d = Path.Combine(Application.persistentDataPath, "playlogs"); Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, System.DateTime.Now.ToString("yyyyMMdd_HHmmss", System.Globalization.CultureInfo.InvariantCulture) + ".csv"), sb.ToString()); }
            catch (System.Exception e) { Debug.LogWarning(e.Message); }
        sb = null;
    }
#else
    public static void Begin(bool hard) { }
    public static void Land(Vector3 p, GameManager g) { }
    public static void End(string why, GameManager g) { }
#endif
}
