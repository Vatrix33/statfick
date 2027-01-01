"""Breaks what Ice added to the spells' scripts, in a copy beside them, and looks whether --self-test and --check notice."""
import shutil, subprocess
from pathlib import Path
T=Path("/tmp/claude-0/s/554588943032/scratchpad/wt/gm7b/engine/Tools/Spells"); C=T.parent/"SpellsMutatedIce"
def run(*a):
    r=subprocess.run(["python3","-B",str(C/a[0]),*a[1:]],capture_output=True,text=True); return r.returncode,r.stdout+r.stderr
M=[("unbroken","whole.py","",""),
 ("the second more is the first","whole.py",'[name.endswith("2")]','[0]'),
 ("the first more is the second","whole.py",'[name.endswith("2")]','[1]'),
 ("a second more that isn't there is the first","whole.py",'{}, {}][name.endswith("2")]','*(part.get("more") or []), {}][name.endswith("2")]'),
 ("turns before stacks in a bracket","patterns.py",r'(?: {_WHOM})? \({_STACKS}, {_TURNS}\)"',r'(?: {_WHOM})? \((?:{_TURNS}, {_STACKS}|{_STACKS}, {_TURNS})\)"'),
]
try:
    for label,f,old,new in M:
        shutil.rmtree(C,ignore_errors=True); shutil.copytree(T,C)
        s=(C/f).read_text(); assert not old or s.count(old)==1,(label,s.count(old)); (C/f).write_text(s.replace(old,new) if old else s)
        for a in (["self_test.py"],["make.py","--check"]):
            code,out=run(*a); bad=[l for l in out.splitlines() if l.startswith("FAILED")] or out.strip().splitlines()[-1:]
            print(label,"|",a[0],code,"|"," // ".join(bad)[:400])
finally: shutil.rmtree(C,ignore_errors=True)
