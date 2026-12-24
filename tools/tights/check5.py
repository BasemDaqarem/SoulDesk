# places the leg map calls leg but the dye leaves bare: python check5.py workers clips...
import sys;from run import *
from write import cell
from multiprocessing import Pool
def part(x):
    k,F=x;M=loadmask(k);S=src(k);R=[]
    for i in F:
        c,a=S[i];y0,_,q,f=M[i];q,f=cell(q),cell(f);big=c.shape[0]>1000;plain=bool((f[:2,:2]==255).all())
        if not big:
            z=c.shape[0]/1152;full=np.zeros((1152,768),np.uint8);full[y0:]=q;q=cv.resize(full,(c.shape[1],c.shape[0]),interpolation=cv.INTER_AREA);full[y0:]=f;f=cv.resize(full,(c.shape[1],c.shape[0]),interpolation=cv.INTER_NEAREST);y0=int(y0*z);q=q[y0:];f=f[y0:]
        aa=a[y0:];h,s=tidy(q,f,aa,big,plain);t0=share(c[y0:],aa,h,s,q,big,plain)[0];t=patches(h,s,f,t0,big);d=((t-t0>.3)&(aa>60)).astype(np.uint8);dn=int(d.sum());dy,dx=(int(v.mean()) for v in np.nonzero(d)) if dn else (0,0)
        g=((cv.erode(h,np.ones((3,3),np.uint8))>0)&(t<.5)&(aa>110)).astype(np.uint8);n,l,st,ce=cv.connectedComponentsWithStats(g);b=1+int(np.argmax(st[1:,4])) if n>1 else 0
        R.append((i,int(st[b,4]),int(ce[b][0]),int(ce[b][1])+y0,dn,dx,dy+y0) if b else (i,0,0,0,dn,dx,dy+y0))
    return R
if __name__=='__main__':
    with Pool(int(sys.argv[1])) as P:
        for k in map(int,sys.argv[2:]):
            n=src(k).n;r=np.array(sum(P.map(part,[(k,range(j,min(n,j+60))) for j in range(0,n,60)]),[]));h=sorted(r[r[:,1]>=10].tolist(),key=lambda v:-v[1]);np.save(f'log/c5_{k:02d}.npy',r)
            o=sorted(r[r[:,4]>=4].tolist(),key=lambda v:-v[4]);print(f'{k} filled between straps: {len(o)} | '+' '.join(f'{v[0]}:{v[4]}@{v[5]},{v[6]}' for v in o[:12]));print(f'{k} left bare by the dye: {len(h)} | '+' '.join(f'{v[0]}:{v[1]}@{v[2]},{v[3]}' for v in h[:16]),flush=True)
