# bare skin left on the feet: python check3.py folder workers clips|clip:frame,frame...   (soles of beige colour are listed as well)
import sys;from mask import *
from multiprocessing import Pool
def part(x):
    d,k,F=x;N=Clip(f'{d}/%02d.az'%k);S=src(k);J=Job(k);R=[]
    for i in F:
        c,a=N[i];s,_=S[i];big=c.shape[0]>1000;u=1 if big else .67
        q=lambda z:z[...,2].astype(np.int16)-z[...,0]
        t=(cv.GaussianBlur(q(c)-q(s),(0,0),.8)<-24)&(a>60);p=J.prior(i,1);p=p if big else cv.resize(p,(c.shape[1],c.shape[0]),interpolation=cv.INTER_AREA)
        lab=labf(c);hu,ch=hues(lab);ys=np.where(t.sum(1)>5)[0]
        if not ys.size: R.append((i,0,0,0));continue
        Y=np.arange(t.shape[0])[:,None]
        g=((hu>14)&(hu<80)&(ch>14)&(lab[...,0]>50)&(a>150)&~t&(Y>ys[-1]-int(330*u))&(p[...,0]+p[...,1]>.35)).astype(np.uint8);g=cv.morphologyEx(g,cv.MORPH_OPEN,cv.getStructuringElement(cv.MORPH_ELLIPSE,(3,3)))
        n,l,st,ce=cv.connectedComponentsWithStats(g);b=1+int(np.argmax(st[1:,4])) if n>1 else 0
        R.append((i,int(st[b,4]),*ce[b].astype(int)) if b else (i,0,0,0))
    return R
if __name__=='__main__':
    d=sys.argv[1]
    with Pool(int(sys.argv[2])) as P:
        for z in sys.argv[3:]:
            k,_,f=z.partition(':');k=int(k);n=Clip(f'{d}/%02d.az'%k).n;F=list(map(int,f.split(','))) if f else list(range(n));r=np.array(sum(P.map(part,[(d,k,F[j:j+60]) for j in range(0,len(F),60)]),[]))
            np.save(f'log/c3_{k:02d}.npy',r);h=sorted(r[r[:,1]>=18].tolist(),key=lambda v:-v[1]);print(f'{k} feet: {len(h)} frames, median {np.median(r[:,1]):.0f} | '+' '.join(f'{v[0]}:{v[1]}@{v[2]},{v[3]}' for v in h[:24]),flush=True)
