"""Breaks the pattern, Earth, Wind and the files on a copy: spells.py --check must notice each. breakcheck-both.py [folder of the scripts]"""
import os,shutil,subprocess,sys,glob
E="/tmp/claude-0/s/554588943032/scratchpad/wt/town/engine"; C="/tmp/claude-0/s/554588943032/scratchpad/work-gm7-d2b/tmp/copyb"
SRC=sys.argv[1] if len(sys.argv)>1 else E+"/Tools/Models/stage-drawings"
shutil.rmtree(C,ignore_errors=True); os.makedirs(C+"/Tools/Models/stage-drawings"); os.makedirs(C+"/Assets/Data/data/battle")
os.symlink(E+"/Assets/Data/data/battle/stage-drawings",C+"/Assets/Data/data/battle/stage-drawings"); D=C+"/Tools/Models/stage-drawings"
for f in glob.glob(SRC+"/*.py"): shutil.copy(f,D)
S=D+"/samples/data/battle/"; V={**os.environ,"PYTHONDONTWRITEBYTECODE":"1"}
def go(*a): return subprocess.run(["python3",D+"/spells.py",*a],capture_output=True,text=True,env=V)
def run():
    r=go("--check"); return r.returncode,(r.stdout+r.stderr).strip().split("\n")
go(); print("whole",run(),flush=True)
missed=0; count=0
def told(label,want):
    global missed,count
    code,out=run(); hit=[o for o in out if want in o]; ok=code and hit and "Traceback" not in " ".join(out); missed+=not ok; count+=1
    print("noticed " if ok else "MISSED  ",label,"|",(hit or out)[0][:170],len(out),flush=True)
ONLY=os.environ.get('ONLY')
def s(label,file,old,new,want):
    if ONLY and ONLY not in label: return
    src=open(f"{D}/{file}").read()
    if src.count(old)!=1: print("NOT THERE",label,src.count(old)); globals().__setitem__("missed",missed+1); return
    open(f"{D}/{file}","w").write(src.replace(old,new)); go(); told(label,want); open(f"{D}/{file}","w").write(src); go()
def f(label,do,want):
    if ONLY: return
    do(); told(label,want); go()
P="pattern.py"
p=S+"stage-effects/cast-earth-support.json"
f("a file changed",lambda:open(p,"a").write(" "),"not what")
f("a file gone",lambda:os.remove(p),"not what")
f("a file too many",lambda:open(S+"stage-effects/cast-earth-extra.json","w").write("{}"),"not what")
W="earth.py"
s("no ball",W,'found["gather"] =','found["gathers"] =',"nothing shows it")
s("a colour of the table missing",W,'"light": "#efd49c", "dust": "#e4cfa0"}','"light": "#efd49c"}',"has the colours")
s("the slab's core in the body",W,'"slows": 2.3','"slows": -2.4',"behind the body")
s("the rock begins behind the hand",W,'"begins": -.31','"begins": .3',"behind the ball")
s("the slab breaks smaller than it came",W,'"high": {"by": 1.08,','"high": {"by": .6,',"and what came was")
s("the slab hangs below the ground",W,'"stands": 47}','"stands": 36}',"the ground cuts")
s("what is left of a miss falls into the ground",W,'"lowest": 48,','"lowest": 25,',"the ground cuts")
s("a slab at each leaves the square",W,'tilting(-7, 46 + sunk, 27, 43 * up','tilting(-7, 46 + sunk, 27, 130 * up',"leaves the square")
s("dust that crosses itself",W,'(x + wide * .4, foot + 1.4), (x - wide * .4, foot + 1.4)','(x - wide * .4, foot + 1.4), (x + wide * .4, foot + 3)',"crosses itself")
s("the wall in the ground",W,'"place": (0, 0, -.35), "foot": 46}','"place": (0, 0, -.35), "foot": 34}',"the ground cuts")
s("the great gate stands too long",W,'"fingers": {"every": .0615}','"fingers": {"every": .1}',"the next beat begins")
s("blocks that stand before the face",W,'"tongues": {"foot": 47,','"tongues": {"foot": 47, "by": 7,',"are hidden for")
s("the slabs gone too early",W,'measures={','measures={"run": {"rounds": 2}, ',"before the longest way")
s("blocks that are knots of ink",W,'"tongues": {"foot": 47,','"tongues": {"foot": 47, "by": .3,',"a knot of ink")
s("its light like Fire's",W,'light=("#3a220b", "#c08f4a", .74), help','light=("#b4482c", "#f7b96a", .62), help',"their lights are")
s("a drawing too much",W,'found["low"] =','found["spare"] = found["gather"]; found["low"] =',"nothing shows it")
s("an empty picture",W,'found["low"] = [','found["low"] = [[], ',"empty")
print("-- new, Earth",flush=True)
s("a crack in the middle of the slab",W,"stones([tilting(-11, 47, 30, 84, lean, 0, 5.4)]) +","stones([tilting(-11, 47, 30, 84, lean, 0, 5.4)]) + [shape('deep', path([(-10, -8), (-4, 2), (-7, 3), (-1, 14), (-3, 4), (-1, 3), (-6, -7)]))] +","begins at no edge")
s("the great gate's stones are gone as they stand",W,"portal(.46, broken=58), portal(.1, broken=83)]","portal(.46, broken=58)]","still stands")
s("the third stone stays whole to the end",W,"portal(.82, broken=28), portal(.46, broken=58), portal(.1, broken=83)]","portal(1, 0), portal(1, 0), portal(1, 0)]","still stands")
s("the wall is gone as it stands",W,".64, .32, .12)]",".8)]","still stands")
s("the stones round the gate are gone as they stand",W,"piles(.36, before, .66), piles(.17, before, .42)]","piles(.66, before)]","still stands")
s("the slab's pieces are gone while they lie there",W,"(5.7, .87, 12, 3)","(5.7, .7, 15, 5)","still lie there")
s("what missed shrinks on its way",P,'flew |= {"every": PASSES / len(pictures[name]), "grows": 1.0}','flew |= {"every": PASSES / len(pictures[name])}',"shrinks as it goes")
s("what missed goes on larger than it came",P,'round(flew["size"] * own["sheet"], 3)','round(flew["size"] * own["sheet"] * 1.3, 3)',"doesn't go on where")
s("what missed goes on elsewhere",P,'round(at[0] + far[0], 3)','round(at[0] - far[0], 3)',"doesn't go on where")
s("the rock's pieces hang between their pictures",W,'"low": {"every": .04}','"low": {"every": .08}',"hangs in the air")
s("strong at all no stronger than weak",W,'"fallen": {"foot": 48, "by": 1.2,','"fallen": {"foot": 48, "by": .7,',"strong at all covers")
s("its horizon as bright as Fire's",W,'light=("#3a220b", "#c08f4a", .74), help','light=("#4a2e0e", "#deac58", .7), help',"where the sky meets the ground")
s("its help's light like Wind's",W,'help_light=("#80603a", "#ccb68c", .5)','help_light=("#66bd90", "#e0f7d8", .55)',"their help lights are")
W="wind.py"
print("-- Wind",flush=True)
s("light lines without their dark ones",W,'return [shape(dark, *whole)] + ([shape(bright, *lit)] if lit else [])','return [shape(bright, *lit)] if lit else [shape(dark, *whole)]',"nor a dark edge")
s("light lines beside their dark ones",W,"* k - thick * .05) for k in","* k - thick * .9) for k in","nor a dark edge")
s("streaks that nobody shows",P,'"streaks" if "streaks" in pictures','"streaks" if "streeks" in pictures',"nothing shows it")
s("the line thrown that nobody shows",P,'"thrown" if "thrown" in pictures','"thrown" if "throwm" in pictures',"nothing shows it")
s("near halves that nobody shows",P,'if name + "-before" in pictures','if name + "-befor" in pictures',"nothing shows it")
s("a near half nearer and smaller",P,'"place": [*one["place"][:2], z],','"place": [*one["place"][:2], z], "size": one["size"] * .9,',"are torn where")
s("a near half that lies lower",P,'"place": [*one["place"][:2], z],','"place": [one["place"][0], one["place"][1] - .1, z],',"are torn where")
s("near rounds that sway otherwise",W,'stands(high[:6], True, over=(.33, .57), sways=5)','stands(high[:6], True, over=(.33, .57), sways=40)',"are torn where")
s("a rim not joined",W,'"rim": {"joined": True}, ','',"are torn where")
s("gusts round the gate not joined",W,'"curtain": {"joined": True}, ','',"are torn where")
s("a colour of the table missing",W,'"main": "#bfeedd", ','',"has the colours")
s("the crescent goes through the body",W,'"held": -46}','"held": 40}',"behind the body")
s("the whirl begins behind the hand",W,'"begins": -.15','"begins": .5',"behind the ball")
s("the whirl stands smaller than it came",W,'"high": {"foot": 41}','"high": {"foot": 41, "by": .7}',"and what came was")
s("the whirl hangs below the ground",W,'"stands": 39}','"stands": 25}',"the ground cuts")
s("what is left of a miss in the ground",W,'"tongues-beside": {"foot": 46,','"tongues-beside": {"foot": 34,',"the ground cuts")
s("the funnel leaves the square",W,'(225, 72, 18, 21.5, 8, 1, 0, -22)','(225, 104, 18, 21.5, 8, 1, 0, -22)',"leaves the square")
s("a stroke that crosses itself",W,'through(-7, -32, 3, .75)]','through(-14, -30, 3, .8)]',"crosses itself")
s("the eye open too long",W,'measures={"bolt"','measures={"gate": {"every": .1}, "bolt"',"the next beat begins")
s("the lines gone too early",W,'"run": {"by"','"run": {"rounds": 2, "by"',"before the longest way")
s("its light like Water's",W,'light=("#2f6054", "#bde3b5", .62)','light=("#06485c", "#5fb2b4", .62)',"their lights are")
s("its help's light like Basic's",W,'help_light=("#66bd90", "#e0f7d8", .55)','help_light=("#c4c8cf", "#fafafa", .55)',"their help lights are")
s("an empty picture",W,'found["low"] = [','found["low"] = [[], ',"empty")
print("-- new, Wind",flush=True)
s("great feathers behind the number",W,'38 - climbs * t + math.sin','6 - climbs * t + math.sin',"as bright behind it")
s("the whirl stands straight, behind the number",W,'stands(high, over=(.33, .57), sways=5)','stands(high, over=(.98, .99), sways=5)',"as bright behind it")
s("near rounds as high as the face",W,"HIPS = .4","HIPS = .9","before the face")
s("the whirl's head runs ahead",W,"range(7), leans=12, sways=6)","range(7), leans=-26, sways=6)","before the face")
s("the crescent is a man's height at once",W,"parted(10, 20.5, 2, 6.6)","parted(10, 30, 6, 6.6)","and is at once")
s("a missed whirl comes apart far ahead",W,'((24, -34, 1, 1.35)','((-14, -74, 1, 1.35)',"doesn't go on where")
s("by night its ground is Fire's",W,'light=("#2f6054", "#bde3b5", .62)','light=("#27503f", "#bcd9b8", .62)',"by night")
s("a cut strip's edge comes straight back",W,"while len(corners) > 3:","while False:","comes straight back from a corner")
print("missed:",missed,"of",count); shutil.rmtree(C)
