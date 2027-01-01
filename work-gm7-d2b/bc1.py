"""Breaks the pattern, an element and the files on a copy: spells.py --check must notice each."""
import os,shutil,subprocess
E="/tmp/claude-0/s/554588943032/scratchpad/wt/town/engine"; C="/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b/tmp/copye1"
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
W="earth.py"; P="pattern.py"
s("blocks that stand before the face",W,'"tongues": {"foot": 47}','"tongues": {"foot": 47, "by": 7}',"are hidden for")
print("missed:",missed); shutil.rmtree(C)
