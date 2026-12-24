# stronger check of finished clips: cloth on things that are not leg, and bare skin beside the cloth.  python check2.py folder workers clips|clip:frame,frame...
import sys;from mask import *
from multiprocessing import Pool
def part(x):
    d,k,F=x;N=Clip(f'{d}/%02d.az'%k);S=src(k);J=Job(k);R=[]
    for i in F:
        c,a=N[i];s,_=S[i];big=c.shape[0]>1000
        q=lambda z:z[...,2].astype(np.int16)-z[...,0]
        t=(cv.GaussianBlur(q(c)-q(s),(0,0),.8)<-24)&(a>60);p=J.prior(i,1);p=p if big else cv.resize(p,(c.shape[1],c.shape[0]),interpolation=cv.INTER_AREA)
        lab=labf(c);hu,ch=hues(lab);u=1 if big else .5;ys=np.where(t.sum(1)>5)[0]
        if not ys.size: R.append((i,0,0,0,0,0,0));continue
        foot=ys[-1]-int(130*u);Y=np.arange(t.shape[0])[:,None];o=np.ones((3,3),np.uint8)
        w=cv.morphologyEx((t&(p[...,0]<.3)&(Y<foot)).astype(np.uint8),cv.MORPH_OPEN,o)
        n,l,st,ce=cv.connectedComponentsWithStats(w);b=1+int(np.argmax(st[1:,4])) if n>1 else 0
        A=(st[b,4],*ce[b].astype(int)) if b else (0,0,0)
        g=((hu>24)&(hu<120)&(ch>11)&(lab[...,0]>32)&(a>100)&~t&(p[...,2]<.5)&(p[...,3]<.9)&(Y<foot)).astype(np.uint8)
        n,l,st,ce=cv.connectedComponentsWithStats(cv.morphologyEx(g,cv.MORPH_OPEN,np.ones((2,2),np.uint8)));near=cv.dilate(t.astype(np.uint8),np.ones((5,5),np.uint8))>0
        B=(0,0,0)
        if n>1:
            tc=np.bincount(l[near],minlength=n)/np.maximum(st[:,4],1);le=np.bincount(l.ravel(),weights=p[...,0].ravel(),minlength=n)/np.maximum(st[:,4],1)
            v=st[:,4]*((tc>.35)|(le>.5));v[0]=0;b=int(np.argmax(v));B=(int(v[b]),*ce[b].astype(int)) if v[b] else B
        R.append((i,*A,*B))
    return R
if __name__=='__main__':
    d=sys.argv[1]
    with Pool(int(sys.argv[2])) as P:
        for z in sys.argv[3:]:
            k,_,f=z.partition(':');k=int(k);n=Clip(f'{d}/%02d.az'%k).n;F=list(map(int,f.split(','))) if f else list(range(n));r=sum(P.map(part,[(d,k,F[j:j+60]) for j in range(0,len(F),60)]),[]);r=np.array(r)
            np.save(f'log/c2_{k:02d}.npy',r)
            for c,m,w in ((1,25,'not leg'),(4,12,'bare')):
                h=sorted(r[r[:,c]>=m].tolist(),key=lambda v:-v[c]);print(f'{k} {w}: {len(h)} frames | '+' '.join(f'{v[0]}:{v[c]}@{v[c+1]},{v[c+2]}' for v in h[:14]),flush=True)
