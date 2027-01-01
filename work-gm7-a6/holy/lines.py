# what the survey's tables (6.1) say of each Holy spell
import re,json
E='/tmp/claude-0/s/554588943032/scratchpad/wt/gm7b/engine/'
names=list(json.load(open('heads-holy-before.json')))
out={n:[] for n in names}
on=False
for l in open(E+'Docs/Game/Survey/magic-content.md').read().split('\n'):
    if l.startswith('### '): on=l.startswith('### 6.1')
    if l.startswith('## '): on=False
    if on and l.startswith('| `'):
        c=[x.strip() for x in l.split('|')[1:-1]]
        for m in re.finditer(r"([^(;]+?)( \((([^()]|\([^()]*\))+)\))?(; |$)",c[-1]):
            if m[1].strip() in out: out[m[1].strip()].append(c[0].strip('`')+': '+(m[3] or ''))
for n in names: print(n,'=>',' || '.join(out[n]))
