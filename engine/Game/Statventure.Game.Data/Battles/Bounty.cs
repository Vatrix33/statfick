namespace Statventure.Game.Data.Battles;

/// <summary>An entry of an enemy's drop table: how likely the item is, in percent, and how many there are of it then.</summary>
public sealed record Drop(string Item, double Chance, int Minimum = 1, int Maximum = 1);

/// <summary>An ingredient an enemy may leave; a seldom one is half as likely as its rarity makes it.</summary>
public sealed record IngredientDrop(string Item, bool Seldom = false);

/// <summary>
/// What an enemy is worth and may leave when it falls, beside what its level gives and what it carries (GM5 step A9): its
/// file's part, which GM9's records fill. <see cref="Plain"/>: nothing of its own.
/// </summary>
public sealed record Bounty
{
    public static Bounty Plain { get; } = new();

    /// <summary>A factor on its EXP (<c>experienceRewardMultiplier</c>).</summary>
    public double ExperienceFactor { get; init; } = 1;

    /// <summary>A factor on its silver (<c>moneyRewardMultiplier</c>).</summary>
    public double SilverFactor { get; init; } = 1;

    /// <summary>Its drop table, in order: every entry has its own chance.</summary>
    public IReadOnlyList<Drop> Drops { get; init; } = [];

    /// <summary>The items it never leaves, carried or in its drop table (<c>noDropItems</c>).</summary>
    public IReadOnlyList<string> Keeps { get; init; } = [];

    /// <summary>The ingredients it may leave (alchemy-data.js's <c>DROPS</c>).</summary>
    public IReadOnlyList<IngredientDrop> Ingredients { get; init; } = [];

    /// <summary>
    /// A boss's ingredients (<c>BOSS_DROPS</c>): one of them always, each other by a chance of its own. With these
    /// <see cref="Ingredients"/> doesn't count.
    /// </summary>
    public IReadOnlyList<string> SureIngredients { get; init; } = [];

    /// <summary>
    /// With what every enemy of its kind may leave at the end of its drop table, unless it is there already: for GM9, as it
    /// reads an enemy's file (the old <c>validateEnemy</c>, combat.js 6390–6412).
    /// </summary>
    public Bounty OfKind(string? race, bool vampire, bool unique, bool inert)
    {
        const string sword = "masterwork-stunted-sword";
        // A goblin's sword has one chance, whatever its file says.
        var own = race == "goblin" ? [.. Drops.Select(drop => drop.Item == sword ? new(sword, 5) : drop)] : Drops;
        var fiend = race is "demon" or "devil";
        (Drop Drop, bool Leaves)[] kinds =
        [
            (new(sword, 5), race == "goblin"),
            (new("key-item-blood-crystal", 1), vampire),
            (new("masterwork-noble-hero", 1), fiend && !unique),
            (new("masterwork-hexbane-coat", 1), (fiend || race == "undead") && !unique && !inert),
            (new("key-item-shadow-crystal", 0.05), !inert),
        ];
        return this with { Drops = [.. own, .. kinds.Where(kind => kind.Leaves && !own.Any(drop => drop.Item == kind.Drop.Item)).Select(kind => kind.Drop)] };
    }
}
