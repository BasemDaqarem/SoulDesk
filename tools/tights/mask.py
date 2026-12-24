# stage 2: masks. priors (parsing model) + colour classes learned per clip and moment + flow smoothing
import sys,os,time;from azio import *;import hands,touch,foot4
cv.setNumThreads(2)
CFG={8:dict(th=-4,sth=-4),28:dict(own=1),10:dict(zone=(225,925,390,1048)),11:dict(zone=(225,925,390,1048)),15:dict(far=lambda i:not any(f<=i<=g for f,g in ((16,28),(44,57),(71,83),(95,107),(121,134),(146,159),(171,184))),sole=2,dhue=-10,sth=-9,toe=1),23:dict(sole=1,lam=.45,wrist=(293,425,[(244,638),(250,638),(262,640),(274,634),(276,633),(277,645),(280,654),(283,652),(286,648),(292,653),(296,648),(300,640),(304,636)]),smooth=3),14:dict(white=1),12:dict(line=0,heel=0),19:dict(line=0,heel=0,join=9),31:dict(own=1),32:dict(gap=1),17:dict(gap=1),25:dict(own=1),2:dict(seat=[(150,742),(330,741),(380,738),(408,735)]),9:dict(dhue=6,seat=[(150,727),(300,726),(390,723)])}  # per clip settings
for k_ in (3,4,16,22,24,27,28,30,32,33,34,35): CFG.setdefault(k_,{})['strap']=1       # sandals seen from the front: the ankle strap is a line from edge to edge
for k_ in (1,5,7,24,27,29): CFG.setdefault(k_,{})['slit']=1     # lilac sandals: skin in the slit between the crossed straps
CFG[4]['light']=1
BL,BA,BB=12,28,28
def labf(c): return cv.cvtColor(c.astype(np.float32)/255,cv.COLOR_BGR2LAB)
def binof(lab):
    L=np.clip(lab[...,0]/100*BL,0,BL-1).astype(np.int32);A=np.clip((lab[...,1]+30)/90*BA,0,BA-1).astype(np.int32);B=np.clip((lab[...,2]+45)/95*BB,0,BB-1).astype(np.int32)
    return (L*BA+A)*BB+B
NB=BL*BA*BB
def box(im,r): return cv.boxFilter(im,-1,(2*r+1,2*r+1),borderType=cv.BORDER_REPLICATE)
def guided(I,p,r,eps):
    """colour guided filter, I in 0..1 float, p float"""
    mI=box(I,r);mp=box(p,r);cov=box(I*p[...,None],r)-mI*mp[...,None]
    II=np.empty(I.shape[:2]+(3,3),np.float32)
    for i in range(3):
        for j in range(i,3): II[...,i,j]=II[...,j,i]=box(I[...,i]*I[...,j],r)-mI[...,i]*mI[...,j]
    II+=np.eye(3,dtype=np.float32)*eps
    A=np.linalg.solve(II,cov[...,None])[...,0];b=mp-(A*mI).sum(-1)
    return (box(A,r)*I).sum(-1)+box(b,r)
class Job:
    def __init__(s,k):
        s.k=k;s.sz={};s.cl=src(k);s.n=s.cl.n;z=np.load(f'par/{k:02d}.npz');s.p=z['p'];s.b=z['b'];s.p3=None
        if os.path.exists(f'par3/{k:02d}.npz'):
            z=np.load(f'par3/{k:02d}.npz');s.p3=z['p'];s.b3=z['b']
        s.cfg=CFG.get(k,{})
        s.h,s.w=1152,768
    def prior(s,i,half=1):
        """leg, shoe, arm, cloth in full size, 0..1, both views mixed"""
        W_,H_=s.w//half,s.h//half;out=np.zeros((H_,W_,4),np.float32);wt=np.zeros((H_,W_,1),np.float32)
        for v in (0,1,2):
            if v==2 and s.p3 is None: break
            x0,y0,x1,y1=(s.b3[i] if v==2 else s.b[i,v])*(1152/half/s.nat(i));sz=x1-x0;q=(s.p3[i] if v==2 else s.p[i,v]).transpose(1,2,0).astype(np.float32)/255
            # map output pixel -> cell
            f=128/sz;M=np.float32([[1/f,0,x0+.5/f-.5],[0,1/f,y0+.5/f-.5]])
            up=cv.warpAffine(q,M,(W_,H_),flags=cv.INTER_LINEAR);one=np.full((128,128),1,np.float32)
            if v:
                one[:10]*=np.linspace(0,1,10)[:,None]
            if v==2:
                r=np.linspace(0,1,14);one[-14:]*=r[::-1,None];one[:,:14]*=r;one[:,-14:]*=r[::-1]
            wv=cv.warpAffine(one,M,(W_,H_),flags=cv.INTER_LINEAR)[...,None]*(.35,1.,2.)[v];out+=up*wv;wt+=wv
        return out/np.maximum(wt,1e-3)
    def nat(s,i):
        if i not in s.sz: s.sz[i]=s.cl[i][1].shape[0]
        return s.sz[i]
    def frame(s,i):
        c,a=s.cl[i];s.sz[i]=a.shape[0];im=over(c,a,(128,128,128))
        if a.shape[0]!=s.h: im,a=(cv.resize(v,(s.w,s.h),interpolation=cv.INTER_CUBIC) for v in (im,a))
        return im,a,None
    def rows(s,ids):
        lo=s.h
        for i in ids[::4]:
            p=s.prior(i,4);m=(p[...,0]>.3).any(1);y=np.where(m)[0]*4
            if y.size: lo=min(lo,y[0])
        return max(0,lo-60)//2*2
def flow_(g0,g1):
    d=cv.DISOpticalFlow_create(cv.DISOPTICAL_FLOW_PRESET_FAST);return d.calc(g0,g1,None)
def handline(Q,im):
    """where a hand lies on the leg the model is a few pixels off: the line is moved to the edge in the picture"""
    H=(Q[KH]>.5).astype(np.uint8);K=(Q[KL]>.5).astype(np.uint8);e=np.ones((19,19),np.uint8);band=(cv.dilate(H,e)&cv.dilate(K,e))>0
    if band.sum()<30: return
    ys,xs=np.where(band);sl=(slice(max(0,ys.min()-14),ys.max()+15),slice(max(0,xs.min()-14),xs.max()+15))
    h,k,b=H[sl],K[sl],band[sl];o=((h==0)&(k==0)).astype(np.uint8);m=np.zeros(h.shape,np.int32)
    m[cv.erode(k,np.ones((17,17),np.uint8))>0]=1;m[cv.erode(h,np.ones((7,7),np.uint8))>0]=2;m[(cv.erode(o,np.ones((3,3),np.uint8))>0)]=3;m[~b&(m==0)&(k>0)]=1;m[~b&(m==0)&(h>0)]=2
    f=2;I=cv.resize(cv.bilateralFilter(im[sl],5,18,2),None,fx=f,fy=f,interpolation=cv.INTER_CUBIC);M=cv.resize(m,None,fx=f,fy=f,interpolation=cv.INTER_NEAREST).astype(np.int32);cv.watershed(I,M)
    L=cv.dilate(M.astype(np.float32),np.ones((3,3),np.uint8));M=np.where(M<0,L,M);a=cv.resize((M==1).astype(np.float32),(h.shape[1],h.shape[0]),interpolation=cv.INTER_AREA);c=cv.resize((M==2).astype(np.float32),(h.shape[1],h.shape[0]),interpolation=cv.INTER_AREA)
    t=b&(a+c>.5);s=Q[KL][sl]+Q[KH][sl];n=np.maximum(a+c,1e-3);x,y=Q[KL][sl],Q[KH][sl];x[t]=(s*a/n)[t];y[t]=(s*c/n)[t]
def strap(near,hu,ch,L,a,loc,sk):
    """the ankle strap as a thin line, darker and ruddier than the skin above and below it, followed from edge to edge with its buckle"""
    out=np.zeros(L.shape,bool);ys,xs=np.where(near)
    if ys.size<50: return out
    s=(slice(max(0,ys.min()-20),ys.max()+21),slice(max(0,xs.min()-4),xs.max()+5));A=a[s];solid=A>200;big=np.float32(L[s]);bh=np.where(solid,hu[s],200).astype(np.float32).clip(-60,200)
    K=np.ones((23,1),np.uint8);low=np.where(solid,big,0.).astype(np.float32);dark=cv.morphologyEx(low,cv.MORPH_CLOSE,K)-big;h_=np.where(solid,bh,-60).astype(np.float32);rud=cv.morphologyEx(h_,cv.MORPH_CLOSE,K)-bh
    m=near[s]&solid&(ch[s]>10)&(rud>6)&(dark>4)&(rud*.5+dark>11);m=cv.morphologyEx(m.astype(np.uint8),cv.MORPH_CLOSE,np.ones((3,13),np.uint8));m=cv.morphologyEx(m,cv.MORPH_OPEN,np.ones((3,7),np.uint8))
    n,l,st,_=cv.connectedComponentsWithStats(m,connectivity=8);o=np.zeros(m.shape,bool);H,W=m.shape
    for j in range(1,n):
        x,y,w,h,_a=st[j]
        if w<18 or h>w*.8: continue
        c=(l==j)[:,x:x+w];cnt=c.sum(0);X=np.arange(x,x+w)[cnt>0];yc=((c*np.arange(H)[:,None]).sum(0)/np.maximum(cnt,1))[cnt>0];th=np.percentile(cnt[cnt>0],70)
        if th>17: continue
        low_=np.where((A[:,x:x+w]>60).any(1))[0]
        if not low_.size or low_[-1]-(y+h)<45: continue          # this low it is the sole, not the ankle
        f=np.polyfit(X,yc,2 if w>30 else 1);o|=l==j
        for step,x_ in ((-1,x),(1,x+w-1)):                    # on to the edge of the leg, and round the buckle that stands out there
            for q in range(1,34):
                u=x_+step*q
                if not 0<=u<W: break
                v=np.polyval(f,x_)+np.polyval(np.polyder(f),x_)*(u-x_);v=int(round(v))
                if not 3<=v<H-3: break
                col=A[:,u]>40
                if not col[v-3:v+4].any(): break
                r=v if col[v] else v-3+int(np.argmax(col[v-3:v+4]));t0=r
                while t0>0 and col[t0-1] and r-t0<24: t0-=1
                t1=r
                while t1<H-1 and col[t1+1] and t1-r<24: t1+=1
                if t1-t0<28: o[t0:t1+1,u]=True                # beside the leg: only the buckle is here
                else:
                    e=int(th/2+1.5);z=slice(max(0,v-e),v+e+1);o[z,u]|=(rud[z,u]>3)|(dark[z,u]>5)
    out[s]=cv.morphologyEx(o.astype(np.uint8),cv.MORPH_CLOSE,np.ones((3,3),np.uint8))>0;return out&(a>40)
def sandal(Q,p,hu,ch,L,a,th,line=0,dark=1,join=17):
    """the thin strap round the ankle (much ruddier than the skin beside it), its buckle, and dark heels stay as they are"""
    if p[...,1].max()<.2: return
    near=(p[...,1]>.05)&(a>60)&(cv.dilate((p[...,1]>.55).astype(np.uint8),np.ones((31,25),np.uint8))==0);sk=((p[...,0]>.6)&(a>250)&(hu>25)&(hu<100)).astype(np.float32)
    loc=cv.GaussianBlur(hu.clip(0,100).astype(np.float32)*sk,(0,0),14)/np.maximum(cv.GaussianBlur(sk,(0,0),14),1e-3);lim=np.clip(loc-17,th,36)
    m=(near&(hu<lim)&(hu>-90)&(ch>13)).astype(np.uint8)
    m=cv.morphologyEx(m,cv.MORPH_OPEN,np.ones((3,5),np.uint8));m=cv.morphologyEx(m,cv.MORPH_CLOSE,np.ones((5,join),np.uint8))&near
    n,l,st,_=cv.connectedComponentsWithStats(m,connectivity=8);keep=(st[:,2]>=9)&(st[:,4]>=30);keep[0]=False;m=keep[l]
    if line:
        body=cv.dilate(cv.morphologyEx((p[...,1]>.55).astype(np.uint8),cv.MORPH_OPEN,np.ones((19,19),np.uint8)),np.ones((31,25),np.uint8))>0;body=np.maximum.accumulate(body,0);m=m|strap((p[...,1]>.05)&(a>60)&~body,hu,ch,L,a,loc,sk)
    heel=((p[...,1]>.4)&(p[...,0]<.13)&(L<48)&(hu>40))|((p[...,1]>.25)&(p[...,0]<.09)&(L<52)&(hu>20));m=cv.GaussianBlur((m|(heel&(dark>0))).astype(np.float32),(0,0),.6);d=Q[KL]*m;Q[KL]-=d;Q[KS]+=d
GRID={}
def warp(x,f):
    h,w=f.shape[:2]
    if (h,w) not in GRID: GRID[h,w]=np.meshgrid(np.arange(w,dtype=np.float32),np.arange(h,dtype=np.float32))
    X,Y=GRID[h,w]
    return cv.remap(x,X+f[...,0],Y+f[...,1],cv.INTER_LINEAR,borderMode=cv.BORDER_REPLICATE)
def recur(P,G,FW,BW,al):
    """two sided recursive average along the motion. FW[i]: flow i->i-1, BW[i]: flow i->i+1"""
    n=len(P);out=[None]*n
    def run(order,fl,step):
        acc=None;res=[None]*n
        for i in order:
            p=P[i].astype(np.float32)
            if acc is None: acc=p
            else:
                j=i-step;w=np.exp(-((warp(G[j],fl[i]).astype(np.float32)-G[i])/14.)**2)*al
                w=cv.GaussianBlur(w,(0,0),1.2)
                if p.ndim==3:w=w[...,None]
                acc=(p+w*warp(acc,fl[i]))/(1+w)
            res[i]=acc
        return res
    a=run(range(n),FW,1);b=run(range(n-1,-1,-1),BW,-1)
    return [((a[i]+b[i])*.5) for i in range(n)]
def hues(lab): return np.degrees(np.arctan2(lab[...,2],lab[...,1])),np.hypot(lab[...,1],lab[...,2])
EARS=[[(256,1020),(264,1004),(274,992),(286,987),(296,988),(300,996),(298,1008),(291,1020),(282,1030),(266,1030)],[(304,993),(312,986),(322,987),(331,998),(338,1012),(340,1028),(322,1030),(310,1016),(304,1004)],[(222,985),(232,978),(242,982),(249,995),(250,1012),(248,1026),(226,1028),(220,1010)],[(350,1025),(352,1010),(360,994),(372,985),(382,988),(386,1000),(380,1016),(366,1032)]]   # ears of the slippers
PROPS=(2,9,10,11,15,23,25,28,31)
KL,KS,KH,KC,KO=range(5)     # leg skin, strap, hand, cloth, other
def work(k,ids,out_ids,dbg=None):
    J=Job(k);cfg=J.cfg;y0=J.rows(ids);n=len(ids)
    V=[];lo,hi=J.w,0
    for i in ids:
        im,a,_=J.frame(i);V.append((im[y0:],a[y0:]));xs=np.where((a[y0:]>0).any(0))[0]
        if xs.size: lo=min(lo,xs[0]);hi=max(hi,xs[-1])
    x0=max(0,lo-12)//2*2;x1=min(J.w,hi+14);x1-=(x1-x0)%2;V=[(im[:,x0:x1].copy(),a[:,x0:x1].copy()) for im,a in V];Wd=x1-x0;h2,w2=(J.h-y0)//2,Wd//2
    hue_t=cfg.get('hue',11.);G=[];P=[];H=np.zeros((n,5,NB),np.float32);LAB=[];
    for t,i in enumerate(ids):
        im,a=V[t];p=J.prior(i,2)[y0//2:y0//2+h2,x0//2:x0//2+w2]
        G.append(cv.resize(cv.cvtColor(im,cv.COLOR_BGR2GRAY),(w2,h2),interpolation=cv.INTER_AREA).astype(np.uint8))
        P.append((p*255).astype(np.uint8))
    FW=[None]+[flow_(G[t],G[t-1]) for t in range(1,n)];BW=[flow_(G[t],G[t+1]) for t in range(n-1)]+[None]
    P=[q.clip(0,255).astype(np.uint8) for q in recur(P,G,FW,BW,cfg.get('al',3.))]
    HT=hands.track(k,ids,FW,BW,warp,y0,x0,h2,w2)
    for t in range(n):
        for d,top_ in HT[t]:                    # a drawn hand: inside it is hand, close around it is none
            p=P[t].astype(np.float32);ins=np.clip(d*.8+.5,0,1);r=np.clip((d+12)/4,0,1)*np.clip((np.arange(h2,dtype=np.float32)[:,None]*2-top_-6)/6,0,1);mv=p[...,2]*r*(1-ins);p[...,2]-=mv;p[...,0]+=mv
            ins=ins*np.clip((np.arange(h2,dtype=np.float32)[:,None]*2-top_)/4,0,1);p*=(1-ins)[...,None];p[...,2]+=255*ins;P[t]=p.clip(0,255).astype(np.uint8)
    # legs do not float: what the model calls leg well above the legs of this moment is a raised hand
    tops=[];CC=[]
    for t in range(n):
        c=cv.connectedComponentsWithStats((P[t][...,0]>90).astype(np.uint8),connectivity=8);CC.append(c);st=c[2]
        tops.append(np.nan if len(st)<2 else st[1+int(np.argmax(st[1:,4]))][1])
    for t in range(n):
        w=[v for v in tops[max(0,t-30):t+31] if v==v]
        if not w: continue
        y=int(np.median(w));_,l,st,_c=CC[t];real=np.zeros(l.shape,np.uint8)
        for j in range(1,len(st)):
            if st[j,1]+st[j,3]>=y+4: real[l==j]=1
        z=cv.dilate(real,np.ones((21,21),np.uint8))==0;z[y:]=False;p=P[t]
        p[...,2]=np.where(z,np.clip(p[...,2].astype(np.int32)+p[...,0],0,255),p[...,2]);p[...,0]=np.where(z,0,p[...,0])
    def full(t): return cv.resize(P[t],(Wd,J.h-y0),interpolation=cv.INTER_LINEAR).astype(np.float32)/255
    # where the straps end and the foot begins on the hue circle: learned moment by moment
    hb=np.arange(-90,31,3);HH=np.zeros((n,len(hb)-1),np.float32)
    for t in range(n):
        im,a=V[t];p=full(t)[::2,::2];lab=labf(im[::2,::2]);hu,ch=hues(lab);m=(p[...,1]>.6)&(a[::2,::2]>250)&(ch>10)&(lab[...,0]>38)
        HH[t]=np.histogram(hu[m],hb)[0]
    kw=np.exp(-.5*(np.arange(-30,31)/10.)**2).astype(np.float32);HH=cv.sepFilter2D(HH,-1,np.ones(1,np.float32),kw,borderType=cv.BORDER_REPLICATE)+1e-3
    top=cfg.get('top',24);HH[:,hb[:-1]>=top]=0;cum=np.cumsum(HH,1)/HH.sum(1,keepdims=True);TH=np.array([np.interp(.8,cum[t],hb[1:]) for t in range(n)])+12;slit=np.clip(1-TH,0,20)*cfg.get('slit',0);TH=np.clip(TH,1,cfg.get('max',27.)).astype(np.float32)   # slit: how far the straps are from the limit; lit skin in a narrow gap may take that much of their colour
    TH=TH+cfg.get('dhue',0)
    if 'th' in cfg: TH[:]=np.minimum(TH,cfg['th'])
    if dbg is not None: print('hue limit',TH.min().round(1),TH.max().round(1),'slit',slit.min().round(1),slit.max().round(1))
    st=2 if n<=300 else 3
    for t in range(0,n,1):
        im,a=V[t];p=full(t);lab=labf(im)[::2,::2];a_=a[::2,::2];p=p[::2,::2];hu,ch=hues(lab);b=binof(lab)
        deep=cv.erode((a_>250).astype(np.uint8),np.ones((3,3),np.uint8))>0
        rest=1-p.sum(-1);e=np.ones((5,5),np.uint8);hue_t=TH[t]
        def pure(q,th): return deep&(cv.erode((q>th).astype(np.uint8),e)>0)
        foot=deep&(p[...,1]>.5)
        sk=pure(p[...,0],.85)&(hu>25)&(hu<100);sel={KL:sk|(foot&(hu>hue_t+5)&(hu<80)&(ch>14)),KS:foot&(hu<hue_t-3)&(ch>8)|(foot&(lab[...,0]<14)),KH:pure(p[...,2],.7)&(hu>20),KC:pure(p[...,3],.85),KO:pure(rest,.8)}
        for q,m in sel.items():
            H[t,q]=np.bincount(b[m],minlength=NB)
    # smooth in colour space and in time
    ker=np.exp(-.5*(np.arange(-40,41)/cfg.get('win',12.))**2).astype(np.float32);ker/=ker.sum()
    glob=H.sum(0);S=np.empty_like(H)
    for q in range(5):
        S[:,q]=cv.sepFilter2D(H[:,q],-1,np.ones(1,np.float32),ker,borderType=cv.BORDER_REPLICATE)
    S+=glob*.04/n*10
    def smooth(v):
        v=v.reshape(BL,BA,BB)
        for ax in range(3):
            v=np.moveaxis(v,ax,0);w=v.copy();w[1:]+=.5*v[:-1];w[:-1]+=.5*v[1:];v=np.moveaxis(w,0,ax)
        return v.ravel()
    res=[];res2=[];WM=[]
    for t in range(n):
        im,a=V[t];p=full(t);lab=labf(im);hu,ch=hues(lab);b=binof(lab)
        D=np.stack([smooth(S[t,q]) for q in range(5)]);D[KH]=D[KH]+D[KL]*max(1e-3,D[KH].sum()/max(1,D[KL].sum()))*.5 ;tot=D.sum(1,keepdims=True)
        L=np.log(D/np.maximum(tot,1)+1.5e-5)
        L[:,:]=np.where(tot>200,L,np.log(3e-4))
        rest=np.clip(1-p.sum(-1),0,1);eps=.012
        if k not in PROPS: rest=rest*.03                # nothing but her is in the picture
        if 'own' in cfg: rest=np.where(p[...,0]>.3,rest*.03,rest)   # a prop is in this clip, but never where the model is this sure of the leg
        if 'seat' in cfg:                          # between the skirt and the seat there is only leg, however dark
            sx,sy=np.array(cfg['seat'],np.float32).T;X=np.arange(int(sx[0]),int(sx[-1])+1);yl=np.interp(X,sx,sy)-y0;Y=np.arange(rest.shape[0])[:,None]
            z=np.zeros((rest.shape[0],J.w),np.float32);z[:,X]=np.clip(yl-Y,0,1)*(Y>yl-75);z=z[:,x0:x1];p[...,0]+=rest*z;rest=rest*(1-z)
        lam=cfg.get('lam',.8)
        p[...,2]*=np.clip(1-3*p[...,1],0,1)      # no hand in a sandal
        core=(p[...,2]>.8).astype(np.uint8);near=cv.GaussianBlur(cv.dilate(core,np.ones((17,17),np.uint8)).astype(np.float32),(0,0),2)   # a hand has a sure middle: faint traces far from it are leg
        lost=p[...,2]*(1-near)*(p[...,0]>.12);p[...,2]-=lost;p[...,0]+=lost
        pr=[p[...,0]+.45*p[...,1],p[...,1]*.55+.10*p[...,0],p[...,2]-.009,p[...,3],rest]
        lam=lam*np.clip((lab[...,0]-8)/34,.25,1)  # what is dark says little by its colour
        U=np.stack([np.log(pr[q]+eps)+lam*L[q][b] for q in range(5)])
        # the leg and the hand have one colour: only the model tells them apart
        U[KH]=np.log(pr[KH]+eps)+lam*np.maximum(L[KL],L[KH])[b]+cfg.get('hand',0.);U[KL]=np.log(pr[KL]+eps)+lam*np.maximum(L[KL],L[KH]*0+L[KL])[b]
        Q=np.exp(U-U.max(0));Q/=Q.sum(0)
        if not HT[t]: handline(Q,im)
        # in the sandal the hue decides: straps are lilac or pink, everything ruddier than that is foot
        z=np.clip((p[...,1]-.12)/.2,0,1)*np.clip((ch-6)/5,0,1);m=np.clip(Q[KL]+Q[KS]+np.clip(p[...,1]*2-.5,0,1),0,1);sole=(p[...,1]>.3)&(p[...,0]<.42);th_=TH[t]-slit[t]*np.clip((lab[...,0]-64)/6,0,1);v=1/(1+np.exp(-np.clip(hu-np.where(sole,max(TH[t],cfg.get('sth',16.)),TH[t])*(lab[...,0]<=64)-th_*(lab[...,0]>64),-60,60)/2.))
        v=np.where((hu>95)|(hu<-90),.5,v);Q[KL]=Q[KL]*(1-z)+m*v*z;Q[KS]=Q[KS]*(1-z)+m*(1-v)*z;sandal(Q,p,hu,ch,lab[...,0],a,TH[t],cfg.get('strap'),cfg.get('heel',1),cfg.get('join',17))
        if cfg.get('sole'):                       # tan soles and heels of a lifted foot
            m=(((hu>55)&(hu<100)&(ch>18)&(lab[...,0]<65)&(p[...,1]>.2)&(p[...,0]<.75))|((hu>20)&(hu<100)&(ch>12)&(ch<26)&(lab[...,0]<56)&(p[...,1]>.15)&(p[...,0]<.3))).astype(np.uint8);m=cv.morphologyEx(cv.morphologyEx(m,cv.MORPH_OPEN,np.ones((3,3),np.uint8)),cv.MORPH_CLOSE,np.ones((7,7),np.uint8));n_,l_,s_,_=cv.connectedComponentsWithStats(m);g_=s_[:,4]>=70;g_[0]=False
            if cfg['sole']>1 and ids[t]<200:                     # the shelf clip: whatever is this dark beside the strap is sole or heel, never lit skin
                m=((hu>8)&(hu<110)&(ch>7)&(lab[...,0]<57)&((p[...,0]<.42)|(lab[...,0]<30)|(not cfg['far'](ids[t])))&(p[...,1]>.1)&(p[...,2]<.3)&(a>60)).astype(np.uint8);m=cv.morphologyEx(cv.morphologyEx(m,cv.MORPH_OPEN,np.ones((5,5),np.uint8)),cv.MORPH_CLOSE,np.ones((7,7),np.uint8));n_,l2_,s_,_=cv.connectedComponentsWithStats(m);h_=s_[:,4]>=90;h_[0]=False
                l_=(g_[l_]|h_[l2_]).astype(np.int32);g_=np.array([False,True])
            m=cv.GaussianBlur(g_[l_].astype(np.float32),(0,0),.7);d=Q[KL]*m;Q[KL]-=d;Q[KS]+=d
        if cfg.get('toe'):                        # toes that the motion has blurred into pink; the straps are far more lilac
            m=((hu>-14)&(hu<45)&(ch>13)&(lab[...,0]>60)&(p[...,1]>.15)&(a>60)).astype(np.uint8);m=cv.GaussianBlur(cv.morphologyEx(m,cv.MORPH_OPEN,np.ones((5,5),np.uint8)).astype(np.float32),(0,0),.7);Q*=1-m;Q[KL]+=m
        if 'wrist' in cfg:                        # her wrist rests above the knee: down to this row, between these columns, nothing is leg
            wx,wu,wk=cfg['wrist'];wx+=34*(276<=ids[t]<=285)
            if wk[0][0]<=ids[t]<=wk[-1][0]: Q[KL][:max(0,int(np.interp(ids[t],*zip(*wk)))-y0),max(0,wx-x0):wu-x0]=0
        if 'zone' in cfg:                         # pyjamas: only the ankles between the cuffs and the slippers
            zx,zy,zu,zv=cfg['zone'];Z=np.zeros(p.shape[:2],np.float32);Z[max(0,zy-y0):zv-y0,max(0,zx-x0):zu-x0]=1
            v=1/(1+np.exp(-np.clip((hu-27)/2,-30,30)))/(1+np.exp(-np.clip((ch-16.5)/1.2,-30,30)))*(hu<95)*np.clip(1.6-2*p[...,3],0,1);E=[np.array(e,np.int32)-(x0,y0) for e in EARS];cv.fillPoly(Z,E,0);Q[KL]=Z*v;Q[KS]*=0;p[...,1]=0;p[...,0]=Z*(v>.5)
        q=Q[KL].astype(np.float32)
        notstrap=(Q[KS]<.5)|(not cfg.get('strap'));shade=notstrap&('zone' not in cfg)&(hu>27)&(hu<80)&(ch>12)&((lab[...,0]<64)|(ch>21))&(Q[KO]<.5)&((p[...,2]<.3)|((lab[...,0]<40)&(p[...,2]<.6)))&((p[...,3]<.5)|((p[...,3]<.88)&(L[KL][b]>L[KC][b]+.5)&(hu>32)))&(p[...,1]<.3)&((L[KL][b]>L[KC][b]-.3)|(p[...,3]<.2))
        # a sliver of the old white backdrop left between the legs goes under the cloth
        WM.append(((ch<16)&(lab[...,0]>68)&(a>40)&(p[...,3]<.55)&(p[...,2]<.3)&(p[...,1]<.2)&(cv.morphologyEx((p[...,0]>.4).astype(np.uint8),cv.MORPH_CLOSE,np.ones((5,19),np.uint8))>0)) if cfg.get('white') or cfg.get('gap') else None)
        line=notstrap&(cfg.get('line',1)>0)&('zone' not in cfg)&(hu>31)&(hu<80)&(ch>12)&(lab[...,0]<52)&(p[...,2]<.35)&(p[...,1]<.2)&(p[...,3]<.93)
        res.append((q*255).astype(np.uint8));res2.append(((Q.argmax(0)==KS)&(ch>7)&(p[...,1]>.12)).astype(np.uint8)|((p[...,1]>.25).astype(np.uint8)<<1)|((p[...,0]>.5).astype(np.uint8)<<2)|(shade.astype(np.uint8)<<3)|(((lab[...,0]>40)|('zone' in cfg)).astype(np.uint8)<<4)|((p[...,2]>.6).astype(np.uint8)<<5)|((p[...,3]>.8).astype(np.uint8)<<6)|(line.astype(np.uint8)<<7))
        if dbg is not None and ids[t] in dbg: dbg[ids[t]]=(y0,im,a,p,Q);dbg['x0']=x0
    # steady over time, at full size
    up=lambda f:None if f is None else cv.resize(f,(Wd,J.h-y0),interpolation=cv.INTER_LINEAR)*2
    if cfg.get('al2',.8)>0:
        Gf=[];
        for im,a in V: Gf.append(cv.cvtColor(im,cv.COLOR_BGR2GRAY))
        res=[r.clip(0,255).astype(np.uint8) for r in recur2(res,Gf,FW,BW,cfg.get('al2',.8),up)]
    if cfg.get('gap'):                            # the light gap between the thighs stays light, with an even edge, instead of being dyed here and there
        for j_,(r,v2,w) in enumerate(zip(res,res2,WM)):
            im,a=V[j_];hu,ch=hues(labf(im));c=cv.morphologyEx(w.astype(np.uint8),cv.MORPH_CLOSE,np.ones((15,5),np.uint8));n_,l_,s_,_=cv.connectedComponentsWithStats(c)
            grey=np.bincount(l_.ravel(),weights=((ch<12)|(a<200)).ravel(),minlength=n_)/np.maximum(s_[:,4],1)       # a highlight on the skin is never this grey
            g_=(s_[:,4]>=25)&(s_[:,3]>=2.2*s_[:,2])&(s_[:,3]>=12)&(s_[:,2]<=32)&(grey>.55);g_[0]=False;w=g_[l_]&((ch<17)|(a<60));r[w]=0;v2[w]&=255-8-128-4;v2[w]|=1
    if cfg.get('white'):
        for r,w in zip(res,WM): r[cv.dilate(w.astype(np.uint8),np.ones((3,3),np.uint8))>0]=255
    if cfg.get('smooth'):
        for j,r in enumerate(res):
            g=cv.GaussianBlur(r,(0,0),cfg['smooth']);w=cv.GaussianBlur((full(j)[...,1]<.1).astype(np.float32),(0,0),3);res[j]=(r*(1-w)+g*w).astype(np.uint8)
    touch.apply(k,ids,res,res2,V,x0,y0,hues,labf)
    def pad(v): o=np.zeros((v.shape[0],J.w),np.uint8);o[:,x0:x1]=v;return o
    res2=[pad(v) for v in res2]
    if cfg.get('smooth'):
        for v in res2: v[:4,:4]=255               # tells the renderer: skin and furniture have one colour, follow the outline
    res=[pad(v) for v in res]
    if cfg.get('light'):                          # sandal and foot told apart by the light, see foot4.py
        for t,i in enumerate(ids): c,a=J.cl[i];res[t],res2[t]=foot4.fix(i,c[y0:],a[y0:],J.prior(i,1)[y0:],res[t],res2[t],0,y0,hues,labf);res[t],res2[t]=touch.slits(i,c[y0:],a[y0:],res[t],res2[t],0,y0,hues,labf)
    return y0,res,res2
def recur2(P,G,FW,BW,al,up):
    n=len(P);a=[None]*n;b=[None]*n
    for order,fl,step,o in ((range(n),FW,1,a),(range(n-1,-1,-1),BW,-1,b)):
        acc=None
        for i in order:
            p=P[i].astype(np.float32)
            if acc is None: acc=p
            else:
                j=i-step;f=up(fl[i]);w=np.exp(-((warp(G[j],f).astype(np.float32)-G[i])/12.)**2)*al;acc=(p+w*warp(acc,f))/(1+w)
            o[i]=acc if o is a else acc
    return [(a[i]+b[i])*.5 for i in range(n)]
