using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// Resting and camping (<see cref="RestRules"/>, GM6 step A7): what the old game's visits (<see cref="OldRestTests"/>) don't reach: the
/// reasons it never gave, the party nothing heals, and the words for each.
/// </summary>
public class RestRulesTests
{
    const string Supplies = RestRules.CampingSupplies;
    static readonly SheetContext Context = ItemRulesTests.Rules.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces));
    static readonly RestRules Rules = new(Context);
    static readonly RestPlace Castle = new("Alderkeep", CastleCity: true);
    static readonly RestPlace Town = new("Millhaven", CastleCity: false);

    static ActorSheet Hero(string race = "human", int hp = 1, int mana = 1, int silver = 100, int supplies = 1) => new()
    {
        Race = race, Level = 30, Attributes = AttributeSet.All(40), Hp = hp, Mana = mana, Purse = new() { Silver = silver },
        Gear = new() { Items = [.. Enumerable.Repeat(Supplies, supplies)] },
    };

    static Drinker Companion(string name, string race = "human", int hp = 1) => new(name.ToLowerInvariant(), name, Hero(race, hp));

    static (int Hp, int Mana) Full(ActorSheet sheet) => (JsNumbers.ToInt(ActorRules.MaxHp(sheet, Context)), JsNumbers.ToInt(ActorRules.MaxMana(sheet, Context)));

    static double NoDraw() => throw new InvalidOperationException("no draw");

    [Theory]
    [InlineData(true, 24, "You need 25 Silver to rest here.")]
    [InlineData(true, 25, null)]
    [InlineData(false, 14, "You need 15 Silver to rest here.")]
    [InlineData(false, 15, null)]
    public void AnInnAsksForItsPrice(bool castle, int silver, string? why)
    {
        var (place, hero) = (castle ? Castle : Town, Hero(silver: silver));
        Assert.Equal(why, RestRules.WhyNoRest(place, hero, busy: false)?.Message);
        var rested = Rules.Rest(place, hero, []);
        Assert.Equal(why is null ? null : RestRefusal.TooFewCoins, rested.Refusal);
        Assert.Equal(why ?? $"Rested 10 hours in {place.Name} for {silver} Silver. HP and Mana fully restored.", rested.Message);
        Assert.Equal((why is null ? 0 : silver, why is null ? 600 : 0), (ShopRules.WalletValue(rested.Hero.Purse), rested.Minutes));
        // Dearer coins are changed.
        Assert.Equal(new Purse { Silver = castle ? 75 : 85 }, Rules.Rest(place, hero with { Purse = new() { Gold = 1 } }, []).Hero.Purse);
    }

    /// <summary>Every reason changes nothing, says why, and takes no draw; the first that holds is named.</summary>
    [Fact]
    public void WhoeverCannotRestOrCampIsToldWhyAndStaysAsTheyAre()
    {
        var (poor, party) = (Hero(silver: 0, supplies: 0), (IReadOnlyList<Drinker>)[Companion("Alda")]);
        Assert.All(new[]
        {
            (Rules.Rest(Town, poor, party, busy: true), RestRefusal.Busy, "You can't rest now."),
            (Rules.Rest(null, poor, party, busy: true), RestRefusal.Busy, "You can't rest now."),
            (Rules.Rest(null, poor, party), RestRefusal.NotInSettlement, "Reach a settlement to rest."),
            (Rules.Rest(Town, poor, party), RestRefusal.TooFewCoins, "You need 15 Silver to rest here."),
            (Rules.Camp(poor, party, 100, NoDraw, busy: true), RestRefusal.Busy, "You can't camp now."),
            (Rules.Camp(poor, party, 100, NoDraw), RestRefusal.NoSupplies, "You need Camping Supplies to camp."),
        }, one =>
        {
            Assert.Equal((one.Item2, one.Item3, 0.0, false), (one.Item1.Refusal!.Value, one.Item1.Message, one.Item1.Minutes, one.Item1.Kept));
            Assert.Same(poor, one.Item1.Hero);
            Assert.Same(party, one.Item1.Companions);
        });
        Assert.Null(RestRules.WhyNoRest(Town, Hero(silver: 15), busy: false));
        Assert.Null(RestRules.WhyNoCamp(Hero(), busy: false));
    }

    /// <summary>One draw always (GM6-P2), kept below the chance; the first set in the pack goes.</summary>
    [Theory]
    [InlineData(0, 0.0, false)]
    [InlineData(50, 0.499, true)]
    [InlineData(50, 0.5, false)]
    [InlineData(100, 0.999, true)]
    [InlineData(130, 0.999, true)]
    [InlineData(-5, 0.0, false)]
    public void SuppliesAreKeptByChance(double chance, double draw, bool kept)
    {
        var draws = Draws.Of([draw]);
        var hero = Hero() with { Gear = new() { Items = ["consumable-tripwire", Supplies, "consumable-antidote", Supplies], Favourites = [Supplies] } };
        var camped = Rules.Camp(hero, [], chance, draws.Next);
        Assert.Single(draws.Taken);
        Assert.Equal((kept, 480.0), (camped.Kept, camped.Minutes));
        Assert.Equal(kept ? hero.GearOrEmpty.Items : ["consumable-tripwire", "consumable-antidote", Supplies], camped.Hero.GearOrEmpty.Items);
        // The star stays with the set that is left, and goes with the last (T 12).
        Assert.Equal([Supplies], camped.Hero.GearOrEmpty.Favourites);
        Assert.Equal($"Camped for 8 hours. {(kept ? "Camping Supplies recovered" : "One set of Camping Supplies consumed")}; HP and Mana fully restored.", camped.Message);
        if (!kept)
            Assert.Empty(Rules.Camp(camped.Hero, [], 0, () => 0).Hero.GearOrEmpty.Favourites);
    }

    /// <summary>Whom nothing heals gets the Mana alone, hero and companion alike (GM6-16); the words are the same for every party (GM6-95).</summary>
    [Theory]
    [InlineData("human", "")]
    [InlineData("undead", "")]
    [InlineData("undead", "Alda")]
    [InlineData("human", "Bram+ Cole")]
    [InlineData("undead", "Bram+")]
    public void WhomNothingHealsGetsTheMana(string race, string companions)
    {
        // A "+" is an undead companion.
        var hero = Hero(race);
        IReadOnlyList<Drinker> party = [.. companions.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(one => Companion(one.TrimEnd('+'), one.EndsWith('+') ? "undead" : "human"))];
        foreach (var rested in new[] { Rules.Rest(Town, hero, party), Rules.Camp(hero, party, 0, () => 0.5) })
        {
            Assert.EndsWith(" HP and Mana fully restored.", rested.Message, StringComparison.Ordinal);
            Assert.Equal(party.Select(one => (one.Id, one.Name)), rested.Companions.Select(one => (one.Id, one.Name)));
            foreach (var (before, after) in party.Select(one => one.Sheet).Prepend(hero).Zip(rested.Companions.Select(one => one.Sheet).Prepend(rested.Hero)))
                Assert.Equal((before.Race == "undead" ? before.Hp : Full(before).Hp, Full(before).Mana), (after.Hp, after.Mana));
        }
    }
}
