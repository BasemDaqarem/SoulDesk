import struct,cv2 as cv,numpy as np
import os
A=os.environ['TIGHTS_CLIPS']+'/%02d.az';Q=os.environ.get('TIGHTS_FINE',os.environ['TIGHTS_CLIPS'])+'/%02d.az';NEW=os.environ.get('TIGHTS_OUT','out')+'/%02d.az'
FROMA=(1,2,23,27)
class Clip:
    def __init__(s,p):
        s.p=p;f=s.f=open(p,'rb');s.n,=struct.unpack('<i',f.read(4));s.o=[]
        q=4
        for _ in range(s.n):
            f.seek(q);a,b=struct.unpack('<ii',f.read(8));s.o.append((q+8,a,b));q+=8+a+b
    def raw(s,i):
        q,a,b=s.o[i];s.f.seek(q);return s.f.read(a),s.f.read(b)
    def __getitem__(s,i):
        j,p=s.raw(i);return cv.imdecode(np.frombuffer(j,np.uint8),1),cv.imdecode(np.frombuffer(p,np.uint8),0)
def src(k): return Clip((A if k in FROMA else Q)%k)
def over(c,a,bg=(140,140,140)):
    m=a[...,None].astype(np.float32)/255;return (c*m+np.array(bg,np.float32)*(1-m)).clip(0,255).astype(np.uint8)
class Mixed:
    """assets clip, but the finer q97 colour wherever that frame has the very same alpha picture"""
    def __init__(s,k):
        s.a=Clip(A%k);s.q=Clip(Q%k);s.n=s.a.n
    def raw(s,i):
        x=s.a.raw(i);y=s.q.raw(i);return y if x[1]==y[1] else x
    __getitem__=Clip.__getitem__
import os
def src(k): return Mixed(k) if k in FROMA else Clip(Q%k) if os.path.exists(Q%k) else Clip(A%k)      # the newer clips are only in the assets
