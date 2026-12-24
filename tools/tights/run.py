# masks for whole clips in chunks. python run.py clip first last
import sys,struct,glob;from render import *
OV=10
LOOP={33}      # the last frame leads into the first
def masks(k,lo,hi):
    J=Job(k);ids=list(range(max(0,lo-OV),min(J.n,hi+OV))) if k not in LOOP else [i%J.n for i in range(lo-OV,hi+OV)];y0,r,inf=work(k,ids,None);j=ids.index(lo);m=hi-lo;f=f'msk/{k:02d}_{lo:04d}.bin'
    with open(f+'.tmp','wb') as o:
        o.write(struct.pack('<iii',lo,hi,y0))
        for t in range(j,j+m):
            c,a=J.cl[ids[t]];ref=refof(c,a,y0,r[t]);x=cv.imencode('.png',r[t],[cv.IMWRITE_PNG_COMPRESSION,2])[1].tobytes();y=cv.imencode('.png',inf[t],[cv.IMWRITE_PNG_COMPRESSION,2])[1].tobytes()
            o.write(struct.pack('<fii',ref,len(x),len(y)));o.write(x);o.write(y)
    os.replace(f+'.tmp',f)
def loadmask(k):
    out={}
    for f in sorted(glob.glob(f'msk/{k:02d}_*.bin'),key=os.path.getmtime):
        d=open(f,'rb').read();lo,hi,y0=struct.unpack_from('<iii',d);p=12
        for i in range(lo,hi):
            ref,a,b=struct.unpack_from('<fii',d,p);p+=12;out[i]=(y0,ref,d[p:p+a],d[p+a:p+a+b]);p+=a+b
    return out
if __name__=='__main__':
    k,lo,hi=map(int,sys.argv[1:4]);t=time.time();masks(k,lo,hi);print(k,lo,hi,round(time.time()-t),flush=True)
