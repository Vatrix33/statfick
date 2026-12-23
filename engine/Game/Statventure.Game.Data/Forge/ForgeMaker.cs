using Statventure.Records;

namespace Statventure.Game.Data.Forge;

/// <summary>
/// A maker of forged parts (record <c>forge.maker</c>, the kind at <c>data/forge/makers</c>; GM3-P26): FE's <c>MAKERS</c>
/// (19–52: its code, names, motto, flavour, the weapon parts it makes and their bonus), <c>MATCHING_BONUS</c> (69–72),
/// <c>ARMOR_MAKERS</c> (823–837) as its armour side and <c>CASTER_MAKERS</c> (53–63) as its staffs' and wands' side, by
/// the old id. Version 2 (GM3-P68, GM3 step 11) adds its tones, the colours its parts' trim, stones, wraps and marks take
/// (not set: they keep their models' own).
/// </summary>
[Kind("Forge maker", ForgeNames.MakersFolder)]
[Help("A maker of forged weapon, armour, staff and wand parts: its code in the forged ids, its names and words, what it makes and what its parts add.")]
[Record("forge.maker", 2)]
public sealed record ForgeMaker
{
    [Field(1)] [Help("code: the maker's two letters in the forged ids (each maker's its own).")] public string Code { get; init; } = "";
    [Field(2)] [Help("name: the maker's name (\"Elven\").")] public string Name { get; init; } = "";
    [Field(3)] [Help("byName: how a description names it after \"by\" (\"the Institute of Magic\"; not set: its name).")] public string? ByName { get; init; }
    [Field(4)] [Help("motto: the maker's motto.")] public string Motto { get; init; } = "";
    [Field(5)] [Help("flavor: the sentence a weapon's description ends with when the maker made its main part.")] public string Flavor { get; init; } = "";

    [Field(6)] [Help("parts: the weapon part roles the maker makes (none: no weapon parts).")] [Choices("head", "handle", "body", "guard", "string")]
    public IReadOnlyList<string> Roles { get; init; } = [];

    [Field(7)] [Help("effect: what the maker adds through a weapon's secondary parts (not set: nothing).")] public ForgeBonus? Bonus { get; init; }
    [Field(8)] [Help("The matching bonus (MATCHING_BONUS): what a weapon whose parts are all the maker's adds (not set: nothing).")] public ForgeBonus? Matching { get; init; }
    [Field(9)] [Help("lootOnly: found only as loot: no shop sells what it makes and no anvil fits its parts (Outlaw).")] public bool LootOnly { get; init; }

    [Field(10)] [Help("Where the maker comes in the makers' list (MAKERS' and ARMOR_MAKERS' order): lower first, the same number by id. The forge reads the makers in this order when it picks one. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }

    [Field(11)] [Help("The maker's armour (ARMOR_MAKERS): the categories it makes, their bonus and flavour (not set: no armour).")] public ForgeMakerArmor? Armor { get; init; }
    [Field(12)] [Help("The maker's staffs and wands (CASTER_MAKERS): the parts it makes and their spell effects (not set: none).")] public ForgeMakerCaster? Caster { get; init; }

    /// <summary>
    /// The colours of what its parts have of the maker rather than of their material (GM3-P68; step 9's roles,
    /// <see cref="ForgeToneRoles.Maker"/>: its trim, stones, wraps, marks …), by role; null (absent) when none are given yet.
    /// </summary>
    [Field(13)] [Help("The colours its parts' trim, stones (their glow's colour), grip wraps, second colour, petals, dark ground, runes' marks, trophies and finery take, by role, and its armour's and shields' design colours by name (a tabard, a cape …; not set: they keep their models' own colours).")]
    public IReadOnlyDictionary<string, ForgeTone>? Tones { get; init; }

    /// <summary>Version 1 (GM3 step 3): no tones.</summary>
    [Record("forge.maker", 1)]
    public sealed record V1
    {
        [Field(1)] public string Code { get; init; } = "";
        [Field(2)] public string Name { get; init; } = "";
        [Field(3)] public string? ByName { get; init; }
        [Field(4)] public string Motto { get; init; } = "";
        [Field(5)] public string Flavor { get; init; } = "";
        [Field(6)] public IReadOnlyList<string> Roles { get; init; } = [];
        [Field(7)] public ForgeBonus? Bonus { get; init; }
        [Field(8)] public ForgeBonus? Matching { get; init; }
        [Field(9)] public bool LootOnly { get; init; }
        [Field(10)] public int Order { get; init; }
        [Field(11)] public ForgeMakerArmor? Armor { get; init; }
        [Field(12)] public ForgeMakerCaster? Caster { get; init; }

        /// <summary>Every field kept; no tones.</summary>
        public ForgeMaker Upgrade() => new()
        {
            Code = Code, Name = Name, ByName = ByName, Motto = Motto, Flavor = Flavor, Roles = Roles, Bonus = Bonus, Matching = Matching,
            LootOnly = LootOnly, Order = Order, Armor = Armor, Caster = Caster,
        };
    }

    /// <summary>Each tone's name one of the maker's roles (<see cref="ForgeToneRoles.Maker"/>) or design colours (<see cref="ForgeToneRoles.Design"/>).</summary>
    [Check]
    static void TonesAreTheMakersRoles(ForgeMaker maker, CheckContext check)
    {
        foreach (var role in (maker.Tones ?? new Dictionary<string, ForgeTone>()).Keys)
            if (!ForgeToneRoles.IsMakers(role))
                check.Report(RecordPath.Root.Field(nameof(Tones)).Key(role),
                    $"\"{role}\" isn't a maker's tone ({string.Join(", ", ForgeToneRoles.Maker)}; or a design colour: {string.Join(", ", ForgeToneRoles.Design)})");
    }

    /// <summary>Q10: the code two small letters, no two makers' the same (the forged ids name a maker by it).</summary>
    [Check]
    static void CodeIsItsOwn(ForgeMaker maker, CheckContext check) =>
        ForgeNames.CheckCode(maker.Code, 2, "maker", check.Data is { } data ? ForgeTables.Read(data).Makers.Select(e => (e.Key, e.Value.Code)) : null, check);
}

/// <summary>A maker's armour (record <c>forge.maker.armor</c>; an entry of FE's <c>ARMOR_MAKERS</c>).</summary>
[Record("forge.maker.armor", 1)]
[Help("What armour a maker makes: its categories, what its parts add and the sentence its armour's description ends with.")]
public sealed record ForgeMakerArmor
{
    [Field(1)] [Help("categories: the armour categories the maker makes.")] [Choices("heavy", "light", "clothing", "shield")]
    public IReadOnlyList<string> Categories { get; init; } = [];
    [Field(2)] [Help("effect: what the maker adds through a piece's secondary parts.")] public ForgeBonus Bonus { get; init; } = new();
    [Field(3)] [Help("flavor: the sentence a piece's description ends with when the maker made its main part.")] public string Flavor { get; init; } = "";
    [Field(4)] [Help("restricted: made only for those allowed it (Vampiric: vampires and their castle town).")] public bool Restricted { get; init; }
}

/// <summary>A maker's staffs and wands (record <c>forge.maker.caster</c>; an entry of FE's <c>CASTER_MAKERS</c>).</summary>
[Record("forge.maker.caster", 1)]
[Help("What staff and wand parts a maker makes and the spell effects they carry.")]
public sealed record ForgeMakerCaster
{
    [Field(1)] [Help("parts: the staff and wand parts the maker makes.")] [Choices("jewel", "gem", "handle", "inscription")]
    public IReadOnlyList<string> Parts { get; init; } = [];
    [Field(2)] [Help("effects: the spell effects of its handle and inscription (or of its jewel or gem, with fromMainPart).")] public IReadOnlyList<ForgeCasterEffect> Effects { get; init; } = [];
    [Field(3)] [Help("fromMainPart: its effects come from the jewel or gem it made, not from a handle or inscription (Abyss).")] public bool FromMainPart { get; init; }
    [Field(4)] [Help("restricted: made only for those allowed it (Vampiric).")] public bool Restricted { get; init; }
    [Field(5)] [Help("Where the maker comes among the staffs' and wands' makers (CASTER_MAKERS' order, not the makers' list's): lower first, the same number by id. The forge reads them in this order when it picks one.")]
    public int Order { get; init; }
}
