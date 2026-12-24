# writes some frames of finished clips again, all others stay byte for byte: part.py petrolfolder clip first last
import final;from final import *
if __name__=='__main__':
    P,k,lo,hi=sys.argv[1],*map(int,sys.argv[2:5]);M=loadmask(k);R=refs(M,k in LOOP);D=(os.path.dirname(OUT),P);res={}
    with Pool(int(os.environ.get('W','2'))) as p:
        for i,r in zip(range(lo,hi+1),p.imap(both,((k,i,M[i],R[i]) for i in range(lo,hi+1)),chunksize=4)): res[i]=r
    for j,d in enumerate(D):
        f=f'{d}/{k:02d}.az';b=open(f,'rb').read();n=struct.unpack_from('<i',b)[0];q=4
        with open(f+'.tmp','wb') as o:
            o.write(b[:4])
            for i in range(n):
                x,y=struct.unpack_from('<ii',b,q);e=q+8+x+y
                if i in res: u,v,_=res[i][j];o.write(struct.pack('<ii',len(u),len(v))+u+v)
                else: o.write(b[q:e])
                q=e
            assert q==len(b)
        while 1:
            try: os.replace(f+'.tmp',f);break
            except PermissionError: time.sleep(5)      # somebody is reading it
    print(k,lo,hi,'frames written again',flush=True)
