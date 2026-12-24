import sys;sys.argv=['x'];from azio import *;import json
P120=[(380,597),(388,601),(394,606),(402,612),(411,617),(418,622),(423,629),(427,636),(431,644),(434,653),(438,659),(443,663),(446,660),(446,652),(443,640),(441,634),(445,641),(449,652),(452,663),(456,671),(459,673),(462,671),(464,675),(468,676),(470,672),(472,665),(475,667),(478,664),(480,655),(481,640),(480,629),(476,615),(470,603),(464,595),(456,590),(451,589),(430,578),(405,562),(395,562),(383,575)]
J=src(9);X0,Y0,X1,Y1=330,460,560,740
def g(i): return cv.GaussianBlur(cv.cvtColor(over(*J[i],(128,)*3),cv.COLOR_BGR2GRAY)[Y0:Y1,X0:X1].astype(np.float32),(0,0),1)
T=g(120);tx0,ty0,tx1,ty1=425-X0,600-Y0,482-X0,672-Y0;TP=T[ty0:ty1,tx0:tx1];p=np.array(P120,np.float32)-(X0,Y0);m=np.zeros(T.shape,np.uint8);cv.fillPoly(m,[p.astype(np.int32)],1);m=cv.dilate(m,np.ones((7,7),np.uint8));m[:590-Y0]=0
R={120:P120};cc={}
for rng in (range(119,-1,-1),range(121,240)):
    M=np.eye(2,3,dtype=np.float32)
    for i in rng:
        r=cv.matchTemplate(g(i),TP,cv.TM_CCOEFF_NORMED);_,sc,_,(mx,my)=cv.minMaxLoc(r);A0=np.float32([[1,0,mx-tx0],[0,1,my-ty0]])
        if sc>.5 or 65<=i<=85: M=A0
        if i in (71,74,77): print(i,round(sc,2),mx-tx0,my-ty0)
        try:
            c,M2=cv.findTransformECC(T,g(i),M.copy(),cv.MOTION_EUCLIDEAN if 65<=i<=85 else cv.MOTION_AFFINE,(3,60,1e-5),m,5);M=M2
            if 65<=i<=85 and not 74<=i<=78: c,M=cv.findTransformECC(T,g(i),M.copy(),cv.MOTION_AFFINE,(3,40,1e-5),m,5)
        except cv.error as e: c=-1
        cc[i]=c;R[i]=[(round(float(a)+X0,1),round(float(b)+Y0,1)) for a,b in (p@M[:,:2].T+M[:,2])]
for i in range(65,86):
    if 74<=i<=78: R[i]=[(x-(4 if 26<=j<=32 else 0),y) for j,(x,y) in enumerate(R[i])]
    yc=R[i][32][1];R[i]=[(x,max(y,yc)) for x,y in R[i]]
print('worst',sorted((round(c,3),i) for i,c in cc.items())[:12]);json.dump({str(k):v for k,v in R.items()},open('hand9.json','w'))
z=[]
for i in list(range(64,87))+[90]:
    f=4;v=over(*J[i],(205,)*3)[520:700,370:510];v=cv.resize(v,None,fx=f,fy=f,interpolation=cv.INTER_CUBIC);cv.polylines(v,[((np.array(R[i])-(370,520))*f).astype(np.int32)],True,(255,0,0),1,cv.LINE_AA);cv.putText(v,str(i),(4,20),0,.7,(0,0,200),2);z.append(v)
cv.imwrite('out/x.png',np.vstack([np.hstack(z[j:j+6]) for j in range(0,24,6)]))
