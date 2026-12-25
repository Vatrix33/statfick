using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Screens.Battle;

/// <summary>An enemy Dev Mode's combat test can set up: its name, its sheet and what is in no sheet.</summary>
sealed record TestEnemy(string Name, ActorSheet Sheet, FighterTraits Traits);

/// <summary>
/// <b>Stand-in until GM9</b>, whose bestiary makes this list from the enemy files: six of the old game's enemies
/// (<c>old-game/enemies/</c>) with their attributes and gear, without their classes (GP-1), spells (GM7) and drop tables, for Dev Mode's
/// combat test alone. Two bandits and a goblin with weapons, a wolf with claws, and two for a hero of Level 10 and 15. Their gear is
/// placeholders, as in the old files, forged for each of them as the battle begins (GM5-186).
/// </summary>
static class TestEnemies
{
    /// <summary>By name, as the list shows them.</summary>
    public static IReadOnlyList<TestEnemy> All { get; } = new[]
    {
        Enemy("Goblin", "goblin", 1, [10, 10, 10, 10, 10, 10, 10, 10], "forge-weapon-1-club", armor: "forge-armor-garb"),
        Enemy("Adult Wolf", "wolf", 5, [21, 18, 14, 18, 14, 14, 19, 14], claws: "beast-claws"),
        Enemy("Bandit", "human", 4, [21, 18, 13, 15, 13, 13, 13, 13], "forge-weapon-1-longsword+rapier", "forge-armor-buckler", "forge-armor-full-plate+chainmail"),
        Enemy("Bandit Archer", "human", 4, [13, 14, 13, 23, 13, 13, 15, 15], "forge-weapon-2-shortbow", "forge-weapon-2-shortbow", "forge-armor-leather-armor"),
        Enemy("Highway Bandit", "human", 10, [35, 33, 19, 34, 19, 19, 25, 22], "forge-weapon-1-longsword+rapier", armor: "forge-armor-leather-armor"),
        Enemy("Bandit Captain", "human", 15, [47, 44, 24, 39, 24, 24, 34, 28], "forge-weapon-1-longsword+rapier", "forge-armor-kite-shield", "forge-armor-leather-armor"),
    }.OrderBy(enemy => enemy.Name, StringComparer.Ordinal).ToList();

    // The attributes in the sheet's order: Strength, Vitality, Mind, Dexterity, Intelligence, Wisdom, Speed, Luck.
    static TestEnemy Enemy(string name, string race, int level, int[] attributes, string? weapon = null, string? offHand = null, string? armor = null, string? claws = null) =>
        new(name, new ActorSheet
        {
            Race = race,
            Level = level,
            Attributes = AttributeSet.From(key => attributes[AttributeKeys.All.ToList().IndexOf(key)]),
            Purse = new(),
            Gear = new ActorGear
            {
                Equipment = new() { PrimaryHand = weapon, OffHand = offHand, Armor = armor },
                Items = [.. new[] { weapon, offHand, armor }.OfType<string>().Distinct()],
            },
        }, new FighterTraits { NaturalWeapon = claws });

    /// <summary>
    /// <paramref name="count"/> of <paramref name="enemy"/> as fighters, all of one name: the battle numbers them (GM5-133). Each has gear of its
    /// own, forged about its level from <paramref name="random"/>: the same draws, the same gear.
    /// </summary>
    public static IReadOnlyList<Fighter> Fighters(TestEnemy enemy, int count, ItemRules items, Func<double> random) => [.. Enumerable.Range(1, count).Select(number =>
        new Fighter($"enemy-{number}", enemy.Name, BattleSide.Enemies, items.Armed(enemy.Sheet, random)) { Traits = enemy.Traits })];
}
