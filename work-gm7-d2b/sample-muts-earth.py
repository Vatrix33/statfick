"""sample-muts-water.py: breaks one of Earth's sample files after another (each put back), and runs the test that reads them; no build is needed"""
import json,os,sys
sys.path.insert(0,"/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b")
from batch_env import E,sh
S=E+"/Tools/Models/stage-drawings/samples/data/battle/stage-effects/"
def part(r,kind=None,drawing=None): return next(p for p in r["parts"] if (kind is None or p["$type"].endswith(kind)) and (drawing is None or p.get("drawing")==drawing))
def light(r): part(r,"light")["lasts"]=1.1
def gate(r): part(r,drawing="earth-gate")["every"]=.12
def miss(r): part(r)["place"][0]=.9
def fall(r): part(r)["place"][0]=1.2
def other(r): part(r)["drawing"]="earth-nothing"
C=[("the caster's light goes too early","cast-earth-offensive-high",light),("the gate stays open","impact-earth-summon",gate),("a miss begins elsewhere","miss-earth-offensive-many",miss),
   ("a fall strikes elsewhere","miss-earth-offensive-many-high",fall),("a drawing that isn't there","impact-earth-support",other),("a moment is gone","flies-earth-offensive",None)]
def run():
    o=sh("xvfb-run -a -s '-screen 0 2560x1600x24 -noreset' dotnet test Tests/Statventure.Game.Tests --no-build --logger 'console;verbosity=normal' --filter 'FullyQualifiedName~SpellSampleRecordTests'")
    return [l.strip()[:170] for l in o.split("\n") if l.startswith("  Failed ")],[l.strip() for l in o.split("\n") if l.strip().startswith(("Total tests","Passed:","Failed:"))]
print("whole |",run(),flush=True)
for label,name,do in C:
    p=S+name+".json"; s=open(p,"rb").read()
    try:
        if do: r=json.loads(s); do(r); open(p,"w").write(json.dumps(r,indent=2))
        else: os.remove(p)
        f,n=run()
    finally: open(p,"wb").write(s)
    print(label,"|",f or "SURVIVED",n,flush=True)
print("SAMPLESDONE")
