# measurements on the finished clips: python check.py workers clips...
import sys,struct;from mask import *
from multiprocessing import Pool
import os
NEW=os.environ.get('CHECK_DIR',os.environ.get('TIGHTS_OUT','out'))+'/%02d.az'
def teal(lab): h,c=hues(lab);return (np.abs(h)>150)|((h<-75)&(c>3))      # colours that only the fabric has
def part(x):
    k,lo,hi=x;N=Clip(NEW%k);O=Clip(A%k);S=src(k);J=Job(k);R=[];prev=None
    for i in range(max(0,lo-1),hi):
        c,a=N[i];jo,po=O.raw(i);jn,pn=N.raw(i);s,_=S[i];oa=cv.imdecode(np.frombuffer(po,np.uint8),0);big=c.shape[0]>1000
        d=np.abs(c.astype(np.int16)-s).max(-1);tint=(cv.GaussianBlur(c.astype(np.int16)[...,2]-c[...,0]-(s.astype(np.int16)[...,2]-s[...,0]),(0,0),.8)<-24)&(a>60)
        lab=labf(c);hu,ch=hues(lab);H=c.shape[0];p=J.prior(i,1 if big else 1);p=p if big else cv.resize(p,(c.shape[1],H),interpolation=cv.INTER_AREA)
        skin=(hu>22)&(hu<80)&(ch>13)&(lab[...,0]>42)&(a>100)&~tint
        z=np.ones(a.shape,bool)
        if k in (10,11): z[:]=False;z[925:1048,225:390]=True
        ys=np.where(tint.any(1))[0];top=ys[0] if ys.size else H
        leg=(p[...,0]>.75)&(a>100)&z;arm=(p[...,2]>.85)&(p[...,0]<.05)&(a>100);cloth=(p[...,3]>.93)&(a>100)
        o3=np.ones((3,3),np.uint8);bare=cv.morphologyEx((skin&leg).astype(np.uint8),cv.MORPH_OPEN,o3);hand=cv.morphologyEx((tint&arm).astype(np.uint8),cv.MORPH_OPEN,o3);sk=cv.morphologyEx((tint&cloth).astype(np.uint8),cv.MORPH_OPEN,o3)
        n,l,st,_=cv.connectedComponentsWithStats(bare);blob=int(st[1:,4].max()) if n>1 else 0
        far=cv.dilate(tint.astype(np.uint8),np.ones((9,9),np.uint8))==0;m=far&(a>60);g=cv.cvtColor(s,cv.COLOR_BGR2GRAY)
        flick=0
        if prev is not None and prev[1].shape==s.shape:
            still=cv.dilate((np.abs(s.astype(np.int16)-prev[1]).max(-1)>9).astype(np.uint8),np.ones((5,5),np.uint8))==0
            flick=int(((tint!=prev[0])&still&(a==255)).sum())
        prev=(tint,s)
        if i<lo: continue
        inn=tint&(cv.erode(tint.astype(np.uint8),np.ones((9,9),np.uint8))>0)
        R.append((i,c.shape==s.shape and a.shape==oa.shape,pn==po,int((a!=oa).sum()),int(((a!=oa)&~((a==255)&(oa>=100))).sum()),int(leg.sum()),int(bare.sum()),blob,int(hand.sum()),int(sk.sum()),float(d[m].mean()) if m.any() else 0,int((d[m]>30).sum()),flick,int(tint.sum()),*(np.median(c[inn],0)[::-1] if inn.sum()>50 else (np.nan,)*3)))
    return R
if __name__=='__main__':
    with Pool(int(sys.argv[1])) as P:
        for k in map(int,sys.argv[2:]):
            n=Clip(A%k).n;m=Clip(NEW%k).n;q=max(1,n//40);e=[round(n*j/q) for j in range(q+1)];r=np.array(sum(P.map(part,[(k,e[j],e[j+1]) for j in range(q)]),[]),float);np.save(f'log/chk{k:02d}.npy',r)
            w=lambda c:' '.join(f'{int(i)}:{int(v)}' for i,v in sorted(zip(r[:,0],r[:,c]),key=lambda t:-t[1])[:4] if v>0)
            print(f'{k:2d} frames {m}/{n} size ok {int(r[:,1].sum())} alpha same {int(r[:,2].sum())}, changed {r[:,3].mean():.0f}px/fr (wrong kind {int(r[:,4].sum())}) | bare {100*r[:,6].sum()/max(1,r[:,5].sum()):.3f}% worst blob {w(7)} | hand {w(8)} | cloth {w(9)} | outside diff {r[:,10].mean():.2f}, >30: {r[:,11].mean():.0f}px | flicker mean {r[:,12].mean():.0f} of {r[:,13].mean():.0f}, worst {w(12)} | rgb {np.nanmedian(r[:,14]):.0f} {np.nanmedian(r[:,15]):.0f} {np.nanmedian(r[:,16]):.0f}',flush=True)
