using UnityEngine;
using UnityEngine.UI;

/// <summary>対戦の画面：部屋・合言葉・だれの番か・結果。</summary>
public partial class UIManager
{
    GameObject room, menuBox, waitBox, readyBox, noticeBox, turnMine, turnYours;
    Text roomTitle, roomInfo, codeText, readyInfo, noticeText, turnT, countText; InputField codeIn;
    Button readyB, copyB, shareB;
    const string AppUrl = "https://apps.apple.com/app/id6760341433";
    static string Invite(string code) => Lang.T("おとうふつみつみで対戦しよう！\n合言葉：", "Let's play Tofu Stack together!\nRoom code: ") + code + "\n" + AppUrl;
    Versus V => Versus.Instance;

    void BuildVersus()
    {
        // ── 部屋 ──
        room = Page("Room", root, true);
        var c = Img(room.transform, ToonArt.Panel(Cream), new Vector2(.5f, .5f), Vector2.zero, new Vector2(346, 500)).transform;
        roomTitle = Label(c, "", 30, C(0xFF5A3C), 0); Place(roomTitle.rectTransform, new Vector2(.5f, 1), new Vector2(0, -46), new Vector2(320, 44));
        roomInfo = Label(c, "", 15, ToonArt.Ink, 0); roomInfo.horizontalOverflow = HorizontalWrapMode.Wrap; Place(roomInfo.rectTransform, new Vector2(.5f, 1), new Vector2(0, -108), new Vector2(300, 80));

        menuBox = Box(c);
        Btn(menuBox.transform, Lang.T("部屋を作る", "Create room"), 22, Orange, new Vector2(.5f, 0), new Vector2(0, 298), new Vector2(276, 72), () => { SoundKit.Play(Sfx.Tap); V.Open(true, ""); });
        var fi = Img(menuBox.transform, ToonArt.Panel(Color.white), new Vector2(.5f, 0), new Vector2(0, 210), new Vector2(276, 60));
        codeIn = fi.gameObject.AddComponent<InputField>(); codeIn.targetGraphic = fi;
        var ct = Label(fi.transform, "", 24, ToonArt.Ink, 0); Full(ct.rectTransform); ct.supportRichText = false; codeIn.textComponent = ct;
        var ph = Label(fi.transform, Lang.T("友達の合言葉", "Friend's code"), 17, C(0xB09A8C), 0); Full(ph.rectTransform); codeIn.placeholder = ph;
        codeIn.characterLimit = 8; codeIn.contentType = InputField.ContentType.Alphanumeric; codeIn.onValueChanged.AddListener(x => { string u = x.ToUpperInvariant(); if (u != x) codeIn.text = u; });
        Btn(menuBox.transform, Lang.T("合言葉で入る", "Join"), 20, Blue, new Vector2(.5f, 0), new Vector2(0, 142), new Vector2(276, 62), () => { SoundKit.Play(Sfx.Tap); string k = codeIn.text.Trim(); if (k.Length >= 4) V.Open(false, k); });

        waitBox = Box(c);
        codeText = Label(waitBox.transform, "", 46, C(0x3568C8), 0); Place(codeText.rectTransform, new Vector2(.5f, 0), new Vector2(0, 270), new Vector2(320, 60));
        shareB = Btn(waitBox.transform, Lang.T("友達に送る", "Send to friend"), 20, Orange, new Vector2(.5f, 0), new Vector2(0, 196), new Vector2(250, 64), () => { SoundKit.Play(Sfx.Tap); if (V.Line != null) Phone.Share(Invite(V.Line.Code)); });
        copyB = Btn(waitBox.transform, Lang.T("合言葉をコピー", "Copy code"), 16, Blue, new Vector2(.5f, 0), new Vector2(0, 124), new Vector2(210, 54), () => { SoundKit.Play(Sfx.Tap); GUIUtility.systemCopyBuffer = V.Line != null ? V.Line.Code : ""; copyB.GetComponentInChildren<Text>().text = Lang.T("コピーした", "Copied"); });

        readyBox = Box(c);
        readyInfo = Label(readyBox.transform, "", 18, ToonArt.Ink, 0); Place(readyInfo.rectTransform, new Vector2(.5f, 0), new Vector2(0, 250), new Vector2(300, 60));
        readyB = Btn(readyBox.transform, "", 26, Orange, new Vector2(.5f, 0), new Vector2(0, 160), new Vector2(276, 78), () => { SoundKit.Play(Sfx.Tap); V.Ready(); });
        Btn(c, Lang.T("タイトルへ", "Title"), 17, Gray, new Vector2(.5f, 0), new Vector2(0, 54), new Vector2(180, 54), () => { SoundKit.Play(Sfx.Tap); room.SetActive(false); G.ReturnToTitle(); });

        // ── だれの番か ──
        turnMine = Img(hud.transform, ToonArt.Button(Orange), new Vector2(.5f, 0), new Vector2(0, 66), new Vector2(270, 74)).gameObject; turnMine.GetComponent<Image>().raycastTarget = false;
        turnT = Label(turnMine.transform, "", 25, Color.white, 4); Full(turnT.rectTransform); turnT.rectTransform.offsetMin = new Vector2(0, 5);
        turnYours = Img(hud.transform, ToonArt.Panel(C(0xD8CCC4)), new Vector2(.5f, 0), new Vector2(0, 66), new Vector2(220, 58)).gameObject; turnYours.GetComponent<Image>().raycastTarget = false;
        Full(Label(turnYours.transform, Lang.T("相手の番", "Friend's turn"), 19, ToonArt.Ink, 0).rectTransform);

        countText = Label(hud.transform, "", 110, C(0xFFE45C), 8); Place(countText.rectTransform, new Vector2(.5f, .5f), new Vector2(0, 60), new Vector2(300, 160));

        // ── Unity からのお知らせ ──
        noticeBox = Page("Notice", root, true); var n = Img(noticeBox.transform, ToonArt.Panel(Cream), new Vector2(.5f, .5f), Vector2.zero, new Vector2(350, 520)).transform;
        noticeText = Label(n, "", 14, ToonArt.Ink, 0, TextAnchor.UpperLeft); noticeText.horizontalOverflow = HorizontalWrapMode.Wrap; noticeText.resizeTextForBestFit = true; noticeText.resizeTextMinSize = 9; noticeText.resizeTextMaxSize = 15; noticeText.verticalOverflow = VerticalWrapMode.Truncate;
        Full(noticeText.rectTransform); noticeText.rectTransform.offsetMin = new Vector2(24, 96); noticeText.rectTransform.offsetMax = new Vector2(-24, -28);
        Btn(n, Lang.T("読みました", "I have read this"), 18, Orange, new Vector2(.5f, 0), new Vector2(0, 52), new Vector2(230, 60), () => { SoundKit.Play(Sfx.Tap); Notices.Read(); });
    }
    static GameObject Box(Transform p) { var r = Rect("Box", p); Full(r); return r.gameObject; }

    public void OpenRoom() { SoundKit.Play(Sfx.Tap); V.Leave(); codeIn.text = ""; room.SetActive(true); Stat.Screen("versus"); }
    void RefreshVersus()
    {
        if (room == null) return;
        if (G.InVersus) room.SetActive(G.State == GameState.GameOver); else if (G.State == GameState.Playing) room.SetActive(false);
    }

    void TickVersus()
    {
        if (V == null || room == null) return;
        bool note = Notices.Any; if (noticeBox.activeSelf != note) noticeBox.SetActive(note); if (note) noticeText.text = Notices.Text;
        countText.text = V.Fighting && V.CountIn > 0 ? Mathf.CeilToInt(V.CountIn).ToString() : "";
        bool on = G.InVersus && G.State == GameState.Playing && V.Fighting && V.CountIn <= 0 && V.Me.end == 0, mine = on && V.MyTurn && !V.Dropped, yours = on && !V.MyTurn;
        if (turnMine.activeSelf != mine) turnMine.SetActive(mine); if (turnYours.activeSelf != yours) turnYours.SetActive(yours);
        if (mine) turnT.text = Lang.T("あなたの番", "Your turn") + (V.TurnLeft < 5.5f ? "  " + Mathf.Max(0, Mathf.CeilToInt(V.TurnLeft)) : "");
        if (!room.activeSelf) return;
        var l = V.Line; bool err = l != null && l.Error != NetLine.Trouble.None, joined = l != null && l.Joined && !err;
        menuBox.SetActive(l == null || err); waitBox.SetActive(l != null && !joined && !err); readyBox.SetActive(joined);
        if (l == null)
        {
            roomTitle.text = Lang.T("友達と対戦", "VS Friend");
            roomInfo.text = Lang.T("1つの塔に 交互に置こう！\n落とした方が負け", "Take turns on one tower.\nWhoever makes it fall loses!");
        }
        else if (err)
        {
            roomTitle.text = l.Error == NetLine.Trouble.Lost ? Lang.T("切れました", "Disconnected") : Lang.T("つながりません", "Can't connect");
            switch (l.Error)
            {
                case NetLine.Trouble.BadCode: roomInfo.text = Lang.T("合言葉がちがうか、部屋が閉じています", "Wrong code, or the room is closed"); break;
                case NetLine.Trouble.OldVersion: roomInfo.text = Lang.T("2人とも アプリを最新にしてください", "Both players need the latest version"); break;
                case NetLine.Trouble.Lost: roomInfo.text = Lang.T("相手が部屋を出たか、通信が切れました\nもう一度 部屋を作ってください", "Your friend left or the connection dropped.\nCreate a new room."); break;
                case NetLine.Trouble.Banned: roomInfo.text = Lang.T("このアカウントは対戦を使えません", "This account can't play online"); break;
                default: roomInfo.text = Lang.T("ネットの接続を確かめて、もう一度ためしてください", "Check your internet and try again"); break;
            }
        }
        else if (!joined)
        {
            bool h = l.Host && l.Code != "";
            roomTitle.text = l.Host ? Lang.T("合言葉", "Room code") : Lang.T("入っています…", "Joining…");
            roomInfo.text = h ? Lang.T("友達に送って、この画面のまま待とう", "Send it to your friend and wait here") : Lang.T("つないでいます…", "Connecting…");
            codeText.text = l.Host ? l.Code : ""; copyB.gameObject.SetActive(h); shareB.gameObject.SetActive(h);
            if (!h) copyB.GetComponentInChildren<Text>().text = Lang.T("合言葉をコピー", "Copy code");
        }
        else
        {
            bool after = V.Result != 0;
            roomTitle.text = V.Result == 1 ? Lang.T("勝ち！", "YOU WIN!") : V.Result == 2 ? Lang.T("負け…", "YOU LOSE") : Lang.T("つながった！", "Connected!");
            roomInfo.text = after ? Lang.T("2人で " + G.Score + "個 積んだ", "You stacked " + G.Score + " together") + "\n" + Lang.T(V.Wins + "勝 " + V.Losses + "敗", V.Wins + " wins, " + V.Losses + " losses") + "\n" + Lang.T("コイン+", "Coins +") + G.CoinsGot : Lang.T("1つの塔に 交互に置こう！\n落とした方が負け", "Take turns on one tower.\nWhoever makes it fall loses!");
            readyInfo.text = V.YouReady ? Lang.T("相手は準備できた！", "Your friend is ready!") : V.IReady ? Lang.T("相手を待っています…", "Waiting for your friend…") : "";
            readyB.interactable = !V.IReady; readyB.GetComponentInChildren<Text>().text = V.IReady ? Lang.T("準備できた", "Ready!") : after ? Lang.T("もう一回", "REMATCH") : Lang.T("はじめる", "START");
        }
    }

    public void TurnShow(bool mine) { if (mine) { turnMine.SetActive(true); StartCoroutine(Punch((RectTransform)turnMine.transform, .25f)); } }
}
