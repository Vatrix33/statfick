using Statventure.Records;

namespace Statventure.Game.Data.World;

// The world as records (GM4 step A5; GM4-11 and GM4-12, the user, 2026-12-22; Docs/Assets.md, "The world's records"): every
// region, the links between them, the land, the continent's numbers, the climates, the kinds of weather and the seasons are
// entries of world.pak, so an expansion or a mod adds a region or a weather by adding files; no code names a region. The records only
// hold what the old game's modules hold (old-game/scripts/world-region-data.js, world-engine.js, continent-engine.js,
// continent-shape.js, map.js, map-regions.js) and what the later steps of GM4 fill; the rules read them.
//
// How the layouts grow: whatever a later step decides is a record type of its own, held as null (default null) or as an
// empty list, never as a default of its own (a default is written into its holder's layout signature, GM3-P30), so that
// type goes to a version 2 and its holder stays as it is; what is chosen from a list is a string with [Choices], since
// marks aren't in the signature either.
//
// Units: "local" is a region's own map (1600 × 1000 for the game's regions), y south; "C" is the continent's: a region's
// origin + local × the continent's scale.

/// <summary>The world's folders and entries, and the words its records choose among.</summary>
public static class WorldNames
{
    /// <summary>The folder of everything of the world in <c>world.pak</c>.</summary>
    public const string Folder = "world";

    public const string RegionsFolder = Folder + "/regions";
    public const string LinksFolder = Folder + "/links";
    public const string LandFolder = Folder + "/land";
    public const string ClimatesFolder = Folder + "/climates";
    public const string WeatherFolder = Folder + "/weather";
    public const string SeasonsFolder = Folder + "/seasons";
    public const string CoversFolder = Folder + "/covers";
    public const string LooksFolder = Folder + "/looks";
    public const string ModelsFolder = Folder + "/models";
    public const string GuidesFolder = Folder + "/guides";

    /// <summary>The map's baked ground (<see cref="WorldTile"/>), in a pack of its own (<c>ground.pak</c>).</summary>
    public const string TilesFolder = Folder + "/tiles";

    /// <summary>Where the regions' things stand (<see cref="WorldPlaced"/>), in a pack of its own (<c>scatter.pak</c>).</summary>
    public const string PlacedFolder = Folder + "/placed";

    /// <summary>The one entry with the continent's numbers (<see cref="WorldContinent"/>).</summary>
    public const string Continent = Folder + "/continent";

    /// <summary>The one entry with the bake's numbers (<see cref="WorldTiling"/>).</summary>
    public const string Tiling = Folder + "/tiling";

    /// <summary>A settlement's kinds: a town, and a castle city (a caravan stop, more ground kept round it).</summary>
    public const string Town = "town", CastleCity = "castle-city";

    /// <summary>The covers of water (<see cref="WorldCover.Water"/>): what joins the sea, and every other.</summary>
    public const string Sea = "sea", Lake = "water";

    /// <summary>The landing stage among the features (<see cref="WorldFeature.Feature"/>): the water beside it stays water when land grows (<see cref="LandGrowth"/>).</summary>
    public const string Pier = "pier";

    /// <summary>The most destinations a region has: the map numbers its settlements, its sites and its roads out, and the keys 1 to 9 choose them.</summary>
    internal const int MostDestinations = 9;

    /// <summary>The entry path of the region <paramref name="id"/>.</summary>
    public static string RegionPath(string id) => NameRule.Plain.PathOf(RegionsFolder, id) ?? throw new ArgumentException($"\"{id}\" can't be a region's id", nameof(id));

    /// <summary>The entry path of where the things of the region <paramref name="id"/> stand.</summary>
    public static string PlacedPath(string id) => NameRule.Plain.PathOf(PlacedFolder, id) ?? throw new ArgumentException($"\"{id}\" can't be a region's id", nameof(id));

    /// <summary>The entry path of the tile at <paramref name="place"/>.</summary>
    public static string TilePath(TilePlace place) => TileNameRule.Instance.PathOf(TilesFolder, place.Name) ?? throw new ArgumentException($"no tile can lie at {place}", nameof(place));

    /// <summary>An id within a region or the world: small letters a–z, digits and '-', not empty.</summary>
    internal static bool IsId(string id) => id.Length > 0 && id.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c == '-');

    /// <summary>Reports an id that isn't one (<see cref="IsId"/>) at <c>id</c>; <paramref name="what"/> names its holder ("a zone").</summary>
    internal static void CheckId(string id, string what, CheckContext check)
    {
        if (!IsId(id))
            check.Report(RecordPath.Root.Field("id"), $"\"{id}\" isn't {what}'s id (small letters a–z, digits and '-')");
    }

    /// <summary>Reports an empty name at <c>name</c>.</summary>
    internal static void CheckName(string name, CheckContext check)
    {
        if (string.IsNullOrWhiteSpace(name))
            check.Report(RecordPath.Root.Field("name"), "the name is empty");
    }

    /// <summary>Whether a name has its article: "The Lostwater".</summary>
    public static bool HasArticle(string name) => name.StartsWith("The ", StringComparison.Ordinal);

    /// <summary>A name in the middle of a sentence: "the Lostwater" for "The Lostwater" (GM4-133, for every name GM4-134). At its beginning and alone it stays as it is.</summary>
    public static string Within(string name) => HasArticle(name) ? $"the {name[4..]}" : name;
}
