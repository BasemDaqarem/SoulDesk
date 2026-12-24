from mask import *
def lin(x): x=np.asarray(x,np.float32)/255; return np.where(x<=.04045,x/12.92,((x+.055)/1.055)**2.4).astype(np.float32)
LUT=lin(np.arange(256))
def unlin(x): x=np.clip(x,0,1); return np.where(x<=.0031308,x*12.92,1.055*x**(1/2.4)-.055)*255
W=np.array([.08,.40,.52],np.float32)
FAB,GAMMA=((112,76,112),1.25) if os.environ.get('MAUVE') else ((37,70,88),1.35)
def nb(x,m,s):
    m=m.astype(np.float32);d=cv.GaussianBlur(m,(0,0),s)
    y=cv.GaussianBlur(x*(m[...,None] if x.ndim==3 else m),(0,0),s)
    return y/np.maximum(d,1e-4)[...,None] if x.ndim==3 else y/np.maximum(d,1e-4),d
def disk(r): r=int(r);y,x=np.ogrid[-r:r+1,-r:r+1];return (x*x+y*y<=r*r+r*.5).astype(np.uint8)
def tidy(q,info,a,big,plain=False):
    """soft leg share 0..1 -> clean hard mask; strap mask"""
    k=np.ones((3,3),np.uint8);h=(cv.medianBlur(q,3)>127).astype(np.uint8);h[a==0]=0
    shoe=(info&2)>0;leg=(info&4)>0
    n,l,st,_=cv.connectedComponentsWithStats(h,connectivity=4);keep=np.zeros(n,bool)
    sh=np.bincount(l.ravel(),weights=shoe.ravel(),minlength=n)/np.maximum(st[:,4],1);lg=np.bincount(l.ravel(),weights=leg.ravel(),minlength=n)/np.maximum(st[:,4],1)
    u=1 if big else .45
    keep=(st[:,4]>=np.where(sh>.5,14,90)*u)&(sh+lg>.35);br=np.bincount(l.ravel(),weights=((info&16)>0).ravel(),minlength=n)/np.maximum(st[:,4],1);keep&=(br>.35)|(lg>.5)|(st[:,4]>500*u);keep[0]=False;h=keep[l].astype(np.uint8)
    strap=((info&1)>0).astype(np.uint8)
    strap=cv.morphologyEx(strap,cv.MORPH_OPEN,k if big else np.ones((2,2),np.uint8))
    # skin in the shade of the hem or of a hand is leg as well
    fl=((info&8)>0).astype(np.uint8)
    if plain: fl=fl&cv.dilate(((info&64)>0).astype(np.uint8),disk(14 if big else 9))
    h0=h
    for _ in range(7 if big else 5): h=h|(cv.dilate(h,cv.getStructuringElement(cv.MORPH_CROSS,(3,3)))&fl)
    h=h0|cv.morphologyEx(h,cv.MORPH_OPEN,disk(4 if big else 2))
    h=(cv.medianBlur(h*255,3)>127).astype(np.uint8)
    # the thin brown line of shadow along the hem
    ln=((info&128)>0).astype(np.uint8)
    for _ in range(4 if big else 3): h=h|(cv.dilate(h,cv.getStructuringElement(cv.MORPH_CROSS,(3,3)))&ln)
    # thin gaps in what is surely leg (a slit of light between the legs, an odd pixel)
    sure=(cv.morphologyEx(leg.astype(np.uint8),cv.MORPH_CLOSE,disk(9 if big else 6))>0)&(strap==0)&((info&(32+64))==0)&~shoe;h[(cv.morphologyEx(h,cv.MORPH_CLOSE,disk(5 if big else 3))>0)&sure&(a>0)]=1
    # no spikes into the skirt
    hem=cv.dilate(((info&64)>0).astype(np.uint8),disk(9 if big else 6))>0;op=cv.morphologyEx(h,cv.MORPH_OPEN,disk(5 if big else 3));h=np.where(hem&(strap==0)&~shoe,op,h).astype(np.uint8)
    # small holes inside the leg are leg
    inv=((h==0)&(a>0)).astype(np.uint8);n,l,st,_=cv.connectedComponentsWithStats(inv,connectivity=4)
    ss=np.bincount(l.ravel(),weights=strap.ravel(),minlength=n)/np.maximum(st[:,4],1);out=np.bincount(l.ravel(),weights=(a<40).ravel(),minlength=n)
    fill=(st[:,4]<260*u)&(ss<.35)&(out<3);fill[0]=False
    # only what is wholly enclosed by leg
    f=fill[l]
    if f.any():
        ring=cv.dilate(f.astype(np.uint8),k)>0;n2,l2=cv.connectedComponents(ring.astype(np.uint8));edge=ring&~f
        good=np.bincount(l2[edge],weights=h[edge],minlength=n2)/np.maximum(np.bincount(l2[edge],minlength=n2),1);h[f&(good[l2]>.8)]=1
    return h,strap
def share(c,a,h,strap,q,big,plain=False,drawn=None):
    """share of leg in every pixel, and the skin colour around"""
    u=1. if big else .65;k3=np.ones((3,3),np.uint8);k5=disk(2) if big else k3;cf=c.astype(np.float32)
    ins=cv.erode(h,k5);nearstrap=cv.GaussianBlur(cv.dilate(strap,np.ones((7,7),np.uint8)).astype(np.float32),(0,0),1.);solid=(a>=250).astype(np.uint8)
    dist=cv.distanceTransform((a>=128).astype(np.uint8),cv.DIST_L2,3);core=(dist>2.6*u+.4)&(solid>0)
    outm=cv.erode(((h==0)&(a>=200)).astype(np.uint8),k3)*core
    inc=(ins>0)&core
    S,ds=nb(cf,inc,3.2*u);B,db=nb(cf,outm,2.4*u)
    d=S-B;den=(d*d).sum(-1);tm=((cf-B)*d).sum(-1)/np.maximum(den,1)
    g=cv.GaussianBlur(h.astype(np.float32),(0,0),.7)
    lo=cv.GaussianBlur(cv.erode(h,k3).astype(np.float32),(0,0),.6);hi=cv.GaussianBlur(cv.dilate(h,k3).astype(np.float32),(0,0),.6)
    lo2=cv.GaussianBlur(cv.erode(h,k5).astype(np.float32),(0,0),.7);hi2=cv.GaussianBlur(cv.dilate(h,k5).astype(np.float32),(0,0),.7);lo=lo+(lo2-lo)*nearstrap;hi=hi+(hi2-hi)*nearstrap
    cf_=np.clip((np.sqrt(den)-22)/25,0,1)*(db>.01)*(ds>.01)
    if plain: cf_*=nearstrap;g=cv.GaussianBlur((cv.GaussianBlur(h.astype(np.float32),(0,0),4.*u)>.5).astype(np.float32),(0,0),.8)*(1-nearstrap)+g*nearstrap
    t=g*(1-cf_)+np.clip(tm*1.06,lo,np.maximum(hi,lo))*cf_
    if drawn is not None and drawn.any(): z=cv.GaussianBlur(cv.dilate(drawn.astype(np.uint8),np.ones((7,7),np.uint8)).astype(np.float32),(0,0),1.);t=t*(1-z)+q.astype(np.float32)/255*z      # drawn by hand: the soft edge is taken as it is
    # along the outline: what is just inside goes on to the very edge
    st=cv.dilate(strap,k3)*(strap|(cv.erode(strap,k3)));rim=~core
    known=core.astype(np.float32);ext,dn=nb(t,known,1.8*u)
    ext2,_=nb(t,known,4*u);ext=np.where(dn>.02,ext,ext2)
    ext=np.clip((ext-.5)*2.2+.5,0,1)
    t=np.where(rim,np.where((strap>0)&(a>0),np.minimum(ext,g),ext),t)
    return t.astype(np.float32),S,B
def dye(c,a,t,h,shoe,ref,big):
    u=1. if big else .65
    dist=cv.distanceTransform((a>=128).astype(np.uint8),cv.DIST_L2,3);white=cv.dilate(((c.max(-1).astype(np.int16)-c.min(-1)<24)&(c.min(-1)>160)).astype(np.uint8),np.ones((3,3),np.uint8))==0
    good=(white&(t>.93)&(dist>2.4*u+.4)).astype(np.float32)
    Y=LUT[c]@W/ref
    # tone on the way out of the leg, and at its borders, from inside the leg
    far,d=nb(Y,good,2.2*u);far2,_=nb(Y,good,6*u);far=np.where(d>.03,far,far2);s=np.where(good>0,Y,far).astype(np.float32)
    base=cv.bilateralFilter(s,0,.10,3.2*u);soft=cv.bilateralFilter(s,0,.22,4.5*u)
    s=np.where(shoe>.5,soft+(s-soft)*.35,base+(s-base)*.5)
    s=np.clip(s,.02,2.2);s=np.where(s>1,1+(s-1)*.8,s)
    f=lin(np.array(FAB[::-1]))*(s[...,None]**GAMMA)
    return unlin(f).astype(np.float32)
def compose(c,t,F,S,B):
    cf=c.astype(np.float32);T=t[...,None]
    back=np.clip((cf-T*S)/np.maximum(1-T,.12),0,255)          # what lies behind the share of skin
    k=np.clip((T-.45)/.35,0,1);back=back*(1-k)+B*k
    out=np.where(T<.02,cf,np.where(T>.97,F,(1-T)*back+T*F));return np.clip(out+.5,0,255).astype(np.uint8)
def patches(h,strap,info,t,big):
    'skin in the small openings between the straps: too little of it to tell its share by colour, so the leg map decides'
    u=1. if big else .45;n,l,st,_=cv.connectedComponentsWithStats(h,connectivity=8);A=np.maximum(st[:,4],1);sh=np.bincount(l.ravel(),weights=((info&2)>0).ravel(),minlength=n)/A
    k=(st[:,4]<200*u)&(sh>.5);k[0]=False
    if not k.any(): return t
    m=k[l].astype(np.float32);g=cv.GaussianBlur(m,(0,0),.6 if big else .45);return np.maximum(t,np.where(m>0,np.maximum(g,.75),g*(strap==0)))
FORCE={(5,134):(433,1114,448,1126)}      # clip, frame: skin whose alpha is a little open and that only touches strap; the leg map decides there
def one(c,a,y0,q,info,ref,at=None):
    big=c.shape[0]>1000;plain=bool((info[:2,:2]==255).all())
    if not big:
        f=c.shape[0]/1152;full=np.zeros((1152,768),np.uint8);full[y0:]=q;q=cv.resize(full,(c.shape[1],c.shape[0]),interpolation=cv.INTER_AREA);full[y0:]=info;info=cv.resize(full,(c.shape[1],c.shape[0]),interpolation=cv.INTER_NEAREST);y0=int(y0*f);q=q[y0:];info=info[y0:]
    cc=c[y0:];aa=a[y0:]
    h,strap=tidy(q,info,aa,big,plain);t,S,B=share(cc,aa,h,strap,q,big,plain,(info&33)==33 if plain else None)
    if not plain: t=patches(h,strap,info,t,big)
    if at in FORCE: x,y,u,v=FORCE[at];z=np.s_[y-y0:v-y0,x:u];t[z]=np.maximum(t[z],cv.GaussianBlur(h.astype(np.float32),(0,0),.6)[z])
    F=dye(cc,aa,t,h,cv.GaussianBlur(((info&2)>0).astype(np.float32),(0,0),3),ref,big);o=c.copy();o[y0:]=compose(cc,t,F,S,B);return o,t
def refof(c,a,y0,q):
    if c.shape[0]!=1152: c,a=(cv.resize(v,(768,1152),interpolation=cv.INTER_LINEAR) for v in (c,a))
    m=(q>240)&(a[y0:]>250);m=cv.erode(m.astype(np.uint8),np.ones((5,5),np.uint8))>0
    return float(np.percentile((LUT[c[y0:]]@W)[m],60)) if m.sum()>200 else np.nan
