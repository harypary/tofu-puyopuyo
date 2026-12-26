using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Unity.Collections;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using UnityEngine;

/// <summary>
/// 友達との回線（Unity Relay・合言葉）。文字列を相手へ届けるだけ。
/// 届かないことがある前提なので、送る側は「いまの状態の全部」をくり返し送る。
/// </summary>
public class NetLine
{
    public enum Trouble { None, Offline, BadCode, OldVersion, Lost, Banned }
    public static bool LocalTest; public static ushort TestPort = 47811; // 自動テスト：この PC の中だけでつなぐ
    public static string TestUser = "";

    const byte Proto = 2;
    public readonly bool Host;
    public string Code { get; private set; } = "";
    public bool Joined { get; private set; }
    public Trouble Error { get; private set; }
    public bool Closed { get; private set; }

    NetworkDriver driver; NetworkConnection other;
    float hello, waited, silent; string latest;

    public NetLine(bool host, string code) { Host = host; if (!host) Code = code; _ = Open(); }

    async Task Open()
    {
        try
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            if (LocalTest)
            {
                var at = NetworkEndpoint.LoopbackIpv4.WithPort(TestPort);
                Bind(Settings(), Host ? at : NetworkEndpoint.AnyIpv4, at);
                if (Host) Code = "TEST12";
                return;
            }
#endif
            if (Application.internetReachability == NetworkReachability.NotReachable) { Stop(Trouble.Offline); return; }
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var o = new InitializationOptions(); if (TestUser != "") o.SetProfile(TestUser);
                await UnityServices.InitializeAsync(o);
            }
            if (!AuthenticationService.Instance.IsSignedIn) await AuthenticationService.Instance.SignInAnonymouslyAsync();
            await Notices.Fetch();
            while (Notices.Any && !Closed) await Task.Yield(); // 読み終わるまで部屋に入らない
            if (Closed) return;
            RelayServerData data;
            if (Host)
            {
                var room = await RelayService.Instance.CreateAllocationAsync(1, Region());
                string c = await RelayService.Instance.GetJoinCodeAsync(room.AllocationId);
                if (Closed) return;
                data = Unity.Services.Relay.Models.AllocationUtils.ToRelayServerData(room, "dtls"); Code = c;
            }
            else
            {
                var room = await RelayService.Instance.JoinAllocationAsync(Code);
                if (Closed) return;
                data = Unity.Services.Relay.Models.AllocationUtils.ToRelayServerData(room, "dtls");
            }
            var s = Settings(); s.WithRelayParameters(ref data);
            Bind(s, NetworkEndpoint.AnyIpv4, data.Endpoint);
        }
        catch (AuthenticationException e)
        {
            Debug.LogWarning("[Net] login " + e.ErrorCode + " " + e.Message);
            Notices.Add(e.Notifications, true);
            Stop(e.ErrorCode == AuthenticationErrorCodes.BannedUser ? Trouble.Banned : Trouble.Offline);
        }
        catch (RelayServiceException e)
        {
            Debug.LogWarning("[Net] relay " + e.Reason + " " + e.Message);
            bool code = e.Reason == RelayExceptionReason.JoinCodeNotFound || e.Reason == RelayExceptionReason.InvalidRequest || e.Reason == RelayExceptionReason.InvalidArgument || e.Reason == RelayExceptionReason.EntityNotFound || e.Reason == RelayExceptionReason.AllocationNotFound;
            Stop(!Host && code ? Trouble.BadCode : Trouble.Offline);
        }
        catch (Exception e) { Debug.LogWarning("[Net] " + e.GetType().Name + " " + e.Message); Stop(Trouble.Offline); }
    }

    /// <summary>中継の場所は時差で近い所を選ぶ（まかせるとアメリカになることがある）</summary>
    static string Region()
    {
        double h = TimeZoneInfo.Local.BaseUtcOffset.TotalHours;
        if (h >= 9.6) return "australia-southeast1"; if (h > 8.1) return "asia-northeast1"; if (h > 6.6) return "asia-southeast1"; if (h > 4.4) return "asia-south1";
        if (h > -1.5) return "europe-west4"; if (h > -4.5) return "southamerica-east1"; if (h > -5.5) return "us-east1"; if (h > -6.5) return "us-central1"; return "us-west1";
    }
    static NetworkSettings Settings()
    {
        var s = new NetworkSettings();
        s.WithNetworkConfigParameters(connectTimeoutMS: 1000, maxConnectAttempts: 14, disconnectTimeoutMS: 12000, heartbeatTimeoutMS: 500);
        return s;
    }
    void Bind(NetworkSettings s, NetworkEndpoint mine, NetworkEndpoint to)
    {
        driver = NetworkDriver.Create(s);
        if (driver.Bind(mine) != 0) { Stop(Trouble.Offline); return; }
        if (Host) driver.Listen(); else other = driver.Connect(to);
    }
    void Stop(Trouble t) { if (Closed || Error != Trouble.None) return; Error = t; }

    void Raw(byte kind, string text)
    {
        if (!driver.IsCreated || !other.IsCreated || driver.GetConnectionState(other) != NetworkConnection.State.Connected) return;
        var b = Encoding.UTF8.GetBytes(text); if (b.Length > 1100) { Debug.LogError("[Net] too long"); return; }
        if (driver.BeginSend(other, out var w) != 0) return;
        w.WriteByte(kind); w.WriteByte(Proto);
        if (b.Length > 0) using (var n = new NativeArray<byte>(b, Allocator.Temp)) w.WriteBytes(n);
        driver.EndSend(w);
    }
    public void Send(string text) { if (Joined && Error == Trouble.None) Raw(2, text); }
    /// <summary>届いた中でいちばん新しいもの</summary>
    public string Read() { var s = latest; latest = null; return s; }

    public void Tick(float dt)
    {
        if (Closed || Error != Trouble.None || !driver.IsCreated) return;
        driver.ScheduleUpdate().Complete();
        if (Host)
        {
            NetworkConnection c;
            while ((c = driver.Accept()) != default) { if (other.IsCreated) driver.Disconnect(c); else { other = c; silent = 0; } }
            if (!Joined && !LocalTest && driver.GetRelayConnectionStatus() == RelayConnectionStatus.AllocationInvalid) { Stop(Trouble.Lost); return; }
        }
        if (other.IsCreated)
        {
            NetworkEvent.Type e;
            while ((e = driver.PopEventForConnection(other, out var r)) != NetworkEvent.Type.Empty)
            {
                if (e == NetworkEvent.Type.Disconnect)
                {
                    if (Host && !Joined) { other = default; break; }
                    Stop(Joined ? Trouble.Lost : Trouble.BadCode); return;
                }
                if (e != NetworkEvent.Type.Data || r.Length < 2) continue;
                byte kind = r.ReadByte(), v = r.ReadByte(); silent = 0;
                if (v != Proto) { Stop(Trouble.OldVersion); return; }
                Joined = true;
                if (kind == 3) { Stop(Trouble.Lost); return; }
                if (kind == 2 && r.Length > 2) using (var n = new NativeArray<byte>(r.Length - 2, Allocator.Temp)) { r.ReadBytes(n); latest = Encoding.UTF8.GetString(n.ToArray()); }
            }
            if ((hello -= dt) <= 0) { hello = .5f; Raw(1, ""); }
            if (Joined && (silent += Mathf.Min(dt, .5f)) > 12) { Stop(Trouble.Lost); return; }
        }
        if (!Host && !Joined && (waited += dt) > 18) Stop(Trouble.BadCode);
    }
    public void Close()
    {
        if (Closed) return; Closed = true;
        if (!driver.IsCreated) return;
        for (int i = 0; i < 3; i++) Raw(3, "");
        driver.ScheduleUpdate().Complete();
        if (other.IsCreated) driver.Disconnect(other);
        driver.ScheduleUpdate().Complete(); driver.Dispose();
    }
}

/// <summary>Unity のログインで届く大事なお知らせ。見せる決まりなので、読むまで部屋を作らない。</summary>
public static class Notices
{
    static readonly List<Notification> list = new List<Notification>();
    public static bool Any => list.Count > 0;
    public static string Text
    {
        get
        {
            if (!Any) return ""; var n = list[0];
            return n.Message + "\n\nCase ID: " + n.CaseId + "\nPlayer ID: " + n.PlayerId + "\nProject ID: " + n.ProjectId;
        }
    }
    static long Num(string s) => long.TryParse(s, out long v) ? v : 0;
    static long Seen { get => Num(PlayerPrefs.GetString("NoticeSeen", "0")); set { PlayerPrefs.SetString("NoticeSeen", value.ToString()); PlayerPrefs.Save(); } }
    public static void Add(IEnumerable<Notification> ns, bool always)
    {
        if (ns == null) return;
        foreach (var n in ns) if ((always || Num(n.CreatedAt) == 0 || Num(n.CreatedAt) > Seen) && !string.IsNullOrWhiteSpace(n.Message)) list.Add(n);
        list.Sort((a, b) => Num(a.CreatedAt).CompareTo(Num(b.CreatedAt)));
    }
    public static async Task Fetch()
    {
        string last = AuthenticationService.Instance.LastNotificationDate;
        if (string.IsNullOrEmpty(last) || (Num(last) > 0 && Num(last) <= Seen)) return;
        try { Add(await AuthenticationService.Instance.GetNotificationsAsync(), false); } catch (Exception e) { Debug.LogWarning("[Net] notice " + e.Message); }
    }
    public static void Read() { if (!Any) return; long t = Num(list[0].CreatedAt); list.RemoveAt(0); if (t > Seen) Seen = t; }
}
