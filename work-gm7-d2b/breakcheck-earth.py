"""Breaks the pattern, an element and the files on a copy: spells.py --check must notice each."""
import os,shutil,subprocess
E="/tmp/claude-0/s/554588943032/scratchpad/wt/town/engine"; C="/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b/tmp/copye"
shutil.rmtree(C,ignore_errors=True); os.makedirs(C+"/Tools/Models"); os.makedirs(C+"/Assets/Data/data/battle")
os.symlink(E+"/Assets/Data/data/battle/stage-drawings",C+"/Assets/Data/data/battle/stage-drawings")
shutil.copytree(E+"/Tools/Models/stage-drawings",C+"/Tools/Models/stage-drawings",ignore=shutil.ignore_patterns("__pycache__")); D=C+"/Tools/Models/stage-drawings"
S=D+"/samples/data/battle/"; V={**os.environ,"PYTHONDONTWRITEBYTECODE":"1"}
def go(*a): return subprocess.run(["python3",D+"/spells.py",*a],capture_output=True,text=True,env=V)
def run():
    r=go("--check"); return r.returncode,(r.stdout+r.stderr).strip().split("\n")
print("whole",run())
missed=0
def told(label,want):
    global missed
    code,out=run(); hit=[o for o in out if want in o]; ok=code and hit and "Traceback" not in " ".join(out); missed+=not ok
    print("noticed " if ok else "MISSED  ",label,"|",(hit or out)[0][:150],len(out))
def s(label,file,old,new,want):
    src=open(f"{D}/{file}").read(); assert src.count(old)==1,(label,src.count(old))
    open(f"{D}/{file}","w").write(src.replace(old,new)); go(); told(label,want); open(f"{D}/{file}","w").write(src); go()
def f(label,do,want): do(); told(label,want); go()

p=S+"stage-effects/cast-earth-support.json"
f("a file changed",lambda:open(p,"a").write(" "),"not what")
f("a file gone",lambda:os.remove(p),"not what")
f("a file too many",lambda:open(S+"stage-effects/cast-earth-extra.json","w").write("{}"),"not what")
W="earth.py"; P="pattern.py"
s("no ball",W,'found["gather"] =','found["gathers"] =',"nothing shows it")
s("a colour of the table missing",W,'"light": "#efd49c", "dust": "#e4cfa0"}','"light": "#efd49c"}',"has the colours")
s("the slab's core in the body",W,'"slows": 2.3','"slows": -2.4',"behind the body")
s("the rock begins behind the hand",W,'"begins": -.31','"begins": .3',"behind the ball")
s("the slab breaks smaller than it came",W,'"high": {"by": 1.08,','"high": {"by": .6,',"and what came was")
s("the slab hangs below the ground",W,'"stands": 47}','"stands": 36}',"the ground cuts")
s("a missed slab sinks into the ground",P,'* flew["size"] * .6 /','* flew["size"] * 1.8 /',"the ground cuts")
s("what is left of a miss falls into the ground",W,'"lowest": 47}','"lowest": 25}',"the ground cuts")
s("a slab at each leaves the square",W,'tilting(1, 46, 30, 66 * up','tilting(1, 46, 30, 110 * up',"leaves the square")
s("dust that crosses itself",W,'(x + wide * .4, foot + 1.4), (x - wide * .4, foot + 1.4)','(x - wide * .4, foot + 1.4), (x + wide * .4, foot + 3)',"crosses itself")
s("the wall in the ground",W,'"place": (0, 0, -.35), "foot": 46}','"place": (0, 0, -.35), "foot": 34}',"the ground cuts")
s("the great gate stands too long",W,'measures={','measures={"fingers": {"every": .1}, ',"the next beat begins")
s("blocks that stand before the face",W,'"tongues": {"foot": 47}','"tongues": {"foot": 47, "by": 7}',"are hidden for")
s("the slabs gone too early",W,'measures={','measures={"run": {"rounds": 2}, ',"before the longest way")
s("blocks that are knots of ink",W,'"tongues": {"foot": 47}','"tongues": {"foot": 47, "by": .3}',"a knot of ink")
s("small stones of three faces",W,'for i, (x, y, r) in enumerate(clods)], 1) + stones([stone(-24, 0, 22, -turn, 0)])','for i, (x, y, r) in enumerate(clods)], 3) + stones([stone(-24, 0, 22, -turn, 0)])',"ink alone")
s("its light like Fire's",W,'light=("#4a2e0e", "#deac58", .7)','light=("#b4482c", "#f7b96a", .62)',"their lights are")
s("a drawing too much",W,'found["low"] =','found["spare"] = found["gather"]; found["low"] =',"nothing shows it")
s("an empty picture",W,'found["low"] = [','found["low"] = [[], ',"empty")
print("missed:",missed); shutil.rmtree(C)
