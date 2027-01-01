# One part of end_to_end.py on a build of this tree (not a package).
import os, shutil, sys
S='/tmp/claude-0/s/554588943032/scratchpad'; W=S+'/work-gm6-save'
sys.path.insert(0,S+'/wt/c1/engine/Tools/Packaging')
import end_to_end as e
run=W+'/e2e/run'; shutil.rmtree(run,ignore_errors=True); os.makedirs(run)
f=e.Flow(run,'dev')
p=e.Programs(f,run,W+'/game',S+'/none'); p.game=W+'/game/Statventure.Game'
getattr(e,sys.argv[1])(f,p)
print('CHECKS', len(f.results), 'ok', sum(1 for n,ok in f.results if ok))
print([n for n,ok in f.results if not ok])
