# third view: a close one around the hem and the hands, plain and mirrored
import sys,threading;from seg import *
s=sess();inp=s.get_inputs()[0].name
for k in [int(v) for v in sys.argv[1:]]:
    if k in (10,11) or os.path.exists(f'par3/{k:02d}.npz'):continue
    while not os.path.exists(f'par/{k:02d}.npz'):time.sleep(5)
    time.sleep(1);z=np.load(f'par/{k:02d}.npz');p=z['p'];b=z['b'];n=len(p);t=time.time()
    V=[]
    for i in range(n):
        m=p[i,1,0]>128;f=(b[i,1,2]-b[i,1,0])/128;H=(b[i,0,3]-b[i,0,1])/1.08;yy=np.where(m.sum(1)>3)[0]
        if yy.size==0:V.append(V[-1][:] if V else [0,0,1,1]);continue
        yy=yy[0];xx=np.where(m[yy:yy+30].any(0))[0];V.append([b[i,1,0]+(xx[0]+xx[-1])/2*f,b[i,1,1]+yy*f,H,0])
    V=np.array(V,np.float64)
    ker=np.exp(-.5*(np.arange(-8,9)/3.)**2);ker/=ker.sum();V=np.stack([np.convolve(np.pad(V[:,j],8,'edge'),ker,'valid') for j in range(3)],1)
    L=threading.local()
    def job(i):
        if getattr(L,'k',0)!=k:L.c=src(k);L.k=k
        c,a=L.c[i];h=c.shape[0]
        cx,cy,H=V[i];r=(.30 if k==9 else .24)*H
        # frame sizes differ inside two clips: never smooth over a change of size
        if len(set(SZ[max(0,i-8):i+9]))>1:
            m=p[i,1,0]>128;f=(b[i,1,2]-b[i,1,0])/128;H=(b[i,0,3]-b[i,0,1])/1.08;yy=np.where(m.sum(1)>3)[0][0];xx=np.where(m[yy:yy+30].any(0))[0];cx,cy=b[i,1,0]+(xx[0]+xx[-1])/2*f,b[i,1,1]+yy*f;r=.24*H
        v=tuple(int(round(x)) for x in (cx-r,cy-r*.9,cx-r+2*r,cy-r*.9+2*r));x=prep(cut(over(c,a,(200,200,200)),v),512);return v,x
    c0=src(k);SZ=[]
    import io
    for i in range(n):
        import struct as S_
        png=c0.raw(i)[1];SZ.append(S_.unpack('>I',png[20:24])[0])
    P=[];B=[]
    with ThreadPoolExecutor(5) as ex:
        for j in range(0,n,40):
            for v,x in ex.map(job,range(j,min(n,j+40))):
                q=soft(s.run(None,{inp:x[None]})[0][0]);r=soft(s.run(None,{inp:np.ascontiguousarray(x[None,...,::-1])})[0][0])[...,::-1]
                o=np.stack([(q[GROUP[g]].sum(0)+r[GROUP[g]].sum(0))*.5 for g in ('leg','shoe','arm','cloth')]);P.append((o*255+.5).astype(np.uint8));B.append(v)
    np.savez_compressed(f'par3/{k:02d}.npz',p=np.stack(P),b=np.array(B));print(k,n,round(time.time()-t),flush=True)
