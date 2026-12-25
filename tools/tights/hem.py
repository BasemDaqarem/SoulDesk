# shadowed skin left between the hem of the skirt and the tights: a sliver of one to seven picture points.
# The hem line is read from the original, column by column, and smoothed along the hem; the cloth is carried up to it.
import cv2 as cv,numpy as np
def med(q,r): p=np.pad(q,r,'edge');return np.median([p[i:i+len(q)] for i in range(2*r+1)],0)
def lab(x):
    l=cv.cvtColor(x/255,cv.COLOR_BGR2LAB);return l[...,0],np.hypot(l[...,1],l[...,2]),np.degrees(np.arctan2(l[...,2],l[...,1]))
def hem(c,o,a,box,most=8,need=14,pleat=False,flat=False):
    'c original, o dyed, a alpha: weight of the cover and its tone, inside box; pleat: keep out of the dark rose pleat (1 for clip 8, 2 for clip 32); flat: no narrow bumps up into the skirt'
    f=c.shape[0]/1152;x,y,u,v=(int(q*f) for q in box);z=np.s_[y:v,x:u];C=c[z].astype(np.float32);O=o[z].astype(np.float32);H,W=C.shape[:2];most=max(4,round(most*f));R=max(2,round(3*f))
    F=cv.cvtColor(C/255,cv.COLOR_BGR2LAB);L,ch,h=lab(C);l,co,ho=lab(O);dyed=(np.abs(C-O).sum(2)>24)&(ho<-15)&(h>8)
    skin=((h>30)&(h<105)&(ch>19)&(L<np.where(h>42,93,72)))|((h>-4)&(h<105)&(L<50)&((ch>15)|(L<34)))|dyed      # skin, or skin in the shadow of the hem
    A=a[z];brown=(ho>8)&(co>14)&(l<64)&(ho<100)
    body=cv.morphologyEx(dyed.astype(np.uint8),cv.MORPH_OPEN,np.ones((max(3,round(6*f)),1),np.uint8))>0;top=np.where(body.any(0),body.argmax(0),-1);line=np.full(W,np.nan,np.float32)
    for i in np.where((top>most+2)&(top<H-R-1))[0]:
        j=top[i]+R
        while j>0 and top[i]-j<=most and skin[j-1,i]: j-=1
        if top[i]-j<=most and L[max(0,j-R),i]>56: line[i]=min(j,top[i])      # further up it is a pleat or a finger, no sliver; dark above it is a pleat as well
    hand=((h>30)&(h<80)&(ch>21)&(L>45)).astype(np.float32);no=np.zeros(W,np.uint8)      # a finger or a hand above the line: nothing is done there
    for i in np.where(top>most+2)[0]:
        j=int(line[i]) if np.isfinite(line[i]) else max(1,top[i]-most//2);p=hand[max(0,j-round(18*f)):max(1,j-round(4*f)),i];no[i]=len(p)>0 and p.mean()>.5
    no=cv.dilate(cv.morphologyEx(no[None],cv.MORPH_OPEN,np.ones((1,3),np.uint8)),np.ones((1,2*round(5*f)+1),np.uint8))[0]>0;line[no]=np.nan
    e=np.zeros(W,np.float32);r=np.where(top>most+2)[0]
    for g in np.split(r,np.where((np.diff(r)>1)|(np.abs(np.diff(top[r]))>8*f))[0]+1) if len(r) else []:
        q=line[g];ok=np.isfinite(q)
        if ok.sum()<8*f: continue
        d=np.array([np.abs(g[ok]-i).min() for i in g]);q=np.interp(g,g[ok],q[ok]);q=np.convolve(np.pad(med(q,3),1,'edge'),(.25,.5,.25),'valid');q=np.maximum(q,med(q,max(6,round(16*f)))-2.2*f)
        lit=np.array([L[max(0,int(q[t])-R),g[t]]>56 for t in range(len(g))]);near=(d<=3*f)|((d<=7*f)&lit&np.array([ok[max(0,t-round(14*f)):t].any() and ok[t+1:t+1+round(14*f)].any() for t in range(len(g))]))
        near&=~no[g]
        n=np.where(near,np.clip(top[g]-q,0,most),0).astype(np.float32);p=2*round(2*f)+1;u=(top[g]-n).astype(np.float32);u=np.minimum(u,cv.morphologyEx(u[None],cv.MORPH_OPEN,np.ones((1,p),np.uint8),borderType=cv.BORDER_REPLICATE)[0]);thin=(n<=.3)&(cv.morphologyEx((n>.3).astype(np.uint8)[None],cv.MORPH_CLOSE,np.ones((1,p),np.uint8))[0]>0);n=np.where(thin&~no[g],np.clip(top[g]-u,0,most),n)      # a column or two that failed inside a sliver follow their neighbours
        far=np.minimum(top[g]+round(14*f),H-1);n[A[far,g]<128]=0      # over the gap between the legs it is the lining of the skirt
        seen=np.array([brown[max(0,int(top[g[t]]-most)):top[g[t]]+1,g[t]].sum()>=1 for t in range(len(g))],np.uint8)      # only beside bare skin that can be seen
        n=n*(cv.dilate(cv.morphologyEx(seen[None],cv.MORPH_OPEN,np.ones((1,3),np.uint8)),np.ones((1,2*round(5*f)+1),np.uint8))[0]>0)
        if flat:
            u=(top[g]-n).astype(np.float32);m=cv.morphologyEx(u[None],cv.MORPH_CLOSE,np.ones((1,2*round(7*f)+1),np.uint8),borderType=cv.BORDER_REPLICATE)[0];n=np.where(m-u>=1.5*f,np.clip(top[g]-m,0,most),n)
        if pleat:      # there the colour runs on above the line, so the cover would cut the corner of the pleat; and no narrow teeth
            for t in np.where(n>.3)[0]:
                j=int(np.floor(top[g[t]]-n[t]));m=slice(j,top[g[t]]);r=np.where((h[m,g[t]]>-5)&(h[m,g[t]]<25)&(ch[m,g[t]]>18)&(L[m,g[t]]>28)&(L[m,g[t]]<54))[0]
                if pleat>1 and L[max(0,j-R-1),g[t]]>56: continue      # clip 32: light cloth above, so this is the sliver and not the pleat
                if len(r) and r[0]<=2: n[t]=min(n[t],top[g[t]]-j-r[-1]-1)      # only up to the lower edge of the pleat
            u=(top[g]-n).astype(np.float32);n=np.where(n>.3,np.clip(top[g]-cv.morphologyEx(u[None],cv.MORPH_CLOSE,np.ones((1,7 if pleat==1 else 5),np.uint8),borderType=cv.BORDER_REPLICATE)[0],0,most),0)
        for s in np.split(np.arange(len(g)),np.where(np.diff((n>.3).astype(int))!=0)[0]+1):
            if n[s[0]]<=.3: continue
            red=sum(int(((ho[int(q[t]):top[g[t]],g[t]]>5)&(co[int(q[t]):top[g[t]],g[t]]>12)&(l[int(q[t]):top[g[t]],g[t]]<66)).sum()) for t in s)
            if red>=need*f*f and n[s].max()>=2*f: e[g[s]]=n[s]
    w=np.zeros((H,W),np.float32);t=np.zeros((H,W,3),np.float32);s=max(1,round(2*f))
    for i in np.where(e>0)[0]:
        j=top[i];b=O[min(H-1,j+s),i];lb=max(6.,L[min(H-1,j+s),i])
        for d in range(1,int(np.ceil(e[i]))+1): w[j-d,i]=min(1.,e[i]-d+1);t[j-d,i]=b*np.clip(L[j-d,i]/lb,.4,1)**1.2
        w[j,i]=.6;t[j,i]=b
    q=(w>0).astype(np.float32);k=(max(3,round(7*f))|1,1);t=cv.GaussianBlur(t,k,0)/np.maximum(cv.GaussianBlur(q,k,0),1e-3)[...,None]
    return z,w>0,w,np.maximum(t,np.array((12,8,12),np.float32))
def warm(o):
    'points with the colour of skin in shadow'
    l,c,h=lab(o.astype(np.float32));return (h>21)&(h<90)&(c>15)&(l<68)
def mop(c,o,a,box,done,rows=2):
    'the last thin line of skin colour between the cloth and the light hem: its height per column, smoothed along the hem so that no dots appear; done: columns that hem has covered'
    f=c.shape[0]/1152;x,y,u,v=(int(q*f) for q in box);z=np.s_[y:v,x:u];O=o[z].copy();L=lab(c[z].astype(np.float32))[0];rows=max(1,round(rows*f));dyed=np.abs(c[z].astype(int)-O).sum(2)>40
    body=cv.morphologyEx(dyed.astype(np.uint8),cv.MORPH_OPEN,np.ones((max(3,round(6*f)),1),np.uint8))>0;top=np.where(body.any(0),body.argmax(0),0);w=warm(O);l,_,h=lab(O.astype(np.float32));H,W=L.shape;n=np.zeros(W,np.float32);ok=np.zeros(W,bool)
    for i in np.where(top>rows+6)[0]:
        while top[i]>rows+6 and dyed[top[i]-1,i]: top[i]-=1      # the filter above moves the edge by a point
        j=top[i];ok[i]=a[z][min(H-1,j+round(14*f)),i]>127 and a[z][j-1,i]>200
        ref=np.median(L[max(0,j-rows-5):j-rows-1,i])      # brightness of the hem above
        while ok[i] and top[i]-j<rows and (w[j-1,i] or l[j-1,i]<.74*ref) and h[j-1,i]>0: j-=1
        if ref>56: n[i]=top[i]-j
    n=np.where(ok&(cv.dilate(done.astype(np.uint8)[None],np.ones((1,3),np.uint8))[0]==0),np.round(med(n,3)),0).astype(int)
    n=np.where(cv.morphologyEx((n>0).astype(np.uint8)[None],cv.MORPH_OPEN,np.ones((1,2*round(2*f)+1),np.uint8))[0]>0,n,0)      # no single dots
    for i in np.where(n>0)[0]:
        if np.abs(np.diff(top[max(0,i-2):i+3])).max()>4*f: continue
        j=top[i];b=O[min(H-1,j+round(2*f)),i].astype(np.float32)
        for d in range(1,n[i]+1): O[j-d,i]=np.maximum(b*(.85-.1*d),(12,8,12)).astype(np.uint8)
    r=o.copy();r[z]=O;return r
