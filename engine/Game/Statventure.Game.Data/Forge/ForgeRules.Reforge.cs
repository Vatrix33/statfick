namespace Statventure.Game.Data.Forge;

// Reforging (GM6 step A5; FE 1787–1873, the user's R2–R6 and R16 of port task 3): which anvil takes a piece, the parts that
// may take the place of its second and third, what they cost and the new piece. The anvil itself is Shops/Anvil.cs.
public sealed partial class ForgeRules
{
    /// <summary>A changed part costs its rarity's part price this many times (FE's <c>REFORGE_COST_TIMES</c>).</summary>
    public const double ReforgeCostTimes = 3;

    /// <summary>The highest natural rarity's index: legendary.</summary>
    const int TopNaturalRarity = 4;

    /// <summary>The highest rarity of a handle under a jewel or gem of tier 1–3 (FE's <c>TIER_HANDLE_CAP</c>): Lesser uncommon, Regular epic, Greater legendary.</summary>
    static readonly int[] TierHandleCap = [0, 1, 3, 4];

    /// <summary>FE's <c>reforgeKind</c>: what a piece is to an anvil, or none for what isn't forged.</summary>
    public ReforgeKind? ReforgeKindOf(ForgeSpec? spec) =>
        spec is null ? null
        : IsArmorSpec(spec) ? Armors[spec.Type].Category == "clothing" ? ReforgeKind.Clothing : ReforgeKind.Armor
        : IsCasterSpec(spec) ? ReforgeKind.Caster : ReforgeKind.Weapon;

    /// <summary>
    /// FE's <c>reforgeReason</c>: why this anvil can't take the piece, the first reason that holds; "" when it can. A masterwork
    /// or Exotic of any kind is Hearth Home's alone; a weapon only one maker makes (the club) goes on no anvil.
    /// </summary>
    public string ReforgeReason(ForgeSpec? spec, ForgeAnvil? anvil)
    {
        if (ReforgeKindOf(spec) is not { } kind)
            return "This piece can't be reforged.";
        if (anvil is null)
            return "No anvil here.";
        if (!string.IsNullOrEmpty(spec!.Masterwork))
            return anvil == ForgeAnvil.Hearth ? "" : "Only Hearth Home reforges masterworks.";
        if (kind == ReforgeKind.Weapon && !string.IsNullOrEmpty(Weapons[spec.Type].OnlyMaker))
            return "No smith makes parts for this weapon.";
        return (anvil, kind) switch
        {
            (ForgeAnvil.Tailor, ReforgeKind.Clothing) or (ForgeAnvil.Institute, ReforgeKind.Caster) => "",
            (ForgeAnvil.Tailor, _) => "The Tailor reforges clothing only.",
            (ForgeAnvil.Institute, _) => "The Institute reforges staffs and wands only.",
            (_, ReforgeKind.Clothing) => "Clothing is reforged at a Tailor.",
            (_, ReforgeKind.Caster) => "Staffs and wands are reforged at the Institute of Magic.",
            _ => "",
        };
    }

    /// <summary>
    /// FE's <c>reforgeOptions</c>: the parts that may take the place of part <paramref name="index"/> (1 or 2), the current one
    /// among them unless no anvil makes it (Vampiric's, that of a maker found only as loot); none where the piece has no such part.
    /// A weapon's or armour's: every natural part by rarity up to the main part's, a masterwork's in its own metal after them. A
    /// staff's or wand's handle: up to what its jewel's or gem's tier carries, a masterwork's of any material; its inscription: every
    /// ink by every maker.
    /// </summary>
    /// <param name="rarityAbove">How many rarities above the main part's the others may be (a Mastersmith's 1, GM8), never past legendary. A tier's handles stay as they are.</param>
    public IReadOnlyList<ForgePartOption> ReforgeOptions(ForgeSpec spec, int index, int rarityAbove = 0)
    {
        if (index is not (1 or 2) || spec.Parts[index] is not { } current)
            return [];
        var masterwork = string.IsNullOrEmpty(spec.Masterwork) ? null : Masterworks[spec.Masterwork];
        if (IsCasterSpec(spec))
            return index == 2
                ? [.. from ink in InkIds from maker in CasterMakers("inscription", allowVampiric: false, allowLootOnly: false) select new ForgePartOption(maker, ink)]
                : [.. from id in HandleIds
                      where Materials[id].Natural ? RarityIndex(Materials[id].Rarity) <= TierHandleCap[spec.Parts[0]!.Tier!.Value] : masterwork is not null
                      from maker in Materials[id].Handle!.Makers
                      where Makes(maker, "handle") && !Makers[maker].Caster!.Restricted && !LootOnly(maker)
                      select new ForgePartOption(maker, id)];
        var rarities = Enumerable.Range(0, Math.Min(TopNaturalRarity, RarityIndex(Materials[spec.Parts[0]!.Material].Rarity) + rarityAbove) + 1);
        if (!IsArmorSpec(spec))
            return [.. rarities.SelectMany(rarity => PartOptions(current.Shape, rarity, allowLootOnly: false)),
                .. masterwork is null ? [] : MasterworkMakers(current.Shape).Select(maker => new ForgePartOption(maker, UniqueMaterial(masterwork)))];
        var category = Armors[spec.Type].Category;
        return [.. rarities.SelectMany(rarity => ArmorPartOptions(current.Shape, category, rarity)),
            .. masterwork is null ? [] : ArmorMasterworkMakers(category).Select(maker => new ForgePartOption(maker, Mythilium))];
    }

    static bool SamePart(ForgePart part, ForgePartOption option) => part.Maker == option.Maker && part.Material == option.Material;

    /// <summary>
    /// What changing one part costs in Silver, 0 when it stays: three times its rarity's part price; an inscription, which has no
    /// rarity, that of the handle beside it, the new one if that changes too (R16). A carried material will make its part
    /// cheaper here (GM16).
    /// </summary>
    public double ReforgePartCost(ForgeSpec spec, ReforgeParts parts, int index)
    {
        if (spec.Parts[index] is not { } old || parts[index] is not { } part || SamePart(old, part))
            return 0;
        var material = IsCasterSpec(spec) && index == 2 ? parts[1]?.Material ?? spec.Parts[1]!.Material : part.Material;
        return ReforgeCostTimes * PriceOf(RarityPrice, Materials[material].Rarity);
    }

    /// <summary>FE's <c>reforgeCost</c>: what changing the piece's parts to these costs in Silver, before any discount.</summary>
    public double ReforgeCost(ForgeSpec spec, ReforgeParts parts) => ReforgePartCost(spec, parts, 1) + ReforgePartCost(spec, parts, 2);

    /// <summary>
    /// FE's <c>reforge</c>: the piece with these parts, its main part, level, slots and runes kept, or why not. FE's check that
    /// the new id can be read asks more here: that it gives back these very parts. Two mods that each hold by themselves can
    /// bring one code twice, and the id then names the other's part, or none.
    /// </summary>
    public ForgeReforge Reforge(ForgeSpec? spec, ReforgeParts parts, ForgeAnvil? anvil, int rarityAbove = 0)
    {
        if (ReforgeReason(spec, anvil) is { Length: > 0 } reason)
            return new(null, 0, false, reason);
        ForgePart?[] next = [.. spec!.Parts];
        foreach (var index in (ReadOnlySpan<int>)[1, 2])
        {
            if (next[index] is not { } old || parts[index] is not { } part || SamePart(old, part))
                continue;
            if (!ReforgeOptions(spec, index, rarityAbove).Contains(part))
                return new(null, 0, false, "That part can't go on this piece.");
            next[index] = old with { Maker = part.Maker, Material = part.Material };
        }
        var id = Encode(spec with { Parts = next });
        if (Decode(id)?.Parts.SequenceEqual(next) != true)
            return new(null, 0, false, "That part can't go on this piece.");
        return new(id, ReforgeCost(spec, parts), id != Encode(spec), "");
    }
}
