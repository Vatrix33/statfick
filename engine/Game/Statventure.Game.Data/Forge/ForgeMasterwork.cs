using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Data.Forge;

/// <summary>
/// A masterwork or an Exotic (record <c>forge.masterwork</c>, the kind at <c>data/forge/masterworks</c>; FE's
/// <c>MASTERWORKS</c>, 1101–1383, by its key): a named weapon, staff, wand or piece of armour of a type, its shapes, main
/// maker, effects and story, and its own additions. Left out: <c>placeholderArt</c> and <c>color</c> (the models replace
/// them). Its <c>effects</c> came with the <c>effect</c> union's new kinds in GM3 step 8, added to this version in place
/// in the old order (GM3-P44: field 5, the fields after it one number on). Its key is part of its pieces' ids:
/// <see cref="ForgeMasterworkNameRule"/>.
/// </summary>
[Kind("Forge masterwork", ForgeNames.MasterworksFolder, Rule = typeof(ForgeMasterworkNameRule))]
[Help("A masterwork or an Exotic: a named item of a weapon or armour type with its own shapes, main maker, story and additions, forged at the level of whoever gets it.")]
[Record("forge.masterwork", 1)]
public sealed record ForgeMasterwork
{
    [Field(1)] [Help("name: the masterwork's name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("type: its weapon type or armour type.")] public string Type { get; init; } = "";

    [Field(3)] [Help("parts: the shapes of its main part and its two others (a weapon's) or their roles (armour's), each in the place of the type's part of its role (not set: a part it hasn't; none at all: a staff or wand).")]
    public IReadOnlyList<string?> Shapes { get; init; } = [];

    [Field(4)] [Help("mainMaker: the maker of its main part, always (not set: any maker who makes it).")] [References(typeof(ForgeMaker))] public string? MainMaker { get; init; }
    [Field(5)] [Help("effects: what it does besides its parts' and runes' bonuses, each an effect the battle and the item rules read (the old effects, keyed kind).")]
    public IReadOnlyList<Effect> Effects { get; init; } = [];
    [Field(6)] [Help("story: the sentences its description ends with.")] public string Story { get; init; } = "";
    [Field(7)] [Help("element: the element it deals whatever its parts (a staff's or wand's: its stone's).")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string? Element { get; init; }
    [Field(8)] [Help("resist: % resistance to each element named that it adds.")] [Unit("%")] public IReadOnlyDictionary<string, double>? Resist { get; init; }
    [Field(9)] [Help("soldAt: the shop it is sold at, as its description names it (not set: found, not bought).")] public string? SoldAt { get; init; }
    [Field(10)] [Help("shopOffer: the settlement whose shop offers it for an item.")] public ForgeShopOffer? ShopOffer { get; init; }
    [Field(11)] [Help("armorBonusPercent: % added to its armour.")] [Unit("%")] public double? ArmorBonusPercent { get; init; }
    [Field(12)] [Help("attacksAs: the weapon type a staff or wand attacks as, with its scalings and element.")] public ForgeAttacksAs? AttacksAs { get; init; }
    [Field(13)] [Help("fixedRunes: runes that are part of it: never in its id or its slots, never taken out.")] [References(typeof(ForgeRune))]
    public IReadOnlyList<string> FixedRunes { get; init; } = [];
    [Field(14)] [Help("totalsBonus: what it adds to its totals besides its parts.")] public ForgeBonus? TotalsBonus { get; init; }
    [Field(15)] [Help("exotic: an Exotic, kept apart from the masterworks (never in the shops' or the Guild's lists).")] public bool Exotic { get; init; }
    [Field(16)] [Help("fixedSlots: its rune slots, always this many (at most 4; not set: rolled as any weapon's).")] public int? FixedSlots { get; init; }
    [Field(17)] [Help("perRuneBonus: what each rune in it adds besides its own effect.")] public ForgeBonus? PerRuneBonus { get; init; }
    [Field(18)] [Help("Where it comes in the masterworks' list (MASTERWORKS' order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }

    /// <summary>Q10: at most four fixed slots (a masterwork's id says <c>s0</c> to <c>s4</c>, FE 1475).</summary>
    [Check]
    static void SlotsAtMostFour(ForgeMasterwork masterwork, CheckContext check)
    {
        if (masterwork.FixedSlots is { } slots && (slots < 0 || slots > 4))
            check.Report(RecordPath.Root.Field(nameof(FixedSlots)), $"a masterwork has 0 to 4 rune slots, not {slots} (its id says s0 to s4)");
    }

    /// <summary>
    /// Q10 (references that exist; the shapes in their type's places, corrected 2026-12-04): the type is a weapon type or an
    /// armour type in the data; a staff's or wand's masterwork has no shapes (its parts are the caster's); another weapon's
    /// has three, each a shape that fills the role of the type's part in its place, none where the type has none (FE's
    /// decode reads each place's shape so, 1483–1495); an armour masterwork's three are the type's part roles in their
    /// places. Without the data there is nothing to check it against (the type decides).
    /// </summary>
    [Check]
    static void ShapesFillTheTypesPlaces(ForgeMasterwork masterwork, CheckContext check)
    {
        var at = RecordPath.Root.Field(nameof(Shapes));
        if (check.Data is not { } data)
            return;
        var tables = ForgeTables.Read(data);
        if (tables.Weapons.TryGetValue(masterwork.Type, out var weapon))
        {
            if (weapon.Caster is not null)
            {
                if (masterwork.Shapes.Count > 0)
                    check.Report(at, $"a {weapon.Name.ToLowerInvariant()}'s masterwork has no shapes: its parts are the {weapon.Name.ToLowerInvariant()}'s {weapon.Caster}, handle and inscription");
                return;
            }
            if (!ThreePlaces(masterwork, check))
                return;
            for (var i = 0; i < 3; i++)
            {
                var place = i < weapon.Shapes.Count ? weapon.Shapes[i] : null;
                var shape = masterwork.Shapes[i];
                if (place is null || shape is null)
                {
                    if (place is null && shape is not null)
                        check.Report(at.Index(i), $"a {weapon.Name.ToLowerInvariant()} has no part {i + 1}: the masterwork's shape there must be left out");
                    else if (place is not null && shape is null)
                        check.Report(at.Index(i), $"a {weapon.Name.ToLowerInvariant()}'s part {i + 1} is a {Role(tables, place) ?? place}: the masterwork needs a shape there");
                    continue;
                }
                if (!tables.Shapes.TryGetValue(shape, out var found))
                    check.Report(at.Index(i), $"no forge part shape \"{shape}\" ({ForgeNames.ShapesFolder}/{shape})");
                else if (Role(tables, place) is { } role && found.Role != role)
                    check.Report(at.Index(i), $"\"{shape}\" is a {found.Role}, and a {weapon.Name.ToLowerInvariant()}'s part {i + 1} is a {role} (\"{place}\")");
            }
            return;
        }
        if (tables.Armors.TryGetValue(masterwork.Type, out var armor))
        {
            if (!ThreePlaces(masterwork, check))
                return;
            for (var i = 0; i < 3; i++)
            {
                var place = i < armor.Parts.Count ? armor.Parts[i] : null;
                if (masterwork.Shapes[i] != place)
                    check.Report(at.Index(i), $"a {armor.Name.ToLowerInvariant()}'s part {i + 1} is its {place ?? "none"}: the masterwork's part there is the same, not {(masterwork.Shapes[i] is { } shape ? $"\"{shape}\"" : "none")}");
            }
            return;
        }
        check.Report(RecordPath.Root.Field(nameof(Type)),
            $"no forge weapon type or armour type \"{masterwork.Type}\" ({ForgeNames.WeaponsFolder}/{masterwork.Type}, {ForgeNames.ArmorsFolder}/{masterwork.Type})");
    }

    /// <summary>A weapon's or armour's masterwork has three places (its id names three parts), each a shape, a role or none.</summary>
    static bool ThreePlaces(ForgeMasterwork masterwork, CheckContext check)
    {
        if (masterwork.Shapes.Count == 3)
            return true;
        check.Report(RecordPath.Root.Field(nameof(Shapes)), $"a masterwork of a {masterwork.Type} has three places for its parts (its id names three), not {masterwork.Shapes.Count}");
        return false;
    }

    /// <summary>Each resistance is to one of the twelve elements (as <see cref="ForgeBonus.Resist"/>'s).</summary>
    [Check]
    static void ResistsElements(ForgeMasterwork masterwork, CheckContext check)
    {
        foreach (var element in masterwork.Resist?.Keys ?? [])
            if (!ForgeNames.Elements.Contains(element, StringComparer.Ordinal))
                check.Report(RecordPath.Root.Field(nameof(Resist)).Key(element), $"\"{element}\" isn't one of the elements: {string.Join(", ", ForgeNames.Elements)}");
    }

    static string? Role(ForgeTables tables, string shape) => tables.Shapes.TryGetValue(shape, out var found) ? found.Role : null;
}

/// <summary>A masterwork's offer in a settlement's shop (record <c>forge.masterwork.shop-offer</c>; the old <c>shopOffer</c>): where, and the item it costs.</summary>
[Record("forge.masterwork.shop-offer", 1)]
[Help("Where a masterwork is offered and what it costs: a region's settlement, and a quantity of an item.")]
public sealed record ForgeShopOffer
{
    [Field(1)] [Help("regionId: the region of the settlement.")] public string RegionId { get; init; } = "";
    [Field(2)] [Help("settlementId: the settlement whose shop offers it.")] public string SettlementId { get; init; } = "";
    [Field(3)] [Help("costItemId: the item it costs.")] public string CostItemId { get; init; } = "";
    [Field(4)] [Help("costQuantity: how many of the item, 1 or more.")] public double CostQuantity { get; init; }

    /// <summary>GM6-41: it costs a whole number of its item, as an artifact's offer does.</summary>
    [Check]
    static void CostsAtLeastOne(ForgeShopOffer offer, CheckContext check) => ItemChecks.CostQuantity(offer.CostQuantity, RecordPath.Root, check);
}

/// <summary>The weapon a staff's or wand's masterwork attacks as (record <c>forge.masterwork.attacks-as</c>; the old <c>attacksAs</c>, Plasma Blade's).</summary>
[Record("forge.masterwork.attacks-as", 1)]
[Help("The weapon type a staff's or wand's masterwork attacks as, the attributes it scales with and the element it deals.")]
public sealed record ForgeAttacksAs
{
    [Field(1)] [Help("type: the weapon type it attacks as.")] [References(typeof(ForgeWeapon))] public string Type { get; init; } = "";
    [Field(2)] [Help("scaling: its primary and secondary attributes.")] [Choices("strength", "vitality", "mind", "dexterity", "intelligence", "wisdom", "speed", "luck")]
    public IReadOnlyList<string> Scaling { get; init; } = [];
    [Field(3)] [Help("element: the element its attacks deal.")]
    [Choices("basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood")]
    public string? Element { get; init; }

    /// <summary>It attacks with a weapon's power and both its scalings' ratios, which only a weapon of parts has: a staff's or wand's has one.</summary>
    [Check]
    static void AWeaponsTwoScalings(ForgeAttacksAs attacks, CheckContext check)
    {
        if (attacks.Scaling.Count != 2)
            check.Report(RecordPath.Root.Field(nameof(Scaling)), $"it scales with two attributes, the primary and the secondary, not {attacks.Scaling.Count}");
        if (check.Data is { } data && ForgeTables.Read(data).Weapons.TryGetValue(attacks.Type, out var weapon) && weapon.Caster is not null)
            check.Report(RecordPath.Root.Field(nameof(Type)), $"a {weapon.Name.ToLowerInvariant()} has no secondary scaling to attack with: name a weapon of parts");
    }
}
