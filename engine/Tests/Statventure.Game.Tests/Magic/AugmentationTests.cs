using System.Text.Json.Nodes;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Shops;
using Statventure.Records;
using static Statventure.Game.Tests.SpellLearningTests;

namespace Statventure.Game.Tests;

/// <summary>
/// The Augmentation Circle (<see cref="Augmentation"/>, GM7 step A17): the approved prices (Spell-Augmentation.md, 6), the limits of its ranks, what a rank is said to
/// change, and undoing them. What ranks are worth in a spell is <see cref="SpellRanksTests"/>'.
/// </summary>
public class AugmentationTests
{
    const string Bolt = "fire-bolt-fire-damage";

    static readonly SpellCatalogue Spells = Catalogue();
    static readonly Augmentation Tower = new(Spells, MagicPlace.Tower), Institute = new(Spells, MagicPlace.Institute);

    /// <summary>Its attributes are 0: every power is the spell's own.</summary>
    static SpellCaster Caster { get; } = new() { Attributes = new(0, 0, 0, 0, 0, 0, 0, 0) };

    static void Refused(AugmentWork work, Learner who, AugmentRefusal why, string message)
    {
        Assert.Equal((why, message), (work.Refusal!.Value, work.Message));
        Assert.Same(who, work.Who);
    }

    // ---------- What ranks cost ----------

    /// <summary>The approved table: a spell's price, its first and its tenth rank, all ten, and all ten at the Institute.</summary>
    [Theory]
    [InlineData(600, 60, 600, 3_300, 2_475)]
    [InlineData(4_000, 400, 4_000, 22_000, 16_500)]
    [InlineData(10_000, 1_000, 10_000, 55_000, 41_250)]
    [InlineData(17_000, 1_700, 17_000, 93_500, 70_125)]
    [InlineData(32_000, 3_200, 32_000, 176_000, 132_000)]
    [InlineData(33_000, 3_300, 33_000, 181_500, 136_125)]
    [InlineData(37_000, 3_700, 37_000, 203_500, 152_625)]
    [InlineData(65_000, 6_500, 65_000, 357_500, 268_125)]
    public void TheApprovedTable(int price, double first, double tenth, double all, double atTheInstitute)
    {
        var spell = new Spell { PriceSilver = price };
        double All(Augmentation circle) => Enumerable.Range(1, 10).Sum(rank => circle.PriceOf(spell, rank));
        Assert.Equal((first, tenth, all, atTheInstitute), (Tower.PriceOf(spell, 1), Tower.PriceOf(spell, 10), All(Tower), All(Institute)));
    }

    /// <summary>Every new spell's ranks at both places: the k-th k tenths of its price, a quarter less at the Institute, to the nearest Silver, a half up.</summary>
    [Fact]
    public void EveryRankOfEveryNewSpell()
    {
        var halves = 0;
        foreach (var spell in New.Values)
            for (var rank = 1; rank <= 10; rank++)
            {
                foreach (var (circle, exact) in new[] { (Tower, (decimal)spell.PriceSilver * rank * 0.1m), (Institute, (decimal)spell.PriceSilver * rank * 0.075m) })
                {
                    Assert.Equal((double)Math.Round(exact, MidpointRounding.AwayFromZero), circle.PriceOf(spell, rank));
                    halves += exact % 1 == 0.5m ? 1 : 0;
                }
            }
        Assert.Equal(1352, halves);
    }

    /// <summary>A rank costs by how many the spell has, whatever they raise and in which order they were bought.</summary>
    [Fact]
    public void TheOrderDoesntMatter()
    {
        string[] order = ["power", "mana", "power", "chance", "duration", "power", "chance", "power", "mana", "duration"];
        foreach (var bought in new[] { order, order.Reverse().ToArray(), [.. order.Order()] })
        {
            var who = new Learner(Hero(5, 3575, new KnownSpell { Id = Bolt }));
            foreach (var (attribute, rank) in bought.Zip(Enumerable.Range(1, 10)))
            {
                Assert.All(Tower.Spots(Bolt, who, Caster).Where(spot => spot.Price is not null), spot => Assert.Equal(65 * rank, spot.Price));
                who = Tower.Raise(Bolt, attribute, who).Who;
            }
            Assert.Equal(Hero(5, 0, Ranked(Bolt, 3575, ("power", 4), ("chance", 2), ("duration", 2), ("mana", 2))), who.Hero);
        }
    }

    // ---------- Buying ----------

    [Fact]
    public void ARankIsPaidAndHolds()
    {
        KnownSpell first = new() { Id = "tier-1" }, last = Ranked("tier-2", 5, ("mana", 1));
        var who = new Learner(Hero(5, 200, first, Ranked(Bolt, 65, ("mana", 1)), last));
        var work = Institute.Raise(Bolt, "power", who);
        Assert.Equal((null, "Fire Bolt: Power raised to rank 1 for 98 Silver."), (work.Refusal, work.Message));
        // It keeps its place among those known, and every rank it had.
        Assert.Equal(Hero(5, 102, first, Ranked(Bolt, 163, ("mana", 1), ("power", 1)), last), work.Who.Hero);
        Assert.Equal("Fire Bolt: Mana cost raised to rank 2 for 1 Gold · 95 Silver.", Tower.Raise(Bolt, "mana", new(work.Who.Hero with { Purse = Coins(195) })).Message);
        // Exactly enough, and a Silver short.
        who = new(Hero(5, 65, new KnownSpell { Id = Bolt }));
        Assert.Equal(new Purse(), Tower.Raise(Bolt, "power", who).Who.Hero.Purse);
        who = new(Hero(5, 64, new KnownSpell { Id = Bolt }));
        Refused(Tower.Raise(Bolt, "power", who), who, AugmentRefusal.TooFewCoins, "This rank costs 65 Silver.");
        // The first rank costs 48.75 at the Institute, which is 49.
        Assert.Equal((15, 49), (Worth(Institute.Raise(Bolt, "power", who).Who), Institute.Raise(Bolt, "power", who).Who.Knows(Bolt)!.PaidSilver));
    }

    [Fact]
    public void BothLimitsHold()
    {
        // Five of each, the duration three.
        foreach (var attribute in Spells.Spells[Bolt].Augments)
        {
            var most = attribute == "duration" ? 3 : 5;
            var who = new Learner(Hero(5, 100_000, new KnownSpell { Id = Bolt }));
            for (var rank = 1; rank <= most; rank++)
            {
                Assert.Null(Tower.WhyNot(Bolt, attribute, who));
                who = Tower.Raise(Bolt, attribute, who).Who;
                Assert.Equal(rank, who.Knows(Bolt)!.RanksIn(attribute));
            }
            var words = $"{Augmentation.NameOf(attribute)} is at its highest rank.";
            Refused(Tower.Raise(Bolt, attribute, who), who, AugmentRefusal.AttributeFull, words);
            var spots = Tower.Spots(Bolt, who, Caster);
            Assert.Equal((attribute, most, most, null, (AugmentRefusal.AttributeFull, words)), spots.Where(spot => spot.Price is null).Select(spot => (spot.Attribute, spot.Ranks, spot.Most, spot.Price, spot.WhyNot!.Value)).Single());
            Assert.Empty(spots.Single(spot => spot.Price is null).Changes);
            Assert.All(spots.Where(spot => spot.Attribute != attribute), spot => Assert.Equal((null, 65.0 * (most + 1)), (spot.WhyNot, spot.Price)));
        }
        // Ten together: then the spell says so, of a full attribute too.
        var full = new Learner(Hero(5, 100_000, Ranked(Bolt, 0, ("power", 5), ("mana", 3), ("chance", 1), ("strength", 1))));
        Assert.All(Tower.Spots(Bolt, full, Caster), spot => Assert.Equal((null, 0, (AugmentRefusal.SpellFull, "This spell holds 10 ranks.")), (spot.Price, spot.Changes.Count, spot.WhyNot!.Value)));
        Assert.All(Spells.Spells[Bolt].Augments, attribute => Refused(Tower.Raise(Bolt, attribute, full), full, AugmentRefusal.SpellFull, "This spell holds 10 ranks."));
        // The tenth still goes.
        var nine = new Learner(Hero(5, 650, Ranked(Bolt, 0, ("power", 5), ("mana", 4))));
        Assert.Equal((null, 0.0), (Tower.Raise(Bolt, "chance", nine).Refusal, Worth(Tower.Raise(Bolt, "chance", nine).Who)));
    }

    [Fact]
    public void WhatCantBeRaisedChangesNothing()
    {
        var who = new Learner(Hero(5, 100_000, new() { Id = Bolt }, Ranked("a-lost-mods-spell", 50, ("power", 1))));
        Refused(Tower.Raise(Bolt, "might", who), who, AugmentRefusal.NotOffered, "Fire Bolt has no Summon Might to raise.");
        Refused(Tower.Raise(Bolt, "luck", who), who, AugmentRefusal.NotOffered, "Fire Bolt has no luck to raise.");
        foreach (var id in new[] { "tier-1", "a-lost-mods-spell", "nothing" })
        {
            Refused(Tower.Raise(id, "power", who), who, AugmentRefusal.NotKnown, "That spell isn't known.");
            Refused(Tower.Reset(id, who), who, AugmentRefusal.NotKnown, "That spell isn't known.");
            Assert.Null(Tower.QuestionBeforeReset(id, who));
            Assert.Empty(Tower.Spots(id, who, Caster));
        }
    }

    // ---------- Undoing ----------

    /// <summary>Half of what was paid, whatever each rank's discount was, a half Silver dropped.</summary>
    [Fact]
    public void AResetPaysHalfBackAfterTwoDiscounts()
    {
        var who = new Learner(Hero(5, 1000, new() { Id = "tier-1" }, new() { Id = Bolt }));
        Refused(Tower.Reset(Bolt, who), who, AugmentRefusal.NoRanks, "Fire Bolt has no ranks.");
        Assert.Null(Tower.QuestionBeforeReset(Bolt, who));
        who = Tower.Raise(Bolt, "power", who).Who;                                          // 65
        Assert.Equal("Reset Fire Bolt? Its rank is undone, and half of what it cost comes back: 32 Silver.", Institute.QuestionBeforeReset(Bolt, who));
        who = Institute.Raise(Bolt, "mana", who).Who;                                       // 97.5, so 98
        who = Tower.Raise(Bolt, "power", who).Who;                                          // 195
        Assert.Equal((1000 - 358, 358), (Worth(who), who.Knows(Bolt)!.PaidSilver));
        Assert.Equal("Reset Fire Bolt? Its 3 ranks are undone, and half of what they cost comes back: 1 Gold · 79 Silver.", Tower.QuestionBeforeReset(Bolt, who));
        var work = Institute.Reset(Bolt, who);
        Assert.Equal((null, "Fire Bolt reset. 1 Gold · 79 Silver paid back for its ranks."), (work.Refusal, work.Message));
        Assert.Equal(Hero(5, 1000 - 179, new() { Id = "tier-1" }, new() { Id = Bolt }), work.Who.Hero);
        // The next rank is a first one again, and nothing comes back a second time.
        Assert.Equal(65, Tower.Spots(Bolt, work.Who, Caster)[0].Price);
        Refused(Tower.Reset(Bolt, work.Who), work.Who, AugmentRefusal.NoRanks, "Fire Bolt has no ranks.");
        Assert.Equal(work.Who.Hero.Purse, new SpellLearning(Spells).Unlearn(Bolt, work.Who).Who.Hero.Purse);
        // An odd sum.
        Assert.Equal(32, Worth(Tower.Reset(Bolt, new(Hero(5, 0, Ranked(Bolt, 65, ("power", 1))))).Who));
    }

    /// <summary>A purse holds no more than it can: what comes back beyond it is lost, and it never turns into less.</summary>
    [Fact]
    public void AFullPurseStaysFull()
    {
        var most = new Purse { Platinum = int.MaxValue, Gold = 99, Silver = 99 };
        var who = new Learner(Hero(5, 0, Ranked(Bolt, 357_500, ("power", 5))) with { Purse = most });
        Assert.Equal(int.MaxValue, Tower.Reset(Bolt, who).Who.Hero.Purse.Platinum);
        Assert.Equal(int.MaxValue, new SpellLearning(Spells).Unlearn(Bolt, who).Who.Hero.Purse.Platinum);
    }

    // ---------- A companion ----------

    [Fact]
    public void EachOnesRanksAreTheirOwn()
    {
        ActorSheet hero = Hero(5, 1000, Ranked(Bolt, 65, ("power", 1))), companion = Hero(9, 7, new KnownSpell { Id = Bolt });
        var work = Tower.Raise(Bolt, "power", new(hero, companion));
        // The companion's first rank, paid by the hero, whose own stay.
        Assert.Equal(new Learner(hero with { Purse = Coins(935) }, companion with { Spells = [Ranked(Bolt, 65, ("power", 1))] }), work.Who);
        work = Tower.Reset(Bolt, work.Who);
        Assert.Equal(new Learner(hero with { Purse = Coins(967) }, companion), work.Who);
        Assert.Equal(65.0 * 2, Tower.Spots(Bolt, new(hero), Caster)[0].Price);
        Assert.Equal(65.0, Tower.Spots(Bolt, new(hero, companion), Caster)[0].Price);
    }

    // ---------- What a rank is said to change ----------

    static IReadOnlyDictionary<string, string> Changes(Spell spell, SpellCaster caster, params (string Word, int Ranks)[] ranks)
    {
        var circle = new Augmentation(new(new Dictionary<string, Spell> { ["try"] = spell }), MagicPlace.Tower);
        return circle.Spots("try", new(Hero(5, 100_000, Ranked("try", 0, ranks))), caster).ToDictionary(spot => spot.Attribute, spot => string.Join(", ", spot.Changes.Select(change => $"{change.Before} → {change.After}")));
    }

    /// <summary>Everything a spell can offer, in the order of the approved list, under the approved names.</summary>
    [Fact]
    public void TheSpotsStandInTheListsOrder()
    {
        var spell = new Spell { Name = "Try", Augments = [.. Spell.AllAugments.Reverse()], PriceSilver = 100 };
        var circle = new Augmentation(new(new Dictionary<string, Spell> { ["try"] = spell }), MagicPlace.Tower);
        var spots = circle.Spots("try", new(Hero(5, 100, Ranked("try", 0, ("mana", 2)))), Caster);
        Assert.Equal(["Power 0/5", "Resistance penetration 0/5", "Effect strength 0/5", "Effect duration 0/3", "Effect chance 0/5", "Mana cost 2/5", "Summon Vitality 0/5", "Summon Might 0/5", "Summon Speed 0/5"],
            spots.Select(spot => $"{Augmentation.NameOf(spot.Attribute)} {spot.Ranks}/{spot.Most}"));
        Assert.Equal(["power", "mana"], new Augmentation(new(new Dictionary<string, Spell> { ["try"] = spell with { Augments = ["mana", "power"] } }), MagicPlace.Tower)
            .Spots("try", new(Hero(5, 100, new KnownSpell { Id = "try" })), Caster).Select(spot => spot.Attribute));
    }

    /// <summary>
    /// The numbers the spell's text shows, before and after: a power of 84 becomes 89, and the places of an effect that change, each once however often the text has them. What the text
    /// doesn't name has no numbers here.
    /// </summary>
    [Fact]
    public void ARankSaysWhatItChanges()
    {
        var spell = new Spell
        {
            Name = "Try", Mana = 100, PriceSilver = 100, Power = new() { Base = 84 }, Augments = Spell.AllAugments,
            Description = "{power} damage, {1.penetration} through. {2.chance} to stun for {2.turns} turns, and again {2.chance}. Lose {3.amount} Armor for {3.turns} turns.",
            Parts =
            [
                new SpellPart.Damage { To = SpellPart.Target, Percent = 100, Penetration = 30 },
                new SpellPart.Lasting { To = SpellPart.Target, Turns = 2, Chance = 10, Effect = new Data.Effects.StunChance { Amount = 10 } },
                new SpellPart.Lasting { To = SpellPart.Target, Turns = 2, Effect = new Data.Effects.DefensePercent { Amount = -20 } },
            ],
        };
        var said = Changes(spell, Caster);
        Assert.Equal(("84 → 89", "100 → 95", "0% → 10%", "0% → 10%", "0% → 10%"), (said["power"], said["mana"], said["vitality"], said["might"], said["speed"]));
        Assert.Equal(("30 → 40", "20% → 22%", "2 → 3", "10% → 12%"), (said["penetration"], said["strength"], said["duration"], said["chance"]));
        // From where the ranks stand.
        said = Changes(spell, Caster, ("power", 1), ("mana", 1), ("strength", 1), ("vitality", 1));
        Assert.Equal(("89 → 94", "95 → 90", "22% → 24%", "10% → 20%"), (said["power"], said["mana"], said["strength"], said["vitality"]));
        // A text without places: the points of penetration, which go with every damage, and else the numbers the parts have, each once.
        said = Changes(spell with { Description = "It burns." }, Caster, ("penetration", 2));
        Assert.Equal(("20 → 30", "20% → 22%", "2 → 3", "10% → 12%", "84 → 89"), (said["penetration"], said["strength"], said["duration"], said["chance"], said["power"]));
        // One that names a chance and no turns: so for each of the three by itself.
        said = Changes(spell with { Description = "{2.chance} to stun." }, Caster);
        Assert.Equal(("2 → 3", "10% → 12%"), (said["duration"], said["chance"]));
        // Numbers of a part inside another: what happens at a moment.
        said = Changes(spell with { Description = "It burns.", Parts = [new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Struck, Then = spell.Parts }] }, Caster);
        Assert.Equal(("20% → 22%", "2 → 3", "10% → 12%"), (said["strength"], said["duration"], said["chance"]));
    }

    /// <summary>
    /// How strong a status gets, where the text has no number for it (Fireball's Burning, Aether Rupture's Exposed): what it takes or heals each turn if the spell says that, as the text would
    /// show it, times its strength; else the share of the status's own numbers.
    /// </summary>
    [Fact]
    public void AStatusHasItsStrength()
    {
        static string Strength(SpellPart.PutStatus status, params (string, int)[] ranks) => Changes(new() { Description = "It burns.", Augments = ["strength"], Parts = [status with { To = SpellPart.Target, Turns = 2 }] }, Caster, ranks)["strength"];
        Assert.Equal(("15% → 16.5%", "16.5% → 18%"), (Strength(new() { Status = "burning", SharePercent = 15 }), Strength(new() { Status = "burning", SharePercent = 15 }, ("strength", 1))));
        Assert.Equal("30% → 33%", Strength(new() { Status = "burning", SharePercent = 15, Strength = 2 }));
        Assert.Equal("4% → 4.4%, 20% → 22%", Strength(new() { Status = "blessed", Percent = 4, MaxHpPercent = 20 }));
        Assert.Equal(("100% → 110%", "140% → 150%"), (Strength(new() { Status = "exposed" }), Strength(new() { Status = "exposed" }, ("strength", 4))));
        Assert.Equal("200% → 220%", Strength(new() { Status = "bleeding", Strength = 2 }));
    }

    /// <summary>A rank in a chance that is at 100 % already can be bought, but the window asks first (GM7-72). It asks nothing of a rank that changes something, or that can't be bought.</summary>
    [Fact]
    public void ARankThatChangesNothingIsAskedFirst()
    {
        static Spell Of(double chance, double? second = null) => new()
        {
            Name = "Try", PriceSilver = 100, Description = "It chills.", Augments = ["power", "chance"], Power = new() { Base = 10 },
            Parts = [new SpellPart.Damage { To = SpellPart.Target, Percent = 100 }, .. new[] { chance, second }.OfType<double>().Select(one => new SpellPart.PutStatus { To = SpellPart.Target, Status = "chilled", Turns = 2, Chance = one })],
        };
        static string? Asks(Spell spell, int ranks, string attribute = "chance", int silver = 100000) =>
            new Augmentation(new(new Dictionary<string, Spell> { ["try"] = spell }), MagicPlace.Tower).QuestionBeforeRaise("try", attribute, new(Hero(5, silver, Ranked("try", 0, ("chance", ranks)))), Caster);
        Assert.Equal([null, null, "Effect chance is at 100% already: this rank changes nothing. Buy it for 30 Silver all the same?"], new[] { 0, 1, 2 }.Select(ranks => Asks(Of(80), ranks)));
        Assert.NotNull(Asks(Of(80), 4));
        // One of the two still rises; another attribute; all its ranks are there; too few coins.
        Assert.Equal([null, null, null, null], [Asks(Of(80, 30), 3), Asks(Of(80), 3, "power"), Asks(Of(80), 5), Asks(Of(80), 3, silver: 1)]);
    }

    /// <summary>A chance of 80 % is at 100 % with its second rank. The ranks after it change nothing, and the circle says that: before and after are the same. What else still rises is said alone.</summary>
    [Fact]
    public void WhatIsAtItsEndIsSaidToStay()
    {
        static Spell Of(string text, params double[] chances) => new() { Name = "Try", PriceSilver = 100, Description = text, Augments = ["chance"], Parts = [.. chances.Select(chance => new SpellPart.PutStatus { To = SpellPart.Target, Status = "chilled", Turns = 2, Chance = chance })] };
        static string Chance(Spell spell, int ranks) => Changes(spell, Caster, ("chance", ranks))["chance"];
        foreach (var text in new[] { "{chance} to chill.", "It chills." })
            Assert.Equal(["80% → 96%", "96% → 100%", "100% → 100%", "100% → 100%", "100% → 100%"], Enumerable.Range(0, 5).Select(ranks => Chance(Of(text, 80), ranks)));
        // Of two chances the one that rises, whether the text names it or not; one that is always 100 % is none that a rank raises.
        foreach (var text in new[] { "{1.chance} and {2.chance}.", "{1.chance} to chill, and maybe again." })
            Assert.Equal(("42% → 48%", "36% → 42%"), (Chance(Of(text, 80, 30), 2), Chance(Of(text, 100, 30), 1)));
        // While the one that the text names rises, it alone is said.
        Assert.Equal("96% → 100%", Chance(Of("{1.chance} to chill, and maybe again.", 80, 30), 1));
        // None rises any more: those the text names.
        var sudden = Of("{2.perThousand} in 1000 to fall.", 90);
        sudden = sudden with { Parts = [.. sudden.Parts, new SpellPart.Defeat { To = SpellPart.Target, PerThousand = 900 }] };
        Assert.Equal(("1000 → 1000", "100% → 100%, 1000 → 1000"), (Chance(sudden, 4), Chance(sudden with { Description = "It falls." }, 4)));
        // A small number that is rounded only rises with some of its ranks.
        var small = Of("{perThousand} in 1000 to fall.") with { Parts = [new SpellPart.Defeat { To = SpellPart.Target, PerThousand = 2, LuckPercent = 10 }] };
        Assert.Equal(["2 → 2", "2 → 3", "3 → 3", "3 → 4", "4 → 4"], Enumerable.Range(0, 5).Select(ranks => Chance(small, ranks)));
    }

    /// <summary>What the circle says is what the book shows and the cast takes: for every new spell with places or a power, the very numbers of <see cref="SpellNumbers"/> with the rank bought.</summary>
    [Fact]
    public void TheCircleSaysWhatTheCastDoes()
    {
        var caster = new SpellCaster { Attributes = new(120, 120, 120, 120, 120, 120, 120, 120) };
        var spells = new SpellCatalogue(New);
        var circle = new Augmentation(spells, MagicPlace.Tower);
        var changed = new SortedDictionary<string, int>();
        foreach (var (id, spell) in New)
        {
            var who = new Learner(Hero(5, 1_000_000, new KnownSpell { Id = id }));
            var before = SpellNumbers.Of(spell, caster, who.Knows(id));
            Assert.Equal(Spell.AllAugments.Where(spell.Augments.Contains), circle.Spots(id, who, caster).Select(spot => spot.Attribute));
            foreach (var spot in circle.Spots(id, who, caster))
            {
                var after = SpellNumbers.Of(spell, caster, circle.Raise(id, spot.Attribute, who).Who.Knows(id));
                static string Shown(double number, string unit = "") => Data.Effects.JsValues.ToJsString(number) + unit;
                (string, string)? expected = spot.Attribute switch
                {
                    "power" => (Shown(before.Power), Shown(after.Power)), "mana" => (Shown(before.Mana), Shown(after.Mana)),
                    "vitality" => (Shown(before.SummonHpPercent, "%"), Shown(after.SummonHpPercent, "%")), "might" => (Shown(before.SummonDamagePercent, "%"), Shown(after.SummonDamagePercent, "%")),
                    "speed" => (Shown(before.SummonSpeedPercent, "%"), Shown(after.SummonSpeedPercent, "%")), _ => null,
                };
                if (expected is { } numbers)
                    Assert.Equal(numbers, (Assert.Single(spot.Changes).Before, spot.Changes[0].After));
                if ((expected is not null || spot.Attribute == "penetration") && spot.Changes.Any(change => change.Before != change.After))
                    changed[spot.Attribute] = changed.GetValueOrDefault(spot.Attribute) + 1;
            }
        }
        // Penetration has a number for each spell that has damage. The effects' come with the spells' parts (GM7 steps A5 and A6), which NoSpotOfTheGamesSpellsIsSilent asks about.
        var told = string.Join(", ", changed.Select(one => $"{one.Key} {one.Value}"));
        Assert.True(told == "mana 548, might 32, penetration 355, power 420, speed 32, vitality 32", told);
    }

    // The offers of a spell for which the circle has nothing to say though a rank in them changes the spell, at any number of ranks: "try strength 0".
    static IEnumerable<string> Silent(string id, Spell spell)
    {
        var circle = new Augmentation(new(new Dictionary<string, Spell> { [id] = spell }), MagicPlace.Tower);
        foreach (var attribute in spell.Augments)
        {
            string Numbers(int ranks)
            {
                var numbers = SpellNumbers.Of(spell, Caster, Ranked(id, 0, (attribute, ranks)));
                return RecordSerializer.ToJson(numbers.Spell) + (numbers.Power, numbers.SummonHpPercent, numbers.SummonDamagePercent, numbers.SummonSpeedPercent);
            }
            var most = KnownSpell.MostIn(attribute);
            if (Numbers(0) == Numbers(most))
                continue;
            for (var ranks = 0; ranks < most; ranks++)
            {
                var changes = circle.Spots(id, new(Hero(5, 100_000, Ranked(id, 0, (attribute, ranks)))), Caster).Single(spot => spot.Attribute == attribute).Changes;
                if (changes.Count == 0 || changes.All(change => change.Before == change.After) != (Numbers(ranks) == Numbers(ranks + 1)))
                    yield return $"{id} {attribute} {ranks}";
            }
        }
    }

    // Each effect somebody can have for a while, with 10 for all its numbers.
    static IEnumerable<SpellPart> EveryLasting() => Data.Effects.AppliedEffect.Kinds.Where(kind => kind.Value).Select(kind => kind.Key).Concat(SpellPart.Lasting.OfSpells).Select(kind =>
    {
        var form = JsonNode.Parse(RecordSerializer.ToJson(new Spell { Parts = [new SpellPart.Lasting { To = SpellPart.Self, Effect = (Data.Effects.Effect)Activator.CreateInstance(kind)! }] }))!;
        foreach (var field in RecordShape.Of(kind).Fields.Where(field => (field.Value.Kind == ValueKind.Nullable ? field.Value.Element! : field.Value).IsNumber))
            form["parts"]![0]!["effect"]![field.JsonName] = 10;
        return RecordSerializer.FromJson<Spell>(form.ToJsonString()).Parts[0];
    });

    /// <summary>Whatever a rank changes in a spell without a word about it is said: each kind of part alone, and each lasting effect.</summary>
    [Fact]
    public void NoPartIsPassedOver()
    {
        var parts = SpellRecordTests.EveryPart().PartLists.SelectMany(list => list.Parts).Concat(EveryLasting()).ToList();
        var spell = new Spell { Description = "It burns.", Mana = 100, Power = new() { Base = 100 }, Augments = ["strength", "duration", "chance"] };
        foreach (var (where, holding) in new (string, Func<SpellPart, Spell>)[] { ("", part => spell with { Parts = [part] }), ("in winter", part => spell with { Seasons = [new() { Season = SpellSeason.Winter, Parts = [part] }] }) })
            Assert.Empty(parts.SelectMany((part, i) => Silent($"{i} {RecordShape.Of(part.GetType()).Name} {(part as SpellPart.Lasting)?.Effect.Type} {where}", holding(part))));
        Assert.Equal(62, parts.OfType<SpellPart.Lasting>().Select(part => part.Effect.GetType()).Distinct().Count());
    }

    /// <summary>The same for the spells the game has, as they are written (GM7 steps A5 and A6): no spot is empty or says less than the rank does.</summary>
    [Fact]
    public void NoSpotOfTheGamesSpellsIsSilent() => Assert.Empty(SpellDataTests.Committed().Spells.SelectMany(spell => Silent(spell.Key, spell.Value)));
}
