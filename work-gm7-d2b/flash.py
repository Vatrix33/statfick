"""flash.py [film ...]: counts flashes in the raw films as WCAG 2.3.1 does: a flash is a pair of opposite changes of a point's relative luminance by .1 or more, the darker side under .8.
Says for each film the largest share of the stage that flashes more than three times in one second, and the most flashes any fair-sized part (1 in 100 of the picture) has."""
import sys, os, glob, numpy as np
from PIL import Image
step=int(os.environ.get("STEP","3")); rate=60/step
def lum(p):
    a=np.asarray(Image.open(p).convert("RGB").resize((200,125),Image.BOX)).astype(np.float32)/255
    a=np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4); return a@np.array([.2126,.7152,.0722],np.float32)
for film in sys.argv[1:] or sorted(os.listdir("raw")):
    ps=sorted(glob.glob(f"raw/{film}/[0-9]*.png"))
    if len(ps)<5: continue
    L=np.stack([lum(p) for p in ps]); n,h,w=L.shape
    ext=L[0].copy(); way=np.zeros((h,w),int); turns=np.zeros((n,h,w),bool)   # the last extreme, which way it goes, and where it turned by .1
    for t in range(1,n):
        d=L[t]-ext; low=np.minimum(L[t],ext)<.8
        up=(d>=.1)&low&(way<=0); down=(d<=-.1)&low&(way>=0)
        turns[t]=up|down; way=np.where(up,1,np.where(down,-1,way))
        ext=np.where(up|down,L[t],np.where(way>0,np.maximum(ext,L[t]),np.where(way<0,np.minimum(ext,L[t]),ext)))
    c=np.cumsum(turns,0); k=int(rate); win=np.stack([c[t]-(c[t-k] if t>=k else 0) for t in range(n)])/2
    over=(win>3).mean((1,2)).max(); most=np.sort(win.reshape(n,-1),1)[:,-h*w//100].max()
    print(f"{film:28s} {n:3d} pictures  more than 3 a second: {over*100:.2f} % of the picture   a hundredth of it flashes {most:.1f} times at most")
