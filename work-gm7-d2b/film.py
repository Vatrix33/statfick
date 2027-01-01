"""PNG frames to AVIF films: film.py <name> ... (each a folder in raw/), into films/. Side by side: film.py a+b=out"""
import sys,os,glob
from PIL import Image, ImageDraw, ImageFont
F=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",17)
WORDS={"20-sign-quiet":"the ring alone (recommended)","20-sign-flames":"flames stand on it","21-high-other-shape":"another shape (recommended)","21-high-larger":"the low one, larger",
       "22-light-none":"no light over the stage (recommended)","22-light-warm":"sky and ground turn warm","23-help-raised":"raised (recommended)","23-help-thrown":"thrown at the foe"}
NEAR=(410,22,1220,508)
def frames(n):
    near=n.endswith("@near"); ps=sorted(glob.glob(f"raw/{n.removesuffix('@near')}/*.png"))[4 if "-call" in n else 0:]; them=[Image.open(p).convert("RGB") for p in ps]
    return [i.crop(NEAR) for i in them] if near else them
for a in sys.argv[1:]:
    pair,out=(a.split("=")+[a])[:2]; names=pair.split("+"); sets=[frames(n) for n in names]
    count=min(map(len,sets)); sets=[s[:count] for s in sets]
    if len(sets)>1:
        ims=[]
        for them in zip(*sets):
            w,h=them[0].size; o=Image.new("RGB",(w,(h+24)*2-0),"#1c1712")
            for k,(i,n) in enumerate(zip(them,names)):
                o.paste(i,(0,k*(h+24)+24)); ImageDraw.Draw(o).text((8,k*(h+24)+2),WORDS[n],fill="#f3e6c4",font=F)
            ims.append(o)
    else: ims=sets[0]
    # The last picture is held, so that a film is seen to begin again.
    times=[33 if k%3 else 34 for k in range(count)]; times[-1]=max(700,3100-sum(times[:-1]))
    ims[0].save(f"films/{out}.avif",save_all=True,append_images=ims[1:],duration=times,loop=0,quality=72,speed=5)
    print(out,count,ims[0].size,os.path.getsize(f"films/{out}.avif")//1024,"kB",round(sum(times)/1000,1),"s")
