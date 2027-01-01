# p4.py: what waits for its moment as long as a barrier stands has the barrier's turns too: on somebody else it went on for ever once the barrier's bearer had fallen behind it. After the breaks are out again.
from ed import *
edit(B+'Battle.SpellGuards.cs',
('''        _with = TieOf(one.Id, timed.Key);
''','''        _with = (TieOf(one.Id, timed.Key), barrier.Turns);
'''),
('''    // The barrier that what is laid now goes with (TimedEffect.With).
    string? _with;
''','''    // The barrier that what is laid now goes with (TimedEffect.With), and its turns.
    (string Tie, int? Turns)? _with;
'''))
edit(B+'Battle.Effects.cs',
('''        if (_with is not null)
            effect = effect with { With = _with };
''','''        if (_with is var (barrier, _))
            effect = effect with { With = barrier };
'''))
edit(B+'Battle.SpellCharges.cs',
('''        var timed = Lasting(one, source.Key, cast.Cause.Name, effect, part.ForTurns ?? 1, cast.Caster);
        // Without turns only its attacks end it.
        Afflict(one, part.ForTurns is null ? timed with { Ends = null } : timed, source);
''','''        // Without turns only its attacks end it, or the barrier it goes with, which it outlasts on nobody; what waits for that one's end waits as long as it stands.
        var turns = part.ForTurns ?? (part is SpellPart.Trigger { At: SpellPart.Trigger.Ends } ? null : _with?.Turns);
        var timed = Lasting(one, source.Key, cast.Cause.Name, effect, turns ?? 1, cast.Caster);
        Afflict(one, turns is null ? timed with { Ends = null } : timed, source);
'''))
edit(T+'Magic/BattleSpellGuardsTests.cs',
('''        // One who falls behind it, by what passes barriers, takes it with them: no turn of theirs ends it any more.
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Behind(''','''        // One whom an Undead's gift leaves at 1 HP was at 0 as well: they answer that hit with nothing else either.
        var (hero, friend, foe) = (Hero(), Friend(race: "undead"), Foe());
        var table = Behind(Bursting, Bolt(200), friend, hero, friend, foe);
        Hurt(friend, 1000);
        var happened = Attacks(table, friend, Hits, 0);
        Assert.Equal(("friend 1000", 1, 1), (Whose(happened), happened.OfType<Saved>().Count(), friend.Sheet.Hp));
        // One who falls behind it, by what passes barriers, takes it with them: no turn of theirs ends it any more.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind('''),
('''    /// <summary>Until then it is in the battle that is opened again, and bursts there.</summary>
''','''    /// <summary>What waits on somebody as long as a barrier stands has no more turns than that: also where the one behind it has fallen by what passes barriers, so that nothing ends it any more.</summary>
    [Fact]
    public void WhatWaitsOutlastsNoBarrier()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Nobody, new SpellPart.Barrier { To = SpellPart.Self, Percent = 100, Turns = 2, While = [new At { To = SpellPart.OtherAllies, At = At.TurnStart, Then = [Strikes(SpellPart.AllEnemies, 10)] }] }), hero, friend, foe);
        table.Cast();
        Hurt(hero, 10);
        Assert.Equal("hero 10", Whose(table.Strike(HitOf(foe, "none") with { PastBarriers = true }, hero)));
        Assert.Equal(["foe 100", "foe 100", "", ""], Enumerable.Range(0, 4).Select(at => Whose(table.UntilNextTurnOf(friend, at < 2 ? [Hits] : []))).ToArray());
    }

    /// <summary>Until then it is in the battle that is opened again, and bursts there.</summary>
'''))
