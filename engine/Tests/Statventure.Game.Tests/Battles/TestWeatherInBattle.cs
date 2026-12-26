using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Tests;

/// <summary>
/// What each of the 23 kinds of weather does in a battle (GM5-13, Docs/Game/Combat.md; GM5 step A7), by the kind's id. The kinds
/// ship as <c>world.weather</c> (GM4 step A5) without this part of theirs; until it is data too, nothing of it ships.
/// </summary>
static class TestWeatherInBattle
{
    static WeatherInBattle Spells(params (string Element, double Percent)[] spells) => new() { SpellDamage = spells.ToDictionary(spell => spell.Element, spell => spell.Percent) };

    static Effect Accuracy(double percent) => new WeaponHitPercent { Amount = percent };
    static Effect Ranged(double percent) => new WeaponHitPercent { WeaponType = "ranged", Amount = percent };
    static Effect Healing(double percent) => new HealingReceivedPercent { Amount = percent };
    static Effect CostLess(double percent) => new SpellCostPercent { Amount = percent };

    public static readonly IReadOnlyDictionary<string, WeatherInBattle> Kinds = new Dictionary<string, WeatherInBattle>
    {
        ["clear"] = new(),
        ["overcast"] = new(),
        ["light-rain"] = Spells(("water", 5), ("fire", -5)),
        ["heavy-rain"] = Spells(("water", 10), ("fire", -10)),
        ["torrential-rain"] = Spells(("water", 20), ("fire", -20)),
        ["thunderstorm"] = Spells(("lightning", 20), ("water", 10)) with { Effects = [Ranged(-15)] },
        ["fog"] = Spells(("dark", 10)) with { Effects = [Ranged(-20)] },
        ["gale"] = Spells(("wind", 15)) with { Effects = [Ranged(-20)] },
        ["snowfall"] = Spells(("ice", 10), ("fire", -5)),
        ["blizzard"] = Spells(("ice", 25), ("fire", -15)) with { Effects = [new StatPercent { Target = "speed", Amount = -5 }, new StatPercent { Target = "dexterity", Amount = -5 }] },
        ["drought"] = Spells(("fire", 15), ("earth", 10), ("ice", -15), ("water", -15)),
        ["sandstorm"] = Spells(("earth", 15), ("wind", 10)) with { Effects = [Accuracy(-15)] },
        ["hail"] = Spells(("ice", 10), ("earth", 10)) with { Effects = [Ranged(-10)] },
        ["frost"] = Spells(("ice", 10), ("water", -10)),
        ["ashfall"] = Spells(("fire", 10), ("earth", 5), ("water", -5), ("nature", -10)),
        ["heavy-ash"] = Spells(("fire", 20), ("earth", 15), ("water", -15), ("nature", -20)),
        ["abyssal-gloom"] = Spells(("dark", 10), ("death", 10), ("blood", 10), ("holy", -10)),
        ["spore-bloom"] = Spells(("nature", 15)) with { Effects = [Healing(15)] },
        ["marsh-miasma"] = Spells(("death", 15), ("nature", 10)) with { Effects = [Healing(-15)] },
        ["mana-storm"] = new() { EverySpellDamage = 30, Effects = [CostLess(20), new IncomingSpellMissChance { Amount = 5 }] },
        ["aurora"] = Spells(("holy", 15), ("ice", 10)) with { Effects = [CostLess(10)] },
        ["blood-moon"] = Spells(("blood", 20), ("dark", 15), ("holy", -15)),
        ["starfall"] = new() { EverySpellDamage = 10 },
    };

    /// <summary>Those that change something in a battle.</summary>
    public static IEnumerable<string> ThatDoSomething => Kinds.Where(kind => kind.Value.EverySpellDamage != 0 || kind.Value.SpellDamage.Count > 0 || kind.Value.Effects.Count > 0).Select(kind => kind.Key);

    /// <summary>As a battle's rules look a kind up (<see cref="BattleRules.Weather"/>).</summary>
    public static BattleWeather? Find(string kind) => Kinds.ContainsKey(kind) ? Of(kind) : null;

    /// <summary>
    /// A kind as a battle's weather, by the name its id says (<c>heavy-rain</c>: "Heavy Rain"), which is its record's (<see cref="BattleWeatherTests"/>).
    /// Of the 23 only "Clear" names no thing that could pass.
    /// </summary>
    public static BattleWeather Of(string kind) => new(kind, string.Join(' ', kind.Split('-').Select(word => char.ToUpperInvariant(word[0]) + word[1..])), Kinds[kind]) { Called = kind == "clear" ? "the Clear Weather" : null };
}
