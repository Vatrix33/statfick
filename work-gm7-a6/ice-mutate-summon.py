"""Single breaks: what the Ice Elemental's tests hold. Run through heavy.sh once. Data first (built tests), then one in the rule that whoever has fallen holds nothing (a build). Each file comes back."""
import os, re, subprocess
from pathlib import Path
S=Path("/tmp/claude-0/s/554588943032/scratchpad"); T=S/"wt/gm7b"; LOG=S/"work-gm7-a6/mut3.log"
R=T/"engine/Assets/Data/data/spells/summon-ice-elemental-ice-summon.json"; C=T/"engine/Game/Statventure.Game.Data/Battles/Battle.Summons.cs"
TESTS="FullyQualifiedName~.BattleSpellSummonsTests"
def run():
    subprocess.run(["bash",str(S/"run1.sh"),str(T),"Statventure.Game.Tests",str(LOG),TESTS]); return LOG.read_text()
def build():
    out=subprocess.run(["bash","-c",f"cd {T}/engine; source Tools/Scripts/env.sh >/dev/null 2>&1; export MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0; dotnet build Tests/Statventure.Game.Tests -v q --nologo"],capture_output=True,text=True).stdout
    return re.findall(r"\d+ Error\(s\)",out)
def one(label,path,old,new,builds=False):
    before=path.read_bytes(); t=path.read_text(); assert t.count(old)==1,(label,t.count(old))
    try:
        path.write_text(t.replace(old,new))
        if builds: print(build(),flush=True)
        log=run()
    finally: path.write_bytes(before)
    print("##",label,"|",re.findall(r"Total tests: \d+",log),"|",sorted(set(re.findall(r"Failed Statventure\.Game\.Tests\.([^\[\n]+)",log))),flush=True)
    for m in re.findall(r"Error Message:\n(.*?)\n\s+Stack Trace",log,re.S): print("   ",m[:300].replace("\n","\n    "),flush=True)
one("three stacks",R,'"stacks": 2','"stacks": 3')
one("its own side",R,'"to": "all-enemies"','"to": "all-allies"')
one("39 %",R,'"chance": 40','"chance": 39')
one("three turns",R,'"turns": 2','"turns": 3')
one("no creature's status",R,'"status": "chilled",\n              "turns": 2','"status": "soaked",\n              "turns": 2')
one("the fallen hold on",C,"CalledWith: not null, Alive: true","CalledWith: not null",builds=True)
print("unbroken:",build(),flush=True); log=run(); print(re.findall(r"(?:Total tests|Passed|Failed): \d+",log)); print("MUTENDED")
