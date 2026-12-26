using System;
using System.Threading.Tasks;
using UnityEngine;

public enum Sfx { Drop, Land, Fanfare, Splat, Over, Tap }

/// <summary>音は全部その場で合成する（素材ファイルなし）。</summary>
public class SoundKit : MonoBehaviour
{
    const int SR = 32000;
    static SoundKit me;
    AudioSource bgm; AudioSource[] pool = new AudioSource[8]; int next;
    AudioClip[] clips; Task<float[][]> job;

    public static bool On { get; private set; }
    void Awake()
    {
        me = this; On = PlayerPrefs.GetInt("Sound", 1) == 1;
        for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; }
        bgm = gameObject.AddComponent<AudioSource>(); bgm.loop = true; bgm.volume = .32f;
        job = Task.Run(All);
        AudioListener.volume = On ? 1 : 0;
    }
    void Update()
    {
        if (job == null || !job.IsCompleted) return;
        if (job.IsFaulted) { Debug.LogError(job.Exception); job = null; return; }
        var d = job.Result; job = null; clips = new AudioClip[d.Length];
        for (int i = 0; i < d.Length; i++) { clips[i] = AudioClip.Create("s" + i, d[i].Length, 1, SR, false); clips[i].SetData(d[i], 0); }
        bgm.clip = clips[d.Length - 1]; bgm.Play();
    }
    public static void Toggle() { On = !On; PlayerPrefs.SetInt("Sound", On ? 1 : 0); PlayerPrefs.Save(); AudioListener.volume = On ? 1 : 0; Stat.Set("sound", On ? "on" : "off"); }

    static readonly int[] Penta = { 0, 2, 4, 7, 9 };
    public static void Play(Sfx s)
    {
        if (me == null || me.clips == null) return;
        var a = me.pool[me.next = (me.next + 1) % me.pool.Length];
        a.clip = me.clips[(int)s]; a.volume = .8f;
        a.pitch = 1;
        if (s == Sfx.Land || s == Sfx.Splat) a.pitch = UnityEngine.Random.Range(.92f, 1.1f);
        a.Play();
    }

    // ───── 合成（別スレッド） ─────
    static float[][] All() => new[]
    {
        Tone(.16f, (t, k) => S(620 - 1900 * t, t) * (1 - k) * .35f),
        Tone(.34f, (t, k) => (S(150 + 60 * Mathf.Sin(t * 60) * (1 - k), t) * .8f + S(300, t) * .15f) * E(t, 11)),   // ぷるん
        Arp(new[] { 0, 4, 7, 12, 16, 19, 24 }, .07f, 523.25f, .9f),
        Tone(.38f, (t, k) => S(420 * Mathf.Exp(-6 * t) + 70, t) * E(t, 9) * .7f + N(t) * E(t, 26) * .3f),
        Arp(new[] { 9, 7, 4, 0 }, .2f, 261.6f, .9f),
        Tone(.09f, (t, k) => S(780, t) * E(t, 40) * .5f),
        Bgm()
    };
    static float S(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);
    static float E(float t, float d) => Mathf.Exp(-t * d) * Mathf.Min(1, t * 400);
    static float N(float t) => (float)(Math.Sin(t * 91234.5) * 43758.5 % 1.0);
    static float[] Tone(float len, Func<float, float, float> f)
    {
        var d = new float[(int)(len * SR)];
        for (int i = 0; i < d.Length; i++) { float t = i / (float)SR, k = i / (float)d.Length; d[i] = Mathf.Clamp(f(t, k), -1, 1) * Mathf.Min(1, (1 - k) * 20); }
        return d;
    }
    static float[] Arp(int[] n, float step, float root, float tail)
    {
        var d = new float[(int)((n.Length * step + tail) * SR)];
        for (int i = 0; i < n.Length; i++) Pluck(d, (int)(i * step * SR), root * Mathf.Pow(2, n[i] / 12f), tail, .4f);
        return d;
    }
    static void Pluck(float[] d, int at, float f, float len, float vol, bool wrap = false)
    {
        int n = (int)(len * SR);
        for (int i = 0; i < n; i++)
        {
            int j = at + i; if (j >= d.Length) { if (!wrap) break; j %= d.Length; }
            float t = i / (float)SR;
            float s = S(f, t) + .5f * S(f * 2, t) * E(t, 7) + .28f * S(f * 3, t) * E(t, 12);
            d[j] += s * E(t, 5) * vol * Mathf.Min(1, (n - i) / 400f);
        }
    }

    // ヨナ抜き音階のはずむ曲（16小節をくり返す）。数字は音階の段、. は休み
    static float[] Bgm()
    {
        const float beat = 60f / 126 / 2; // 8分音符
        string[] mel =
        {
            "5.56 7.65".Replace(" ", ""), "3.5.3..." , "2.23 5.32".Replace(" ", ""), "1.......",
            "5.567.89", "7.6.5...", "6.65 3.56".Replace(" ", ""), "5.......",
            "8.87 6.78".Replace(" ", ""), "6.5.3...", "5.56 7.89".Replace(" ", ""), "8.......",
            "9.8.7.6.", "5.6.3...", "2.35 6.53".Replace(" ", ""), "1..5.1.."
        };
        int[] bass = { 0, 0, 7, 0, 0, 5, 7, 7, 9, 5, 7, 0, 5, 0, 7, 0 };
        int bars = mel.Length; var d = new float[(int)(bars * 8 * beat * SR)];
        for (int b = 0; b < bars; b++)
        {
            for (int i = 0; i < 8; i++)
            {
                int at = (int)((b * 8 + i) * beat * SR);
                char c = i < mel[b].Length ? mel[b][i] : '.';
                if (c != '.') { int n = c - '1'; Pluck(d, at, 392f * Mathf.Pow(2, (Penta[n % 5] + 12 * (n / 5)) / 12f), .8f, .26f, true); }
                float root = 98f * Mathf.Pow(2, bass[b] / 12f);
                if (i % 4 == 0) Pluck(d, at, root, .5f, .34f, true);
                if (i % 4 == 2) { Pluck(d, at, root * 3, .22f, .09f, true); Pluck(d, at, root * 4, .22f, .09f, true); }
                Wood(d, at, i % 2 == 0 ? .05f : .10f, i % 4 == 2 ? 1250 : 900);
            }
        }
        float m = 0; foreach (var v in d) m = Mathf.Max(m, Mathf.Abs(v));
        for (int i = 0; i < d.Length; i++) d[i] *= .85f / m;
        return d;
    }
    static void Wood(float[] d, int at, float vol, float f)
    {
        for (int i = 0; i < SR / 16 && at + i < d.Length; i++) { float t = i / (float)SR; d[at + i] += S(f, t) * E(t, 70) * vol; }
    }
}
