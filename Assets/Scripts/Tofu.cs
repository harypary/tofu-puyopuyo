using System.Collections;
using UnityEngine;

/// <summary>豆腐1個。物理は箱、見た目はばねで「ぷるん」と変形させる（当たり判定は変えない）。</summary>
public class Tofu : MonoBehaviour
{
    public static readonly Vector3 Size = new Vector3(GameConfig.SizeX, GameConfig.SizeY, GameConfig.SizeZ);
    public bool Landed { get; private set; }
    public Rigidbody rb;
    public int id; // 何番目に落としたか（対戦で相手の豆腐と照らし合わせる）
    bool remote;

    MeshRenderer mr; MaterialPropertyBlock mpb; BoxCollider box;
    float squash, squashV; Vector2 shear, shearV; Vector3 lastV;
    static PhysicsMaterial pm;

    public static Tofu Create(Vector3 pos, bool physics = true)
    {
        var go = new GameObject("Tofu"); go.transform.position = pos;
        var t = go.AddComponent<Tofu>();
        go.AddComponent<MeshFilter>().sharedMesh = ToonArt.RoundBox(Size, .09f);
        t.mr = go.AddComponent<MeshRenderer>(); t.mr.sharedMaterial = ToonArt.TofuMat();
        t.mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.mpb = new MaterialPropertyBlock();
        if (physics)
        {
            if (pm == null) pm = new PhysicsMaterial { staticFriction = GameConfig.Friction, dynamicFriction = GameConfig.Friction, bounciness = 0, bounceCombine = PhysicsMaterialCombine.Minimum, frictionCombine = PhysicsMaterialCombine.Average, hideFlags = HideFlags.DontUnloadUnusedAsset };
            t.box = go.AddComponent<BoxCollider>(); t.box.size = Size; t.box.sharedMaterial = pm; t.box.enabled = false;
            var rb = t.rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true; rb.mass = 1;
            rb.interpolation = RigidbodyInterpolation.Interpolate;   // 動きをなめらかに
            rb.maxDepenetrationVelocity = 1.5f;                      // めりこみで弾け飛ばない
            rb.angularDamping = GameConfig.AirSpinDamping;
        }
        t.Push(); return t;
    }

    public void Drop(bool spin, Vector3 torque)
    {
        rb.position = transform.position;
        box.enabled = true; rb.isKinematic = false;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        if (spin) rb.AddTorque(torque, ForceMode.Impulse);
        squashV -= 2.2f;
    }

    /// <summary>対戦：相手の番の間は物理を止めて、届いた形を映す</summary>
    public void SetRemote(bool on)
    {
        remote = on; box.enabled = true;
        if (on) { rb.collisionDetectionMode = CollisionDetectionMode.Discrete; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.None; return; }
        rb.position = transform.position; rb.rotation = transform.rotation; rb.isKinematic = false; rb.linearVelocity = rb.angularVelocity = Vector3.zero;
        rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; lastV = Vector3.zero;
    }
    public void MarkLanded() { Landed = true; }

    void OnCollisionStay() { rb.angularDamping = GameConfig.TouchSpinDamping; }
    void OnCollisionExit() { rb.angularDamping = GameConfig.AirSpinDamping; }
    void OnCollisionEnter(Collision c)
    {
        rb.angularDamping = GameConfig.TouchSpinDamping;
        // ぶつかった強さに合わせて、当たった側もぷるんとする
        float hit = Mathf.Clamp(c.impulse.magnitude, 0, 11);
        if (hit > .6f) Jiggle(hit * .62f, transform.InverseTransformDirection(c.relativeVelocity) * .10f);
        if (Landed || GameManager.Instance == null) return;
        Landed = true;
        GameManager.Instance.OnLanded(this, hit);
        StartCoroutine(Settle());
    }
    /// <summary>塔が落ち着いてから1個と数える</summary>
    IEnumerator Settle()
    {
        yield return new WaitForSeconds(.4f);
        for (float t = 3; t > 0 && rb.linearVelocity.sqrMagnitude > .04f; t -= Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
        GameManager.Instance.OnPlaced(this);
    }

    public void Jiggle(float kick, Vector3 side = default) { squashV += kick; shearV += new Vector2(side.x, side.z); }
    /// <summary>浮いている間：進む向きと逆にしなり、ふるふる震える</summary>
    public void Hover(Vector3 vel)
    {
        float dt = Mathf.Min(Time.deltaTime, .033f);
        shearV += (new Vector2(-vel.x, -vel.z) * .035f - shear) * 60f * dt;
        squashV += Mathf.Sin(Time.time * 12f) * 13f * dt;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .033f); if (dt <= 0) return;
        if (Landed)
        {
            // 塔ごと揺れたとき、体が遅れてついてくる
            var a = transform.InverseTransformDirection(rb.linearVelocity - lastV); lastV = rb.linearVelocity;
            shearV -= Vector2.ClampMagnitude(new Vector2(a.x, a.z), 1) * 1.1f;
        }
        for (int i = 0; i < 2; i++)
        {
            float h = dt * .5f;
            squashV += (-170 * squash - 4.2f * squashV) * h; squash += squashV * h;
            shearV += (-130 * shear - 3.8f * shearV) * h; shear += shearV * h;
        }
        squash = Mathf.Clamp(squash, -.28f, .34f); shear = Vector2.ClampMagnitude(shear, .32f);
        Push();
        if (rb != null && !remote && transform.position.y < GameConfig.FallY) GameManager.Instance.OnFell(this);
    }
    void Push()
    {
        mpb.SetVector("_Size", Size); mpb.SetFloat("_Shear", shear.x); mpb.SetFloat("_ShearZ", shear.y); mpb.SetFloat("_Squash", squash);
        mr.SetPropertyBlock(mpb);
    }
}
