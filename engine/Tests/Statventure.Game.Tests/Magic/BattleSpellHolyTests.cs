using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Magic;
using static Statventure.Game.Tests.BattleSpellHitsTests;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// What the Holy spells do, each cast by its own record with a power of 1000 (GM7 step A6; <see cref="Known"/>), against the numbers of their drafts: what Devils, Demons and Undead
/// take, whom a spell blesses and for how much, what it takes off an ally, and what it marks and wards. What is played is what has its rule: the guards are step A11's, who rises is
/// A12's, and fields and a stun of some only are A13's.
/// </summary>
public class BattleSpellHolyTests
{
    /// <summary>The draws of a blow that lands and is no critical one, and a chance that doesn't come.</summary>
    const double Lands = 0, Plain = 0.999, Fails = 0.999;

    static Spell Holy(string name, string kind = "damage") => Known($"{name}-holy-{kind}");

    /// <summary>The same battle with one draw for everything: every spell hits, and no chance under half comes. What waits for its rule is passed by.</summary>
    static (Battle After, IReadOnlyList<BattleEvent> Happened) CastIn(Spell spell, Fighter? target, params Fighter[] fighters)
    {
        var table = Begun(RulesWith(new Dictionary<string, Spell> { [Id] = spell }, unfinished: true), fighters);
        var battle = new Battle(table.Battle.Rules, table.Battle.ToState(), () => Hits);
        return (battle, battle.Cast(Id, target is null ? null : battle.Find(target.Id)));
    }

    static readonly string[] EvilRaces = ["devil", "demon", "undead"];

    /// <summary>What one takes of a hit of 1000 of somebody else's, a weapon's past their armor.</summary>
    static double Taken(Table table, Fighter by, Fighter fighter, HitKind kind = HitKind.Spell) => Damage(table.Strike(HitOf(by, "none") with { Kind = kind, ArmorPierce = 100 }, fighter), fighter);

    /// <summary>How many of its bearer's turns what the spell put there has left: it's the last of it. (Put on between their turns, it ends as the one after the last of them begins.)</summary>
    static int? LeftOn(Fighter fighter) => fighter.Effects[^1].Ends - fighter.Turns - 1;

    // ---------- Devils, Demons and Undead ----------

    /// <summary>"N% more against Devils, Demons and Undead": each of the three takes that much more than of the same spell without it, whatever its race takes more of Holy itself; nobody else does.</summary>
    [Theory]
    [InlineData("hallowed-strike", 30), InlineData("luminous-verdict", 30), InlineData("consecrated-wave", 30), InlineData("solar-condemnation", 40), InlineData("solar-verdict", 50), InlineData("dawns-edict", 50)]
    [InlineData("verdict-of-light", 50), InlineData("dawnbringer", 50), InlineData("piercing-radiance", 50), InlineData("judgment-of-noon", 55), InlineData("radiant-judgment", 80), InlineData("celestial-judgment", 80)]
    [InlineData("genesis-dawn", 100)]
    public void TheOldFoesAreStruckHarder(string name, double more)
    {
        var spell = Holy(name);
        var plain = spell with { Parts = [.. spell.Parts.Select(part => part is SpellPart.Damage hit ? hit with { More = null } : part)] };
        double Of(Spell of, string? race)
        {
            var foe = Foe(race: race);
            return Damage(CastIn(of, of.Target == Spell.Nobody ? null : foe, Hero(), Friend(), foe).Happened, foe);
        }
        Assert.Equal((1000, 1000), (Of(spell, null), Of(spell, "elf")));
        foreach (var race in EvilRaces)
            Assert.Equal((race, Math.Floor(Of(plain, race) * (1 + more / 100))), (race, Of(spell, race)));
    }

    /// <summary>Sacred Flame: 45% of the hit at the start of each of 3 turns, "twice as much against Devils, Demons and Undead". Dawnbringer's fire is 15% for everyone.</summary>
    [Fact]
    public void TheSacredFlameIsTwiceAsHotOnThem()
    {
        (double Share, double Turns) Of(string name, string? race)
        {
            var foe = Foe(race: race);
            var table = Begun(Holy(name), Hero(), foe);
            var done = Damage(table.Cast(foe, Hits, Comes), foe);
            return (Math.Round(Status(foe, "burning").Amount / done, 3), Status(foe, "burning").Turns);
        }
        foreach (var race in EvilRaces)
            Assert.Equal(((0.9, 3), (0.15, 2)), (Of("sacred-flame", race), Of("dawnbringer", race)));
        Assert.Equal(((0.45, 3), (0.45, 3)), (Of("sacred-flame", null), Of("sacred-flame", "elf")));
    }

    /// <summary>Bless Weapon: each attack of 2 turns deals 1000 more, and half as much again against them.</summary>
    [Fact]
    public void ABlessedWeaponStrikesThemHarder()
    {
        double Of(string? race, bool plain = false)
        {
            var spell = Holy("bless-weapon", "support");
            if (plain)
                spell = spell with { Parts = [(SpellPart.Charge)spell.Parts.Single() with { More = null }] };
            var (friend, foe) = (Friend(), Foe(race: race));
            var table = Begun(spell, Hero(), friend, foe);
            table.Cast(friend);
            double[] added = [.. Enumerable.Range(0, 3).Select(_ =>
            {
                table.UntilNextTurnOf(friend);
                return Losses(table.Do(battle => battle.Attack(foe), Lands, Plain), "foe").Where(lost => lost.Cause.Kind == CauseKind.Spell).Sum(lost => lost.Amount);
            })];
            Assert.Equal((added[0], 0), (added[1], added[2]));
            return added[0];
        }
        Assert.Equal((1000, 1000), (Of(null), Of("elf")));
        foreach (var race in EvilRaces)
            Assert.Equal((race, Math.Floor(Of(race, plain: true) * 1.5)), (race, Of(race)));
    }

    /// <summary>Minor Ward and Consecrated Ward: a quarter less from Devils, Demons and Undead for 3 turns, whatever they strike with and whomever of the party.</summary>
    [Theory]
    [InlineData("minor-ward"), InlineData("consecrated-ward")]
    public void ThePartyIsWardedAgainstThem(string name)
    {
        foreach (var race in EvilRaces.Append("elf"))
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe(race: race));
            var table = Begun(Holy(name, "support"), hero, friend, foe);
            table.Cast();
            var left = race == "elf" ? 1000 : 750;
            foreach (var ally in new[] { hero, friend })
                Assert.Equal((race, left, left), (race, Taken(table, foe, ally), Taken(table, foe, ally, HitKind.Melee)));
            Assert.Equal(3, LeftOn(friend));
        }
    }

    // ---------- Blessings and healing ----------

    /// <summary>
    /// Whom each spell blesses, for how many turns and what they regain each turn: a share of [X], of their maximum HP, or of the damage dealt. Greater Heal's is a fifth of [X] and not of all it healed;
    /// Dawnfire's and Holy Bolt's are of the damage, though the first heals its caster too.
    /// </summary>
    [Theory]
    [InlineData("holy-bolt", "damage", "foe", "hero", 150, 0, 2), InlineData("dragonbreath-dawnfire", "damage", null, "hero", 200, 0, 2), InlineData("seraphic-lance", "damage", "foe", "hero friend", 100, 0, 2)]
    [InlineData("lesser-heal", "support", "friend", "friend", 200, 0, 2), InlineData("greater-heal", "support", "friend", "friend", 200, 0, 2), InlineData("divine-restoration", "support", "friend", "friend", 150, 0, 2)]
    [InlineData("blessing-of-dawn", "support", null, "hero friend", 0, 3, 3), InlineData("devoted-aura", "support", null, "hero friend", 0, 2, 4), InlineData("hallowed-refuge", "support", null, "hero friend", 0, 5, 3)]
    [InlineData("sanctuary-hymn", "support", null, "hero friend", 1000, 0, 3), InlineData("seraphic-shelter", "support", null, "hero friend", 150, 0, 3)]
    public void EachBlessesWhomItSaysForWhatItSays(string name, string kind, string? target, string whom, double amount, double ofMaximum, int turns)
    {
        Fighter[] all = [Hero(), Friend(), Foe(), Foe(id: "other")];
        foreach (var one in all)
            Hurt(one, 2000);
        var table = Begun(Holy(name, kind), all);
        // Its hits, one for each it strikes, then one draw for each it blesses, a certain blessing's too.
        double[] draws = [.. Enumerable.Repeat(Hits, name switch { "dragonbreath-dawnfire" => 2, "holy-bolt" or "seraphic-lance" => 1, _ => 0 }), .. Enumerable.Repeat(Comes, whom.Split(' ').Length)];
        table.Cast(all.SingleOrDefault(one => one.Id == target), draws);
        Assert.Equal(whom, string.Join(" ", all.Where(one => On(one, "blessed") is not null).Select(one => one.Id)));
        foreach (var one in all.Where(one => On(one, "blessed") is not null))
            Assert.Equal((amount + one.MaxHp!.Value * ofMaximum / 100, turns), (Math.Round(Status(one, "blessed").Amount, 6), Status(one, "blessed").Turns));
    }

    /// <summary>What each heals at once, of 1000 [X] and of 2000 damage to two foes: whom, how much, and what share of their maximum HP besides.</summary>
    [Theory]
    [InlineData("lesser-heal", "support", "friend", "friend", 1000, 0), InlineData("greater-heal", "support", "friend", "friend", 1000, 5), InlineData("divine-restoration", "support", "friend", "friend", 1000, 10)]
    [InlineData("mercy-of-the-sun", "support", "friend", "friend", 1000, 15), InlineData("seraphic-shelter", "support", null, "hero friend", 1000, 10), InlineData("radiant-burst", "damage", null, "hero friend", 800, 0)]
    [InlineData("genesis-dawn", "damage", null, "hero friend", 0, 10), InlineData("dragonbreath-dawnfire", "damage", null, "hero", 20, 5)]
    [InlineData("solar-verdict", "damage", "foe", "friend", 300, 0), InlineData("consecrated-wave", "damage", null, "hero friend", 250, 0)]
    public void EachHealsWhomItSaysForWhatItSays(string name, string kind, string? target, string whom, double amount, double ofMaximum)
    {
        Fighter[] all = [Hero(), Friend(), Foe(), Foe(id: "other")];
        foreach (var (one, hp) in all.Zip(new[] { 2000, 1000, 1500, 1500 }))
            Hurt(one, hp);
        // (Enemies fall by nothing here: only what comes back is asked.)
        var happened = CastIn(Holy(name, kind), all.SingleOrDefault(one => one.Id == target), all).Happened;
        Assert.Equal(whom, string.Join(" ", happened.OfType<HpRestored>().Select(healed => healed.Fighter)));
        foreach (var healed in happened.OfType<HpRestored>())
            Assert.Equal(Math.Floor(amount + all.Single(one => one.Id == healed.Fighter).MaxHp!.Value * ofMaximum / 100), healed.Amount);
    }

    /// <summary>Mending Vow: "on an ally", never on its caster; "the next time they are hurt within 3 turns", and only that once.</summary>
    [Fact]
    public void AMendingVowHealsTheNextWound()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Holy("mending-vow", "support"), hero, friend, foe);
        Assert.Equal(Refusal.NoTarget, table.Battle.WhyNotCast(Id, hero));
        table.Cast(friend);
        Assert.Equal(3, LeftOn(friend));
        Hurt(friend, 3000);
        Assert.Equal((1000, 0), (Healed(table.Strike(HitOf(foe, "none", 10), friend), "friend"), Healed(table.Strike(HitOf(foe, "none", 10), friend), "friend")));
    }

    // ---------- What is taken off an ally, and kept off ----------

    /// <summary>
    /// Any Holy spell ends an ally's Hexed and Withered. For Lesser Restoration that is the debuff it takes, else the newest goes; Divine Restoration and Mercy of the Sun take one more beside them.
    /// </summary>
    [Theory]
    [InlineData("lesser-restoration", "chilled hexed soaked", "chilled, soaked"), InlineData("lesser-restoration", "withered chilled", "chilled"), InlineData("lesser-restoration", "hexed chilled withered", "chilled")]
    [InlineData("lesser-restoration", "burning chilled", "burning"), InlineData("lesser-restoration", "chilled burning", "chilled")]
    [InlineData("divine-restoration", "chilled hexed withered", "blessed"), InlineData("divine-restoration", "chilled burning", "burning, blessed"), InlineData("divine-restoration", "hexed chilled burning", "burning, blessed")]
    [InlineData("mercy-of-the-sun", "hexed chilled burning", "burning, Mercy of the Sun"), InlineData("mercy-of-the-sun", "withered chilled", "Mercy of the Sun")]
    [InlineData("greater-heal", "hexed chilled withered", "chilled, blessed"), InlineData("minor-ward", "hexed chilled withered", "chilled, Minor Ward")]
    public void ARestorationTakesWhatItNames(string name, string borne, string left)
    {
        var friend = Friend();
        var spell = Holy(name, "support");
        var table = Begun(spell, Hero(), friend, Foe());
        Bear(friend, [.. borne.Split(' ').Select(status => Bearing(status))]);
        // (Where one of several goes, the first is drawn.)
        var battle = new Battle(table.Battle.Rules, table.Battle.ToState(), () => 0);
        battle.Cast(Id, spell.Target == Spell.Nobody ? null : battle.Find("friend"));
        Assert.Equal(left, Borne(battle.Find("friend")!));
    }

    /// <summary>Mercy of the Sun: no debuff takes hold of them for 2 turns. Last Grace: no ally falls below 1 HP for 2. Solar Condemnation: nothing heals its target for 2.</summary>
    [Fact]
    public void WhatCannotHappenForTwoTurns()
    {
        Fighter[] all = [Hero(), Friend(), Foe()];
        var table = Begun(Holy("mercy-of-the-sun", "support"), all);
        table.Cast(all[1]);
        table.Lay(all[2], all[1], "chilled");
        table.Lay(all[2], all[0], "chilled");
        Assert.Equal((2, false, true), (LeftOn(all[1]), On(all[1], "chilled") is not null, On(all[0], "chilled") is not null));

        all = [Hero(), Friend(), Foe()];
        table = Begun(Holy("last-grace", "support"), all);
        table.Cast();
        foreach (var one in all)
            table.Strike(HitOf(all[2], "none", 1_000_000), one, one == all[2] ? [NoArtifact] : []);
        Assert.Equal((2, 1, 1, 0), (LeftOn(all[1]), all[0].Sheet.Hp, all[1].Sheet.Hp, all[2].Sheet.Hp));

        all = [Hero(), Friend(), Foe(), Foe(id: "other")];
        table = Begun(Holy("solar-condemnation"), all);
        table.Cast(all[2], Hits);
        Hurt(all[3], 1000);
        Assert.Equal((2, 0, 200), (LeftOn(all[2]), Healed(table.Help(all[3], all[2], "none", 1000, new()), "foe"), Healed(table.Help(all[3], all[3], "none", 1000, new()), "other")));
    }

    // ---------- Marks and wards ----------

    /// <summary>Holy Target: "the next two weapon attacks against it deal 20% more", however long they take; a spell is none of them.</summary>
    [Fact]
    public void AHolyTargetWaitsForTwoBlows()
    {
        var (hero, foe) = (Hero(), Foe());
        var table = Begun(Holy("holy-target"), hero, foe);
        table.Cast(foe, Hits);
        for (var turn = 0; turn < 6; turn++)
            table.UntilNextTurnOf(hero);
        Assert.Equal((1200, 1000, 1200, 1000), (Taken(table, hero, foe, HitKind.Melee), Taken(table, hero, foe), Taken(table, hero, foe, HitKind.Ranged), Taken(table, hero, foe, HitKind.Melee)));
    }

    /// <summary>Contempt: for 2 turns it deals 15% less "to you", and no less to another. Reprimand: 30% less with "its next attack or spell against the party", and only that one.</summary>
    [Fact]
    public void WhoIsMarkedDealsLess()
    {
        var (hero, friend, foe) = (Hero(), Friend(), Foe());
        var table = Begun(Holy("contempt"), hero, friend, foe);
        table.Cast(foe, Hits);
        Assert.Equal((2, 850, 850, 1000), (LeftOn(foe), Taken(table, foe, hero), Taken(table, foe, hero, HitKind.Melee), Taken(table, foe, friend)));
        foreach (var kind in new[] { HitKind.Spell, HitKind.Melee, HitKind.Ranged })
        {
            (hero, friend, foe) = (Hero(), Friend(), Foe());
            table = Begun(Holy("reprimand"), hero, friend, foe);
            table.Cast(foe, Hits);
            Assert.Equal((kind, 700, 1000), (kind, Taken(table, foe, friend, kind), Taken(table, foe, friend, kind)));
        }
    }

    /// <summary>Dawn's Shelter: a fifth less of spells. Hallowed Refuge: a quarter less of everything, a Burning's damage too (GM7-77).</summary>
    [Fact]
    public void AShelterTakesLess()
    {
        (int? Turns, double Spell, double Blow, double Burnt) Of(string name)
        {
            var (hero, friend, foe) = (Hero(), Friend(), Foe());
            var table = Begun(Holy(name, "support"), hero, friend, foe);
            // (Hallowed Refuge blesses them both.)
            table.Cast(null, name == "hallowed-refuge" ? [Comes, Comes] : []);
            var turns = LeftOn(friend);
            table.Lay(foe, friend, Sure("burning") with { Amount = 1000 });
            var burnt = Losses(table.UntilNextTurnOf(friend), "friend").Sum(lost => lost.Amount);
            return (turns, Taken(table, foe, friend), Taken(table, foe, friend, HitKind.Melee), burnt);
        }
        Assert.Equal((3, 800, 1000, 1000), Of("dawns-shelter"));
        Assert.Equal((3, 750, 750, 750), Of("hallowed-refuge"));
    }

    /// <summary>Verdict of Light: "no barrier stops it, and it ends the target's newest buff", one of them.</summary>
    [Fact]
    public void TheVerdictPassesBarriersAndEndsTheNewestBuff()
    {
        var foe = Foe();
        var table = Begun(Holy("verdict-of-light"), Hero(), foe);
        foe.Barrier = 5000;
        Bear(foe, Good("old"), Good("new"));
        var before = foe.Sheet.Hp;
        table.Cast(foe, Hits);
        Assert.Equal((1000, 5000, "old"), (before - foe.Sheet.Hp, foe.Barrier, Borne(foe)));
    }
}
