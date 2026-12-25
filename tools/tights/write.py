# final clips: python write.py workers clips...
import sys,render,hem;from run import *
from multiprocessing import Pool
OUT=os.environ.get('TIGHTS_OUT','D:/Aftar pets/azusa-avatar-assets/AzusaModest/assets')+'/%02d.az'
G={}
def opaque(a,t,big):
    """tights hide everything: small see-through spots well inside the leg become solid; the outline stays"""
    s=(a>=128).astype(np.uint8);s=cv.morphologyEx(s,cv.MORPH_CLOSE,np.ones((3,3),np.uint8));d=cv.distanceTransform(s,cv.DIST_L2,3)
    m=(d>(4. if big else 2.8))&(t>.85)&(a>=100)&(a<255)
    if not m.any(): return None
    o=a.copy();o[m]=255;return o
def slit(a,big):
    'clip 30: the narrow gap between the thighs is no spot. It is tall, and its soft edges stay soft'
    n,l,st,_=cv.connectedComponentsWithStats((a<200).astype(np.uint8),connectivity=8);g=st[:,3]>=(12 if big else 8);g[0]=False
    return cv.dilate(g[l].astype(np.uint8),np.ones((5,5),np.uint8))>0
SLIT={30}      # clips with a narrow gap between the thighs
GAP={32:[(96,239,(330,650,480,880),1)],17:[(229,239,(318,685,352,822))],14:[(177,178,(326,696,345,870)),(179,180,(326,690,345,870)),(181,186,(324,685,345,870)),(217,224,(303,671,330,860)),(225,225,(303,674,330,860)),(226,227,(303,676,330,860)),(228,239,(303,677,316,860))]}      # first and last frame, box: the white of the old background that was left in the gap between the thighs; beside bare skin it did not show
def between(c,o,n):
    'left as it was, or old background that was dyed by mistake (pale and nearly grey, skin never is), with cloth on both sides in the same row, and only in the columns where the gap stands tall: never the pale hem of the skirt'
    d=(np.abs(o.astype(np.int16)-c).sum(2)>60).astype(np.uint8);l=cv.cvtColor(c.astype(np.float32)/255,cv.COLOR_BGR2LAB);grey=(np.hypot(l[...,1],l[...,2])<13)&(l[...,0]>60);k=np.zeros((1,2*n+1),np.uint8);k[0,:n]=1;b=((cv.dilate(d,k)>0)&(cv.dilate(d,k[:,::-1].copy())>0)&((d==0)|grey)).astype(np.uint8)
    v=cv.morphologyEx(b,cv.MORPH_CLOSE,np.ones((5,1),np.uint8));v=cv.morphologyEx(v,cv.MORPH_OPEN,np.ones((9,1),np.uint8)).any(0);return (b>0)&(cv.dilate(v[None].astype(np.uint8),np.ones((1,3),np.uint8))>0)
def clear(c,o,a,box,bare=0):
    'that white goes: transparent, and its soft edges take the colour of the cloth beside them'
    f=c.shape[0]/1152;x,y,u,v=(int(q*f) for q in box);z=np.s_[y:v,x:u];l=cv.cvtColor(c[z].astype(np.float32)/255,cv.COLOR_BGR2LAB);w=np.clip((25-np.hypot(l[...,1],l[...,2]))/12,0,1)*np.clip((l[...,0]-62)/14,0,1)
    if bare: w=w*between(c[z],o[z],int(18*f))
    m=cv.dilate((w>.05).astype(np.uint8),np.ones((3,3),np.uint8));o=o.copy();a=a.copy();o[z]=cv.inpaint(o[z],m,3,cv.INPAINT_TELEA);a[z]=np.minimum(a[z],255*(1-w)).astype(np.uint8);return o,a
SLIVER={20:[(300,1112,325,1124),(347,1110,364,1121),(396,1110,410,1121),(433,1112,456,1124)]}      # skin one or two picture points high between the crossed straps: too thin for the leg map, so it is found by its colour in the finished frame
def slivers(o,boxes):
    f=o.shape[0]/1152;d=np.array(render.FAB[::-1],np.float32)*.86;o=o.copy()
    for b in boxes:
        x,y,u,v=(int(q*f) for q in b);p=o[y:v,x:u].astype(np.float32);l=cv.cvtColor(p/255,cv.COLOR_BGR2LAB);h=np.degrees(np.arctan2(l[...,2],l[...,1]));w=(np.maximum(np.clip((h+17)/8,0,1),np.clip((l[...,0]-59)/5,0,1))*np.clip((l[...,0]-50)/8,0,1)*(h<150))[...,None];o[y:v,x:u]=np.clip(p*(1-w)+d*w+.5,0,255)
    return o
STRAP={32:{99:(215,1022,250,1052),100:(224,1000,274,1052),101:(252,980,304,1022),102:(282,952,335,1002),103:(325,915,380,972),104:(355,882,406,941),105:(374,845,430,915),106:(387,825,446,893),107:(387,825,446,893),108:(385,832,443,900),109:(384,846,439,911),110:(376,888,431,941),111:(367,930,420,975),112:(357,984,412,1023)}}      # the ankle strap of the lifted foot, blurred with the skin around it: beside mauve its tan would pass for a bare band
def strap(o,c,box):
    'tan becomes the lilac of the strap, with the light and shade of the original'
    f=o.shape[0]/1152;x,y,u,v=(int(q*f) for q in box);z=np.s_[y:v,x:u];l=cv.cvtColor(o[z].astype(np.float32)/255,cv.COLOR_BGR2LAB);g=cv.cvtColor(c[z].astype(np.float32)/255,cv.COLOR_BGR2LAB)[...,0]
    h=np.degrees(np.arctan2(l[...,2],l[...,1]));w=np.clip((h+22)/16,0,1)*(h<150)*np.clip((np.hypot(l[...,1],l[...,2])-5)/5,0,1);w=cv.GaussianBlur(w.astype(np.float32),(3,3),0);t=np.stack([np.clip(g*.95,40,66),np.full_like(g,21),np.full_like(g,-20)],2)
    o=o.copy();o[z]=np.clip(cv.cvtColor((l*(1-w[...,None])+t*w[...,None]).astype(np.float32),cv.COLOR_LAB2BGR)*255+.5,0,255);return o
B=(200,540,620,810);BL=(200,540,420,810)
HEM={4:[(42,53,B),(63,71,B),(82,109,B),(119,125,B),(138,151,B)],5:[(49,69,B)],8:[(31,159,B)],12:[(4,12,B),(43,66,B),(98,121,B),(153,178,B),(207,236,B)],14:[(39,171,B)],15:[(0,239,B)],18:[(0,191,B)],19:[(43,68,B),(98,122,B),(153,172,B),(173,175,BL),(207,230,B),(231,235,BL)],25:[(57,73,B),(110,178,B),(233,239,B)],29:[(52,60,B),(90,148,B),(163,173,B),(211,239,B)],32:[(99,110,B),(118,124,B),(148,223,B)]}      # first and last frame, box: a sliver of shadowed skin between the hem of the skirt and the cloth, see hem.py
FLAT={12:(10,106,173),14:(59,60),19:(60,107,173,174,175,231)}      # there the cover stood up into the skirt like a tooth
def cover(c,o,a,box,pleat=False,flat=False,last=False):
    z,_,w,t=hem.hem(c,o,a,box,pleat=pleat,flat=flat);o=o.copy();o[z]=np.clip(o[z]*(1-w[...,None])+t*w[...,None]+.5,0,255).astype(np.uint8)
    if last: o=hem.mop(c,o,a,box,(w>.3).sum(0)>3)
    return o
def cell(x): return cv.imdecode(np.frombuffer(x,np.uint8),0)
def refs(M,loop=False):
    r=np.array([M[i][1] for i in range(len(M))]);ok=np.isfinite(r);r=np.interp(np.arange(len(r)),np.where(ok)[0],r[ok])
    w=24;k=np.exp(-.5*(np.arange(-2*w,2*w+1)/w)**2);k/=k.sum();return np.convolve(np.pad(r,2*w,'wrap' if loop else 'edge'),k,'valid').astype(np.float32)
def job(x):
    k,i,m,ref=x
    if G.get('k')!=k:G['k']=k;G['c']=src(k);G['a']=Clip(A%k)
    c,a=G['c'][i];jq,pq=G['a'].raw(i);y0,_,q,f=m;o,t=one(c,a,y0,cell(q),cell(f),ref,(k,i));h=c.shape[0];y=h-t.shape[0];na=opaque(a[y:],t*~slit(a[y:],h>1000) if k in SLIT else t,h>1000);filled=0
    if na is not None: filled=int((na!=a[y:]).sum());b=a.copy();b[y:]=na;pq=cv.imencode('.png',b,[cv.IMWRITE_PNG_COMPRESSION,7])[1].tobytes()
    if k in SLIVER: o=slivers(o,SLIVER[k])
    if i in STRAP.get(k,{}): o=strap(o,c,STRAP[k][i])
    for f,g,z in HEM.get(k,[]):
        if f<=i<=g: o=cover(c,o,a,z,{8:1,32:2}.get(k,0),i in FLAT.get(k,()),k==32 and (100<i<111 or 117<i<125))
    for f,g,z,*e in GAP.get(k,[]):
        if not f<=i<=g: continue
        o,b=clear(c,o,b if na is not None else a,z,*e);pq=cv.imencode('.png',b,[cv.IMWRITE_PNG_COMPRESSION,7])[1].tobytes()
    return cv.imencode('.jpg',o,[cv.IMWRITE_JPEG_QUALITY,92,cv.IMWRITE_JPEG_SAMPLING_FACTOR,cv.IMWRITE_JPEG_SAMPLING_FACTOR_444])[1].tobytes(),pq,filled
if __name__=='__main__':
    with Pool(int(sys.argv[1])) as p:
        for k in map(int,sys.argv[2:]):
            t=time.time();M=loadmask(k);n=src(k).n;assert sorted(M)==list(range(n)),(k,len(M),n);R=refs(M,k in LOOP);os.makedirs(os.path.dirname(OUT),exist_ok=True);tot=0;fr=0
            with open(OUT%k+'.tmp','wb') as o:
                o.write(struct.pack('<i',n))
                for j,b,f in p.imap(job,((k,i,M[i],R[i]) for i in range(n)),chunksize=6): o.write(struct.pack('<ii',len(j),len(b)));o.write(j);o.write(b);tot+=f;fr+=f>0
            os.replace(OUT%k+'.tmp',OUT%k);print(k,n,f'{time.time()-t:.0f}s  spots made solid: {tot/n:.0f} px a frame in {fr} frames, light {R.min():.3f}..{R.max():.3f}',flush=True)
