using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using static Statventure.Game.Tests.BattleSpellHitsTests;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using At = Statventure.Game.Data.Magic.SpellPart.Trigger;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// What a spell leaves waiting (GM7 step A10; Docs/Game/Magic.md, "Effects"): charges on the weapon, what the next spell gets, and parts that wait for a turn, a blow, a miss, a
/// status or a spell. The spells the game has are cast by their own records with a power of 1000 (<see cref="Known"/>); a sentence of a draft that isn't one yet is made here.
/// </summary>
public class BattleSpellChargesTests
{
    // ---------- What the tests share ----------

    /// <summary>The draws of a blow that lands, and is no critical one; and of one that misses.</summary>
    const double Lands = 0, Plain = 0.999, Misses = 0.999;

    /// <summary>A chance that doesn't come.</summary>
    const double Fails = 0.999;

    const string Hexbane = "armor-masterwork-hexbane-coat-40-bbmyt-hmslk-hmsth-s1", Coil = "artifact-stormcatcher-coil-artifact", Lament = "weapon-masterwork-lament-50-elaqu3-hfsta-elblu";

    const string Sword = ClassScenes.Sword, Dagger = ClassScenes.Dagger, Bow = ClassScenes.Bow, Staff = ClassScenes.Staff;

    static ActorEquipment Holding(string weapon, string? other = null) => new() { PrimaryHand = weapon, OffHand = other };

    static IReadOnlyList<BattleEvent> Swing(Table table, Fighter target, params double[] draws) => table.Do(battle => battle.Attack(target), draws);

    /// <summary>What spells took from somebody in these events, each loss by itself.</summary>
    static double[] BySpells(IEnumerable<BattleEvent> happened, Fighter fighter) => [.. Losses(happened, fighter.Id).Where(lost => lost.Cause.Kind == CauseKind.Spell).Select(lost => lost.Amount)];

    static double ByBlow(IEnumerable<BattleEvent> happened, Fighter fighter) => Losses(happened, fighter.Id).First(lost => lost.Cause.Kind != CauseKind.Spell).Amount;

    /// <summary>A battle of spells that wait for a later step's rule besides.</summary>
    static Table Unfinished(Spell spell, params Fighter[] fighters) => Begun(RulesWith(new Dictionary<string, Spell> { [Id] = spell }, unfinished: true), fighters);

    /// <summary>A battle whose hero has this skill besides.</summary>
    static Table Skilled(ClassSkill skill, Spell spell, params Fighter[] fighters) =>
        Begun(RulesWith(new Dictionary<string, Spell> { [Id] = spell }, classes: sheet => sheet.Attributes.Speed == 63 ? ClassScenes.Skills(skill) : ClassKit.None), fighters);

    static TimedEffect Trapped(TrapKind kind, double amount, int left = 1) => new($"trap:{kind}", $"{kind} Trap", new BattleEffect.Trap(kind, amount, 1000, 2) { Left = left }) { By = "foe" };

    static BattleEffect.Charge? ChargeOn(Fighter fighter) => fighter.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Charge>().SingleOrDefault();

    static SpellPart.Charge Charges(int? attacks, int? turns, params SpellPart[] then) => new() { To = SpellPart.Self, Attacks = attacks, Turns = turns, Then = then };

    static At Waits(string at, int turns, params SpellPart[] then) => new() { To = SpellPart.Self, At = at, Turns = turns, Then = then };

    // ---------- Charges on the weapon ----------

    /// <summary>1000 Seagulls: "your next three attacks each deal [X] more Lightning damage, with a 15% chance to Shock". A hit uses one, a miss keeps it.</summary>
    [Fact]
    public void AChargeIsUsedByAHitAndKeptByAMiss()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known("1000-seagulls-lightning-damage"), hero, foe);
        Assert.Equal("SpellCast ManaLost EffectBegan", Told(table.Cast()));
        // It is the hero's until its attacks are over: no turn ends it.
        Assert.Equal((3, null, "hero"), (ChargeOn(hero)!.Left, hero.Effects.Single().Ends, hero.Effects.Single().By));
        for (var left = 2; left >= 0; left--)
        {
            table.UntilNextTurnOf(hero);
            Assert.Empty(BySpells(Swing(table, foe, Misses), foe));
            Assert.Equal(left + 1, ChargeOn(hero)!.Left);
            var happened = Swing(table, foe, Lands, Plain, left == 0 ? 0.149 : 0.15);
            Assert.Equal([1000], BySpells(happened, foe));
            Assert.Equal(("lightning", "hero", "1000 Seagulls"), Losses(happened, "foe")[1] is { } lost ? (lost.Element, lost.By, lost.Cause.Name) : default);
            Assert.Equal((left == 0 ? null : left, left == 0 ? "shocked" : ""), (ChargeOn(hero)?.Left, Borne(foe)));
            // That it is over is told by nothing: its last blow was.
            Assert.DoesNotContain(happened, one => one is EffectEnded);
        }
        Assert.Empty(BySpells(Swing(table, foe, Lands, Plain), foe));
    }

    /// <summary>
    /// The charges of the game's spells: how many attacks or turns each lasts, and what each blow leaves by which chance: Arcane Infusion, Electrocute, Flame Blade, Knocked, Manastrike,
    /// 1000 Seagulls, Seismic Charge and Static Surge. (Knocked's stun is A13's.)
    /// </summary>
    [Theory] // (Knocked's stun has a draw of its own: it doesn't come here.)
    [InlineData("arcane-infusion-basic-support", 2, null, "exposed", 50, 2)]
    [InlineData("electrocute-lightning-damage", 1, null, "shocked", 40, null)]
    [InlineData("flame-blade-fire-support", null, 2, "burning", 20, 2)]
    [InlineData("knocked-earth-damage", 1, null, "cracked", 40, 3)]
    [InlineData("manastrike-basic-damage", 1, null, "exposed", 50, 2)]
    [InlineData("1000-seagulls-lightning-damage", 3, null, "shocked", 15, null)]
    [InlineData("seismic-charge-earth-support", null, 3, "cracked", 50, 3)]
    [InlineData("static-surge-lightning-support", null, 2, "shocked", 30, null)]
    public void EachBlowDealsThePowerMoreAndMayLeaveItsStatus(string id, int? attacks, int? turns, string status, double chance, int? lasts)
    {
        foreach (var comes in new[] { true, false })
        {
            var (hero, foe) = (Hero(), Foe());
            var spell = Known(id);
            var table = Unfinished(spell, hero, foe);
            table.Cast(spell.Target == Spell.Ally ? hero : null);
            Assert.Equal((attacks, turns is { } last ? hero.Turns + last : null), (ChargeOn(hero)!.Left, hero.Effects.Single(timed => timed.Effect is BattleEffect.Charge).Ends));
            table.UntilNextTurnOf(hero);
            Assert.Equal([1000], BySpells(Swing(table, foe, [Lands, Plain, chance / 100 - (comes ? 0.001 : 0), .. id == "knocked-earth-damage" ? [Fails] : Array.Empty<double>()]), foe));
            Assert.Equal(comes ? status : "", Borne(foe));
            if (comes && lasts is { } whole)
                Assert.Equal(foe.Turns + whole + (status == "burning" ? 0 : 1), On(foe, status)!.Ends);
        }
    }

    /// <summary>Flame Blade, Seismic Charge, Static Surge: "the weapon of yourself or an ally … for 2 turns: each attack": as many as they make, on the ally's own weapon and in the ally's name.</summary>
    [Fact]
    public void AChargeForTurnsIsWithEveryAttackOfItsBearers()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Known("static-surge-lightning-support"), hero, friend, foe);
        table.Cast(friend);
        table.UntilNextTurnOf(friend);
        for (var attack = 0; attack < 2; attack++)
        {
            var happened = Swing(table, foe, Lands, Plain, Fails);
            Assert.Equal([1000], BySpells(happened, foe));
            Assert.Equal("friend", Losses(happened, "foe")[1].By);
        }
        // The hero's own weapon has nothing of it; whoever gave it may have fallen.
        table.UntilNextTurnOf(hero);
        Assert.Empty(BySpells(Swing(table, foe, Lands, Plain), foe));
        Hurt(hero, 0);
        table.UntilNextTurnOf(friend);
        Assert.Equal([1000], BySpells(Swing(table, foe, Lands, Plain, Fails), foe));
        Assert.Contains(table.UntilNextTurnOf(friend), one => one is EffectEnded { Fighter: "friend", Effect.Name: "Static Surge" });
        Assert.Empty(BySpells(Swing(table, foe, Lands, Plain), foe));
    }

    /// <summary>Flame Blade: "Burning takes 15 % of the attack": of the whole of it, the blow and the added Fire damage (GM7-64).</summary>
    [Fact]
    public void WhatAChargedBlowLeavesIsAShareOfTheWholeAttack()
    {
        var (hero, foe) = (Hero(worn: Holding(Sword)), Foe());
        var table = Begun(Known("flame-blade-fire-support"), hero, foe);
        table.Cast(hero);
        table.UntilNextTurnOf(hero);
        var happened = Swing(table, foe, Lands, Plain, Comes);
        var blow = ByBlow(happened, foe);
        Assert.InRange(blow, 10, 900);
        Assert.Equal(Math.Floor((blow + 1000) * 0.15 + 1e-9), Math.Floor(Status(foe, "burning").Amount + 1e-9));
        // A Noble Hero's second strike is a part of it, and the charge is with the attack once.
        (hero, foe) = (Hero(worn: Holding("weapon-masterwork-noble-hero-40-rtmyt-abrei-bbsth-s1")), Foe());
        table = Begun(Known("flame-blade-fire-support"), hero, foe);
        table.Cast(hero);
        table.UntilNextTurnOf(hero);
        happened = Swing(table, foe, Lands, Plain, Comes);
        blow = ByBlow(happened, foe);
        Assert.Equal([blow, blow, 1000], Losses(happened, "foe").Select(lost => lost.Amount));
        Assert.Equal(Math.Floor((2 * blow + 1000) * 0.15 + 1e-9), Math.Floor(Status(foe, "burning").Amount + 1e-9));
    }

    /// <summary>Rock Body: "your unarmed blows": bare hands, and a quarterstaff as with all that is for the unarmed; Armor +20 % for as long.</summary>
    [Fact]
    public void AChargeIsForTheWeaponsItNames()
    {
        double[] Of(string? weapon, SpellPart.Charge charge)
        {
            var (hero, foe) = (Hero(worn: weapon is null ? null : Holding(weapon)), Foe());
            var table = Begun(Casts(Spell.Nobody, charge), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            var struck = BySpells(Swing(table, foe, Lands, Plain), foe);
            Assert.Equal(struck.Length == 0 ? 2 : 1, ChargeOn(hero)!.Left);
            return struck;
        }
        var rock = Charges(2, null) with { WeaponType = "unarmed" };
        Assert.Equal((1, 1, 0, 0), (Of(null, rock).Length, Of(Staff, rock).Length, Of(Sword, rock).Length, Of(Bow, rock).Length));
        // "Your next attack, melee or ranged", and one for either alone.
        Assert.Equal((1, 1, 1), (Of(null, Charges(2, null)).Length, Of(Sword, Charges(2, null)).Length, Of(Bow, Charges(2, null)).Length));
        Assert.Equal((1, 0), (Of(Sword, rock with { WeaponType = "melee" }).Length, Of(Bow, rock with { WeaponType = "melee" }).Length));
        var (body, other) = (Hero(), Foe());
        var table = Begun(Known("rock-body-earth-support"), body, other);
        var armor = table.Battle.ValuesOf(body).Armor;
        table.Cast();
        Assert.Equal((body.Turns + 3, body.Turns + 3), (body.Effects[0].Ends, body.Effects[1].Ends));
        Assert.Contains(body.Effects, timed => timed.Effect is BattleEffect.DefensePercent { Amount: 20 });
        table.UntilNextTurnOf(body);
        Assert.Equal([1000], BySpells(Swing(table, other, Lands, Plain, 0.299), other));
        Assert.Equal("cracked", Borne(other));
    }

    /// <summary>Wounded Claw: "[X] more Blood damage and heals you for a quarter of it, with a 40% chance to cause Bleeding for 3 turns": of what the charge added (GM7-8), as much as it really took.</summary>
    [Fact]
    public void ADrainInAChargeGoesByWhatItAdded()
    {
        double Of(FighterTraits? traits, double barrier = 0)
        {
            var (hero, foe) = (Hero(), Foe(traits));
            var table = Begun(Casts(Spell.Nobody, Charges(1, null, new SpellPart.Drain { Percent = 25 }, Puts(SpellPart.Other, "bleeding") with { Chance = 40, SharePercent = 10 })), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            Hurt(hero, 100);
            foe.Barrier = barrier;
            var happened = Swing(table, foe, Lands, Plain, 0.399);
            Assert.Equal("bleeding", Borne(foe));
            return Healed(happened, "hero");
        }
        Assert.Equal(250, Of(null));
        Assert.Equal(150, Of(Resisting("none", 40)));
        Assert.Equal(0, Of(null, barrier: 5000));
    }

    /// <summary>
    /// Bloodbrand: "15% of their damage", Crimson Pact: "their weapon attacks heal them for 20% of the damage dealt": of the whole attack, what a charge adds to it with the blow, whatever heals: a spell, a class, an
    /// armour or an artifact (GM7-100). The two parts together are what one healing for all of it would be.
    /// </summary>
    [Fact]
    public void WhatWeaponAttacksHealGoesByTheWholeAttack()
    {
        const string Vampiric = "armor-forged-brigandine-1-vpiro-vplin-vpiro-s0", Hook = "artifact-leech-hook-artifact";
        void Of(double percent, Effect? drinks = null, ActorEquipment? worn = null, bool whole = true)
        {
            var (hero, foe) = (Hero(worn: (worn ?? new()) with { PrimaryHand = Sword }), Foe());
            var table = Begun(Known("flame-blade-fire-support"), hero, foe);
            table.Cast(hero);
            table.UntilNextTurnOf(hero);
            if (drinks is not null)
                Bear(hero, For(99, new BattleEffect.Held(drinks)));
            Hurt(hero, 1000);
            var happened = Swing(table, foe, Lands, Plain, Fails);
            Assert.Equal([1000], BySpells(happened, foe));
            var (blow, healed) = (ByBlow(happened, foe), happened.OfType<HpRestored>().Select(one => one.Amount).ToList());
            Assert.Equal((2, Math.Floor(blow * percent / 100)), (healed.Count, healed[0]));
            Assert.Equal(whole ? Math.Floor((blow + 1000) * percent / 100) : Math.Floor(blow * percent / 100) + Math.Floor(1000 * percent / 100), healed.Sum());
        }
        Of(50, new WeaponLifestealPercent { Amount = 50 });
        Of(15, new WeaponLifestealPercent { Amount = 15 });
        // What is left over of the blow's part isn't lost.
        foreach (var percent in new[] { 12.34, 33.37, 45.58, 56.79 })
            Of(percent, new WeaponLifestealPercent { Amount = percent });
        Of(3, worn: new() { Artifact1 = Hook });
        Of(Rules.Items.Get(Vampiric)!.Lifesteal, worn: new() { Armor = Vampiric });
        // What drinks of all damage does so of each loss by itself.
        Of(50, new DamageLifestealPercent { Amount = 50 }, whole: false);
    }

    /// <summary>Shroud of Silence: "always Hexes the target": the chance is drawn at 100 % too (GM5-P4).</summary>
    [Fact]
    public void AStatusOfAChargeWithoutAChanceAlwaysComes()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Nobody, Charges(1, null, Puts(SpellPart.Other, "hexed"))), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        Swing(table, foe, Lands, Plain, Fails);
        Assert.Equal("hexed", Borne(foe));
    }

    /// <summary>Pierce In: "your next attack ignores 35% of the target's Armor": the blow does; what the charge adds is a spell's, which Armor doesn't stop at all.</summary>
    [Fact]
    public void AChargedBlowPassesByArmor()
    {
        (double Blow, double Added) Of(double armor, double? pierces, double own = 0)
        {
            var (hero, foe) = (Hero(worn: Holding(Sword)), Foe());
            Bear(foe, For(99, new BattleEffect.DefenseFlat(DefenseKeys.Armor, armor)));
            var table = Begun(Casts(Spell.Nobody, Charges(1, null) with { ArmorPiercePercent = pierces }), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            if (own > 0)
                Bear(hero, For(99, new BattleEffect.ArmorPiercePercent(own)));
            var happened = Swing(table, foe, Lands, Plain);
            return (ByBlow(happened, foe), BySpells(happened, foe).Single());
        }
        Assert.Equal((1000, 1000), (Of(0, null).Added, Of(100, null).Added));
        Assert.True(Of(0, null).Blow > Of(100, 35).Blow && Of(100, 35).Blow > Of(100, null).Blow, $"{Of(0, null)} {Of(100, 35)} {Of(100, null)}");
        // As much as any other that is for the weapon, and together with it.
        Assert.Equal(Of(100, null, own: 35), Of(100, 35));
        Assert.Equal(Of(100, null, own: 55), Of(100, 35, own: 20));
    }

    /// <summary>Bless Weapon: "half more against Devils, Demons and the Undead".</summary>
    [Fact]
    public void AChargeMayDoMoreToSome()
    {
        double Of(string? race)
        {
            var (hero, foe) = (Hero(), Foe(race: race));
            var table = Begun(Casts(Spell.Nobody, Charges(null, 2) with { More = [More(50, new() { Races = ["dwarf", "orc"] })] }), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            return BySpells(Swing(table, foe, Lands, Plain), foe).Single();
        }
        Assert.Equal((1500, 1000), (Of("dwarf"), Of("elf")));
    }

    /// <summary>What a charge adds is a spell's damage of its element: resisted as that and pierced as ranks say, and never critical.</summary>
    [Fact]
    public void TheAddedDamageIsASpellsOfItsElement()
    {
        IReadOnlyList<BattleEvent> Of(Fighter foe, double critical = Plain)
        {
            var hero = Hero();
            var table = Begun(Casts(Spell.Nobody, Charges(1, null)) with { Element = "lightning" }, hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            return Swing(table, foe, Lands, critical);
        }
        var foe = Foe(Resisting("lightning", 30));
        Assert.Equal([700], BySpells(Of(foe), foe));
        foe = Foe();
        var happened = Of(foe, critical: 0);
        Assert.True(happened.OfType<StrikeLanded>().Single().Critical);
        Assert.Equal([1000], BySpells(happened, foe));
    }

    /// <summary>
    /// Static Surge on somebody Soaked, Flame Blade on somebody Chilled: what a charge adds reacts as a spell's hit does (GM7-90): the damage more, the status that comes for certain, what the reaction ends; and the
    /// one who picks a target is shown it.
    /// </summary>
    [Fact]
    public void WhatAChargeAddsReacts()
    {
        foreach (var bears in new[] { "chilled", "soaked" })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Known("flame-blade-fire-support"), hero, foe);
            table.Cast(hero);
            table.UntilNextTurnOf(hero);
            Bear(foe, Bearing(bears));
            var melts = bears == "chilled";
            var outlook = table.Battle.OutlookOf(hero, foe).Single().Damage;
            var happened = Swing(table, foe, Lands, Plain, Fails);
            Assert.Equal([melts ? 1400 : 1000], BySpells(happened, foe));
            Assert.Equal((melts ? "" : "soaked", outlook), (Borne(foe), Damage(happened, foe)));
            Assert.Equal(melts ? ["Melt"] : [], happened.OfType<ElementsReacted>().Select(reacted => reacted.Reaction.Name));
        }
        // Electrocute makes the Shock certain that else has 30 %.
        foreach (var soaked in new[] { true, false })
        {
            var (hero, foe) = (Hero(), Foe());
            var table = Begun(Known("static-surge-lightning-support"), hero, foe);
            table.Cast(hero);
            table.UntilNextTurnOf(hero);
            if (soaked)
                Bear(foe, Bearing("soaked"));
            var happened = Swing(table, foe, Lands, Plain, 0.5);
            Assert.Equal((soaked, soaked ? 1 : 0), (Borne(foe).Contains("shocked", StringComparison.Ordinal), happened.OfType<ElementsReacted>().Count()));
        }
    }

    /// <summary>A charged blow is one attack: what waits for a blow answers it once, not the charge as well (GM7-90).</summary>
    [Fact]
    public void AChargedBlowIsAnsweredOnce()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Nobody, Charges(null, 9)), ["cloak"] = Casts(Spell.Nobody, Waits(At.Struck, 9, Strikes(SpellPart.Other))) }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        table.Do(battle => battle.Cast("cloak"));
        table.UntilNextTurnOf(hero);
        var happened = Swing(table, foe, Lands, Plain);
        Assert.Equal((1, 1), (BySpells(happened, foe).Length, BySpells(happened, hero).Length));
    }

    /// <summary>Two charges on one weapon, the first of which leaves Soaked: the second's Lightning meets it in the next attack, not in the one that brought it, whichever hand strikes.</summary>
    [Fact]
    public void AChargeMeetsNothingOfItsOwnAttack()
    {
        var (hero, foe) = (Hero(worn: Holding(Dagger, Dagger)), Foe());
        Dictionary<string, Spell> spells = new()
        {
            [Id] = Casts(Spell.Nobody, Charges(null, 9, Puts(SpellPart.Other, "soaked"))) with { Element = "water" }, ["surge"] = Casts(Spell.Nobody, Charges(null, 9)) with { Element = "lightning", Name = "Surge" },
        };
        var table = Begun(RulesWith(spells), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        table.Do(battle => battle.Cast("surge"));
        table.UntilNextTurnOf(hero);
        Assert.Empty(Swing(table, foe, Lands, Plain, Comes, Lands, Plain, Comes).OfType<ElementsReacted>());
        Assert.Equal("soaked", Borne(foe));
        Assert.Equal(["Electrocute", "Electrocute"], Swing(table, foe, Lands, Plain, Comes, Lands, Plain, Comes).OfType<ElementsReacted>().Select(reacted => reacted.Reaction.Name));
    }

    /// <summary>
    /// The one struck counts it as the old game did: what they wear against spells does what it does (a Hexbane Coat sends a quarter back, a Stormcatcher Coil feeds on it), but the attack was a blow, so a trap for
    /// spells stays, and one for every attack goes off once.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData(Bow)]
    public void WhatIsWornAgainstSpellsCountsWhatIsAdded(string? weapon)
    {
        var (hero, foe) = (Hero(worn: weapon is null ? null : Holding(weapon)), Foe(worn: new() { Armor = Hexbane, Artifact1 = Coil }));
        var table = Begun(Casts(Spell.Nobody, Charges(1, null)), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        HasMana(foe, 0);
        Bear(foe, Trapped(TrapKind.Sentry, 10, 9), Trapped(TrapKind.FrostGlyph, 25, 9));
        var happened = Swing(table, foe, Lands, Plain);
        var added = BySpells(happened, foe).Single();
        var back = Assert.Single(Losses(happened, "hero"), lost => lost.Element == "none");
        Assert.Equal((Math.Floor(added / 4), "foe", CauseKind.Item), (back.Amount, back.By, back.Cause.Kind));
        Assert.Single(happened.OfType<ManaRestored>(), one => one.Fighter == "foe");
        Assert.Equal([TrapKind.Sentry], happened.OfType<TrapSprung>().Select(sprung => sprung.Trap));
    }

    /// <summary>
    /// What is meant for one hit is the blow's, as in the old game, where the blow had used it up by then: what World Ender and World Saver do for the next attack, a Spell Rune Trap on a shot, a ward for so many hits. What
    /// the charge adds has no part in it and leaves it as it is, so what is shown is what strikes (fault 24).
    /// </summary>
    [Fact]
    public void WhatIsForOneHitIsTheBlows()
    {
        (double Blow, double Added, int Running, Fighter Foe, int Sprung) Of(Effect? next = null, BattleEffect? there = null, string weapon = Sword, string immune = "")
        {
            var (hero, foe) = (Hero(worn: Holding(weapon)), Foe(new() { Resistances = new Dictionary<string, double> { ["none"] = 50, [immune] = 100 } }));
            var table = Skilled(ClassScenes.Runs(0, 0, next is null ? [] : [next]), Casts(Spell.Nobody, Charges(2, null)), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            table.Do(battle => battle.UseSkill("test:skill"));
            if (there is not null)
                Bear(foe, For(99, there));
            var shown = table.Battle.OutlookOf(hero, foe).Single().Damage;
            var happened = Swing(table, foe, Lands, Plain);
            Assert.Equal(shown, Damage(happened, foe));
            var added = BySpells(happened, foe).Single();
            return (shown - added, added, hero.Classes.Running.Count(), foe, happened.OfType<TrapSprung>().Count());
        }
        var plain = Of();
        Assert.True(plain is { Blow: > 20, Added: 500 });
        var ender = Of(new NextDamageOverload { Amount = 100 });
        Assert.InRange(ender.Blow, 2 * plain.Blow, 2 * plain.Blow + 1);
        Assert.True(ender is { Added: 500, Running: 0 });
        Assert.True(Of(new NextDamageUnreducible()) is { Added: 500, Running: 0 });
        // A blow that does nothing hasn't used it up, nor has what was added.
        Assert.True(Of(new NextDamageOverload { Amount = 100 }, immune: "physical") is { Blow: 0, Added: 500, Running: 1 });
        static BattleEffect Halves(int hits) => new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -50, Hits = hits }, hits);
        foreach (var hits in new[] { 1, 2 })
        {
            var warded = Of(there: Halves(hits));
            Assert.Equal((Math.Floor(plain.Blow / 2), 500), (warded.Blow, warded.Added));
            Assert.Equal(hits - 1, warded.Foe.Effects.Select(timed => timed.Effect).OfType<BattleEffect.Held>().Sum(ward => ward.Hits));
        }
        Assert.True(Of(there: Halves(1), immune: "physical") is { Blow: 0, Added: 500, Foe.Effects: [{ Effect: BattleEffect.Held { Hits: 1 } }] });
        // One against other attacks has no part in either; one for every hit there is counts for both.
        var shots = Of(there: new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -50, Hits = 1, AttackKinds = ["ranged"] }, 1));
        Assert.Equal((plain.Blow, 500, 1), (shots.Blow, shots.Added, shots.Foe.Effects.Count));
        Assert.Equal(250, Of(there: new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -50 })).Added);
        // A shot's rune goes off once, for the arrow; with two charges on it too.
        var shot = Of(weapon: Bow);
        var turned = Of(there: new BattleEffect.Trap(TrapKind.SpellRune, 50) { Left = 9 }, weapon: Bow);
        Assert.True(turned.Blow < shot.Blow && turned is { Added: 500, Sprung: 1, Foe.Effects: [{ Effect: BattleEffect.Trap { Left: 8 } }] });
    }

    static TimedEffect Bearing(string status, int ends = 9) => new($"status:{status}", status, new BattleEffect.Status(status, Rules.Elements.Statuses[status], 1, 1, 0, [])) { Ends = ends };

    /// <summary>The second weapon's blow is a part of the same attack: it is charged for its share, a quarter, and both together use the charge once (GM7-93).</summary>
    [Fact]
    public void TheOffHandStrikesWithItsShareOfIt()
    {
        var (hero, foe) = (Hero(worn: Holding(Dagger, Dagger)), Foe());
        Bear(foe, For(99, new BattleEffect.DefenseFlat(DefenseKeys.Armor, 80)));
        var table = Begun(Casts(Spell.Nobody, Charges(3, null, Puts(SpellPart.Other, "burning", 2) with { Chance = 50, SharePercent = 10 }) with { ArmorPiercePercent = 50 }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        var shown = table.Battle.OutlookOf(hero, foe);
        var happened = Swing(table, foe, Lands, Plain, 0.499, Lands, Plain, 0.499);
        Assert.Equal((2, 2), (happened.OfType<StrikeLanded>().Count(), ChargeOn(hero)!.Left));
        Assert.Equal([1000, 250], BySpells(happened, foe));
        // What the one who picks a target is shown has both in it, and the Armor both pass by.
        Assert.Equal(Damage(happened, foe), shown.Sum(strike => strike.Damage));
        // The first hand misses and the second lands: that uses one too. What it leaves comes by its whole chance.
        foe.Effects = [];
        happened = Swing(table, foe, Misses, Lands, Plain, 0.499);
        Assert.Equal([250], BySpells(happened, foe));
        Assert.Equal((1, "burning"), (ChargeOn(hero)!.Left, Borne(foe)));
        Assert.Equal(Math.Floor((ByBlow(happened, foe) + 250) * 0.1 + 1e-9), Math.Floor(Status(foe, "burning").Amount + 1e-9));
        // Neither lands: it is there still.
        table.UntilNextTurnOf(hero);
        Assert.Empty(BySpells(Swing(table, foe, Misses, Misses), foe));
        Assert.Equal(1, ChargeOn(hero)!.Left);
    }

    /// <summary>A blow that fells its target used the charge up, and what it would have added has nobody to strike.</summary>
    [Fact]
    public void ABlowThatFellsUsesTheChargeUp()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Nobody, Charges(1, null, new SpellPart.Drain { Percent = 50 }, Puts(SpellPart.Other, "hexed"))), hero, foe, Foe(id: "other"));
        table.Cast();
        table.UntilNextTurnOf(hero);
        Hurt(foe, 1);
        var happened = Swing(table, foe, Lands, Plain, NoArtifact);
        Assert.Contains(happened, one => one is Fell);
        Assert.Empty(BySpells(happened, foe));
        Assert.Null(ChargeOn(hero));
    }

    /// <summary>An attack that strikes several is one attack: each of them takes what the charge adds, and it is used once (Vulcanic Charge's way over all enemies).</summary>
    [Fact]
    public void AnAttackThatStrikesSeveralUsesItOnce()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Nobody, Charges(2, null)), ["sweep"] = Casts(Spell.Nobody, new SpellPart.WeaponAttack { To = SpellPart.AllEnemies }) }), hero, foe, other);
        table.Cast();
        table.UntilNextTurnOf(hero);
        var happened = table.Do(battle => battle.Cast("sweep"), Lands, Plain, Lands, Plain);
        Assert.All(new[] { foe, other }, struck => Assert.Equal([1000], BySpells(happened, struck).Where(lost => lost > 0)));
        Assert.Equal(1, ChargeOn(hero)!.Left);
    }

    /// <summary>So is a skill's sweep, whether the skill makes it as it is used or as it ends: one attack is used, and the next that misses keeps the rest.</summary>
    [Theory]
    [InlineData(ClassTrigger.Use)]
    [InlineData(ClassTrigger.End)]
    public void ASkillsSweepUsesItOnce(string moment)
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var skill = ClassScenes.Runs(0, 1) with { Triggers = [new() { When = moment, Effects = [ClassScenes.To(AppliedEffect.AllEnemies, new WeaponStrike())] }] };
        var table = Skilled(skill, Casts(Spell.Nobody, Charges(3, null), Waits(At.Attacks, 9, new SpellPart.Mana { To = SpellPart.Self, Percent = 1 })), hero, foe, other);
        table.Cast();
        HasMana(hero, 0);
        double[] draws = [Lands, Plain, Lands, Plain];
        var happened = table.Do(battle => battle.UseSkill("test:skill"), moment == ClassTrigger.Use ? draws : []);
        if (moment == ClassTrigger.End)
            happened = table.UntilNextTurnOf(hero, draws);
        Assert.All(new[] { foe, other }, struck => Assert.Equal([1000], BySpells(happened, struck)));
        // One attack for what waits for one, too.
        Assert.Single(happened.OfType<ManaRestored>());
        Assert.Equal(2, ChargeOn(hero)!.Left);
        Swing(table, foe, Misses);
        Assert.Equal(2, ChargeOn(hero)!.Left);
    }

    /// <summary>A sweep for whom nobody is there is no attack.</summary>
    [Fact]
    public void ASweepThatStrikesNobodyIsNoAttack()
    {
        var hero = Hero();
        var sweep = new ClassTrigger { When = ClassTrigger.End, Races = ["undead"], Effects = [ClassScenes.To(AppliedEffect.AllEnemies, new WeaponStrike())] };
        var table = Skilled(ClassScenes.Runs(0, 1) with { Triggers = [sweep] }, Casts(Spell.Nobody, Waits(At.Attacks, 9, new SpellPart.Mana { To = SpellPart.Self, Percent = 1 })), hero, Foe());
        table.Cast();
        HasMana(hero, 0);
        table.Do(battle => battle.UseSkill("test:skill"));
        Assert.DoesNotContain(table.UntilNextTurnOf(hero), one => one is ManaRestored);
    }

    /// <summary>What the one who picks a target is shown counts the charge as the blow will: critical or not, by the target's resistance.</summary>
    [Fact]
    public void TheOutlookOfAnAttackHasTheChargeInIt()
    {
        foreach (var (critical, draw) in new[] { (false, Plain), (true, 0.0) })
        {
            var (hero, foe) = (Hero(worn: Holding(Sword)), Foe(Resisting("none", 30)));
            Bear(foe, For(99, new BattleEffect.DefenseFlat(DefenseKeys.Armor, 80)));
            var table = Begun(Casts(Spell.Nobody, Charges(2, null) with { ArmorPiercePercent = 50, More = [More(10)] }), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            var strike = table.Battle.OutlookOf(hero, foe).Single();
            var happened = Swing(table, foe, Lands, draw);
            Assert.Equal(Damage(happened, foe), critical ? strike.CriticalDamage : strike.Damage);
            Assert.Equal([770], BySpells(happened, foe));
        }
    }

    /// <summary>What the armour has gathered goes with the blow and with what the charge adds; what waits for the attack is no part of it.</summary>
    [Fact]
    public void WhatTheArmourGatheredGoesWithACharge()
    {
        const string Cycle = "armor-masterwork-seventh-cycle-40-hmmyt-hmslk-hmbor-s1", Stored = $"{Cycle}/damage-charge";
        double[] Of(SpellPart part, params double[] draws)
        {
            var (hero, foe) = (Hero(worn: new() { PrimaryHand = Sword, Armor = Cycle }), Foe());
            hero.Tally = hero.Tally with { Charges = new Dictionary<string, int> { [Stored] = 3 } };
            var table = Begun(Casts(Spell.Nobody, part), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            var happened = Swing(table, foe, draws);
            Assert.Equal(0, hero.Tally.Charges.GetValueOrDefault(Stored));
            return BySpells(happened, foe);
        }
        // Three wounds are 30 % more.
        Assert.Equal([1300], Of(Charges(1, null), Lands, Plain));
        Assert.Equal([1000], Of(Waits(At.Attacks, 9, Strikes(SpellPart.AllEnemies)), Misses));
    }

    /// <summary>The ranks bought for a charge's penetration (GM7-1) are for the damage it adds: 10 points of the resistance to its element each.</summary>
    [Fact]
    public void AChargesRanksPassByResistance()
    {
        double Of(double resistance, int ranks)
        {
            var spell = Known("flame-blade-fire-support");
            Assert.Contains(Spell.AugmentPenetration, spell.Augments);
            var (hero, foe) = (Hero(), Foe(Resisting("fire", resistance)));
            var table = Begun(spell, hero, foe);
            Knowing(hero, new KnownSpell { Id = Id, Ranks = ranks == 0 ? new Dictionary<string, int>() : new Dictionary<string, int> { [Spell.AugmentPenetration] = ranks } });
            table.Cast(hero);
            table.UntilNextTurnOf(hero);
            return BySpells(Swing(table, foe, Lands, Plain, Fails), foe).Single();
        }
        Assert.Equal((600, 800, 1000), (Of(40, 0), Of(40, 2), Of(40, 5)));
    }

    /// <summary>Of two charges both strike, what came first first; the same spell again gives what it gives anew (GM5-8).</summary>
    [Fact]
    public void SeveralChargesLieSideBySide()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Nobody, Charges(1, null) with { Percent = 10 }, Charges(3, null) with { Percent = 20 }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        Assert.Equal([100, 200], BySpells(Swing(table, foe, Lands, Plain), foe));
        Assert.Equal([200], BySpells(Swing(table, foe, Lands, Plain), foe));
        table.CastAgain(hero);
        Assert.Equal([1, 3], hero.Effects.Select(timed => ((BattleEffect.Charge)timed.Effect).Left));
        // One that an answer gives lies beside the one the cast gave.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Casts(Spell.Nobody, Charges(1, null) with { Percent = 10 }, Waits(At.Struck, 9, Charges(1, null) with { To = SpellPart.Bearer, Percent = 20 })), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        Swing(table, hero, Lands, Plain);
        table.UntilNextTurnOf(hero);
        Assert.Equal([100, 200], BySpells(Swing(table, foe, Lands, Plain), foe));
    }

    // ---------- Answers to a blow ----------

    /// <summary>Burning Cloak: "melee attackers take [X] Fire damage, with a 50% chance to be set Burning for 2 turns": 15 % of [X] (GM7-7), for 2 turns, whatever the blow took.</summary>
    [Fact]
    public void ACloakAnswersEveryMeleeBlow()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known("burning-cloak-fire-support"), hero, foe);
        table.Cast();
        Assert.Equal((hero.Turns + 2, "hero"), (hero.Effects.Single().Ends, hero.Effects.Single().By));
        table.UntilNextTurnOf(foe);
        var happened = Swing(table, hero, Lands, Plain, 0.499);
        Assert.Equal([1000], BySpells(happened, foe));
        Assert.Equal(("fire", "hero", "Burning Cloak"), Losses(happened, "foe").Single() is { } lost ? (lost.Element, lost.By, lost.Cause.Name) : default);
        Assert.Equal((150, foe.Turns + 2), (Status(foe, "burning").Amount, On(foe, "burning")!.Ends));
        // Each blow; one that takes nothing too; none that misses.
        hero.Barrier = 1e6;
        Assert.Equal([1000], BySpells(Swing(table, hero, Lands, Plain, 0.5), foe));
        Assert.Empty(BySpells(Swing(table, hero, Misses), foe));
    }

    /// <summary>"Melee attackers": no arrow and no spell; without a kind every attack and every spell that strikes is one.</summary>
    [Fact]
    public void AnAnswerIsToTheKindsOfAttackItNames()
    {
        double[] Of(IReadOnlyList<string>? kinds, string? weapon, bool spell = false, bool strikes = true)
        {
            var (hero, foe) = (Hero(), Foe(worn: weapon is null ? null : Holding(weapon)));
            var table = Begun(RulesWith(new Dictionary<string, Spell>
            {
                [Id] = Casts(Spell.Nobody, Waits(At.Struck, 9, Strikes(SpellPart.Other)) with { AttackKinds = kinds }), ["bolt"] = Casts(Spell.Enemy, strikes ? Strikes(SpellPart.Target, 10) : Puts(SpellPart.Target, "hexed")),
            }), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(foe);
            return BySpells(spell ? table.Do(battle => battle.Cast("bolt", hero), [Hits, .. strikes ? Array.Empty<double>() : [Comes]]) : Swing(table, hero, Lands, Plain), foe);
        }
        Assert.Equal((1, 0, 0), (Of(["melee"], null).Length, Of(["melee"], Bow).Length, Of(["melee"], null, spell: true).Length));
        Assert.Equal((0, 1, 1), (Of(["ranged", "spell"], null).Length, Of(["ranged", "spell"], Bow).Length, Of(["ranged", "spell"], null, spell: true).Length));
        Assert.Equal((1, 1, 1), (Of(null, null).Length, Of(null, Bow).Length, Of(null, null, spell: true).Length));
        // A spell that only leaves something hasn't struck.
        Assert.Empty(Of(null, null, spell: true, strikes: false));
    }

    /// <summary>Oneself, in what waits on an ally, is whoever cast it; and what one of one's own side does to one is no attack to answer.</summary>
    [Fact]
    public void WhatWaitsOnAnAllyMayBeForItsCaster()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Ally, Waits(At.Struck, 9, Heals(SpellPart.Self)) with { To = SpellPart.Ally }), ["burst"] = Casts(Spell.Nobody, Strikes(SpellPart.Self, 1)) }), hero, friend, foe);
        table.Cast(friend);
        table.UntilNextTurnOf(friend);
        Hurt(hero, 100);
        Assert.DoesNotContain(table.Do(battle => battle.Cast("burst")), one => one is HpRestored);
        table.UntilNextTurnOf(foe);
        Assert.Equal(1000, Healed(Swing(table, friend, Lands, Plain), "hero"));
    }

    /// <summary>Phoenix Ward: "the whole party": whoever is struck answers themselves, when its caster has fallen too.</summary>
    [Fact]
    public void AWardOnTheWholePartyAnswersForWhomeverIsStruck()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Known("phoenix-ward-fire-support"), hero, friend, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        foreach (var struck in new[] { hero, friend })
        {
            var happened = Swing(table, struck, Lands, Plain, struck == hero ? 0.299 : 0.3);
            Assert.Equal((struck.Id, 1000), Losses(happened, "foe").Single() is { } lost ? (lost.By, lost.Amount) : default);
        }
        Assert.Equal("burning", Borne(foe));
        Hurt(hero, 0);
        table.UntilNextTurnOf(foe);
        Assert.Equal([1000], BySpells(Swing(table, friend, Lands, Plain, Fails), foe));
    }

    /// <summary>Static Veil: Evasion +15 % for as long, and a chance to Shock whoever strikes. An answer sets off no reaction and draws no miss (GM7-23, "Only a cast spell reacts").</summary>
    [Fact]
    public void AnAnswerIsNoSpellByItself()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known("static-veil-lightning-support"), hero, foe);
        table.Cast();
        Assert.Contains(hero.Effects, timed => timed.Effect is BattleEffect.DefensePercent { Amount: 15 });
        table.UntilNextTurnOf(foe);
        Bear(foe, Bearing("soaked"), For(9, Dodging));
        var happened = Swing(table, hero, Lands, Plain, 0.499);
        Assert.Equal([1000], BySpells(happened, foe));
        Assert.DoesNotContain(happened, one => one is ElementsReacted or SpellMissed);
        Assert.Contains("shocked", Borne(foe), StringComparison.Ordinal);
    }

    /// <summary>
    /// To the attacker an answer is an enemy's spell that strikes them, as in the old game: their own traps go off, a Hexbane Coat sends a quarter back, a Stormcatcher Coil feeds on it. What a spell has left waiting on them
    /// for a blow doesn't answer it.
    /// </summary>
    [Fact]
    public void WhatIsLaidAgainstSpellsCountsAnAnswer()
    {
        var (hero, foe) = (Hero(), Foe(worn: new() { Armor = Hexbane, Artifact1 = Coil }));
        var table = Begun(Casts(Spell.Nobody, Waits(At.Struck, 9, Strikes(SpellPart.Other))), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        HasMana(foe, 0);
        Bear(foe, Trapped(TrapKind.SpellRune, 50), Trapped(TrapKind.Sentry, 10), Trapped(TrapKind.FrostGlyph, 25), For(9, new BattleEffect.Trigger(Waits(At.Struck, 9, Strikes(SpellPart.Other)), new("none", 1000, 0, 0)), "answer"));
        var happened = Swing(table, hero, Lands, Plain);
        Assert.Equal([TrapKind.SpellRune, TrapKind.Sentry, TrapKind.FrostGlyph], happened.OfType<TrapSprung>().Select(sprung => sprung.Trap));
        var answer = BySpells(happened, foe).Single();
        Assert.InRange(answer, 1, 500);
        Assert.Equal((Math.Floor(answer / 4), "foe"), Losses(happened, "hero").Single(lost => lost.Element == "none") is { } back ? (back.Amount, back.By) : default);
        Assert.Empty(BySpells(happened, hero));
        Assert.Single(happened.OfType<ManaRestored>(), one => one.Fighter == "foe");
    }

    static readonly BattleEffect Dodging = new BattleEffect.SpellsMissPercent(100);

    /// <summary>Two who both answer: the blow is answered, the answer isn't, and neither calls the other again. Losses that answer losses end as well.</summary>
    [Fact]
    public void NoTwoAnswersCallEachOther()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Nobody, Waits(At.Struck, 9, Strikes(SpellPart.Other)), Waits(At.Hurt, 9, Strikes(SpellPart.AllEnemies, 10))), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        table.Cast();
        // The hero is hurt (100 to the foe, who is hurt: 100 to the hero, whose loss is being answered), then answers the blow (1000, whose loss is answered: 100 to the hero, 100 to the foe).
        var happened = Swing(table, hero, Lands, Plain);
        Assert.Equal([100, 1000, 100], BySpells(happened, foe));
        Assert.Equal([100, 100], BySpells(happened, hero));
        Assert.Equal((2, 2), (hero.Effects.Count, foe.Effects.Count));
    }

    /// <summary>Crimson Shroud: "melee attackers take [X] Blood damage, with a 50% chance to Bleed, and you heal for half of what they take": of the answer's own damage, not of the blow.</summary>
    [Fact]
    public void AnAnswersDrainGoesByWhatTheAttackerTook()
    {
        var (hero, foe) = (Hero(), Foe(Resisting("none", 20)));
        var table = Begun(Casts(Spell.Nobody, Waits(At.Struck, 2, Strikes(SpellPart.Other), Puts(SpellPart.Other, "bleeding") with { Chance = 50 }, new SpellPart.Drain { Percent = 50 }) with { AttackKinds = ["melee"] }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        Hurt(hero, 5000);
        Assert.Equal(400, Healed(Swing(table, hero, Lands, Plain, 0.499), "hero"));
        Assert.Equal("bleeding", Borne(foe));
        // Before an own hit a share is the blow's.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Casts(Spell.Nobody, Waits(At.Struck, 2, new SpellPart.Heal { To = SpellPart.Bearer, DamagePercent = 50 })), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        var happened = Swing(table, hero, Lands, Plain);
        Assert.Equal(Math.Floor(Damage(happened, hero) / 2), Healed(happened, "hero"));
    }

    /// <summary>Sapling Guard: "the first enemy to strike is Rooted"; Black Sanctuary: "the next": once, and then it is gone. Frost Armor, Eclipse Mantle: a status without damage.</summary>
    [Fact]
    public void AnAnswerMayBeForSoManyTimes()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Nobody, Waits(At.Struck, 9, Puts(SpellPart.Other, "hexed")) with { Uses = 2 }), hero, foe);
        table.Cast();
        for (var left = 1; left >= 0; left--)
        {
            table.UntilNextTurnOf(foe);
            foe.Effects = [];
            Assert.Empty(BySpells(Swing(table, hero, Lands, Plain, Fails), foe));
            Assert.Equal(("hexed", left == 0 ? 0 : 1), (Borne(foe), hero.Effects.Count));
        }
        foe.Effects = [];
        table.UntilNextTurnOf(foe);
        Swing(table, hero, Lands, Plain);
        Assert.Equal("", Borne(foe));
    }

    /// <summary>So many times in one of its bearer's turns: the count is of the turn it is in, and begins anew with the next.</summary>
    [Fact]
    public void AnAnswerMayBeForSoManyTimesATurn()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Nobody, Waits(At.Struck, 9, Strikes(SpellPart.Other)) with { UsesEachTurn = 1 }), hero, foe);
        table.Cast();
        for (var turn = 0; turn < 2; turn++)
        {
            table.UntilNextTurnOf(foe);
            Assert.Equal(1, BySpells(Swing(table, hero, Lands, Plain), foe).Length);
            Assert.Empty(BySpells(Swing(table, hero, Lands, Plain), foe));
        }
        // Twice, whoever strikes.
        (hero, foe) = (Hero(), Foe());
        var other = Foe(id: "other");
        table = Begun(Casts(Spell.Nobody, Waits(At.Struck, 9, Strikes(SpellPart.Other)) with { UsesEachTurn = 2 }), hero, foe, other);
        table.Cast();
        table.UntilNextTurnOf(foe);
        Assert.Equal([1, 1], new[] { 0, 0 }.Select(_ => BySpells(Swing(table, hero, Lands, Plain), foe).Length));
        table.UntilNextTurnOf(other);
        Assert.Empty(BySpells(Swing(table, hero, Lands, Plain), other));
    }

    /// <summary>Whoever the answer fells is gone, and one who has fallen by the blow answers nothing (GM5-7).</summary>
    [Fact]
    public void TheFallenAnswerNothing()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Casts(Spell.Nobody, Waits(At.Struck, 9, Strikes(SpellPart.Other)) with { To = SpellPart.AllAllies }), hero, friend, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        Hurt(friend, 1);
        Assert.Empty(BySpells(Swing(table, friend, Lands, Plain), foe));
        Hurt(foe, 5);
        Assert.Contains(Swing(table, hero, Lands, Plain, NoArtifact), one => one is Fell { Fighter: "foe" });
        // Nor does what is its caster's doing come for one who has fallen, and nobody answers an attacker who has fallen by the answer before.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Begun(Casts(Spell.Nobody, Waits(At.Hurt, 9, Heals(SpellPart.Self)) with { To = SpellPart.AllAllies }, Waits(At.Struck, 9, Strikes(SpellPart.Other)), Waits(At.Struck, 9, Heals(SpellPart.Self))), hero, friend, foe, Foe(id: "other"));
        table.Cast();
        table.UntilNextTurnOf(foe);
        (hero.Sheet, foe.Sheet) = (hero.Sheet with { Hp = 5000 }, foe.Sheet with { Hp = 5 });
        Hurt(friend, 1);
        Assert.Equal(0, Healed(Swing(table, friend, Lands, Plain), "hero"));
        // (One healing: of the loss.)
        Assert.Equal([1000], Swing(table, hero, Lands, Plain, NoArtifact).OfType<HpRestored>().Select(healed => healed.Amount));
        // Whoever falls by a spell of their own has cast it, but nothing comes of that any more, not what another gave them either.
        (hero, friend, foe) = (Hero(), Friend(), Foe());
        table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Nobody, Waits(At.Casts, 9, Strikes(SpellPart.AllEnemies)) with { To = SpellPart.AllAllies }), ["burst"] = Casts(Spell.Nobody, Strikes(SpellPart.Self, 1)) }), hero, friend, foe);
        table.Cast();
        table.UntilNextTurnOf(friend);
        Assert.Equal([1000], BySpells(table.Do(battle => battle.Cast("burst")), foe));
        table.UntilNextTurnOf(friend);
        Hurt(friend, 1);
        Assert.Empty(BySpells(table.Do(battle => battle.Cast("burst")), foe));
        Assert.False(friend.Alive);
    }

    // ---------- Answers to a miss ----------

    /// <summary>
    /// Aerial Riposte: "every attack that misses you is answered with [X] Wind damage": each of them, not one a turn, of any weapon; and by the record, which names no kind of attack, a spell that misses
    /// too (GM7-80, open).
    /// </summary>
    [Fact]
    public void EveryMissIsAnswered()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("aerial-riposte-wind-support"), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target, 10)) }), hero, friend, foe);
        table.Cast();
        Assert.Contains(hero.Effects, timed => timed.Effect is BattleEffect.DefensePercent { Amount: 20 });
        table.UntilNextTurnOf(foe);
        for (var miss = 0; miss < 2; miss++)
        {
            var happened = Swing(table, hero, Misses);
            Assert.Equal([1000], BySpells(happened, foe));
            Assert.Equal(("wind", "hero"), Losses(happened, "foe").Single() is { } lost ? (lost.Element, lost.By) : default);
        }
        // Not one that hits, nor one that misses somebody else.
        table.UntilNextTurnOf(foe);
        Assert.Empty(BySpells(Swing(table, hero, Lands, Plain), foe));
        Assert.Empty(BySpells(Swing(table, friend, Misses), foe));
        (hero, foe) = (Hero(), Foe());
        table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("aerial-riposte-wind-support"), ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target, 10)) }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        Bear(hero, For(9, Dodging));
        var missed = table.Do(battle => battle.Cast("bolt", hero), Hits);
        Assert.Equal("SpellCast ManaLost SpellMissed HpLost", Told(missed));
        Assert.Equal([1000], BySpells(missed, foe));
        // One that is for some kinds of attack is for those alone.
        foreach (var weapon in new[] { Sword, Bow })
        {
            (hero, foe) = (Hero(), Foe(worn: Holding(weapon)));
            table = Begun(Casts(Spell.Nobody, Waits(At.Missed, 9, Strikes(SpellPart.Other)) with { AttackKinds = ["melee"] }), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(foe);
            Assert.Equal(weapon == Sword ? 1 : 0, BySpells(Swing(table, hero, Misses), foe).Length);
        }
    }

    /// <summary>
    /// "Every enemy attack that misses you": an attack with two weapons is one, and has missed if neither hand hit (GM7-101). One that a skill makes, or a spell with the weapon, is one too.
    /// </summary>
    [Fact]
    public void AnAttackMissesWithBothHands()
    {
        IReadOnlyList<BattleEvent> Of(Func<Battle, Fighter, IReadOnlyList<BattleEvent>> action, params double[] draws)
        {
            var (hero, foe) = (Hero(), Foe(worn: Holding(Dagger, Dagger)));
            var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("aerial-riposte-wind-support"), ["sweep"] = Casts(Spell.Nobody, new SpellPart.WeaponAttack { To = SpellPart.AllEnemies }) },
                classes: sheet => sheet.Attributes.Speed == 61 ? ClassScenes.Skills(ClassScenes.Does(ClassScenes.Target(new WeaponStrike()))) : ClassKit.None), hero, Friend(), foe);
            table.Cast();
            table.UntilNextTurnOf(foe);
            return table.Do(battle => action(battle, hero), draws);
        }
        IReadOnlyList<BattleEvent> Attacks(params double[] draws) => Of((battle, hero) => battle.Attack(hero), draws);
        static List<double> Answers(IReadOnlyList<BattleEvent> happened) => [.. Losses(happened, "foe").Where(lost => lost.Cause.Kind == CauseKind.Spell).Select(lost => lost.Amount)];

        // After the second hand has missed as well.
        Assert.Equal("AttackBegan StrikeMissed StrikeMissed HpLost", Told(Attacks(Misses, Misses)));
        Assert.Equal([1000], Answers(Attacks(Misses, Misses)));
        Assert.Empty(Answers(Attacks(Lands, Plain, Misses)));
        Assert.Empty(Answers(Attacks(Misses, Lands, Plain)));
        Assert.Equal([1000], Answers(Of((battle, hero) => battle.UseSkill("test:skill", hero), Misses)));
        Assert.Empty(Answers(Of((battle, hero) => battle.UseSkill("test:skill", hero), Lands, Plain)));
        // Of a sweep whoever was missed answers.
        Assert.Equal([1000], Answers(Of((battle, _) => battle.Cast("sweep"), Misses, Lands, Plain)));
        Assert.Empty(Answers(Of((battle, _) => battle.Cast("sweep"), Lands, Plain, Misses)));
    }

    /// <summary>A caster whom the answer to a miss fells does nothing more (GM5-7): nobody else is missed or struck, and nothing is drawn for them.</summary>
    [Fact]
    public void WhoFallsByTheAnswerToAMissStrikesNoMore()
    {
        (Fighter Hero, IReadOnlyList<BattleEvent> Happened) Of(Spell spell, bool falling, bool later, params double[] draws)
        {
            var (hero, foe, other, third) = (Hero(), Foe(), Foe(id: "other"), Foe(id: "third"));
            var table = Begun(spell, hero, Friend(), foe, other, third);
            if (later)
                table.Cast(null, Hits, Hits, Hits);
            if (falling)
                Hurt(foe, 10);
            foreach (var enemy in new[] { other, third })
                Bear(enemy, For(99, Dodging), For(99, new BattleEffect.Trigger(Waits(At.Missed, 9, Strikes(SpellPart.Other)), new("wind", 1e6, 0, 0)), "answer"));
            return (hero, later ? table.UntilNextTurnOf(hero, draws) : table.Cast(spell.Target == Spell.Enemy ? foe : null, draws));
        }
        var (hero, happened) = Of(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)), false, false, Hits, Hits);
        Assert.False(hero.Alive);
        Assert.Equal("other", Assert.Single(happened.OfType<SpellMissed>()).Target);
        Assert.Empty(Losses(happened, "foe"));
        // Whoever is first asked as the strike comes: "if it defeats it, the others".
        (hero, happened) = Of(Casts(Spell.Enemy, Strikes(SpellPart.Target), Strikes(SpellPart.OtherEnemies) with { When = new() { Defeated = true } }), true, false, Hits, Hits, NoArtifact);
        Assert.False(hero.Alive);
        Assert.Equal("other", Assert.Single(happened.OfType<SpellMissed>()).Target);
        // A strike that comes later.
        (hero, happened) = Of(Known("null-star-basic-damage"), false, true, Hits, Hits);
        Assert.False(hero.Alive);
        Assert.Equal("other", Assert.Single(happened.OfType<SpellMissed>()).Target);
        Assert.Empty(Losses(happened, "foe"));
    }

    // ---------- At the start of turns ----------

    /// <summary>
    /// Arcane Cataclysm: "it strikes them again at the start of your next turn for half of that": once, everybody who stands then, each with a miss of their own to draw, and as the spell's own strike it
    /// sets off reactions (GM7-23) and is answered.
    /// </summary>
    [Fact]
    public void ALaterStrikeIsTheSpellsOwn()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Known("arcane-cataclysm-basic-damage"), hero, foe, other);
        Assert.Equal([1000], BySpells(table.Cast(null, Hits, Hits), foe));
        Bear(other, For(9, Dodging));
        var happened = table.UntilNextTurnOf(hero, Hits, Hits);
        Assert.Equal([500], BySpells(happened, foe));
        Assert.Equal("hero", Losses(happened, "foe").Single().By);
        Assert.Empty(BySpells(happened, other));
        Assert.Contains(happened, one => one is SpellMissed { Target: "other" });
        Assert.Empty(hero.Effects);
        Assert.Empty(BySpells(table.UntilNextTurnOf(hero), foe));
        // By who holds the Golden Apex it is split light, by three draws, which nobody takes as the turns to come are looked at.
        (hero, foe) = (Hero(worn: Holding("weapon-masterwork-golden-apex-40-imdia3-hfsta-elwht")), Foe());
        table = Begun(Casts(Spell.Nobody, Waits(At.TurnStart, 2, Strikes(SpellPart.AllEnemies))) with { Element = "basic" }, hero, foe);
        table.Cast();
        Assert.Equal(6, table.Battle.Forecast(6).Count);
        Assert.Single(table.UntilNextTurnOf(hero, Hits, 0, 0.5, 0.9), one => one is LightSplit);
        // Ball Lightning on the Soaked.
        (hero, foe) = (Hero(), Foe());
        table = Begun(Known("ball-lightning-lightning-damage"), hero, foe);
        table.Cast();
        Bear(foe, Bearing("soaked"));
        Assert.Contains(table.UntilNextTurnOf(hero, 0, Hits, Fails), one => one is ElementsReacted);
    }

    /// <summary>Null Star: "at the start of each of your next 2 turns it strikes them again for 55% of that and Exposes them" for 2 turns.</summary>
    [Fact]
    public void AStarStrikesInEachOfTheNextTurns()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known("null-star-basic-damage"), hero, foe);
        table.Cast(null, Hits);
        for (var turn = 0; turn < 2; turn++)
        {
            foe.Effects = [];
            Assert.Equal([550], BySpells(table.UntilNextTurnOf(hero, Hits, Fails), foe));
            Assert.Equal(("exposed", foe.Turns + 3), (Borne(foe), On(foe, "exposed")!.Ends));
        }
        Assert.Empty(BySpells(table.UntilNextTurnOf(hero), foe));
    }

    /// <summary>Ball Lightning: "at the start of each of your turns it strikes a random enemy for [X] Lightning damage, with a 20% chance to Shock": three turns, whom it strikes drawn each time, and Shocked is whoever was struck.</summary>
    [Fact]
    public void ABallStrikesOneDrawnEachTurn()
    {
        var (hero, foe, other) = (Hero(), Foe(), Foe(id: "other"));
        var table = Begun(Known("ball-lightning-lightning-damage"), hero, foe, other);
        Assert.Equal("SpellCast ManaLost EffectBegan", Told(table.Cast()));
        foreach (var (draw, struck, spared) in new[] { (0.4, foe, other), (0.6, other, foe), (0.6, other, foe) })
        {
            var happened = table.UntilNextTurnOf(hero, draw, Hits, 0.199);
            Assert.Equal([1000], BySpells(happened, struck));
            Assert.Empty(BySpells(happened, spared));
            Assert.Equal(("shocked", ""), (Borne(struck), Borne(spared)));
        }
        Assert.Empty(hero.Effects);
        // The look ahead draws nothing: whom of two it strikes isn't foretold, but one alone it does, who falls of it.
        table.CastAgain(hero);
        Hurt(foe, 10);
        Assert.Equal(["foe", "other", "hero", "foe"], table.Battle.Forecast(4));
        Hurt(other, 0);
        Assert.Equal(["foe"], table.Battle.Forecast(4));
    }

    /// <summary>What fell on the way is struck no more, and a caster who falls takes what waits on them along (GM5-7).</summary>
    [Fact]
    public void WhatWaitsOnTheFallenIsGone()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Known("arcane-cataclysm-basic-damage"), hero, friend, foe);
        table.Cast(null, Hits);
        Hurt(hero, 0);
        table.UntilNextTurnOf(friend);
        Assert.Empty(BySpells(table.UntilNextTurnOf(friend), foe));
    }

    // ---------- On an enemy ----------

    /// <summary>Suffocate: "at the start of each of its next 2 turns it chokes for 60% of that again"; Volt Pike once for 40 %: a loss like Burning's, that sets off no reaction and nothing answers (GM7-P9).</summary>
    [Theory]
    [InlineData("suffocate-wind-damage", 600, 2)]
    [InlineData("volt-pike-lightning-damage", 400, 1)]
    public void ATollIsTakenAtTheStartOfItsBearersTurns(string id, double toll, int turns)
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known(id), hero, foe);
        table.Cast(foe, Hits);
        Assert.Equal(("hero", true), (foe.Effects.Single().By, foe.Effects.Single().Effect.Harmful));
        // The Soaked would be struck by lightning, the Burning fanned by wind; and a spell that struck would spring this and be answered.
        Bear(foe, Bearing("soaked"), Bearing("burning"), For(9, Dodging), new("rune", "Spell Rune", new BattleEffect.Trap(TrapKind.SpellRune, 50, 0, 1)) { By = "foe" },
            For(9, new BattleEffect.Trigger(Waits(At.Struck, 9, Strikes(SpellPart.Other)), new("none", 1000, 0, 0)), "answer"));
        for (var turn = 0; turn < turns; turn++)
        {
            var happened = table.UntilNextTurnOf(foe);
            Assert.Equal([toll], BySpells(happened, foe));
            Assert.Equal("hero", Losses(happened, "foe").Single(lost => lost.Cause.Kind == CauseKind.Spell).By);
            Assert.Empty(Losses(happened, "hero"));
            Assert.DoesNotContain(happened, one => one is ElementsReacted or SpellMissed or TrapSprung);
        }
        Assert.Empty(BySpells(table.UntilNextTurnOf(foe), foe));
        Assert.DoesNotContain(foe.Effects, timed => timed.Key == $"spell:{Id}");
    }

    /// <summary>It goes on when its caster has fallen, as Burning does (GM5-7), and is as large as a hit: resisted, soaked by a barrier, and cured like any harm.</summary>
    [Fact]
    public void ATollIsASizeOfTheSpellsAndGoesOnWithoutItsCaster()
    {
        double[] Of(FighterTraits? traits, Action<Fighter, Fighter> before)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(traits));
            var table = Begun(Known("suffocate-wind-damage"), hero, friend, foe);
            table.Cast(foe, Hits);
            before(hero, foe);
            return BySpells(table.UntilNextTurnOf(foe), foe);
        }
        Assert.Equal([600], Of(null, (hero, _) => Hurt(hero, 0)));
        // As its caster's doing still.
        var (fallen, choked) = (Hero(), Foe());
        var choking = Begun(Known("suffocate-wind-damage"), fallen, Friend(), choked);
        choking.Cast(choked, Hits);
        Hurt(fallen, 0);
        Assert.Equal("hero", Losses(choking.UntilNextTurnOf(choked), "foe").Single().By);
        // What makes only the caster's next hit larger, or lets it through, waits for a hit.
        Assert.Equal([600], Of(null, (hero, _) => Bear(hero, For(9, new BattleEffect.Held(new NextDamageOverload { Amount = 100 })))));
        Assert.Equal([450], Of(Resisting("wind", 25), (hero, _) => Bear(hero, For(9, new BattleEffect.Held(new NextDamageUnreducible())))));
        Assert.Equal([450], Of(Resisting("wind", 25), (_, _) => { }));
        Assert.Equal([100], Of(null, (_, foe) => foe.Barrier = 500));
        // What makes its caster's spells strike harder by then makes it larger, as what makes the one it lies on take more does.
        Assert.Equal([900], Of(null, (hero, _) => Bear(hero, For(9, new BattleEffect.SpellDamagePercent(50)))));
        var (caster, struck) = (Hero(), Foe());
        var cured = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("suffocate-wind-damage"), ["cure"] = Casts(Spell.Nobody, new SpellPart.Cure { To = SpellPart.Self, Amount = 1 }) }), caster, struck);
        cured.Cast(struck, Hits);
        Assert.Equal([600], BySpells(cured.UntilNextTurnOf(struck), struck));
        cured.Do(battle => battle.Cast("cure"), 0);
        Assert.Empty(BySpells(cured.UntilNextTurnOf(struck), struck));
    }

    /// <summary>Glyph of Exposure: "at the start of each of its next 3 turns it is Exposed once more"; Static Cage: "loses 2 AP at the start of each of its turns" for 2 (that it can't flee is A24's).</summary>
    [Fact]
    public void AStatusComesAgainAtTheStartOfEachTurn()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Known("glyph-of-exposure-basic-damage"), hero, foe);
        table.Cast(foe, Hits);
        Assert.Equal("Glyph of Exposure", Borne(foe));
        for (var turn = 0; turn < 3; turn++)
        {
            foe.Effects = [.. foe.Effects.Where(timed => timed.Effect is not BattleEffect.Status)];
            table.UntilNextTurnOf(foe, Fails);
            Assert.Equal((foe.Turns + 2, "hero"), (On(foe, "exposed")!.Ends, On(foe, "exposed")!.By));
        }
        table.UntilNextTurnOf(foe);
        Assert.DoesNotContain(foe.Effects, timed => timed.Effect is BattleEffect.Trigger);

        (hero, foe) = (Hero(), Foe());
        table = Unfinished(Known("static-cage-lightning-damage"), hero, foe);
        table.Cast(foe, Hits);
        for (var turn = 0; turn < 2; turn++)
        {
            Assert.Contains(new ActionPointsLost("foe", 2, ActionPointLoss.Shock), table.UntilNextTurnOf(foe, Fails));
            Assert.Equal(table.Battle.ActionPointsOf(foe) - 2, table.Battle.ActionPoints);
        }
        Assert.DoesNotContain(table.UntilNextTurnOf(foe), one => one is ActionPointsLost);
    }

    /// <summary>Life Current: healing now, and "at the start of each of their next 3 turns, washes away one debuff": one, drawn among all as any cure's, and no more by its element.</summary>
    [Fact]
    public void ACurrentWashesOneOffEachTurn()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Known("life-current-water-support"), hero, friend, foe);
        Hurt(friend, 1);
        Assert.Equal(1000 + MaximaTenth(friend), Healed(table.Cast(friend), "friend"));
        table.UntilNextTurnOf(friend);
        Bear(friend, Bearing("hexed", 99), Bearing("burning", 99), Bearing("chilled", 99), Bearing("cracked", 99));
        // Which it will be isn't drawn as the turns to come are looked at.
        Assert.Equal(6, table.Battle.Forecast(6).Count);
        foreach (var left in new[] { 3, 2 })
        {
            Assert.Single(table.UntilNextTurnOf(friend, 0), one => one is EffectCured);
            Assert.Equal(left, friend.Effects.Count(timed => timed.Effect is BattleEffect.Status));
        }
        // Where there is nothing to wash away nothing is told, nor of a buff to end.
        friend.Effects = [.. friend.Effects.Where(timed => timed.Effect is BattleEffect.Trigger)];
        table.CastAgain(hero, friend);
        table.UntilNextTurnOf(friend);
        Assert.DoesNotContain(table.UntilNextTurnOf(friend), one => one is NothingToCure);
        table = Begun(Casts(Spell.Nobody, Waits(At.TurnStart, 9, new SpellPart.Dispel { To = SpellPart.AllEnemies, Amount = 1 })), hero = Hero(), foe = Foe());
        table.Cast();
        Assert.DoesNotContain(table.UntilNextTurnOf(hero), one => one is NothingToDispel);
    }

    static double MaximaTenth(Fighter fighter) => Math.Floor(fighter.MaxHp!.Value / 10);

    // ---------- Statuses, losses, attacks, spells and healing ----------

    /// <summary>Capacitor: "every time your side Shocks an enemy, you regain 3% of your maximum Mana": by whomever of them and by whatever; not by an enemy's, nor another status.</summary>
    [Fact]
    public void EveryShockOfTheSideFeedsACapacitor()
    {
        var (hero, friend, foe) = (Minded(Hero()), Friend(), Foe());
        var table = Begun(Known("capacitor-lightning-support"), hero, friend, foe);
        table.Cast();
        HasMana(hero, 100);
        var share = Math.Floor(hero.MaxMana!.Value * 3 / 100);
        ManaRestored? Of(Fighter by, Fighter on, string status) => table.Lay(by, on, status).OfType<ManaRestored>().SingleOrDefault();
        Assert.Equal(("hero", share, "Capacitor"), Of(hero, foe, "shocked") is { } own ? (own.Fighter, own.Amount, own.Cause.Name) : default);
        // One who is Shocked already isn't once more.
        Assert.Null(Of(friend, foe, "shocked"));
        foe.Effects = [];
        Assert.Equal(share, Of(friend, foe, "shocked")?.Amount);
        Assert.Equal((null, null), (Of(foe, hero, "shocked"), Of(hero, foe, "exposed")));
        // An answer's too: the friend's veil Shocks whoever strikes it.
        Bear(friend, For(99, new BattleEffect.Trigger(Waits(At.Struck, 9, Puts(SpellPart.Other, "shocked")), new("lightning", 1000, 0, 0)), "veil"));
        table.UntilNextTurnOf(foe);
        foe.Effects = [];
        Assert.Contains(Swing(table, friend, Lands, Plain, Fails), one => one is ManaRestored { Fighter: "hero" });
    }

    /// <summary>One's own statuses alone, whom it was put on the other one of the moment.</summary>
    [Fact]
    public void WhoeverPutsAStatusMayDoMoreWithIt()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Casts(Spell.Nobody, Waits(At.PutsStatus, 9, Strikes(SpellPart.Other, 10)) with { Status = "chilled" }), hero, friend, foe);
        table.Cast();
        Assert.Equal([100], BySpells(table.Lay(hero, foe, "chilled"), foe));
        Assert.Empty(BySpells(table.Lay(friend, foe, "chilled"), foe));
        Assert.Empty(BySpells(table.Lay(hero, foe, "hexed"), foe));
        // One that turns into another is that one put (the third Chilled: Frozen).
        table = Begun(Casts(Spell.Nobody, Waits(At.PutsStatus, 9, Strikes(SpellPart.Other, 10)) with { Status = "frozen" }), hero = Hero(), foe = Foe());
        table.Cast();
        Assert.Empty(BySpells(table.Lay(hero, foe, "chilled"), foe));
        Assert.Empty(BySpells(table.Lay(hero, foe, "chilled"), foe));
        Assert.Equal([100], BySpells(table.Lay(hero, foe, "chilled"), foe));
        table = Begun(Casts(Spell.Nobody, Waits(At.PutsStatus, 9, Strikes(SpellPart.Other, 10)) with { Status = "chilled" }), hero = Hero(), foe = Foe());
        table.Cast();
        // One that didn't take hold was put on nobody.
        Bear(foe, For(9, new BattleEffect.DebuffImmune()));
        Assert.Empty(BySpells(table.Lay(hero, foe, "chilled"), foe));
    }

    /// <summary>Mending Vow: "the next time they are hurt within 3 turns, they are healed for [X]": once, by any loss, and by whoever cast it.</summary>
    [Fact]
    public void AVowHealsWhoeverIsHurtOnce()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Casts(Spell.Ally, Waits(At.Hurt, 3, Heals(SpellPart.Bearer)) with { To = SpellPart.Ally, Uses = 1 }), hero, friend, foe);
        Hurt(friend, 5000);
        table.Cast(friend);
        table.UntilNextTurnOf(foe);
        var happened = Swing(table, friend, Lands, Plain);
        Assert.Equal((1000, "hero"), (Healed(happened, "friend"), happened.OfType<HpRestored>().Single().By));
        Assert.Empty(friend.Effects);
        Assert.Equal(0, Healed(Swing(table, friend, Lands, Plain), "friend"));
        // A barrier that takes it all leaves nobody hurt; and what heals is its caster's doing until they fall, then its bearer's own.
        table.UntilNextTurnOf(hero);
        table.Cast(friend);
        table.UntilNextTurnOf(foe);
        friend.Barrier = 1e6;
        Assert.Equal(0, Healed(Swing(table, friend, Lands, Plain), "friend"));
        Assert.Single(friend.Effects);
        friend.Barrier = 0;
        Hurt(hero, 0);
        happened = Swing(table, friend, Lands, Plain);
        Assert.Equal((1000, "friend"), (Healed(happened, "friend"), happened.OfType<HpRestored>().Single().By));
    }

    /// <summary>Thorn Dominion: "each of your weapon attacks": one for each attack, whether it hits or not, with both hands together too.</summary>
    [Fact]
    public void EachAttackIsOneMoment()
    {
        var (hero, foe) = (Hero(worn: Holding(Dagger, Dagger)), Foe());
        var table = Begun(Casts(Spell.Nobody, Waits(At.Attacks, 9, Strikes(SpellPart.AllEnemies, 10))), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        Assert.Equal([100], BySpells(Swing(table, foe, Lands, Plain, Lands, Plain), foe));
        Assert.Equal([100], BySpells(Swing(table, foe, Misses, Misses), foe));
        // On an ally it is their own doing.
        foreach (var moment in new[] { At.Attacks, At.Hits })
        {
            (hero, foe) = (Hero(), Foe());
            var friend = Friend();
            table = Begun(Casts(Spell.Nobody, Waits(moment, 9, Strikes(SpellPart.AllEnemies, 10)) with { To = SpellPart.AllAllies }), hero, friend, foe);
            table.Cast();
            table.UntilNextTurnOf(friend);
            Assert.Equal("friend", Losses(Swing(table, foe, Lands, Plain), "foe").Single(lost => lost.Cause.Kind == CauseKind.Spell).By);
        }
    }

    /// <summary>The bearer's hits, by weapon or spell: a share of the damage is that hit's, the other one is who was struck, and a spell's strikes are one moment each.</summary>
    [Fact]
    public void EveryHitIsAMomentOfWhoeverStrikes()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell>
        {
            [Id] = Casts(Spell.Nobody, Waits(At.Hits, 9, new SpellPart.Heal { To = SpellPart.Bearer, DamagePercent = 10 }, Puts(SpellPart.Other, "soaked", 2))),
            ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target, 30, 2)),
        }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        Hurt(hero, 100);
        var happened = Swing(table, foe, Lands, Plain, Fails);
        Assert.Equal(Math.Floor(Damage(happened, foe) / 10), Healed(happened, "hero"));
        Assert.Equal("soaked", Borne(foe));
        Assert.Equal([30, 30], table.Do(battle => battle.Cast("bolt", foe), Hits, Fails, Fails).OfType<HpRestored>().Select(healed => healed.Amount));
        Assert.Empty(BySpells(Swing(table, foe, Misses), foe));
        // A drain asks whom that hit struck.
        double Drained(string? status)
        {
            (hero, foe) = (Hero(), Foe());
            table = Begun(Casts(Spell.Nobody, Waits(At.Hits, 9, new SpellPart.Drain { Percent = 100, When = new() { Status = "hexed" } })), hero, foe);
            table.Cast();
            table.UntilNextTurnOf(hero);
            Hurt(hero, 100);
            if (status is not null)
                Bear(foe, Bearing(status));
            happened = Swing(table, foe, Lands, Plain);
            return Healed(happened, "hero") / Math.Floor(Damage(happened, foe));
        }
        Assert.Equal((0, 1), (Drained(null), Drained("hexed")));
    }

    /// <summary>"Every Lightning spell your side casts" (a Storm Elemental's, which A14 brings with it): after the spell, one that misses too, and only of the element.</summary>
    [Fact]
    public void EverySpellOfAnElementIsAMoment()
    {
        var (hero, foe) = (Hero(), Foe());
        var bolt = Casts(Spell.Enemy, Strikes(SpellPart.Target));
        var table = Begun(RulesWith(new Dictionary<string, Spell>
        {
            [Id] = Casts(Spell.Nobody, Waits(At.Casts, 9, Strikes(SpellPart.RandomEnemy, 25)) with { Element = "lightning" }), ["lightning"] = bolt with { Element = "lightning" }, ["fire"] = bolt with { Element = "fire" },
        }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        Assert.Equal([1000, 250], BySpells(table.Do(battle => battle.Cast("lightning", foe), Hits, 0), foe));
        table.UntilNextTurnOf(hero);
        Assert.Equal([1000], BySpells(table.Do(battle => battle.Cast("fire", foe), Hits), foe));
        table.UntilNextTurnOf(hero);
        Bear(foe, For(99, Dodging));
        Assert.Equal([250], BySpells(table.Do(battle => battle.Cast("lightning", foe), Hits, 0), foe));
    }

    /// <summary>When the bearer heals somebody: the other one is who was healed, and only what really came back counts.</summary>
    [Fact]
    public void HealingSomebodyIsAMoment()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Nobody, Waits(At.Heals, 9, new SpellPart.Barrier { To = SpellPart.Other, Percent = 10, Turns = 2 })), ["mend"] = Casts(Spell.Ally, Heals(SpellPart.Ally)) }), hero, friend, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        table.Do(battle => battle.Cast("mend", friend));
        Assert.Equal(0, friend.BarrierTotal);
        table.UntilNextTurnOf(hero);
        Hurt(friend, 100);
        table.Do(battle => battle.Cast("mend", friend));
        Assert.Equal((100, 0), (friend.BarrierTotal, hero.BarrierTotal));
        // What was healed is no damage a share could be of.
        table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Nobody, Waits(At.Heals, 9, new SpellPart.Barrier { To = SpellPart.Other, DamagePercent = 10, Turns = 2 })), ["mend"] = Casts(Spell.Ally, Heals(SpellPart.Ally)) }), hero = Hero(), friend = Friend(), Foe());
        table.Cast();
        table.UntilNextTurnOf(hero);
        Hurt(friend, 100);
        table.Do(battle => battle.Cast("mend", friend));
        Assert.Equal(0, friend.BarrierTotal);
    }

    /// <summary>What a part inside asks is asked as everybody is at the moment, not as they were at the cast; and by the kind of the blow it plays with.</summary>
    [Fact]
    public void WhatWaitsAsksAtItsMoment()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Casts(Spell.Nobody, Waits(At.Struck, 9, Strikes(SpellPart.Other, 10) with { When = new() { AttackKinds = ["melee"], Status = "hexed" }, More = [More(100, new() { HpBelowPercent = 50 })] })), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(foe);
        Assert.Empty(BySpells(Swing(table, hero, Lands, Plain), foe));
        Bear(foe, Bearing("hexed"));
        Assert.Equal([100], BySpells(Swing(table, hero, Lands, Plain), foe));
        Hurt(foe, 5000);
        table.UntilNextTurnOf(foe);
        Assert.Equal([200], BySpells(Swing(table, hero, Lands, Plain), foe));
        // Of a cast there is no blow to be of a kind.
        table = Begun(Casts(Spell.Enemy, Strikes(SpellPart.Target) with { When = new() { AttackKinds = ["melee"] } }), hero = Hero(), foe = Foe());
        Assert.Empty(BySpells(table.Cast(foe, Hits), foe));
    }

    static TimedEffect Left(SpellPart part, double power = 1000, TimedEffect? there = null)
    {
        var hero = Hero();
        var table = Begun(Casts(Spell.Nobody, part) with { Power = new() { Base = power } }, hero, Foe());
        if (there is not null)
            Bear(hero, there);
        table.Cast();
        return hero.Effects.Single();
    }

    /// <summary>The same spell anew renews what waits, but doesn't make it worse (GM5-8): what is less in a number and more in none stays off, its own numbers or those of a part inside it, however long it would last; of two alike the one that lasts longer stays.</summary>
    [Fact]
    public void WhatWaitsIsNeverMadeWorse()
    {
        At Answer(int turns, double percent, double chance = 50, double more = 10, double amount = 5, int lasts = 2, int? uses = null) => Waits(At.Struck, turns, Strikes(SpellPart.Other, percent) with { More = [More(more)] },
            Puts(SpellPart.Other, "burning", lasts) with { Chance = chance, SharePercent = 15 }, Lasts(SpellPart.Other, new DefensePercent { Target = "armor", Amount = -amount })) with { Uses = uses };
        var there = Left(Answer(3, 100));
        Assert.Same(there, Left(Answer(3, 90), there: there));
        Assert.Same(there, Left(Answer(9, 100, chance: 40), there: there));
        // Neither more turns nor more attacks make up for a number that is less.
        Assert.Same(there, Left(Answer(9, 90), there: there));
        Assert.Same(there, Left(Answer(3, 100), 900, there));
        // What has no chance always comes.
        static At Sure(double? chance) => Waits(At.Struck, 3, Puts(SpellPart.Other, "hexed") with { Chance = chance });
        var sure = Left(Sure(null));
        Assert.Same(sure, Left(Sure(60), there: sure));
        // A part inside one inside counts as well.
        static At Deep(double chance) => Waits(At.Struck, 3, Charges(1, null, Puts(SpellPart.Other, "hexed") with { Chance = chance }));
        var deep = Left(Deep(50));
        Assert.Same(deep, Left(Deep(40), there: deep));
        Assert.NotSame(deep, Left(Deep(60), there: deep));
        // Any number that is more, and more time, is the newer one's.
        foreach (var better in new[] { Answer(3, 110), Answer(3, 90, chance: 60), Answer(3, 90, more: 11), Answer(3, 90, amount: 6), Answer(3, 90, lasts: 3), Answer(4, 100) })
            Assert.NotSame(there, Left(better, there: there));
        Assert.NotSame(there, Left(Answer(3, 90), 1100, there));
        // The times and the attacks it is still good for are its time.
        var few = Left(Answer(3, 100, uses: 2));
        Assert.Same(few, Left(Answer(3, 100, uses: 1), there: few));
        Assert.NotSame(few, Left(Answer(3, 100, uses: 3), there: few));
        Assert.Same(there, Left(Answer(3, 100, uses: 9), there: there));
        var charge = Left(Charges(2, null));
        Assert.Same(charge, Left(Charges(1, null), there: charge));
        Assert.Same(charge, Left(Charges(2, null), 900, charge));
        Assert.NotSame(charge, Left(Charges(2, null), 1100, charge));
        static SpellPart.Charge Hexes(double chance) => Charges(2, null, Puts(SpellPart.Other, "hexed") with { Chance = chance });
        var hexes = Left(Hexes(50));
        Assert.Same(hexes, Left(Hexes(40), there: hexes));
        Assert.NotSame(hexes, Left(Hexes(60), there: hexes));
        Assert.Same(charge, Left(Charges(2, null) with { Percent = 90 }, there: charge));
        Assert.Same(charge, Left(Charges(9, null) with { Percent = 90 }, there: charge));
        Assert.NotSame(charge, Left(Charges(3, null), there: charge));
        Assert.NotSame(charge, Left(Charges(2, null) with { Percent = 90, ArmorPiercePercent = 10 }, there: charge));
        Assert.NotSame(charge, Left(Charges(2, null, new SpellPart.Drain { Percent = 10 }), there: charge));
        // What waits for somebody's next spell: an ally's, for the caster's own goes with the second cast.
        SpellPart.NextSpell next = new() { To = SpellPart.Ally, Turns = 2, PowerPercent = 25 };
        var (hero, friend) = (Hero(), Friend());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Ally, next) }), hero, friend, Foe());
        table.Cast(friend);
        var waits = friend.Effects.Single();
        foreach (var (other, worse) in new[] { (next with { PowerPercent = 20 }, true), (next with { PowerPercent = 20, ManaPercent = -10 }, false), (next with { PowerPercent = 30 }, false) })
        {
            friend.Effects = [];
            table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Casts(Spell.Ally, other) }), hero = Hero(), friend = Friend(), Foe());
            Bear(friend, waits);
            table.Cast(friend);
            Assert.Equal(worse, ReferenceEquals(waits, friend.Effects.Single()));
        }
    }

    // ---------- The next spell ----------

    static readonly Spell Bolt = Casts(Spell.Enemy, Strikes(SpellPart.Target)) with { Mana = 100, Element = "fire" };

    static Table WithBolts(Spell spell, params Fighter[] fighters) => Begun(RulesWith(new Dictionary<string, Spell> { [Id] = spell, ["bolt"] = Bolt, ["spark"] = Bolt with { Element = "lightning" }, ["mend"] = Casts(Spell.Nobody, Heals(SpellPart.Self)) with { Mana = 100 } }), fighters);

    static (double Damage, double Mana) Costs(IReadOnlyList<BattleEvent> happened, Fighter foe) => (Damage(happened, foe), happened.OfType<ManaLost>().Sum(lost => lost.Amount));

    /// <summary>Mana Focus: "your next spell within 2 turns costs 30% less Mana": the next one alone, whichever it is, and what the caster is shown and asked for is that price.</summary>
    [Fact]
    public void TheNextSpellCostsLess()
    {
        var (hero, foe) = (Minded(Hero()), Foe());
        var table = WithBolts(Known("mana-focus-basic-support"), hero, foe);
        Assert.Equal("SpellCast ManaLost EffectBegan", Told(table.Cast()));
        Assert.Equal((70, 1000), (table.Battle.NumbersFor(hero, "bolt")!.Mana, table.Battle.NumbersFor(hero, "bolt")!.Power));
        table.UntilNextTurnOf(hero);
        HasMana(hero, 70);
        Assert.Equal((1000, 70), Costs(table.Do(battle => battle.Cast("bolt", foe), Hits), foe));
        Assert.Empty(hero.Effects);
        Assert.Equal(100, table.Battle.NumbersFor(hero, "bolt")!.Mana);
        // One for nobody uses it as well, and one that misses.
        foreach (var spell in new[] { "mend", "bolt" })
        {
            table.CastAgain(hero);
            table.UntilNextTurnOf(hero);
            Bear(foe, For(99, Dodging));
            table.Do(battle => battle.Cast(spell, foe), spell == "bolt" ? [Hits] : []);
            Assert.DoesNotContain(hero.Effects, timed => timed.Effect is BattleEffect.NextSpell);
        }
    }

    /// <summary>"Within 2 turns": this one and the next, as with all that lasts on whoever's turn it is (GM5-16); then it is gone, and that is told.</summary>
    [Fact]
    public void WhatWaitsForASpellWaitsSoManyTurns()
    {
        var (hero, foe) = (Minded(Hero()), Foe());
        var table = WithBolts(Known("mana-focus-basic-support"), hero, foe);
        table.Cast();
        Assert.DoesNotContain(table.UntilNextTurnOf(hero), one => one is EffectEnded);
        Assert.Equal(70, table.Battle.NumbersFor(hero, "bolt")!.Mana);
        Assert.Contains(table.UntilNextTurnOf(hero), one => one is EffectEnded { Effect.Name: "Mana Focus" });
        Assert.Equal(100, table.Battle.NumbersFor(hero, "bolt")!.Mana);
    }

    /// <summary>Power Shot: "[X] Basic damage; your next spell within 2 turns gains 15% power": the next, not the shot itself; a second shot is stronger and leaves its own.</summary>
    [Fact]
    public void AShotStrengthensTheSpellAfterIt()
    {
        var (hero, foe) = (Minded(Hero()), Foe());
        var table = WithBolts(Known("power-shot-basic-damage"), hero, foe);
        Assert.Equal(1000, Damage(table.Cast(foe, Hits), foe));
        Assert.Equal(1150, table.Battle.NumbersFor(hero, "bolt")!.Power);
        Assert.Equal(1150, Damage(table.CastAgain(hero, foe, Hits), foe));
        table.UntilNextTurnOf(hero);
        Assert.Equal(1150, Damage(table.Do(battle => battle.Cast("bolt", foe), Hits), foe));
        table.UntilNextTurnOf(hero);
        Assert.Equal(1000, Damage(table.Do(battle => battle.Cast("bolt", foe), Hits), foe));
    }

    /// <summary>Static Charge: "your next Lightning spell … gains 25% power": one of another element neither has it nor uses it.</summary>
    [Fact]
    public void AStaticChargeWaitsForItsElement()
    {
        var (hero, foe) = (Minded(Hero()), Foe());
        var table = WithBolts(Known("static-charge-lightning-support"), hero, foe);
        table.Cast();
        Assert.Equal((1000, 1250), (table.Battle.NumbersFor(hero, "bolt")!.Power, table.Battle.NumbersFor(hero, "spark")!.Power));
        Assert.Equal(1000, Damage(table.Do(battle => battle.Cast("bolt", foe), Hits), foe));
        Assert.Single(hero.Effects);
        table.UntilNextTurnOf(hero);
        Assert.Equal(1250, Damage(table.Do(battle => battle.Cast("spark", foe), Hits), foe));
        Assert.Empty(hero.Effects);
    }

    /// <summary>Supercharge: "yourself or an ally: their next spell within 2 turns gains 40% power but costs 30% more Mana".</summary>
    [Fact]
    public void AnAllysNextSpellMayBeStrongerAndDearer()
    {
        var (hero, friend, foe) = (Minded(Hero()), Minded(Friend()), Foe());
        var table = WithBolts(Known("supercharge-lightning-support"), hero, friend, foe);
        table.Cast(friend);
        Assert.Equal((1000, 100), (table.Battle.NumbersFor(hero, "bolt")!.Power, table.Battle.NumbersFor(hero, "bolt")!.Mana));
        table.UntilNextTurnOf(friend);
        Assert.False(friend.Effects.Single().Effect.Harmful);
        Assert.Equal((1400, 130), Costs(table.Do(battle => battle.Cast("bolt", foe), Hits), foe));
        Assert.Empty(friend.Effects);
    }

    /// <summary>
    /// Recursion: "within 2 turns, it is cast a second time for free with 60% of its power": all of it once more, for the same one, with draws of its own; one cast for all that counts casts.
    /// </summary>
    [Fact]
    public void TheNextSpellIsCastTwice()
    {
        var (hero, foe) = (Minded(Hero()), Foe());
        var table = WithBolts(Known("recursion-basic-support"), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        var happened = table.Do(battle => battle.Cast("bolt", foe), Hits, Hits);
        Assert.Equal("SpellCast ManaLost HpLost SpellRepeated HpLost", Told(happened));
        Assert.Equal([1000, 600], BySpells(happened, foe));
        Assert.Equal(100, Costs(happened, foe).Mana);
        Assert.Equal(new SpellRepeated("hero", "foe", new(CauseKind.Spell, "bolt", "Test Spell"), new(CauseKind.Spell, Id, "Recursion")), happened.OfType<SpellRepeated>().Single());
        Assert.Empty(hero.Effects);
        Assert.Equal((1, "bolt"), (hero.Tally.CastsInARow, hero.Tally.LastSpell));
        // It misses by itself; healing comes twice; an answer to the first strike that fells the caster leaves no second.
        table.CastAgain(hero);
        table.UntilNextTurnOf(hero);
        Hurt(hero, 100);
        Assert.Equal([1000, 600], table.Do(battle => battle.Cast("mend")).OfType<HpRestored>().Select(healed => healed.Amount));
        table.CastAgain(hero);
        table.UntilNextTurnOf(hero);
        Bear(foe, For(99, new BattleEffect.SpellsMissPercent(50)));
        Assert.Equal([600], BySpells(table.Do(battle => battle.Cast("bolt", foe), 0, 0.9), foe));
        foe.Effects = [For(99, new BattleEffect.Trigger(Waits(At.Struck, 9, Strikes(SpellPart.Other)), new("none", 1e6, 0, 0)))];
        table.CastAgain(hero);
        table.UntilNextTurnOf(hero);
        Assert.DoesNotContain(table.Do(battle => battle.Cast("bolt", foe), Hits), one => one is SpellRepeated);
    }

    /// <summary>A bolt that nobody aims finds whoever is in a Shadow Step, the second time as well (GM7-94).</summary>
    [Fact]
    public void TheSecondCastFindsWhoeverIsOutOfReach()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("recursion-basic-support"), ["it"] = Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy)) }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        Bear(foe, For(99, new BattleEffect.Held(new Untargetable())));
        var happened = table.Do(battle => battle.Cast("it"), 0.0, Hits, 0.0, Hits);
        Assert.Equal((1, 2), (happened.OfType<SpellRepeated>().Count(), BySpells(happened, foe).Length));
    }

    /// <summary>
    /// Whom the first cast fells the second strikes no more: no miss is drawn or told for them (GM5-7). Where nobody is left for it to do anything to, it isn't cast; that it strikes another enemy then, drawn, is B1's (GM7-5).
    /// </summary>
    [Fact]
    public void TheSecondCastLeavesTheFallenAlone()
    {
        (string Told, double[] Other, double Healed) Of(Spell spell, bool alone, params double[] draws)
        {
            var (hero, foe, other) = (Minded(Hero()), Foe(), Foe(id: "other"));
            var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("recursion-basic-support"), ["it"] = spell }, unfinished: true), alone ? [hero, foe] : [hero, foe, other]);
            table.Cast();
            table.UntilNextTurnOf(hero);
            Bear(foe, For(99, new BattleEffect.SpellsMissPercent(50)));
            Hurt(hero, 100);
            Hurt(foe, 10);
            var happened = table.Do(battle => battle.Cast("it", spell.Target == Spell.Enemy ? foe : null), draws);
            Assert.False(foe.Alive);
            Assert.DoesNotContain(happened, one => one is SpellMissed);
            // It was for this spell, whatever came of it.
            Assert.DoesNotContain(hero.Effects, timed => timed.Effect is BattleEffect.NextSpell);
            return (happened.Any(one => one is SpellRepeated) ? "twice" : "once", BySpells(happened, other), Healed(happened, "hero"));
        }
        var bolt = Casts(Spell.Enemy, Strikes(SpellPart.Target));
        // The draws: a miss of 50 %, whose 0.9 is none, those of the others, then what the fallen leaves.
        foreach (var alone in new[] { false, true })
            Assert.Equal("once", Of(bolt, alone, 0.9, NoArtifact).Told);
        // What goes by the damage goes by nothing then: a drain, a share on the others and the status that comes with it, a barrier. What a later step brings does nothing yet.
        var shares = bolt with
        {
            Parts = [.. bolt.Parts, new SpellPart.Damage { To = SpellPart.OtherEnemies, DamagePercent = 50 }, Puts(SpellPart.OtherEnemies, "hexed"), new SpellPart.Drain { Percent = 50 }, new SpellPart.ManaBurn { To = SpellPart.OtherEnemies, Percent = 1 },
                new SpellPart.Heal { To = SpellPart.Self, DamagePercent = 10 }, new SpellPart.Barrier { To = SpellPart.Self, DamagePercent = 10, Turns = 2 }, Strikes(SpellPart.Target),
                new SpellPart.SealWound { To = SpellPart.Self }],
        };
        var shared = Of(shares, false, 0.9, Hits, Comes, NoArtifact);
        Assert.Equal(("once", 7 + 1), (shared.Told, shared.Healed));
        Assert.Equal([5], shared.Other);
        shared = Of(bolt with { Parts = [.. bolt.Parts, new SpellPart.Damage { To = SpellPart.AnotherEnemy, DamagePercent = 50 }, Puts(SpellPart.AnotherEnemy, "hexed")] }, false, 0.9, 0, Hits, Comes, NoArtifact);
        Assert.Equal("once", shared.Told);
        Assert.Equal([5], shared.Other);
        // Who still stands gets the second cast's part as well: the other enemies, one of them drawn, a status without a hit, the caster.
        var both = Of(bolt with { Parts = [.. bolt.Parts, Strikes(SpellPart.OtherEnemies, 50)] }, false, 0.9, Hits, Hits, NoArtifact);
        Assert.Equal("twice", both.Told);
        Assert.Equal([500, 300], both.Other);
        both = Of(bolt with { Parts = [.. bolt.Parts, Strikes(SpellPart.RandomEnemy, 50)] }, false, 0.9, 0, Hits, 0, Hits, NoArtifact);
        Assert.Equal("twice", both.Told);
        Assert.Equal([500, 300], both.Other);
        Assert.Equal("twice", Of(bolt with { Parts = [.. bolt.Parts, Puts(SpellPart.OtherEnemies, "hexed")] }, false, 0.9, Comes, Comes, NoArtifact).Told);
        Assert.Equal(("twice", 1600), Of(bolt with { Parts = [.. bolt.Parts, Heals(SpellPart.Self)] }, true, 0.9, NoArtifact) is var mended ? (mended.Told, mended.Healed) : default);
        // A healing by a share of nothing brings its status all the same.
        Assert.Equal("twice", Of(bolt with { Parts = [.. bolt.Parts, new SpellPart.Heal { To = SpellPart.Self, DamagePercent = 10 }, Puts(SpellPart.Self, "blessed")] }, true, 0.9, Comes, Comes, NoArtifact).Told);
        // One for all of them, or for one drawn, that leaves nobody, and one that asks for what nobody has.
        Assert.Equal("once", Of(bolt with { Parts = [.. bolt.Parts, Strikes(SpellPart.RandomEnemy) with { When = new() { Status = "hexed" } }] }, false, 0.9, 0, NoArtifact).Told);
        Assert.Equal("once", Of(Casts(Spell.Nobody, Strikes(SpellPart.AllEnemies)), true, 0.9, NoArtifact).Told);
        Assert.Equal("once", Of(Casts(Spell.Nobody, Strikes(SpellPart.RandomEnemy)), true, 0, 0.9, NoArtifact).Told);
        Assert.Equal("once", Of(bolt with { Parts = [.. bolt.Parts, Strikes(SpellPart.AnotherEnemy)] }, true, 0.9, NoArtifact).Told);
        // Whom Lament carried it on to is left, if they stand.
        foreach (var falls in new[] { false, true })
        {
            var (hero, foe, other) = (Minded(Hero(worn: Holding(Lament))), Foe(), Foe(id: "other"));
            var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = Known("recursion-basic-support"), ["it"] = bolt }), hero, foe, other, Foe(id: "third"));
            table.Cast();
            table.UntilNextTurnOf(hero);
            Hurt(foe, 10);
            if (falls)
                Hurt(other, 10);
            var happened = table.Do(battle => battle.Cast("it", foe, other), falls ? [Hits, NoArtifact, Hits, NoArtifact] : [Hits, NoArtifact, Hits, Hits]);
            Assert.Equal((falls ? 0 : 1, falls ? 1 : 2), (happened.OfType<SpellRepeated>().Count(), happened.OfType<SpellCarried>().Count()));
        }
    }

    /// <summary>What asks how somebody is, asks for the second cast after the first.</summary>
    [Fact]
    public void TheSecondCastLooksAnew()
    {
        var (hero, foe) = (Minded(Hero()), Foe());
        var table = Begun(RulesWith(new Dictionary<string, Spell>
        {
            [Id] = Known("recursion-basic-support"), ["mark"] = Casts(Spell.Enemy, Strikes(SpellPart.Target) with { More = [More(50, new() { Status = "hexed" })] }, Puts(SpellPart.Target, "hexed")),
        }), hero, foe);
        table.Cast();
        table.UntilNextTurnOf(hero);
        Assert.Equal([1000, 900], BySpells(table.Do(battle => battle.Cast("mark", foe), Hits, Comes, Hits, Comes), foe));
    }

    /// <summary>All that waits for the next spell goes with it, each its own way; a penalty is a harm that a cure takes.</summary>
    [Fact]
    public void AllThatWaitsForASpellGoesWithIt()
    {
        var (hero, foe) = (Minded(Hero()), Foe());
        static SpellPart.NextSpell Next(double? power = null, double? mana = null, double? repeat = null) => new() { To = SpellPart.Self, Turns = 2, PowerPercent = power, ManaPercent = mana, RepeatPercent = repeat };
        var table = WithBolts(Casts(Spell.Nobody, Next(power: 25), Next(power: -10, mana: 50), Next(repeat: 50)), hero, foe);
        table.Cast();
        Assert.Equal([false, true, false], hero.Effects.Select(timed => timed.Effect.Harmful));
        table.UntilNextTurnOf(hero);
        var happened = table.Do(battle => battle.Cast("bolt", foe), Hits, Hits);
        Assert.Equal([1150, 575], BySpells(happened, foe));
        Assert.Equal(150, Costs(happened, foe).Mana);
        Assert.Empty(hero.Effects);
    }
}
