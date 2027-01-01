import re
T='/tmp/claude-0/s/554588943032/scratchpad/wt/magic/engine/Tests/Statventure.Game.Tests/'
J='/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join/'
p=T+'Magic/BattleSpellGuardsTests.cs'
s=open(p).read()
m='    // ---------- Kept ----------\n'
assert s.count(m)==1
s=s.replace(m,open(J+'jointests.cs').read().rstrip('\n')+'\n\n'+m)
for a,b in (('(A11-Q3)','(GM7-108)'),('(A11-Q4)','(GM7-109)')):
    assert s.count(a)==1,a
    s=s.replace(a,b)
print([l for l in s.split('\n') if 'A11-Q' in l])
open(p,'w').write(s)
p=T+'Magic/SpellKindsTests.cs'
s=open(p).read()
a='Assert.Equal("A10", Steps(spell, barrier with'
assert s.count(a)==1
s=s.replace(a,'Assert.Equal("A11", Steps(spell, barrier with')
open(p,'w').write(s)
p=T+'Magic/BattleSpellSummonsTests.cs'
s=open(p).read()
a='UsesEachTurn = 1 }, Waits(At.Ends, Heals(SpellPart.Self)), Heals(SpellPart.AllAllies)'
assert s.count(a)==1
s=s.replace(a,'UsesEachTurn = 1 }, Heals(SpellPart.AllAllies)')
a='        Assert.Equal("A12", Of(Waits(At.EnemyFalls, Heals(SpellPart.Self))));\n'
assert s.count(a)==1
s=s.replace(a,a+'        Assert.Equal("A11", Of(Waits(At.Ends, Heals(SpellPart.Self))));\n')
open(p,'w').write(s)
