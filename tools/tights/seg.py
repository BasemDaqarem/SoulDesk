import sys,os,time,onnxruntime as ort;from azio import *
from concurrent.futures import ThreadPoolExecutor
NAMES='bg hat hair glasses upper skirt pants dress belt lshoe rshoe face lleg rleg larm rarm bag scarf'.split()
GROUP=dict(leg=[12,13],shoe=[9,10],arm=[14,15,11],cloth=[4,5,6,7,8,17],rest=[0,1,2,3,16])
def sess(dml=True):
    o=ort.SessionOptions();o.log_severity_level=3
    if dml:o.enable_mem_pattern=False
    return ort.InferenceSession('model/seg.onnx',o,providers=['DmlExecutionProvider'] if dml else ['CPUExecutionProvider'])
M=np.array([.485,.456,.406],np.float32);D=np.array([.229,.224,.225],np.float32)
def prep(im,size):
    x=cv.resize(im,(size,size),interpolation=cv.INTER_AREA if im.shape[0]>size else cv.INTER_LINEAR)[...,::-1].astype(np.float32)/255
    return ((x-M)/D).transpose(2,0,1)
def views(a):
    """boxes (x0,y0,x1,y1): whole figure and its lower part, square"""
    g=a>128;ys=np.where(g.any(1))[0];xs=np.where(g.any(0))[0];h,w=a.shape
    if ys.size==0:return [(0,0,h,h)]*2
    out=[]
    for f in (0,.45):
        y0=ys[0]+f*(ys[-1]-ys[0]);y1=ys[-1];z=g[int(y0):int(y1)+1];x=np.where(z.any(0))[0]
        s=max(y1-y0,x[-1]-x[0])*1.08;cx=(x[0]+x[-1])/2;cy=(y0+y1)/2;out.append(tuple(int(round(v)) for v in (cx-s/2,cy-s/2,cx+s/2,cy+s/2)))
    return out
def cut(im,b):
    x0,y0,x1,y1=b;h,w=im.shape[:2];p=max(0,-x0,-y0,x1-w,y1-h)
    if p:im=cv.copyMakeBorder(im,p,p,p,p,cv.BORDER_CONSTANT,value=(200,200,200))
    return im[y0+p:y1+p,x0+p:x1+p]
def soft(l):
    l=l-l.max(0);e=np.exp(l);return e/e.sum(0)
