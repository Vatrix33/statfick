using Statventure.Records;

namespace Statventure.Game.Data.Forge;

/// <summary>A weapon part's shape (record <c>forge.shape</c>, the kind at <c>data/forge/shapes</c>; FE's <c>SHAPES</c>, 170–184): its name and the role it fills.</summary>
[Kind("Forge part shape", ForgeNames.ShapesFolder)]
[Help("The shape of a weapon, staff or wand part (a long blade, a pommel …) and the role it fills, which decides the materials and makers it takes.")]
[Record("forge.shape", 1)]
public sealed record ForgeShape
{
    [Field(1)] [Help("name: the shape's name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("role: the part role it fills (its materials and makers are those of the role).")]
    [Choices("head", "handle", "body", "guard", "string", "jewel", "gem", "inscription", "caster-handle")]
    public string Role { get; init; } = "head";
    [Field(3)] [Help("alsoRole: a second role whose materials and makers it takes too (a long handle used as a quarterstaff's or club's head).")]
    [Choices("head", "handle", "body", "guard", "string", "jewel", "gem", "inscription", "caster-handle")]
    public string? AlsoRole { get; init; }
    [Field(4)] [Help("Where the shape comes in the shapes' list (SHAPES' order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }
}

/// <summary>An armour part's role (record <c>forge.armor-part</c>, the kind at <c>data/forge/armor-parts</c>; FE's <c>ARMOR_PARTS</c>, 814–822): its name and the material kinds it takes.</summary>
[Kind("Forge armour part", ForgeNames.ArmorPartsFolder)]
[Help("A part of a piece of armour (plates, lining, a grip …) and the kinds of material it is made of.")]
[Record("forge.armor-part", 1)]
public sealed record ForgeArmorPart
{
    [Field(1)] [Help("name: the part's name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("kinds: the kinds of armour material it takes.")] [Choices("metal", "wood", "fabric", "leather")]
    public IReadOnlyList<string> Kinds { get; init; } = [];
    [Field(3)] [Help("Where the part comes in the armour parts' list (ARMOR_PARTS' order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }
}

/// <summary>
/// A weapon type (record <c>forge.weapon</c>, the kind at <c>data/forge/weapons</c>; FE's <c>WEAPONS</c>, 196–221, with its
/// critical numbers from <c>CRIT</c>, 189–194): its numbers at Levels 1 and 100, its scalings and its three part shapes.
/// The forged ids' grammar names a type by its id, letters only (FE 456): <see cref="ForgeWeaponNameRule"/>.
/// </summary>
[Kind("Forge weapon type", ForgeNames.WeaponsFolder, Rule = typeof(ForgeWeaponNameRule))]
[Help("A kind of forged weapon (a longsword, a staff …): its hands, power and scalings at Level 1 and Level 100, its crit and the shapes of its three parts.")]
[Record("forge.weapon", 1)]
public sealed record ForgeWeapon
{
    [Field(1)] [Help("name: the type's name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("ranged: a ranged weapon (a bow), not a melee one.")] public bool Ranged { get; init; }
    [Field(3)] [Help("handed: the hands it takes, 1 or 2.")] public int Handed { get; init; } = 1;
    [Field(4)] [Help("power[0]: its base power at Level 1.")] public double PowerAtLevel1 { get; init; }
    [Field(5)] [Help("power[1]: its base power at Level 100.")] public double PowerAtLevel100 { get; init; }
    [Field(6)] [Help("primary: the attribute of its primary scaling and the ratio at Levels 1 and 100.")] public ForgeScaling Primary { get; init; } = new();
    [Field(7)] [Help("secondary: the attribute of its secondary scaling and the ratio (not set: none, a staff's or a wand's).")] public ForgeScaling? Secondary { get; init; }

    [Field(8)] [Help("parts: the shapes of its main part and its two others, in order (not set: a part it hasn't, the quarterstaff's third).")]
    [References(typeof(ForgeShape))]
    public IReadOnlyList<string?> Shapes { get; init; } = [];

    [Field(9)] [Help("CRIT[0]: its base crit chance.")] public double CritBase { get; init; }
    [Field(10)] [Help("CRIT[1]: what its crits add to the damage.")] public double CritDamage { get; init; }
    [Field(11)] [Help("onlyMaker: the only maker who makes it (the club: Outlaw), never sold.")] [References(typeof(ForgeMaker))] public string? OnlyMaker { get; init; }
    [Field(12)] [Help("unarmedBonuses: its wielder keeps their unarmed bonuses (the quarterstaff).")] public bool UnarmedBonuses { get; init; }
    [Field(13)] [Help("twoHandedPrimaryBonus: added to its primary ratio when wielded in two hands (the spear's 0.2; not set: none).")] public double? TwoHandedPrimaryBonus { get; init; }
    [Field(14)] [Help("caster: a staff or a wand, with a jewel or a gem for its main part (not set: a weapon of parts).")] [Choices("jewel", "gem")] public string? Caster { get; init; }
    [Field(15)] [Help("kindName: the staff's or wand's kind as the item shows it (\"Spell Staff\").")] public string? KindName { get; init; }
    [Field(16)] [Help("itemType: the staff's or wand's item type (spell-staff, magic-wand).")] public string? ItemType { get; init; }
    [Field(17)] [Help("Where the type comes in the weapon types' list (WEAPONS' order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }

    /// <summary>A weapon of parts has what every piece of it is made with: the shape of its main part and a secondary scaling. A staff or wand has its jewel or gem and one scaling.</summary>
    [Check]
    static void PartsAndScalings(ForgeWeapon weapon, CheckContext check)
    {
        if (weapon.Caster is not null)
            return;
        if (weapon.Shapes.Count == 0 || weapon.Shapes[0] is null)
            check.Report(RecordPath.Root.Field(nameof(Shapes)), "a weapon needs the shape of its main part, the first (only a staff or wand has a jewel or gem instead)");
        if (weapon.Secondary is null)
            check.Report(RecordPath.Root.Field(nameof(Secondary)), "a weapon needs a secondary scaling (only a staff or wand has none)");
    }
}

/// <summary>An armour type (record <c>forge.armor</c>, the kind at <c>data/forge/armors</c>; FE's <c>ARMORS</c>, 800–813): its category, armour at Levels 1 and 100, scaling, evasion and part roles.</summary>
[Kind("Forge armour type", ForgeNames.ArmorsFolder)]
[Help("A kind of forged armour or shield (full plate, a robe, a buckler …): its category, armour at Level 1 and Level 100, scaling, evasion and the roles of its three parts.")]
[Record("forge.armor", 1)]
public sealed record ForgeArmor
{
    [Field(1)] [Help("name: the type's name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("category: heavy, light, clothing or shield (makers make some categories).")] [Choices("heavy", "light", "clothing", "shield")]
    public string Category { get; init; } = "heavy";
    [Field(3)] [Help("armor[0]: its armour at Level 1.")] public double ArmorAtLevel1 { get; init; }
    [Field(4)] [Help("armor[1]: its armour at Level 100.")] public double ArmorAtLevel100 { get; init; }
    [Field(5)] [Help("scaling: the attribute its armour scales with and the ratio at Levels 1 and 100.")] public ForgeScaling Scaling { get; init; } = new();
    [Field(6)] [Help("evasionPercent: % added to the wearer's evasion (below 0 takes away).")] [Unit("%")] public double EvasionPercent { get; init; }
    [Field(7)] [Help("parts: the roles of its main part and its two others, in order.")] [References(typeof(ForgeArmorPart))]
    public IReadOnlyList<string> Parts { get; init; } = [];
    [Field(8)] [Help("Where the type comes in the armour types' list (ARMORS' order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }

    /// <summary>The forged ids name an armour's three parts, each with a maker and a material.</summary>
    [Check]
    static void ThreeParts(ForgeArmor armor, CheckContext check)
    {
        if (armor.Parts.Count != 3)
            check.Report(RecordPath.Root.Field(nameof(Parts)), $"a piece of armour has three parts (its id names three), not {armor.Parts.Count}");
    }
}

/// <summary>A beast's natural weapon (record <c>forge.natural-weapon</c>, the kind at <c>data/forge/natural-weapons</c>; FE's <c>NATURAL_WEAPONS</c>, 1524–1529). Its curves are code (Q9).</summary>
[Kind("Forge natural weapon", ForgeNames.NaturalWeaponsFolder)]
[Help("A beast's claws or horns, which hit like a forged weapon of the beast's level (or a fixed one): their scalings, crit and description.")]
[Record("forge.natural-weapon", 1)]
public sealed record ForgeNaturalWeapon
{
    [Field(1)] [Help("name: the weapon's name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("primary: the attribute of its primary scaling.")] [Choices("strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck")]
    public string Primary { get; init; } = "strength";
    [Field(3)] [Help("secondary: the attribute of its secondary scaling.")] [Choices("strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck")]
    public string Secondary { get; init; } = "dexterity";
    [Field(4)] [Help("crit[0]: its base crit chance.")] public double CritBase { get; init; }
    [Field(5)] [Help("crit[1]: what its crits add to the damage.")] public double CritDamage { get; init; }
    [Field(6)] [Help("level: the level it always hits at (not set: its wielder's).")] public int? Level { get; init; }
    [Field(7)] [Help("masterwork: it hits like a masterwork, not an uncommon weapon.")] public bool Masterwork { get; init; }
    [Field(8)] [Help("description: the weapon's description.")] public string Description { get; init; } = "";
    [Field(9)] [Help("Where it comes in the natural weapons' list (NATURAL_WEAPONS' order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }
}
