using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 友達との対戦：1つの塔に交互に置き、落とした方が負け。
/// 物理は「いま置く番の人」の端末だけが計算し、相手はその塔を映すだけ。落ち着いたら塔ごと番を渡すので、2人の塔はずれない。
/// </summary>
public class Versus : MonoBehaviour
{
    public static Versus Instance;
    public const float TurnTime = 10; // 番の持ち時間（過ぎたら自動で落ちる）

    [Serializable]
    public class Status
    {
        public int seq, ready, round, seed;
        public int turn;             // 積み終わった個数（＝何番目の番か）
        public int end;              // 0=続行 1=作った側の負け 2=入った側の負け
        public int hov, hx, hy, hz;  // 浮いている豆腐（mm）
        public int lands, hit;       // 着地した回数と強さ（音と揺れ用）
        public int first;            // tower の先頭の番号
        public string tower = "";    // 位置と向き（1個12バイト）
    }

    public NetLine Line { get; private set; }
    public Status Me { get; private set; } = new Status();
    public Status You { get; private set; } = new Status();
    public int Wins { get; private set; }
    public int Losses { get; private set; }
    public int Result { get; private set; }    // 0=なし 1=勝ち 2=負け
    public bool Fighting { get; private set; }
    public float CountIn { get; private set; }
    public float TurnLeft { get; private set; }
    /// <summary>自分が置く番か（始まる人は回ごとに種で決まる）</summary>
    public bool MyTurn => Fighting && CountIn <= 0 && ((Me.turn + Me.seed) % 2 == 0) == Line.Host;
    public bool MyTurn2 => ((Me.turn + Me.seed) % 2 == 0) == Line.Host; // 決着後の記録用
    public bool Dropped { get; private set; }  // この番でもう落としたか
    static GameManager G => GameManager.Instance;
    float sendT, endT;

    void Awake() { Instance = this; }

    public void Open(bool host, string code)
    {
        Leave(); Line = new NetLine(host, code);
        Me = new Status(); You = new Status(); Wins = Losses = 0; Result = 0; Fighting = false;
    }
    public void Leave()
    {
        Line?.Close(); Line = null; Fighting = false; CountIn = 0; Result = 0; ClearRemote();
    }
    public bool IReady => Me.ready > Me.round;
    public bool YouReady => You.ready > Me.round;
    public void Ready() { Me.ready = Me.round + 1; sendT = 0; }

    void Begin(int round, int seed)
    {
        Me = new Status { seq = Me.seq, ready = Mathf.Max(Me.ready, round), round = round, seed = seed };
        Result = 0; sendT = 0; endT = 0; Dropped = false; ClearRemote();
        CountIn = 3; Fighting = true;
        G.StartVersus(seed);
    }

    void Update()
    {
        if (Line == null) return;
        float dt = Time.unscaledDeltaTime;
        Line.Tick(dt);
        string s = Line.Read(); bool fresh = false;
        if (s != null)
            try { var n = JsonUtility.FromJson<Status>(s); if (n != null && n.seq > You.seq) { You = n; fresh = true; } }
            catch (Exception e) { Debug.LogWarning("[Net] bad data " + e.Message); }
        if (Line.Error != NetLine.Trouble.None) { if (Fighting) { Fighting = false; CountIn = 0; ClearRemote(); G.StopVersus(); } return; }

        // 始まり：両方の準備ができたら、部屋を作った側が合図を出す
        if (!Fighting && Line.Joined)
        {
            if (Line.Host) { if (IReady && YouReady) Begin(Me.round + 1, UnityEngine.Random.Range(1, int.MaxValue)); }
            else if (You.round > Me.round && IReady) Begin(You.round, You.seed);
        }
        if (Fighting)
        {
            if (CountIn > 0) { if ((CountIn = Mathf.Max(0, CountIn - Mathf.Min(dt, .1f))) <= 0 && MyTurn) TakeTurn(); }
            else Play(dt, fresh);
        }
        if ((sendT -= dt) <= 0) { sendT = MyTurn ? .07f : .12f; Me.seq++; if (Fighting && MyTurn) Pack(); Line.Send(JsonUtility.ToJson(Me)); }
    }

    void Play(float dt, bool fresh)
    {
        if (You.round == Me.round && !MyTurn && fresh)
        {
            if (You.turn >= Me.turn) Unpack();
            if (You.end != 0 && Me.end == 0) Me.end = You.end;
            else if (You.turn > Me.turn)
            {
                // 相手が置き終わった：最後の形に合わせて、番を受け取る
                Me.turn = You.turn; Settle(); G.VersusPlaced(Me.turn); if (MyTurn) TakeTurn();
            }
        }
        if (Fighting && !MyTurn) TickRemote(dt);
        if (MyTurn && Me.end == 0 && !Dropped && (TurnLeft -= Time.deltaTime) <= 0) G.spawner.Release();
        if (Me.end != 0 && (endT += dt) > 1.3f) Finish(); // くずれる所を見せてから
    }
    void TakeTurn() { Dropped = false; TurnLeft = TurnTime; ClearRemote(); G.VersusTurn(); }
    /// <summary>落とした（GameManager から）</summary>
    public void OnDrop() { Dropped = true; sendT = 0; }
    public void OnLand(float hit) { Me.lands++; Me.hit = Mathf.RoundToInt(hit * 100); sendT = 0; }
    /// <summary>無事に積めた：塔ごと相手へ渡す</summary>
    public void Pass() { Pack(); Me.turn++; Me.hov = 0; sendT = 0; }
    /// <summary>豆腐が落ちた：最後に置いた人の負け</summary>
    public void Fell()
    {
        if (!Fighting || Me.end != 0) return;
        bool mine = Dropped; Me.end = mine == Line.Host ? 1 : 2; sendT = 0;
    }
    void Finish()
    {
        if (MyTurn) Pack(); sendT = 0;
        Result = (Me.end == 1) == Line.Host ? 2 : 1;
        if (Result == 1) Wins++; else Losses++;
        Fighting = false; ClearRemote(); G.StopVersus();
    }

    // ───── 塔をまとめる・映す ─────
    const int MaxSend = 44; // 1回に送れる大きさまで（新しい方から。下の古い豆腐はほとんど動かない）
    static short S(float v) => (short)Mathf.Clamp(Mathf.RoundToInt(v), short.MinValue, short.MaxValue);
    void Pack()
    {
        var l = G.Tower; int from = Mathf.Max(0, l.Count - MaxSend), n = 0; var b = new byte[(l.Count - from) * 13]; Me.first = from < l.Count ? l[from].id : Me.turn;
        void Put(short v) { b[n++] = (byte)v; b[n++] = (byte)(v >> 8); }
        for (int i = from; i < l.Count; i++)
        {
            var t = l[i].transform; var p = t.position; var q = t.rotation; if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
            b[n++] = (byte)(l[i].id - Me.first); // くずれた時は番号がとぶ
            Put(S(p.x * 1000)); Put(S(p.y * 1000 - 20000)); Put(S(p.z * 1000)); Put(S(q.x * 32767)); Put(S(q.y * 32767)); Put(S(q.z * 32767));
        }
        Me.tower = Convert.ToBase64String(b);
        var c = G.spawner.Current; Me.hov = c != null ? 1 : 0; Me.hy = Mathf.RoundToInt(G.spawner.Y * 1000);
        if (c != null) { Me.hx = Mathf.RoundToInt(c.transform.position.x * 1000); Me.hz = Mathf.RoundToInt(c.transform.position.z * 1000); }
    }

    class Pose { public Vector3 p0, p1; public Quaternion q0, q1; }
    readonly Dictionary<Tofu, Pose> poses = new Dictionary<Tofu, Pose>();
    Tofu ghost; Vector3 g0, g1; float since, gap = .08f; int seenLands;
    void ClearRemote() { poses.Clear(); if (ghost != null) { ghost.gameObject.SetActive(false); Destroy(ghost.gameObject); } ghost = null; if (G != null && G.spawner != null) G.spawner.Watch = null; if (Line == null || CountIn > 0 || !Fighting) seenLands = 0; }
    void Unpack()
    {
        byte[] b; try { b = Convert.FromBase64String(You.tower ?? ""); } catch { return; }
        gap = Mathf.Clamp(Mathf.Lerp(gap, since, .2f), .05f, .2f); since = 0;
        var here = new HashSet<int>(); int n = 0; short Get() { short v = (short)(b[n] | b[n + 1] << 8); n += 2; return v; }
        while (n + 13 <= b.Length)
        {
            int id = You.first + b[n++]; here.Add(id);
            var p = new Vector3(Get() / 1000f, (Get() + 20000) / 1000f, Get() / 1000f); var q = new Quaternion(Get() / 32767f, Get() / 32767f, Get() / 32767f, 0);
            q.w = Mathf.Sqrt(Mathf.Max(0, 1 - q.x * q.x - q.y * q.y - q.z * q.z)); q = q.normalized;
            Tofu t = null; foreach (var o in G.Tower) if (o.id == id) { t = o; break; }
            if (t == null)
            {
                t = G.VersusRemote(id, ghost != null ? ghost.transform.position : p); SoundKit.Play(Sfx.Drop); G.spawner.Watch = t.transform;
                if (ghost != null) { ghost.gameObject.SetActive(false); Destroy(ghost.gameObject); ghost = null; }
            }
            poses[t] = new Pose { p0 = t.transform.position, q0 = t.transform.rotation, p1 = p, q1 = q };
        }
        for (int i = G.Tower.Count - 1; i >= 0; i--) { var t = G.Tower[i]; if (t.id >= You.first && !here.Contains(t.id)) { poses.Remove(t); G.VersusLost(t); } }
        if (You.hov == 1 && You.turn == Me.turn)
        {
            g1 = new Vector3(You.hx, You.hy, You.hz) / 1000f;
            if (ghost == null) { ghost = Tofu.Create(g1, false); ghost.Jiggle(2.5f); g0 = g1; G.spawner.Watch = ghost.transform; }
            else g0 = ghost.transform.position;
            G.VersusHeight(You.hy / 1000f);
        }
        if (You.lands > seenLands) { seenLands = You.lands; G.VersusLanded(You.hit / 100f); G.spawner.Watch = null; }
    }
    void TickRemote(float dt)
    {
        since += dt; float k = Mathf.Clamp01(since / gap);
        foreach (var e in poses) if (e.Key != null) e.Key.transform.SetPositionAndRotation(Vector3.Lerp(e.Value.p0, e.Value.p1, k), Quaternion.Slerp(e.Value.q0, e.Value.q1, k));
        if (ghost != null) { var p = ghost.transform.position; ghost.transform.position = Vector3.Lerp(g0, g1, k); if (dt > 0) ghost.Hover((ghost.transform.position - p) / dt); }
    }
    void Settle() { foreach (var e in poses) if (e.Key != null) e.Key.transform.SetPositionAndRotation(e.Value.p1, e.Value.q1); }

    void OnApplicationQuit() { Leave(); }
    void OnDestroy() { Leave(); }
}
