"""lookw.py out.png film rate from to(seconds) cols [x0,y0,x1,y1|-] [height] [every]: single pictures of a raw film, each with its seconds"""
import sys,glob
from PIL import Image,ImageDraw,ImageFont
F=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",15)
out,name=sys.argv[1:3]; rate=float(sys.argv[3]); a,b=float(sys.argv[4]),float(sys.argv[5]); cols=int(sys.argv[6])
box=tuple(map(int,sys.argv[7].split(","))) if len(sys.argv)>7 and sys.argv[7]!="-" else None; H=int(sys.argv[8]) if len(sys.argv)>8 else 0; ev=int(sys.argv[9]) if len(sys.argv)>9 else 1
D="/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b/"
ps=sorted(glob.glob(f"{D}raw/{name}/[0-9]*.png")) or sorted(glob.glob(f"{D}small/{name}/[0-9]*.jpg")); ims=[]
for k in range(round(a*rate),min(round(b*rate)+1,len(ps)),ev):
    i=Image.open(ps[k]).convert("RGB")
    if box: i=i.crop(box)
    if H: i=i.resize((round(i.width*H/i.height),H),Image.LANCZOS)
    ImageDraw.Draw(i).text((4,i.height-20),f"{k/rate:.2f}",fill="black",font=F,stroke_width=2,stroke_fill="white"); ims.append(i)
w,h=ims[0].size; o=Image.new("RGB",(w*cols,h*-(-len(ims)//cols)))
for j,i in enumerate(ims): o.paste(i,(j%cols*w,j//cols*h))
o.save(out); print(len(ps),o.size,Image.open(ps[0]).size)
