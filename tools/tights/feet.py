# before and after round the places that check3.py found: feet.py out n clip...
import sys,subprocess,numpy as np
L=[]
for k in map(int,sys.argv[3:]):
    r=np.load(f'log/c3_{k:02d}.npy')
    for v in sorted(r[r[:,1]>=18].tolist(),key=lambda v:-v[1])[:int(sys.argv[2])]: L.append(f'{k}:{v[0]}:{min(688,max(0,v[2]-40))}:{min(1092,max(0,v[3]-30))}')
print(len(L));subprocess.run([sys.executable,'zz.py',sys.argv[1],'3','80','60',*L])
