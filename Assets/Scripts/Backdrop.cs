using UnityEngine;

/// <summary>木の台と背景。背景は選べて、どれも積むほど時間がゆっくり進む。</summary>
public partial class Backdrop : MonoBehaviour
{
    public static Backdrop Instance;
    public const float BoardTop = -.5f; // 台の上の高さ（最初の版と同じ。大きさも 7×7）
    const float Lawn = -10;
    public int Now { get; private set; } = -1;
    public Theme Look => Themes[Mathf.Max(0, Now)];
    Material sky; float time, target; Transform stage; System.Random rnd; GameObject extra;
    static Color C(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);

    void Awake()
    {
        Instance = this;
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Destroy(q.GetComponent<Collider>()); q.name = "Sky"; q.transform.SetParent(Camera.main.transform, false);
        q.transform.localPosition = new Vector3(0, 0, 100); q.transform.localScale = new Vector3(400, 400, 1);
        sky = new Material(Resources.Load<Shader>("Shaders/TofuSky")); q.GetComponent<MeshRenderer>().sharedMaterial = sky;
        gameObject.AddComponent<BoxCollider>().size = new Vector3(7, 1, 7); GetComponent<BoxCollider>().center = new Vector3(0, -1, 0);
        Show(Wallet.Scene);
    }
    public void Show(int i)
    {
        if (i == Now) return; Now = i; GameEffect.Instance?.ClearAir();
        if (extra != null) { extra.SetActive(false); Destroy(extra); extra = null; }
        if (stage != null) { stage.gameObject.SetActive(false); Destroy(stage.gameObject); }
        stage = new GameObject("Stage").transform; stage.SetParent(transform, false); rnd = new System.Random(5);
        Board(Look.wood); Look.build(this); Apply();
    }
    public void SetTime(int count, bool instant) { target = Mathf.Min(count / 14f, 3); if (instant) time = target; Apply(); }
    void Update() { time = Mathf.Lerp(time, target, 1 - Mathf.Exp(-.9f * Time.deltaTime)); Apply(); }
    static Color At(int[] c, float t) { int i = Mathf.Clamp((int)t, 0, c.Length - 2); return Color.Lerp(C(c[i]), C(c[i + 1]), t - i); }
    void Apply()
    {
        sky.SetColor("_Top", At(Look.top, time)); sky.SetColor("_Bottom", At(Look.bottom, time)); sky.SetFloat("_Star", Look.stars ? Mathf.Clamp01(time - Look.starFrom) : 0); sky.SetFloat("_Scroll", 0);
        Shader.SetGlobalColor("_SceneTint", At(Look.tint, time));
    }

    // ───── 部品 ─────
    float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
    MeshRenderer Box(Vector3 p, Vector3 s, float r, int c, float line = .06f, float turn = 0)
    {
        var m = ToonArt.Block("Box", stage, p, s, r, C(c), line); if (turn != 0) m.transform.localRotation = Quaternion.Euler(0, 0, turn); return m;
    }
    MeshRenderer Ball(Vector3 p, Vector3 s, int c, float line = .02f, Transform parent = null)
    {
        var m = ToonArt.Block("Ball", parent != null ? parent : stage, p, Vector3.one, .5f, C(c), line); m.transform.localScale = s; return m;
    }
    /// <summary>夜でも明るいあかり</summary>
    MeshRenderer Lamp(Vector3 p, Vector3 s, int c) { var m = Ball(p, s, c); m.sharedMaterial = ToonArt.GlowMat(C(c)); return m; }

    void Board(int c)
    {
        int dark = Mix(c, 0x7A4A20, .28f), leg = Mix(c, 0x7A4A20, .35f);
        Box(new Vector3(0, -1, 0), new Vector3(7, 1, 7), .16f, c);
        for (int i = -2; i <= 2; i++) Box(new Vector3(i * 1.35f, BoardTop - .015f, 0), new Vector3(.05f, .04f, 6.4f), .015f, dark, 0);
        Box(new Vector3(0, -1, -3.52f), new Vector3(6.6f, .16f, .06f), .02f, dark, 0);
        foreach (float x in new[] { -2.8f, 2.8f }) foreach (float z in new[] { -2.8f, 2.8f }) Box(new Vector3(x, -5.8f, z), new Vector3(.8f, 8.8f, .8f), .15f, leg);
    }
    static int Mix(int a, int b, float t) { Color32 c = Color.Lerp(C(a), C(b), t); return c.r << 16 | c.g << 8 | c.b; }

    void Ground(int c, int spot)
    {
        Box(new Vector3(0, Lawn - 1, 40), new Vector3(200, 2, 130), .3f, c, 0);
        for (int i = 0; i < 16; i++) Ball(new Vector3(R(-16, 16), Lawn, R(-2, 34)), new Vector3(R(3, 6), .12f, R(1.5f, 3)), spot, 0);
    }
    void Path(int c) { for (int i = 0; i < 7; i++) Box(new Vector3(-1.5f + Mathf.Sin(i * 1.1f) * 1.2f, Lawn + .05f, -2 + i * 3.1f), new Vector3(1.9f, .3f, 1.5f), .14f, c); }
    void Hills(params int[] c) { for (int i = 0; i < 9; i++) Ball(new Vector3(-48 + i * 12, Lawn, 62 + (i % 2) * 8), new Vector3(26, 20 + (i * 7 % 5) * 3, 12), c[i % c.Length]); }
    void Tree(Vector3 p, float s, int a, int b2, int trunk = 0x8A5A3C)
    {
        Box(p + Vector3.up * 2.6f * s, new Vector3(.8f, 5.4f, .8f) * s, .3f * s, trunk);
        float[,] b = { { 0, 6.6f, 0, 4.6f }, { -1.9f, 5.6f, -.3f, 3.4f }, { 2, 5.7f, .2f, 3.5f }, { -.8f, 7.9f, .2f, 3 }, { 1.2f, 7.7f, -.2f, 3 } };
        for (int i = 0; i < 5; i++) Ball(p + new Vector3(b[i, 0], b[i, 1], b[i, 2]) * s, Vector3.one * b[i, 3] * s, i % 2 == 0 ? a : b2);
    }
    /// <summary>空に浮かぶもの（積み上がった先にもある）</summary>
    void Clouds(int c, int n = 26) { for (int i = 0; i < n; i++) Cloud(new Vector3(R(-16, 16), 14 + i * 3.4f, R(34, 46)), R(1.8f, 3), R(-.5f, .5f), c); }
    void Cloud(Vector3 p, float s, float v, int c)
    {
        var g = Group(p, s, v); float[] xs = { -1.3f, -.4f, .6f, 1.4f }, rs = { 1.1f, 1.8f, 1.6f, 1 };
        for (int i = 0; i < 4; i++) Ball(new Vector3(xs[i], rs[i] * .28f, i * .05f), Vector3.one * rs[i], c, 0, g);
    }
    Transform Group(Vector3 p, float s, float v)
    {
        var g = new GameObject("Drift"); g.transform.SetParent(stage, false); g.transform.localPosition = p; g.transform.localScale = Vector3.one * s; g.AddComponent<Drift>().v = v; return g.transform;
    }
    void Lantern(Vector3 p, float s, int c)
    {
        Lamp(p, new Vector3(1, 1.2f, 1) * s, c); Box(p + Vector3.up * .6f * s, new Vector3(.55f, .16f, .55f) * s, .05f, 0x4A2A20, 0); Box(p - Vector3.up * .6f * s, new Vector3(.55f, .16f, .55f) * s, .05f, 0x4A2A20, 0);
    }
}
public class Drift : MonoBehaviour
{
    public float v;
    void Update() { var p = transform.localPosition; p.x += v * Time.deltaTime; if (p.x > 26) p.x = -26; if (p.x < -26) p.x = 26; transform.localPosition = p; }
}
