using Statventure.Records;

namespace Statventure.Game.Data.Forge;

// The forge's tables as records (GM3 step 3; Q9, Q10, GM3-P26, GM3-P44, GM3-P45; Docs/Game/Arms.md, "The records" and
// "How it works", step 3): old-game/scripts/forge-engine.js's tables (FE), each entry a record at
// data/forge/<kind>/<the old id> in data.pak, written from the old tables by the game's tests' converter. A modder changes
// the tables; the formulas and their constants stay code (Q9: the rarities, prices, odds, slot levels, name prefixes, the
// armour runes' 25 % resistance …, ForgeRules', GM3 step 7). The checks are only what the ids and the rules need (Q10):
// the codes' lengths and uniqueness, names an id can hold, references that exist, the parts and scalings a type's pieces are
// made with, a masterwork's shapes in its type's places, fixed slots at most 4; no limits on the numbers but how many of an
// item a masterwork's offer costs (GM6-41). Every kind has
// its place in the old table's order (GM3-P45, as the races' Q43): the old rules read the tables in order (a forged id's
// runes in RUNE_IDS' order, the generators' options by index).

/// <summary>The forge's folders, the words its records choose among, and the code rule (Q10).</summary>
public static class ForgeNames
{
    /// <summary>The forge's records' folder: each kind in a folder of its own below it.</summary>
    public const string Folder = "data/forge";

    public const string MakersFolder = Folder + "/makers";
    public const string MaterialsFolder = Folder + "/materials";
    public const string ShapesFolder = Folder + "/shapes";
    public const string ArmorPartsFolder = Folder + "/armor-parts";
    public const string WeaponsFolder = Folder + "/weapons";
    public const string ArmorsFolder = Folder + "/armors";
    public const string StonesFolder = Folder + "/stones";
    public const string InksFolder = Folder + "/inks";
    public const string RunesFolder = Folder + "/runes";
    public const string MasterworksFolder = Folder + "/masterworks";
    public const string NaturalWeaponsFolder = Folder + "/natural-weapons";

    /// <summary>The seven rarities, lowest first (FE <c>RARITIES</c>; a constant, Q9).</summary>
    public static readonly IReadOnlyList<string> Rarities = ["common", "uncommon", "rare", "epic", "legendary", "masterwork", "exotic"];

    /// <summary>The twelve elements (FE <c>ALL_ELEMENTS</c>).</summary>
    public static readonly IReadOnlyList<string> Elements = ["basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood"];

    /// <summary>The eight attributes a weapon or a piece of armour scales with (FE <c>STAT_NAMES</c>' keys).</summary>
    public static readonly IReadOnlyList<string> Stats = ["strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck"];

    /// <summary>The roles a weapon part fills that weapon materials and makers name (FE <c>ALL_PARTS</c>).</summary>
    public static readonly IReadOnlyList<string> WeaponRoles = ["head", "handle", "body", "guard", "string"];

    /// <summary>The kinds of armour material (an armour part takes some of them).</summary>
    public static readonly IReadOnlyList<string> ArmorMaterialKinds = ["metal", "wood", "fabric", "leather"];

    /// <summary>The armour categories (a piece's type is of one; an armour maker makes some).</summary>
    public static readonly IReadOnlyList<string> ArmorCategories = ["heavy", "light", "clothing", "shield"];

    /// <summary>
    /// Whether <paramref name="code"/> is <paramref name="length"/> small letters a–z: the forged ids' grammar reads a maker's code as two
    /// letters and a material's, a stone's, an ink's and a rune's as three (FE 428–475, 964–988).
    /// </summary>
    public static bool IsCode(string code, int length) => code.Length == length && code.All(char.IsAsciiLetterLower);

    /// <summary>
    /// Q10's code rule for one record: its code <paramref name="length"/> small letters a–z, and, with the data, no two entries of
    /// its kind (<paramref name="codes"/>: each entry's name and code, read from the data, the record checked among them as the
    /// editor gives it) with that code. As <c>LookBody</c>'s rule: two in the data, this one among them, are a problem.
    /// </summary>
    internal static void CheckCode(string code, int length, string kind, IEnumerable<(string Name, string Code)>? codes, CheckContext check)
    {
        var at = RecordPath.Root.Field("code");
        if (!IsCode(code, length))
        {
            check.Report(at, $"\"{code}\" isn't {("aeiou".Contains(kind[0]) ? "an" : "a")} {kind}'s code: {length} small letters a–z (the forged ids read it so)");
            return;
        }
        if (codes is null)
            return;
        var same = codes.Where(e => e.Code == code).Select(e => e.Name).ToList();
        if (same.Count > 1)
            check.Report(at, $"{same.Count} {kind}s have the code \"{code}\" ({string.Join(", ", same)}): the forged ids name a {kind} by its code, so each needs its own");
    }
}

/// <summary>
/// A name the forged ids can hold (FE 456, 1447–1475): words of small letters a–z, joined by "-" unless only one word is
/// read. An id is a piece's whole recipe, so one that holds any other name could never be read back.
/// </summary>
public abstract class ForgeIdNameRule(bool oneWord) : NameRule
{
    public override string Names => oneWord ? "is one word of small letters a–z" : "is of small letters a–z, its words joined by \"-\"";

    bool Holds(string name)
    {
        var words = name.Split('-');
        return (!oneWord || words.Length == 1) && words.All(word => word.Length > 0 && word.All(char.IsAsciiLetterLower));
    }

    public override string? PathOf(string folder, string name) => Holds(name) ? Plain.PathOf(folder, name) : null;

    public override string? NameOf(string folder, string path) => Plain.NameOf(folder, path) is { } name && Holds(name) ? name : null;
}

/// <summary>The weapon types' names: one word ("warscythe"). An armour type's is any: the rules read the armours' own names in an id.</summary>
public sealed class ForgeWeaponNameRule() : ForgeIdNameRule(oneWord: true)
{
    /// <summary>The rule for the code's own paths (the tools make their own through <see cref="KindAttribute.Rule"/>).</summary>
    public static ForgeWeaponNameRule Instance { get; } = new();
}

/// <summary>The masterworks' names, their keys: words joined by "-" ("bloody-mary").</summary>
public sealed class ForgeMasterworkNameRule() : ForgeIdNameRule(oneWord: false)
{
    /// <summary>The rule for the code's own paths.</summary>
    public static ForgeMasterworkNameRule Instance { get; } = new();
}
