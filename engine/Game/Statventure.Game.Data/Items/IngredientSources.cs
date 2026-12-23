namespace Statventure.Game.Data.Items;

/// <summary>A region's forage: its id, its name and each of its zones' ingredients, by id.</summary>
public sealed record ForageRegion(string Id, string Name, IReadOnlyList<(string Zone, IReadOnlyList<string> Ingredients)> Zones);

/// <summary>
/// Where the ingredients are found, for their details (GM6 step A2): <b>a stand-in</b> (GM6-P9), the old tables written down
/// (old-game/scripts/alchemy-data.js: <c>FORAGE</c>, <c>RIVER</c>, and of <c>DROPS</c> and <c>BOSS_DROPS</c> what the details say of
/// them), and which of them each region has, for its Apothecaries' shelves (step A6: <see cref="ByRegion"/>). GM10's zones and
/// GM9's enemies are to say it, a mod's ingredients too; this class goes then. An ingredient it doesn't know has no such line,
/// a region it doesn't know nothing of its own.
/// </summary>
public static class IngredientSources
{
    /// <summary>The regions with something to forage, each with its zones, in the old table's order.</summary>
    public static IReadOnlyList<ForageRegion> Regions { get; } =
    [
        Region("alder-vale", "The Alder Vale",
            ("Plains", "meadowmint grubroot"),
            ("Forest", "redcap-berry oakbark"),
            ("Deep Forest", "spirit-dew oakbark treant-heartwood nightshade")),
        Region("stoneveil-foothills", "Stoneveil Foothills",
            ("Plains", "meadowmint grubroot"),
            ("Hill-Plains", "meadowmint griffon-down"),
            ("Mountainfoot", "stonebloom-lichen")),
        Region("verdant-reach", "The Verdant Reach",
            ("Plains", "meadowmint"),
            ("Outer Forest", "redcap-berry"),
            ("Forest", "redcap-berry oakbark satyrs-laurel"),
            ("Deep Forest", "spirit-dew dryad-sap treant-heartwood")),
        Region("sunward-coast", "The Sunward Coast",
            ("Coastal Plains", "meadowmint"),
            ("Windswept Plains", "meadowmint"),
            ("Salt Marsh", "mire-bulb saltcrust"),
            ("Beach", "saltcrust merfolk-scale siren-pearl"),
            ("Dunes", "dune-thistle")),
        Region("stormwake-hills", "Stormwake Hills",
            ("Rainwashed Downs", "meadowmint stormcap"),
            ("Floodplain", "mire-bulb warpaint-clay"),
            ("Thunder Hills", "stormcap"),
            ("Stormcrest", "stormcap thunderglass")),
        Region("mirrormere-basin", "Mirrormere Basin",
            ("Lake Shore", "riverreed clearwater-moss"),
            ("Reed Marsh", "riverreed bogbean"),
            ("Windcut Bluffs", "harpy-feather stormfeather"),
            ("Dry Steppe", "dune-thistle"),
            ("Desert Fringe", "dune-thistle")),
        Region("gloamfen-marsh", "Gloamfen Marsh",
            ("Reedwater", "riverreed mire-bulb"),
            ("Rocky Rise", "stonebloom-lichen"),
            ("Open Mire", "mire-bulb"),
            ("Deep Mire", "bogbean glowcap"),
            ("Abyssal Rift", "imp-horn abyssal-thorn")),
        Region("saffron-expanse", "Saffron Expanse",
            ("Oasis Grove", "clearwater-moss sunfruit"),
            ("Salt Pans", "saltcrust"),
            ("Sunburnt Flats", "dune-thistle sunfruit"),
            ("Glass Dunes", "glass-sand thunderglass"),
            ("Shifting Dunes", "glass-sand")),
        Region("high-stoneveil", "The High Stoneveil",
            ("Lower Slopes", "griffon-down stonebloom-lichen"),
            ("Cliffside", "harpy-feather"),
            ("Frozen Heights", "frostpine-needle rime-lotus"),
            ("Dragonspine", "wyrm-scale starfall-dust"),
            ("High Pass", "stormfeather cloudbreak-edelweiss")),
        Region("bloodstone-coast", "Bloodstone Coast",
            ("Western Crags", "stonebloom-lichen"),
            ("Blood Coast", "merfolk-scale siren-pearl"),
            ("Giant Rock Spires", "giant-marrow"),
            ("Sanguine Wastes", "blood-glass")),
        Region("cinder-isle", "Cinder Isle",
            ("Black Sand Shore", "saltcrust ember-moss"),
            ("Ember Scrub", "ember-moss"),
            ("Ashen Slope", "ember-moss"),
            ("Lava Fields", "obsidian-flake"),
            ("Caldera", "phoenix-ash")),
        Region("crimson-divide", "Crimson Divide",
            ("Caravan Dunes", "dune-thistle"),
            ("Sunscorched Escarpment", "lamia-venom"),
            ("Bloodglass Flats", "blood-glass"),
            ("Crimson Dunes", "blood-glass"),
            ("Heart of the Red Waste", "phoenix-ash brimstone-heart sunheart-ember")),
        Region("deep-desert", "Deep Desert",
            ("Outer Wastes", "dune-thistle"),
            ("Howling Dunes", "glass-sand"),
            ("Buried Necropolis", "bone-dust tomb-myrrh"),
            ("Obsidian Flats", "obsidian-flake"),
            ("Pyramid Sanctum", "tomb-myrrh")),
        Region("duskpine-forest", "Duskpine Forest",
            ("Frostbound Bog", "bogbean rime-lotus"),
            ("Shadowroot Hollow", "glowcap vampire-ash gravecrown-moss moonshade-lily soulglass-shard"),
            ("Blackpine Woods", "nightshade frostpine-needle"),
            ("Frostpine Fringe", "frostpine-needle"),
            ("Deep Boreal", "moonshade-lily")),
        Region("verdigris-jungle", "Verdigris Jungle",
            ("Dense Jungle", "glowcap"),
            ("Jungle Verge", "jungle-orchid"),
            ("Outer Jungle", "jungle-orchid"),
            ("High Canopy", "jungle-orchid old-growth-amber"),
            ("Old Growth", "old-growth-amber heartseed")),
        Region("ancient-battlefield", "Ancient Battlefield",
            ("Mass Graves", "nightshade gravecrown-moss"),
            ("Bone Pits", "bone-dust"),
            ("Scavenger Verge", "bone-dust"),
            ("Silent Westfield", "gravecrown-moss soulglass-shard"),
            ("Bloodied Trenches", "gravecrown-moss")),
        Region("stoneveil-summit", "Stoneveil Summit",
            ("Windcut Ascent", "rime-lotus cloudbreak-edelweiss"),
            ("Dragon Eyries", "dragon-blood starfall-dust"),
            ("Cloudbreak Ridge", "cloudbreak-edelweiss"),
            ("Giant Steps", "cloudbreak-edelweiss"),
            ("Frozen Crown", "starfall-dust")),
    ];

    /// <summary>What every river, and the ground beside it, has besides its zone's.</summary>
    public static IReadOnlyList<string> Rivers { get; } = Ids("riverreed clearwater-moss");

    /// <summary>How many kinds of ordinary enemy drop an ingredient (none: not in it).</summary>
    static readonly Dictionary<string, int> EnemyKinds = new(StringComparer.Ordinal)
    {
        ["ingredient-meadowmint"] = 5, ["ingredient-redcap-berry"] = 3, ["ingredient-riverreed"] = 1,
        ["ingredient-clearwater-moss"] = 2, ["ingredient-spirit-dew"] = 3, ["ingredient-wolf-fang"] = 5,
        ["ingredient-bear-fat"] = 4, ["ingredient-griffon-down"] = 4, ["ingredient-harpy-feather"] = 3,
        ["ingredient-stonebloom-lichen"] = 2, ["ingredient-mire-bulb"] = 1, ["ingredient-saltcrust"] = 1,
        ["ingredient-dune-thistle"] = 2, ["ingredient-grubroot"] = 8, ["ingredient-oakbark"] = 2,
        ["ingredient-dryad-sap"] = 4, ["ingredient-troll-blood"] = 7, ["ingredient-treant-heartwood"] = 3,
        ["ingredient-elemental-essence"] = 13, ["ingredient-stormcap"] = 3, ["ingredient-merfolk-scale"] = 5,
        ["ingredient-warpaint-clay"] = 3, ["ingredient-satyrs-laurel"] = 3, ["ingredient-bogbean"] = 2,
        ["ingredient-glowcap"] = 2, ["ingredient-jungle-orchid"] = 1, ["ingredient-nightshade"] = 2,
        ["ingredient-sunfruit"] = 1, ["ingredient-glass-sand"] = 2, ["ingredient-frostpine-needle"] = 3,
        ["ingredient-ember-moss"] = 4, ["ingredient-bone-dust"] = 4, ["ingredient-imp-horn"] = 4,
        ["ingredient-wyrm-scale"] = 5, ["ingredient-giant-marrow"] = 4, ["ingredient-lamia-venom"] = 4,
        ["ingredient-obsidian-flake"] = 3, ["ingredient-siren-pearl"] = 2, ["ingredient-rime-lotus"] = 2,
        ["ingredient-thunderglass"] = 4, ["ingredient-tomb-myrrh"] = 4, ["ingredient-old-growth-amber"] = 3,
        ["ingredient-vampire-ash"] = 6, ["ingredient-abyssal-thorn"] = 4, ["ingredient-blood-glass"] = 3,
        ["ingredient-stormfeather"] = 4, ["ingredient-dragon-blood"] = 12, ["ingredient-phoenix-ash"] = 1,
        ["ingredient-cloudbreak-edelweiss"] = 3, ["ingredient-brimstone-heart"] = 3, ["ingredient-gravecrown-moss"] = 3,
        ["ingredient-moonshade-lily"] = 3, ["ingredient-starfall-dust"] = 3, ["ingredient-soulglass-shard"] = 1,
        ["ingredient-sunheart-ember"] = 1,
    };

    /// <summary>What a boss can drop.</summary>
    static readonly HashSet<string> Bosses = new(Ids(
        "dryad-sap troll-blood merfolk-scale warpaint-clay imp-horn wyrm-scale giant-marrow obsidian-flake " +
        "siren-pearl thunderglass old-growth-amber stormfeather dragon-blood phoenix-ash brimstone-heart gravecrown-moss " +
        "moonshade-lily starfall-dust heartseed soulglass-shard sunheart-ember"), StringComparer.Ordinal);

    /// <summary>What a region's ordinary enemies drop that nobody can forage there, in the order of its enemies (a boss's don't count).</summary>
    static readonly Dictionary<string, string> Dropped = new(StringComparer.Ordinal)
    {
        ["alder-vale"] = "bear-fat griffon-down wolf-fang imp-horn riverreed clearwater-moss",
        ["stoneveil-foothills"] = "wolf-fang troll-blood mire-bulb stormfeather elemental-essence clearwater-moss harpy-feather bear-fat wyrm-scale giant-marrow",
        ["verdant-reach"] = "bear-fat griffon-down wolf-fang grubroot mire-bulb elemental-essence warpaint-clay",
        ["sunward-coast"] = "wolf-fang troll-blood stormfeather clearwater-moss elemental-essence harpy-feather bear-fat wyrm-scale",
        ["stormwake-hills"] = "wolf-fang troll-blood stormfeather clearwater-moss elemental-essence harpy-feather siren-pearl",
        ["mirrormere-basin"] = "saltcrust elemental-essence merfolk-scale siren-pearl stormcap glass-sand giant-marrow wyrm-scale troll-blood thunderglass",
        ["gloamfen-marsh"] = "troll-blood lamia-venom giant-marrow",
        ["saffron-expanse"] = "wyrm-scale obsidian-flake phoenix-ash giant-marrow tomb-myrrh lamia-venom",
        ["high-stoneveil"] = "dragon-blood troll-blood lamia-venom giant-marrow thunderglass",
        ["bloodstone-coast"] = "vampire-ash gravecrown-moss",
        ["cinder-isle"] = "elemental-essence wyrm-scale harpy-feather merfolk-scale siren-pearl",
        ["crimson-divide"] = "vampire-ash tomb-myrrh glass-sand giant-marrow",
        ["deep-desert"] = "lamia-venom giant-marrow",
        ["duskpine-forest"] = "bone-dust blood-glass",
        ["verdigris-jungle"] = "wyrm-scale dragon-blood treant-heartwood lamia-venom",
        ["ancient-battlefield"] = "vampire-ash blood-glass moonshade-lily",
        ["stoneveil-summit"] = "sunheart-ember",
    };

    /// <summary>
    /// The ingredients each region has, by its id (the old <c>regionIngredients</c>, alchemy-engine.js 116–121): what is foraged there,
    /// then what its enemies drop, whether a battle was fought already or not (GM6-P9, fault A 15). The order is the old one,
    /// because a shelf's draws pick by it.
    /// </summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> ByRegion { get; } = Regions.ToDictionary(region => region.Id,
        region => (IReadOnlyList<string>)[.. region.Zones.SelectMany(zone => zone.Ingredients).Concat(Ids(Dropped[region.Id])).Distinct()], StringComparer.Ordinal);

    /// <summary>
    /// Where <paramref name="ingredient"/> (its id) is found, as the old details said it (app.js 4465–4468, apothecary.js's
    /// <c>ingredientSources</c>): "Foraged in every river; The Alder Vale: Forest. Dropped by 2 kinds of enemy. Bosses drop it too.",
    /// or "Not foraged anywhere." and so on; none for an ingredient the tables don't know.
    /// </summary>
    public static string? Text(string ingredient)
    {
        var places = Regions.SelectMany(region => region.Zones.Where(zone => zone.Ingredients.Contains(ingredient, StringComparer.Ordinal)).Select(zone => $"{region.Name}: {zone.Zone}")).ToList();
        if (Rivers.Contains(ingredient, StringComparer.Ordinal))
            places.Insert(0, "every river");
        var kinds = EnemyKinds.GetValueOrDefault(ingredient);
        var boss = Bosses.Contains(ingredient);
        if (places.Count == 0 && kinds == 0 && !boss)
            return null;
        return (places.Count > 0 ? $"Foraged in {string.Join("; ", places)}." : "Not foraged anywhere.")
            + (kinds > 0 ? $" Dropped by {kinds} kind{(kinds == 1 ? "" : "s")} of enemy." : "") + (boss ? " Bosses drop it too." : "");
    }

    static ForageRegion Region(string id, string name, params (string Zone, string Ingredients)[] zones) =>
        new(id, name, [.. zones.Select(zone => (zone.Zone, Ids(zone.Ingredients)))]);

    /// <summary>The ids of ingredients written without their common start.</summary>
    static IReadOnlyList<string> Ids(string names) => [.. names.Split(' ').Select(name => ItemNames.IngredientPrefix + name)];
}
