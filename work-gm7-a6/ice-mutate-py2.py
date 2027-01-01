"""Breaks what Ice added to the spells' scripts, in a copy beside them, and looks whether --self-test and --check notice."""
import shutil, subprocess
from pathlib import Path
T=Path("/tmp/claude-0/s/554588943032/scratchpad/wt/gm7b/engine/Tools/Spells"); C=T.parent/"SpellsMutatedIce"
def run(*a):
    r=subprocess.run(["python3","-B",str(C/a[0]),*a[1:]],capture_output=True,text=True); return r.returncode,r.stdout+r.stderr
M=[("unbroken","whole.py","",""),
 ("without 'to be'","patterns.py",'chance to (?:be )?','chance to '),
 ("any order in the bracket","patterns.py",r'(?: {_WHOM})? \({_STACKS}, {_TURNS}\)"',r'(?: {_WHOM})? \([^()]*?{_STACKS}?[^()]*\)"'),
]
try:
    for label,f,old,new in M:
        shutil.rmtree(C,ignore_errors=True); shutil.copytree(T,C)
        s=(C/f).read_text(); assert not old or s.count(old)==1,(label,s.count(old)); (C/f).write_text(s.replace(old,new) if old else s)
        for a in (["self_test.py"],["make.py","--check"]):
            code,out=run(*a); bad=[l for l in out.splitlines() if l.startswith("FAILED")] or out.strip().splitlines()[-1:]
            print(label,"|",a[0],code,"|"," // ".join(bad)[:400])
finally: shutil.rmtree(C,ignore_errors=True)
