# fix6.py: more tests for what the breaks showed untested
from fixer import fix
T='/tmp/claude-0/s/554588943032/scratchpad/wt/magic/engine/Tests/Statventure.Game.Tests/'
fix(T+'Magic/BattleSpellGuardsTests.cs',[
('''            Bear(foe, Laid(Waits(At.Struck, Strikes(SpellPart.Other, 7)), "foe"));
            if (guarded)
                Bear(foe, For(9, new BattleEffect.HitGuard(0), "aegis"));
''','''            // It has struck, so nobody answers a miss.
            Bear(foe, Laid(Waits(At.Struck, Strikes(SpellPart.Other, 7)), "foe"), Laid(Waits(At.Missed, Strikes(SpellPart.Other, 3)), "foe") with { Key = "missed" }, new TimedEffect("trap", "Gravity Well", new BattleEffect.Trap(TrapKind.GravityWell, 1)));
            if (guarded)
                Bear(foe, For(9, new BattleEffect.HitGuard(0), "aegis"));
'''),
('''            Assert.Equal(guarded ? "Waiting" : ''','''            Assert.Single(happened.OfType<TrapSprung>());
            Assert.Equal(guarded ? "Waiting" : '''),
('guarded ? "Waiting" : "Waiting, Exalted Fletcher, Venom"','guarded ? "Waiting, Waiting" : "Waiting, Waiting, Exalted Fletcher, Venom"'),
('''    /// <summary>What a reaction carries on is a hit of its own on each:''','''    /// <summary>A spell that is turned aside has struck at somebody all the same: they answer it, and nothing comes that waits for its caster's hits. Another strike of it comes, one with the weapon too.</summary>
    [Theory]
    [InlineData(false, "foe 1000 foe 50 hero 70 foe 7 foe 50 hero 70")]
    [InlineData(true, "hero 70 foe 7 foe 50 hero 70")]
    public void AStoppedHitIsAnswered(bool guarded, string lost)
    {
        var (hero, foe) = (Hero(), Foe());
        var table = CastScenes.Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.WeaponAttack { To = SpellPart.Target }), hero, foe);
        Bear(hero, Laid(Waits(At.Hits, Strikes(SpellPart.Other, 5)), "hero"));
        Bear(foe, Laid(Waits(At.Struck, Strikes(SpellPart.Other, 7)), "foe"));
        if (guarded)
            Bear(foe, For(9, new BattleEffect.HitGuard(1), "aegis"));
        Assert.Equal(lost, Whose(table.Cast(foe, Hits, 0, 0.999)));
    }

    /// <summary>What a reaction carries on is a hit of its own on each:'''),
('''        Assert.Equal(("hero", 1), (happened.OfType<Fell>().Single().By, happened.OfType<SpellStopped>().Count()));
    }
''','''        Assert.Equal(("hero", 1), (happened.OfType<Fell>().Single().By, happened.OfType<SpellStopped>().Count()));
        // Nor is its miss drawn any more for the one it was aimed at, if it came back from another.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies)), null, hero, friend, foe);
        Bear(friend, Guarding(60));
        Hurt(foe, 600);
        Assert.Equal("foe 600", Whose(Attacks(table, hero, NoArtifact)));
    }
'''),
])
