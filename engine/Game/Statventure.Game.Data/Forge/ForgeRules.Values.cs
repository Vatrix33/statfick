namespace Statventure.Game.Data.Forge;

// The values ForgeRules takes and gives (GM3 step 7; Docs/Game/Arms.md, "How it works", step 7): FE's (old-game/scripts/
// forge-engine.js) specs, totals and built items as typed records, each field under the old key's name. Runtime values,
// not data records: nothing here is saved (a forged item is saved as its id, GM3-P27).

/// <summary>
/// A part of a forged piece (FE's part objects): its shape (a weapon's), role (armour's) or caster part (<c>jewel</c>,
/// <c>gem</c>, a handle's shape, <c>inscription</c>), its maker, and its material (a staff's or wand's stone, handle or
/// ink); a jewel's or gem's tier (1 Lesser, 2 Regular, 3 Greater).
/// </summary>
public sealed record ForgePart(string Shape, string Maker, string Material, int? Tier = null);

/// <summary>A (maker, material) pair a part of a shape can be made of (FE's <c>partOptions</c> entries).</summary>
public readonly record struct ForgePartOption(string Maker, string Material);

/// <summary>
/// A forged piece's recipe (FE's spec): its weapon or armour type, level (1–200), three parts (none where the type has no
/// part: the quarterstaff's third), rune slots and runes (in the runes' order once normalized), and the masterwork it is.
/// Its id is <see cref="ForgeRules.Encode"/>'s.
/// </summary>
public sealed record ForgeSpec
{
    public string Type { get; init; } = "";
    public int Level { get; init; } = 1;
    public IReadOnlyList<ForgePart?> Parts { get; init; } = [];
    public int Slots { get; init; }
    public IReadOnlyList<string> Runes { get; init; } = [];
    public string? Masterwork { get; init; }
}

/// <summary>A forged weapon's totals (FE's <c>totals</c>, 491–516): its parts', makers', matching, masterwork and runes' bonuses added up.</summary>
public sealed record ForgeTotals(
    double FinalPct, double BasePowerPct, double PrimaryPct, double SecondaryPct, double Hit, double Crit, double Pierce, double SpellCost, double PricePct,
    string? Element, string? SecondaryStat, string? RuneElement);

/// <summary>A forged piece of armour's totals (FE's <c>armorTotals</c>, 989–1008); the resistances in the order they were first added.</summary>
public sealed record ForgeArmorTotals(
    double ArmorPct, double Evasion, double HpPct, double SpellCost, double Thorns, double Lifesteal, double CritDefense, double TotalArmorPct, double PricePct,
    IReadOnlyDictionary<string, double> Resist, string? ScalingStat);

/// <summary>An item's scaling (FE's <c>component</c>, 517): the ratio rounded to hundredths, the stat's code and key; a staff's or wand's secondary is <c>None</c>.</summary>
public sealed record ForgeComponent(double Ratio, string? Code, string? Key, bool None = false);

/// <summary>The share of a weapon's damage an element rune deals as its element (FE's <c>elementShare</c>).</summary>
public sealed record ForgeElementShare(string Element, double Percent);

/// <summary>A regular forged weapon's numbers (FE's <c>stats</c>, 518–530).</summary>
public sealed record ForgeStats(
    ForgeTotals Totals, double BasePower, ForgeComponent Primary, ForgeComponent Secondary, double FinalPowerPercent, double HitBonus, double CritBonus,
    double ArmorPierce, double SpellCost, string? Element, ForgeElementShare? ElementShare);

/// <summary>One part described for the item's details (FE's <c>describePart</c>, 736–750, and <c>describeArmorPart</c>, 1082–1086).</summary>
public sealed record ForgePartText(string Shape, string Maker, string MakerId, bool Main, string Material, string? Rarity, string? Element, string Effects);

/// <summary>A placeholder's id read (FE's <c>templateSpec</c>, 1553–1564): <c>forge-(weapon|armor)-[12-]types[~rarity][@element]</c>.</summary>
public sealed record ForgeTemplateSpec(string Category, int? Handed, IReadOnlyList<string> Types, string? Rarity, string? Element);

/// <summary>
/// A built item (FE's <c>item</c>, <c>buildItem</c> and the others): the fields every item has. Its own spell effects in the
/// forge's form (GM3-P54: a staff's or wand's merged effects, a weapon's or armour's spell cost) and its masterwork by key;
/// the item's <c>effect</c> list (the masterwork's effects first, then these) is the item rules' (GM3 step 12).
/// </summary>
public abstract record ForgeItem
{
    public string Id { get; init; } = "";
    public string Category { get; init; } = "";
    public string Name { get; init; } = "";
    public string Rarity { get; init; } = "";
    public string Description { get; init; } = "";
    public double PriceSilver { get; init; }
    public bool CatalogueAvailable { get; init; }
    public bool ShopAvailable { get; init; }
    public bool PlayerSellable { get; init; }
    public bool Droppable { get; init; }
    public bool AutomaticDrop { get; init; }

    /// <summary>The item's own spell effects (GM3-P54), after its masterwork's effects in the old <c>effects</c> list.</summary>
    public IReadOnlyList<ForgeCasterEffect> OwnEffects { get; init; } = [];

    /// <summary>The masterwork it is (its effects come first in the item's <c>effect</c> list), or none.</summary>
    public string? Masterwork { get; init; }

    /// <summary>The masterwork whose template it is (<c>masterwork-&lt;key&gt;</c>, FE 1510–1514), or none.</summary>
    public string? MasterworkTemplate { get; init; }
}

/// <summary>A forged weapon, staff or wand, a weapon masterwork, or a weapon masterwork's template (FE 628–661, 722–734).</summary>
public sealed record ForgeWeaponItem : ForgeItem
{
    /// <summary><c>ranged</c>, <c>meele</c> (the old spelling), or a staff's or wand's item type.</summary>
    public string Type { get; init; } = "";
    public int Handed { get; init; }
    public double BasePower { get; init; }
    public ForgeComponent Primary { get; init; } = new(0, null, null);
    public ForgeComponent Secondary { get; init; } = new(0, null, null);
    public double MinimumStrength { get; init; }
    public ForgeShopOffer? ShopOffer { get; init; }
    public string? Element { get; init; }
    public ForgeElementShare? ElementShare { get; init; }
    public double HitBonus { get; init; }
    public double CritBonus { get; init; }
    public double ArmorPierce { get; init; }
    public double FinalPowerPercent { get; init; }
    public bool IsBow { get; init; }
    public bool UnarmedBonuses { get; init; }
    public double TwoHandedPrimaryBonus { get; init; }
    public double CritBase { get; init; }
    public double CritDamage { get; init; }

    /// <summary>The weapon type a caster masterwork attacks as (Plasma Blade's longsword), or none.</summary>
    public string? AttacksAs { get; init; }

    /// <summary>The forged details (none on a template).</summary>
    public ForgeWeaponForged? Forged { get; init; }
}

/// <summary>
/// A forged weapon's details (FE's <c>forged</c>): its spec, type name and main maker; a regular weapon's totals; a staff's
/// or wand's caster part, tier name and whether its main part is Vampiric; a masterwork's name.
/// </summary>
public sealed record ForgeWeaponForged(
    ForgeSpec Spec, string TypeName, string Maker, ForgeTotals? Totals, string? MasterworkName, string? Caster, string? TierName, bool? Vampiric);

/// <summary>A forged piece of armour or shield, an armour masterwork, or its template (FE 1065–1081).</summary>
public sealed record ForgeArmorItem : ForgeItem
{
    /// <summary>The armour's category.</summary>
    public string Type { get; init; } = "";
    public double ArmorValue { get; init; }
    public double EvasionDebuff { get; init; }
    public ForgeComponent Scaling { get; init; } = new(0, null, null);
    public ForgeShopOffer? ShopOffer { get; init; }
    public string? SoldAt { get; init; }
    public double ArmorPercent { get; init; }
    public double EvasionPercent { get; init; }
    public double EvasionFlat { get; init; }
    public double HpPercent { get; init; }
    public IReadOnlyDictionary<string, double> Resistances { get; init; } = new Dictionary<string, double>();
    public double Thorns { get; init; }
    public double Lifesteal { get; init; }
    public double CritDefense { get; init; }
    public double ArmorTotalPercent { get; init; }

    /// <summary>The forged details (none on a template).</summary>
    public ForgeArmorForged? Forged { get; init; }
}

/// <summary>A forged piece of armour's details (FE's <c>forged</c>, 1079).</summary>
public sealed record ForgeArmorForged(ForgeSpec Spec, string TypeName, string Category, string Maker, bool Vampiric, ForgeArmorTotals Totals);

/// <summary>A rune as an inventory item (<c>rune-&lt;id&gt;</c>, FE 780–789).</summary>
public sealed record ForgeRuneItem : ForgeItem
{
    public string Type { get; init; } = "rune";
    public string Rune { get; init; } = "";
    public string RuneGroup { get; init; } = "";
    public string KindName { get; init; } = "";
    public string WeaponText { get; init; } = "";
    public string ArmorText { get; init; } = "";
    public double FitPrice { get; init; }
    public double RemovalPrice { get; init; }
}

/// <summary>A beast's natural weapon at a level (FE's <c>naturalWeapon</c>, 1531–1545).</summary>
public sealed record ForgeNaturalWeaponItem : ForgeItem
{
    public string Natural { get; init; } = "";
    public string Type { get; init; } = "meele";
    public int Handed { get; init; } = 2;
    public int Level { get; init; }
    public double MinimumStrength { get; init; }
    public double BasePower { get; init; }
    public ForgeComponent Primary { get; init; } = new(0, null, null);
    public ForgeComponent Secondary { get; init; } = new(0, null, null);
    public double FinalPowerPercent { get; init; }
    public double HitBonus { get; init; }
    public double CritBonus { get; init; }
    public double ArmorPierce { get; init; }
    public double CritBase { get; init; }
    public double CritDamage { get; init; }
}

/// <summary>
/// A placeholder for gear forged when its bearer appears (FE's <c>buildTemplateItem</c>, 1566–1574): a weapon's has its
/// hands, power and scalings, armour's its armour and scaling, each 0.
/// </summary>
public sealed record ForgePlaceholderItem : ForgeItem
{
    public string Type { get; init; } = "";
    public IReadOnlyList<string> ForgedAs { get; init; } = [];
    public string? ForgedRarity { get; init; }
    public string? ForgedElement { get; init; }
    public int? Handed { get; init; }
    public double? BasePower { get; init; }
    public ForgeComponent? Primary { get; init; }
    public ForgeComponent? Secondary { get; init; }
    public double? ArmorValue { get; init; }
    public double? EvasionDebuff { get; init; }
    public ForgeComponent? Scaling { get; init; }
}

/// <summary>FE's <c>generate</c> options (367): the weapon type (none: one at random), level, source (<c>shop</c> or loot) and the rest.</summary>
public sealed record ForgeWeaponOptions
{
    public string? Type { get; init; }
    public double Level { get; init; } = 1;
    public string Source { get; init; } = "shop";
    public double RuneFillChance { get; init; }
    public double CasterShare { get; init; } = 0.25;
    public bool AllowVampiric { get; init; }
    public string? MaxRarity { get; init; }
    public string? Rarity { get; init; }
    public string? Element { get; init; }
    public string? Maker { get; init; }
}

/// <summary>FE's <c>generateArmor</c> options (943): the armour type (none: one of <c>Types</c>, or of all, at random), level, source and the rest.</summary>
public sealed record ForgeArmorOptions
{
    public string? Type { get; init; }
    public double Level { get; init; } = 1;
    public string Source { get; init; } = "shop";
    public double RuneFillChance { get; init; }
    public bool AllowVampiric { get; init; }
    public string? MaxRarity { get; init; }
    public string? Rarity { get; init; }
    public string? Maker { get; init; }
    public IReadOnlyList<string>? Types { get; init; }
}

/// <summary>
/// The character FE's <c>armCharacter</c> (1725–1776) arms: its hands' and armour slots (an id or none), inventory, the
/// ids it won't drop, and whether it is a vampire (<c>classLevels.vampire &gt; 0</c>). No equipment: nothing is armed.
/// </summary>
public sealed record ForgeBearer
{
    public ForgeEquipment? Equipment { get; init; }
    public IReadOnlyList<string>? Inventory { get; init; }
    public IReadOnlyList<string>? NoDropItems { get; init; }
    public bool Vampire { get; init; }
}

/// <summary>The equipment slots <c>armCharacter</c> reads and fills.</summary>
public sealed record ForgeEquipment(string? PrimaryHand, string? OffHand, string? Armor);

/// <summary>The four kinds of anvil (FE's <c>REFORGE_ANVILS</c>): the Blacksmith's, the Tailor's, the Institute of Magic's and Hearth Home's.</summary>
public enum ForgeAnvil
{
    Smith,
    Tailor,
    Institute,
    Hearth,
}

/// <summary>What a piece is to an anvil (FE's <c>reforgeKind</c>): a weapon of parts, armour or a shield, clothing, a staff or wand.</summary>
public enum ReforgeKind
{
    Weapon,
    Armor,
    Clothing,
    Caster,
}

/// <summary>The parts chosen for a piece's second and third places, none where the part stays. The main part can't be chosen.</summary>
public readonly record struct ReforgeParts(ForgePartOption? Second = null, ForgePartOption? Third = null)
{
    /// <summary>The choice for part <paramref name="index"/>, counted as a spec's parts: 1 the second, 2 the third.</summary>
    public ForgePartOption? this[int index] => index switch
    {
        1 => Second,
        2 => Third,
        _ => throw new ArgumentOutOfRangeException(nameof(index)),
    };

    public ReforgeParts With(int index, ForgePartOption? part) => index switch
    {
        1 => this with { Second = part },
        2 => this with { Third = part },
        _ => throw new ArgumentOutOfRangeException(nameof(index)),
    };
}

/// <summary>
/// What reforging a piece gives (FE's <c>reforge</c>): the new piece's id, its cost in Silver and whether anything changes; or
/// no id and why it can't be done.
/// </summary>
public sealed record ForgeReforge(string? Id, double Cost, bool Changed, string Reason);

/// <summary>
/// Where the old forge throws on an id it decoded (a JavaScript TypeError there; the port throws this, Docs/Game/Arms.md,
/// "How it works", step 7): a regular weapon's other part by a maker who makes no weapon parts, a staff's or wand's
/// masterwork in the weapons' grammar.
/// </summary>
public sealed class ForgeRulesException(string message) : InvalidOperationException(message);
