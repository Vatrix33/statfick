import sys,math; sys.dont_write_bytecode=True
sys.path.insert(0,"/tmp/claude-0/s/554588943032/scratchpad/wt/town/engine/Tools/Models/stage-drawings")
import spells
from spells import lab,SEEN,GROUND,SKY,ON_GROUND
def there(light):
    above, horizon, share = ([int(one[i:i + 2], 16) for i in (1, 3, 5)] if isinstance(one, str) else one for one in light)
    turned = lambda from_, to, k: [a + (b - a) * k for a, b in zip(from_, to)]
    return {"ground": turned(GROUND, above, share * ON_GROUND), "sky": turned(SKY, turned(above, horizon, .46), share)}
def far(a,b): 
    a,b=there(a),there(b); return {w:[round(math.dist(lab(a[w],s),lab(b[w],s)),1) for s in SEEN.values()] for w in a}
def show(kind,them):
    for n,l in them.items():
        print(n,l,{w:tuple(round(v) for v in c) for w,c in there(l).items()})
        for e in spells.ELEMENTS:
            f=far(l,getattr(e,kind)); print("    ",e.name,f,"BAD" if min(min(v) for v in f.values())<8 else "")
        print("     day",far(l,(l[0],l[1],0)))
show("light",{"umber":("#5a4426","#cdb58a",.62),"dust":("#7a6236","#e2cd9c",.6),"clay":("#4a3a24","#c9b08a",.62),"loess":("#8a6f3c","#ead9a8",.62)})
show("help_light",{"sand":("#a8854c","#efe0bd",.5),"loam":("#8a6b42","#ecdcb8",.5),"rose":("#b08a6a","#f0e2d0",.5),"dun":("#9a8258","#e6d6b0",.55)})
