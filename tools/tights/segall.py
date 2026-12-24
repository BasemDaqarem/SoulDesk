import sys;from seg import *
s=sess();inp=s.get_inputs()[0].name;ks=[int(v) for v in sys.argv[1:]]
def load(cl,i):
    c,a=cl[i];im=over(c,a,(200,200,200));vs=views(a);return vs,np.stack([prep(cut(im,v),512) for v in vs])
for k in ks:
    if os.path.exists(f'par/{k:02d}.npz'):continue
    t=time.time();cl=src(k);import threading;L=threading.local()
    def job(i):
        if getattr(L,'k',0)!=k:L.c=src(k);L.k=k
        return load(L.c,i)
    B=[];P=[]
    with ThreadPoolExecutor(5) as ex:
        n=cl.n
        for j in range(0,n,40):
            for vs,x in ex.map(job,range(j,min(n,j+40))):
                pr=[]
                for one in x:
                    q=soft(s.run(None,{inp:one[None]})[0][0]);pr.append(np.stack([q[GROUP[g]].sum(0) for g in ('leg','shoe','arm','cloth')]))
                P.append((np.stack(pr)*255+.5).astype(np.uint8));B.append(vs)
    np.savez_compressed(f'par/{k:02d}.npz',p=np.stack(P),b=np.array(B));print(k,n,round(time.time()-t),flush=True)
