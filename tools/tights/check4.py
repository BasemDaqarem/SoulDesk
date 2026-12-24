# the mauve version covers exactly what the petrol version covers: python check4.py petrolfolder newfolder workers clips...
import sys;from azio import *
from multiprocessing import Pool
def part(x):
    a,b,k,F=x;P=Clip(f'{a}/%02d.az'%k);N=Clip(f'{b}/%02d.az'%k);S=src(k);R=[]
    for i in F:
        jp,ap=P.raw(i);jn,an=N.raw(i);d=lambda j:cv.imdecode(np.frombuffer(j,np.uint8),1).astype(np.int16);p,n=d(jp),d(jn);s,al=S[i];s=s.astype(np.int16);al=al>60
        t=cv.GaussianBlur((p[...,2]-p[...,0]-s[...,2]+s[...,0]).astype(np.float32),(0,0),.8)          # how far petrol moved red against blue
        m=cv.GaussianBlur(np.abs(p-n).max(-1).astype(np.float32),(0,0),.8)
        near=cv.dilate((t<-10).astype(np.uint8),np.ones((5,5),np.uint8))>0
        core=(t<-24)&al&(p.max(-1)>30)
        extra=int((m[(~near)&al]>9).sum());miss=int((core&(m<4)).sum());c=core&(p.max(-1)>70);col=np.median(n[c],0)[::-1] if c.sum()>200 else (np.nan,)*3
        q=np.abs(p-n).max(-1)[(~near)&al];R.append((ap==an,p.shape==n.shape,extra,miss,int(core.sum()),*col,float(q.mean()) if q.size else 0))
    return R
if __name__=='__main__':
    a,b=sys.argv[1:3]
    with Pool(int(sys.argv[3])) as W:
        for k in map(int,sys.argv[4:]):
            n=Clip(f'{a}/%02d.az'%k).n;n2=Clip(f'{b}/%02d.az'%k).n;r=np.array(sum(W.map(part,[(a,b,k,range(j,min(n,j+40))) for j in range(0,n,40)]),[]),np.float64);e=np.argsort(-r[:,2])[:3];m=np.argsort(-r[:,3])[:3]
            print(f'{k:2d} frames {n}/{n2} alpha as petrol {int(r[:,0].sum())} sizes {int(r[:,1].sum())} | outside: mean {r[:,8].mean():.2f}, new cloth px worst '+' '.join(f'{i}:{int(r[i,2])}' for i in e)+' | not recoloured worst '+' '.join(f'{i}:{int(r[i,3])}' for i in m)+' | rgb '+' '.join(f'{v:.0f}' for v in np.nanmedian(r[:,5:8],0))+' spread '+' '.join(f'{v:.0f}' for v in np.nanmax(r[:,5:8],0)-np.nanmin(r[:,5:8],0)),flush=True)
