"""Breaks the pattern, an element and the files on a copy: spells.py --check must notice each."""
import os,shutil,subprocess
E="/tmp/claude-0/s/554588943032/scratchpad/wt/town/engine"; C="/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b/tmp/copyw"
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

p=S+"stage-effects/cast-wind-support.json"
f("a file changed",lambda:open(p,"a").write(" "),"not what")
f("a file gone",lambda:os.remove(p),"not what")
f("a file too many",lambda:open(S+"stage-effects/cast-wind-extra.json","w").write("{}"),"not what")
W="wind.py"; P="pattern.py"
s("light lines without their dark ones",W,'return [shape(dark, *whole)] + ([shape(bright, *lit)] if lit else [])','return [shape(bright, *lit)] if lit else [shape(dark, *whole)]',"nor a dark edge")
s("light lines beside their dark ones",W,"* k - thick * .05) for k in","* k - thick * .9) for k in","nor a dark edge")
s("streaks that nobody shows",P,'"streaks" if "streaks" in pictures','"streaks" if "streeks" in pictures',"nothing shows it")
s("the line thrown that nobody shows",P,'"thrown" if "thrown" in pictures','"thrown" if "throwm" in pictures',"nothing shows it")
s("near halves that nobody shows",P,'if name + "-before" in pictures','if name + "-befor" in pictures',"nothing shows it")
s("a near half nearer and smaller",P,'"place": [*one["place"][:2], z],','"place": [*one["place"][:2], z], "size": one["size"] * .9,',"are torn where")
s("a near half that lies lower",P,'"place": [*one["place"][:2], z],','"place": [one["place"][0], one["place"][1] - .1, z],',"are torn where")
s("near rounds that sway otherwise",W,'stands(high[:6], True, leans=-7, sways=15)','stands(high[:6], True, leans=-7, sways=9)',"are torn where")
s("a rim not joined",W,'"rim": {"joined": True}, ','',"are torn where")
s("gusts round the gate not joined",W,'"curtain": {"joined": True}, ','',"are torn where")
s("a colour of the table missing",W,'"main": "#bfeedd", ','',"has the colours")
s("the crescent goes through the body",W,'"held": -46}','"held": 40}',"behind the body")
s("the whirl begins behind the hand",W,'"begins": -.15','"begins": .5',"behind the ball")
s("the whirl stands smaller than it came",W,'"high": {"foot": 41}','"high": {"foot": 41, "by": .7}',"and what came was")
s("the whirl hangs below the ground",W,'"stands": 39}','"stands": 25}',"the ground cuts")
s("the near rounds stay before the face",W,'"every": .065, "place": (0, 1.324','"every": .11, "place": (0, 1.324',"are hidden for")
s("what is left of a miss in the ground",W,'"tongues-beside": {"foot": 46,','"tongues-beside": {"foot": 34,',"the ground cuts")
s("the funnel leaves the square",W,'(225, 84, 18, 40, 8, 1, 0)','(225, 100, 18, 40, 8, 1, 0)',"leaves the square")
s("a stroke that crosses itself",W,'through(-6, -32, 3, .75)]','through(-14, -30, 3, .8)]',"crosses itself")
s("great feathers before the face",W,'42 - climbs * t + math.sin','28 - climbs * t + math.sin',"are hidden for")
s("the eye open too long",W,'measures={"bolt"','measures={"gate": {"every": .1}, "bolt"',"the next beat begins")
s("the lines gone too early",W,'"run": {"by"','"run": {"rounds": 2, "by"',"before the longest way")
s("its light like Water's",W,'light=("#27503f", "#bcd9b8", .62)','light=("#06485c", "#5fb2b4", .62)',"their lights are")
s("its help's light like Basic's",W,'help_light=("#66bd90", "#e0f7d8", .55)','help_light=("#c4c8cf", "#fafafa", .55)',"their help lights are")
s("a drawing too much",W,'found["low"] =','found["spare"] = found["gather"]; found["low"] =',"nothing shows it")
s("an empty picture",W,'found["low"] = [','found["low"] = [[], ',"empty")
print("missed:",missed); shutil.rmtree(C)
