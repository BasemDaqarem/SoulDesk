# before and after of finished clips, enlarged without smoothing: zz.py out scale w h clip:frame:x:y ...
import cv2,numpy as np,sys
from azio import *
import os
s,w,h=map(int,sys.argv[2:5]);R=[];MM={}
def full(c,al):
    v=over(c,al,(200,200,200));return v if v.shape[0]==1152 else cv2.resize(v,(768,1152),interpolation=cv2.INTER_CUBIC)
for q in sys.argv[5:]:
    k,i,x,y=map(int,q.split(':'));im,a=src(k)[i];F=Clip(os.environ.get('CHECK_DIR',os.environ.get('TIGHTS_OUT','out'))+'/%02d.az'%k)[i];V=[(im,a),F]
    if os.environ.get('NEW'):      # third picture: the present renderer on the stored leg map
        from write import loadmask,refs,one,cell
        if k not in MM: MM[k]=loadmask(k);MM[k]=(MM[k],refs(MM[k]))
        m,r=MM[k];V.append((one(im,a,m[i][0],cell(m[i][2]),cell(m[i][3]),r[i],(k,i))[0],a))
    v=np.hstack([cv2.resize(full(*c)[y:y+h,x:x+w],(w*s,h*s),interpolation=0) for c in V]);cv2.putText(v,q,(4,14),0,.5,(0,0,255),1);R.append(v)
while len(R)%3:R.append(R[0]*0)
cv2.imwrite(sys.argv[1],np.vstack([np.hstack(R[j:j+3]) for j in range(0,len(R),3)]))
