# mutall.py do|undo|check: the breaks of mut.py and those of A11's own m.py that still fit, behind Mut.N in one build. EDW: another tree than wt/magic (check).
import sys,os,shutil,importlib.util
import mut
from ed import W
S='/tmp/claude-0/s/554588943032/scratchpad/'; K=S+'work-gm7-join/unbroken/'
spec=importlib.util.spec_from_file_location('m',S+'work-gm7-a11/m.py'); m=importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
DR=W+'Tests/Statventure.Game.Tests/MutDriver.cs'; MU=W+'Game/Statventure.Game.Data/Battles/Mut.cs'
ours=[(W+'Game/Statventure.Game.Data/Battles/'+f,a,b) for f,a,b in mut.P]; labels=[w for *_,w in mut.M]
text={}
def get(f):
    if f not in text: text[f]=open(f,encoding='utf-8').read()
    return text[f]
if sys.argv[1]=='undo':
    for root,_,fs in os.walk(K):
        for f in fs: shutil.copy(os.path.join(root,f),W+os.path.relpath(os.path.join(root,f),K))
    for f in (DR,MU):
        if os.path.exists(f): os.remove(f)
    shutil.rmtree(K); print('undone'); sys.exit()
late=[]
for f,a,b in ours:
    assert get(f).count(a)==1,(f,get(f).count(a),a[:120])
    text[f]=get(f).replace(a,b)
gone=[]
import adapted
for l,file,a,n in adapted.of(m.m):
    f=W+file
    if get(f).count(a)!=1: gone.append((get(f).count(a),l,a)); continue
    i=len(labels)+1; labels.append('A11: '+l)
    is_=f'Statventure.Game.Data.Mut.Is({i})'
    n=n.replace('@',is_)
    if file not in (m.S,m.X): n=n.replace('$ ',is_+' ').replace('$)',is_+')')
    text[f]=text[f].replace(a,n.replace('Statventure.Game.Data.Mutant.','Statventure.Game.Data.Mut.'))
print(len(labels),'breaks,',len(mut.M),'of the join;',len(gone),"of A11's don't fit any more:")
for c,l,a in gone: print('  ',c,l,'|',a[:160].replace('\n','/'))
if sys.argv[1]=='do':
    g=W+'Game/Statventure.Game.Data/Battles/Battle.SpellGuards.cs'; k='    // The cast whose hits land now:'; assert text[g].count(k)==1; text[g]=text[g].replace(k,'    WholeSpell? _mutWhole;\n\n'+k)
    assert not os.path.exists(K),'laid already'
    for f,t in text.items():
        o=K+os.path.relpath(f,W); os.makedirs(os.path.dirname(o),exist_ok=True); shutil.copy(f,o); open(f,'w',encoding='utf-8').write(t)
    open(MU,'w').write('namespace Statventure.Game.Data;\n\npublic static class Mut\n{\n    static int _n, _depth;\n    public static int N { get => _n; set => (_n, _depth) = (value, 0); }\n    public static bool Is(int number) => N == number;\n    public static bool Deeper() => ++_depth < 50;\n}\n')
    q=lambda l:'"'+l.replace('\\','').replace('"','')+'"'
    open(DR,'w').write(open(S+'work-gm7-join/MutDriver.cs.txt').read().replace('%LABELS%',', '.join(map(q,labels))))
