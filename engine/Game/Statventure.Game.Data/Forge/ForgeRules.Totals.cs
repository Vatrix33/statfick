using static Statventure.Game.Data.Actors.JsNumbers;

namespace Statventure.Game.Data.Forge;

// The numbers of a piece (FE 478–544, 718–721, 989–1008, 1057–1064): totals, stats and prices, each sum in FE's order.
public sealed partial class ForgeRules
{
    /// <summary>FE's <c>EFFECT_KEYS</c> (482), a weapon's totals' numbers in order.</summary>
    static readonly Func<ForgeBonus, double?>[] EffectKeys =
        [b => b.FinalPct, b => b.BasePowerPct, b => b.PrimaryPct, b => b.SecondaryPct, b => b.Hit, b => b.Crit, b => b.Pierce, b => b.SpellCost, b => b.PricePct];

    /// <summary>FE's <c>ARMOR_KEYS</c> (899), armour's totals' numbers in order.</summary>
    static readonly Func<ForgeBonus, double?>[] ArmorKeys =
        [b => b.ArmorPct, b => b.Evasion, b => b.HpPct, b => b.SpellCost, b => b.Thorns, b => b.Lifesteal, b => b.CritDefense, b => b.TotalArmorPct, b => b.PricePct];

    /// <summary>FE's <c>ARMOR_CATEGORY_PRICE</c> (1057).</summary>
    static readonly Dictionary<string, double> ArmorCategoryPrice = new() { ["heavy"] = 1.2, ["light"] = 1, ["clothing"] = 0.9, ["shield"] = 0.8 };

    /// <summary>A value as <c>effect[key] || 0</c> reads it.</summary>
    static double Value(double? value) => OrZero(value ?? 0);

    static double PriceOf(Dictionary<string, double> prices, string? key) => key is not null && prices.TryGetValue(key, out var price) ? price : double.NaN;

    /// <summary>FE's <c>fixedRunes</c> and <c>allRunes</c> (480–481): a masterwork's fixed runes, then the spec's. A fixed one that is gone (a mod's) is left out.</summary>
    public IReadOnlyList<string> FixedRunes(ForgeSpec spec) =>
        !string.IsNullOrEmpty(spec.Masterwork) && Masterworks.TryGetValue(spec.Masterwork, out var def) ? [.. def.FixedRunes.Where(Runes.ContainsKey)] : [];

    IEnumerable<string> AllRunes(ForgeSpec spec) => FixedRunes(spec).Concat(spec.Runes);

    /// <summary>FE's <c>matchingMaker</c> (484–488): the maker of every part of a regular weapon with more than one, else none.</summary>
    public string? MatchingMaker(ForgeSpec spec)
    {
        if (!Weapons.TryGetValue(spec.Type, out var weapon) || weapon.Caster is not null)
            return null;
        var parts = spec.Parts.Where(part => part is not null).ToList();
        return parts.Count > 1 && parts.All(part => part!.Maker == parts[0]!.Maker) ? parts[0]!.Maker : null;
    }

    /// <summary>FE's <c>matchingBonus</c> (489): the matching maker's own bonus, or none.</summary>
    ForgeBonus? MatchingBonus(ForgeSpec spec) => MatchingMaker(spec) is { } maker && Makers.TryGetValue(maker, out var found) ? found.Matching : null;

    /// <summary>FE's <c>matchingBonusText</c> (490): the matching bonus in words, or "".</summary>
    public string MatchingBonusText(ForgeSpec spec) => MatchingBonus(spec) is { } bonus ? EffectText(bonus) : "";

    /// <summary>
    /// FE's <c>totals</c> (491–516): a weapon's bonuses added up. Each part's material (the main part's twice; the last
    /// part's element wins), each other part's maker, the matching bonus, the masterwork's own bonus and element, then each
    /// rune (the fixed first) with the masterwork's bonus per rune. A staff's or wand's are all 0.
    /// </summary>
    /// <exception cref="ForgeRulesException">An other part's maker makes no weapon parts and has no bonus (the old reads it, a TypeError).</exception>
    public ForgeTotals Totals(ForgeSpec spec)
    {
        var sum = new double[EffectKeys.Length];
        if (IsCasterSpec(spec))
            return Weapon(sum, null, null, null);
        string? element = null, secondaryStat = null, runeElement = null;
        void Add(ForgeBonus bonus, double factor)
        {
            for (var k = 0; k < sum.Length; k++)
                sum[k] += Value(EffectKeys[k](bonus)) * factor;
        }
        for (var index = 0; index < spec.Parts.Count; index++)
        {
            if (spec.Parts[index] is not { } part)
                continue;
            var material = Materials[part.Material].Weapon!.Bonus;
            Add(material, index == 0 ? 2 : 1);
            if (!string.IsNullOrEmpty(material.Element))
                element = material.Element;
            if (index == 0)
                continue;
            var maker = Makers[part.Maker];
            if (maker.Bonus is { } own)
                Add(own, 1);
            else if (maker.Roles.Count == 0)
                throw new ForgeRulesException($"{part.Maker} makes no weapon parts and has no bonus for a {spec.Type}'s part {index + 1} (the old game throws here)");
        }
        if (MatchingBonus(spec) is { } matching)
            Add(matching, 1);
        var def = string.IsNullOrEmpty(spec.Masterwork) ? null : Masterworks.GetValueOrDefault(spec.Masterwork);
        if (def?.TotalsBonus is { } bonus)
            Add(bonus, 1);
        if (!string.IsNullOrEmpty(def?.Element))
            element = def.Element;
        foreach (var runeId in AllRunes(spec))
        {
            var effect = Runes[runeId].Effect;
            for (var k = 0; k < sum.Length; k++)
                sum[k] += Value(EffectKeys[k](effect)) + Value(def?.PerRuneBonus is { } perRune ? EffectKeys[k](perRune) : null);
            if (!string.IsNullOrEmpty(effect.SecondaryStat))
                secondaryStat = effect.SecondaryStat;
            if (!string.IsNullOrEmpty(effect.Element))
                runeElement = effect.Element;
        }
        return Weapon(sum, element, secondaryStat, runeElement);

        static ForgeTotals Weapon(double[] s, string? element, string? secondaryStat, string? runeElement) =>
            new(s[0], s[1], s[2], s[3], s[4], s[5], s[6], s[7], s[8], element, secondaryStat, runeElement);
    }

    /// <summary>FE's <c>component</c> (517): a scaling, its ratio rounded to hundredths.</summary>
    static ForgeComponent Component(string stat, double ratio) => new(Round2(ratio), StatCodes.GetValueOrDefault(stat), stat);

    /// <summary>
    /// FE's <c>stats</c> (518–530): a regular weapon's numbers at its level: base power by the level curve with its % (at
    /// least 1), the scalings' ratios with theirs (the secondary's stat a scaling rune's), the bonuses, the pierce held to
    /// 0–100, the element and the element rune's share.
    /// </summary>
    public ForgeStats Stats(ForgeSpec spec)
    {
        var weapon = Weapons[spec.Type];
        var t = LevelCurve(spec.Level);
        var sum = Totals(spec);
        // The check asks every weapon of parts for one.
        var secondary = weapon.Secondary!;
        var basePower = Math.Max(1, Round(Lerp(weapon.PowerAtLevel1, weapon.PowerAtLevel100, t) * (1 + sum.BasePowerPct / 100)));
        var primaryRatio = Lerp(weapon.Primary.AtLevel1, weapon.Primary.AtLevel100, t) * (1 + sum.PrimaryPct / 100);
        var secondaryRatio = Lerp(secondary.AtLevel1, secondary.AtLevel100, t) * (1 + sum.SecondaryPct / 100);
        return new ForgeStats(sum, basePower, Component(weapon.Primary.Stat, primaryRatio),
            Component(string.IsNullOrEmpty(sum.SecondaryStat) ? secondary.Stat : sum.SecondaryStat, secondaryRatio),
            sum.FinalPct, sum.Hit, sum.Crit, Clamp(sum.Pierce, 0, 100), sum.SpellCost, string.IsNullOrEmpty(sum.Element) ? null : sum.Element,
            string.IsNullOrEmpty(sum.RuneElement) ? null : new ForgeElementShare(sum.RuneElement, ElementSharePercent));
    }

    /// <summary>
    /// FE's <c>price</c> (534–544): armour's and a staff's or wand's by their own rules; a weapon's from its main part's
    /// rarity price and a fifth of each other part's, by level (+1 % a level), hands (two: +20 %), slots (+12 % each), with
    /// 40 % of its runes' prices, then its price % (held to −75–100); in tens, at least 10.
    /// </summary>
    public double Price(ForgeSpec spec, ForgeTotals? sum = null)
    {
        if (IsArmorSpec(spec))
            return ArmorPrice(spec);
        sum ??= Totals(spec);
        if (IsCasterSpec(spec))
            return CasterPrice(spec);
        var weapon = Weapons[spec.Type];
        var partValue = PriceOf(RarityPrice, Materials[spec.Parts[0]!.Material].Rarity)
            + spec.Parts.Skip(1).Where(part => part is not null).Aggregate(0.0, (total, part) => total + PriceOf(RarityPrice, Materials[part!.Material].Rarity) * 0.2);
        var runeValue = spec.Runes.Aggregate(0.0, (total, id) => total + RunePriceOf(id) * 0.4);
        var value = (partValue * (1 + (ClampLevel(spec.Level) - 1) * 0.01) * (weapon.Handed == 2 ? 1.2 : 1) * (1 + 0.12 * spec.Slots) + runeValue)
            * (1 + Clamp(sum.PricePct, -75, 100) / 100);
        return Math.Max(10, Round(value / 10) * 10);
    }

    /// <summary>FE's <c>casterPrice</c> (718–721): a weapon's price rule with the handle's rarity, no runes.</summary>
    public double CasterPrice(ForgeSpec spec)
    {
        var weapon = Weapons[spec.Type];
        var rarity = Materials[spec.Parts[1]!.Material].Rarity;
        return Math.Max(10, Round(PriceOf(RarityPrice, rarity) * (1 + (ClampLevel(spec.Level) - 1) * 0.01) * (weapon.Handed == 2 ? 1.2 : 1) / 10) * 10);
    }

    /// <summary>
    /// FE's <c>armorTotals</c> (989–1008): armour's bonuses added up: each part's material (the main part's twice), each
    /// other part's maker, then each rune (the fixed first): an element rune's 25 % resistance, a scaling rune's stat, the
    /// others' armour bonus. A resistance to every element adds to each of the twelve.
    /// </summary>
    public ForgeArmorTotals ArmorTotals(ForgeSpec spec)
    {
        var sum = new double[ArmorKeys.Length];
        var resist = new OrderedDictionary<string, double>(StringComparer.Ordinal);
        string? scalingStat = null;
        void AddResist(string element, double amount) => resist[element] = resist.GetValueOrDefault(element) + amount;
        void Add(ForgeBonus bonus, double factor)
        {
            for (var k = 0; k < sum.Length; k++)
                sum[k] += Value(ArmorKeys[k](bonus)) * factor;
            foreach (var (element, amount) in bonus.Resist ?? new Dictionary<string, double>())
                AddResist(element, amount * factor);
            if (Value(bonus.ResistAll) is var all && all != 0)
                foreach (var element in ForgeNames.Elements)
                    AddResist(element, all * factor);
        }
        for (var index = 0; index < spec.Parts.Count; index++)
        {
            var part = spec.Parts[index]!;
            Add(Materials[part.Material].Armor!.Bonus, index == 0 ? 2 : 1);
            if (index > 0)
                Add(Makers[part.Maker].Armor!.Bonus, 1);
        }
        foreach (var runeId in AllRunes(spec))
        {
            var rune = Runes[runeId];
            if (rune.Group == "element")
            {
                // One that names no element (only a mod's) gives no resistance, as it gives a weapon no element.
                if (!string.IsNullOrEmpty(rune.Effect.Element))
                    AddResist(rune.Effect.Element, ArmorRuneResist);
            }
            else if (rune.Group == "scaling")
                scalingStat = rune.Effect.SecondaryStat;
            else
                Add(rune.ArmorEffect ?? new ForgeBonus(), 1);
        }
        return new ForgeArmorTotals(sum[0], sum[1], sum[2], sum[3], sum[4], sum[5], sum[6], sum[7], sum[8], resist, scalingStat);
    }

    /// <summary>
    /// FE's <c>armorPrice</c> (1058–1064): the weapons' rule with the armour's category's factor in place of the hands' (heavy
    /// 1.2, light 1, clothing 0.9, shield 0.8).
    /// </summary>
    public double ArmorPrice(ForgeSpec spec, ForgeArmorTotals? sum = null)
    {
        sum ??= ArmorTotals(spec);
        var armor = Armors[spec.Type];
        var partValue = PriceOf(RarityPrice, Materials[spec.Parts[0]!.Material].Rarity)
            + spec.Parts.Skip(1).Aggregate(0.0, (total, part) => total + PriceOf(RarityPrice, Materials[part!.Material].Rarity) * 0.2);
        var runeValue = spec.Runes.Aggregate(0.0, (total, id) => total + RunePriceOf(id) * 0.4);
        var value = (partValue * (1 + (ClampLevel(spec.Level) - 1) * 0.01) * PriceOf(ArmorCategoryPrice, armor.Category) * (1 + 0.12 * spec.Slots) + runeValue)
            * (1 + Clamp(sum.PricePct, -75, 100) / 100);
        return Math.Max(10, Round(value / 10) * 10);
    }

    /// <summary>FE's <c>runePrice</c>, <c>runeFitPrice</c> and <c>runeRemovalPrice</c> (771–773): a rune's price by rarity (0 for none), a quarter of it to fit, thrice to remove.</summary>
    public double RunePriceOf(string runeId) => Runes.TryGetValue(runeId, out var rune) && RunePrice.TryGetValue(rune.Rarity, out var price) ? price : 0;

    public double RuneFitPrice(string runeId) => Round(RunePriceOf(runeId) * RuneFitShare);

    public double RuneRemovalPrice(string runeId) => RunePriceOf(runeId) * RuneRemovalMultiplier;
}
