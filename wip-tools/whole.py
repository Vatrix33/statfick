#!/usr/bin/env python3
"""whole.py game|engine: the whole suite in parts made from the assembly's own list of tests; at the end every class of the list must have run as many tests as it lists."""
import json,os,re,subprocess,sys,threading,time,collections
S='/tmp/claude-0/s/554588943032/scratchpad'; which=sys.argv[1]
wt,proj,ns,lanes={'game':(S+'/wt/trade/engine','Tests/Statventure.Game.Tests','Statventure.Game.Tests',2),'engine':(S+'/wt/c1/engine','Tests/Statventure.Tests','Statventure.Tests',1)}[which]
home=f'{S}/whole-home-{which}'; os.makedirs(home,exist_ok=True); out=f'{S}/whole-{which}'; os.makedirs(out,exist_ok=True)
icd='/usr/share/vulkan/icd.d/lvp_icd.json'
env=dict(os.environ,VK_DRIVER_FILES=icd,VK_ICD_FILENAMES=icd,ALSOFT_DRIVERS='null',XDG_DATA_HOME=home,MSBUILDDISABLENODEREUSE='1',DOTNET_CLI_USE_MSBUILD_SERVER='0')
def sh(cmd,log):
    with open(log,'w') as f: return subprocess.run(['bash','-c',f'cd {wt}; source Tools/Scripts/env.sh >/dev/null 2>&1; {cmd}'],env=env,stdout=f,stderr=subprocess.STDOUT).returncode
def say(*a): print(time.strftime('%T',time.gmtime()),*a,flush=True)
say('commit',subprocess.run(['git','-C',wt,'rev-parse','--short','HEAD'],capture_output=True,text=True).stdout.strip())
if sh(f'nice -n 5 dotnet build {proj} -v quiet -nologo',out+'/build.log'): say('BUILD FAILED'); sys.exit(1)
sh(f'dotnet test {proj} --no-build --list-tests',out+'/list.log')
cls=lambda n: re.sub(r'\(.*','',n.strip()).rsplit('.',1)[0]
listed=collections.Counter(cls(l) for l in open(out+'/list.log',errors='replace') if l.startswith('    '+ns+'.'))
say('listed',sum(listed.values()),'tests in',len(listed),'classes')
if which=='engine':
    groups=collections.defaultdict(list)
    for c in listed: groups[c.split('.')[2]].append(c)
    order=['Render3D','Editor','Animation','Scene','Humanoid','Audio','Ui']
    small=[c for g,l in groups.items() if g not in order for c in l]
    parts=[(g,groups[g]) for g in order]+[('small',small)]
else:
    by={ns+'.'+c:d for d,l in json.load(open(S+'/game-classes.json')).items() for c in l}
    g=collections.defaultdict(list)
    for c in listed: g[by.get(c,'new')].append(c)
    big={'Figures','Screens','new'}
    parts=[('new',g['new'])]+[(f'screens{i}',g['Screens'][i::3]) for i in range(3)]+[(f'figures{i}',g['Figures'][i::3]) for i in range(3)]+[('ui',g['Ui']+g['Icons']+g['EndToEnd'])]+[('rules',[c for d,l in g.items() if d not in big|{'Ui','Icons','EndToEnd'} for c in l])]
    parts=[parts[i] for i in (7,8,0,1,2,3,4,5,6)]
assert sorted(c for _,l in parts for c in l)==sorted(listed),'a class is in no part'
ran=collections.Counter(); failed=[]; lock=threading.Lock(); todo=list(parts)
def lane():
    while True:
        with lock:
            if not todo: return
            name,cl=todo.pop(0)
        t=time.time(); log=f'{out}/{name}.log'; f='|'.join(f'FullyQualifiedName~{c}.' for c in cl)
        sh(f'exec nice -n 5 xvfb-run -a -s "-screen 0 2560x1600x24" dotnet test {proj} --no-build -v quiet -nologo --logger "console;verbosity=normal" --filter "{f}"',log)
        text=open(log,errors='replace').read()
        done=re.findall(r'^\s+(Passed|Failed|Skipped) ('+re.escape(ns)+r'\.[\w.+]+)(.*)',text,re.M)
        fails=sorted({(m+a).split(' [')[0] for s,m,a in done if s=='Failed'})
        with lock:
            for s,m,a in done: ran[m.rsplit('.',1)[0]]+=1
            failed.extend(fails)
        say(name,f'{time.time()-t:.0f}s',' '.join(re.findall(r'(?:Total tests|Passed|Failed): \d+',text)),'ABORTED' if 'aborted' in text else '',fails)
ts=[threading.Thread(target=lane) for _ in range(lanes)]; [t.start() for t in ts]; [t.join() for t in ts]
short=[(c,n,ran[c]) for c,n in listed.items() if ran[c]<n]
say('WHOLE',sum(ran.values()),'ran of',sum(listed.values()),'listed;','fewer than listed:',short,'; failed',len(failed),failed); print('END',flush=True)
