namespace Statventure.Game.Data.Forge;

// The parts (FE 324–359, 393–395, 908–932): which (maker, material) pairs make a shape at a rarity, and picking one.
public sealed partial class ForgeRules
{
    /// <summary>The rules a part is picked by (FE's <c>rules</c> objects): Outlaw allowed, one maker only, a fixed rarity, the main part's maker weighted 1.5.</summary>
    readonly record struct PartRules(bool AllowOutlaw = true, string? OnlyMaker = null, int? RarityIndex = null, string? PreferMaker = null);

    /// <summary>The armour parts' rules (FE's <c>armorPartOptions</c> defaults: no Outlaw, no Vampiric).</summary>
    readonly record struct ArmorPartRules(bool AllowOutlaw = false, bool AllowVampiric = false, string? OnlyMaker = null, int? RarityIndex = null, string? PreferMaker = null);

    /// <summary>A weapon shape's role (FE's <c>shapeRole</c>), or none for a shape the data hasn't.</summary>
    public string? ShapeRole(string shapeId) => Shapes.TryGetValue(shapeId, out var shape) ? shape.Role : null;

    /// <summary>FE's <c>materialFits</c> (326): the material's weapon side takes the shape's role (or its second role).</summary>
    bool MaterialFits(string materialId, string shapeId) =>
        Materials.TryGetValue(materialId, out var material) && material.Weapon is { } weapon && Shapes.TryGetValue(shapeId, out var shape)
        && (weapon.Roles.Contains(shape.Role) || shape.AlsoRole is { } also && weapon.Roles.Contains(also));

    /// <summary>FE's <c>makerFits</c> (330): the maker makes the shape's role (or its second role).</summary>
    public bool MakerFits(string? makerId, string? shapeId) =>
        makerId is not null && shapeId is not null && Makers.TryGetValue(makerId, out var maker) && Shapes.TryGetValue(shapeId, out var shape)
        && (maker.Roles.Contains(shape.Role) || shape.AlsoRole is { } also && maker.Roles.Contains(also));

    /// <summary>
    /// FE's <c>partOptions</c> (335–345): every (maker, material) pair that makes this shape at this rarity, the natural
    /// weapon materials in their order, each with its makers in its order; Outlaw only when allowed, only the one maker when given.
    /// </summary>
    public IReadOnlyList<ForgePartOption> PartOptions(string shapeId, int rarityIndex, bool allowOutlaw = true, string? onlyMaker = null)
    {
        var options = new List<ForgePartOption>();
        foreach (var id in WeaponMaterialIds)
        {
            var material = Materials[id];
            if (!material.Natural || RarityIndex(material.Rarity) != rarityIndex || !MaterialFits(id, shapeId))
                continue;
            foreach (var makerId in material.Weapon!.Makers)
            {
                if (!MakerFits(makerId, shapeId) || makerId == Outlaw && !allowOutlaw || !string.IsNullOrEmpty(onlyMaker) && makerId != onlyMaker)
                    continue;
                options.Add(new(makerId, id));
            }
        }
        return options;
    }

    /// <summary>
    /// FE's <c>pickPart</c> (346–359): the rarity rolled by level up to <paramref name="maxIndex"/> (or the fixed one), falling
    /// back to the next lower rarity the shape is made in, then upward; a maker among those who make it (the main part's
    /// weighted 1.5), then one of its options. None when no rarity has an option.
    /// </summary>
    ForgePart? PickPart(string shapeId, double level, int maxIndex, PartRules rules, Func<double> random)
    {
        var first = rules.RarityIndex ?? RollRarity(level, maxIndex, random);
        foreach (var rarityIndex in FallbackOrder(first, maxIndex))
        {
            var options = PartOptions(shapeId, rarityIndex, rules.AllowOutlaw, rules.OnlyMaker);
            if (options.Count == 0)
                continue;
            var maker = Preferred(Distinct(options.Select(o => o.Maker)), rules.PreferMaker, random);
            var chosen = Pick([.. options.Where(o => o.Maker == maker).Select(o => o.Material)], random)!;
            return new ForgePart(shapeId, maker, chosen);
        }
        return null;
    }

    /// <summary>One of <paramref name="makers"/>, <paramref name="preferred"/> weighted 1.5 and the others 1 (FE 355, 404, 1420).</summary>
    static string Preferred(IReadOnlyList<string> makers, string? preferred, Func<double> random) =>
        makers[WeightedIndex([.. makers.Select(id => id == preferred ? 1.5 : 1)], random)];

    /// <summary>The ids in their first order, each once (FE's <c>[...new Set(…)]</c>).</summary>
    static List<string> Distinct(IEnumerable<string> ids)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return [.. ids.Where(seen.Add)];
    }

    /// <summary>
    /// FE's <c>armorPartOptions</c> (908–920): every (maker, material) pair for an armour role of a category at a rarity: the
    /// natural armour materials of the role's kinds in their order, each with the category's makers in theirs; Outlaw only
    /// when allowed and never on a fine material, a crude material only by Outlaw; Vampiric only when allowed.
    /// </summary>
    public IReadOnlyList<ForgePartOption> ArmorPartOptions(string role, string category, int rarityIndex, bool allowOutlaw = false, bool allowVampiric = false, string? onlyMaker = null)
    {
        var kinds = ArmorParts[role].Kinds;
        var options = new List<ForgePartOption>();
        foreach (var id in ArmorMaterialIds)
        {
            var material = Materials[id];
            var armor = material.Armor!;
            if (!material.Natural || RarityIndex(material.Rarity) != rarityIndex || !kinds.Contains(armor.Kind))
                continue;
            foreach (var makerId in ArmorMakerIds)
            {
                var maker = Makers[makerId].Armor!;
                if (!maker.Categories.Contains(category) || !string.IsNullOrEmpty(onlyMaker) && makerId != onlyMaker)
                    continue;
                if (makerId == Outlaw ? !allowOutlaw || armor.NoOutlaw : armor.OnlyOutlaw)
                    continue;
                if (maker.Restricted && !allowVampiric)
                    continue;
                options.Add(new(makerId, id));
            }
        }
        return options;
    }

    /// <summary>FE's <c>pickArmorPart</c> (921–932): <see cref="PickPart"/> for an armour role.</summary>
    ForgePart? PickArmorPart(string role, string category, double level, int maxIndex, ArmorPartRules rules, Func<double> random)
    {
        var first = rules.RarityIndex ?? RollRarity(level, maxIndex, random);
        foreach (var rarityIndex in FallbackOrder(first, maxIndex))
        {
            var options = ArmorPartOptions(role, category, rarityIndex, rules.AllowOutlaw, rules.AllowVampiric, rules.OnlyMaker);
            if (options.Count == 0)
                continue;
            var maker = Preferred(Distinct(options.Select(o => o.Maker)), rules.PreferMaker, random);
            var chosen = Pick([.. options.Where(o => o.Maker == maker).Select(o => o.Material)], random)!;
            return new ForgePart(role, maker, chosen);
        }
        return null;
    }

    /// <summary>FE's <c>casterMakers</c> (393–395): the makers of a staff's or wand's part, in their order; Vampiric only when allowed.</summary>
    public IReadOnlyList<string> CasterMakers(string role, bool allowVampiric = true) =>
        [.. CasterMakerIds.Where(id => Makers[id].Caster is { } caster && caster.Parts.Contains(role) && (allowVampiric || !caster.Restricted))];

    /// <summary>Whether the maker makes this staff or wand part (FE's <c>makes</c>, 446).</summary>
    bool Makes(string? makerId, string? role) =>
        makerId is not null && role is not null && Makers.TryGetValue(makerId, out var maker) && maker.Caster is { } caster && caster.Parts.Contains(role);

    /// <summary>FE's <c>masterworkMakers</c> (1392): every maker of the shape but Outlaw.</summary>
    IReadOnlyList<string> MasterworkMakers(string shapeId) => [.. MakerIds.Where(id => id != Outlaw && MakerFits(id, shapeId))];

    /// <summary>FE's <c>armorMasterworkMakers</c> (1394): the category's makers but Outlaw and the restricted.</summary>
    IReadOnlyList<string> ArmorMasterworkMakers(string category) =>
        [.. ArmorMakerIds.Where(id => id != Outlaw && Makers[id].Armor is { } armor && !armor.Restricted && armor.Categories.Contains(category))];
}
