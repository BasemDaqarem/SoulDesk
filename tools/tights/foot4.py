# clip 4 only: what is sandal and what is foot, by the light. The colour in the picture is blurred, its light is sharp:
# straps, buckle, heel strap and sole are darker than the skin round them, and the ruddier a spot is the less dark it has to be.
import numpy as np,cv2 as cv
T_=((-60,0,10,20,30,40,45,50,60,90),(30,28,24,16,10.5,7.,5.5,4.,3.,2.))     # hue below the skin's -> how much darker than skin is no longer skin
TS=((-60,0,10,25,40,60,90),(30,26,15,8.,6.,3.,2.))                           # the same where the ankle strap was found
# bright spots of the toe strap that look like skin (frames, middle of the spot), found by looking at every frame
SPOT=[(36,36,329,1109),(156,156,329,1109),(37,37,324,1088),(155,155,324,1087),(76,76,434,1097),(116,116,434,1097),(76,76,329,1104),(116,116,329,1104),(77,77,427,1094),(115,115,427,1094),
 (77,77,317,1101),(77,77,325,1099),(77,77,344,1100),(115,115,320,1099),(115,115,345,1101),(78,78,315,1109),(114,114,317,1105),(114,114,315,1111),(132,132,436,1104),(60,60,436,1104),(133,133,439,1092),(59,59,439,1092),(133,133,345,1096),
 (58,58,327,1103),(134,134,328,1101),(61,75,436,1114),(117,131,436,1114)]
def ell(r): return cv.getStructuringElement(cv.MORPH_ELLIPSE,(2*r+1,2*r+1))
def parts(c,a,p,q,hues,labf):
    lab=labf(c);L=lab[...,0];hu,ch=hues(lab)
    s=cv.erode(((q>235)&(a>250)&(hu>30)&(hu<100)&(L>58)).astype(np.uint8),np.ones((5,5),np.uint8)).astype(np.float32)
    s*=p[...,1]<.2                             # the leg and the instep only: toes are ruddier
    g=lambda v:cv.GaussianBlur(v,(0,0),12)+.03*cv.GaussianBlur(v,(0,0),40);d=np.maximum(g(s),1e-6);m=lambda v:g(v*s)/d
    dark=m(L.astype(np.float32))-L;rud=m(hu.astype(np.float32))-hu;rud=np.where(ch<6,0,rud);return dark,rud,hu,ch,L
def front(p):
    """the front of the sandal, without the thin straps and the buckle"""
    n,l,st,_=cv.connectedComponentsWithStats(cv.morphologyEx((p[...,1]>.3).astype(np.uint8),cv.MORPH_OPEN,ell(9)));bot=st[:,1]+st[:,3];k=np.zeros(n,bool)
    if n>1: k[1:]=bot[1:]>bot[1:].max()-35
    return (cv.dilate(k[l].astype(np.uint8),ell(5))>0)&(p[...,1]>.2)
def fix(i,c,a,p,q,info,x0,y0,hues,labf):
    """i frame, c colour, a alpha, p guesses of the model (leg, shoe, arm, cloth), q leg map 0..255, info notes for the renderer; all of one size, x0,y0 its corner"""
    if q.max()<200: return q,info
    dark,rud,hu,ch,L=parts(c,a,p,q,hues,labf);fore=front(p);cross=cv.getStructuringElement(cv.MORPH_CROSS,(3,3))
    band=(cv.dilate(info&1,np.ones((3,3),np.uint8))>0)&~fore
    m=(np.where(band,np.interp(rud,*TS),np.interp(rud,*T_))-dark).astype(np.float32)          # above 0: skin
    z=cv.dilate(((p[...,1]>.12)&(a>0)).astype(np.uint8),ell(6));zs=cv.GaussianBlur(z.astype(np.float32),(0,0),1.5)
    v=1/(1+np.exp(-np.clip(m/1.2,-30,30)))
    skin=(m>0).astype(np.uint8)&z
    # bright spots of the toe strap
    off=np.zeros(skin.shape,np.uint8);S=[(x-x0,y-y0) for f,g,x,y in SPOT if f<=i<=g]
    if S:
        sk=(skin>0)&fore&(a>60);toe=cv.morphologyEx((sk&(rud<35)&(rud>12)).astype(np.uint8),cv.MORPH_OPEN,ell(2));may=(sk&(dark<8)).astype(np.uint8);g=toe
        for _ in range(12): g=cv.dilate(g,cross)&may|toe
        n,l,st,ce=cv.connectedComponentsWithStats((sk&(g==0)).astype(np.uint8),connectivity=4)
        for j in range(1,n):
            if st[j,4]<100 and any(np.hypot(ce[j][0]-x,ce[j][1]-y)<9 for x,y in S): off|=(l==j).astype(np.uint8)
        off=cv.dilate(off,ell(2))&(g==0);skin&=1-off
    # toe tips and the outer toes are pink: from what is surely skin on to all that is as light, up to the dark line round the toes
    may=((m>-1.5)&(dark<9)&fore&(a>60)&(off==0)).astype(np.uint8);sure=cv.morphologyEx(skin&(rud>15).astype(np.uint8)&fore.astype(np.uint8),cv.MORPH_OPEN,ell(1));g=sure
    for _ in range(9): g=cv.dilate(g,cross)&may|sure
    g=cv.morphologyEx(g,cv.MORPH_OPEN,ell(1));v=np.where(g>0,np.maximum(v,.9),v);skin=skin|g
    # dark lines between the toes belong to the foot
    cr=(cv.morphologyEx(skin,cv.MORPH_CLOSE,ell(3))>0)&fore&(rud<40)&(rud>-25)&(hu>12)&(cv.boxFilter(skin.astype(np.float32),-1,(9,9))>.5)
    # the shaded lower side of a toe is still orange, never as dark as the line below it
    lo=(q>127)&fore&(rud<31)&(rud>5)&(dark<24)&(cv.dilate(skin,ell(4))>0)
    v=np.where(cr|lo,1,v);v=np.where(off>0,0,v)
    olive=(rud<=4)&(dark<=18)&any(f<=i<=g for f,g in ((0,35),(157,191)))          # standing: the shade under the strap is skin
    # the light rim of the buckle, where the ankle strap was found, is strap
    b=(cv.morphologyEx(((m<0)&(a>60)).astype(np.uint8),cv.MORPH_CLOSE,ell(3))>0)&band|((info&1)>0)&~fore&(a>60)&((rud>9)|(dark>5))&~olive;v=np.where(b,0,v)
    # skin in deep shade beside the heel strap: the model is sure of the leg there and it has the colour of skin
    v=np.where((q>127)&~fore&~band&(p[...,0]>.72)&(hu>21)&(hu<80)&(ch>12)&(L>41),1,v)
    w=((v>.5)&(z>0)&~fore).astype(np.uint8);k,l,st,_=cv.connectedComponentsWithStats(w,connectivity=4)
    isl=st[:,4]<np.where(np.bincount(l.ravel(),weights=band.ravel(),minlength=k)>.5*st[:,4],150,40);isl[0]=False;touch=np.zeros(k,bool);touch[np.unique(l[cv.dilate((((z==0)|fore)&(a>200)&(q>200)).astype(np.uint8),np.ones((3,3),np.uint8))>0])]=True;v=np.where((isl&~touch)[l],0,v)
    if i in (36,156): v[1028-y0:1042-y0,322-x0:333-x0]=0                    # the blurred buckle that stands out beside the ankle
    if i in (39,153):                                                       # blurred skin above and below the end of the ankle strap, left foot
        k=np.zeros(v.shape,bool);k[1024-y0:1037-y0,366-x0:388-x0]=True;k[1042-y0:1049-y0,366-x0:384-x0]=True
        v=np.where(k&(a>60)&(hu>23)&(L>50),1,v)
    # the coloured seam along the outline of the leg is no strap
    o=((v<.5)&(z>0)).astype(np.uint8);v=np.where((o>0)&(cv.dilate(cv.morphologyEx(o,cv.MORPH_OPEN,np.ones((4,4),np.uint8)),ell(1))==0)&(dark<14)&~fore&~band,1,v)
    r=q.astype(np.float32);r=r*(1-zs)+255*v*zs;hard=z>0;st=hard&(v<.5)&(a>60)
    n=info.copy();n[hard]&=255-1-8-128;n[st]|=1;n[st]&=255-4;return r.clip(0,255).astype(np.uint8),n
