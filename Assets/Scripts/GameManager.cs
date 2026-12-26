using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum GameState { Title, Playing, GameOver }

/// <summary>ルールは最初の版と同じ：積めたら1個、1つでも台から落ちたら終わり。</summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public Spawner spawner;
    public static string Prefix = ""; // ボットの記録を人の記録と分ける
    public const int MaxContinues = 2;

    public GameState State { get; private set; } = GameState.Title;
    public bool Paused { get; private set; }
    public bool Hard { get; private set; }
    public bool InVersus { get; private set; }
    public int Score { get; private set; }
    public bool NewBest { get; private set; }
    public int BestScore => PlayerPrefs.GetInt(Prefix + "BestScore", 0);
    public bool CanContinue => continues < MaxContinues;
    public IReadOnlyList<Tofu> Tower => tower;

    readonly List<Tofu> tower = new List<Tofu>();
    /// <summary>この回でもらったコイン（広告の分も）</summary>
    public int CoinsGot { get; private set; }
    public bool CoinAdUsed { get; private set; }
    int paid; // つづきからの後は、増えた分だけ払う
    int continues; Tofu falling; float fallingT, emptyT; bool waiting;
    bool resumed; // つづきから、まだ1個も落としていない（くずれ残りが遅れて落ちても終わりにしない）

    void Awake()
    {
        Instance = this;
        Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Hard = PlayerPrefs.GetInt("GameMode", 1) == 0;
        Time.fixedDeltaTime = GameConfig.Step;
        Physics.gravity = Vector3.down * 9.81f;
        Physics.defaultSolverIterations = GameConfig.SolverIterations; Physics.defaultSolverVelocityIterations = GameConfig.SolverVelocityIterations;
        Physics.defaultContactOffset = GameConfig.ContactGap; Physics.sleepThreshold = GameConfig.Sleep;
    }
    void Start() { ShowTitle(); }

    void Wipe()
    {
        StopAllCoroutines(); falling = null; waiting = resumed = false; emptyT = 0;
        spawner.Clear();
        foreach (var t in FindObjectsByType<Tofu>(FindObjectsInactive.Include, FindObjectsSortMode.None)) { t.gameObject.SetActive(false); Destroy(t.gameObject); }
        tower.Clear(); Score = 0; NewBest = false; continues = 0;
        Paused = false; Time.timeScale = 1; UIManager.Instance.ShowPause(false);
        paid = 0; CoinsGot = 0; CoinAdUsed = false;
    }
    public void ShowTitle()
    {
        if (State != GameState.Title) Wallet.TrialEnd();
        Backdrop.Instance.Show(Wallet.Scene);
        Versus.Instance?.Leave(); InVersus = false; Wipe(); State = GameState.Title;
        float[] xs = { 0, .14f, -.12f, .1f, -.03f };
        for (int i = 0; i < xs.Length; i++)
        {
            var t = Tofu.Create(new Vector3(xs[i], Backdrop.BoardTop + GameConfig.SizeY * (i + .5f), 0), false);
            t.transform.rotation = Quaternion.Euler(0, xs[i] * 70, 0); t.gameObject.AddComponent<TitleTofu>().delay = i * .07f;
        }
        GameEffect.Instance.Snap(4.7f); Backdrop.Instance.SetTime(0, true); UIManager.Instance.UpdateUI();
    }
    public void StartGame()
    {
        if (Prefix == "" && StaminaManager.Instance != null && !StaminaManager.Instance.UseStamina()) { UIManager.Instance.NeedStamina(); return; }
        InVersus = false; Go(0);
        PlayLog.Begin(Hard); Stat.RunBegin(); spawner.Spawn();
    }
    void Go(int seed)
    {
        Wallet.TrialStart(); Backdrop.Instance.Show(Wallet.Scene);
        Wipe(); State = GameState.Playing; spawner.Begin(seed);
        GameEffect.Instance.Snap(GameConfig.SpawnHeight + GameConfig.CamAboveSpawn); Backdrop.Instance.SetTime(0, true); UIManager.Instance.UpdateUI();
    }
    public void ReturnToTitle() { if (State == GameState.Playing && !InVersus) { SaveBest(); Pay(); PlayLog.End("quit", this); Stat.RunEnd("quit", this, continues); } ShowTitle(); }
    public void SetMode(bool hard) { Hard = hard; PlayerPrefs.SetInt("GameMode", hard ? 0 : 1); PlayerPrefs.Save(); Stat.Set("mode", hard ? "hard" : "normal"); UIManager.Instance.UpdateUI(); }

    /// <summary>「II」を押した時だけ止める。アプリの切りかえなどで勝手に止めない（ユーザーの指示）</summary>
    public void SetPaused(bool p)
    {
        p = p && State == GameState.Playing;
        if (!InVersus) { Paused = p; Time.timeScale = p ? 0 : 1; } // 対戦は時間を止めない
        UIManager.Instance.ShowPause(p);
    }

    // ───── 積む ─────
    public void OnReleased(Tofu t) { resumed = false; falling = t; fallingT = 0; t.id = InVersus ? Score : tower.Count; tower.Add(t); if (InVersus) Versus.Instance.OnDrop(); }
    public void OnLanded(Tofu t, float hit)
    {
        if (State != GameState.Playing) return;
        if (InVersus) Versus.Instance.OnLand(hit);
        Shock(t, hit);
    }
    void Shock(Tofu t, float hit)
    {
        GameEffect.Instance.Land(t.transform.position - Vector3.up * GameConfig.SizeY * .5f, hit);
        SoundKit.Play(Sfx.Land);
        // 揺れが塔の上から下へ伝わる
        foreach (var o in tower) if (o != null && o != t) { var d = o.transform.position - t.transform.position; float r = d.magnitude; if (r < 4) StartCoroutine(Ripple(o, r * .045f, hit * .30f * (1 - r / 4))); }
    }
    IEnumerator Ripple(Tofu o, float wait, float kick) { yield return new WaitForSeconds(wait); if (o != null) o.Jiggle(kick); }

    public float TopY
    {
        get { float y = Backdrop.BoardTop; foreach (var t in tower) if (t != null && t.Landed) y = Mathf.Max(y, t.transform.position.y + GameConfig.SizeY * .5f); return y; }
    }
    public void OnPlaced(Tofu t)
    {
        if (State != GameState.Playing || t != falling) return;
        falling = null; Score++;
        PlayLog.Land(t.transform.position, this);
        UIManager.Instance.Pop(t.transform.position, "+1"); UIManager.Instance.RefreshHud(true);
        Backdrop.Instance.SetTime(Score, false);
        if (InVersus) { waiting = true; Versus.Instance.Pass(); foreach (var o in tower) o.SetRemote(true); UIManager.Instance.TurnShow(false); return; }
        Stat.Placed(t.transform.position); Next();
    }
    void Next()
    {
        // 塔に合わせて上げる。くずれて低くなった時は、塔が見える所まで下げる
        float y = Mathf.Max(GameConfig.SpawnHeight, TopY + GameConfig.SpawnClearance);
        if (y > spawner.Y || y < spawner.Y - GameConfig.LowerFrom) { spawner.SetY(y); GameEffect.Instance.Follow(y + GameConfig.CamAboveSpawn); }
        spawner.Spawn();
    }
    void Update()
    {
        if (State != GameState.Playing || Paused || waiting) return;
        // どこにも触れずに止まった時・豆腐が無くなった時の保険
        if (falling != null && (fallingT += Time.deltaTime) > 9) OnPlaced(falling);
        if (falling == null && spawner.Current == null) { if ((emptyT += Time.deltaTime) > 4) { emptyT = 0; Next(); } } else emptyT = 0;
    }

    // ───── 落ちた ─────
    public void OnFell(Tofu t)
    {
        tower.Remove(t); if (t == falling) falling = null;
        GameEffect.Instance.Splash(t.transform.position);
        t.gameObject.SetActive(false); Destroy(t.gameObject);
        if (State != GameState.Playing || waiting || resumed) return;
        SoundKit.Play(Sfx.Splat); GameEffect.Instance.Shake(.4f);
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
        if (SoundKit.On) Handheld.Vibrate();
#endif
        if (InVersus) { waiting = true; Versus.Instance.Fell(); spawner.Clear(); return; }
        State = GameState.GameOver; spawner.Clear(); SaveBest(); Pay(); PlayLog.End("over", this); Stat.RunEnd("over", this, continues);
        StartCoroutine(Over());
    }
    IEnumerator Over()
    {
        yield return new WaitForSeconds(.9f); // くずれる所を見せてから
        SoundKit.Play(NewBest ? Sfx.Fanfare : Sfx.Over); UIManager.Instance.UpdateUI();
    }
    void Pay() { int n = Score - paid; paid = Score; CoinsGot += n; Wallet.Add(n); }
    public int CoinAdGain => Mathf.Max(Wallet.AdBonusMin, Score);
    /// <summary>結果の広告：もう一度同じだけもらえる（1回の遊びで1度だけ）</summary>
    public void CoinBonus() { if (CoinAdUsed || State != GameState.GameOver) return; CoinAdUsed = true; int n = CoinAdGain; CoinsGot += n; Wallet.Add(n); }
    void SaveBest()
    {
        if (Score > BestScore) { NewBest = true; PlayerPrefs.SetInt(Prefix + "BestScore", Score); }
        PlayerPrefs.Save();
    }
    /// <summary>広告を見て続きから：台に残っている豆腐はそのまま</summary>
    public void ContinueGame()
    {
        if (State != GameState.GameOver || !CanContinue || InVersus) return;
        continues++; NewBest = false; resumed = true;
        for (int i = tower.Count - 1; i >= 0; i--) if (tower[i] == null || tower[i].transform.position.y < -2) { if (tower[i] != null) { tower[i].gameObject.SetActive(false); Destroy(tower[i].gameObject); } tower.RemoveAt(i); }
        falling = null; State = GameState.Playing; UIManager.Instance.UpdateUI(); Next();
        GameEffect.Instance.Snap(spawner.Y + GameConfig.CamAboveSpawn); // すぐに塔を見せる
    }

    // ───── 対戦 ─────
    public void StartVersus(int seed) { InVersus = true; Go(seed); waiting = true; }
    /// <summary>自分の番：止めていた塔の物理を動かして、豆腐を出す</summary>
    public void VersusTurn()
    {
        foreach (var t in tower) { t.MarkLanded(); t.SetRemote(false); }
        waiting = false; falling = null; Next(); UIManager.Instance.TurnShow(true);
    }
    /// <summary>相手が1個積み終わった</summary>
    public void VersusPlaced(int count)
    {
        Score = count; foreach (var t in tower) t.MarkLanded();
        if (tower.Count > 0) UIManager.Instance.Pop(tower[tower.Count - 1].transform.position, "+1");
        UIManager.Instance.RefreshHud(true); Backdrop.Instance.SetTime(Score, false);
    }
    public Tofu VersusRemote(int id, Vector3 at) { var t = Tofu.Create(at); t.id = id; t.SetRemote(true); tower.Add(t); return t; }
    public void VersusLost(Tofu t) { tower.Remove(t); GameEffect.Instance.Splash(t.transform.position); SoundKit.Play(Sfx.Splat); GameEffect.Instance.Shake(.4f); t.gameObject.SetActive(false); Destroy(t.gameObject); }
    public void VersusHeight(float y) { if (y < GameConfig.SpawnHeight) return; spawner.SetY(y); GameEffect.Instance.Follow(y + GameConfig.CamAboveSpawn); }
    public void VersusLanded(float hit)
    {
        if (tower.Count == 0) return; var t = tower[tower.Count - 1]; t.MarkLanded(); t.Jiggle(hit * .62f); Shock(t, hit);
    }
    public void StopVersus()
    {
        StopAllCoroutines(); falling = null; waiting = true; spawner.Clear(); State = GameState.GameOver; Pay();
        var v = Versus.Instance; Stat.Versus("end", v.Result == 1 ? "win" : v.Result == 2 ? "lose" : "lost", Score);
        SoundKit.Play(Versus.Instance.Result == 1 ? Sfx.Fanfare : Sfx.Over); UIManager.Instance.UpdateUI();
    }
}

/// <summary>題名の画面で、ときどきぷるんと揺れる</summary>
public class TitleTofu : MonoBehaviour
{
    public float delay; float t;
    void Update() { if ((t += Time.deltaTime) < 1.7f + delay) return; t = delay; GetComponent<Tofu>().Jiggle(4f, new Vector3(Random.Range(-1f, 1f), 0, 0)); }
}
