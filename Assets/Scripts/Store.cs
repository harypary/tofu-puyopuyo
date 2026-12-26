using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using UnityEngine.Purchasing;
#endif

public class Goods
{
    public string id, ja, en, noteJa, noteEn, yen, usd, live; public int coins; public bool keep; // keep=買い切り（復元できる）
    public string Sku => "com.harypary.tofupuyopuyo." + id;
    public string Price => !string.IsNullOrEmpty(live) ? live : Store.Japan ? yen : usd; // App Store から届いた値段が最優先
}

/// <summary>課金。iPhone・iPad だけ App Store とやりとりし、手元の Windows 版はお金のかからない「ためし」。</summary>
public class Store : MonoBehaviour
{
    public static Store Instance;
    // 値段は App Store Connect と必ずそろえる
    public static readonly Goods[] All =
    {
        new Goods { id="starter", ja="スタートパック", en="Starter Pack", noteJa="限定の背景「お月見」\nコイン1000枚", noteEn="Exclusive Moon Night\n+ 1000 coins", yen="¥480", usd="$2.99", coins=1000, keep=true },
        new Goods { id="noads", ja="広告を消す", en="Remove Ads", noteJa="ごほうびも広告なし\nまめも減らない", noteEn="Rewards without ads\nUnlimited beans", yen="¥800", usd="$4.99", keep=true },
        new Goods { id="coins1", ja="コイン600枚", en="600 Coins", yen="¥300", usd="$1.99", coins=600 },
        new Goods { id="coins2", ja="コイン2000枚", en="2000 Coins", yen="¥800", usd="$4.99", coins=2000 },
        new Goods { id="coins3", ja="コイン4500枚", en="4500 Coins", yen="¥1,500", usd="$9.99", coins=4500 },
    };
    public static Goods Find(string s) => All.FirstOrDefault(g => g.id == s || g.Sku == s);
    /// <summary>届くまでの仮の値段を円で出すか（App Store の国。ゲームの言語では決めない）</summary>
    public static bool Japan => Phone.InJapan;

    static string K(string s) => GameManager.Prefix + s;
    public static bool Owns(string id) => PlayerPrefs.GetInt(K("Own_" + id), 0) == 1;
    public static bool NoAds => Owns("noads");

    public enum Say { Looking, NoNet, NotReady, Failed, Pending, Restored, NotRestored }
    public event Action<Say> Told; public event Action<Goods> Came; public event Action Priced;

    /// <summary>品を渡して保存する。同じ取引は2回渡さない。old=前に買った分（復元）：コインは付けない。</summary>
    public static bool Give(Goods g, string tx, bool old)
    {
        if (g.keep)
        {
            if (Owns(g.id)) return false;
            PlayerPrefs.SetInt(K("Own_" + g.id), 1); if (!old) Wallet.Add(g.coins);
        }
        else
        {
            if (old) return false;
            var done = PlayerPrefs.GetString(K("Tx"), "").Split('|').ToList(); if (!string.IsNullOrEmpty(tx)) { if (done.Contains(tx)) return false; done.Add(tx); }
            PlayerPrefs.SetString(K("Tx"), string.Join("|", done.Skip(Mathf.Max(0, done.Count - 60)))); Wallet.Add(g.coins);
        }
        PlayerPrefs.Save(); return true;
    }
    void Deliver(IEnumerable<Goods> l, string tx, bool old) { foreach (var g in l) if (Give(g, tx, old)) { Stat.Shop(g.id, old ? "restore" : "ok"); Came?.Invoke(g); } }

    // ── 品の情報はそろうまで取り直す。押した時にまだ無ければ、少し待ってそのまま買う画面へ ──
    readonly HashSet<string> known = new HashSet<string>(); bool asking, busy; float askedAt, askNext, busyAt, wantAt; int misses; Goods want;
    static float Now => Time.realtimeSinceStartup;
    static Say NetSay => Application.internetReachability == NetworkReachability.NotReachable ? Say.NoNet : Say.NotReady;
    void Awake() { Instance = this; }
    void OnApplicationPause(bool p) { if (!p) askNext = 0; }
    void Update()
    {
        if (asking && Now - askedAt > 25) Answered(null);
        if (known.Count < All.Length && !asking && Now >= askNext) { asking = true; askedAt = Now; Ask(); }
        if (want == null) return;
        if (known.Contains(want.id)) { var g = want; want = null; Go(g); }
        else if (Now - wantAt > 15) { want = null; Told?.Invoke(NetSay); }
    }
    void Answered(IEnumerable<Goods> l)
    {
        asking = false; int was = known.Count; if (l != null) foreach (var g in l) known.Add(g.id);
        misses = known.Count > was ? 0 : misses + 1; askNext = Now + (want != null ? 2 : Mathf.Min(60, 3 << Mathf.Min(misses, 5)));
    }
    public void CancelWait() { want = null; }
    public void Buy(Goods g)
    {
        if (want != null || (busy && Now - busyAt < 20) || (g.keep && Owns(g.id))) return;
        if (known.Contains(g.id)) { Go(g); return; }
        want = g; wantAt = Now; askNext = 0; Told?.Invoke(Say.Looking);
    }
    void Go(Goods g) { Stat.Shop(g.id, "tap"); busy = true; busyAt = Now; Open(g); }

#if UNITY_IOS && !UNITY_EDITOR
    StoreController shop; bool up;
    static List<Goods> In(Order o) => o?.CartOrdered == null ? new List<Goods>() : o.CartOrdered.Items().Select(i => Find(i.Product?.definition?.id ?? "")).Where(g => g != null).ToList();
    void Listen()
    {
        shop = UnityIAPServices.StoreController();
        shop.OnStoreConnected += () => up = true; shop.OnStoreDisconnected += d => { up = false; Debug.LogWarning("[Store] " + d.Message); };
        shop.OnProductsFetched += l =>
        {
            int had = known.Count; var got = new List<Goods>();
            foreach (var p in l) { var g = Find(p.definition.id); if (g == null) continue; got.Add(g); string s = p.metadata?.localizedPriceString; if (!string.IsNullOrWhiteSpace(s)) g.live = s.Trim(); }
            Priced?.Invoke(); Answered(got); if (known.Count > had) shop.FetchPurchases();
        };
        shop.OnProductsFetchFailed += f => { Debug.LogWarning("[Store] " + f.FailureReason); if (asking) Answered(null); };
        shop.OnPurchasesFetchFailed += f => Debug.LogWarning("[Store] " + f.Message);
        shop.OnPurchasesFetched += o => { foreach (var c in o.ConfirmedOrders) Deliver(In(c), c.Info?.TransactionID, true); foreach (var w in o.PendingOrders) Receive(w); };
        shop.OnPurchasePending += Receive;
        shop.OnPurchaseDeferred += _ => { busy = false; Told?.Invoke(Say.Pending); };
        shop.OnPurchaseFailed += f => { busy = false; Stat.Shop(In(f).FirstOrDefault()?.id ?? "", f.FailureReason == PurchaseFailureReason.UserCancelled ? "cancel" : "fail"); if (f.FailureReason == PurchaseFailureReason.DuplicateTransaction) shop.FetchPurchases(); else if (f.FailureReason != PurchaseFailureReason.UserCancelled) Told?.Invoke(Say.Failed); };
    }
    async void Ask()
    {
        try
        {
            if (shop == null) Listen();
            if (!up) { await shop.Connect(); if (shop.GetConnectionState() != ConnectionState.Connected) { Answered(null); return; } up = true; }
            shop.FetchProducts(All.Select(g => new ProductDefinition(g.Sku, g.keep ? ProductType.NonConsumable : ProductType.Consumable)).ToList(), new MaximumNumberOfAttemptsRetryPolicy(1));
        }
        catch (Exception e) { Debug.LogWarning("[Store] " + e.GetType().Name); Answered(null); }
    }
    // 渡して保存してから「渡した」と伝える（途中で落ちても次の起動で届く）
    void Receive(PendingOrder o) { busy = false; var l = In(o); if (l.Count == 0) return; Deliver(l, o.Info?.TransactionID, false); shop.ConfirmPurchase(o); }
    void Open(Goods g) { try { shop.PurchaseProduct(g.Sku); } catch (Exception e) { Debug.LogWarning("[Store] " + e.GetType().Name); busy = false; Told?.Invoke(Say.Failed); } }
    public void Restore()
    {
        if (shop == null || !up) { askNext = 0; Told?.Invoke(NetSay); return; }
        shop.RestoreTransactions((ok, _) => { if (ok) shop.FetchPurchases(); Told?.Invoke(ok ? Say.Restored : Say.NotRestored); });
    }
#elif UNITY_EDITOR || UNITY_STANDALONE
    void Ask() => Answered(All);
    void Open(Goods g) { busy = false; Deliver(new[] { g }, "try" + DateTime.UtcNow.Ticks, false); }
    public void Restore() => Told?.Invoke(Say.Restored);
#else
    void Ask() => Answered(null);
    void Open(Goods g) { busy = false; Told?.Invoke(Say.Failed); }
    public void Restore() => Told?.Invoke(Say.NotRestored);
#endif
}
