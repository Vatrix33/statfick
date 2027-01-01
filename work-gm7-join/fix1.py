# fix1.py <tests' folder>: the join's tests as the rules are (r2), and what the old scenes hold
import sys
from fixer import fix
root=sys.argv[1]
fix(root+'/Magic/BattleSpellGuardsTests.cs',[
('Assert.Equal("drawn:rod rod:10", Of(drawn, true, true, Hits, 0, NoArtifact));','Assert.Equal("drawn:rod rod:10", Of(drawn, true, true, Hits, NoArtifact));'),
('Of(burns, true, false, Hits, Hits, Hits, Comes, Comes).Borne','Of(burns, true, false, Hits, Comes, Comes).Borne'),
('Assert.Equal((1, "soaked"), (happened.OfType<SpellStopped>().Count(), Borne(other)));','Assert.Equal((1, "soaked, shocked"), (happened.OfType<SpellStopped>().Count(), Borne(other)));'),
('''        Assert.Equal((1, ""), (table.Cast(null, 0) is var stopped ? stopped.OfType<SpellStopped>().Count() : 0, Whose(stopped)));
''','''        // Both of its strikes find the same one, and one guard is used.
        var stopped = table.Cast(null, 0, 0);
        Assert.Equal((1, ""), (stopped.OfType<SpellStopped>().Count(), Whose(stopped)));
'''),
('''    /// <summary>A spell's later strike is no spell cast at anybody: it asks no guard, nor does an answer, and a ward against a spell isn't used up by either.</summary>
''','''    /// <summary>A spell's later strike is no spell cast at anybody: it asks no guard. To a ward against so many spells it is one by itself, as what a coat sends back is.</summary>
'''),
('''        Assert.Equal(("foe 500", 2), (Whose(happened), foe.Effects.Count));
    }

    /// <summary>What happens at a moment while''','''        Assert.Equal(("foe 500", true, 1), (Whose(happened), Of<BattleEffect.SpellGuard>(foe) is not null, foe.Effects.Count));
    }

    /// <summary>What happens at a moment while'''),
])
fix(root+'/Magic/OldCastingTests.cs',[('        Assert.True(told.Length == 0, told);\n','        Assert.Equal("154 scenes to their end, 1074 steps, 446 spells cast, 33 refused, 85 looks at the numbers, 49 effects a turn longer (GM5-16)", told);\n')])
