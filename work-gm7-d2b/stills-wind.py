"""stills-wind.py: films/wind-stills.png, each film of Wind's at one moment (seconds), with its words"""
import glob,os
from PIL import Image, ImageDraw, ImageFont
F=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",15)
A=[("weak-one",.55,"weak, at one: a thin crescent"),("weak-one",.78,"it parts, its lines run on"),("strong-one",.57,"strong, at one: a whirl comes along the ground"),("strong-one",.95,"it stands round the body"),
   ("weak-all",.62,"weak, at all: long level lines"),("strong-all",.74,"strong, at all: whirls come down"),("strong-all",1.02,"and stand over each"),("strong-night",.95,"by night"),
   ("help-weak",.58,"a help, weak: feathers about the feet"),("help-strong",.65,"a help, strong: great ones circle"),("call-weak",.6,"a call, weak: the eye of a storm"),("call-strong",.8,"a call, strong: a whirl that opens upward"),
   ("weak-misses",.7,"a miss, weak: it goes past"),("weak-misses",.9,"and runs on"),("strong-misses",.77,"a miss, strong: it comes apart"),("strong-misses",.97,"and runs on behind")]
W=480; H=300; C=4; o=Image.new("RGB",(W*C,(H+24)*-(-len(A)//C)),"#1c1712")
for k,(n,t,w) in enumerate(A):
    f=Image.open(f"films/wind-{n}.avif"); f.seek(min(f.n_frames-1,round((t+.1)*30)-(4 if "call" in n else 0))); i=f.convert("RGB"); i.thumbnail((W,H),Image.LANCZOS)
    x,y=k%C*W,k//C*(H+24); ImageDraw.Draw(o).text((x+6,y+3),w,fill="#f3e6c4",font=F); o.paste(i,(x+(W-i.width)//2,y+24))
o.save("films/wind-stills.png",optimize=True); print(o.size,os.path.getsize("films/wind-stills.png")//1024,"kB")
