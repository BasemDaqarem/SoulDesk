# python batch.py workers clips... : all mask chunks in parallel
import sys,subprocess,os,time;from concurrent.futures import ThreadPoolExecutor;from azio import *;import hands
w=int(sys.argv[1]);J=[]
for k in map(int,sys.argv[2:]):
    n=src(k).n;q=max(1,round(n/(160 if k not in hands.R else 500)));e=[round(n*j/q) for j in range(q+1)];J+=[(k,e[j],e[j+1]) for j in range(q)]
def go(j):
    r=subprocess.run([sys.executable,'run.py',*map(str,j)],capture_output=True,text=True);print(r.stdout.strip() or r.stderr[-600:],flush=True)
t=time.time()
with ThreadPoolExecutor(w) as ex:list(ex.map(go,J))
print('all',round(time.time()-t))
