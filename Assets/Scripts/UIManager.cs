using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>画面。基準は 390×844、安全な範囲の中に置く。</summary>
public partial class UIManager : MonoBehaviour
{
    public static UIManager Instance;
    static Color C(int h) => new Color(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f);
    static readonly Color Red = C(0xFF4D5A), Green = C(0x35C46A), Blue = C(0x3E9BFF), Yellow = C(0xFFC928), Cream = C(0xFFE9B8), Orange = C(0xFF9130), Purple = C(0x9A62E8), Gray = C(0xB9A9A0);

    static GameManager G => GameManager.Instance;
    Font font; Canvas canvas; CanvasScaler scaler; RectTransform root, fx;
    GameObject title, hud, over, pause, stamina;
    Text score, dan, staTimer, overRetry;
    RectTransform danRt, scoreRt; Image[] beans;
    Rect lastSafe; Vector2 lastSize;
    GameObject hint; Text hintText;

    void Awake()
    {
        Instance = this;
        font = Resources.Load<Font>("Fonts/TofuFont"); if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (FindFirstObjectByType<EventSystem>() == null) { var e = new GameObject("EventSystem"); e.AddComponent<EventSystem>(); e.AddComponent<InputSystemUIInputModule>(); }
        Build(); ListenStore();
    }

    public void Rebuild() => Build();
    void Build()
    {
        if (canvas != null) { canvas.gameObject.SetActive(false); Destroy(canvas.gameObject); }
        hint = null;
        var go = new GameObject("Canvas"); go.transform.SetParent(transform);
        canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
        scaler = go.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(390, 844);
        go.AddComponent<GraphicRaycaster>();
        // 画面全体を押す所（ボタンより奥）
        var tap = Rect("Tap", go.transform); Full(tap); var ti = tap.gameObject.AddComponent<Image>(); ti.color = Color.clear;
        tap.gameObject.AddComponent<TapArea>();
        fx = Rect("Fx", go.transform); Full(fx);
        root = Rect("Safe", go.transform); Full(root);
        BuildHud(); BuildTitle(); BuildOver(); BuildPause(); BuildShop(); BuildStamina(); BuildVersus(); BuildStore(); BuildPrivacy();
        Fit(); UpdateUI();
    }
    void Fit()
    {
        lastSafe = Screen.safeArea; lastSize = new Vector2(Screen.width, Screen.height);
        if (Screen.width <= 0) return;
        scaler.matchWidthOrHeight = Screen.width / (float)Screen.height > 390f / 844f ? 1 : 0;
        root.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
        root.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
    }

    // ───── 題名 ─────
    void BuildTitle()
    {
        title = Page("Title", root, false);
        var t = title.transform;
        Btn(t, Lang.T("English", "日本語"), 15, Blue, new Vector2(0, 1), new Vector2(66, -40), new Vector2(104, 48), () => { Lang.Toggle(); Build(); });
        soundT = Btn(t, "", 15, Purple, new Vector2(1, 1), new Vector2(-66, -40), new Vector2(104, 48), () => { SoundKit.Toggle(); SoundLabel(); });
        // 題名は1文字ずつはずませる
        string s = Lang.T("おとうふつみつみ", "TOFU STACK"); int size = Lang.Japanese ? 44 : 46;
        float w = 0; var ch = new List<Text>();
        foreach (char c in s) { var x = Label(t, c.ToString(), size, Color.white, 5); ch.Add(x); w += c == ' ' ? 14 : x.preferredWidth; }
        float px = -w / 2, k = Mathf.Min(1, 362 / w);
        for (int i = 0; i < ch.Count; i++)
        {
            float cw = s[i] == ' ' ? 14 : ch[i].preferredWidth;
            Place(ch[i].rectTransform, new Vector2(.5f, 1), new Vector2((px + cw / 2) * k, -132), new Vector2(70, 70)); ch[i].rectTransform.localScale = Vector3.one * k; px += cw;
            ch[i].color = new[] { Color.white, C(0xFFE45C) }[i % 2];
            ch[i].gameObject.AddComponent<Bob>().delay = i * .12f;
        }

        bestT = Label(t, "", 18, C(0xFFE45C), 3); Place(bestT.rectTransform, new Vector2(.5f, 0), new Vector2(0, 312), new Vector2(360, 28));
        normalB = Btn(t, Lang.T("ノーマル", "Normal"), 17, Green, new Vector2(.5f, 0), new Vector2(-67, 268), new Vector2(128, 50), () => { G.SetMode(false); SoundKit.Play(Sfx.Tap); });
        hardB = Btn(t, Lang.T("ハード", "Hard"), 17, Red, new Vector2(.5f, 0), new Vector2(67, 268), new Vector2(128, 50), () => { G.SetMode(true); SoundKit.Play(Sfx.Tap); });
        var p = Btn(t, Lang.T("あそぶ", "PLAY"), 34, Orange, new Vector2(.5f, 0), new Vector2(0, 198), new Vector2(262, 82), () => G.StartGame());
        Btn(t, Lang.T("友達と対戦", "VS FRIEND"), 21, Red, new Vector2(.5f, 0), new Vector2(0, 121), new Vector2(262, 62), () => OpenRoom());
        p.gameObject.AddComponent<Bob>().scale = .035f;
        // まめ（遊べる回数）
        var bar = Img(t, ToonArt.Panel(Cream), new Vector2(.5f, 0), new Vector2(-55, 48), new Vector2(248, 60));
        var sb = Btn(t, Lang.T("背景", "Scenes"), 18, Purple, new Vector2(.5f, 0), new Vector2(128, 48), new Vector2(106, 62), OpenShop);
        var sd = Img(sb.transform, ToonArt.Disc(), new Vector2(1, 1), new Vector2(-8, -8), new Vector2(22, 22)); sd.color = Red; sd.raycastTarget = false; shopDot = sd.gameObject;
        bar.gameObject.AddComponent<Button>().onClick.AddListener(() => { if (!Store.NoAds && !StaminaManager.Instance.IsFull) { SoundKit.Play(Sfx.Tap); stamina.SetActive(true); } });
        beans = new Image[StaminaManager.MaxStamina];
        for (int i = 0; i < beans.Length; i++)
        {
            var bk = Img(bar.transform, ToonArt.Leaf(), new Vector2(0, .5f), new Vector2(30 + i * 28, 0), new Vector2(36, 36)); bk.color = ToonArt.Ink; bk.transform.localRotation = Quaternion.Euler(0, 0, -20);
            beans[i] = Img(bk.transform, ToonArt.Leaf(), new Vector2(.5f, .5f), Vector2.zero, new Vector2(27, 27));
        }
        staTimer = Label(bar.transform, "", 15, ToonArt.Ink, 0); Place(staTimer.rectTransform, new Vector2(1, .5f), new Vector2(-46, 0), new Vector2(80, 40));
    }
    Button soundT, soundP, normalB, hardB; Text bestT, pauseT;
    void SoundLabel()
    {
        string s = SoundKit.On ? Lang.T("音 ON", "Sound ON") : Lang.T("音 OFF", "Sound OFF");
        soundT.GetComponentInChildren<Text>().text = s; soundP.GetComponentInChildren<Text>().text = s;
    }

    // ───── 遊び中 ─────
    void BuildHud()
    {
        hud = Page("Hud", root, false); var t = hud.transform;
        score = Label(t, "0", 64, Color.white, 6); scoreRt = score.rectTransform; Place(scoreRt, new Vector2(.5f, 1), new Vector2(0, -52), new Vector2(230, 60));
        dan = Label(t, "", 21, C(0xFFE45C), 3); danRt = dan.rectTransform; Place(danRt, new Vector2(.5f, 1), new Vector2(0, -102), new Vector2(200, 30));
        Btn(t, "II", 20, Yellow, new Vector2(1, 1), new Vector2(-36, -40), new Vector2(54, 54), () => { SoundKit.Play(Sfx.Tap); G.SetPaused(true); });
    }
    public void RefreshHud(bool punch)
    {
        score.text = G.Score.ToString();
        dan.text = G.InVersus ? Lang.T("落としたら負け", "Don't drop it!") : Lang.T("ベスト ", "Best ") + Mathf.Max(G.BestScore, G.Score);
        if (punch) StartCoroutine(Punch(scoreRt, .3f));
    }

    // ───── 終わり ─────
    Text oScore, oNew, oCoin; Button oAd, oCoinAd;
    void BuildOver()
    {
        over = Page("Over", root, true); var t = over.transform;
        var c = Img(t, ToonArt.Panel(Cream), new Vector2(.5f, .5f), new Vector2(0, -6), new Vector2(334, 524)).transform;
        Img(c, ToonArt.Icon(), new Vector2(.5f, 1), new Vector2(0, 6), new Vector2(122, 78));
        oNew = Label(c, "", 21, Red, 0); Place(oNew.rectTransform, new Vector2(.5f, 1), new Vector2(0, -66), new Vector2(300, 30));
        oScore = Label(c, "", 60, C(0xFF7A2E), 5); Place(oScore.rectTransform, new Vector2(.5f, 1), new Vector2(0, -122), new Vector2(300, 64));
        oAd = Btn(c, Ad("つづきから", "Continue"), 18, Yellow, new Vector2(.5f, 0), new Vector2(0, 278), new Vector2(276, 60), () => AdManager.Instance.Show(AdSpot.Continue, "continue", G.ContinueGame));
        oCoinAd = Btn(c, "", 18, Green, new Vector2(.5f, 0), new Vector2(0, 208), new Vector2(276, 60), () => AdManager.Instance.Show(AdSpot.Coin, "result_coin", () => { G.CoinBonus(); SoundKit.Play(Sfx.Fanfare); CoinFly(oCoin.transform.position); oCoin.text = "+" + G.CoinsGot; }));
        var ci = Img(c, ToonArt.Coin(), new Vector2(.5f, 1), new Vector2(-34, -180), new Vector2(34, 34)); ci.raycastTarget = false;
        oCoin = Label(c, "", 24, ToonArt.Ink, 0, TextAnchor.MiddleLeft); Place(oCoin.rectTransform, new Vector2(.5f, 1), new Vector2(38, -180), new Vector2(100, 36));
        var r = Btn(c, Lang.T("もう一回", "RETRY"), 25, Orange, new Vector2(.5f, 0), new Vector2(0, 134), new Vector2(276, 74), () => { if (!Store.NoAds && StaminaManager.Instance.Current <= 0) NeedStamina(); else AdManager.Instance.Between(G.StartGame); });
        Btn(c, Lang.T("タイトルへ", "Title"), 17, Gray, new Vector2(.5f, 0), new Vector2(0, 60), new Vector2(180, 54), () => { SoundKit.Play(Sfx.Tap); AdManager.Instance.Between(G.ReturnToTitle); });
    }

    // ───── 一時停止（自分で押した時だけ） ─────
    void BuildPause()
    {
        pause = Page("Pause", root, true);
        var c = Img(pause.transform, ToonArt.Panel(Cream), new Vector2(.5f, .5f), Vector2.zero, new Vector2(300, 330)).transform;
        pauseT = Label(c, "", 25, ToonArt.Ink, 0); Place(pauseT.rectTransform, new Vector2(.5f, 1), new Vector2(0, -44), new Vector2(280, 40));
        Btn(c, Lang.T("つづける", "RESUME"), 23, Orange, new Vector2(.5f, 0), new Vector2(0, 212), new Vector2(240, 72), () => { SoundKit.Play(Sfx.Tap); G.SetPaused(false); });
        soundP = Btn(c, "", 17, Purple, new Vector2(.5f, 0), new Vector2(0, 136), new Vector2(240, 58), () => { SoundKit.Toggle(); SoundLabel(); });
        Btn(c, Lang.T("タイトルへ", "Title"), 17, Gray, new Vector2(.5f, 0), new Vector2(0, 66), new Vector2(240, 58), () => { SoundKit.Play(Sfx.Tap); G.ReturnToTitle(); });
    }
    public void ShowPause(bool on) { if (pause == null) return; pause.SetActive(on); pauseT.text = G != null && G.InVersus ? Lang.T("試合は続いています", "Match still running") : Lang.T("ひとやすみ", "PAUSED"); }

    // ───── まめ不足 ─────
    void BuildStamina()
    {
        stamina = Page("Stamina", root, true); var t = stamina.transform;
        var c = Img(t, ToonArt.Panel(Cream), new Vector2(.5f, .5f), Vector2.zero, new Vector2(320, 270)).transform;
        var h = Label(c, Lang.T("まめを ふやす", "Refill beans"), 25, ToonArt.Ink, 0); Place(h.rectTransform, new Vector2(.5f, 1), new Vector2(0, -44), new Vector2(300, 40));
        var n = Label(c, Lang.T("1回あそぶのに 1つ使います", "Each game uses one bean"), 15, ToonArt.Ink, 0); Place(n.rectTransform, new Vector2(.5f, 1), new Vector2(0, -82), new Vector2(300, 28));
        staAd = Btn(c, Ad("満タンに", "Refill all"), 18, Yellow, new Vector2(.5f, 0), new Vector2(0, 130), new Vector2(272, 66), () =>
        {
            AdManager.Instance.Show(AdSpot.Stamina, "beans", () => { StaminaManager.Instance.RecoverFull(); stamina.SetActive(false); SoundKit.Play(Sfx.Fanfare); });
        });
        Btn(c, Lang.T("とじる", "Close"), 17, Gray, new Vector2(.5f, 0), new Vector2(0, 58), new Vector2(170, 54), () => { SoundKit.Play(Sfx.Tap); stamina.SetActive(false); });
    }
    Button staAd;
    public void NeedStamina() { stamina.SetActive(true); SoundKit.Play(Sfx.Tap); }
    public void UpdateStamina()
    {
        if (beans == null || StaminaManager.Instance == null) return;
        for (int i = 0; i < beans.Length; i++) if (beans[i] != null) beans[i].color = Store.NoAds || i < StaminaManager.Instance.Current ? C(0x6FD63C) : C(0xCDB896);
    }

    // ───── 切りかえ ─────
    public void UpdateUI()
    {
        if (title == null || G == null) return;
        title.SetActive(G.State == GameState.Title); hud.SetActive(G.State == GameState.Playing); over.SetActive(G.State == GameState.GameOver && !G.InVersus);
        pause.SetActive(G.Paused); shop.SetActive(false); storeP.SetActive(false); daily.SetActive(G.State == GameState.Title && G.BestScore > 0 && Wallet.DailyReady); shopDot.SetActive(Wallet.CanBuyAny); stamina.SetActive(false);
        priv.SetActive(false); ask.SetActive(G.State == GameState.Title && !daily.activeSelf && Stat.ShouldAsk);
        SoundLabel(); UpdateStamina(); RefreshVersus();
        if (G.State == GameState.Title)
        {
            bestT.text = G.BestScore > 0 ? Lang.T("ベスト " + G.BestScore + "個", "Best " + G.BestScore) : "";
            ((Image)normalB.targetGraphic).color = G.Hard ? new Color(.62f, .62f, .62f) : Color.white; ((Image)hardB.targetGraphic).color = G.Hard ? Color.white : new Color(.62f, .62f, .62f);
        }
        if (G.State == GameState.Playing) { if (hint != null) Destroy(hint); RefreshHud(false); }
        if (G.State == GameState.GameOver && !G.InVersus)
        {
            oNew.text = G.NewBest ? Lang.T("新記録！", "NEW BEST!") : Lang.T("ベスト ", "Best ") + G.BestScore;
            oScore.text = G.Score + Lang.T("個", "");
            oCoin.text = "+" + G.CoinsGot; oCoinAd.GetComponentInChildren<Text>().text = Ad("コイン+" + G.CoinAdGain, "+" + G.CoinAdGain + " coins");
            if (over.activeInHierarchy) { TickCoins(); CoinFly(oCoin.transform.position); }
            StartCoroutine(Punch((RectTransform)over.transform, .06f));
        }
    }

    void Update()
    {
        if (lastSafe != Screen.safeArea || lastSize.x != Screen.width || lastSize.y != Screen.height) Fit();
        if (G == null) return;
        TickVersus(); TickCoins(); staAd.interactable = AdManager.Instance.Ready(AdSpot.Stamina);
        if (G.State == GameState.Playing)
        {
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) G.spawner.Release();
            if (G.Score > 0 && hint != null) { Destroy(hint); hint = null; }
            if (!G.InVersus && G.BestScore == 0 && G.Score == 0 && hint == null && G.spawner.Current != null) Hint(Lang.T("画面をタップして 豆腐を積もう！\n影の場所に落ちるよ", "Tap to drop the tofu!\nIt lands on its shadow"));
        }
        var s = StaminaManager.Instance;
        if (s != null && staTimer != null)
        {
            int q = Mathf.CeilToInt(s.SecondsUntilNextRecovery);
            staTimer.text = Store.NoAds ? Lang.T("ずっと", "FREE") : s.IsFull ? Lang.T("満タン", "FULL") : (q / 60) + ":" + (q % 60).ToString("00");
        }
    }

    // ───── 教える（最初の1回だけ） ─────
    void Hint(string text)
    {
        if (hint != null) Destroy(hint);
        var b = Img(hud.transform, ToonArt.Panel(C(0xFFF7DE)), new Vector2(.5f, 0), new Vector2(0, 90), new Vector2(290, 80)); b.raycastTarget = false; hint = b.gameObject;
        hintText = Label(b.transform, text, 15, ToonArt.Ink, 0); hintText.horizontalOverflow = HorizontalWrapMode.Wrap; Full(hintText.rectTransform);
        hintText.rectTransform.offsetMin = new Vector2(16, 6); hintText.rectTransform.offsetMax = new Vector2(-16, -6);
        StartCoroutine(Punch((RectTransform)hint.transform, .15f));
    }
    // ───── 文字の演出 ─────
    public void Pop(Vector3 world, string s)
    {
        var l = Label(fx, s, 32, C(0xFFE45C), 4);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(fx, Camera.main.WorldToScreenPoint(world), null, out var p);
        Place(l.rectTransform, new Vector2(.5f, .5f), p + new Vector2(0, 40), new Vector2(300, 50));
        StartCoroutine(PopRun(l, .9f));
    }
    IEnumerator PopRun(Text l, float life)
    {
        var rt = l.rectTransform; var p = rt.anchoredPosition; var g = l.gameObject.AddComponent<CanvasGroup>(); g.blocksRaycasts = false;
        for (float t = 0; t < 1; t += Time.deltaTime / life)
        {
            if (l == null) yield break;
            rt.anchoredPosition = p + new Vector2(0, 46 * (1 - (1 - t) * (1 - t)));
            rt.localScale = Vector3.one * (t < .16f ? Mathf.Lerp(.3f, 1.25f, t / .16f) : Mathf.Lerp(1.25f, 1, (t - .16f) / .12f)); g.alpha = Mathf.Clamp01((1 - t) * 3.5f);
            yield return null;
        }
        if (l != null) Destroy(l.gameObject);
    }
    IEnumerator Punch(RectTransform r, float a)
    {
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .28f) { if (r == null) yield break; r.localScale = Vector3.one * (1 + a * Mathf.Sin(t * Mathf.PI) * (1 - t * .5f)); yield return null; }
        if (r != null) r.localScale = Vector3.one;
    }

    // ───── 部品 ─────
    static RectTransform Rect(string n, Transform p) { var g = new GameObject(n); g.transform.SetParent(p, false); return g.AddComponent<RectTransform>(); }
    static void Full(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; }
    static void Place(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size) { r.anchorMin = r.anchorMax = anchor; r.pivot = new Vector2(.5f, .5f); r.sizeDelta = size; r.anchoredPosition = pos; }
    GameObject Page(string n, Transform p, bool dim)
    {
        var r = Rect(n, p); Full(r);
        if (dim) { var d = Rect("Dim", r); Full(d); d.offsetMin = Vector2.one * -400; d.offsetMax = Vector2.one * 400; d.gameObject.AddComponent<Image>().color = new Color(.16f, .06f, .12f, .55f); }
        r.gameObject.SetActive(false); return r.gameObject;
    }
    static Image Img(Transform p, Sprite s, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var r = Rect("Img", p); Place(r, anchor, pos, size); var i = r.gameObject.AddComponent<Image>(); i.sprite = s;
        if (s != null && s.border != Vector4.zero) { i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1; }
        return i;
    }
    Text Label(Transform p, string s, int size, Color c, float line, TextAnchor a = TextAnchor.MiddleCenter)
    {
        var r = Rect("Text", p); var t = r.gameObject.AddComponent<Text>(); t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = a; t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
        if (line > 0) { var o = r.gameObject.AddComponent<Fuchi>(); o.width = line * .62f; }
        return t;
    }
    Button Btn(Transform p, string s, int size, Color c, Vector2 anchor, Vector2 pos, Vector2 sz, Action act)
    {
        var i = Img(p, ToonArt.Button(c), anchor, pos, sz); var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i;
        var cb = b.colors; cb.pressedColor = new Color(.8f, .8f, .8f); cb.fadeDuration = .05f; b.colors = cb;
        var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
        if (s != null) { bool light = c == Cream; var t = Label(i.transform, s, size, light ? ToonArt.Ink : Color.white, light ? 0 : 3); Full(t.rectTransform); t.rectTransform.offsetMin = new Vector2(0, 5); }
        b.onClick.AddListener(() => { StartCoroutine(Punch(i.rectTransform, -.08f)); act(); });
        return b;
    }
}

/// <summary>押した瞬間に落とす（ボタンの上は反応しない）</summary>
public class TapArea : MonoBehaviour, IPointerDownHandler
{
    public void OnPointerDown(PointerEventData e) { GameManager.Instance?.spawner.Release(); }
}

public class Bob : MonoBehaviour
{
    public float delay, scale;
    RectTransform r; Vector2 p; bool init;
    void Update()
    {
        if (!init) { init = true; r = (RectTransform)transform; p = r.anchoredPosition; }
        float t = Time.unscaledTime * 3f - delay * 5;
        if (scale > 0) r.localScale = Vector3.one * (1 + Mathf.Sin(t) * scale);
        else r.anchoredPosition = p + new Vector2(0, Mathf.Max(0, Mathf.Sin(t)) * 8);
    }
}

/// <summary>文字の濃いふち（12方向に重ねる）</summary>
public class Fuchi : BaseMeshEffect
{
    public float width = 3;
    static readonly List<UIVertex> src = new List<UIVertex>(), dst = new List<UIVertex>();
    public override void ModifyMesh(VertexHelper vh)
    {
        if (!IsActive()) return;
        src.Clear(); dst.Clear(); vh.GetUIVertexStream(src);
        for (int k = 0; k < 13; k++)
        {
            float a = k * Mathf.PI / 6; var o = k == 12 ? new Vector3(0, -width * 1.7f) : new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * width;
            foreach (var v0 in src) { var v = v0; v.position += o; v.color = new Color32(74, 38, 26, v0.color.a); dst.Add(v); }
        }
        dst.AddRange(src); vh.Clear(); vh.AddUIVertexTriangleStream(dst);
    }
}
