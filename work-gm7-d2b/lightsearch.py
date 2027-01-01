import colorsys, itertools, contextlib, io
with contextlib.redirect_stdout(io.StringIO()):
    import lights
from lights import there,far,spells,lab
import math
hexof=lambda c:"#%02x%02x%02x"%tuple(round(v*255) for v in c)
sight=list(spells.SEEN.values())[0]; others=[e.light for e in spells.ELEMENTS if e.name!="earth"]
res=[]
for h in (24,27,30,33):
  for la,sa in itertools.product((.16,.2,.24,.28,.33),(.45,.6,.75)):
    for lh,sh in itertools.product((.5,.58,.66),(.35,.5,.65)):
      for share in (.62,.7,.78):
        l=(hexof(colorsys.hls_to_rgb(h/360,la,sa)),hexof(colorsys.hls_to_rgb((h+6)/360,lh,sh)),share)
        m=min(min(min(v) for v in far(l,o).values()) for o in others)
        if m>=8.3:
            t=there(l); L,a,b=lab(t["sky"],sight); res.append((round(math.hypot(a,b),1),round(L),round(m,1),l,tuple(round(v) for v in t["sky"]),tuple(round(v) for v in t["ground"])))
res.sort(reverse=True)
seen=set()
for r in res:
    k=(r[3][2],r[3][0]); 
    if k in seen: continue
    seen.add(k); print(r)
    if len(seen)>40: break
l=("#40311d","#c4ac88",.62); t=there(l); print("now",lab(t["sky"],sight),t)
