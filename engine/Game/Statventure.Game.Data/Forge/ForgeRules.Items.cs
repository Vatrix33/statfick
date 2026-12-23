using static Statventure.Game.Data.Actors.JsNumbers;

namespace Statventure.Game.Data.Forge;

// The built items (FE 616–661, 722–734, 780–789, 1065–1081, 1510–1514, 1516–1545, 1566–1574), as GM3-P54 shapes them:
// each with its own spell effects in the forge's form and its masterwork by key, no effect list.
public sealed partial class ForgeRules
{
    // FE's natural weapons' bonuses and curve (1522–1530; constants, Q9).
    static readonly ForgeBonus NaturalUncommon = new() { FinalPct = 5, BasePowerPct = 5, PrimaryPct = 8, SecondaryPct = 8, Hit = 15, Crit = 3, Pierce = 6 };
    static readonly ForgeBonus NaturalMasterwork = new() { FinalPct = 18, BasePowerPct = 5, PrimaryPct = 8, SecondaryPct = 9, Hit = 17, Crit = 17, Pierce = 20 };
    static readonly (double Power1, double Power100, double Primary1, double Primary100, double Secondary1, double Secondary100) NaturalCurve = (12, 130, 0.3, 1.5, 0.1, 0.6);

    /// <summary>
    /// FE's <c>item</c> (619–627) without its cache: the item an id names, in the old order: a rune item
    /// (<c>rune-&lt;id&gt;</c>), a masterwork's template (<c>masterwork-&lt;key&gt;</c>), a placeholder (<c>forge-…</c>), a forged
    /// piece (its id kept as given); none for any other id.
    /// </summary>
    /// <exception cref="ForgeRulesException">An id the old forge decodes but throws on (<see cref="Decode"/>, <see cref="Totals"/>).</exception>
    public ForgeItem? Item(string? id)
    {
        if (RuneOfItem(id) is { } runeId)
            return BuildRuneItem(runeId);
        if (MasterworkTemplateKey(id) is { } key)
            return BuildMasterworkTemplate(key);
        if (IsTemplateId(id))
            return BuildTemplateItem(id!);
        return Decode(id) is { } spec ? BuildItem(spec, id) : null;
    }

    /// <summary>
    /// FE's <c>buildItem</c> (628–661): the item of a spec (its id <see cref="Encode"/>'s unless given). Armour by
    /// <see cref="BuildArmorItem"/>; a staff or wand by its own rule, a caster masterwork under its own name (and, one that
    /// attacks as another weapon, with that weapon's power, hands, crit and scalings at the level); a weapon from its
    /// <see cref="Stats"/>, its own effect its spell cost.
    /// </summary>
    public ForgeItem BuildItem(ForgeSpec spec, string? id = null)
    {
        id ??= Encode(spec);
        if (IsArmorSpec(spec))
            return BuildArmorItem(spec, id);
        var weapon = Weapons[spec.Type];
        var masterwork = string.IsNullOrEmpty(spec.Masterwork) ? null : Masterworks.GetValueOrDefault(spec.Masterwork);
        if (weapon.Caster is not null)
        {
            var item = BuildCasterItem(spec, id);
            if (masterwork is null)
                return item;
            var tierName = Tiers[spec.Parts[0]!.Tier ?? 0].Name;
            item = item with
            {
                Name = $"{tierName} {masterwork.Name}", Rarity = "masterwork", Masterwork = spec.Masterwork,
                Description = $"A masterwork {Lower(weapon.Name)} with a {tierName} {Stones[spec.Parts[0]!.Material].Name} {weapon.Caster} by {ByName(spec.Parts[0]!.Maker)}. {masterwork.Story}",
                PriceSilver = Math.Max(item.PriceSilver, Round(RarityPrice["masterwork"] * (1 + (ClampLevel(spec.Level) - 1) * 0.01) / 10) * 10),
                ShopAvailable = false, Forged = item.Forged! with { MasterworkName = masterwork.Name },
            };
            // One that doesn't name a weapon of parts and its two scalings keeps its own attacks (the check tells the modder).
            if (masterwork.AttacksAs is { Scaling.Count: 2 } attacks && Weapons.TryGetValue(attacks.Type, out var melee) && melee.Secondary is { } meleeSecondary)
            {
                var t = LevelCurve(spec.Level);
                item = item with
                {
                    BasePower = Math.Max(1, Round(Lerp(melee.PowerAtLevel1, melee.PowerAtLevel100, t))), Handed = melee.Handed,
                    Primary = Component(attacks.Scaling[0], Lerp(melee.Primary.AtLevel1, melee.Primary.AtLevel100, t)),
                    Secondary = Component(attacks.Scaling[1], Lerp(meleeSecondary.AtLevel1, meleeSecondary.AtLevel100, t)),
                    CritBase = melee.CritBase, CritDamage = melee.CritDamage, Element = string.IsNullOrEmpty(attacks.Element) ? item.Element : attacks.Element,
                    AttacksAs = attacks.Type,
                };
            }
            return item;
        }
        var derived = Stats(spec);
        var mainMaterial = Materials[spec.Parts[0]!.Material];
        return new ForgeWeaponItem
        {
            Id = id, Category = "weapon", Name = Name(spec, derived.Totals), Rarity = masterwork?.Exotic == true ? "exotic" : mainMaterial.Rarity, Description = Description(spec),
            Type = weapon.Ranged ? "ranged" : "meele", Handed = weapon.Handed, BasePower = derived.BasePower, Primary = derived.Primary, Secondary = derived.Secondary,
            MinimumStrength = 0, Masterwork = masterwork is null ? null : spec.Masterwork,
            OwnEffects = derived.SpellCost > 0 ? [new ForgeCasterEffect { Stat = "cost", Amount = derived.SpellCost }] : [],
            PriceSilver = Price(spec, derived.Totals),
            CatalogueAvailable = false, ShopAvailable = masterwork is not null ? masterwork.ShopOffer is not null : !LootOnly(spec.Parts[0]!.Maker) && string.IsNullOrEmpty(weapon.OnlyMaker),
            PlayerSellable = true, Droppable = true, AutomaticDrop = true, ShopOffer = masterwork?.ShopOffer,
            Element = derived.Element, ElementShare = derived.ElementShare, HitBonus = derived.HitBonus, CritBonus = derived.CritBonus, ArmorPierce = derived.ArmorPierce,
            FinalPowerPercent = derived.FinalPowerPercent, IsBow = weapon.Ranged, UnarmedBonuses = weapon.UnarmedBonuses,
            TwoHandedPrimaryBonus = OrZero(weapon.TwoHandedPrimaryBonus ?? 0), CritBase = weapon.CritBase, CritDamage = weapon.CritDamage,
            Forged = new ForgeWeaponForged(spec, weapon.Name, spec.Parts[0]!.Maker, derived.Totals, masterwork?.Name, null, null, null),
        };
    }

    /// <summary>
    /// FE's <c>buildCasterItem</c> (722–734): a staff's or wand's item: rarity its handle's, its fixed melee power and
    /// primary ratio (Level 1's), no secondary, its spell effects merged as its own (GM3-P54), sold in shops unless its jewel's or
    /// gem's maker is found only as loot.
    /// </summary>
    ForgeWeaponItem BuildCasterItem(ForgeSpec spec, string id)
    {
        var weapon = Weapons[spec.Type];
        var handle = Materials[spec.Parts[1]!.Material];
        var main = spec.Parts[0]!;
        return new ForgeWeaponItem
        {
            Id = id, Category = "weapon", Name = CasterName(spec), Rarity = handle.Rarity, Description = CasterDescription(spec),
            Type = weapon.ItemType ?? "", Handed = weapon.Handed, BasePower = weapon.PowerAtLevel1, Primary = Component(weapon.Primary.Stat, weapon.Primary.AtLevel1),
            Secondary = new ForgeComponent(0, "N", null, None: true), MinimumStrength = 0,
            OwnEffects = MergeSpellEffects(CasterEffects(spec).Select(e => e.Effect)), PriceSilver = CasterPrice(spec),
            CatalogueAvailable = false, ShopAvailable = !LootOnly(main.Maker), PlayerSellable = true, Droppable = true, AutomaticDrop = true,
            ElementShare = null, HitBonus = 0, CritBonus = 0, ArmorPierce = 0, FinalPowerPercent = 0, IsBow = false, UnarmedBonuses = false, TwoHandedPrimaryBonus = 0,
            CritBase = weapon.CritBase, CritDamage = weapon.CritDamage,
            Forged = new ForgeWeaponForged(spec, weapon.KindName ?? "", main.Maker, null, null, weapon.Caster, Tiers[main.Tier ?? 0].Name, main.Maker == Vampiric),
        };
    }

    /// <summary>
    /// FE's <c>buildArmorItem</c> (1065–1081): armour's item: rarity its main material's (an Exotic's "exotic"), armour by the
    /// level curve with a masterwork's bonus % (at least 1), its scaling (a scaling rune's stat), its bonuses, the
    /// masterwork's resistances added after its own, its spell cost as its own effect (GM3-P54).
    /// </summary>
    public ForgeArmorItem BuildArmorItem(ForgeSpec spec, string? id = null)
    {
        id ??= Encode(spec);
        var armor = Armors[spec.Type];
        var sum = ArmorTotals(spec);
        var t = LevelCurve(spec.Level);
        var main = spec.Parts[0]!;
        var masterwork = string.IsNullOrEmpty(spec.Masterwork) ? null : Masterworks.GetValueOrDefault(spec.Masterwork);
        IReadOnlyDictionary<string, double> resistances = sum.Resist;
        if (masterwork?.Resist is { } extra)
            resistances = Ordered(Distinct(sum.Resist.Keys.Concat(extra.Keys)).Select(element => (element, sum.Resist.GetValueOrDefault(element) + extra.GetValueOrDefault(element))));
        return new ForgeArmorItem
        {
            Id = id, Category = "armor", Name = ArmorName(spec, sum), Rarity = masterwork?.Exotic == true ? "exotic" : Materials[main.Material].Rarity,
            Description = ArmorDescription(spec), Type = armor.Category,
            ArmorValue = Math.Max(1, Round(Lerp(armor.ArmorAtLevel1, armor.ArmorAtLevel100, t) * (1 + OrZero(masterwork?.ArmorBonusPercent ?? 0) / 100))), EvasionDebuff = 0,
            Scaling = Component(string.IsNullOrEmpty(sum.ScalingStat) ? armor.Scaling.Stat : sum.ScalingStat,Lerp(armor.Scaling.AtLevel1, armor.Scaling.AtLevel100, t)),
            OwnEffects = sum.SpellCost > 0 ? [new ForgeCasterEffect { Stat = "cost", Amount = sum.SpellCost }] : [],
            PriceSilver = ArmorPrice(spec, sum),
            CatalogueAvailable = false, ShopAvailable = masterwork is not null ? masterwork.ShopOffer is not null : !LootOnly(main.Maker),
            PlayerSellable = true, Droppable = true, AutomaticDrop = true, ShopOffer = masterwork?.ShopOffer, SoldAt = string.IsNullOrEmpty(masterwork?.SoldAt) ? null : masterwork.SoldAt,
            Masterwork = masterwork is null ? null : spec.Masterwork,
            ArmorPercent = sum.ArmorPct, EvasionPercent = armor.EvasionPercent, EvasionFlat = sum.Evasion, HpPercent = sum.HpPct, Resistances = resistances,
            Thorns = sum.Thorns, Lifesteal = sum.Lifesteal, CritDefense = sum.CritDefense, ArmorTotalPercent = sum.TotalArmorPct,
            Forged = new ForgeArmorForged(spec, armor.Name, armor.Category, main.Maker, main.Maker == Vampiric, sum),
        };
    }

    /// <summary>FE's <c>buildRuneItem</c> (780–789): a rune as an item: its texts on a weapon and on armour, its prices; sold by players, never dropped.</summary>
    public ForgeRuneItem BuildRuneItem(string runeId)
    {
        var rune = Runes[runeId];
        return new ForgeRuneItem
        {
            Id = RuneItemId(runeId)!, Category = "rune", Type = "rune", Name = rune.Name, Rarity = rune.Rarity, Rune = runeId, RuneGroup = rune.Group,
            KindName = RuneGroupNames.GetValueOrDefault(rune.Group) ?? "Empowering rune", WeaponText = RuneText(runeId), ArmorText = ArmorRuneText(runeId),
            Description = $"A carved {(rune.Group == "element" ? "elemental " : "")}rune, ready for a runecarver to fit into a forged weapon or piece of armor.",
            PriceSilver = RunePriceOf(runeId), FitPrice = RuneFitPrice(runeId), RemovalPrice = RuneRemovalPrice(runeId),
            CatalogueAvailable = false, ShopAvailable = false, PlayerSellable = true, Droppable = false, AutomaticDrop = false,
        };
    }

    /// <summary>
    /// FE's <c>buildMasterworkTemplate</c> (1510–1514): the item a drop table or shop names a masterwork by: a sample forged at
    /// Level 50 with every draw 0.5, under the masterwork's name, never in shops, no forged details, no effects of its own
    /// (the masterwork's are all its <c>effect</c> list), described as forged to the level of whoever finds (or buys) it.
    /// </summary>
    /// <exception cref="ForgeRulesException">No piece of it can be forged that its id gives back, which only a mod's data can do.</exception>
    public ForgeItem BuildMasterworkTemplate(string key)
    {
        var def = Masterworks[key];
        var kindName = Weapons.TryGetValue(def.Type, out var weapon) ? weapon.Name : Armors[def.Type].Name;
        var sample = BuildItem(Decode(Encode(GenerateMasterwork(key, 50, () => 0.5)!)) ?? throw new ForgeRulesException($"no piece of {key} can be forged"));
        var description = $"{UniqueNoun(def)} {Lower(kindName)} whose {Materials[UniqueMaterial(def)].Name} is forged to the level of whoever "
            + $"{(string.IsNullOrEmpty(def.SoldAt) ? "finds" : "buys")} it. {def.Story}";
        ForgeItem template = sample switch
        {
            ForgeWeaponItem w => w with { Forged = null },
            ForgeArmorItem a => a with { Forged = null },
            _ => sample,
        };
        return template with
        {
            Id = MasterworkTemplateId(key)!, Name = def.Name, MasterworkTemplate = key, CatalogueAvailable = false, ShopAvailable = false, OwnEffects = [],
            Description = description,
        };
    }

    /// <summary>
    /// FE's <c>buildTemplateItem</c> (1566–1574): a placeholder's item: "Forged &lt;first type&gt;", its rarity (common by
    /// default), the types, rarity and element it is forged as; a weapon's type, hands and scalings at 0 power, armour's
    /// category, armour and scaling at 0. None for an id that isn't a placeholder's.
    /// </summary>
    public ForgePlaceholderItem? BuildTemplateItem(string id)
    {
        if (TemplateSpec(id) is not { } spec)
            return null;
        var item = new ForgePlaceholderItem
        {
            Id = id, Category = spec.Category, Rarity = spec.Rarity ?? "common", ForgedAs = spec.Types, ForgedRarity = spec.Rarity, ForgedElement = spec.Element,
            Description = "A placeholder for gear that is forged when its bearer appears.", PriceSilver = 0,
            CatalogueAvailable = false, ShopAvailable = false, PlayerSellable = false, Droppable = false, AutomaticDrop = false,
        };
        if (spec.Category == "armor")
        {
            var armor = Armors[spec.Types[0]];
            return item with { Name = "Forged " + armor.Name, Type = armor.Category, ArmorValue = 0, EvasionDebuff = 0, Scaling = Component(armor.Scaling.Stat, 0) };
        }
        var weapon = Weapons[spec.Types[0]];
        return item with
        {
            Name = "Forged " + weapon.Name, Type = weapon.Caster is not null ? weapon.ItemType ?? "" : weapon.Ranged ? "ranged" : "meele", Handed = spec.Handed, BasePower = 0,
            Primary = Component(weapon.Primary.Stat, 0), Secondary = Component("strength", 0),
        };
    }

    /// <summary>
    /// FE's <c>naturalWeapon</c> (1531–1545): a beast's natural weapon at its level (or its own fixed one): a greatsword's
    /// curve with the average part bonuses of uncommon two-handed weapons (a masterwork one's: Level 100 masterworks'). None
    /// for a kind the data hasn't.
    /// </summary>
    public ForgeNaturalWeaponItem? NaturalWeapon(string kind, double level = 1)
    {
        if (!_tables.NaturalWeapons.TryGetValue(kind, out var def))
            return null;
        var value = ClampLevel(def.Level is { } fixedLevel && fixedLevel != 0 ? fixedLevel : level);
        var t = LevelCurve(value);
        var bonus = def.Masterwork ? NaturalMasterwork : NaturalUncommon;
        var (power1, power100, primary1, primary100, secondary1, secondary100) = NaturalCurve;
        return new ForgeNaturalWeaponItem
        {
            Id = "natural-" + kind, Natural = kind, Category = "weapon", Name = def.Name, Description = def.Description, Rarity = def.Masterwork ? "masterwork" : "uncommon",
            Type = "meele", Handed = 2, Level = value, MinimumStrength = 0,
            BasePower = Math.Max(1, Round(Lerp(power1, power100, t) * (1 + Value(bonus.BasePowerPct) / 100))),
            Primary = Component(def.Primary, Lerp(primary1, primary100, t) * (1 + Value(bonus.PrimaryPct) / 100)),
            Secondary = Component(def.Secondary, Lerp(secondary1, secondary100, t) * (1 + Value(bonus.SecondaryPct) / 100)),
            FinalPowerPercent = Value(bonus.FinalPct), HitBonus = Value(bonus.Hit), CritBonus = Value(bonus.Crit), ArmorPierce = Value(bonus.Pierce),
            CritBase = def.CritBase, CritDamage = def.CritDamage, PriceSilver = 0,
            CatalogueAvailable = false, ShopAvailable = false, PlayerSellable = false, Droppable = false, AutomaticDrop = false,
        };
    }
}
