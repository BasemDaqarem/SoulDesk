# paints 'all' entries of touch.py into stored leg maps without building the whole clip again: patchmask.py clip number-of-entries [entries after them]
import sys,struct,glob,touch;from azio import *;from mask import hues,labf
k,m=int(sys.argv[1]),int(sys.argv[2]);e=int(sys.argv[3]) if len(sys.argv)>3 else 0;n_=len(touch.T[k]);L=touch.T[k][n_-e-m:n_-e];S=src(k);assert all(v[2] in('all','keep','leg') for v in L),L
for f in sorted(glob.glob(f'msk/{k:02d}_*.bin')):
    d=open(f,'rb').read();st=os.stat(f);lo,hi,y0=struct.unpack_from('<iii',d);p=12;o=[d[:12]];ch=0
    for i in range(lo,hi):
        ref,a,b=struct.unpack_from('<fii',d,p);p+=12;r=d[p:p+a];n=d[p+a:p+a+b];p+=a+b;z=[v for v in L if v[0]<=i<=v[1]]
        if z:
            r=cv.imdecode(np.frombuffer(r,np.uint8),0).astype(np.float32);n=cv.imdecode(np.frombuffer(n,np.uint8),0)
            for v in z:
                q=np.zeros(r.shape,np.uint8);cv.fillPoly(q,[np.round((np.array(v[3],np.float32)-(0,y0))*8).astype(np.int32)],255,cv.LINE_AA,3);s=cv.GaussianBlur(q.astype(np.float32)/255,(0,0),.7);b_=s>.5
                if v[2]=='leg':
                    c=S[i][0];c=c if c.shape[0]==1152 else cv.resize(c,(768,1152),interpolation=cv.INTER_LINEAR);lab=labf(c[y0:]);hu,cr=hues(lab);a_,l=v[4];s=s*(1/(1+np.exp(-np.clip((hu-a_)/2,-30,30)))/(1+np.exp(-np.clip((lab[...,0]-l)/2,-30,30)))*(cr>7)*(hu<125)).astype(np.float32);b_=s>.5
                if v[2]=='keep': r*=1-s;n[b_]&=255-8-128-4;n[b_]|=1
                else: r=np.maximum(r,255*s);n[b_]&=255-1;n[b_]|=6 if min(u[1] for u in v[3])>785 else 4
            r=cv.imencode('.png',r.clip(0,255).astype(np.uint8),[cv.IMWRITE_PNG_COMPRESSION,2])[1].tobytes();n=cv.imencode('.png',n,[cv.IMWRITE_PNG_COMPRESSION,2])[1].tobytes();ch+=1
        o.append(struct.pack('<fii',ref,len(r),len(n))+r+n)
    if ch: open(f+'.tmp','wb').write(b''.join(o));os.replace(f+'.tmp',f);os.utime(f,(st.st_atime,st.st_mtime))      # the order by time says which file counts
    print(f,ch)
