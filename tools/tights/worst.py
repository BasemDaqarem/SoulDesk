# before and after round the places that check2.py found worst: worst.py out clip...
import sys,subprocess,numpy as np
L=[]
for k in map(int,sys.argv[2:]):
    r=np.load(f'log/c2_{k:02d}.npy').astype(int)
    for c,m,n,g in ((1,25,9,3),(4,14,9,8)):
        s=[]
        for v in sorted(r[r[:,c]>=m].tolist(),key=lambda v:-v[c]):
            if all(abs(v[0]-u)>=g for u in s): s.append(v[0]);L.append(f'{k}:{v[0]}:{min(728,max(0,v[c+1]-40))}:{max(0,v[c+2]-30)}')
            if len(s)==n: break
print(len(L));subprocess.run([sys.executable,'zz.py',sys.argv[1],'3','80','60',*L])
