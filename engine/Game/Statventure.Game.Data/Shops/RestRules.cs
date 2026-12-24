using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Shops;

/// <summary>Why nobody rested or camped.</summary>
public enum RestRefusal
{
    /// <summary>A battle, a waiting encounter or a journey: the one lock of the shops too.</summary>
    Busy,
    /// <summary>An inn stands only in a settlement the hero may enter.</summary>
    NotInSettlement,
    TooFewCoins,
    /// <summary>There are no Camping Supplies in the pack.</summary>
    NoSupplies,
}

/// <summary>The settlement whose inn the hero stands before: its name, and whether it is a castle city (else a town).</summary>
public sealed record RestPlace(string Name, bool CastleCity);

/// <summary>
/// A rest or a camp: the hero and the companions after it (the very same when it was refused), what the status line says, how
/// many minutes of the game's clock are to pass (0 when it was refused), and whether the Camping Supplies were kept.
/// </summary>
public sealed record Rested(ActorSheet Hero, IReadOnlyList<Drinker> Companions, string Message, double Minutes = 0, RestRefusal? Refusal = null)
{
    public bool Kept { get; init; }
}

/// <summary>
/// Resting at an inn and camping (GM6 step A7; Docs/Game/Towns.md, "How it works"; the old <c>rest</c> and <c>camp</c>,
/// <c>old-game/scripts/map.js</c> 976–992 and 1019–1034): who may, what it costs, how long it takes and what everybody gets back.
/// Pure: sheets in, sheets out. What the hours do besides (the clock, a new day, the shelves' next goods, the 5 % an hour)
/// and what a rest does to a journey (its destination goes, the kilometres at the last rest are set) are the caller's, whenever
/// <see cref="Rested.Refusal"/> is none.
/// </summary>
/// <param name="sheets">What the sheets are read with, no battle's.</param>
public sealed class RestRules(SheetContext sheets)
{
    public const double RestMinutes = 10 * 60;
    public const double CampMinutes = 8 * 60;

    /// <summary>What camping uses up, by its id.</summary>
    public const string CampingSupplies = "consumable-camping-supplies";

    /// <summary>What a night at the inn costs, in silver, however many travel with the hero.</summary>
    public static double PriceOf(bool castleCity) => castleCity ? 25 : 15;

    /// <summary>Why the hero can't rest now (<paramref name="place"/> none: not in a settlement), or none. At full strength it is allowed: it passes the time.</summary>
    public static (RestRefusal Refusal, string Message)? WhyNoRest(RestPlace? place, ActorSheet hero, bool busy) =>
        busy ? (RestRefusal.Busy, "You can't rest now.")
        : place is null ? (RestRefusal.NotInSettlement, "Reach a settlement to rest.")
        : PriceOf(place.CastleCity) is var price && ShopRules.WalletValue(hero.Purse) < price ? (RestRefusal.TooFewCoins, $"You need {ShopRules.FormatPrice(price)} to rest here.")
        : null;

    /// <summary>Why the hero can't camp now, or none. It is allowed anywhere, in a settlement too.</summary>
    public static (RestRefusal Refusal, string Message)? WhyNoCamp(ActorSheet hero, bool busy) =>
        busy ? (RestRefusal.Busy, "You can't camp now.")
        : hero.GearOrEmpty.Count(CampingSupplies) == 0 ? (RestRefusal.NoSupplies, "You need Camping Supplies to camp.")
        : null;

    /// <summary>Ten hours at the inn, paid for, or a reason why not.</summary>
    public Rested Rest(RestPlace? place, ActorSheet hero, IReadOnlyList<Drinker> companions, bool busy = false)
    {
        if (WhyNoRest(place, hero, busy) is var (refusal, why))
            return new(hero, companions, why, Refusal: refusal);
        var price = PriceOf(place!.CastleCity);
        hero = hero with { Purse = ShopRules.Spend(hero.Purse, price)! };
        return Restored(hero, companions, $"Rested 10 hours in {place.Name} for {ShopRules.FormatPrice(price)}. ", RestMinutes);
    }

    /// <summary>
    /// Eight hours in the open, or a reason why not. One set of Camping Supplies goes, the first in the pack, a favourite's star with
    /// the last (fault T 12), but for a chance of <paramref name="keepChance"/> percent (the classes', GM8). It always takes one draw,
    /// as the old game did (GM6-P2).
    /// </summary>
    public Rested Camp(ActorSheet hero, IReadOnlyList<Drinker> companions, double keepChance, Func<double> random, bool busy = false)
    {
        if (WhyNoCamp(hero, busy) is var (refusal, why))
            return new(hero, companions, why, Refusal: refusal);
        var kept = random() * 100 < keepChance;
        if (!kept)
            hero = hero with { Gear = hero.GearOrEmpty.Without(CampingSupplies) };
        return Restored(hero, companions, $"Camped for 8 hours. {(kept ? "Camping Supplies recovered" : "One set of Camping Supplies consumed")}; ", CampMinutes) with { Kept = kept };
    }

    /// <summary>
    /// What a rest or a camp gives this party back, for the buttons' tooltips: "HP and Mana", or "Mana" when nothing can heal
    /// any of them (fault T 16).
    /// </summary>
    public string GivesBack(ActorSheet hero, IReadOnlyList<Drinker> companions) => Everybody(hero, companions).Any(CanBeHealed) ? "HP and Mana" : "Mana";

    static IEnumerable<ActorSheet> Everybody(ActorSheet hero, IReadOnlyList<Drinker> companions) => companions.Select(one => one.Sheet).Prepend(hero);

    bool CanBeHealed(ActorSheet sheet) => !ActorRules.RaceTotalsOf(sheet, sheets).HealingDisabled;

    /// <summary>
    /// Everybody with all their HP and Mana, but no HP for those whom nothing heals, hero and companion alike (GM6-16). The words
    /// name the ones who stay hurt.
    /// </summary>
    Rested Restored(ActorSheet hero, IReadOnlyList<Drinker> companions, string before, double minutes)
    {
        var after = ActorRules.RestoreBoth(hero, sheets);
        IReadOnlyList<Drinker> others = [.. companions.Select(one => one with { Sheet = ActorRules.RestoreBoth(one.Sheet, sheets) })];
        string[] hurt = [.. others.Prepend(new("", "you", after)).Where(one => !CanBeHealed(one.Sheet) && one.Sheet.Hp < ActorRules.MaxHp(one.Sheet, sheets)).Select(one => one.Name)];
        var but = hurt.Length == 0 ? "" : $", but nothing heals {(hurt.Length == 1 ? "" : string.Join(", ", hurt[..^1]) + " and ")}{hurt[^1]}";
        return new(after, others, $"{before}{GivesBack(hero, companions)} fully restored{but}.", minutes);
    }
}
