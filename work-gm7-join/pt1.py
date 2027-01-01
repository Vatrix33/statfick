from ed import *
G=T+'Magic/BattleSpellGuardsTests.cs'
edit(G,
('''    /// Aegis of Faith: "For 3 turns, the next hit that would deal more than 20% of their maximum HP deals nothing". One that does so much and no more passes, a barrier counts first and isn't
    /// spent, and what the hit brings takes hold.
''','''    /// Aegis of Faith: "For 3 turns, the next hit that would deal more than 20% of their maximum HP deals nothing", "is turned aside entirely": nothing that comes with the hit takes hold either (GM7-103), and
    /// no chance is drawn for it. One that does so much and no more passes, and a barrier counts first and isn't spent.
'''),
('''            var happened = Attacks(table, hero, Hits, Comes);
            if (again)
                happened = Attacks(table, hero, Hits, Comes);
            Assert.True(On(hero, "burning") is not null);
            return (Whose(happened), happened.OfType<HitStopped>().Count(), hero.BarrierTotal, Of<BattleEffect.HitGuard>(hero) is not null);
''','''            var happened = Attacks(table, hero, stops ? [Hits] : [Hits, Comes]);
            if (again)
                happened = Attacks(table, hero, Hits, Comes);
            var stopped = happened.OfType<HitStopped>().Count();
            Assert.Equal(stopped == 0, On(hero, "burning") is not null);
            return (Whose(happened), stopped, hero.BarrierTotal, Of<BattleEffect.HitGuard>(hero) is not null);
'''),
('''    /// <summary>What isn't a hit, and a friend's, doesn't meet it: burning at the start of the turn is lost.</summary>
''','''    /// <summary>
    /// What a spell does to somebody after its hit on them comes with that hit: a slow, lost Action Points, a push, a buff ended, a status for everybody. Another hit of the spell strikes (the guard is used up),
    /// and what comes after that one takes hold. The others have all that is for them.
    /// </summary>
    [Fact]
    public void WhatComesWithAStoppedHitDoesNotTakeHold()
    {
        (string, string, string, int) Of(Spell spell, params double[] draws)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Casts(Spell.Nobody), spell, null, hero, friend, foe);
            Bear(hero, For(9, new BattleEffect.AttributePercent("luck", 10), "luck"), For(9, new BattleEffect.HitGuard(1), "aegis"));
            hero.Meter = friend.Meter = 500;
            var happened = Attacks(table, spell.Target == Spell.Enemy ? hero : null, draws);
            Assert.Single(happened.OfType<HitStopped>());
            string Has(Fighter one) => string.Join(" ", one.Effects.Where(timed => timed.Key != "luck").Select(timed => timed.Name).Prepend($"{one.Meter}").Concat(happened.OfType<LossAwaits>().Where(lost => lost.Fighter == one.Id).Select(lost => $"{lost.Amount} AP")));
            return (Whose(happened), Has(hero), Has(friend), hero.Effects.Count(timed => timed.Key == "luck"));
        }
        SpellPart[] Follow(string to) => [Slows(to), new SpellPart.ActionPoints { To = to, Amount = -1 }, new SpellPart.TurnMeter { To = to, Percent = -10 }, new SpellPart.Dispel { To = to }, Puts(to, "chilled")];
        Assert.Equal(("", "500", "500", 1), Of(Casts(Spell.Enemy, [Strikes(SpellPart.Target), .. Follow(SpellPart.Target)]), Hits));
        Assert.Equal(("friend 1000", "500", "400 Test Spell Chilled 1 AP", 1), Of(Casts(Spell.Nobody, [Strikes(SpellPart.AllEnemies), .. Follow(SpellPart.AllEnemies)]), Hits, Hits, Comes));
        // For everybody, after a hit at one alone.
        Assert.Equal(("", "500", "500 chilled", 1), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.AllEnemies, "chilled")), Hits, Comes));
        // What came before the hit has taken hold, and the slow after the second of two comes with that.
        Assert.Equal(("", "500 chilled", "500", 1), Of(Casts(Spell.Enemy, Puts(SpellPart.Target, "chilled"), Strikes(SpellPart.Target), Puts(SpellPart.Target, "soaked")), Hits, Comes));
        Assert.Equal(("hero 1000 hero 1000", "500 Test Spell", "500", 1), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target, times: 3), Slows(SpellPart.Target)), Hits));
        Assert.Equal(("hero 500", "500 chilled", "500", 1), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target), Slows(SpellPart.Target), Strikes(SpellPart.Target, 50), Puts(SpellPart.Target, "chilled")), Hits, Comes));
        // A link onto somebody is for them as well.
        foreach (var guarded in new[] { false, true })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = CastScenes.Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Link { To = SpellPart.Self, Onto = SpellPart.Target, Turns = 3, Percent = 30 }), hero, foe);
            if (guarded)
                Bear(foe, For(9, new BattleEffect.HitGuard(1), "aegis"));
            table.Cast(foe, Hits);
            Assert.Equal(!guarded, Of<BattleEffect.Link>(hero) is not null);
        }
        // The caster gains by what was done, which is nothing, and by nothing else less.
        Assert.Equal(("foe 100", "500", "500", 1), Of(Casts(Spell.Enemy, Strikes(SpellPart.Target), new SpellPart.Drain { Percent = 50 }, Slows(SpellPart.Target)) with { HpPercent = 100.0 * 100 / FullHp }, Hits));
    }

    /// <summary>A hit turned aside sets off no reaction: none is told, the status it would have met stays, and nothing of it reaches the others.</summary>
    [Fact]
    public void AStoppedHitSetsOffNoReaction()
    {
        string Of(string element, string borne, bool guarded, params double[] draws)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = element }, null, hero, friend, foe);
            foreach (var one in new[] { hero, friend })
                Bear(one, Bearing(borne));
            if (guarded)
                Bear(hero, For(9, new BattleEffect.HitGuard(1), "aegis"));
            var happened = Attacks(table, hero, draws);
            return $"{Whose(happened)}: {string.Join(" ", happened.OfType<ElementsReacted>().Select(reacted => reacted.Reaction.Name))}: {Borne(hero)}: {Borne(friend)}";
        }
        Assert.Equal("hero 1000 friend 500: Electrocute: soaked, Shocked: soaked, Shocked", Of("lightning", "soaked", false, Hits));
        Assert.Equal(": : soaked: soaked", Of("lightning", "soaked", true, Hits));
        Assert.Equal("hero 1400: Melt: : chilled", Of("fire", "chilled", false, Hits));
        Assert.Equal(": : chilled: chilled", Of("fire", "chilled", true, Hits));
        // What the reaction makes of the hit counts for its size.
        Assert.Equal((": : chilled", "hero 1000: : "), (Large(1400 - 1, "chilled"), Large(1400, null)));

        string Large(double most, string? borne)
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Element = "fire" }, null, hero, foe);
            Bear(hero, For(9, new BattleEffect.HitGuard(most * 100 / FullHp), "aegis"));
            if (borne is not null)
                Bear(hero, Bearing(borne));
            var happened = Attacks(table, hero, Hits);
            return $"{Whose(happened)}: {string.Join(" ", happened.OfType<ElementsReacted>().Select(reacted => reacted.Reaction.Name))}: {string.Join(" ", hero.Effects.Where(timed => timed.Key != "aegis").Select(timed => timed.Name))}";
        }
    }

    /// <summary>What a reaction carries on is a hit of its own on each: Electrocute's share that is turned aside Shocks nobody, and the spell does to them what else it does.</summary>
    [Fact]
    public void AReactionsShareMayBeTurnedAside()
    {
        foreach (var guarded in new[] { false, true })
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Behind(Casts(Spell.Nobody), Casts(Spell.Enemy, Strikes(SpellPart.Target), Slows(SpellPart.AllEnemies)) with { Element = "lightning" }, null, hero, friend, foe);
            foreach (var one in new[] { hero, friend })
                Bear(one, Bearing("soaked"));
            if (guarded)
                Bear(friend, For(9, new BattleEffect.HitGuard(1), "aegis"));
            Assert.Equal(guarded ? "hero 1000" : "hero 1000 friend 500", Whose(Attacks(table, hero, Hits)));
            Assert.Equal((true, !guarded, true), (On(hero, "shocked") is not null, On(friend, "shocked") is not null, friend.Effects.Any(timed => timed.Effect is BattleEffect.AttributePercent)));
        }
    }

    /// <summary>
    /// A blow that is turned aside brings nothing of its weapon, of what its striker wears and is, and of a charge, which waits for the next that hits. Whoever was struck at answers. The off hand's is a blow of
    /// its own.
    /// </summary>
    [Fact]
    public void AStoppedBlowBringsNothingOfItsWeapon()
    {
        // Each does something with a blow that hits, hurt or not: the weapon takes Armor, a passive poisons the one struck and gives its bearer a Blood Supply, a spell waits for the striker's hits.
        ClassKit kit = new()
        {
            Passives = [new() { Id = "test:venom", Name = "Venom", Triggers = [new() { When = ClassTrigger.Hit, Effects =
                [new() { Recipient = AppliedEffect.Target, Effect = new ClassPoison { Amount = 10 }, DurationTurns = 2 }, new() { Recipient = AppliedEffect.Self, Effect = new GainBloodSupplies { Amount = 1 } }] }] }],
        };
        foreach (var guarded in new[] { false, true })
        {
            var (hero, foe) = (Hero(worn: Holding(Fletcher)), Foe());
            var table = CastScenes.Begun(RulesWith(new Dictionary<string, Spell>(), classes: sheet => sheet.GearOrEmpty.Equipment.PrimaryHand is null ? ClassKit.None : kit), hero, foe);
            Bear(hero, new TimedEffect("edge", "Edge", new BattleEffect.Charge(new() { To = SpellPart.Self, Percent = 100, Attacks = 1 }, new("none", 1000, 10, 0)) { Left = 1 }), Laid(Waits(At.Hits, Strikes(SpellPart.Other)), "hero") with { Key = "hits" });
            Bear(foe, Laid(Waits(At.Struck, Strikes(SpellPart.Other, 7)), "foe"));
            if (guarded)
                Bear(foe, For(9, new BattleEffect.HitGuard(0), "aegis"));
            var happened = table.Do(battle => battle.Attack(foe), 0, 0.999);
            Assert.Equal((guarded ? 1 : 0, guarded ? 0 : 1, guarded), (happened.OfType<HitStopped>().Count(), hero.Classes.BloodSupplies, Of<BattleEffect.Charge>(hero) is not null));
            Assert.Equal(guarded ? "Waiting" : "Waiting, Fletcher, Venom", Borne(foe));
            Assert.Equal(guarded ? ["hero 70"] : ["foe 1000", "foe 1000", "hero 70"], happened.OfType<HpLost>().Where(lost => lost.Cause.Kind == CauseKind.Spell).Select(lost => $"{lost.Fighter} {lost.Amount}"));
            if (guarded)
                Assert.Equal(2, table.Do(battle => battle.Attack(foe), 0, 0.999).OfType<HpLost>().Count(lost => lost is { Fighter: "foe", Cause.Kind: CauseKind.Spell }));
        }
    }

    /// <summary>A spell that strikes with the weapon: what it adds to the blow, and what it does to the one struck after it, come with the blow. What it adds may be turned aside by itself.</summary>
    [Fact]
    public void WhatASpellAddsToAStoppedBlowDoesNotCome()
    {
        foreach (var guard in new double?[] { null, 0, 2 })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = CastScenes.Begun(Casts(Spell.Enemy, new SpellPart.WeaponAttack { To = SpellPart.Target, WeaponPercent = 1000 }, Slows(SpellPart.Target)), hero, foe);
            if (guard is { } most)
                Bear(foe, For(9, new BattleEffect.HitGuard(most), "aegis"));
            var happened = table.Cast(foe, Hits, 0, 0.999);
            Assert.Equal((guard is null ? 2 : guard == 0 ? 0 : 1, guard is null ? "Test Spell" : ""), (happened.OfType<HpLost>().Count(), Borne(foe)));
        }
    }

    /// <summary>A later strike of a spell may be turned aside with what it brings, and a spell that was carried on by Lament burns whom it struck, not the one it was turned aside from.</summary>
    [Fact]
    public void WhatComesLaterMayBeTurnedAsideToo()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = CastScenes.Begun(Casts(Spell.Nobody, Waits(At.TurnStart, Strikes(SpellPart.AllEnemies), Slows(SpellPart.AllEnemies), Puts(SpellPart.AllEnemies, "soaked"))), hero, foe, other);
        table.Cast();
        Bear(foe, For(9, new BattleEffect.HitGuard(1), "aegis"));
        Assert.Equal("other 1000", Whose(table.UntilNextTurnOf(hero, Hits, Hits, Comes)));
        Assert.Equal(("", "soaked, Test Spell"), (Borne(foe), Borne(other)));

        (hero, foe, other) = (Hero(worn: Holding(Lament)), Foe(), Foe(id: "other"));
        table = CastScenes.Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.AllEnemies, "burning") with { SharePercent = 10 }), hero, foe, other);
        hero.Effects = [];
        Bear(foe, For(9, new BattleEffect.HitGuard(1), "aegis"));
        table.Do(battle => battle.Cast(Id, foe, other), Hits, Hits, Comes);
        Assert.Equal(("", "burning"), (Borne(foe), Borne(other)));
    }

    /// <summary>What isn't a hit, and a friend's, doesn't meet it: burning at the start of the turn is lost.</summary>
'''),
('''weapon-masterwork-lament-50-elaqu3-hfsta-elblu";
''','''weapon-masterwork-lament-50-elaqu3-hfsta-elblu", Fletcher = "weapon-masterwork-fletcher-40-abexi-abrei-rtrei-s1";
'''),
('(string, int, double, bool) Of(double share, double barrier = 0, bool again = false)','(string, int, double, bool) Of(double share, bool stops, double barrier = 0, bool again = false)'),
('''        Assert.Equal(("", 1, 0, false), Of(0.99));
        Assert.Equal(("hero 1000", 0, 0, false), Of(0.99, again: true));
        Assert.Equal(("hero 1000", 0, 0, true), Of(1));
        Assert.Equal(("", 1, 0, false), Of(0));
''','''        Assert.Equal(("", 1, 0, false), Of(0.99, true));
        Assert.Equal(("hero 1000", 0, 0, false), Of(0.99, true, again: true));
        Assert.Equal(("hero 1000", 0, 0, true), Of(1, false));
        Assert.Equal(("", 1, 0, false), Of(0, true));
'''),
('Assert.Equal(("hero 900", 0, 0, true), Of(0.95, 100));','Assert.Equal(("hero 900", 0, 0, true), Of(0.95, false, 100));'),
('Assert.Equal(("", 1, 100, false), Of(0.85, 100));','Assert.Equal(("", 1, 100, false), Of(0.85, true, 100));'))
