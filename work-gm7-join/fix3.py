# fix3.py <engine folder>: after r4: a strike that comes back alone has no place, the tests of a barrier's end, and the random play with one
import sys
from fixer import fix
E=sys.argv[1]; T=E+'/Tests/Statventure.Game.Tests/'
fix(E+'/Game/Statventure.Game.Data/Battles/Battle.SpellCharges.cs',[
('''        return ReferenceEquals(cast.Parts[at], part) ? before : before + Left(cast.Parts[at])''','''        // (A strike that comes back alone is none of its cast's, and leaves nothing.)
        return at == cast.Parts.Count || ReferenceEquals(cast.Parts[at], part) ? before : before + Left(cast.Parts[at])'''),
])
fix(T+'Magic/BattleSpellGuardsTests.cs',[
('''        table = Behind(Bursting, Bolt(), friend, hero = Hero(), friend = Friend(), foe = Foe());
''','''        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Bursting, Bolt(), friend, hero, friend, foe);
'''),
('''        var state = RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(table.Battle.ToState()));
        var opened = Battle.Open(table.Battle.Rules, state)!;
        Assert.Null(BattleWhole.Difference(friend.Effects, opened.Find("friend")!.Effects));
''','''        var state = RecordSerializer.FromBinary<BattleState>(RecordSerializer.ToBinary(table.Battle.ToState()));
        var opened = Battle.Open(table.Battle.Rules, state, null, () => Hits)!;
        Assert.Null(BattleWhole.Difference(friend.Effects, opened.Find("friend")!.Effects));
'''),
])
fix(T+'Battles/SeededPlay.cs',[
('CastScenes.Lasts(SpellPart.AllAllies, new DefensePercent { Target = "armor", Amount = 10 }) with { Turns = null }] }, CastScenes.Lasts(SpellPart.AllAllies, new SpeedLossImmune())),',
 'CastScenes.Lasts(SpellPart.AllAllies, new DefensePercent { Target = "armor", Amount = 10 }) with { Turns = null },\n            new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = [CastScenes.Strikes(SpellPart.AllEnemies, 20)] }] }, CastScenes.Lasts(SpellPart.AllAllies, new SpeedLossImmune())),'),
])
