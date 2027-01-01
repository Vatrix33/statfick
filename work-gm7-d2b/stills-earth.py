"""stills-earth.py: films/earth-stills.png, each film of Earth's at one moment (seconds), with its words"""
import glob,os
from PIL import Image, ImageDraw, ImageFont
F=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",15)
A=[("weak-one",.55,"weak, at one: a thrown rock"),("weak-one",.74,"it breaks and is thrown on past"),("strong-one",.66,"strong, at one: a slab out of the ground"),("strong-one",.83,"it falls over the body and breaks"),
   ("weak-all",.8,"weak, at all: slabs break out at each"),("strong-all",.74,"strong, at all: boulders fall"),("strong-all",.96,"and break"),("strong-night",.83,"by night"),
   ("help-weak",.6,"a help, weak: stones about the feet"),("help-strong",.65,"a help, strong: a low wall"),("call-weak",.65,"a call, weak: a shaft in the ground"),("call-strong",.68,"a call, strong: three standing stones"),
   ("weak-misses",.87,"a miss, weak: it lands behind"),("weak-misses",1.0,"and lies there"),("strong-misses",.97,"a miss, strong: it falls over behind"),("call-strong",.82,"the call's third stone breaks")]
W=480; H=300; C=4; o=Image.new("RGB",(W*C,(H+24)*-(-len(A)//C)),"#1c1712")
for k,(n,t,w) in enumerate(A):
    f=Image.open(f"films/earth-{n}.avif"); f.seek(min(f.n_frames-1,round((t+.1)*30)-(4 if "call" in n else 0))); i=f.convert("RGB"); i.thumbnail((W,H),Image.LANCZOS)
    x,y=k%C*W,k//C*(H+24); ImageDraw.Draw(o).text((x+6,y+3),w,fill="#f3e6c4",font=F); o.paste(i,(x+(W-i.width)//2,y+24))
o.save("films/earth-stills.png",optimize=True); print(o.size,os.path.getsize("films/earth-stills.png")//1024,"kB")
