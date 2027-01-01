import sys; sys.path.insert(0,'/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join')
from res import *
p='Tests/Statventure.Tests/Editor/Game/GameTesting.cs'
solve(p,lambda o,b,h:o.replace('''wait on one (GM7 step A10);
    /// what a called creature holds for others, and what each of its hits has more (GM7 step A14);
''','''wait on one (GM7 step A10);
    /// the seven guards, images, rods and links that wait on one (GM7 step A11); what a called creature holds for others, and what each of its hits has more (GM7 step A14);
'''),lambda o,b,h:o.replace('+ 1 + 4 + 48','+ 1 + 4 + 7 + 48'))
p='Tests/Statventure.Game.Tests/Data/Records/Layouts/battle.effect.txt'
t=open(R+p).read()
t=re.sub(r'<<<<<<< HEAD\n(.*?)=======\n(.*?)>>>>>>> 7edb3c47\n',lambda m:''.join(l+'\n' for l in sorted((m.group(1)+m.group(2)).splitlines(),key=lambda l:int(l.split()[0]))),t,flags=re.S)
assert '<<<' not in t
open(R+p,'w').write(t)
