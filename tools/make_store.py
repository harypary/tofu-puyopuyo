"""紹介画像と課金の審査用画像を作る（豆腐屋ののれんに見出し、下にゲーム画面）
  python tools/make_store.py store 撮った先   … 撮った先/{phone,pad}_{ja,en}/{day,versus,…}.png → store/shots/{phone,pad}_{ja,en}/01_day.png …
  python tools/make_store.py iap 撮った先     … 撮った先/iap/iap.png（英語・ドル・1290x2796）→ store/iap/iap_<id>.png（その行を赤枠）"""
import glob, os, sys
from PIL import Image, ImageDraw, ImageFont
R = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'); sys.path.insert(0, os.path.join(R, 'store')); sys.stdout.reconfigure(encoding='utf-8')
from texts import SHOTS, CAPS
FONT = glob.glob(os.path.join(R, 'Assets/Resources/Fonts/TofuFont.ttf'))[0]
SIZE = {'phone': (1290, 2796), 'pad': (2064, 2752)}
# のれんの色・後ろの色（場面ごと）
COL = [('#1f4fa3', '#ffd34d'), ('#d8392f', '#ffc83a'), ('#c4481c', '#ffb35c'), ('#4a2f9c', '#ff9ec4'), ('#0f7a78', '#a9e8d2'), ('#b8367a', '#ffd9a0'), ('#28357f', '#b9b4ff')]
def fit(d, lines, w, big):
    while max(d.textlength(t, ImageFont.truetype(FONT, big)) for t in lines) > w: big -= 4
    return ImageFont.truetype(FONT, big)
def one(src, kind, lang, n):
    W, H = SIZE[kind]; pic = Image.open(src).convert('RGB'); assert pic.size == (W, H), (src, pic.size)
    noren, back = COL[n]; s = 2; im = Image.new('RGB', (W, H), back); d = ImageDraw.Draw(im); lines = CAPS[lang][n]
    dot = Image.new('RGBA', (W, H)); q = ImageDraw.Draw(dot); step = W // 9
    for y in range(-1, H // step + 1):
        for x in range(10): q.ellipse([x * step + (y % 2) * step // 2 - 26, y * step - 26, x * step + (y % 2) * step // 2 + 26, y * step + 26], fill=(255, 255, 255, 60))
    im.paste(dot, (0, 0), dot); d = ImageDraw.Draw(im)
    nh = 520 if kind == 'phone' else 500; cut = 5; gap = 10; cw = W / cut   # のれん：さお＋5枚の布
    for i in range(cut): d.rounded_rectangle([i * cw + gap / 2, -60, (i + 1) * cw - gap / 2, nh - (0 if i % 2 else 26)], 34, fill=noren)
    d.rectangle([0, 0, W, nh - 130], fill=noren); d.rectangle([0, 0, W, 26], fill='#8a5a2b'); d.rectangle([0, 26, W, 32], fill='#5e3a17')
    f = fit(d, lines, W * .9, 132 if kind == 'phone' else 150); lh = f.size * 1.32; y0 = 60 + (nh - 130 - 60 + 40 - lh * 2) / 2 + lh / 2
    for k, t in enumerate(lines): d.text((W / 2, y0 + k * lh), t, font=f, fill='#ffffff' if k == 0 else '#ffe45c', anchor='mm', stroke_width=5, stroke_fill='#1b1b2e')
    top = nh + 44; bot = H - 50; k = min((bot - top) / H, .9); w, h = int(W * k), int(H * k); x = (W - w) // 2; rad = 64
    m = Image.new('L', (w * s, h * s)); ImageDraw.Draw(m).rounded_rectangle([0, 0, w * s - 1, h * s - 1], rad * s, fill=255); m = m.resize((w, h), Image.LANCZOS)
    d.rounded_rectangle([x - 18, top - 18, x + w + 18, top + h + 18], rad + 18, fill='#2a1c14'); im.paste(pic.resize((w, h), Image.LANCZOS), (x, top), m)
    out = os.path.join(R, 'store/shots', f'{kind}_{lang}'); os.makedirs(out, exist_ok=True); im.save(os.path.join(out, f'{n + 1:02}_{SHOTS[n]}.png'), optimize=True)
if sys.argv[1] == 'store':
    from concurrent.futures import ThreadPoolExecutor
    with ThreadPoolExecutor(6) as e: list(e.map(lambda a: one(*a), [(os.path.join(sys.argv[2], f'{k}_{l}', n + '.png'), k, l, i) for k in SIZE for l in CAPS for i, n in enumerate(SHOTS)]))
    print('できた', len(glob.glob(os.path.join(R, 'store/shots/*/*.png'))), '枚')
else:
    src = Image.open(os.path.join(sys.argv[2], 'iap/iap.png')).convert('RGB'); assert src.size == (1290, 2796); os.makedirs(os.path.join(R, 'store/iap'), exist_ok=True)
    ROWS = eval(sys.argv[3])   # 5行の [上,下]（撮った画像を見て渡す）
    for key, (a, b) in zip(('starter', 'noads', 'coins1', 'coins2', 'coins3'), ROWS):
        im = src.copy(); ImageDraw.Draw(im).rounded_rectangle([78, a, 1212, b], 40, outline='#ff0000', width=14); im.save(os.path.join(R, f'store/iap/iap_{key}.png'))
    print('審査用', ROWS)
