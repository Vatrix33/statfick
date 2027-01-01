using Statventure.Game.Data.Battles;

namespace Statventure.Game.Tests;

/// <summary>
/// The game's 23 kinds of weather as a battle has them, from the committed world's files. What each of them does is held to the approved table
/// (GM5-13, Docs/Game/Combat.md) by <see cref="BattleWeatherDataTests"/>.
/// </summary>
static class TestWeatherInBattle
{
    static readonly Lazy<BattleWeathers> Read = new(() => BattleWeathers.Of(WorldDataTests.Committed));

    public static BattleWeathers Game => Read.Value;

    /// <summary>What each does, by the kind's id, in their order.</summary>
    public static IReadOnlyDictionary<string, WeatherInBattle> Kinds { get; } = new OrderedDictionary<string, WeatherInBattle>(Game.Kinds.Select(kind => KeyValuePair.Create(kind.Key, kind.Value.Does)));

    /// <summary>Those that change something in a battle.</summary>
    public static IEnumerable<string> ThatDoSomething => Kinds.Where(kind => kind.Value.EverySpellDamage != 0 || kind.Value.SpellDamage.Count > 0 || kind.Value.Effects.Count > 0).Select(kind => kind.Key);

    public static BattleWeather Of(string kind) => Game.Kinds[kind];
}
