using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using static Statventure.Game.Data.Effects.JsValues;

namespace Statventure.Game.Data.Items;

/// <summary>A row of an item's stats (the old <c>{ label, value, title }</c>): its title none where the old one was absent or empty.</summary>
public sealed record ItemStatRow(string Label, string Value, string? Title = null);

// The texts (app.js 3686–3780, 3929–4034, 4431–4438): the labels of an item's kind, category and rarity, Limitless's mark,
// its description with its power, its price and where it is sold, the crit chance's title and the crit damage, and the
// details' stat rows. The words are the old functions' own (GM3-P35); "−" is U+2212 as there.
public sealed partial class ItemRules
{
    const string Minus = "−";

    /// <summary>
    /// The settlement's name of a shop offer by region and settlement (the old <c>WorldRules.settlementsForRegion</c>), or none:
    /// the world's settlements come with its milestone; until then <see cref="ForgedAvailability"/> names no place.
    /// </summary>
    public Func<string, string, string?>? SettlementName { get; init; }

    /// <summary>The classes' names by id the effects' labels name (GM8's class catalogue; until then none, and a label shows the id, as step 8's).</summary>
    public IReadOnlyDictionary<string, string> ClassNames { get; init; } = new Dictionary<string, string>();

    /// <summary>The names <see cref="EffectLabel"/> gives the old <c>artifactEffectLabel</c>: the races' (from <paramref name="context"/>), the classes', the forge's spell texts (GM3-P54).</summary>
    public EffectLabelNames LabelNames(SheetContext context) => new()
    {
        Races = context.Races.ToDictionary(race => race.Key, race => race.Value.Name, StringComparer.Ordinal),
        Classes = ClassNames,
        SpellEffectText = SpellEffectText,
    };

    /// <summary>The old <c>artifactEffectLabel</c> (step 8's <see cref="EffectLabels"/>) with the forge's branch for a spell cost or power with categories or an excluded element.</summary>
    public string EffectLabel(Effect effect, SheetContext context) => EffectLabels.Label(effect, LabelNames(context));

    /// <summary>The old <c>itemTypeLabel</c> (3735–3738).</summary>
    public static string ItemTypeLabel(string type) => EffectLabels.ItemTypeLabel(type);

    /// <summary>
    /// The old <c>itemKindLabel</c> (3741–3743): a forged piece's type name, a rune's kind, else its type's label; a consumable's is
    /// what it is used as (GM6-65; the old rows said "Consumable · Consumable").
    /// </summary>
    public static string ItemKindLabel(GameItem item) => item.Forge switch
    {
        ForgeWeaponItem { Forged: { } forged } => forged.TypeName,
        ForgeArmorItem { Forged: { } forged } => forged.TypeName,
        ForgeRuneItem rune when item.Category == "rune" => rune.KindName,
        _ => item.Consumable is { } consumable ? ConsumableKind(consumable) : ItemTypeLabel(item.Type),
    };

    /// <summary>The old <c>itemCategoryLabel</c> (3745–3751).</summary>
    public static string ItemCategoryLabel(string category) => category switch
    {
        "consumable" => "Consumable",
        "ingredient" => "Ingredient",
        "key-item" => "Key Item",
        "rune" => "Rune",
        "weapon" => "Weapon",
        "artifact" => "Artifact",
        _ => "Armor",
    };

    /// <summary>
    /// What a row of the pack, the catalogue and the shops calls an item: its category and its kind, or the one word both are ("Ingredient",
    /// "Artifact", "Key Item"; GM6-74: the old rows said it twice).
    /// </summary>
    public static IReadOnlyList<string> ItemWords(GameItem item)
    {
        var (category, kind) = (ItemCategoryLabel(item.Category), ItemKindLabel(item));
        return kind == category ? [category] : [category, kind];
    }

    /// <summary>
    /// What a consumable is called in the rows (GM6-65) and in its details (4501): what it is used as, "Potion", "Poison", "Trap", and
    /// Camping Supplies' "Supplies" (GM6-75: the old details called the last two "Consumable").
    /// </summary>
    public static string ConsumableKind(ItemConsumable consumable) => consumable.Use switch
    {
        ItemConsumable.Potion => "Potion",
        ItemConsumable.Poison => "Poison",
        ItemConsumable.Trap => "Trap",
        _ => "Supplies",
    };

    /// <summary>How a consumable is used, its details' first line (4497–4500), which begins with what it is called (GM6-78: the old one said "Consumable" of a trap, "Travel consumable" of Camping Supplies). Of a poison that takes Action Points, which a boss loses too, only its description says what is halved (GM5-194).</summary>
    public static string ConsumableUsage(ItemConsumable consumable) => consumable.Use switch
    {
        ItemConsumable.Camp => "Supplies · Used from the regional map",
        ItemConsumable.Poison => $"Poison · thrown at {(consumable.Effects.Any(e => e.Recipient == AppliedEffect.AllEnemies) ? "every enemy" : "an enemy")} · 1 AP in battle" + (consumable.Effects.Any(e => e.Effect is RootAp) ? "" : " · half strength on bosses"),
        ItemConsumable.Potion => "Potion · drink it or hand it to an ally · 1 AP in battle" + (consumable.OutsideBattle ? " · also outside battle, from your pack" : ""),
        _ => "Trap · 1 AP in battle",
    };

    /// <summary>The old <c>isMasterworkEquipment</c> (3754–3756): a masterwork weapon, armour or artifact.</summary>
    public static bool IsMasterworkEquipment(GameItem? item) => item is { Rarity: "masterwork", Category: "weapon" or "armor" or "artifact" };

    /// <summary>The old <c>isExoticEquipment</c> (3760–3762): an Exotic weapon or armour.</summary>
    public static bool IsExoticEquipment(GameItem? item) => item is { Rarity: "exotic", Category: "weapon" or "armor" };

    /// <summary>The old <c>itemRarityLabel</c> (3768–3770): the rarity with a capital.</summary>
    public static string ItemRarityLabel(string rarity) => EffectLabels.Capital(rarity);

    /// <summary>The old <c>limitlessNote</c>'s text (3766): "Level N required" for gear above Level 100 while Limitless is off, else none.</summary>
    public static string? LimitlessNote(GameItem? item, bool limitless) =>
        NeedsLimitless(item, limitless) ? $"Level {ToJsString(ItemLevel(item))} required" : null;

    /// <summary>The old <c>itemPurchasePriceLabel</c> (3776–3780): a shop offer's "N × &lt;item&gt;", else the price in coins.</summary>
    public string PurchasePriceLabel(GameItem item) => item.ShopOffer is { } offer
        ? $"{ToJsString(offer.CostQuantity)} × {(Get(offer.CostItemId)?.Name is { Length: > 0 } name ? name : offer.CostItemId)}"
        : ShopRules.FormatPrice(item.PriceSilver);

    /// <summary>What a shop pays for it, in words (the details' "Sell price": <c>formatPrice(salePrice(priceSilver))</c>).</summary>
    public static string SalePriceLabel(GameItem item) => ShopRules.FormatPrice(ShopRules.SalePrice(item.PriceSilver));

    /// <summary>
    /// The old <c>forgedAvailability</c> (4431–4438): a shop offer's price and its place's blacksmith; a masterwork's
    /// <c>soldAt</c> or "Found only (Masterwork)" ("Found only (Exotic, with Limitless on)" for an Exotic); else its price
    /// (" · Nocturne Keep only" for Vampiric work) or "Looted only (Outlaw)" with its main part's maker. <paramref name="price"/> is
    /// what it costs the hero, in words, where that is known (a shop's details, fault T 8); else its full price.
    /// </summary>
    public string ForgedAvailability(GameItem item, Func<string, string, string?>? settlementName = null, string? price = null)
    {
        if (item.ShopOffer is { } offer)
        {
            var place = (settlementName ?? SettlementName)?.Invoke(offer.RegionId, offer.SettlementId);
            return (price ?? PurchasePriceLabel(item)) + (place is not null ? " · " + place + " blacksmith" : "");
        }
        if (!string.IsNullOrEmpty(item.ForgedSpec?.Masterwork))
            return !string.IsNullOrEmpty(item.SoldAt) ? item.SoldAt : item.Rarity == "exotic" ? "Found only (Exotic, with Limitless on)" : "Found only (Masterwork)";
        var vampiric = item.Forge switch
        {
            ForgeWeaponItem { Forged: { } forged } => forged.Vampiric == true,
            ForgeArmorItem { Forged: { } forged } => forged.Vampiric,
            _ => false,
        };
        if (item.ShopAvailable)
            return (price ?? ShopRules.FormatPrice(item.PriceSilver)) + (vampiric ? " · Nocturne Keep only" : "");
        return $"Looted only ({(item.ForgedSpec?.Parts[0] is { } main ? Forge.Tables.Makers[main.Maker].Name : "Outlaw")})";
    }

    static readonly Regex StandaloneX = new(@"\bX\b", RegexOptions.ECMAScript | RegexOptions.CultureInvariant);

    /// <summary>The old <c>itemDescription</c> (3706–3708): "[X]" and a standalone X in the description as the item's power, floored.</summary>
    public string ItemDescription(GameItem item, ActorSheet sheet, SheetContext context, AttributeValues? values = null)
    {
        var power = ToJsString(Math.Floor(ItemPower(item, sheet, context, values)));
        return StandaloneX.Replace(item.Description.Replace("[X]", power), power);
    }

    /// <summary>
    /// The old <c>critChanceTitle</c> (3690–3697): "Crit Rating N (weapon +N, Luck +N, …). …", each nonzero source with its
    /// sign and <c>formatValue</c>.
    /// </summary>
    public string CritChanceTitle(GameItem item, ActorSheet sheet, SheetContext context, AttributeValues? values = null)
    {
        var rating = CritRatingOf(item, sheet, context, values);
        static string Part(string label, double value) => JsNumbers.OrZero(value) != 0 ? $"{label} {(value > 0 ? "+" : Minus)}{FormatValue(Math.Abs(value))}" : "";
        var parts = new[]
        {
            Part("weapon", rating.Base), Part("Luck", rating.Luck), Part("Luck-scaling weapon", rating.Affinity), Part("classes", rating.Classes),
            Part("artifacts", rating.Artifacts), Part("weapon parts and runes", rating.Equipment),
        }.Where(part => part.Length > 0);
        return $"Crit Rating {FormatValue(rating.Total)} ({string.Join(", ", parts)}). Each point counts a little less as the chance rises; there is no hard cap. "
            + "Every hit that does not crit makes the next crit more likely. Rolled only after a hit.";
    }

    /// <summary>The old <c>weaponCritDamageLabel</c> (3700–3703): "+N%" of a crit's multiplier with the weapon's own bonus (the classes' GM8's).</summary>
    public static string CritDamageLabel(GameItem item)
    {
        var multiplier = CritRules.CriticalMultiplier(true, 0 + ToNumber(item.CritDamage));
        return "+" + ToJsString(JsNumbers.Round((multiplier - 1) * 100)) + "%";
    }

    /// <summary>The old <c>forgedScalingLabel</c> (3938–3942): "ratio SHORT (+N)", a spear's two-handed bonus in the primary's ratio.</summary>
    public static string ForgedScalingLabel(GameItem item, ForgeComponent component, bool primary, ActorSheet sheet, AttributeValues values)
    {
        var shortName = component.Key is { } key ? EffectLabels.StatShort(key) : null;
        var ratio = JsNumbers.Round((component.Ratio + (primary ? ForgedPrimaryBonus(item, sheet) : 0)) * 100) / 100;
        return $"{ToJsString(ratio)} {(shortName is { Length: > 0 } ? shortName : component.Code ?? "undefined")} (+{ToJsString(Math.Floor(ratio * Stat(values, component.Key)))})";
    }

    /// <summary>The old <c>forgedDamageLabel</c> (3944–3949): its element's name, or "N% Physical · N% Fire" with an element share.</summary>
    public static string ForgedDamageLabel(GameItem item)
    {
        var weapon = item.Forge as ForgeWeaponItem;
        var element = weapon?.Element is { Length: > 0 } e ? e : "physical";
        var baseName = ForgeRules.ElementNames.GetValueOrDefault(element) ?? "undefined";
        if (weapon?.ElementShare is not { } share)
            return baseName;
        return $"{ToJsString(100 - share.Percent)}% {baseName} · {ToJsString(share.Percent)}% {ForgeRules.ElementNames.GetValueOrDefault(share.Element) ?? "undefined"}";
    }

    const string AccuracyTitle = "Accuracy meets the target's Evasion: hit chance = Accuracy ÷ (Accuracy + Evasion). Ranged attacks face half the target's Evasion.";

    /// <summary>
    /// The old <c>equipmentItemStats</c> (4011–4034): a forged piece's rows (<see cref="ForgedItemStats"/>); an artifact's
    /// description; another weapon's power, accuracy, hands, Strength, crit chance and effects; other armour's Armor, Evasion,
    /// scaling power, scaling and effects.
    /// </summary>
    public IReadOnlyList<ItemStatRow> EquipmentItemStats(GameItem item, ActorSheet sheet, SheetContext context)
    {
        if (item.IsForged)
            return ForgedItemStats(item, sheet, context);
        if (item.Category == "artifact")
            return [new("Description", item.Description)];
        var values = ActorRules.CurrentAttributes(sheet, context);
        var effects = item.Effects.Select(effect => new ItemStatRow("Effect", EffectLabel(effect, context)));
        if (item.Category == "weapon")
            return
            [
                new("Power", ToJsString(Math.Floor(ItemPower(item, sheet, context, values)))),
                new("Accuracy", ToJsString(HitChance(item, sheet, context, values)), AccuracyTitle),
                new("Hand", item.Handed == 2 ? "Two-handed" : "One-handed"),
                .. JsNumbers.OrZero(item.MinimumStrength) != 0 ? [new ItemStatRow("Requires", ToJsString(item.MinimumStrength) + " Strength")] : Array.Empty<ItemStatRow>(),
                new("Crit chance", ToJsString(CritChance(item, sheet, context, values)) + "%", CritChanceTitle(item, sheet, context, values)),
                .. effects,
            ];
        var evasionChange = item.Effects.OfType<EvasionFlat>().Aggregate(0.0, (sum, effect) => sum + effect.Amount) - item.EvasionDebuff;
        return
        [
            new("Armor", "+" + FormatValue(item.ArmorValue)),
            new("Evasion", (evasionChange > 0 ? "+" : Minus) + FormatValue(Math.Abs(evasionChange))),
            new("Scaling power", "+" + ToJsString(Math.Floor(ItemPower(item, sheet, context, values)))),
            new("Scaling", StatCodeLabel(item.Scaling)),
            .. effects,
        ];
    }

    /// <summary>The old <c>itemStatCodeLabel</c> (3933–3937): "None", or "ratio SHORT" (<c>formatValue</c>), or the scaling's code.</summary>
    static string StatCodeLabel(ForgeComponent? component)
    {
        if (component is null || component.None)
            return "None";
        return component.Key is { } key && EffectLabels.StatShort(key) is { } shortName ? FormatValue(component.Ratio) + " " + shortName : component.Code ?? "undefined";
    }

    /// <summary>
    /// The old <c>forgedItemStats</c> (3978–4009) and <c>forgedArmorStats</c> (3957–3976): a forged piece's rows with the
    /// wearer's current attributes: armour's Armor and its parts, a staff's or wand's melee power, scalings, attack, accuracy,
    /// crit, hands, level and spell effects, a weapon's power, scalings, pierce, accuracy, crit, crit damage, hands, damage,
    /// level, effects and the quarterstaff's unarmed bonuses.
    /// </summary>
    public IReadOnlyList<ItemStatRow> ForgedItemStats(GameItem item, ActorSheet sheet, SheetContext context)
    {
        var values = ActorRules.CurrentAttributes(sheet, context);
        var level = ToJsString(item.ForgedSpec!.Level);
        if (item.Forge is ForgeArmorItem armour)
            return ForgedArmorStats(item, armour, sheet, context, values, level);
        var weapon = (ForgeWeaponItem)item.Forge!;
        var power = ToJsString(Math.Floor(ItemPower(item, sheet, context, values)));
        var accuracy = new ItemStatRow("Accuracy", ToJsString(HitChance(item, sheet, context, values)), AccuracyTitle);
        var crit = new ItemStatRow("Crit chance", ToJsString(CritChance(item, sheet, context, values)) + "%", CritChanceTitle(item, sheet, context, values));
        if (weapon.Forged!.Caster is not null)
            return
            [
                new("Melee power", power, "Power of a melee attack with this weapon, with your current stats and bonuses"),
                new("Base power", FormatValue(weapon.BasePower)),
                new("Primary scaling", ForgedScalingLabel(item, weapon.Primary, true, sheet, values)),
                new("Secondary scaling", weapon.Secondary.None ? "None" : ForgedScalingLabel(item, weapon.Secondary, false, sheet, values)),
                .. weapon.AttacksAs is { } attacks
                    ? [new ItemStatRow("Attacks as", Forge.Tables.Weapons.TryGetValue(attacks, out var as_) ? as_.Name : "undefined"), new ItemStatRow("Damage", ForgedDamageLabel(item))]
                    : Array.Empty<ItemStatRow>(),
                accuracy,
                crit,
                new("Hand", weapon.Handed == 2 ? "Two-handed" : "One-handed"),
                new("Level", level),
                .. item.Effects.Select(effect => new ItemStatRow("Spell effect", EffectLabel(effect, context))),
            ];
        var spear = JsNumbers.OrZero(weapon.TwoHandedPrimaryBonus) != 0;
        return
        [
            new("Power", power, "Final power with your current stats and bonuses"),
            new("Base power", FormatValue(weapon.BasePower)),
            new("Primary scaling", ForgedScalingLabel(item, weapon.Primary, true, sheet, values), spear ? $"+{ToJsString(weapon.TwoHandedPrimaryBonus)}× while the off-hand is empty" : null),
            new("Secondary scaling", ForgedScalingLabel(item, weapon.Secondary, false, sheet, values)),
            new("Armor pierce", FormatValue(JsNumbers.OrZero(weapon.ArmorPierce)) + "%"),
            accuracy,
            crit,
            new("Crit damage", CritDamageLabel(item), "Critical hits deal 25% more damage, plus class bonuses and this weapon type's own bonus, up to 75% more."),
            new("Hand", spear ? (!string.IsNullOrEmpty(sheet.GearOrEmpty.Equipment.OffHand) ? "One-handed" : "Two-handed (spear)") : weapon.Handed == 2 ? "Two-handed" : "One-handed"),
            new("Damage", ForgedDamageLabel(item)),
            new("Level", level),
            .. item.Effects.Select(effect => new ItemStatRow("Effect", EffectLabel(effect, context))),
            .. weapon.UnarmedBonuses ? [new ItemStatRow("Special", "Gains unarmed attack bonuses")] : Array.Empty<ItemStatRow>(),
        ];
    }

    IReadOnlyList<ItemStatRow> ForgedArmorStats(GameItem item, ForgeArmorItem armour, ActorSheet sheet, SheetContext context, AttributeValues values, string level)
    {
        var scaling = armour.Scaling;
        var shortName = scaling.Key is { } key ? EffectLabels.StatShort(key) : null;
        // Object.entries keeps the keys' order; sort is stable: the largest first, ties in that order.
        var resist = armour.Resistances.Where(r => r.Value > 0).Select((r, index) => (r.Key, r.Value, index)).OrderByDescending(r => r.Value).ThenBy(r => r.index).ToList();
        var evasionChange = ToNumber(armour.EvasionPercent);
        var power = ToJsString(Math.Floor(ItemPower(item, sheet, context, values)));
        var armorValue = ToJsString(Math.Floor((armour.ArmorValue + Math.Floor(ItemPower(item, sheet, context, values))) * (1 + ToNumber(armour.ArmorPercent) / 100)));
        return
        [
            new("Armor", "+" + armorValue, "Base armor plus scaling, then this piece's armor bonuses"),
            new("Base armor", FormatValue(armour.ArmorValue)),
            new("Scaling", $"{ToJsString(JsNumbers.Round(scaling.Ratio * 100) / 100)} {(shortName is { Length: > 0 } ? shortName : scaling.Code ?? "undefined")} (+{power})"),
            new("Armor bonus", (armour.ArmorPercent >= 0 ? "+" : Minus) + ToJsString(Math.Abs(ToNumber(armour.ArmorPercent))) + "%"),
            new("Evasion", (evasionChange >= 0 ? "+" : Minus) + ToJsString(Math.Abs(evasionChange)) + "%"
                + (JsNumbers.OrZero(armour.EvasionFlat) != 0 ? (armour.EvasionFlat > 0 ? " · +" : " · " + Minus) + ToJsString(Math.Abs(armour.EvasionFlat)) : ""),
                "Changes your Evasion by this percentage, then adds the flat bonus"),
            new("Level", level),
            .. JsNumbers.OrZero(armour.HpPercent) != 0 ? [new ItemStatRow("Max HP", "+" + ToJsString(armour.HpPercent) + "%")] : Array.Empty<ItemStatRow>(),
            .. resist.Count > 0
                ? [new ItemStatRow("Resistances", string.Join(" · ", resist.Select(r => ToJsString(r.Value) + "% " + EffectLabels.Capital(r.Key))))]
                : Array.Empty<ItemStatRow>(),
            .. JsNumbers.OrZero(armour.Thorns) != 0 ? [new ItemStatRow("Spikes", ToJsString(armour.Thorns) + "% of melee damage returned")] : Array.Empty<ItemStatRow>(),
            .. JsNumbers.OrZero(armour.Lifesteal) != 0 ? [new ItemStatRow("Lifesteal", "Heal " + ToJsString(armour.Lifesteal) + "% of weapon damage dealt")] : Array.Empty<ItemStatRow>(),
            .. JsNumbers.OrZero(armour.CritDefense) != 0 ? [new ItemStatRow("Crit defense", Minus + ToJsString(armour.CritDefense) + " Crit Rating against you")] : Array.Empty<ItemStatRow>(),
            .. JsNumbers.OrZero(armour.ArmorTotalPercent) != 0 ? [new ItemStatRow("Total armor", "+" + ToJsString(armour.ArmorTotalPercent) + "%")] : Array.Empty<ItemStatRow>(),
            .. item.Effects.Select(effect => new ItemStatRow("Effect", EffectLabel(effect, context))),
        ];
    }
}
