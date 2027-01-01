import os
W=os.environ.get('EDW','/tmp/claude-0/s/554588943032/scratchpad/wt/magic/engine/')
B=W+'Game/Statventure.Game.Data/Battles/'
T=W+'Tests/Statventure.Game.Tests/'
def edit(path,*pairs):
    s=open(path,encoding='utf-8').read()
    for a,b in pairs:
        assert s.count(a)==1,(path,s.count(a),a[:150])
        s=s.replace(a,b)
    open(path,'w',encoding='utf-8').write(s)
