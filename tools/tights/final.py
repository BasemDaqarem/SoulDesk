# both colours in one go: python final.py workers petrolfolder clips...   mauve goes to the clips in use, petrol (for the checks) to the folder
import write,render;from write import *
C=dict(mauve=((112,76,112),1.25),petrol=((37,70,88),1.35))
def both(x):
    r=[]
    for n in ('mauve','petrol'): render.FAB,render.GAMMA=C[n];r.append(job(x))
    return r
if __name__=='__main__':
    D=(os.environ.get('MAUVE_OUT') or os.path.dirname(OUT),sys.argv[2])
    for d in D: os.makedirs(d,exist_ok=True)
    with Pool(int(sys.argv[1])) as p:
        for k in map(int,sys.argv[3:]):
            t=time.time();M=loadmask(k);n=src(k).n;assert sorted(M)==list(range(n)),(k,len(M),n);R=refs(M,k in LOOP);N=[f'{d}/{k:02d}.az' for d in D];fs=[];h=[open(q+'.tmp','wb') for q in N]
            for o in h: o.write(struct.pack('<i',n))
            for r in p.imap(both,((k,i,M[i],R[i]) for i in range(n)),chunksize=6):
                fs.append(r[0][2])
                for o,(j,b,f) in zip(h,r): o.write(struct.pack('<ii',len(j),len(b)));o.write(j);o.write(b)
            for o in h: o.close()
            for q in N:
                while 1:
                    try: os.replace(q+'.tmp',q);break
                    except PermissionError: time.sleep(5)      # somebody is reading it
            print(k,n,f'{time.time()-t:.0f}s  spots made solid: {sum(fs)} px in {sum(v>0 for v in fs)} frames',flush=True)
