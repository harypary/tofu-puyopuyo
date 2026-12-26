using System;
using UnityEngine;

public enum Air { None, Petal, Leaf, Snow, Firework, Bubble, Firefly }
public class Theme
{
    public string ja, en; public int price, wood = 0xE8B06A; public Air air; public bool stars = true, pack; public float starFrom = 2;
    public int[] top, bottom, tint; public Action<Backdrop> build;
    public string Name => Lang.T(ja, en);
}

/// <summary>背景の一覧と、それぞれの景色。</summary>
public partial class Backdrop
{
    static readonly int[] DayTint = { 0xFFFFFF, 0xFFF2DA, 0xFFC9A8, 0x7C86C8 };
    public static readonly Theme[] Themes =
    {
        new Theme { ja="豆腐屋の庭", en="Tofu Shop Garden", price=0, air=Air.Petal, build=b=>b.Garden(), tint=DayTint,
            top=new[]{0x3FA9F5,0x5B8DEB,0x7B57C2,0x1B2360}, bottom=new[]{0xBDEBFF,0xFFE3A6,0xFF9E6B,0x4E5FA8} },
        new Theme { ja="夏の海", en="Summer Beach", price=150, air=Air.None, wood=0xF0C98A, build=b=>b.Beach(), tint=DayTint,
            top=new[]{0x1E9BF0,0x3E8FE8,0xE0587A,0x1A2A6C}, bottom=new[]{0xA8F0F5,0xFFE9A8,0xFFB04F,0x5A6BC0} },
        new Theme { ja="もみじの寺", en="Autumn Temple", price=400, air=Air.Leaf, wood=0xD8935A, build=b=>b.Temple(), tint=DayTint,
            top=new[]{0x58A6E0,0xE08A4A,0xB0405A,0x2A1C50}, bottom=new[]{0xFFE9C0,0xFFD27A,0xFF8A4A,0x7A4A88} },
        new Theme { ja="雪の里", en="Snow Village", price=800, air=Air.Snow, wood=0xC98F5E, build=b=>b.Snow(), tint=new[]{0xFFFFFF,0xF0F0FF,0xD8B8E0,0x7A8CD0},
            top=new[]{0x4C93D8,0x5C7FD0,0x7A5CB8,0x141E54}, bottom=new[]{0xA9D4F2,0xD9C8F0,0xF0A0B8,0x46609F} },
        new Theme { ja="夏祭り", en="Summer Festival", price=1500, air=Air.Firework, wood=0xE0A060, starFrom=.4f, build=b=>b.Festival(), tint=new[]{0xE8C0C8,0xB8A0D0,0x9890CC,0x8488C8},
            top=new[]{0x4A3E9E,0x2E2C80,0x1C1F62,0x10143F}, bottom=new[]{0xFF8F6E,0xB85A9A,0x5A3F94,0x3A3A80} },
        new Theme { ja="竜宮城", en="Sea Palace", price=3000, air=Air.Bubble, wood=0xF2C6A0, stars=false, build=b=>b.Palace(), tint=new[]{0xF0FFFF,0xD8F4FF,0xB8D8FF,0x98A8F0},
            top=new[]{0x34C6DC,0x2A9FD8,0x3468C8,0x3A3CA8}, bottom=new[]{0x0F7FB8,0x145FA8,0x1C3F90,0x1A2468} },
        new Theme { ja="お月見", en="Moon Night", pack=true, air=Air.Firefly, wood=0xC88A5A, starFrom=.2f, build=b=>b.Moon(), tint=new[]{0xC8CCF0,0xB0B8E8,0x98A4E0,0x8890D8},
            top=new[]{0x2C3C8C,0x243078,0x1A2260,0x12163F}, bottom=new[]{0x8E8CD8,0x6E70C4,0x5058A8,0x3A4088} },
    };
    public static int PackTheme => Array.FindIndex(Themes, t => t.pack);

    void Garden()
    {
        Ground(0x86D05C, 0x76C24F); Path(0xC9CED6);
        // 豆腐屋（のれん・障子）
        var h = new Vector3(-6.2f, Lawn, 21);
        Box(h + new Vector3(0, .3f, 0), new Vector3(10.6f, .6f, 6.6f), .1f, 0x9A8F88); Box(h + new Vector3(0, 3.2f, 0), new Vector3(9.6f, 5.6f, 5.6f), .12f, 0xFFF0CF);
        for (int i = 0; i < 4; i++) { Box(h + new Vector3(-3.3f + i * 2.2f, 2.5f, -2.86f), new Vector3(2, 3.8f, .12f), .04f, 0xFFFBEF); Box(h + new Vector3(-3.3f + i * 2.2f, 2.5f, -2.95f), new Vector3(.1f, 3.7f, .06f), .02f, 0xA8693B, 0); Box(h + new Vector3(-3.3f + i * 2.2f, 3, -2.95f), new Vector3(1.9f, .1f, .06f), .02f, 0xA8693B, 0); }
        for (int i = 0; i < 5; i++) Box(h + new Vector3(-2.6f + i * 1.3f, 4.5f, -3.15f), new Vector3(1.22f, 1.5f, .1f), .04f, 0x2F62B8);
        for (int i = 0; i < 3; i++) Box(h + new Vector3(0, 6.4f + i * .75f, 0), new Vector3(12.4f - i * 2.4f, .95f, 8 - i * 1.7f), .3f, 0x4B5B78);
        foreach (var t in new[] { new Vector4(7.4f, Lawn, 18, 1.25f), new Vector4(13.5f, Lawn, 29, 1.5f), new Vector4(-16.5f, Lawn, 30, 1.4f) }) Tree(t, t.w, 0xFFB7CB, 0xFFA3BE);
        for (int i = 0; i < 9; i++) Box(new Vector3(1.6f + i * 1.7f, Lawn + 1.3f, 26), new Vector3(1.2f, 2.8f, .4f), .18f, 0xB9C25A);
        Box(new Vector3(9, Lawn + 1.8f, 25.7f), new Vector3(16, .3f, .3f), .1f, 0x8E9A42);
        Ball(new Vector3(6.6f, Lawn + .04f, 6.5f), new Vector3(8.4f, .25f, 6), 0xC9CED6); Ball(new Vector3(6.6f, Lawn + .14f, 6.5f), new Vector3(7.2f, .22f, 5), 0x58BDEB);
        Ball(new Vector3(5.4f, Lawn + .28f, 6), new Vector3(1.4f, .1f, 1), 0x4FA84B); Ball(new Vector3(7.6f, Lawn + .28f, 7.4f), new Vector3(1.1f, .1f, .8f), 0x4FA84B);
        StoneLamp(new Vector3(3.6f, Lawn, 13)); Hills(0x5FB56A, 0x74C274, 0x54A878); Clouds(0xE6F6FF);
    }
    void StoneLamp(Vector3 t)
    {
        const int st = 0xB4BAC4;
        Box(t + Vector3.up * .3f, new Vector3(1.7f, .6f, 1.7f), .12f, st); Box(t + Vector3.up * 1.4f, new Vector3(.7f, 1.8f, .7f), .15f, st);
        Box(t + Vector3.up * 2.7f, new Vector3(1.4f, 1, 1.4f), .12f, 0xFFD978).sharedMaterial = ToonArt.GlowMat(C(0xFFD978)); Box(t + Vector3.up * 3.45f, new Vector3(2.2f, .55f, 2.2f), .2f, st);
    }

    void Beach()
    {
        Ground(0xF8DC98, 0xEFCB7E);
        // 海と波うちぎわ
        Box(new Vector3(0, Lawn - .9f, 66), new Vector3(200, 2.1f, 100), .3f, 0xFFFFFF, 0); Box(new Vector3(0, Lawn - .86f, 67.2f), new Vector3(200, 2.14f, 100), .3f, 0x55D6E8, 0); Box(new Vector3(0, Lawn - .82f, 74), new Vector3(200, 2.18f, 100), .3f, 0x23A9E0, 0);
        for (int i = 0; i < 14; i++) Ball(new Vector3(R(-26, 26), Lawn + .3f, R(26, 60)), new Vector3(R(2, 5), .12f, .5f), 0xC8F4FA, 0);
        Palm(new Vector3(8.2f, Lawn, 14), 1.15f, 9); Palm(new Vector3(-9.5f, Lawn, 14.5f), 1.3f, -10); Palm(new Vector3(13, Lawn, 11), .9f, 6);
        // パラソル・いす・ボール
        var p = new Vector3(-4.6f, Lawn, 9); Box(p + Vector3.up * 2.4f, new Vector3(.24f, 5, .24f), .1f, 0xFFFFFF);
        Ball(p + Vector3.up * 4.7f, new Vector3(6, 2.2f, 6), 0xFF5A62); Ball(p + Vector3.up * 4.95f, new Vector3(3.3f, 2, 5.6f), 0xFFFFFF); Ball(p + Vector3.up * 5.1f, new Vector3(1.4f, 2, 5.2f), 0xFF5A62);
        Box(p + new Vector3(1.4f, .2f, -.6f), new Vector3(3.4f, .2f, 1.7f), .08f, 0x3EA0F0); Box(p + new Vector3(1.4f, .22f, -.6f), new Vector3(3.4f, .22f, .5f), .08f, 0xFFFFFF, 0);
        Ball(new Vector3(4.4f, Lawn + .8f, 5), Vector3.one * 1.6f, 0xFFD23E); Ball(new Vector3(4.4f, Lawn + .8f, 5), new Vector3(.7f, 1.66f, 1.66f), 0xFF5A62, 0);
        for (int i = 0; i < 7; i++) Ball(new Vector3(R(-9, 9), Lawn + .1f, R(-1, 13)), new Vector3(.6f, .3f, .5f), i % 2 == 0 ? 0xFFB0C0 : 0xFFFFFF);
        // ヨット・灯台・島
        Boat(new Vector3(-7, Lawn + .5f, 34), 1.5f, .5f, 0xE8485A); Boat(new Vector3(12, Lawn + .5f, 50), 1.3f, -.4f, 0x3A78D8);
        var l = new Vector3(9.5f, Lawn, 44); Ball(l + Vector3.up * .4f, new Vector3(13, 6, 8), 0x9A9088); for (int i = 0; i < 5; i++) Box(l + Vector3.up * (4 + i * 1.9f), new Vector3(3.2f - i * .25f, 1.95f, 3.2f - i * .25f), .5f, i % 2 == 0 ? 0xFFFFFF : 0xF0525A);
        Lamp(l + Vector3.up * 14, Vector3.one * 2, 0xFFE27A); Ball(l + Vector3.up * 15.1f, new Vector3(3, 1.4f, 3), 0xF0525A);
        for (int i = 0; i < 5; i++) Ball(new Vector3(-44 + i * 21, Lawn, 88), new Vector3(24, 9 + i % 2 * 5, 8), 0x58B884);
        Clouds(0xF4FBFF);
    }
    void Palm(Vector3 p, float s, float lean)
    {
        for (int i = 0; i < 6; i++) Box(p + new Vector3(Mathf.Sin(i * .18f) * lean * .16f * i * .4f, .7f + i * 1.25f, 0) * s, new Vector3(.75f - i * .05f, 1.4f, .75f - i * .05f) * s, .22f * s, i % 2 == 0 ? 0xB5824E : 0xA6733F);
        var top = p + new Vector3(Mathf.Sin(.95f) * lean * .16f * 2.1f, 8, 0) * s;
        for (int i = 0; i < 7; i++) { float a = -10 + i * 33.5f; var d = new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad) * .55f, (i % 2) * -.3f); var m = Ball(top + d * 1.9f * s, new Vector3(4.2f, 1, 1.4f) * s, i % 2 == 0 ? 0x3FBF62 : 0x2FA655); m.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg); }
        for (int i = 0; i < 3; i++) Ball(top + new Vector3(-.6f + i * .6f, -.5f, -.6f) * s, Vector3.one * .8f * s, 0x7A4A28);
    }
    void Boat(Vector3 p, float s, float v, int c)
    {
        var g = Group(p, s, v);
        Ball(new Vector3(0, .2f, 0), new Vector3(5, 1.5f, 2), c, .02f, g); Ball(new Vector3(0, .75f, 0), new Vector3(4.6f, .5f, 1.8f), 0xFFF0D8, 0, g); Ball(new Vector3(0, 3.2f, 0), new Vector3(.22f, 6, .22f), 0x8A5A3C, 0, g);
        Ball(new Vector3(.95f, 3.1f, 0), new Vector3(1.9f, 4, .3f), 0xFFFFFF, .02f, g); Ball(new Vector3(-.7f, 2.7f, 0), new Vector3(1.3f, 3, .3f), 0xFFE07A, .02f, g);
    }

    void Temple()
    {
        Ground(0xB9B45C, 0xE0A048); Path(0xBDB6AE);
        // 五重の塔
        var h = new Vector3(-5.6f, Lawn, 27); Box(h + Vector3.up * .5f, new Vector3(9.5f, 1, 7), .15f, 0xA39A92);
        for (int i = 0; i < 5; i++)
        {
            float w = 6.6f - i * .8f, y = 1 + i * 3.1f;
            Box(h + Vector3.up * (y + 1.1f), new Vector3(w, 2.3f, w * .7f), .1f, 0xFFF1D6); for (int k = 0; k < 4; k++) Box(h + new Vector3((k / 3f - .5f) * w, y + 1.1f, -w * .36f), new Vector3(.35f, 2.3f, .3f), .08f, 0xD8432F);
            Box(h + Vector3.up * (y + 2.45f), new Vector3(w + 3.6f, .7f, w * .7f + 2.6f), .3f, 0x4A5568); Box(h + Vector3.up * (y + 2.95f), new Vector3(w + 1.2f, .6f, w * .7f + 1), .25f, 0x3E485A);
        }
        Box(h + Vector3.up * 18.2f, new Vector3(.4f, 4, .4f), .15f, 0xE8B83A); for (int i = 0; i < 3; i++) Ball(h + Vector3.up * (17.4f + i), new Vector3(1.4f, .35f, 1.4f), 0xE8B83A);
        // 鳥居
        var t = new Vector3(5.4f, Lawn, 20); foreach (float x in new[] { -2.3f, 2.3f }) Box(t + new Vector3(x, 3.2f, 0), new Vector3(.75f, 6.6f, .75f), .25f, 0xE0452F);
        Box(t + Vector3.up * 5.1f, new Vector3(6, .55f, .5f), .12f, 0xE0452F); Box(t + Vector3.up * 6.7f, new Vector3(7.6f, .8f, .9f), .2f, 0xE0452F); Box(t + Vector3.up * 7.2f, new Vector3(8.2f, .4f, 1.1f), .15f, 0x3E3A44);
        Tree(new Vector3(9.8f, Lawn, 14), 1.05f, 0xF0582E, 0xFF8A2E, 0x6E4632); Tree(new Vector3(-11, Lawn, 16), 1.15f, 0xFFB02E, 0xF08028, 0x6E4632); Tree(new Vector3(14, Lawn, 30), 1.6f, 0xE84A34, 0xF0702E, 0x6E4632); Tree(new Vector3(3.4f, Lawn, 36), 1.4f, 0xFFC03E, 0xF59A2E, 0x6E4632);
        StoneLamp(new Vector3(-3.7f, Lawn, 11)); StoneLamp(new Vector3(3.9f, Lawn, 11));
        Hills(0xD9803E, 0xC9573A, 0xE0A040); Clouds(0xFFF0E0);
    }

    void Snow()
    {
        Ground(0xBFD8EE, 0xD6E8F6); Path(0x9FB4CC);
        // 雪をかぶった家
        var h = new Vector3(-6, Lawn, 20); Box(h + Vector3.up * 2.4f, new Vector3(8.4f, 5, 5.6f), .15f, 0x9C6A48);
        foreach (float x in new[] { -2.3f, 2.3f }) { Box(h + new Vector3(x, 2.6f, -2.85f), new Vector3(2.2f, 2, .14f), .05f, 0xFFD978).sharedMaterial = ToonArt.GlowMat(C(0xFFD978)); Box(h + new Vector3(x, 2.6f, -2.95f), new Vector3(.14f, 2, .08f), .02f, 0x6E4632, 0); Box(h + new Vector3(x, 2.6f, -2.95f), new Vector3(2.2f, .14f, .08f), .02f, 0x6E4632, 0); }
        for (int i = 0; i < 5; i++) Box(h + Vector3.up * (5.3f + i * .85f), new Vector3(11.2f - i * 2, 1, 7.4f - i * 1.1f), .35f, i == 0 ? 0xA9784E : 0xEEF6FF);
        Pine(new Vector3(8.2f, Lawn, 17), 1.25f); Pine(new Vector3(12.5f, Lawn, 25), 1.6f); Pine(new Vector3(3.6f, Lawn, 30), 1.4f); Pine(new Vector3(-14.5f, Lawn, 27), 1.7f); Pine(new Vector3(-12, Lawn, 13), 1);
        // かまくら
        var k = new Vector3(6, Lawn, 8.6f); Ball(k, new Vector3(6.4f, 7.4f, 5.6f), 0xEEF6FF); Lamp(k + new Vector3(-.3f, .7f, -2.1f), new Vector3(2.5f, 3.4f, 1.6f), 0xFFC860);
        // 雪だるま
        var s = new Vector3(-4.6f, Lawn, 7); Ball(s + Vector3.up * 1.1f, Vector3.one * 2.6f, 0xF4FAFF); Ball(s + Vector3.up * 2.9f, Vector3.one * 1.9f, 0xF4FAFF); Box(s + Vector3.up * 2.15f, new Vector3(1.7f, .4f, 1.7f), .18f, 0xF0525A); Box(s + new Vector3(0, 4, 0), new Vector3(1.2f, .8f, 1.2f), .2f, 0x3A78D8);
        foreach (float x in new[] { -.35f, .35f }) Ball(s + new Vector3(x, 3.1f, -.9f), Vector3.one * .22f, 0x3A2A28, 0); Ball(s + new Vector3(0, 2.85f, -1.1f), new Vector3(.25f, .25f, .6f), 0xFF9130, 0);
        Hills(0xA8C8E8, 0x93B8E0, 0xB8D4EE); Clouds(0xDCEBFA);
    }
    void Pine(Vector3 p, float s)
    {
        Box(p + Vector3.up * .9f * s, new Vector3(.8f, 2, .8f) * s, .2f * s, 0x7A5238);
        for (int i = 0; i < 4; i++) { float w = 5 - i * 1.15f, y = 2.3f + i * 1.45f; Ball(p + Vector3.up * y * s, new Vector3(w, 2.3f, w) * s, 0x2F8A68); Ball(p + Vector3.up * (y + .5f) * s, new Vector3(w * .82f, 1.6f, w * .82f) * s, 0xEEF6FF, 0); }
    }

    void Festival()
    {
        Ground(0xA88468, 0x977358); Path(0xC4B4A8);
        Stall(new Vector3(-7, Lawn, 15), 0xF0525A, 0xFFB02E); Stall(new Vector3(7.2f, Lawn, 15.5f), 0x3EA0F0, 0xFF7A9E); Stall(new Vector3(-9.5f, Lawn, 26), 0x35C46A, 0xFFE060); Stall(new Vector3(10.5f, Lawn, 27), 0xFF9130, 0xB080F0);
        // やぐら
        var y = new Vector3(0, Lawn, 36); foreach (float x in new[] { -3f, 3f }) Box(y + new Vector3(x, 5, -2), new Vector3(.6f, 11, .6f), .15f, 0xB5763E);
        Box(y + Vector3.up * 5.4f, new Vector3(7.4f, .7f, 5), .15f, 0xC98A48); for (int i = 0; i < 8; i++) Box(y + new Vector3(-3.15f + i * .9f, 4, -2.5f), new Vector3(.92f, 2.2f, .2f), .05f, i % 2 == 0 ? 0xF0525A : 0xFFFFFF, .03f);
        Box(y + new Vector3(0, 7.2f, -1), new Vector3(2.6f, 2.4f, 1.4f), .7f, 0xC8432F); Ball(y + new Vector3(0, 7.2f, -1.75f), new Vector3(2, 2, .3f), 0xFFF0D0); for (int i = 0; i < 3; i++) Box(y + Vector3.up * (11 + i * .8f), new Vector3(10 - i * 2.4f, .9f, 7 - i * 1.7f), .3f, 0x5A3F78);
        // ちょうちんの列
        for (int r = 0; r < 3; r++) for (int i = 0; i < 11; i++) { float u = (i - 5) / 5f, z = 11 + r * 9; Lantern(new Vector3(u * (12 + r * 4), Lawn + 8.6f + r * 1.7f + u * u * 2.2f, z), 1.1f + r * .15f, (i + r) % 2 == 0 ? 0xFF6A4A : 0xFFC94A); }
        Hills(0x4A4A88, 0x565298, 0x3E4480); Clouds(0x8A7AB8, 20);
    }
    void Stall(Vector3 p, int roof, int cloth)
    {
        Box(p + Vector3.up * 1.2f, new Vector3(5.6f, 2.4f, 2.4f), .12f, 0xC98A48); Box(p + new Vector3(0, 1.3f, -1.3f), new Vector3(5.2f, 1.7f, .15f), .05f, cloth); foreach (float x in new[] { -2.6f, 2.6f }) Box(p + new Vector3(x, 3.1f, -.9f), new Vector3(.3f, 6.2f, .3f), .08f, 0x8A5A3C);
        var back = Box(p + new Vector3(0, 3.8f, 1), new Vector3(5.2f, 3, .2f), .05f, 0xFFE6A8); back.sharedMaterial = ToonArt.GlowMat(C(0xFFE6A8));
        for (int i = 0; i < 6; i++) Box(p + new Vector3(-2.75f + i * 1.1f, 5.7f, -.4f), new Vector3(1.12f, 1.3f, 4), .25f, i % 2 == 0 ? roof : 0xFFFFFF);
        for (int i = 0; i < 5; i++) Ball(p + new Vector3(-2 + i, 2.7f, -.7f), Vector3.one * .75f, i % 2 == 0 ? 0xFF5A62 : 0xFFD23E);
    }

    void Palace()
    {
        Ground(0xE8D8A8, 0xD8C490);
        // 御殿
        var h = new Vector3(-1, Lawn, 32); Box(h + Vector3.up * .7f, new Vector3(20, 1.4f, 9), .2f, 0xF0E8E0); Box(h + Vector3.up * 1.7f, new Vector3(17, .8f, 8), .2f, 0xE0D4D0);
        Box(h + Vector3.up * 4.4f, new Vector3(14, 5, 6), .15f, 0xFFF1D6); for (int i = 0; i < 6; i++) Box(h + new Vector3(-6.8f + i * 2.72f, 4.4f, -3.3f), new Vector3(.8f, 5, .8f), .3f, 0xE8453F);
        Box(h + new Vector3(0, 3.9f, -3.1f), new Vector3(2.4f, 3.8f, .3f), .1f, 0xFFD978).sharedMaterial = ToonArt.GlowMat(C(0xFFD978));
        Box(h + Vector3.up * 7.3f, new Vector3(18.5f, .9f, 9.6f), .4f, 0x22B090); Box(h + Vector3.up * 8.1f, new Vector3(14, .9f, 7.2f), .4f, 0x1C9A80);
        Box(h + Vector3.up * 10, new Vector3(8, 3, 4.6f), .15f, 0xFFF1D6); for (int i = 0; i < 4; i++) Box(h + new Vector3(-3.6f + i * 2.4f, 10, -2.5f), new Vector3(.6f, 3, .6f), .25f, 0xE8453F);
        Box(h + Vector3.up * 11.9f, new Vector3(12, .9f, 7.4f), .4f, 0x22B090); Box(h + Vector3.up * 12.7f, new Vector3(8, .9f, 5.2f), .4f, 0x1C9A80); Box(h + Vector3.up * 13.4f, new Vector3(4.4f, .8f, 3.2f), .35f, 0x22B090); Lamp(h + Vector3.up * 14.6f, Vector3.one * 1.5f, 0xFFD94A);
        // さんご・海そう・貝
        Coral(new Vector3(7.4f, Lawn, 12), 1.3f, 0xFF7A9A); Coral(new Vector3(-7.6f, Lawn, 13), 1.5f, 0xFF9A5A); Coral(new Vector3(11.5f, Lawn, 21), 1.7f, 0xC080F0); Coral(new Vector3(-5, Lawn, 5.5f), .7f, 0xFF6A8A); Coral(new Vector3(-13, Lawn, 23), 1.8f, 0xFF7A9A);
        for (int i = 0; i < 14; i++) { float x = R(4.5f, 15) * (i % 2 == 0 ? 1 : -1), z = R(8, 28), l = R(3, 8); Box(new Vector3(x, Lawn + l * .5f, z), new Vector3(.55f, l, .4f), .2f, i % 3 == 0 ? 0x2FA878 : 0x3CC088, .05f, R(-9, 9)); }
        var s = new Vector3(4.8f, Lawn, 6); Ball(s + Vector3.up * .5f, new Vector3(3, 1.1f, 2.4f), 0xFFC4D8); var lid = Ball(s + new Vector3(0, 1.7f, .8f), new Vector3(3, 2.6f, .8f), 0xFFB0CC); lid.transform.localRotation = Quaternion.Euler(20, 0, 0); Lamp(s + new Vector3(0, 1.1f, -.2f), Vector3.one, 0xFFFFFF);
        Hills(0x1F6FA8, 0x2A80B8, 0x185E98);
        // 魚のむれ（上まで続く）
        int[] col = { 0xFF9130, 0xFFD23E, 0xFF6A8A, 0x7AE0E8, 0xB890F8 };
        for (int i = 0; i < 44; i++) Fish(new Vector3(R(-16, 16), -4 + i * 2.3f, R(16, 36)), R(.6f, 1.5f), R(.8f, 2) * (rnd.Next(2) == 0 ? 1 : -1), col[rnd.Next(5)]);
    }
    /// <summary>スタートパック限定：大きな満月・竹林・すすき・うさぎ</summary>
    void Moon()
    {
        Ground(0x4E7A68, 0x446C60); Path(0x9AA4C0);
        // 満月はカメラについてくる（どこまで積んでも見える）
        var m = Lamp(Vector3.zero, new Vector3(26, 26, 1), 0xFFE9A0); m.transform.SetParent(Camera.main.transform, false); m.transform.localPosition = new Vector3(9, 25, 95); extra = m.gameObject;
        foreach (var k in new[] { new Vector3(-.2f, .12f, .22f), new Vector3(.16f, -.16f, .17f), new Vector3(.2f, .2f, .1f) }) { var d = Lamp(Vector3.zero, Vector3.one, 0xF6D67E); d.transform.SetParent(m.transform, false); d.transform.localPosition = new Vector3(k.x, k.y, -.6f); d.transform.localScale = new Vector3(k.z, k.z, .1f); }
        // 竹林
        for (int i = 0; i < 22; i++)
        {
            float x = (i % 2 == 0 ? 1 : -1) * R(5.5f, 17), z = R(15, 32), l = R(15, 24); int n = 6; float tilt = R(-3, 3);
            for (int k = 0; k < n; k++) Box(new Vector3(x - Mathf.Sin(tilt * Mathf.Deg2Rad) * l * (k + .5f) / n, Lawn + l * (k + .5f) / n, z), new Vector3(.75f, l / n, .75f), .18f, k % 2 == 0 ? 0x5CB07A : 0x6CC088, .05f, tilt);
            for (int k = 0; k < 4; k++) { var f = Ball(new Vector3(x + R(-1.3f, 1.3f), Lawn + l * R(.65f, 1), z - .5f), new Vector3(2.4f, .5f, .4f), 0x48A070); f.transform.localRotation = Quaternion.Euler(0, 0, R(-45, 45)); }
        }
        // すすき・三方だんご・うさぎ
        for (int i = 0; i < 26; i++) { float x = R(4, 12) * (i % 2 == 0 ? 1 : -1), z = R(5, 14), l = R(2.5f, 4.5f), a = R(-16, 16); Box(new Vector3(x, Lawn + l * .5f, z), new Vector3(.14f, l, .14f), .06f, 0xB8B070, .03f, a); var h = Ball(new Vector3(x - Mathf.Sin(a * Mathf.Deg2Rad) * l * .55f, Lawn + l * 1.05f, z), new Vector3(.5f, 1.8f, .4f), 0xF6E6BC); h.transform.localRotation = Quaternion.Euler(0, 0, a * 1.6f); }
        var s = new Vector3(-4.6f, Lawn, 6); Box(s + Vector3.up * .7f, new Vector3(2, 1.4f, 2), .1f, 0xD8A868); Box(s + Vector3.up * 1.55f, new Vector3(3, .35f, 3), .1f, 0xE8BC7C);
        for (int r = 0; r < 3; r++) for (int i = 0; i < 3 - r; i++) Ball(s + new Vector3((i - (2 - r) * .5f) * .9f, 2.15f + r * .75f, 0), Vector3.one * .95f, 0xFFFFFF);
        Rabbit(new Vector3(4.6f, Lawn, 6.5f), 1.2f); Rabbit(new Vector3(6.8f, Lawn, 9.5f), .9f);
        StoneLamp(new Vector3(3.6f, Lawn, 14)); Hills(0x34508C, 0x3E5C9C, 0x2C447C); Clouds(0x8A94D0, 22);
    }
    void Rabbit(Vector3 p, float s)
    {
        Ball(p + new Vector3(0, .9f, 0) * s, new Vector3(1.9f, 1.8f, 2) * s, 0xFFF6F0); Ball(p + new Vector3(0, 2.3f, -.3f) * s, new Vector3(1.5f, 1.35f, 1.3f) * s, 0xFFF6F0);
        foreach (float x in new[] { -.35f, .35f }) { Ball(p + new Vector3(x, 3.5f, -.2f) * s, new Vector3(.45f, 1.6f, .35f) * s, 0xFFF6F0); Ball(p + new Vector3(x, 3.5f, -.36f) * s, new Vector3(.22f, 1.1f, .2f) * s, 0xFFB0C0, 0); Ball(p + new Vector3(x, 2.4f, -.92f) * s, Vector3.one * .18f * s, 0xE0405A, 0); }
    }
    void Coral(Vector3 p, float s, int c)
    {
        float[,] b = { { 0, 2, 0, 4 }, { -.9f, 2, 28, 3 }, { .9f, 2.2f, -28, 3.2f }, { -1.7f, 3.3f, 8, 2 }, { 1.8f, 3.7f, -8, 2.2f }, { .3f, 3.9f, -14, 2 } };
        for (int i = 0; i < 6; i++) Box(p + new Vector3(b[i, 0], b[i, 1], 0) * s, new Vector3(.75f, b[i, 3], .75f) * s, .36f * s, c, .05f, b[i, 2]);
    }
    void Fish(Vector3 p, float s, float v, int c)
    {
        var g = Group(p, s, v); float d = Mathf.Sign(v);
        Ball(new Vector3(-1.15f * d, 0, 0), new Vector3(.8f, 1.1f, .25f), c, .02f, g); Ball(Vector3.zero, new Vector3(2, 1.2f, .7f), c, .02f, g); Ball(new Vector3(-.1f * d, 0, -.12f), new Vector3(.4f, 1.12f, .6f), 0xFFFFFF, 0, g); Ball(new Vector3(.6f * d, .15f, -.28f), Vector3.one * .24f, 0x3A2A28, 0, g);
    }
}
