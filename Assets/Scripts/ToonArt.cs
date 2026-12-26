using System.Collections.Generic;
using UnityEngine;

/// <summary>形・画面用の絵を全部コードで作る。</summary>
public static class ToonArt
{
    public static readonly Color Ink = new Color(.29f, .15f, .10f);
    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    // ───── 角の丸い箱 ─────
    public static Mesh RoundBox(Vector3 s, float r)
    {
        string key = s.ToString("F3") + r;
        if (meshes.TryGetValue(key, out var m) && m != null) return m;
        var h = s * .5f; r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)));
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        Vector3[] ax = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (var f in ax)
        {
            Vector3 u = Mathf.Abs(f.y) > .5f ? Vector3.right : Vector3.up;
            Vector3 w = Vector3.Cross(f, u);
            float[] cu = Steps(Mathf.Abs(Vector3.Dot(h, Abs(u))), r), cw = Steps(Mathf.Abs(Vector3.Dot(h, Abs(w))), r);
            int b = v.Count, W = cw.Length;
            foreach (float a in cu) foreach (float c in cw)
            {
                Vector3 p = Vector3.Scale(f, h) + u * a + w * c;
                Vector3 inn = new Vector3(Cl(p.x, h.x - r), Cl(p.y, h.y - r), Cl(p.z, h.z - r));
                Vector3 nn = (p - inn).normalized;
                n.Add(nn); v.Add(inn + nn * r);
            }
            for (int i = 0; i + 1 < cu.Length; i++) for (int j = 0; j + 1 < W; j++)
            {
                int q = b + i * W + j;
                t.AddRange(new[] { q, q + W, q + 1, q + 1, q + W, q + W + 1 });
            }
        }
        // 向きを確かめて裏返しを直す
        for (int i = 0; i < t.Count; i += 3)
        {
            var g = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
            if (Vector3.Dot(g, n[t[i]] + n[t[i + 1]] + n[t[i + 2]]) < 0) { int x = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = x; }
        }
        m = new Mesh { name = "RoundBox", hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetVertices(v); m.SetNormals(n); m.SetTriangles(t, 0); m.RecalculateBounds();
        var bd = m.bounds; bd.Expand(1f); m.bounds = bd;
        meshes[key] = m; return m;
    }
    static Vector3 Abs(Vector3 a) => new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z));
    static float Cl(float a, float b) => Mathf.Clamp(a, -b, b);
    static float[] Steps(float h, float r)
    {
        var l = new List<float>(); const int c = 5, mid = 5;
        for (int i = 0; i < c; i++) l.Add(-h + r - r * Mathf.Tan((1 - i / (float)c) * Mathf.PI / 4));
        for (int i = 0; i <= mid; i++) l.Add(Mathf.Lerp(-h + r, h - r, i / (float)mid));
        for (int i = 1; i <= c; i++) l.Add(h - r + r * Mathf.Tan(i / (float)c * Mathf.PI / 4));
        return l.ToArray();
    }

    // ───── 3Dの材料 ─────
    public static Material Mat(Color body, Color band, float bandOn = 0, float speck = 0, float line = .055f, Color? shade = null)
    {
        string key = ColorUtility.ToHtmlStringRGB(body) + ColorUtility.ToHtmlStringRGB(band) + bandOn + "_" + speck + "_" + line;
        if (mats.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(Resources.Load<Shader>("Shaders/TofuToon")) { hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetColor("_BaseColor", body); m.SetColor("_BandColor", band);
        m.SetFloat("_Band", bandOn); m.SetFloat("_Speck", speck); m.SetFloat("_Line", line);
        m.SetColor("_LineColor", Ink); m.SetColor("_ShadeColor", shade ?? new Color(.80f, .76f, .86f));
        mats[key] = m; return m;
    }

    /// <summary>白い豆腐（顔も模様もなし、ふちはうすい生成り色）</summary>
    public static readonly Color White = new Color(1f, .995f, .97f), Edge = new Color(.56f, .46f, .36f);
    static Material tofu;
    public static Material TofuMat()
    {
        if (tofu != null) return tofu;
        tofu = new Material(Resources.Load<Shader>("Shaders/TofuToon")) { hideFlags = HideFlags.DontUnloadUnusedAsset };
        tofu.SetColor("_BaseColor", White); tofu.SetColor("_ShadeColor", new Color(.89f, .845f, .765f)); tofu.SetColor("_LineColor", Edge); tofu.SetFloat("_Line", .04f); tofu.SetFloat("_Soft", 1);
        return tofu;
    }

    /// <summary>夜でも明るいもの（あかり）</summary>
    public static Material GlowMat(Color c)
    {
        string key = "glow" + ColorUtility.ToHtmlStringRGB(c); if (mats.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(Resources.Load<Shader>("Shaders/TofuToon")) { hideFlags = HideFlags.DontUnloadUnusedAsset };
        m.SetColor("_BaseColor", Color.Lerp(c, Color.white, .3f)); m.SetColor("_ShadeColor", c); m.SetColor("_LineColor", Ink); m.SetFloat("_Line", .03f); m.SetFloat("_Soft", 1); mats[key] = m; return m;
    }

    public static MeshRenderer Block(string name, Transform parent, Vector3 pos, Vector3 size, float r, Color c, float line = .055f)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false); go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = RoundBox(size, r);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = Mat(c, c, 0, 0, line);
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return mr;
    }

    static void Over(ref Color b, Color f, float a)
    {
        if (a <= 0) return;
        float o = a + b.a * (1 - a);
        b = new Color((f.r * a + b.r * b.a * (1 - a)) / o, (f.g * a + b.g * b.a * (1 - a)) / o, (f.b * a + b.b * b.a * (1 - a)) / o, o);
    }
    static float Cov(float d, float aa) => Mathf.Clamp01(.5f - d / aa * .5f);
    // ───── 画面用の絵 ─────
    static float Box(Vector2 p, Vector2 h, float r)
    {
        var q = new Vector2(Mathf.Abs(p.x) - h.x + r, Mathf.Abs(p.y) - h.y + r);
        return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - r;
    }
    static Sprite Make(string key, int w, int h, System.Func<Vector2, Color> f, Vector4 border = default)
    {
        if (sprites.TryGetValue(key, out var s) && s != null) return s;
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontUnloadUnusedAsset };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = f(new Vector2(x + .5f - w * .5f, y + .5f - h * .5f));
        t.SetPixels(px); t.Apply();
        s = Sprite.Create(t, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 200, 0, SpriteMeshType.FullRect, border);
        s.hideFlags = HideFlags.DontUnloadUnusedAsset; sprites[key] = s; return s;
    }
    /// <summary>白い角丸（色は Image で付ける）</summary>
    public static Sprite Round() => Make("round", 96, 96, p => new Color(1, 1, 1, Cov(Box(p, new Vector2(47, 47), 40), 1)), Vector4.one * 44);
    /// <summary>濃いふち＋下の厚みがあるボタン</summary>
    public static Sprite Button(Color c) => Make("btn" + ColorUtility.ToHtmlStringRGB(c), 112, 120, p =>
    {
        Color o = new Color(Ink.r, Ink.g, Ink.b, 0);
        Over(ref o, Ink, Cov(Box(p, new Vector2(55, 59), 42), 1));
        Over(ref o, Color.Lerp(c, new Color(.25f, .05f, .15f), .35f), Cov(Box(p, new Vector2(48, 52), 36), 1));
        Over(ref o, c, Cov(Box(p - new Vector2(0, 7), new Vector2(48, 45), 36), 1));
        Over(ref o, Color.Lerp(c, Color.white, .45f), .8f * Cov(Mathf.Max(Box(p - new Vector2(0, 7), new Vector2(43, 40), 32), 34 - p.y), 1));
        return o;
    }, new Vector4(50, 52, 50, 52));
    public static Sprite Panel(Color c) => Make("pan" + ColorUtility.ToHtmlStringRGB(c), 112, 112, p =>
    {
        Color o = new Color(Ink.r, Ink.g, Ink.b, 0);
        Over(ref o, Ink, Cov(Box(p, new Vector2(55, 55), 40), 1));
        Over(ref o, c, Cov(Box(p, new Vector2(49, 49), 34), 1));
        return o;
    }, Vector4.one * 48);
    public static Sprite Dot() => Make("dot", 64, 64, p => { float a = Mathf.Clamp01(1 - p.magnitude / 31f); return new Color(1, 1, 1, a * a * (3 - 2 * a)); });
    public static Sprite Disc() => Make("disc", 64, 64, p => new Color(1, 1, 1, Cov(p.magnitude - 30, 1)));
    public static Sprite Coin() => Make("coin", 96, 96, p =>
    {
        Color o = new Color(Ink.r, Ink.g, Ink.b, 0); float d = p.magnitude;
        Over(ref o, Ink, Cov(d - 46, 1)); Over(ref o, new Color(1, .77f, .16f), Cov(d - 40, 1)); Over(ref o, new Color(1, .91f, .45f), Cov((p - new Vector2(-2, 3)).magnitude - 31, 1));
        Over(ref o, new Color(.93f, .62f, .08f), Cov(Mathf.Abs(Box(p, new Vector2(17, 12), 4)) - 3, 1)); return o;
    });
    public static Sprite Leaf() => Make("leaf", 64, 64, p => { float d = Mathf.Max((p - new Vector2(0, -20)).magnitude, (p - new Vector2(0, 20)).magnitude) - 34; return new Color(1, 1, 1, Cov(d, 1)); });
    public static Sprite Star() => Make("star", 96, 96, p =>
    {
        float a = Mathf.Atan2(p.x, p.y), s = Mathf.PI * 2 / 5; a = Mathf.Abs(Mathf.Repeat(a + s / 2, s) - s / 2);
        Vector2 q = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * p.magnitude, A = new Vector2(0, 40), B = new Vector2(Mathf.Sin(s / 2), Mathf.Cos(s / 2)) * 20;
        Vector2 e = (B - A).normalized; float d = (q.x - A.x) * -e.y + (q.y - A.y) * e.x;
        Color o = new Color(Ink.r, Ink.g, Ink.b, 0);
        Over(ref o, Ink, Cov(d - 5, 1)); Over(ref o, Color.white, Cov(d, 1)); return o;
    });
    /// <summary>画面の部品に使う白い豆腐の絵</summary>
    public static Sprite Icon() => Make("icon", 144, 92, p =>
    {
        Vector2 h = new Vector2(62, 36); Color o = new Color(Edge.r, Edge.g, Edge.b, 0);
        Over(ref o, Edge, Cov(Box(p, h + Vector2.one * 5, 13), 1)); Over(ref o, new Color(.92f, .885f, .82f), Cov(Box(p, h, 9), 1));
        Over(ref o, White, Cov(Box(p - new Vector2(0, 14), h - new Vector2(0, 14), 9), 1)); return o;
    });

    public static Material SpriteMat(Sprite s)
    {
        string key = "sp" + s.texture.GetInstanceID();
        if (mats.TryGetValue(key, out var m) && m != null) return m;
        m = new Material(Shader.Find("Sprites/Default")) { mainTexture = s.texture, hideFlags = HideFlags.DontUnloadUnusedAsset };
        mats[key] = m; return m;
    }
}
