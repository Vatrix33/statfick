import sys; sys.path.insert(0,'/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join')
from res import *
T='Tests/Statventure.Game.Tests/'
solve(T+'Battles/BattleStateCorrectedTests.cs',both)
solve(T+'Battles/BattleStatePlayTests.cs',lambda o,b,h:o.replace('"mixed-78", "loses"','"mixed-78", "two-marks", "loses"'),
  lambda o,b,h:o.replace('typeof(LowHpFury),','typeof(LowHpFury), typeof(SpeedLossImmune),'))
solve(T+'Battles/BattleWhole.cs',both)
solve(T+'Battles/SeededPlay.cs',both)
solve(T+'Magic/BattleSpellPartsTests.cs','''        Assert.Equal(["control-immune", "debuff-immune", "flee-disabled", "healing-disabled", "incoming-weapon-hit-always", "speed-loss-immune", "spellcasting-disabled", "status-full-at", "status-immune",
            "turn-start-restore-percent LookbackTurns", "untargetable"], others.Order(StringComparer.Ordinal));
        Assert.Equal(87, numbers);
''')
solve(T+'Magic/GameSpellsCastTests.cs','''        new SpellPart.Trigger { To = SpellPart.AllAllies, At = SpellPart.Trigger.Ends, Then = [Strikes(SpellPart.AllEnemies)] },
        new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Falls, Turns = 2, Then = [Heals(SpellPart.Other)] }, Puts(SpellPart.Target, "exposed") with { BossResistsPercent = 50 }, Lasts(SpellPart.Target, new DrainHealingPercent { Amount = 20 }),
''')
solve(T+'Magic/OldCastingTests.cs','',ours,lambda o,b,h:o+h.split('\n',1)[1])
solve(T+'Magic/SpellKindsTests.cs',both,lambda o,b,h:'''            (null, barrier with { Turns = 2, DamagePercent = 50, PaidPercent = 50, SurplusPercent = 50 }), (null, barrier with { While = inside }), ("A11", new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = inside }),
'''+o.split('\n',1)[1])
solve(T+'Saves/LibraryRecordLayoutTests.cs','        Assert.Equal(58, LastingEffects.Count());\n')
solve(T+'Screens/BattleStoryTests.cs','''            ElementsReacted or Summoned or SpellCast or SpellCarried or SpellRepeated => LineKind.Spell,
            StrikeMissed or SpellMissed or SpellStopped or ImageStruck or EscapeTried => LineKind.Miss,
''')
