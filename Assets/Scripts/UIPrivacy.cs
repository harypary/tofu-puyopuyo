using UnityEngine;
using UnityEngine.UI;

/// <summary>プライバシー：ポリシー・遊び方の記録・広告の同意。記録の質問は、3回遊んだあとの題名で1度だけ。</summary>
public partial class UIManager
{
    GameObject priv, ask; Button statB, consentB; Text statNote;

    void BuildPrivacy()
    {
        priv = Page("Privacy", root, true);
        var c = Img(priv.transform, ToonArt.Panel(Cream), new Vector2(.5f, .5f), Vector2.zero, new Vector2(336, 440)).transform;
        var h = Label(c, Lang.T("プライバシー", "Privacy"), 25, C(0xFF5A3C), 0); Place(h.rectTransform, new Vector2(.5f, 1), new Vector2(0, -44), new Vector2(300, 40));
        Btn(c, Lang.T("プライバシーポリシー", "Privacy policy"), 17, Blue, new Vector2(.5f, 0), new Vector2(0, 330), new Vector2(276, 58), () => { SoundKit.Play(Sfx.Tap); Application.OpenURL(PolicyUrl); });
        statB = Btn(c, "", 17, Green, new Vector2(.5f, 0), new Vector2(0, 258), new Vector2(276, 58), () => { SoundKit.Play(Sfx.Tap); Stat.Answer(!Stat.Yes); RefreshPrivacy(); });
        statNote = Label(c, "", 13, C(0x7A5A48), 0); statNote.horizontalOverflow = HorizontalWrapMode.Wrap; Place(statNote.rectTransform, new Vector2(.5f, 0), new Vector2(0, 202), new Vector2(284, 44));
        consentB = Btn(c, Lang.T("広告の同意を変える", "Ad consent options"), 17, Purple, new Vector2(.5f, 0), new Vector2(0, 136), new Vector2(276, 58), () => { SoundKit.Play(Sfx.Tap); AdManager.Redo(); });
        Btn(c, Lang.T("とじる", "Close"), 17, Gray, new Vector2(.5f, 0), new Vector2(0, 58), new Vector2(180, 54), () => { SoundKit.Play(Sfx.Tap); priv.SetActive(false); });

        ask = Page("Ask", root, true);
        var k = Img(ask.transform, ToonArt.Panel(Cream), new Vector2(.5f, .5f), Vector2.zero, new Vector2(336, 350)).transform;
        var q = Label(k, Lang.T("遊び方の記録を 送る？", "Share play data?"), 22, C(0xFF5A3C), 0); Place(q.rectTransform, new Vector2(.5f, 1), new Vector2(0, -44), new Vector2(312, 40));
        var n = Label(k, Lang.T("積んだ数などを、ゲームを良くするために使います。名前や連絡先は送りません。\nお店の「プライバシー」で、いつでも変えられます。", "Things like your scores help us improve the game. We never send your name or contacts.\nChange this anytime in Store > Privacy."), 14, ToonArt.Ink, 0);
        n.horizontalOverflow = HorizontalWrapMode.Wrap; Place(n.rectTransform, new Vector2(.5f, 1), new Vector2(0, -122), new Vector2(290, 110));
        Btn(k, Lang.T("送る", "Share"), 19, Green, new Vector2(.5f, 0), new Vector2(0, 126), new Vector2(250, 60), () => Reply(true));
        Btn(k, Lang.T("送らない", "Don't share"), 19, Blue, new Vector2(.5f, 0), new Vector2(0, 56), new Vector2(250, 60), () => Reply(false));
    }
    public bool Asking => ask != null && ask.activeSelf;
    void Reply(bool yes) { SoundKit.Play(Sfx.Tap); Stat.Answer(yes); ask.SetActive(false); }
    public void OpenPrivacy() { SoundKit.Play(Sfx.Tap); priv.SetActive(true); RefreshPrivacy(); }
    void RefreshPrivacy()
    {
        statB.GetComponentInChildren<Text>().text = Stat.Yes ? Lang.T("遊び方の記録：送る", "Play data: ON") : Lang.T("遊び方の記録：送らない", "Play data: OFF");
        ((Image)statB.targetGraphic).sprite = ToonArt.Button(Stat.Yes ? Green : Gray); statB.interactable = !Stat.Blocked;
        statNote.text = Stat.Blocked ? Lang.T("広告の同意で断っているので、送りません", "Off, because you declined data storage in the ad consent") : Lang.T("ゲームを良くするために使います。\nやめると、これまでの分も消します", "Helps us improve the game.\nTurning it off also deletes past data.");
        consentB.gameObject.SetActive(AdManager.CanRedo);
    }
}
