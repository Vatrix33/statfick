# The battle left and opened again on the packaged-like game: two pictures of its page to be compared by eye.
import os, shutil, sys
S='/tmp/claude-0/s/554588943032/scratchpad'; W=S+'/work-gm6-save'
sys.path.insert(0,S+'/wt/c1/engine/Tools/Packaging')
import end_to_end as e
run=W+'/e2e/again'; shutil.rmtree(run,ignore_errors=True); os.makedirs(run)
f=e.Flow(run,'dev')
p=e.Programs(f,run,W+'/game',S+'/none'); p.game=W+'/game/Statventure.Game'
h=e.Heroes(f,p,"again-player")
steps=e.name_steps("Battle Hero")+['click=.races-strip-item[data-race="human"]',"click=#races-choose","click=#maker-begin"]
h.run("made",["--run","new-character"]+e.do(*steps))
h.settings(devMode=True, zoomLevel=-2, battleSpeed="normal", battlePace="fast")
steps=["click=#combat-open-button"]+["key=ArrowDown"]*4+["key=Tab","key=Control+a","type=3","click=#combat-start",'click=[data-action="guard"]']
log=h.run("again one",["--run","continue"]+e.do(*steps)); print("\n".join(l for l in log.splitlines() if "[Game]" in l or "[Battle]" in l or "[Session]" in l))
log=h.run("again two",["--run","continue"]); print("\n".join(e.messages(log,"Battle")+e.messages(log,"Session")))
print([n for n,ok in f.results if not ok])
