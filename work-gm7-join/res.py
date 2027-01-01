# res.py: replaces the conflict blocks of a file, in order, by given texts. Use: from res import solve
import re
R='/tmp/claude-0/s/554588943032/scratchpad/wt/magic/engine/'
def blocks(path):
    t=open(R+path,encoding='utf-8').read()
    return re.findall(r'<<<<<<< ours\n(.*?)\|\|\|\|\|\|\| base\n(.*?)=======\n(.*?)>>>>>>> theirs\n',t,flags=re.S)
def solve(path,*texts):
    t=open(R+path,encoding='utf-8').read()
    it=iter(texts); n=0
    def rep(m):
        nonlocal n; n+=1
        x=next(it)
        o,b,h=m.group(1),m.group(2),m.group(3)
        return x(o,b,h) if callable(x) else x
    t=re.sub(r'<<<<<<< ours\n(.*?)\|\|\|\|\|\|\| base\n(.*?)=======\n(.*?)>>>>>>> theirs\n',rep,t,flags=re.S)
    assert n==len(texts),(path,n,len(texts))
    assert '<<<<<<<' not in t and '>>>>>>>' not in t
    open(R+path,'w',encoding='utf-8').write(t); print('solved',path,n)
ours=lambda o,b,h:o
theirs=lambda o,b,h:h
both=lambda o,b,h:o+h
