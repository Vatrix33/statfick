namespace Statventure.Game.Figures;

/// <summary>
/// The forged items' part models by their names in the families (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18):
/// the Blender families <c>Tools/Models/weapon-parts</c> and <c>Tools/Models/caster-parts</c> (the manager's approved step 9
/// builders) build each model under its name, and <c>Tools/Scripts/make-parts.sh</c> packs it at <c>models/&lt;name&gt;</c>
/// in the family's pack (<c>models-weapons.pak</c>, <c>models-casters.pak</c>: the user's Q138). The families' tables
/// (<c>weapon-parts/table.py</c>, <c>caster-parts/build.py</c>) and these names are one rule, which the game's tests hold
/// to the packs: every part the forge can make has its model there.
/// <list type="bullet">
/// <item><c>weapon-parts/&lt;type&gt;/&lt;shape&gt;/&lt;maker&gt;/&lt;rarity&gt;</c>: a weapon part of a shape by its
/// maker on a weapon type (the shape's design is the type's: a long blade on a longsword or a greatsword), at the item's
/// rarity step (O3: legendary for masterwork and exotic); the club's body by its material's kind besides (Q56:
/// <c>…/&lt;rarity&gt;-metal</c> or <c>-wood</c>).</item>
/// <item><c>weapon-parts/&lt;type&gt;/bolt</c>: a crossbow's plain bolt (Q60), at its heft's <c>join.bolt</c>;
/// <c>weapon-parts/arrow/&lt;maker&gt;</c>: a drawn bow's arrow by its limbs' maker (Q59; Roundtable's for a maker with
/// none).</item>
/// <item><c>caster-parts/&lt;type&gt;/setting/&lt;maker&gt;/&lt;cut&gt;/&lt;grade&gt;/&lt;rarity&gt;</c>: a staff's jewel's or
/// a wand's gem's setting by its maker for its stone's cut (Q52) at the stone's grade (lesser, regular, greater: its tier,
/// its size) and the item's rarity; <c>caster-parts/&lt;type&gt;/stone/&lt;stone&gt;/&lt;grade&gt;</c>: the stone, at the
/// setting's <c>join.stone</c>; <c>caster-parts/&lt;type&gt;/handle/&lt;maker&gt;/&lt;rarity&gt;</c>;
/// <c>caster-parts/&lt;type&gt;/inscription/&lt;maker&gt;/&lt;surface&gt;/&lt;rarity&gt;</c>: the script in its maker's hand
/// on the handle's surface (<c>dwarven</c>, the Dwarven handle's eight sides, or <c>round</c>).</item>
/// </list>
/// </summary>
public static class PartModelPaths
{
    /// <summary>The folder of the game's data every family's model is in (<c>models/</c>; the packs' entries).</summary>
    public const string Folder = "models/";

    /// <summary>The weapon parts' family.</summary>
    public const string Weapons = "weapon-parts";

    /// <summary>The casters' parts' family.</summary>
    public const string Casters = "caster-parts";

    /// <summary>The armour's garments' family (GM3 step 18, batch 2: step 13's heavy and light armour and clothing on the six fit bodies).</summary>
    public const string Garments = "garments";

    /// <summary>The shields' family (GM3 step 18, batch 2: step 13's shields).</summary>
    public const string Shields = "shields";

    /// <summary>The rarity ladder's steps the models are made at (O3; step 9's tiers 0–4).</summary>
    public static readonly IReadOnlyList<string> Rarities = ["common", "uncommon", "rare", "epic", "legendary"];

    /// <summary>A jewel's or gem's grades by its tier (1 Lesser, 2 Regular, 3 Greater): its stone's size.</summary>
    public static readonly IReadOnlyList<string> Grades = ["lesser", "regular", "greater"];

    /// <summary>The weapon types whose main part's model is its material's kind's (Q56: Outlaw's club, a nailed wooden club or a scrap-iron one).</summary>
    public static readonly IReadOnlySet<string> ByKind = new HashSet<string>(StringComparer.Ordinal) { "club" };

    /// <summary>The crossbows (step 9's <c>CROSSBOWS</c>): ranged weapons that hold a bolt at their heft's <c>join.bolt</c>, with no string drawn by hand.</summary>
    public static readonly IReadOnlySet<string> Crossbows = new HashSet<string>(StringComparer.Ordinal) { "crossbow" };

    /// <summary>
    /// The arrows' makers and each one's shaft wood (step 9's <c>arrows.py</c>, <c>WOOD</c>; Q59): a bow by any other
    /// maker draws Roundtable's arrow.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> ArrowWood = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["roundtable"] = "oakwood", ["elven"] = "elven-birch", ["hellmade"] = "quenchwood", ["hearthforge"] = "oakwood", ["boreal-bolt"] = "boreal-pine",
        ["outlaw"] = "driftwood",
    };

    /// <summary>The maker whose arrow a bow whose limbs <paramref name="limbsMaker"/> made draws (Q59).</summary>
    public static string ArrowMaker(string limbsMaker) => ArrowWood.ContainsKey(limbsMaker) ? limbsMaker : "roundtable";

    /// <summary>The model step of an item's <paramref name="rarity"/> (<see cref="ItemPalettes.RarityStep"/>).</summary>
    public static string Rarity(string rarity) => Rarities[ItemPalettes.RarityStep(rarity)];

    /// <summary>A jewel's or gem's grade by its <paramref name="tier"/> (1–3).</summary>
    public static string Grade(int tier) => tier is >= 1 and <= 3 ? Grades[tier - 1]
        : throw new ArgumentOutOfRangeException(nameof(tier), tier, "a jewel's or gem's tier is 1 (Lesser), 2 (Regular) or 3 (Greater)");

    /// <summary>
    /// A weapon part's model: of <paramref name="shape"/> by <paramref name="maker"/> on the weapon type <paramref name="type"/>
    /// at <paramref name="rarity"/>; <paramref name="kind"/>, the material's kind, names the club's body's (<see cref="ByKind"/>,
    /// the main part only: metal, else wood).
    /// </summary>
    public static string Part(string type, string shape, string maker, string rarity, string? kind = null) =>
        $"{Weapons}/{type}/{shape}/{maker}/{Rarity(rarity)}" + (kind is null ? "" : "-" + (kind == "metal" ? "metal" : "wood"));

    /// <summary>
    /// A garment (a <c>forge.garment</c> record, its pieces' models): the armour type <paramref name="type"/> by
    /// <paramref name="maker"/> at <paramref name="rarity"/>'s step on the fit body <paramref name="body"/>
    /// (<c>human-&lt;sex&gt;-&lt;build&gt;</c>, a mannequin's name); its pieces are at
    /// <c>garments/&lt;maker&gt;/&lt;body&gt;/pieces/&lt;piece&gt;/&lt;first use&gt;</c> (a light armour's in
    /// <c>pieces-light</c>, clothing's in <c>pieces-clothing</c>), the maker and the garment those that wear the shape first
    /// (the user's Q276). Clothing's garments are two by its trim's kind <paramref name="trimKind"/> (metal: braid on it,
    /// Q208; else fabric; null for armour, which has no trim), <c>…/&lt;rarity&gt;-metal</c> or <c>-fabric</c>, and two by its
    /// hood, down or <paramref name="hoodUp"/> (Q201): <c>…-hood-up</c>.
    /// </summary>
    public static string Garment(string type, string maker, string rarity, string body, string? trimKind = null, bool hoodUp = false) =>
        $"{Garments}/{maker}/{body}/{type}/{Rarity(rarity)}" + (trimKind is null ? "" : (trimKind == "metal" ? "-metal" : "-fabric") + (hoodUp ? "-hood-up" : ""));

    /// <summary>
    /// A shield of the type <paramref name="type"/> by <paramref name="maker"/> at <paramref name="rarity"/>'s step, its
    /// face of the kind <paramref name="faceKind"/> (its face's material's: metal, else wood; a wooden face is planked).
    /// </summary>
    public static string Shield(string type, string maker, string rarity, string faceKind) =>
        $"{Shields}/{type}/{maker}/{Rarity(rarity)}-" + (faceKind == "metal" ? "metal" : "wood");

    /// <summary>A crossbow's plain bolt (Q60).</summary>
    public static string Bolt(string type) => $"{Weapons}/{type}/bolt";

    /// <summary>A bow's arrow by its limbs' maker (Q59).</summary>
    public static string Arrow(string limbsMaker) => $"{Weapons}/arrow/{ArrowMaker(limbsMaker)}";

    /// <summary>A jewel's or gem's setting by <paramref name="maker"/> for a stone of <paramref name="cut"/> at its tier and the item's rarity.</summary>
    public static string Setting(string type, string maker, string cut, int tier, string rarity) => $"{Casters}/{type}/setting/{maker}/{cut}/{Grade(tier)}/{Rarity(rarity)}";

    /// <summary>A jewel's or gem's stone at its tier.</summary>
    public static string Stone(string type, string stone, int tier) => $"{Casters}/{type}/stone/{stone}/{Grade(tier)}";

    /// <summary>A staff's or wand's handle by its maker at the item's rarity.</summary>
    public static string Handle(string type, string maker, string rarity) => $"{Casters}/{type}/handle/{maker}/{Rarity(rarity)}";

    /// <summary>The surface an inscription lies on, by the handle's maker (step 9's <c>SURFACE</c>): the Dwarven's eight sides, every other's round.</summary>
    public static string Surface(string handleMaker) => handleMaker == "dwarven" ? "dwarven" : "round";

    /// <summary>An inscription in <paramref name="maker"/>'s hand on a handle by <paramref name="handleMaker"/>, at the item's rarity.</summary>
    public static string Inscription(string type, string maker, string handleMaker, string rarity) =>
        $"{Casters}/{type}/inscription/{maker}/{Surface(handleMaker)}/{Rarity(rarity)}";
}
