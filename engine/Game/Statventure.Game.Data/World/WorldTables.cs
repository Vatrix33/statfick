using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// The world's records from the game's data (GM4 step A5): each kind's entries directly in its folder, by id (the entry's
/// name), the regions, links, weathers and seasons in their order (the same number by id), and the continent. <see cref="Load"/> is
/// the game's (an entry there of another kind is the data's <see cref="DataFileException"/>); <see cref="Read"/> the
/// checks' (it passes over an entry that doesn't read, whose own problem is reported where it is). The regions' order
/// settles a point between two regions and, with the links', numbers the road graph.
/// </summary>
public sealed class WorldTables
{
    // Each kind read when first asked for (a check reads only the kinds it needs).
    readonly Lazy<IReadOnlyDictionary<string, WorldRegion>> _regions;
    readonly Lazy<IReadOnlyDictionary<string, WorldLink>> _links;
    readonly Lazy<IReadOnlyDictionary<string, WorldWeather>> _weather;
    readonly Lazy<IReadOnlyDictionary<string, WorldSeason>> _seasons;
    readonly Lazy<IReadOnlyDictionary<string, WorldClimate>> _climates;
    readonly Lazy<IReadOnlyDictionary<string, WorldLand>> _land;
    readonly Lazy<IReadOnlyDictionary<string, WorldCover>> _covers;
    readonly Lazy<IReadOnlyDictionary<string, WorldLook>> _looks;
    readonly Lazy<IReadOnlyDictionary<string, WorldModel>> _models;
    readonly Lazy<IReadOnlyDictionary<string, WorldGuide>> _guides;
    readonly Lazy<WorldContinent?> _continent;
    readonly Lazy<WorldTiling?> _tiling;

    WorldTables(VirtualFileSystem data, bool strict)
    {
        _regions = new(() => Entries<WorldRegion>(data, WorldNames.RegionsFolder, strict, r => r.Order));
        _links = new(() => Entries<WorldLink>(data, WorldNames.LinksFolder, strict, l => l.Order));
        _weather = new(() => Entries<WorldWeather>(data, WorldNames.WeatherFolder, strict, w => w.Order));
        _seasons = new(() => Entries<WorldSeason>(data, WorldNames.SeasonsFolder, strict, s => s.Order));
        _climates = new(() => Entries<WorldClimate>(data, WorldNames.ClimatesFolder, strict, _ => 0));
        _land = new(() => Entries<WorldLand>(data, WorldNames.LandFolder, strict, _ => 0));
        _covers = new(() => Entries<WorldCover>(data, WorldNames.CoversFolder, strict, _ => 0));
        _looks = new(() => Entries<WorldLook>(data, WorldNames.LooksFolder, strict, _ => 0));
        _models = new(() => Entries<WorldModel>(data, WorldNames.ModelsFolder, strict, _ => 0));
        _guides = new(() => Entries<WorldGuide>(data, WorldNames.GuidesFolder, strict, _ => 0));
        _continent = new(() => strict ? data.Load<WorldContinent>(WorldNames.Continent) : Entry<WorldContinent>(data, WorldNames.Continent));
        _tiling = new(() => strict ? data.Load<WorldTiling>(WorldNames.Tiling) : Entry<WorldTiling>(data, WorldNames.Tiling));
    }

    WorldTables(WorldTables from, IReadOnlyDictionary<string, WorldRegion> regions, IReadOnlyDictionary<string, WorldLink> links, IReadOnlyDictionary<string, WorldLand> land)
    {
        (_weather, _seasons, _climates, _covers, _looks, _models, _guides, _continent, _tiling) =
            (from._weather, from._seasons, from._climates, from._covers, from._looks, from._models, from._guides, from._continent, from._tiling);
        (_regions, _links, _land) = (new(regions), new(links), new(land));
    }

    /// <summary>The same world without a region and the links to it.</summary>
    internal WorldTables Without(string region) =>
        new(this, Kept(Regions, r => r.Key != region), Kept(Links, l => l.Value.Ends.All(e => e.Region != region)), Land);

    /// <summary>The same world with another land in place of the one called <paramref name="name"/>.</summary>
    internal WorldTables With(string name, WorldLand land) => new(this, Regions, Links, new Dictionary<string, WorldLand>(Land) { [name] = land });

    static OrderedDictionary<string, T> Kept<T>(IReadOnlyDictionary<string, T> from, Func<KeyValuePair<string, T>, bool> kept) => new(from.Where(kept), StringComparer.Ordinal);

    /// <summary>The regions in their order (the old <c>WorldRules.regions</c>).</summary>
    public IReadOnlyDictionary<string, WorldRegion> Regions => _regions.Value;

    /// <summary>The links between regions in their order.</summary>
    public IReadOnlyDictionary<string, WorldLink> Links => _links.Value;

    /// <summary>The kinds of weather in their order (<c>weather-list.md</c>'s).</summary>
    public IReadOnlyDictionary<string, WorldWeather> Weather => _weather.Value;

    /// <summary>The seasons in their order: together a year, which begins with the first.</summary>
    public IReadOnlyDictionary<string, WorldSeason> Seasons => _seasons.Value;

    /// <summary>The climates, by id (ordinal).</summary>
    public IReadOnlyDictionary<string, WorldClimate> Climates => _climates.Value;

    /// <summary>The lands, by id (ordinal): the continent's and regions' own.</summary>
    public IReadOnlyDictionary<string, WorldLand> Land => _land.Value;

    /// <summary>The kinds of ground, by id (ordinal).</summary>
    public IReadOnlyDictionary<string, WorldCover> Covers => _covers.Value;

    /// <summary>The looks of the map's models, by id (ordinal); <see cref="WorldLooks"/> puts them together.</summary>
    public IReadOnlyDictionary<string, WorldLook> Looks => _looks.Value;

    /// <summary>The things that stand on the map, by id (ordinal): the name a region's scatter, features and places say.</summary>
    public IReadOnlyDictionary<string, WorldModel> Models => _models.Value;

    /// <summary>
    /// What stands on the map for a <paramref name="thing"/> of a region (town, castle-city, house): the region's own, by both
    /// names (town-alder-vale; GM4-95, GM4-96), else the one for every region (a mod's region without its own has the plain
    /// town); null where there is neither.
    /// </summary>
    public WorldModel? ModelIn(string region, string thing) => Models.GetValueOrDefault(thing + "-" + region) ?? Models.GetValueOrDefault(thing);

    /// <summary>What belongs to the regions beside their maps, by id (ordinal); each names its region.</summary>
    public IReadOnlyDictionary<string, WorldGuide> Guides => _guides.Value;

    /// <summary>The continent's numbers (from <see cref="Read"/>: null when there are none that read).</summary>
    public WorldContinent? Continent => _continent.Value;

    /// <summary>The numbers of the ground's bake (from <see cref="Read"/>: null when there are none that read).</summary>
    public WorldTiling? Tiling => _tiling.Value;

    /// <summary>What a weather eases into next: its <see cref="WorldWeather.EasesTo"/>, else the clear sky; null for the clear sky itself and a weather there isn't.</summary>
    public string? EasesInto(string weather) =>
        Weather.TryGetValue(weather, out var kind) ? kind.EasesTo ?? (weather == Continent?.Clear ? null : Continent?.Clear) : null;

    /// <summary>The world in <paramref name="data"/>; an entry in its folders that isn't of its folder's kind is the data's <see cref="DataFileException"/>.</summary>
    public static WorldTables Load(VirtualFileSystem data) => new(data, strict: true);

    /// <summary>The world in <paramref name="data"/> as the checks read it: an entry that doesn't read as its folder's kind passed over.</summary>
    public static WorldTables Read(VirtualFileSystem data) => new(data, strict: false);

    /// <summary>One region of <paramref name="data"/> as the checks read it, no other entry asked for; null when it isn't there or doesn't read.</summary>
    internal static WorldRegion? RegionOf(VirtualFileSystem data, string id) =>
        NameRule.Plain.PathOf(WorldNames.RegionsFolder, id) is { } path ? Entry<WorldRegion>(data, path) : null;

    static IReadOnlyDictionary<string, T> Entries<T>(VirtualFileSystem data, string folder, bool strict, Func<T, int> order) where T : class
    {
        var entries = new List<(string Name, T Value)>();
        foreach (var path in data.List(folder))
        {
            if (NameRule.Plain.NameOf(folder, path) is not { } name)
                continue;
            if (strict)
                entries.Add((name, data.Load<T>(path)));
            else if (Entry<T>(data, path) is { } value)
                entries.Add((name, value));
        }
        var ordered = new OrderedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var (name, value) in entries.OrderBy(e => order(e.Value)).ThenBy(e => e.Name, StringComparer.Ordinal))
            ordered.Add(name, value);
        return ordered;
    }

    /// <summary>The entry at <paramref name="path"/>, or null when it isn't there or doesn't read as a <typeparamref name="T"/>.</summary>
    static T? Entry<T>(VirtualFileSystem data, string path) where T : class
    {
        try
        {
            return data.Exists(path) && data.IsRecord(path) ? data.Load<T>(path) : null;
        }
        catch (DataFileException)
        {
            return null;
        }
    }
}
