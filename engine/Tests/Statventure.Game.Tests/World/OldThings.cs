using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// What became of the old map's things (GM4 step D4; Docs/Game/World.md, "D4"): the models that stand for them, what isn't strewn any more and why, the few that had
/// to move, and what this map adds in the old regions.
/// </summary>
static class OldThings
{
    static readonly Dictionary<string, string> Renamed = new() { ["stones"] = "standing-stones", ["crater"] = "crater-small", ["hedge"] = "stone-wall" };

    /// <summary>The regions whose lone towers stand empty (GM4-97, "Depends on region").</summary>
    static readonly string[] EmptyTowers = ["ancient-battlefield", "cinder-isle", "crimson-divide", "verdigris-jungle"];

    /// <summary>The model of an old thing in a region: houses and tents are the region's own.</summary>
    public static string NameOf(string old, string region) => old switch
    {
        "house" or "tent" => $"{old}-{region}",
        "tower" => EmptyTowers.Contains(region) ? "watchtower-empty" : "watchtower",
        "statue" => region == "verdigris-jungle" ? "statue-bowl" : "statue-seated",
        _ => Renamed.GetValueOrDefault(old, old),
    };

    /// <summary>What is strewn no more: smoke and marsh lights move, and are the weather's and the lights' step's (D5); the Mirrormere's piers are set down one by one on its shore.</summary>
    public static bool IsLeftOut(string old, string region) => old is "smoke" or "wisp" || old == "pier" && region == "mirrormere-basin";

    /// <summary>
    /// The single things that stand elsewhere than on the old map: it had them in what is water on this one (the towers, the camp, the mill, a ruin), or its
    /// piers and boats on what is land.
    /// </summary>
    static readonly Dictionary<(string, string, WorldPoint), WorldPoint> Moved = new()
    {
        [("alder-vale", "tower", new(1480, 300))] = new(1463, 300), [("alder-vale", "camp", new(1290, 470))] = new(1290, 477),
        [("cinder-isle", "pier", new(128, 508))] = new(58, 508), [("cinder-isle", "boat", new(90, 522))] = new(20, 522), [("cinder-isle", "boat", new(80, 494))] = new(10, 494),
        [("stormwake-hills", "windmill", new(1000, 700))] = new(1013, 701), [("crimson-divide", "ruin", new(300, 160))] = new(286, 235),
        [("duskpine-forest", "tower", new(360, 640))] = new(364.5, 640), [("mirrormere-basin", "pier", new(1236, 448))] = new(1219, 448),
    };

    public static WorldPoint PlaceOf(string region, string old, WorldPoint at) => Moved.GetValueOrDefault((region, old, at), at);

    /// <summary>The single things that are new in an old region: the Mirrormere's piers and the causeway to its isle, the Abyssal Rift and the lake of fire (GM4-69).</summary>
    public static IReadOnlyDictionary<string, string[]> Added { get; } = new Dictionary<string, string[]>
    {
        ["mirrormere-basin"] = [.. Enumerable.Repeat("pier", 7), "causeway"], ["gloamfen-marsh"] = ["abyssal-rift"], ["cinder-isle"] = ["lake-of-fire"],
    };

    /// <summary>
    /// The covers whose woods are closed, crown by crown (GM4-35), where the old map painted its canopy or its trees stood so thick that they hid the ground; and the rules that follow the
    /// region's old ones: for the crowns, the deepest part's larger and darker ones a kind of their own, and for the Battlefield's weapons round its banners and carts.
    /// </summary>
    public static IReadOnlyDictionary<string, (string[] Closed, string[] Rules)> Woods { get; } = new Dictionary<string, (string[], string[])>
    {
        ["alder-vale"] = (["forest", "old-forest"], ["crown-broad", "crown-pine-deep"]),
        ["verdant-reach"] = (["forest", "old-forest"], ["crown-broad", "crown-broad-deep"]),
        ["duskpine-forest"] = (["forest", "old-forest", "frosted-forest"], ["crown-dusk", "crown-dusk-deep"]),
        ["verdigris-jungle"] = (["jungle", "old-jungle", "high-jungle"], ["crown-jungle", "crown-jungle-deep"]),
        ["stoneveil-foothills"] = (["pine-forest", "forest"], ["crown-pine", "crown-broad"]),
        ["high-stoneveil"] = (["pine-forest"], ["crown-pine"]),
        ["stormwake-hills"] = (["forest"], ["crown-pine"]),
        ["ancient-battlefield"] = ([], ["weapon"]),
    };

    /// <summary>Whether single trees fill what a closed wood's crowns leave free, in place of the old map's trees there.</summary>
    public static bool IsInClosedWood(string region, string thing, string cover) => thing.StartsWith("tree-", StringComparison.Ordinal) && Woods.GetValueOrDefault(region, ([], [])).Closed.Contains(cover);

    /// <summary>What isn't strewn over its old ground evenly any more, so that its density there is another: the Battlefield's weapons, which lie where the fighting was, and the Sunward Coast's boats at the water's edge.</summary>
    public static bool IsLaidOtherwise(string region, string thing) => (region, thing) is ("ancient-battlefield", "weapon") or ("sunward-coast", "boat");
}
