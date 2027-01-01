using Statventure.Game.Data.World;
using Statventure.Packs;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// Every kind of weather as a battle has it, a mod's with the game's, from the world's records (<see cref="WorldWeather.InBattle"/>;
/// GM5 step A7, GM5-202; Docs/Game/Combat.md, "The weather in battle"). No kind is named here: the continent says which one is the clear sky.
/// </summary>
public sealed class BattleWeathers
{
    readonly string? _clear;

    /// <summary>No kinds: a battle that knows no weather.</summary>
    public static BattleWeathers None { get; } = new([], null);

    /// <param name="clear">The id of the clear sky.</param>
    internal BattleWeathers(IEnumerable<BattleWeather> kinds, string? clear)
    {
        Kinds = new OrderedDictionary<string, BattleWeather>(kinds.Select(kind => KeyValuePair.Create(kind.Id, kind)), StringComparer.Ordinal);
        _clear = clear;
    }

    /// <summary>The kinds by id, in the weathers' order.</summary>
    public IReadOnlyDictionary<string, BattleWeather> Kinds { get; }

    /// <summary>
    /// What a battle in the open has under a kind, however strong it is there (GM5-13 has one number for each); none under a clear sky, as
    /// the map says nothing of it (GM4-29), and for a kind there isn't.
    /// </summary>
    public BattleWeather? InTheOpen(string kind) => kind == _clear ? null : Kinds.GetValueOrDefault(kind);

    /// <summary>Those a battle in the open can have from its place: every kind but the clear sky.</summary>
    public IEnumerable<BattleWeather> OfTheOpen => Kinds.Values.Where(kind => kind.Id != _clear);

    /// <summary>The game's: an entry in the weathers' folder that isn't one is the data's <see cref="DataFileException"/>.</summary>
    public static BattleWeathers Load(VirtualFileSystem data) => Of(WorldTables.Load(data));

    /// <summary>The checks' and the screens': one that doesn't read keeps out only itself.</summary>
    public static BattleWeathers Read(VirtualFileSystem data) => Of(WorldTables.Read(data));

    /// <summary>The weathers of a world. The name of the clear sky is no thing's, as a sentence would have it ("Clear"): it is called "the Clear Weather" (GM5-155).</summary>
    public static BattleWeathers Of(WorldTables world)
    {
        var clear = world.Continent?.Clear;
        return new(world.Weather.Select(kind => new BattleWeather(kind.Key, kind.Value.Name, kind.Value.InBattle ?? WeatherInBattle.Nothing)
        {
            Called = kind.Key == clear ? $"the {kind.Value.Name} Weather" : null,
        }), clear);
    }
}
