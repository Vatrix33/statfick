# fix4.py <tests' folder>: GM7-103's tests after r5 (for s2 and s3)
import sys
from fixer import fix
fix(sys.argv[1]+'/Magic/BattleSpellGuardsTests.cs',[
('''        Assert.Equal(([], ""), Of(0));
        // One that lets the blow pass and no more.
        Assert.Equal((lost[..1], ""), Of(lost[0] * 100 / FullHp));
''','''        var (none, both) = (Of(0), Of(lost[0] * 100 / FullHp));
        Assert.Equal((0, ""), (none.Lost.Count, none.Borne));
        // One that lets the blow pass and no more.
        Assert.Equal((lost[0], ""), (both.Lost.Single(), both.Borne));
'''),
('Assert.Equal(("", "500", "500 chilled", 1),','Assert.Equal(("", "500", "500 Chilled", 1),'),
('Assert.Equal(("", "500 chilled", "500", 1),','Assert.Equal(("", "500 Chilled", "500", 1),'),
('Assert.Equal(("hero 500", "500 chilled", "500", 1),','Assert.Equal(("hero 500", "500 Chilled", "500", 1),'),
])
