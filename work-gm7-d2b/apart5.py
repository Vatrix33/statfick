"""The best moments of Fire, Basic, Water, Earth and Wind beside each other and beside what they mustn't be taken for: pictures from the game (raw/<element>-apart), a row for each; below as small as on a phone in colour, red-green blind and without colour."""
import os
src=open("../work-gm7-d1/judge/cvd.py").read().split("A=[")[0]; exec(src)
B="/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"; G,G2,G3=(ImageFont.truetype(B,n) for n in (15,13,20))
OWN=[("offensive","weak, at one"),("offensive-high","strong, at one"),("offensive-many","weak, at all"),("offensive-many-high","strong, at all"),("miss-high","its miss"),("support-high","strong help")]
ROWS=[("Fire","fire",[("status-burning","Burning (status)"),("reaction-wildfire","Wildfire (reaction)"),("reaction-melt","Melt (reaction)"),("masterwork-hellish-rebuke-acts","Hellish Rebuke")]),
      ("Basic","basic",[("status-exposed-3","Exposed, three times"),("guard","Guard (a barrier)"),("status-chilled-3","Chilled, three times"),("status-frozen","Frozen (status)")]),
      ("Water","water",[("status-soaked","Soaked (status)"),("reaction-steam","Steam (reaction)"),("reaction-flash-freeze","Flash Freeze"),("status-frozen","Frozen (status)")]),
      ("Earth","earth",[("status-cracked-3","Cracked, three times"),("reaction-topple","Topple (reaction)"),("guard","Guard (a barrier)"),("masterwork-jackhammer","Jackhammer")]),
      ("Wind","wind",[("status-off-balance","Off balance (status)"),("miss","a miss: the swish"),("hit","a weapon's cut"),("reaction-wildfire","Wildfire (reaction)")])]
W_,H_=320,406; k=.62; w,h=round(W_*k),round(H_*k); small=118; sw=round(W_*small/H_); gap=26; N=10
W=w*N+gap; o=Image.new("RGB",(W,5*(h+46)+5*(small+4)+90),"#1c1712"); d=ImageDraw.Draw(o)
sets=[]
for r,(name,e,others) in enumerate(ROWS):
    y=r*(h+46); them=[Image.open(f"raw/{e}-apart/"+(f"miss-{e}-offensive-many-high.png" if n=="miss-high" else f"impact-{e}-{n}.png")).convert("RGB") for n,_ in OWN]+[Image.open(f"raw/{e}-apart/{n}.png").convert("RGB") for n,_ in others]; sets.append(them)
    d.text((6,y+2),name,fill="#f3e6c4",font=G3); d.text((6*w+gap+6,y+5),"not to be taken for",fill="#c9b892",font=G)
    for j,(i,t) in enumerate(zip(them,[t for _,t in OWN]+[t for _,t in others])):
        x=j*w+(gap if j>5 else 0); d.text((x+6,y+26),t,fill="#f3e6c4",font=G2); o.paste(i.resize((w-2,h),Image.LANCZOS),(x,y+44))
top=5*(h+46)+8; wide=W//3
for b,(t,f) in enumerate((("as small as on a phone",lambda i:i),("red-green blind",lambda i:sim(i,D)),("without colour",lambda i:i.convert("L").convert("RGB")))):
    x0=b*wide; d.text((x0+6,top),t,fill="#f3e6c4",font=G); s=(wide-10)//10; sh=round(H_*(s-2)/W_)
    for r,them in enumerate(sets):
        for j,i in enumerate(them): o.paste(f(i.resize((s-2,sh),Image.LANCZOS)),(x0+j*s+(6 if j>5 else 0),top+22+r*(sh+4)))
o=o.crop((0,0,W,top+22+5*(sh+4)+4)); o.save("films/apart.png",optimize=True); print(o.size,os.path.getsize("films/apart.png")//1024,"kB")
