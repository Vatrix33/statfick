"""sheet.py element out.png cell cols part ...: an element's drawings by themselves, before they are written; each picture in its box, on the stage's colours"""
import sys,math,importlib; sys.dont_write_bytecode=True
sys.path[:0]=["/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b","/tmp/claude-0/s/554588943032/scratchpad/wt/town/engine/Tools/Models/stage-drawings"]
import re
from PIL import Image,ImageDraw
import stage, pattern, spells
S=stage.S; el=sys.argv[1]; mod=importlib.import_module(el); E=getattr(mod,el.upper()); out,cell,cols=sys.argv[2],int(sys.argv[3]),int(sys.argv[4])
own=pattern.drawings(E); parts=sys.argv[5:] or list(own); cells=[]
warm={"strong-help","candles","candles-behind","lights","lantern","wick","wick-lit"}
lies={"seal","ring","gate"}
for n in parts:
    for k,pic in enumerate(own[n]):
        t=(E.help if n in warm else E.harm)|{"hole":E.hole}|(E.spent or {}); sq=.2756*1.3 if n in lies and "FLAT" in __import__("os").environ else 1
        im=Image.new("RGB",(cell*S,cell*S),"#b9d9e6"); q=ImageDraw.Draw(im); q.rectangle((0,cell*S*.6,cell*S,cell*S),fill="#8fb271"); q.rectangle((cell*S*.08,cell*S*.08,cell*S*.92,cell*S*.92),outline="#789")
        f=cell*.84/100; bad=[]
        stage.draw(im,[(t[s["colour"]],[(cell/2+x*f,cell/2+y*f*sq) for x,y in o]) for s in pic for o in stage.flatten(s["outline"])],True,(0,0))
        for s in pic:
            for o in re.findall(r"M[^Z]*Z",s["outline"]):
                c=spells.corners_of(o)
                if spells.crosses(c): bad.append("X"+s["colour"][0])
                m=max(max(abs(x),abs(y)) for x,y in c)
                if m>52: bad.append(f"{s['colour'][0]}{m:.0f}")
        im=im.resize((cell,cell),Image.LANCZOS); ImageDraw.Draw(im).text((3,1),f"{n} {k} {' '.join(bad)}",fill="#a00" if bad else "black"); cells.append(im)
    while len(cells)%cols: cells.append(Image.new("RGB",(cell,cell),"white"))
o=Image.new("RGB",(cell*cols,cell*math.ceil(len(cells)/cols)),"white")
for k,i in enumerate(cells): o.paste(i,(k%cols*cell,k//cols*cell))
o.save(out); print(o.size)
