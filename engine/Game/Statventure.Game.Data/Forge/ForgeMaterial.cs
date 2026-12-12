using Statventure.Records;

namespace Statventure.Game.Data.Forge;

/// <summary>
/// A material (record <c>forge.material</c>, the kind at <c>data/forge/materials</c>; GM3-P26): one record for an id of
/// FE's three material tables, with a side for each it is in: <c>MATERIAL_ROWS</c> (76–118) the weapon side,
/// <c>ARMOR_MATERIAL_LIST</c> (841–890) the armour side, <c>CASTER_HANDLE_ROWS</c> (124–138) the staff and wand handle
/// side. The code, name, rarity and whether it is natural are the material's, the same in each table it is in. Version 2
/// (GM3-P68, GM3 step 11) adds its tones, the colours of a part made of it (not set: the part keeps its model's own).
/// </summary>
[Kind("Forge material", ForgeNames.MaterialsFolder)]
[Help("A material forged parts are made of: its code in the forged ids, name and rarity, and what it is as a weapon part, an armour part and a staff or wand handle.")]
[Record("forge.material", 2)]
public sealed record ForgeMaterial
{
    [Field(1)] [Help("code: the material's three letters in the forged ids (each material's its own).")] public string Code { get; init; } = "";
    [Field(2)] [Help("name: the material's name.")] public string Name { get; init; } = "";
    [Field(3)] [Help("rarity: an item's rarity is its main part's material's.")]
    [Choices("common", "uncommon", "rare", "epic", "legendary", "masterwork", "exotic")]
    public string Rarity { get; init; } = "common";
    [Field(4)] [Help("natural: found and forged at random (Mythilium and Exium aren't: only masterworks carry them).")] public bool Natural { get; init; } = true;

    [Field(5)] [Help("As a weapon part (MATERIAL_ROWS; not set: no weapon parts).")] public ForgeMaterialWeapon? Weapon { get; init; }
    [Field(6)] [Help("As an armour part (ARMOR_MATERIAL_LIST; not set: no armour parts).")] public ForgeMaterialArmor? Armor { get; init; }
    [Field(7)] [Help("As a staff's or wand's handle (CASTER_HANDLE_ROWS; not set: no handles).")] public ForgeMaterialHandle? Handle { get; init; }

    /// <summary>The colours of a part made of it (GM3-P68; O3: a part's material gives its colours, never its shape), or none yet.</summary>
    [Field(8)] [Help("How a part made of it is coloured: its kind and tones (not set: the part keeps its model's own colours).")]
    public ForgeMaterialTones? Tones { get; init; }

    /// <summary>Version 1 (GM3 step 3): no tones.</summary>
    [Record("forge.material", 1)]
    public sealed record V1
    {
        [Field(1)] public string Code { get; init; } = "";
        [Field(2)] public string Name { get; init; } = "";
        [Field(3)] public string Rarity { get; init; } = "common";
        [Field(4)] public bool Natural { get; init; } = true;
        [Field(5)] public ForgeMaterialWeapon? Weapon { get; init; }
        [Field(6)] public ForgeMaterialArmor? Armor { get; init; }
        [Field(7)] public ForgeMaterialHandle? Handle { get; init; }

        /// <summary>Every field kept; no tones.</summary>
        public ForgeMaterial Upgrade() => new() { Code = Code, Name = Name, Rarity = Rarity, Natural = Natural, Weapon = Weapon, Armor = Armor, Handle = Handle };
    }

    /// <summary>Q10: the code three small letters, no two materials' the same (the forged ids name a material by it).</summary>
    [Check]
    static void CodeIsItsOwn(ForgeMaterial material, CheckContext check) =>
        ForgeNames.CheckCode(material.Code, 3, "material", check.Data is { } data ? ForgeTables.Read(data).Materials.Select(e => (e.Key, e.Value.Code)) : null, check);
}

/// <summary>A material as a weapon part (record <c>forge.material.weapon</c>; a row of FE's <c>MATERIAL_ROWS</c>). A main part's material counts twice.</summary>
[Record("forge.material.weapon", 1)]
[Help("A material as a weapon part: the roles it can fill, who works it and what it adds (twice on the main part).")]
public sealed record ForgeMaterialWeapon
{
    [Field(1)] [Help("parts: the weapon part roles it can fill.")] [Choices("head", "handle", "body", "guard", "string")]
    public IReadOnlyList<string> Roles { get; init; } = [];
    [Field(2)] [Help("makers: the makers who work it, in this order.")] [References(typeof(ForgeMaker))]
    public IReadOnlyList<string> Makers { get; init; } = [];
    [Field(3)] [Help("effect: what it adds to the weapon (twice on the main part).")] public ForgeBonus Bonus { get; init; } = new();
    [Field(4)] [Help("Where the material comes among the weapon materials (MATERIAL_ROWS' order): lower first, the same number by id. The forge reads them in this order when it picks one.")]
    public int Order { get; init; }
}

/// <summary>A material as an armour part (record <c>forge.material.armor</c>; an <c>AM(…)</c> of FE's <c>ARMOR_MATERIAL_LIST</c>).</summary>
[Record("forge.material.armor", 1)]
[Help("A material as an armour part: its kind (which parts take it), what it adds (twice on the main part) and whether Outlaws work it.")]
public sealed record ForgeMaterialArmor
{
    [Field(1)] [Help("kind: metal, wood, fabric or leather (an armour part takes some kinds).")] [Choices("metal", "wood", "fabric", "leather")]
    public string Kind { get; init; } = "metal";
    [Field(2)] [Help("effect: what it adds to the piece (twice on the main part).")] public ForgeBonus Bonus { get; init; } = new();
    [Field(3)] [Help("onlyOutlaw: a crude material only Outlaws work.")] public bool OnlyOutlaw { get; init; }
    [Field(4)] [Help("noOutlaw: a fine material Outlaws never get.")] public bool NoOutlaw { get; init; }
    [Field(5)] [Help("Where the material comes among the armour materials (ARMOR_MATERIAL_LIST's order): lower first, the same number by id. The forge reads them in this order when it picks one.")]
    public int Order { get; init; }
}

/// <summary>A material as a staff's or a wand's handle (record <c>forge.material.handle</c>; a row of FE's <c>CASTER_HANDLE_ROWS</c>). A handle sets a staff's or wand's rarity.</summary>
[Record("forge.material.handle", 1)]
[Help("A material as a staff's or wand's handle: who works it and the spell effects it carries.")]
public sealed record ForgeMaterialHandle
{
    [Field(1)] [Help("makers: the makers who make handles of it, in this order.")] [References(typeof(ForgeMaker))]
    public IReadOnlyList<string> Makers { get; init; } = [];
    [Field(2)] [Help("effects: the handle's spell effects.")] public IReadOnlyList<ForgeCasterEffect> Effects { get; init; } = [];
    [Field(3)] [Help("Where the material comes among the handles (CASTER_HANDLE_ROWS' order): lower first, the same number by id. The forge reads them in this order when it picks one.")]
    public int Order { get; init; }
}
