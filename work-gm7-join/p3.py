# p3.py: two parts that wait inside one barrier had one place, so the second took the first's. With p2.
from ed import *
edit(B+'Battle.SpellCharges.cs',
('''    // The place of a part among those of its cast that wait: what the same spell leaves on one fighter more than once lies side by side by it, with what has come back to its caster too.
    static int PlaceOf(Casting cast, SpellPart part)
    {
        var at = cast.Parts.TakeWhile(other => !ReferenceEquals(other, part)).Count();
        return cast.Places?[at] ?? cast.Parts.Take(at).Count(Remains);
    }
''','''    // The place of a part among those of its cast that wait, those that go with a barrier too: what the same spell leaves on one fighter more than once lies side by side by it, with what has come back
    // to its caster too.
    static int PlaceOf(Casting cast, SpellPart part)
    {
        static bool IsIn(SpellPart part, SpellPart one) => ReferenceEquals(part, one) || Left(one).Any(left => ReferenceEquals(left, part));
        static IEnumerable<SpellPart> Left(SpellPart one) => one is SpellPart.Barrier barrier ? (barrier.While ?? []).SelectMany(Left) : Remains(one) ? [one] : [];
        var at = cast.Parts.TakeWhile(other => !IsIn(part, other)).Count();
        var before = cast.Places?[at] ?? cast.Parts.Take(at).Sum(other => Left(other).Count());
        return ReferenceEquals(cast.Parts[at], part) ? before : before + Left(cast.Parts[at]).TakeWhile(left => !ReferenceEquals(left, part)).Count();
    }
'''))
p=os.path.dirname(os.path.abspath(__file__))+'/endtests.cs'
s=open(p,encoding='utf-8').read()
m='    /// <summary>Until then it is in the battle that is opened again, and bursts there.</summary>\n'
assert s.count(m)==1
if 'SeveralWaitInOneBarrier' not in s:
    s=s.replace(m,'''    /// <summary>Several parts that wait in one barrier lie side by side, and beside what the spell leaves without it: each has its moment.</summary>
    [Fact]
    public void SeveralWaitInOneBarrier()
    {
        static At Inside(string at, double percent) => new() { To = SpellPart.Bearer, At = at, Then = [Strikes(SpellPart.AllEnemies, percent)] };
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 5, While = [Inside(At.TurnStart, 10), Inside(At.Ends, 50)] }, Waits(At.TurnStart, Strikes(SpellPart.AllEnemies, 1))), hero, foe);
        table.Cast();
        Assert.Equal([0, 1, 2], hero.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Trigger>().Select(waits => waits.Cast.Place));
        Assert.Equal("foe 100 foe 10", Whose(table.UntilNextTurnOf(hero, Hits, Hits)));
        Assert.Equal("hero 0 foe 500", Whose(table.Strike(HitOf(foe, "none"), hero, Hits)));
        Assert.Equal("foe 10", Whose(table.UntilNextTurnOf(hero, Hits)));
    }

'''+m)
    open(p,'w',encoding='utf-8').write(s)
