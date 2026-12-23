using Statventure.Game.Data.Actors;

namespace Statventure.Game.Data.Battles;

/// <summary>How a battle ended.</summary>
public enum BattleOutcome
{
    /// <summary>No enemy stands: the loot is the party's to take.</summary>
    Victory,

    /// <summary>No hero stands. The party keeps all it had, and what the fallen enemies paid.</summary>
    Defeat,

    /// <summary>The party got away: it keeps what the fallen enemies paid and leaves their loot.</summary>
    Escaped,
}

/// <summary>A piece of loot: the item's id, and the id of the fighter that left it.</summary>
public sealed record Loot(string Item, string From);

/// <summary>
/// What a battle has brought (GM5 step A9; the old <c>experienceEarned</c>, <c>moneyEarned</c> and <c>lootItems</c>). The EXP and
/// the silver are on the heroes' sheets already and are here only to be shown; the loot waits. After a victory whoever shows
/// the rewards keeps this until the player has taken the loot (<see cref="Take"/>) or left it, also over a save (GM5-2, fault
/// 21; the record is step A11's), and then lets it go. It names items by their ids and asks no data for them, so nothing is
/// lost from it when a mod is gone or the items aren't loaded yet.
/// </summary>
public sealed record BattleSpoils
{
    public static BattleSpoils None { get; } = new();

    /// <summary>The EXP of all the fallen, as each hero gets it before their own bonus.</summary>
    public double Experience { get; init; }

    /// <summary>
    /// What each hero got of it, by their ids: their own bonus in it (Studious Quill), and only what was paid while they could learn.
    /// This is what the rewards show (GM5-27). Whoever got nothing isn't in it.
    /// </summary>
    public IReadOnlyDictionary<string, double> Learned { get; init; } = new Dictionary<string, double>();

    /// <summary>The silver of all the fallen, the party's bonuses in it.</summary>
    public double Silver { get; init; }

    /// <summary>What they left, in the order it was found, a piece once for each copy. Empty after a defeat or an escape.</summary>
    public IReadOnlyList<Loot> Loot { get; init; } = [];

    /// <summary>The hero with all of the loot at the end of the pack.</summary>
    public ActorSheet Take(ActorSheet hero) => Loot.Count == 0 ? hero
        : hero with { Gear = hero.GearOrEmpty with { Items = [.. hero.GearOrEmpty.Items, .. Loot.Select(loot => loot.Item)] } };

    public bool Equals(BattleSpoils? other) =>
        other is not null && Experience == other.Experience && Silver == other.Silver && Loot.SequenceEqual(other.Loot)
        && Learned.Count == other.Learned.Count && Learned.All(one => other.Learned.TryGetValue(one.Key, out var experience) && experience == one.Value);

    public override int GetHashCode() => HashCode.Combine(Experience, Silver, Loot.Count);
}
