# clip 23, frames 273-336: the sofa that shows between her calves, drawn at key frames (every frame while the legs move); between them the lines are blended
# frame: (row where the gap closes at the top, right edge of the left calf, left edge of the right calf) at the rows Y, full 768x1152 coordinates; no right line: that side stays as found
import numpy as np,cv2 as cv
Y=(785,800,830,860,876,900,925,945,957)
K={
273:(770,(304,306.9,308.9,304.6,304,304,304.6,305.5,306.6),None),
276:(780,(309.4,312,315.7,310.9,308.3,308,307.5,308.6,310.9),(324.5,325.6,333.6,345,347.8,350.6,354.9,356.9,357.7)),
279:(790,(304.3,305.8,306.3,305.8,305.5,304.9,305.8,309.2,312.9),(317.7,318.5,321.4,329.3,333,338.4,342.7,345,345.5)),
281:(790,(300.6,302.6,304,302.9,302.6,302.3,303.5,305.8,310),(315.4,318.3,320.5,326.2,331.9,337,341.8,344.7,345.2)),
282:(788,(299.8,302,303.2,301.2,300.4,300.4,301.2,303.2,306.3),(315.4,316.8,320.2,324.8,327.6,332.5,337.6,341,342)),
283:(785,(295.2,297.5,300.4,297.5,295.2,293.8,293.8,295.2,296.7),(310.3,312.3,315,319.7,322.5,329.6,336.4,340.4,342)),
284:(782,(292.7,294.7,297.2,293.8,291.3,289.3,287.9,287.6,287.9),(308.3,310,313.7,318.8,322.2,329.3,335.9,340,341.5)),
285:(778,(290.7,291.8,293.5,291.5,287.6,284.7,282.5,281.6,281),(308,309.7,312.9,319.4,324.5,331.9,337.6,341,341.8)),
286:(775,(289.8,290.4,291.5,291,287,283,280.8,280.2,278.5),(309,310.6,314.3,322,327,333.3,338.4,341.3,341.8)),
287:(774,(291.3,290.7,291.3,293.5,291.5,285.9,282.5,280.2,279),(311,312.9,317,324.8,330.5,335.9,340.4,341.8,341.8)),
288:(774,(291.8,291.3,291.5,293.8,293,287.6,282.7,279.6,277),(314,315.4,319.7,326.8,331,336.4,339.3,340.4,340.7)),
289:(774,(293.8,292.7,293,294,293,287.3,281.9,279,277),(317,318.3,322.2,329,332.8,336.7,339,339.3,338.7)),
290:(774,(295.2,294.7,294.7,295,293.5,288.4,283.6,281,279),(319.4,320,323,328.8,332.5,335,336,336.4,335.9)),
291:(774,(297.5,297.2,297.5,297.5,294.4,289.8,285.9,283.6,281.9),(320.5,321,322.5,325.6,328.2,330.5,331,330.8,330.2)),
292:(774,(300.4,300.4,300.6,299.5,296.4,291.8,288,285.9,284),(321,322.2,322.5,323,324.5,325.6,325.6,325,324.5)),
293:(775,(303.2,303.2,303.8,302.3,299,293.3,289.6,286.7,285),(321,322.8,323.6,322,320.8,321.7,322.2,321,320.2)),
294:(776,(305.8,304.9,305.5,304.6,301.5,295.2,290.7,287.6,285.6),(321.4,323.4,324.8,322.5,320.8,321.4,321.7,320.5,320)),
295:(778,(305.8,303.8,304.6,304.9,302.9,296.9,291,286.7,284),(321.4,323.4,325.6,323.7,321.4,321.7,321.4,320.8,320.2)),
296:(778,(304.3,301.8,301.5,302.3,301.2,296,290.7,286,283),(321,323.4,324.8,324.5,323.7,324.8,325,324.2,323.4)),
297:(777,(302,299.5,298.4,298.9,298,293.5,287.3,283.3,280),(320.5,322,322.2,323,324.5,326.2,326.8,326,324.5)),
298:(776,(299.5,297,295.8,295.8,295,291,285.3,280.8,277.6),(318.8,320.2,320.2,322.2,324.8,327,328.8,328.2,327.3)),
299:(775,(297.2,295,294.4,294.7,293.8,289,283.3,279,276.2),(317.7,318.5,318.5,322.2,325.9,330,332.8,332.8,332.5)),
300:(774,(295.8,294.7,294,294,293.5,288.4,283,279,276),(316.5,318,318.5,324.2,328.5,333.6,337.9,339.6,339.8)),
301:(774,(295.8,295,294.7,295.2,294,288.7,282.5,278.8,276),(316.8,318,320.5,327,332,336.7,341.3,344.7,346)),
302:(774,(297,295.5,295.5,295.5,294,288.7,283.6,280.2,277),(317.7,319.4,323.4,330.5,334.7,339,343.8,348,350)),
303:(774,(297,296.4,297.2,296.7,294,289,284.2,280.5,277),(319.4,322,326,331.3,335,339.8,345.8,349.2,351)),
304:(774,(296.4,297.2,298,295.9,292.7,287.6,283.5,280.7,278.5),(320,322.8,327,331.7,334.7,339,344.6,348,350)),
305:(775,(297,298,299,297,294,290,286.5,284.7,283),(319,322,327,331,334.7,338.5,345,348.4,350.6)),
306:(778,(299,300.7,301.7,299.7,297.3,295.7,293.7,292.8,293.4),(317.7,321,325,329.5,332.5,338.5,345,349.4,351)),
307:(788,(304,305.5,306.7,305,303.5,302.5,302,302,303),(316,319.6,322.6,327.3,331.3,337,343.8,348.8,350.4)),
308:(803,(305,306,308.5,308.9,308.5,308.5,309.9,311.4,313.8),(315,317.4,320.4,324.8,328.7,334.7,341.3,346.2,348.2)),
309:(822,(307,309,310.5,313,314.2,314.4,316.2,318.6,322),(313,315.8,318.6,323,327,333.5,341,345.4,346.6)),
310:(838,(312,313,314.6,316.6,318,319.6,322.6,324.6,327.5),(313,315.6,319.2,323,326.5,333,339.5,343.4,345.8)),
311:(846,(313,314,316,318.6,319.8,321.2,323.6,325.4,328.4),(313,315.6,318.6,323,326.5,333,338.9,342.5,344.8)),
312:(848,(313,314,317,320.3,321.3,322.6,324.4,326.4,330.4),(313,314.8,320.4,324.8,327.3,332.7,339.7,343.3,344.2)),
314:(848,(313,314,317,320.2,320.9,322.3,324.3,326.3,330.8),(313,314.4,320.2,325,327.5,332.7,339.8,343.7,344.6)),
317:(848,(313,314,317,319.8,320.6,322.2,324.4,326.6,330.6),(314,315.8,319.9,324.9,327.8,333.2,340,344.1,345.6)),
320:(848,(314,315,317.5,320,321,322.5,325,327.1,330.6),(316,318.6,322.2,327,329.8,334.7,342,346,347.7)),
325:(848,(314,315,317.3,319.2,320,321.1,324,326.6,329.2),(316,318,321.6,326.5,329.2,334.2,342,345.8,347.7)),
330:(846,(314,315,316.8,318.7,319.7,320.7,323.3,325.7,328.5),(316,318.2,321.8,327,330.5,335.8,343,346.8,348.4)),
334:(840,(314,315,315.8,317.2,318,319.2,322.2,325.6,328),(316,317.6,321.6,327.5,331.5,336.5,344.4,349.4,351.4)),
336:(830,(312,313,315,315.6,316,316.2,318,321,327),(316,318,322,330,335.3,340.9,347.8,354.8,358))}
def lines(i):
    k=sorted(K);a=max(f for f in k if f<=i);b=min(f for f in k if f>=i);u=0 if a==b else (i-a)/(b-a);A,B=K[a],K[b];mix=lambda p,q:np.array(p,float)*(1-u)+np.array(q,float)*u
    return A[0]*(1-u)+B[0]*u,mix(A[1],B[1])+.4,None if A[2] is None or B[2] is None else mix(A[2],B[2])-np.interp(Y,(785,850,900),(1.6 if i in(276,277,278,279,280,281,293,294,295,296,333,334,335,336) else .9,1.6 if i<282 else .9,.6))   # a hair over the sofa rather than a line of skin
def smooth(v,y):
    'a cubic through the points: no corner at a key row'
    m=np.gradient(v,Y);j=np.clip(np.searchsorted(Y,y,'right')-1,0,len(Y)-2);Z=np.array(Y,float);h=Z[j+1]-Z[j];t=np.clip((y-Z[j])/h,0,1)
    return v[j]*(1+2*t)*(1-t)**2+m[j]*h*t*(1-t)**2+v[j+1]*t*t*(3-2*t)+m[j+1]*h*t*t*(t-1)
def apply(i,r,n,x0,y0,drawn=None):
    """r leg map 0..255, n notes: sofa between the two lines, leg just beside them"""
    o=np.arange(r.shape[1])+x0
    if drawn is None: top,l,g=lines(i);y=np.arange(int(top)-12,959);L=smooth(l,y);R=None if g is None else smooth(g,y)
    else: top,y,L,R=drawn
    w=np.sqrt(np.clip((y+.5-top)/14.,0,1))                 # the top is a round arch
    for j,v in enumerate(y):
        q=r[v-y0]
        if R is None: s=np.clip(L[j]+.5-o,0,1);k=(o>L[j]-12)&(o<L[j]+10)&(v>=top)
        else:
            m=(L[j]+R[j])/2;a,b=m+(L[j]-m)*w[j],m+(R[j]-m)*w[j];s=np.maximum(np.clip(a+.5-o,0,1),np.clip(o-b+.5,0,1)) if w[j]>0 else np.ones(len(o));k=(o>L[j]-12)&(o<R[j]+12)
        q[k]=255*s[k];z=k&(s<.5);n[v-y0,z]=(n[v-y0,z]&(255-8-128-4))|33;z=k&(s>=.5);n[v-y0,z]=(n[v-y0,z]&(255-1))|4
def outer(i,r,n,im,x0,y0,a=778,b=957,C=None,more=0):
    "the outer (picture left) edge of the left calf against the sofa: the strongest step from pink to skin beside the found edge, as one smooth line"
    v=cv.cvtColor(im.astype(np.float32)/255,cv.COLOR_BGR2LAB);g=cv.GaussianBlur(v[...,0]+2*(v[...,2]-v[...,1]),(0,0),1.3);d=g[:,2:]-g[:,:-2];X=[];W=[];y=np.arange(a,b);C=np.interp(y,Y,lines(i)[1])-14-x0 if C is None else C      # C: surely inside the calf
    for w,c in zip(y-y0,C.astype(int)):
        m=r[w]>128;e=c-int(np.argmin(m[c::-1])) if m[c] and not m[:c+1].all() else -1
        if e<14: X.append(0);W.append(0);continue
        k=np.arange(e-9,e+10);X.append(k[0]+1+float(np.argmax(d[w,k]*np.exp(-((k+1-e)/7.)**2))));W.append(1)
    X=np.array(X,float);W=np.array(W,float);t=(y-a)/(b-a)*2-1
    if W.sum()<60: return
    z=W.copy()
    for _ in range(6): p=np.polyfit(t,X,5,w=z);z=W/(1+((X-np.polyval(p,t))/1.2)**2)
    E=np.polyval(p,t)-.5-more;o=np.arange(r.shape[1])
    for j,w in enumerate(y-y0):
        u=min(1,j/12);e=E[j];k=(o>e-12)&(o<e+12);s=np.clip(o-e+.5,0,1)*255;r[w,k]=r[w,k]*(1-u)+s[k]*u
        if u<1: continue
        q=k&(s<128);n[w,q]=(n[w,q]&(255-8-128-4))|33;q=k&(s>=128);n[w,q]=(n[w,q]&(255-1))|4
def calf(i,r,n,im,x0,y0):
    'the same edge in the resting pose, where the found edge has a notch beside the sofa cushion'
    y=np.arange(735,957);outer(i,r,n,im,x0,y0,735,957,np.interp(y,(735,778,957),(255,262,285))-x0,.9)
B0,B1=774,959
def fit(r,im,al,x0,y0):
    "resting pose: both edges of the sofa between the calves, each a smooth line through the strongest steps between skin and sofa; None if they are not found"
    v=cv.cvtColor(im.astype(np.float32)/255,cv.COLOR_BGR2LAB);g=cv.GaussianBlur(v[...,0]+2*(v[...,2]-v[...,1]),(0,0),1.3);d=g[:,2:]-g[:,:-2];y=np.arange(B0,B1);tt=lambda v:(v-B0)/(B1-B0)*2-1;t=tt(y);S=[[],[]];mid=None
    for j in range(len(y)-1,-1,-1):                       # upwards from the foot: the gap is widest there, and found
        m=r[y[j]-y0]<=128;a=305-x0 if mid is None else int(mid)
        if mid is None:
            q=np.where(m[a-10:a+50])[0]
            if not len(q): continue
            mid=a-10+int(np.median(q));a=foot=mid
        if not m[a]: continue
        u=a-int(np.argmin(m[a::-1]));w=a+int(np.argmin(m[a:])) if not m[a:].all() else -1
        if u>=a or w<0 or w-u>110: continue
        S[0].append((j,u));S[1].append((j,w));mid=min((u+w)/2,u+25)
    out=[];ay=[];ax=[]
    for v in range(961,967):                               # below the sofa the picture is cut out: there the edge of the right leg is known
        q=al[v-y0,foot:foot+110]>128
        if S[0] and not q[0] and q.any(): ay.append(tt(v));ax.append(foot+int(np.argmax(q))-.5)
    for k,(P,sg) in enumerate(zip(S,(-1,1))):
        if len(P)<70: return None
        P=np.array(P,float);J=P[:,0].astype(int);X=P[:,1];z=np.ones(len(J))
        for _ in range(5): p=np.polyfit(t[J],X,3,w=z);z=1/(1+((X-np.polyval(p,t[J]))/1.5)**2)
        c=np.polyval(p,t)
        for reach,deg in ((6,4),(4,4)):                    # the step in the picture nearest to the line, twice
            X=np.empty(len(y));W=np.empty(len(y))
            for j in range(len(y)):
                e=int(round(c[j]));q=np.arange(e-reach,e+reach+1);f=sg*d[y[j]-y0,q-1]*np.exp(-((q-c[j])/reach)**2);b=int(np.argmax(f));W[j]=max(f[b],0)
                h=0. if b in(0,len(q)-1) else .5*(f[b-1]-f[b+1])/(f[b-1]-2*f[b]+f[b+1]-1e-6);X[j]=q[b]+h
            W=np.minimum(W/np.median(W),1.5);W[y>952]=0;W[y<796]*=.4;z=W.copy()
            T_,X_,W_=(np.r_[u,v] for u,v in ((t,ay),(X,ax),(W,np.full(len(ay),3.)))) if k else (t,X,W);z=W_.copy()
            for _ in range(6): p=np.polyfit(T_,X_,deg,w=z);z=W_/(1+((X_-np.polyval(p,T_))/1.)**2)
            c=np.polyval(p,t)
        out.append(c+x0)
    return out
def top(i): return float(np.interp(i,(0,262,275,337,341,346,770),(796,796,781,826,802,796,796)))
def rest(ids,res,res2,V,x0,y0):
    "frames before 276 and after 336: the gap is drawn from its two fitted edges, averaged over neighbours in which the legs stand still"
    F={t:fit(res[t],*V[t],x0,y0) for t,i in enumerate(ids) if i<=275 or i>=337};y=np.arange(B0,B1);G={}
    for t,f in F.items():
        if f is None: print('clip 23: no gap found in',ids[t]);continue
        a=[];w=[]
        for u in range(t-4,t+5):
            if F.get(u) is not None: q=max(np.abs(F[u][k]-f[k]).mean() for k in(0,1));a.append(F[u]);w.append(np.exp(-(q/.7)**2))
        w=np.array(w)/sum(w);L,R=(sum(v*b[k] for v,b in zip(w,a)) for k in (0,1));G[ids[t]]=(L,R);T=top(ids[t]);r=res[t].astype(np.float32);h=np.s_[735-y0:int(T)-y0,int(L[0]-x0)-4:int(R[0]-x0)+4];r[h]=255;res2[t][h]=(res2[t][h]&(255-1-32))|4;apply(ids[t],r,res2[t],x0,y0,(T,y,L+.4,R+np.interp(y,(805,840),(.8,-.7))));res[t]=r.clip(0,255).astype(np.uint8)
    return G
