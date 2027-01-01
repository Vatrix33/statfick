import json,re,sys
E='/tmp/claude-0/s/554588943032/scratchpad/wt/gm7b/engine/'
sys.path.insert(0,E+'Tools/Spells')
h=json.load(open('/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a6/holy/heads-holy-before.json'))
def strip(p):
    return p
bad=0
for n,x in h.items():
    r=json.load(open(E+f"Assets/Data/data/spells/{x['id']}.json"))
    head={k:v for k,v in x['spell'].items() if k!='$types'}
    for k,v in head.items():
        if r.get(k)!=v: print('HEAD DIFFERS',n,k); bad+=1
    print('##',n,'|',x.get('rule'))
    for p in r['parts']: print('    ',json.dumps(p,ensure_ascii=False))
    print('     T:',r['description'])
    print('     D:',x['description'])
print('bad',bad)
