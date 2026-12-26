using UnityEngine;

/// <summary>上でふわふわ動く豆腐と、真下の影。動き方は最初の版と同じ。</summary>
public class Spawner : MonoBehaviour
{
    public Tofu Current { get; private set; }
    float cool, offX, offZ, t; Transform shadow; SpriteRenderer shadowR; Tofu follow; System.Random rng = new System.Random();
    static GameManager G => GameManager.Instance;
    public float Y => transform.position.y;
    public Transform Watch; // 対戦：相手の豆腐の影
    public bool Ready => Current != null && cool <= 0;

    void Awake()
    {
        var s = new GameObject("Shadow"); s.transform.SetParent(transform); shadow = s.transform;
        shadowR = s.AddComponent<SpriteRenderer>(); shadowR.sprite = ToonArt.Dot(); s.SetActive(false);
    }
    public void Begin(int seed = 0) { rng = seed != 0 ? new System.Random(seed) : new System.Random(Random.Range(1, int.MaxValue)); cool = GameConfig.DropCooldown; SetY(GameConfig.SpawnHeight); }
    public void SetY(float y) { transform.position = new Vector3(0, y, 0); }

    public void Spawn()
    {
        Clear();
        offX = (float)rng.NextDouble() * 100; offZ = (float)rng.NextDouble() * 100; t = 0;
        Current = Tofu.Create(At()); Current.Jiggle(2.5f); Stat.Shown();
    }
    public void Clear()
    {
        if (Current != null) { Current.gameObject.SetActive(false); Destroy(Current.gameObject); }
        Current = null; follow = null; shadow.gameObject.SetActive(false);
    }
    Vector3 At()
    {
        float x = (Mathf.PerlinNoise(t * GameConfig.MoveSpeed + offX, 0) * 2 - 1) * GameConfig.MoveRange;
        float z = (Mathf.PerlinNoise(0, t * GameConfig.MoveSpeed + offZ) * 2 - 1) * GameConfig.MoveRange;
        return new Vector3(x, Y, z);
    }
    void Update()
    {
        if (G.State != GameState.Playing) { shadow.gameObject.SetActive(false); return; }
        float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return;
        if (Current != null)
        {
            t += dt; cool -= dt;
            var p = Current.transform.position; var q = At(); Current.transform.position = q;
            Current.Hover((q - p) / dt); Shade(q);
        }
        else if (Watch != null) Shade(Watch.position);
        else if (follow != null && !follow.Landed) Shade(follow.transform.position);
        else shadow.gameObject.SetActive(false);
    }
    void Shade(Vector3 p)
    {
        bool on = Physics.Raycast(p - Vector3.up * .75f, Vector3.down, out var hit, 60);
        shadow.gameObject.SetActive(on); if (!on) return;
        shadow.position = hit.point + hit.normal * .04f; shadow.rotation = Quaternion.LookRotation(-hit.normal, Vector3.forward);
        // 近づくほど小さく濃い影
        float k = Mathf.Clamp01(hit.distance / 6); shadow.localScale = Vector3.one * Mathf.Lerp(5.6f, 7.6f, k); shadowR.color = new Color(.16f, .09f, .10f, Mathf.Lerp(.75f, .5f, k));
    }
    public void Release()
    {
        if (!Ready || G.State != GameState.Playing || G.Paused) return;
        var f = Current; Current = null; follow = f; if (!G.InVersus) Stat.Dropped();
        Vector3 axis = new Vector3((float)rng.NextDouble() - .5f, (float)rng.NextDouble() - .5f, (float)rng.NextDouble() - .5f).normalized;
        f.Drop(G.Hard && !G.InVersus, axis * GameConfig.HardTorque);
        SoundKit.Play(Sfx.Drop); G.OnReleased(f);
    }
}
