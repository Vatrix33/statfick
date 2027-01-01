import sys; sys.path.insert(0,'/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join')
from res import *
from m2 import edit
B='Game/Statventure.Game.Data/Battles/'
t=open(R+B+'Battle.SpellCharges.cs',encoding='utf-8').read()
a=t.index('        var (whole, borne) = (blow, _borne.GetValueOrDefault(attacker.Id));'); z=t.index('    // An attack is over, however many it struck')
new='''        var (whole, borne) = (blow, _borne.GetValueOrDefault(attacker.Id));
        // It is no part of a spell that strikes with the weapon: whom a guard keeps that from, what this sets off reaches.
        var spell = _casting;
        _casting = null;
        foreach (var timed in ChargesOn(attacker, weapon))
        {
            if (!attacker.Alive)
                break;
'''
old=t[a:z]
i=old.index('            _discharged.Add(')
new+=old[i:].replace('''            Happens(cast, part => !ReferenceEquals(part, cast.Parts[0]));
        }
''','''            Happens(cast, part => !ReferenceEquals(part, cast.Parts[0]));
        }
        _casting = spell;
''')
t=t[:a]+new+t[z:]
open(R+B+'Battle.SpellCharges.cs','w',encoding='utf-8').write(t)
T='Tests/Statventure.Game.Tests/Magic/'
edit(T+'BattleSpellSummonsTests.cs',('''"rise-again-percent", "turn-start-ap", "turn-start-max-hp-loss-percent",
            "turn-start-restore-percent", "undying"];''','''"rise-again-percent", "speed-loss-immune", "status-immune", "turn-start-ap",
            "turn-start-max-hp-loss-percent", "turn-start-restore-percent", "undying"];'''))
edit(T+'BattleSpellGuardsTests.cs',('new HealingGivenPercent { Amount = 20 }) with { Chance = 50 }','new DrainHealingPercent { Amount = 20 }) with { Chance = 50 }'),
('What happens as a barrier ends is step A10\'s: until then','What happens as a barrier ends comes later: until then'))
