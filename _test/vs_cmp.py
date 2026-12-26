# 2人の塔が同じかを比べる。 vs_cmp.py 出力先
import sys,os
for d in ('normal','relay'):
    p=[os.path.join(sys.argv[1],d,f'vs_{r}.txt') for r in ('host','guest')]
    if not all(map(os.path.exists,p)): continue
    a,b=[{tuple(l.split()[1:3]):l.split()[3:] for l in open(x) if l.startswith('T ')} for x in p]
    m=0;n=0;ng=0
    for k in a.keys()&b.keys():
        if len(a[k])!=len(b[k]): ng+=1; continue
        for x,y in zip(a[k],b[k]): n+=1; m=max(m,*(abs(float(u)-float(v)) for u,v in zip(x.split(','),y.split(','))))
    print(d,'比べた番',len(a.keys()&b.keys()),'/',len(a),len(b),'個数ちがい',ng,'位置の最大差(m)',round(m,3))
