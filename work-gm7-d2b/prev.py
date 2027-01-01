"""prev.py out.png element what base caster whom t0 t1 step cols [night]: a quick likeness of a spell over a still picture of the stage. what: weak|strong|weakall|strongall|help|helpstrong|call|callstrong|miss|missstrong"""
import sys, math, os
import numpy as np
from PIL import Image, ImageDraw
import stage
from stage import parts, draw, effect, S, FONT
sys.path.insert(0,"/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b/eng/Tools/Models/stage-drawings"); sys.dont_write_bytecode=True
import spells
def come(light, since):
    soft=lambda share:(lambda s:s*s*(3-2*s))(max(0,min(1,share))); since-=light["at"]
    return min(soft(since/light["comes"]),soft((light["lasts"]-since)/light["goes"])) if 0<=since<light["lasts"] else 0
B="/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b/base/"
P={"two":{"player":(163,337,108,1),"enemy-1":(483,337,108,-1)},
   "seven":{"player":(277,328,100,1),"ally-1":(172,250,94,1),"ally-2":(153,412,100,1),"enemy-1":(610,235,92,-1),"enemy-2":(486,282,96,-1),"enemy-3":(628,350,100,-1),"enemy-4":(500,408,106,-1)},
   "ally":{"player":(258,310,98,1),"ally-1":(174,430,104,1),"enemy-1":(545,367,108,-1)}}
out,el,what,base,by,whom=sys.argv[1:7]; t0,t1,st=map(float,sys.argv[7:10]); cols=int(sys.argv[10]); night=len(sys.argv)>11
im=Image.open(B+base+".png").convert("RGB"); mask=Image.open(B+base+"-mask.png"); places=P[base]
kind={"weak":"offensive","strong":"offensive-high","weakall":"offensive-many","strongall":"offensive-many-high","help":"support","helpstrong":"support-high","call":"summon","callstrong":"summon-high","miss":"offensive","missstrong":"offensive-high"}[what]
targets=whom.split(","); T=.4 if "offensive" in kind else .28
play=[(f"cast-{el}-{kind}",by,0,None,None)]
for i,w in enumerate(targets):
    way=.32 if "high" in kind else .257
    if "many" in kind: a=T+i*.06
    if kind=="offensive-many-high": play+=[(f"falls-{el}-{kind}",w,a,a+.34,None),(f"impact-{el}-{kind}",w,a+.34,None,None)]
    elif kind=="offensive-many": play+=[(f"flies-{el}-{kind}",w,T+.07,T+.07+.2+i*.06,.2+i*.06),(f"impact-{el}-{kind}",w,T+.27+i*.06,None,None)]
    elif "offensive" in kind: play+=[(f"flies-{el}-{kind}",w,T,T+way,way),((f"miss" if "miss" in what else "impact")+f"-{el}-{kind}",w,T+way,None,None)]
    else: play+=[(f"impact-{el}-{kind}",w,T+i*.06,None,None)]
def frame(t):
    behind,before=[],[]; lights=[]
    for name,who,a,b,way in play:
        if t<a or b is not None and t>=b: continue
        x,y,m,side=places[who]
        if way:
            x0,y0,m0,s0=places[by]; k=min(1,(t-a)/way); p=(x0-side*.7*m0,y0-1.2*.961*m0); q=(x+side*.3*m,y-1.2*.961*m)
            mm=m0+(m-m0)*k; x,y,m=p[0]+(q[0]-p[0])*k,p[1]+(q[1]-p[1])*k+1.2*.961*mm,mm
        over=[]; parts(name,t-a,(x,y),m,side,over)
        for o in over:(before if o[0]>0 else behind).append(o)
        for p in effect(name)["parts"]:
            if p["$type"].endswith(".light"): lights.append((p,come(p,t-a)))
    base_=np.asarray(im).astype(float); h=base_.shape[0]; gy=next(y for y in range(150,h) if base_[y,-3,1]>base_[y,-3,2]+30)
    share=sum(l["share"]*c for l,c in lights)/max(1,sum(c for _,c in lights)) if lights else 0
    if night:
        top,hz=np.array([0x12,0x18,0x2a]),np.array([0x3d,0x4a,0x68]); base_=base_.copy(); mk=np.asarray(mask)>0
        for y in range(h):
            c=top+(hz-top)*min(1,(y+92-0)/ (0.47*560)) if y<gy else np.array([0x2c,0x3d,0x38]); base_[y][~mk[y]]=c
    if share>0:
        w=[l["share"]*c for l,c in lights]; rgb=lambda s:np.array([int(s[i:i+2],16) for i in (1,3,5)],float)*(.45 if night else 1)
        ab=sum(k*rgb(l["colour"]) for k,(l,_) in zip(w,lights))/sum(w); ho=sum(k*rgb(l["horizon"]) for k,(l,_) in zip(w,lights))/sum(w)
        mk=np.asarray(mask)>0; base_=base_.copy()
        for y in range(h):
            c=ab+(ho-ab)*min(1,(y+92)/(.47*560)) if y<gy else ab; s=share if y<gy else share*.8
            base_[y][~mk[y]]=base_[y][~mk[y]]*(1-s)+c*s
    now=Image.fromarray(base_.astype("uint8")); box=(0,0)
    canvas=now.resize((now.width*S,now.height*S),Image.BILINEAR); figs=canvas.copy()
    for z,polys,ink in sorted(behind,key=lambda o:o[0]): draw(canvas,polys,ink,box)
    if behind: canvas=Image.composite(figs,canvas,mask.resize(canvas.size,Image.BILINEAR))
    for z,polys,ink in sorted(before,key=lambda o:o[0]): draw(canvas,polys,ink,box)
    o=canvas.resize(now.size,Image.LANCZOS); d=ImageDraw.Draw(o); d.text((5,h-26),f"{t:.2f}",fill="black",font=FONT)
    for name,who,a,b_,way in play:                 # the number, about where the battle has it
        if name.startswith("impact") and "summon" not in name and .04<=t-a<.9:
            x,y,m,side=places[who]; d.text((x+.06*m,y-1.98*.961*m-(t-a)*12),"46",fill="white",font=FONT,stroke_width=2,stroke_fill="#201008",anchor="mm")
    return o
ims=[frame(t0+k*st) for k in range(int((t1-t0)/st+1.01))]
box=eval(os.environ.get('CROP','None')); ims=[i.crop(box) for i in ims] if box else ims; w,h=ims[0].size; k=float(os.environ.get("UP","1")); w2,h2=int(w*k),int(h*k); o=Image.new("RGB",(w2*cols,h2*-(-len(ims)//cols)))
for i,f in enumerate(ims): o.paste(f.resize((w2,h2),Image.LANCZOS),(i%cols*w2,i//cols*h2))
o.save(out); print(o.size)
