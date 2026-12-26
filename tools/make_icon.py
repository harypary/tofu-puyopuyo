"""アイコン：1.0 の絵（青いグラデーション・あわ・大きな豆腐）を描き直した物。 python tools/make_icon.py 出力先"""
import sys
from PIL import Image, ImageDraw, ImageFilter
import numpy as np
out = sys.argv[1]; Z = 2048
def col(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float)
def grad(w, h, a, b): t = np.linspace(0, 1, h)[:, None, None]; return Image.fromarray(np.broadcast_to(col(a) * (1 - t) + col(b) * t, (h, w, 3)).round().astype('uint8'))
def mask(box, r): m = Image.new('L', (Z, Z)); ImageDraw.Draw(m).rounded_rectangle(box, r, fill=255); return m
def put(im, m, a, b, box): x0, y0, x1, y1 = map(int, box); g = Image.new('RGB', (Z, Z), b); g.paste(grad(x1 - x0, y1 - y0, a, b), (x0, y0)); im.paste(g, (0, 0), m)
def tofu(im, cx, cy, w, h, deg):
    lay = Image.new('RGB', (Z, Z), '#cbbf9f'); x0, y0, x1, y1 = Z / 2 - w / 2, Z / 2 - h / 2, Z / 2 + w / 2, Z / 2 + h / 2; r = h * .2; e = 26
    full = mask((x0, y0, x1, y1), r); inner = mask((x0 + e, y0 + e, x1 - e, y1 - e), r - e)
    put(lay, inner, '#f8f5ee', '#f3eee2', (x0, y0, x1, y1))
    top = Image.composite(inner, Image.new('L', (Z, Z)), mask((0, 0, Z, y0 + h * .42), 0)); lay.paste('#ffffff', (0, 0), top)       # 上の面
    d = ImageDraw.Draw(lay); y = y0 + h * .42; d.rounded_rectangle((x0 + 60, y - 6, x1 - 60, y + 6), 6, fill='#d9d0ba')                # 角の線
    mv = dict(resample=Image.BICUBIC, translate=(cx - Z / 2, cy - Z / 2)); full = full.rotate(deg, **mv); lay = lay.rotate(deg, fillcolor='#cbbf9f', **mv)
    sh = Image.new('L', (Z, Z)); sh.paste(full, (0, 34)); im.paste('#1f5fb0', (0, 0), sh.filter(ImageFilter.GaussianBlur(34)).point(lambda v: int(v * .42)))
    im.paste(lay, (0, 0), full)
def bubble(im, x, y, r):
    m = Image.new('L', (Z, Z)); d = ImageDraw.Draw(m); d.ellipse((x - r, y - r, x + r, y + r), fill=34, outline=190, width=int(r * .17))
    d.arc((x - r * .62, y - r * .62, x + r * .62, y + r * .62), 195, 255, fill=235, width=int(r * .15)); im.paste('#ffffff', (0, 0), m.filter(ImageFilter.GaussianBlur(3)))
def make(name, blocks, bubbles):
    im = grad(Z, Z, '#3a7fd8', '#90d2f6')
    for b in bubbles[:-1]: bubble(im, *b)
    for b in blocks: tofu(im, *b)
    bubble(im, *bubbles[-1]); im.resize((1024, 1024), Image.LANCZOS).save(f'{out}/{name}.png')
make('icon1', [(1024, 1050, 1420, 980, 0)], [(300, 330, 90), (1640, 290, 130), (1770, 1790, 105), (350, 1650, 160)])
make('icon2', [(1000, 1385, 1330, 760, 0), (1080, 650, 1330, 760, -4)], [(210, 420, 85), (1850, 1120, 105), (1840, 1840, 85), (300, 1800, 140)])
