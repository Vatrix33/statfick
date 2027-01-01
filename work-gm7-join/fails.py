import re,sys
t=open('/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join/%s.log'%sys.argv[1]).read()
for m in re.finditer(r'^  Failed (Statventure\S+.*?)(?=^  (?:Passed|Failed|Skipped) |^\[xUnit|\Z)',t,flags=re.S|re.M):
    ls=[l for l in m.group(1).split('\n') if 'System.Reflection' not in l and 'RuntimeMethod' not in l and 'Collections.Generic' not in l and 'Game.Data.Battles' not in l and l.strip()]
    print('\n'.join(re.sub(r'/tmp/\S*/(Tests|Game)/','',l)[:420] for l in ls[:14])); print('---')
