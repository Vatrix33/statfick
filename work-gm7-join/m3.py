import sys; sys.path.insert(0,'/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join')
from res import *
from m2 import edit
B='Game/Statventure.Game.Data/Battles/'
p=B+'Battle.SpellGuards.cs'
t=open(R+p,encoding='utf-8').read()
a=t.index('    /// <summary>\n    /// The rod that draws a spell at enemies'); z=t.index('    // Whether what a cast does to enemies reaches this one: with a rod only the rod.')
new='''    /// <summary>
    /// The rod that draws a spell at enemies, one that stands and can be chosen: the one it is meant for if they are one, else the first in the battle's order. Whoever it was
    /// meant for, all it does to enemies strikes the rod alone, once (L6). None: there is none, or the spell does nothing to enemies.
    /// </summary>
    (Fighter Bearer, TimedEffect Timed)? RodFor(Fighter caster, Spell spell, IReadOnlyList<SpellPart> parts, Fighter? target)
    {
        // One that is for an ally of the caster's and picks no enemy may strike enemies all the same. At the fallen, whom the first of two casts felled, nothing is aimed any more.
        var picked = PickedFoe(caster, target);
        if (!parts.Any(part => part.To is SpellPart.AllEnemies or SpellPart.OtherEnemies or SpellPart.RandomEnemy or SpellPart.AnotherEnemy || part.To == SpellPart.Target && picked is not null))
            return null;
        foreach (var foe in OpponentsOf(caster).OrderByDescending(foe => foe == picked))
            if (foe.Effects.FirstOrDefault(timed => timed.Effect is BattleEffect.DrawSpells draws && draws.Elements?.Contains(spell.Element) != false) is { } timed)
                return (foe, timed);
        return null;
    }

    static Fighter? PickedFoe(Fighter caster, Fighter? target) => target is { Alive: true } && target.Side != caster.Side ? target : null;

    // Whom a cast is for with a rod: the rod in the place of an enemy, and then there is no second target among them.
    static (Fighter? Target, Fighter? Second) TowardsRod((Fighter Bearer, TimedEffect)? rod, Fighter caster, Fighter? target, Fighter? second) =>
        rod is not ({ } bearer, _) ? (target, second) : (PickedFoe(caster, target) is null ? target : bearer, second?.Side == caster.Side ? second : null);

    // One that was meant for the rod itself isn't drawn.
    void TellDrawn((Fighter, TimedEffect)? rod, Fighter caster, Fighter? target, Cause cause)
    {
        if (rod is ({ } bearer, { } timed) && PickedFoe(caster, target) is var picked && bearer != picked)
            Tell(new SpellDrawn(bearer.Id, picked?.Id, caster.Id, cause, Of(timed)));
    }

'''
t=t[:a]+new+t[z:]
open(R+p,'w',encoding='utf-8').write(t)
edit(p,
('''    // What is left of a hit's damage where a guard may stop it: all of it, or nothing if it would take more HP than a share of the maximum.
''','''    // What is left of a hit's damage where a guard may stop it: all of it, or nothing if it would take more HP than a share of the maximum. What a charge adds is a part of the blow before it, which was
    // asked about alone.
'''),
('''        if (Math.Floor(amount) <= 0 || hit.By.Side == target.Side)
            return amount;
''','''        if (Math.Floor(amount) <= 0 || hit.By.Side == target.Side || hit.Charged)
            return amount;
'''),
('''    /// The shares of a damage one took that go to others: what was moved arrives as it is, like a Connected Balancer's; what is dealt to others as well meets their own Armor or
    /// resistance, without the striker's bonuses once more (GM5-9). A share goes no further (GM7-69), so no link and no Balancer can loop or grow it.
''','''    /// The shares of a damage one took that go to others: what was moved arrives as it is, like a Connected Balancer's, but for what the other takes less of everything; what is dealt to others as well
    /// meets their own Armor or resistance, without the striker's bonuses once more (GM5-9). Anybody may fall by a share (GM7-76). It goes no further (GM7-69), so no link and no Balancer can loop or grow it.
'''),
('IReadOnlyList<string> elements, Fighter? by, double leaves)\n','IReadOnlyList<string> elements, Fighter? by)\n'),
('            Lose(to, amount, elements, cause, by, leaves: leaves, shared: true);\n','            Lose(to, OfNoHit(to, amount, elements), elements, cause, by, shared: true);\n'),
('}, other), its, Of(timed), whose, leaves: leaves, shared: true);','}, other), its, Of(timed), whose, shared: true);'),
('''            TurnedBack = cast, Whole = cast.Whole, Paid = cast.Paid, Dealt = SpellNumbers.Exact(cast.Dealt * percent / 100),
''','''            TurnedBack = cast, Whole = cast.Whole, Paid = cast.Paid, Dealt = SpellNumbers.Exact(cast.Dealt * percent / 100), Places = [.. its.Select(part => PlaceOf(cast, part))],
'''),
('''            [.. parts.Where(CanComeBack).Select(part => part with { To = SpellPart.Target, When = null })], cast.Cause, cast.Caster, cast.Before)
''','''            [.. its.Select(part => part with { To = SpellPart.Target, When = null })], cast.Cause, cast.Caster, cast.Before)
'''),
('''        var back = new Casting(bearer,''','''        var its = parts.Where(CanComeBack).ToList();
        var back = new Casting(bearer,'''),
('''        /// <summary>What it has in common with the rest of the same spell;''','''        /// <summary>With <see cref="TurnedBack"/>: the place that each of its parts has in that cast among those that wait (<see cref="PlaceOf"/>).</summary>
        public IReadOnlyList<int>? Places { get; init; }

        /// <summary>What it has in common with the rest of the same spell;'''),
)
edit(B+'Battle.SpellCharges.cs',
('''        var place = cast.Parts.Where(Remains).TakeWhile(other => !ReferenceEquals(other, part)).Count() + (cast.At is { } at ? (at.Place + 1) * 100 : 0);
''','''        var place = PlaceOf(cast, part) + (cast.At is { } at ? (at.Place + 1) * 100 : 0);
'''),
('''    static bool Remains(SpellPart part) =>''','''    // The place of a part among those of its cast that wait: what the same spell leaves on one fighter more than once lies side by side by it, with what has come back to its caster too.
    static int PlaceOf(Casting cast, SpellPart part)
    {
        var at = cast.Parts.TakeWhile(other => !ReferenceEquals(other, part)).Count();
        return cast.Places?[at] ?? cast.Parts.Take(at).Count(Remains);
    }

    static bool Remains(SpellPart part) =>'''),
('''        { To: SpellPart.RandomEnemy or SpellPart.AnotherEnemy } part => WithinReachOf(cast.Caster).Any(foe => Holds(part.When, foe, cast)),
''','''        { To: SpellPart.RandomEnemy or SpellPart.AnotherEnemy } part => WithinReachOf(cast.Caster).Any(foe => IsReached(cast, foe) && Holds(part.When, foe, cast)),
'''),
)
solve(B+'Battle.SpellParts.cs','''        var statuses = BroughtBy(cast, at, one).Select(later => ChanceOf(cast, at, (SpellPart.PutStatus)cast.Parts[later], one));
        return new([.. statuses]) { ShareOf = cast.Parts[at] is SpellPart.PutStatus ? cast.Done : null, Reacts = cast.TurnedBack is null && cast.At is null or { Strikes: true } or { Falls: true } };
''')
