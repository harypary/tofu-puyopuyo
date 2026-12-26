import csv,glob,os,sys,statistics as s
print('ボット        回数 秒(中央) 個数(少/中央/最大) 高さm(中央)')
for f in sorted(glob.glob(sys.argv[1]+'/bot_*.csv')):
    r=list(csv.DictReader(open(f)))
    if not r: print(os.path.basename(f),0); continue
    g=lambda k:sorted(float(x[k]) for x in r); n=g('score')
    print(f"{os.path.basename(f)[4:-4]:14} {len(r):3} {s.median(g('sec')):6.0f}   {n[0]:.0f}/{s.median(n):.0f}/{n[-1]:.0f}   {s.median(g('height')):.1f}")
