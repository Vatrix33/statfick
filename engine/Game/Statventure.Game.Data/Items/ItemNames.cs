using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.Items;

// The catalogue's items as records (GM3 step 8; Q9, Q10, GM3-P26, GM3-P28; Docs/Game/Arms.md, "The records" and "How it
// works", step 8): the old game's objects/artifacts.json and objects/key-items.json, each item a record at
// data/items/<kind>/<the old id> in data.pak, written from the old files by the game's tests' converter; since GM6 step A2
// (GM6-P6; Docs/Game/Towns.md, "How it works", step A2) also objects/consumables.json and alchemy-data.js's ingredients, and
// its recipes at data/alchemy/recipes. A modder changes the items; the rules stay code (the masterwork artifacts' base level
// 80 and cap 200, Q9). The checks are what the old loaders refused (G4; parseItemFile, old-game/scripts/app.js 3337–3537,
// and the consumables' and key items' combat.js 6347–6374): the ids' starts are the kinds' name rules, the rest each
// record's checks.

/// <summary>The items' folders, name rules, the words their records choose among and the masterwork artifacts' constants.</summary>
public static class ItemNames
{
    /// <summary>The items' records' folder: each kind in a folder of its own below it.</summary>
    public const string Folder = "data/items";

    public const string ArtifactsFolder = Folder + "/artifacts";
    public const string KeyItemsFolder = Folder + "/key-items";
    public const string ConsumablesFolder = Folder + "/consumables";
    public const string IngredientsFolder = Folder + "/ingredients";

    /// <summary>The recipes' folder: no items, so beside theirs.</summary>
    public const string RecipesFolder = "data/alchemy/recipes";

    /// <summary>An artifact's id starts so (the old loader's <c>id must start with artifact-</c>, app.js 3365).</summary>
    public const string ArtifactPrefix = "artifact-";

    /// <summary>A key item's id starts so (combat.js 6359).</summary>
    public const string KeyItemPrefix = "key-item-";

    /// <summary>A consumable's id starts so (combat.js 6355).</summary>
    public const string ConsumablePrefix = "consumable-";

    /// <summary>An ingredient's id starts so (all of the old game's do, and an unavailable one is told by it, app.js 3718).</summary>
    public const string IngredientPrefix = "ingredient-";

    /// <summary>The level a masterwork artifact's plain id stands for, its ramps' second point (<c>MASTERWORK_ARTIFACT_BASE_LEVEL</c>, app.js 278; a constant, Q9).</summary>
    public const int MasterworkArtifactBaseLevel = 80;

    /// <summary>The highest level a masterwork artifact is made at (<c>MASTERWORK_ARTIFACT_MAX_LEVEL</c>, app.js 279).</summary>
    public const int MasterworkArtifactMaxLevel = 200;

    /// <summary>The seven rarities, lowest first (the old loaders' list, FE's <c>RARITIES</c>).</summary>
    public static readonly IReadOnlyList<string> Rarities = ["common", "uncommon", "rare", "epic", "legendary", "masterwork", "exotic"];

    /// <summary>The weapon types an artifact's weapon effect may name (app.js 3486; the old <c>meele</c> read as melee).</summary>
    public static readonly IReadOnlyList<string> WeaponTypes = ["melee", "ranged", "bow", "magic-wand", "spell-staff"];

    /// <summary>The spell elements an artifact's spell effect may name (<c>SPELL_ELEMENTS</c>, app.js 249, in its order).</summary>
    public static readonly IReadOnlyList<string> SpellElements = ["basic", "fire", "water", "holy", "lightning", "blood", "dark", "ice", "earth", "wind", "nature", "death"];

    /// <summary>The eight attributes a stat effect names (<c>bonusDefinitions</c>, app.js 300).</summary>
    public static readonly IReadOnlyList<string> Attributes = ["strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck"];

    /// <summary>The entry path of the artifact <paramref name="id"/>.</summary>
    public static string ArtifactPath(string id) =>
        ArtifactNameRule.Instance.PathOf(ArtifactsFolder, id)
        ?? throw new ArgumentException($"\"{id}\" can't be an artifact's id (it starts {ArtifactPrefix})", nameof(id));

    /// <summary>The entry path of the key item <paramref name="id"/>.</summary>
    public static string KeyItemPath(string id) =>
        KeyItemNameRule.Instance.PathOf(KeyItemsFolder, id)
        ?? throw new ArgumentException($"\"{id}\" can't be a key item's id (it starts {KeyItemPrefix})", nameof(id));

    /// <summary>The entry path of the consumable <paramref name="id"/>.</summary>
    public static string ConsumablePath(string id) =>
        ConsumableNameRule.Instance.PathOf(ConsumablesFolder, id)
        ?? throw new ArgumentException($"\"{id}\" can't be a consumable's id (it starts {ConsumablePrefix})", nameof(id));

    /// <summary>The entry path of the ingredient <paramref name="id"/>.</summary>
    public static string IngredientPath(string id) =>
        IngredientNameRule.Instance.PathOf(IngredientsFolder, id)
        ?? throw new ArgumentException($"\"{id}\" can't be an ingredient's id (it starts {IngredientPrefix})", nameof(id));

    /// <summary>The entry path of the recipe <paramref name="id"/>.</summary>
    public static string RecipePath(string id) =>
        NameRule.Plain.PathOf(RecipesFolder, id) ?? throw new ArgumentException($"\"{id}\" can't be a recipe's id", nameof(id));
}

/// <summary>A name rule of one segment that starts with a prefix (the old ids' rule), else as <see cref="PlainNames"/>.</summary>
public abstract class PrefixedNameRule(string prefix) : NameRule
{
    public override string Names => $"starts with \"{prefix}\" and has no folder of its own";

    public override string? PathOf(string folder, string name) =>
        name.StartsWith(prefix, StringComparison.Ordinal) && name.Length > prefix.Length ? Plain.PathOf(folder, name) : null;

    public override string? NameOf(string folder, string path) =>
        Plain.NameOf(folder, path) is { } name && name.StartsWith(prefix, StringComparison.Ordinal) && name.Length > prefix.Length ? name : null;
}

/// <summary>The artifacts' names: <c>artifact-</c> and more, one segment (the old loader refused any other id).</summary>
public sealed class ArtifactNameRule() : PrefixedNameRule(ItemNames.ArtifactPrefix)
{
    /// <summary>The rule for the code's own paths (the tools make their own through <see cref="KindAttribute.Rule"/>).</summary>
    public static ArtifactNameRule Instance { get; } = new();
}

/// <summary>The key items' names: <c>key-item-</c> and more, one segment (the old loader refused any other id).</summary>
public sealed class KeyItemNameRule() : PrefixedNameRule(ItemNames.KeyItemPrefix)
{
    /// <summary>The rule for the code's own paths.</summary>
    public static KeyItemNameRule Instance { get; } = new();
}

/// <summary>The consumables' names: <c>consumable-</c> and more, one segment (the old loader refused any other id).</summary>
public sealed class ConsumableNameRule() : PrefixedNameRule(ItemNames.ConsumablePrefix)
{
    /// <summary>The rule for the code's own paths.</summary>
    public static ConsumableNameRule Instance { get; } = new();
}

/// <summary>The ingredients' names: <c>ingredient-</c> and more, one segment.</summary>
public sealed class IngredientNameRule() : PrefixedNameRule(ItemNames.IngredientPrefix)
{
    /// <summary>The rule for the code's own paths.</summary>
    public static IngredientNameRule Instance { get; } = new();
}
