# fix2.py <tests' folder>: GM7-103's tests, as the names and the order are (r3)
import sys
from fixer import fix
fix(sys.argv[1]+'/Magic/BattleSpellGuardsTests.cs',[
('guarded ? "Waiting" : "Waiting, Fletcher, Venom"','guarded ? "Waiting" : "Waiting, Exalted Fletcher, Venom"'),
('"400 Test Spell Chilled 1 AP"','"400 Chilled Test Spell 1 AP"'),
('"hero 1000 friend 500: Electrocute: soaked, Shocked: soaked, Shocked"','"hero 1000 friend 500: Electrocute: soaked, shocked: soaked, shocked"'),
('''        foreach (var guard in new double?[] { null, 0, 2 })
        {
            var (hero, foe) = (Hero(), Foe());
''','''        (List<double> Lost, string Borne) Of(double? guard)
        {
            var (hero, foe) = (Hero(), Foe());
'''),
('''            var happened = table.Cast(foe, Hits, 0, 0.999);
            Assert.Equal((guard is null ? 2 : guard == 0 ? 0 : 1, guard is null ? "Test Spell" : ""), (happened.OfType<HpLost>().Count(), Borne(foe)));
        }
''','''            return ([.. table.Cast(foe, Hits, 0, 0.999).OfType<HpLost>().Select(lost => lost.Amount)], Borne(foe));
        }
        var (lost, borne) = Of(null);
        Assert.Equal((2, true, "Test Spell"), (lost.Count, lost[1] > lost[0], borne));
        Assert.Equal(([], ""), Of(0));
        // One that lets the blow pass and no more.
        Assert.Equal((lost[..1], ""), Of(lost[0] * 100 / FullHp));
'''),
])
