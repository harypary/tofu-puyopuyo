using UnityEngine;

/// <summary>カメラ（最初の版と同じ位置・角度）と粒の演出。</summary>
public class GameEffect : MonoBehaviour
{
    public static GameEffect Instance;
    Camera cam; float y, targetY, shake; ParticleSystem dust, drop, petal, flake; float nextFire;

    void Awake()
    {
        Instance = this; cam = Camera.main;
        dust = Make("Dust", .55f, .42f, 2f, ToonArt.Disc()); drop = Make("Drop", .8f, .4f, 16f, ToonArt.Disc()); petal = Make("Petal", 9f, .34f, 0, ToonArt.Leaf());
        flake = Make("Flake", 10f, .3f, 0, ToonArt.Disc());
        var ro = petal.rotationOverLifetime; ro.enabled = true; ro.z = 1.6f;
    }
    ParticleSystem Make(string n, float life, float size, float grav, Sprite s)
    {
        var go = new GameObject(n); go.transform.SetParent(transform); var p = go.AddComponent<ParticleSystem>(); p.Stop();
        var m = p.main; m.loop = false; m.playOnAwake = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 400;
        m.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life); m.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size); m.startRotation = new ParticleSystem.MinMaxCurve(0, 6.28f);
        var e = p.emission; e.enabled = false; var sh = p.shape; sh.enabled = false;
        var f = p.forceOverLifetime; f.enabled = true; f.y = -grav;
        var c = p.sizeOverLifetime; c.enabled = true; c.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 1), new Keyframe(.7f, .9f), new Keyframe(1, 0)));
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = ToonArt.SpriteMat(s); r.sortingOrder = 5; return p;
    }
    static void Put(ParticleSystem p, Vector3 pos, Vector3 vel, Color c) { p.Emit(new ParticleSystem.EmitParams { position = pos, velocity = vel, startColor = c }, 1); }

    public void Snap(float camY) { y = targetY = camY; shake = 0; Place(); }
    public void Follow(float camY) { targetY = Mathf.Max(targetY, camY); }
    public void Shake(float a) { shake = Mathf.Max(shake, a); }
    void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, .05f);
        y = Mathf.Lerp(y, targetY, dt * GameConfig.CamFollowSpeed); shake = Mathf.MoveTowards(shake, 0, dt * .9f); Place();
        if (dt > 0) AirTick(dt);
    }
    public void ClearAir() { petal.Clear(); flake.Clear(); }
    static readonly Color[] Fire = { new Color(1, .45f, .45f), new Color(1, .85f, .35f), new Color(.45f, .9f, 1), new Color(.8f, .6f, 1), new Color(.55f, 1, .6f) };
    /// <summary>背景ごとに、花びら・もみじ・雪・花火・あわ</summary>
    void AirTick(float dt)
    {
        var a = Backdrop.Instance.Look.air;
        Vector3 at = new Vector3(Random.Range(2f, 12f), y + Random.Range(0f, 9f), Random.Range(3f, 12f)), v = new Vector3(Random.Range(-1.6f, -.7f), Random.Range(-1.2f, -.6f), 0);
        if (a == Air.Petal && Random.value < dt * 1.6f) Put(petal, at, v, new Color(1, .70f, .80f));
        else if (a == Air.Leaf && Random.value < dt * 2) petal.Emit(new ParticleSystem.EmitParams { position = at, velocity = v, startSize = .5f, startColor = Color.Lerp(new Color(.95f, .3f, .15f), new Color(1, .7f, .2f), Random.value) }, 1);
        else if (a == Air.Snow && Random.value < dt * 14) Put(flake, new Vector3(Random.Range(-9f, 11f), y + Random.Range(4f, 9f), Random.Range(2f, 14f)), new Vector3(Random.Range(-.7f, .2f), Random.Range(-2.2f, -1.2f), 0), Color.white);
        else if (a == Air.Bubble && Random.value < dt * 5) Put(flake, new Vector3(Random.Range(-9f, 9f), y - Random.Range(8f, 16f), Random.Range(4f, 14f)), new Vector3(Random.Range(-.2f, .2f), Random.Range(1.6f, 3f), 0), new Color(.85f, 1, 1, .55f));
        else if (a == Air.Firefly && Random.value < dt * 4) flake.Emit(new ParticleSystem.EmitParams { position = new Vector3(Random.Range(-8f, 8f), y - Random.Range(2f, 13f), Random.Range(3f, 13f)), velocity = new Vector3(Random.Range(-.5f, .5f), Random.Range(.1f, .6f), 0), startLifetime = 4, startSize = .24f, startColor = new Color(.9f, 1, .45f) }, 1);
        else if (a == Air.Firework && Time.time > nextFire)
        {
            nextFire = Time.time + Random.Range(.9f, 2.2f); var c = Fire[Random.Range(0, Fire.Length)]; var p = new Vector3(Random.Range(-14f, 14f), y + Random.Range(-1f, 11f), 48);
            for (int r = 1; r <= 3; r++) for (int i = 0; i < r * 9; i++) { float g = i * Mathf.PI * 2 / (r * 9); flake.Emit(new ParticleSystem.EmitParams { position = p, velocity = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0) * r * 2.2f, startLifetime = 1.5f, startSize = .75f, startColor = r == 2 ? Color.white : c }, 1); }
        }
    }
    void Place()
    {
        cam.transform.rotation = Quaternion.Euler(15, 0, 0);
        cam.transform.position = new Vector3(0, y, -17) + (Vector3)(Random.insideUnitCircle * (Time.timeScale > 0 ? shake : 0));
    }
    public void Land(Vector3 p, float hit)
    {
        for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); Put(dust, p + d * .8f, d * Random.Range(1f, 2.6f) + Vector3.up * Random.Range(.3f, 1.2f), new Color(1, 1, 1, .85f)); }
        Shake(.02f + hit * .006f);
    }
    public void Splash(Vector3 p) { for (int i = 0; i < 14; i++) Put(drop, p, new Vector3(Random.Range(-4f, 4f), Random.Range(4f, 10f), Random.Range(-2f, 2f)), ToonArt.White); }
}
