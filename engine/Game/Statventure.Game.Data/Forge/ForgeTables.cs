using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.Forge;

/// <summary>
/// The forge's tables from the game's data (GM3 step 3; Docs/Game/Arms.md, "How it works", step 3): each kind's entries
/// directly in its folder, by id (the entry's name), in the old table's order (GM3-P45: by <c>order</c>, the same number by
/// id; the materials' three tables and the casters' makers by their sides' own orders). <see cref="Load"/> is the game's
/// (an entry there of another kind is the data's <see cref="DataFileException"/>, as for the races); <see cref="Read"/>
/// the checks' (it passes over an entry that doesn't read, whose own problem is reported where it is). Both pass over a weapon
/// type or masterwork whose name the forged ids can't hold (<see cref="ForgeIdNameRule"/>), as the catalogue does an item's.
/// </summary>
public sealed class ForgeTables
{
    // Each kind read when first asked for (a check reads only the kinds it needs).
    readonly Lazy<IReadOnlyDictionary<string, ForgeMaker>> _makers;
    readonly Lazy<IReadOnlyDictionary<string, ForgeMaterial>> _materials;
    readonly Lazy<IReadOnlyDictionary<string, ForgeShape>> _shapes;
    readonly Lazy<IReadOnlyDictionary<string, ForgeArmorPart>> _armorParts;
    readonly Lazy<IReadOnlyDictionary<string, ForgeWeapon>> _weapons;
    readonly Lazy<IReadOnlyDictionary<string, ForgeArmor>> _armors;
    readonly Lazy<IReadOnlyDictionary<string, ForgeStone>> _stones;
    readonly Lazy<IReadOnlyDictionary<string, ForgeInk>> _inks;
    readonly Lazy<IReadOnlyDictionary<string, ForgeRune>> _runes;
    readonly Lazy<IReadOnlyDictionary<string, ForgeMasterwork>> _masterworks;
    readonly Lazy<IReadOnlyDictionary<string, ForgeNaturalWeapon>> _naturalWeapons;

    ForgeTables(VirtualFileSystem data, bool strict)
    {
        _makers = new(() => Entries<ForgeMaker>(data, ForgeNames.MakersFolder, strict, m => m.Order));
        _materials = new(() => Entries<ForgeMaterial>(data, ForgeNames.MaterialsFolder, strict, _ => 0));
        _shapes = new(() => Entries<ForgeShape>(data, ForgeNames.ShapesFolder, strict, s => s.Order));
        _armorParts = new(() => Entries<ForgeArmorPart>(data, ForgeNames.ArmorPartsFolder, strict, p => p.Order));
        _weapons = new(() => Entries<ForgeWeapon>(data, ForgeNames.WeaponsFolder, strict, w => w.Order, ForgeWeaponNameRule.Instance));
        _armors = new(() => Entries<ForgeArmor>(data, ForgeNames.ArmorsFolder, strict, a => a.Order));
        _stones = new(() => Entries<ForgeStone>(data, ForgeNames.StonesFolder, strict, s => s.Order));
        _inks = new(() => Entries<ForgeInk>(data, ForgeNames.InksFolder, strict, i => i.Order));
        _runes = new(() => Entries<ForgeRune>(data, ForgeNames.RunesFolder, strict, r => r.Order));
        _masterworks = new(() => Entries<ForgeMasterwork>(data, ForgeNames.MasterworksFolder, strict, m => m.Order, ForgeMasterworkNameRule.Instance));
        _naturalWeapons = new(() => Entries<ForgeNaturalWeapon>(data, ForgeNames.NaturalWeaponsFolder, strict, n => n.Order));
    }

    /// <summary>The makers in the makers' order (the old <c>MAKER_IDS</c>, <c>ARMOR_MAKERS</c>' too).</summary>
    public IReadOnlyDictionary<string, ForgeMaker> Makers => _makers.Value;

    /// <summary>Every material, by id (ordinal; the materials have no order of their own: each side has its own).</summary>
    public IReadOnlyDictionary<string, ForgeMaterial> Materials => _materials.Value;

    /// <summary>The part shapes in their order (the old <c>SHAPES</c>).</summary>
    public IReadOnlyDictionary<string, ForgeShape> Shapes => _shapes.Value;

    /// <summary>The armour parts in their order (the old <c>ARMOR_PARTS</c>).</summary>
    public IReadOnlyDictionary<string, ForgeArmorPart> ArmorParts => _armorParts.Value;

    /// <summary>The weapon types in their order (the old <c>WEAPON_IDS</c>).</summary>
    public IReadOnlyDictionary<string, ForgeWeapon> Weapons => _weapons.Value;

    /// <summary>The armour types in their order (the old <c>ARMOR_IDS</c>).</summary>
    public IReadOnlyDictionary<string, ForgeArmor> Armors => _armors.Value;

    /// <summary>The stones in their order (the old <c>STONES</c>).</summary>
    public IReadOnlyDictionary<string, ForgeStone> Stones => _stones.Value;

    /// <summary>The inks in their order (the old <c>INKS</c>).</summary>
    public IReadOnlyDictionary<string, ForgeInk> Inks => _inks.Value;

    /// <summary>The runes in their order (the old <c>RUNE_IDS</c>, the order a forged id lists its runes in).</summary>
    public IReadOnlyDictionary<string, ForgeRune> Runes => _runes.Value;

    /// <summary>The masterworks and Exotics in their order (the old <c>MASTERWORKS</c>).</summary>
    public IReadOnlyDictionary<string, ForgeMasterwork> Masterworks => _masterworks.Value;

    /// <summary>The natural weapons in their order (the old <c>NATURAL_WEAPONS</c>).</summary>
    public IReadOnlyDictionary<string, ForgeNaturalWeapon> NaturalWeapons => _naturalWeapons.Value;

    /// <summary>The materials with a weapon side, in its order (the old <c>MATERIALS</c>).</summary>
    public IReadOnlyList<string> WeaponMaterials => Side(Materials, m => m.Weapon?.Order);

    /// <summary>The materials with an armour side, in its order (the old <c>ARMOR_MATERIAL_LIST</c>).</summary>
    public IReadOnlyList<string> ArmorMaterials => Side(Materials, m => m.Armor?.Order);

    /// <summary>The materials with a handle side, in its order (the old <c>CASTER_HANDLES</c>).</summary>
    public IReadOnlyList<string> HandleMaterials => Side(Materials, m => m.Handle?.Order);

    /// <summary>The makers with a staffs' and wands' side, in its order (the old <c>CASTER_MAKERS</c>).</summary>
    public IReadOnlyList<string> CasterMakers => Side(Makers, m => m.Caster?.Order);

    /// <summary>The forge's tables in <paramref name="data"/>; an entry in their folders that isn't of its folder's kind is the data's <see cref="DataFileException"/>.</summary>
    public static ForgeTables Load(VirtualFileSystem data) => new(data, strict: true);

    /// <summary>The forge's tables in <paramref name="data"/> as the checks read them: an entry that doesn't read as its folder's kind passed over.</summary>
    public static ForgeTables Read(VirtualFileSystem data) => new(data, strict: false);

    static IReadOnlyList<string> Side<T>(IReadOnlyDictionary<string, T> entries, Func<T, int?> order) =>
        [.. entries.Where(e => order(e.Value) is not null).OrderBy(e => order(e.Value)).ThenBy(e => e.Key, StringComparer.Ordinal).Select(e => e.Key)];

    static IReadOnlyDictionary<string, T> Entries<T>(VirtualFileSystem data, string folder, bool strict, Func<T, int> order, NameRule? names = null) where T : class
    {
        var entries = new List<(string Name, T Value)>();
        foreach (var path in data.List(folder))
        {
            if ((names ?? NameRule.Plain).NameOf(folder, path) is not { } name)
                continue;
            if (strict)
                entries.Add((name, data.Load<T>(path)));
            else if (Entry<T>(data, path) is { } value)
                entries.Add((name, value));
        }
        var ordered = new OrderedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var (name, value) in entries.OrderBy(e => order(e.Value)).ThenBy(e => e.Name, StringComparer.Ordinal))
            ordered.Add(name, value);
        return ordered;
    }

    static T? Entry<T>(VirtualFileSystem data, string path) where T : class
    {
        try
        {
            return data.IsRecord(path) ? data.Load<T>(path) : null;
        }
        catch (DataFileException)
        {
            return null;
        }
    }
}
