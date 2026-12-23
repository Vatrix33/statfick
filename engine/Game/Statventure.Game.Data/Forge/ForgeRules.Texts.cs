using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Forge;

// The names and words (FE 546–614, 664–716, 735–750, 1009–1056, 1082–1086, 1500–1506): each text as the old one builds it,
// numbers as JavaScript writes them, "−" (U+2212) for minus and " · " between effects.
public sealed partial class ForgeRules
{
    const string Minus = "−";
    const string Between = " · ";

    /// <summary>FE's <c>RUNE_GROUP_NAMES</c> (779).</summary>
    static readonly Dictionary<string, string> RuneGroupNames = new() { ["scaling"] = "Scaling rune", ["element"] = "Elemental rune" };

    /// <summary>FE's <c>CATEGORY_WORDS</c> (700).</summary>
    static readonly Dictionary<string, string> CategoryWords = new() { ["damage"] = "offensive", ["support"] = "support", ["summon"] = "summon" };

    /// <summary>FE's <c>ARMOR_NOUNS</c> (1044): the armour types whose description doesn't start "A &lt;name&gt;".</summary>
    static readonly Dictionary<string, string> ArmorNouns = new()
    {
        ["full-plate"] = "A suit of full plate", ["splint-mail"] = "A suit of splint mail", ["chainmail"] = "A shirt of chainmail", ["scale-armor"] = "A suit of scale armor",
        ["leather-armor"] = "A suit of leather armor", ["garb"] = "A set of garb",
    };

    static bool Set(double? value) => value is { } v && v != 0 && !double.IsNaN(v);

    static string ElementName(string? element) => element is not null && ElementNames.TryGetValue(element, out var name) ? name : "undefined";

    static string Lower(string text) => JsValues.ToLowerCase(text);

    static bool StartsWithVowel(string text) => text.Length > 0 && "aeiouAEIOU".Contains(text[0]);

    /// <summary>FE's <c>article</c> (664): "an" before a vowel, else "a".</summary>
    static string Article(string word) => StartsWithVowel(word) ? "an" : "a";

    /// <summary>FE's <c>byName</c> (665): how a description names a maker after "by".</summary>
    string ByName(string makerId) => string.IsNullOrEmpty(Makers[makerId].ByName) ? Makers[makerId].Name : Makers[makerId].ByName!;

    static string Joined(params string?[] words) => string.Join(" ", words.Where(word => !string.IsNullOrEmpty(word)));

    /// <summary>
    /// FE's <c>statPrefix</c> (547–557): "Matching" for a weapon of one maker, else the largest of Empowered (the largest
    /// power %), Piercing, Surehit and Critical above 0 (the first on a tie); a masterwork's own words for them.
    /// </summary>
    public string StatPrefix(ForgeSpec spec, ForgeTotals? sum = null)
    {
        sum ??= Totals(spec);
        string Named(string prefix) => string.IsNullOrEmpty(spec.Masterwork) ? prefix : MasterworkPrefixes.GetValueOrDefault(prefix) ?? "";
        if (MatchingMaker(spec) is not null)
            return Named("Matching");
        (string Word, double Score)[] scores =
        [
            ("Empowered", Math.Max(Math.Max(sum.FinalPct, sum.BasePowerPct), Math.Max(sum.PrimaryPct, sum.SecondaryPct))),
            ("Piercing", sum.Pierce), ("Surehit", sum.Hit), ("Critical", sum.Crit),
        ];
        return Best(scores) is { } best ? Named(best) : "";
    }

    /// <summary>The highest score above 0, the first on a tie (FE's <c>reduce</c> from <c>["", 0]</c>).</summary>
    static string? Best((string Word, double Score)[] scores)
    {
        var top = ("", 0.0);
        foreach (var entry in scores)
            if (entry.Score > top.Item2)
                top = entry;
        return top.Item2 > 0 ? top.Item1 : null;
    }

    /// <summary>
    /// FE's <c>name</c> (558–566): armour's, a staff's or wand's by their own rules; a masterwork's its prefix and name; a
    /// weapon's its rune word (its element rune's, else "Runed" with runes), prefix, main material and type.
    /// </summary>
    public string Name(ForgeSpec spec, ForgeTotals? sum = null)
    {
        if (IsArmorSpec(spec))
            return ArmorName(spec);
        sum ??= Totals(spec);
        if (IsCasterSpec(spec))
            return CasterName(spec);
        if (!string.IsNullOrEmpty(spec.Masterwork))
            return Joined(StatPrefix(spec, sum), Masterworks[spec.Masterwork].Name);
        var runePrefix = !string.IsNullOrEmpty(sum.RuneElement) ? ElementPrefix.GetValueOrDefault(sum.RuneElement) : spec.Runes.Count > 0 ? "Runed" : "";
        return Joined(runePrefix, StatPrefix(spec, sum), Materials[spec.Parts[0]!.Material].Name, Weapons[spec.Type].Name);
    }

    /// <summary>
    /// FE's <c>description</c> (567–576): armour's, a staff's or wand's and a masterwork's by their own rules; a weapon's
    /// its parts ("A longsword with a long blade of Steel by Roundtable, a crossguard of … and a short handle of …") and its
    /// main maker's flavour.
    /// </summary>
    public string Description(ForgeSpec spec)
    {
        if (IsArmorSpec(spec))
            return ArmorDescription(spec);
        if (IsCasterSpec(spec))
            return CasterDescription(spec);
        if (!string.IsNullOrEmpty(spec.Masterwork))
            return MasterworkDescription(spec);
        var weapon = Weapons[spec.Type];
        string Piece(ForgePart part)
        {
            var shape = Lower(Shapes[part.Shape].Name);
            return $"{(shape.Length > 0 && "aeiou".Contains(shape[0]) ? "an" : "a")} {shape} of {Materials[part.Material].Name} by {Makers[part.Maker].Name}";
        }
        var main = spec.Parts[0]!;
        var rest = spec.Parts.Skip(1).Take(2).Where(part => part is not null).Select(part => Piece(part!)).ToList();
        return $"{(StartsWithVowel(weapon.Name) ? "An" : "A")} {Lower(weapon.Name)} with {Piece(main)}{(rest.Count > 0 ? ", " + string.Join(" and ", rest) : "")}. {Makers[main.Maker].Flavor}";
    }

    /// <summary>FE's <c>scaleEffect</c> (580–583): a bonus's numbers (its resistances' too) times a factor.</summary>
    static ForgeBonus Scale(ForgeBonus? bonus, double factor)
    {
        bonus ??= new ForgeBonus();
        double? Times(double? value) => value * factor;
        return bonus with
        {
            FinalPct = Times(bonus.FinalPct), BasePowerPct = Times(bonus.BasePowerPct), PrimaryPct = Times(bonus.PrimaryPct), SecondaryPct = Times(bonus.SecondaryPct),
            Hit = Times(bonus.Hit), Crit = Times(bonus.Crit), Pierce = Times(bonus.Pierce), SpellCost = Times(bonus.SpellCost), PricePct = Times(bonus.PricePct),
            ArmorPct = Times(bonus.ArmorPct), Evasion = Times(bonus.Evasion), HpPct = Times(bonus.HpPct), Thorns = Times(bonus.Thorns), Lifesteal = Times(bonus.Lifesteal),
            CritDefense = Times(bonus.CritDefense), TotalArmorPct = Times(bonus.TotalArmorPct), ResistAll = Times(bonus.ResistAll),
            Resist = bonus.Resist is null ? null : Ordered(bonus.Resist.Select(r => (r.Key, r.Value * factor))),
        };
    }

    static OrderedDictionary<string, double> Ordered(IEnumerable<(string Key, double Value)> entries)
    {
        var map = new OrderedDictionary<string, double>(StringComparer.Ordinal);
        foreach (var (key, value) in entries)
            map[key] = value;
        return map;
    }

    /// <summary>
    /// FE's <c>mergeEffects</c> (584–593): two bonuses as one, numbers added (the resistances per element, in their first
    /// order), words the first's; what adds up to 0 left out.
    /// </summary>
    static ForgeBonus Merge(ForgeBonus a, ForgeBonus? b)
    {
        b ??= new ForgeBonus();
        static double? Sum(double? x, double? y) => x is null && y is null ? null : (x ?? 0) + (y ?? 0) is var s && s != 0 ? s : null;
        OrderedDictionary<string, double>? resist = null;
        if (a.Resist is not null || b.Resist is not null)
        {
            var merged = Ordered((a.Resist ?? new Dictionary<string, double>()).Where(r => r.Value != 0).Select(r => (r.Key, r.Value)));
            foreach (var (element, amount) in b.Resist ?? new Dictionary<string, double>())
                merged[element] = merged.GetValueOrDefault(element) + amount;
            resist = Ordered(merged.Where(r => r.Value != 0).Select(r => (r.Key, r.Value)));
            if (resist.Count == 0)
                resist = null;
        }
        return new ForgeBonus
        {
            FinalPct = Sum(a.FinalPct, b.FinalPct), BasePowerPct = Sum(a.BasePowerPct, b.BasePowerPct), PrimaryPct = Sum(a.PrimaryPct, b.PrimaryPct),
            SecondaryPct = Sum(a.SecondaryPct, b.SecondaryPct), Hit = Sum(a.Hit, b.Hit), Crit = Sum(a.Crit, b.Crit), Pierce = Sum(a.Pierce, b.Pierce),
            SpellCost = Sum(a.SpellCost, b.SpellCost), PricePct = Sum(a.PricePct, b.PricePct), Element = a.Element ?? b.Element, SecondaryStat = a.SecondaryStat ?? b.SecondaryStat,
            ArmorPct = Sum(a.ArmorPct, b.ArmorPct), Evasion = Sum(a.Evasion, b.Evasion), HpPct = Sum(a.HpPct, b.HpPct), Thorns = Sum(a.Thorns, b.Thorns),
            Lifesteal = Sum(a.Lifesteal, b.Lifesteal), CritDefense = Sum(a.CritDefense, b.CritDefense), TotalArmorPct = Sum(a.TotalArmorPct, b.TotalArmorPct),
            Resist = resist, ResistAll = Sum(a.ResistAll, b.ResistAll),
        };
    }

    /// <summary>
    /// FE's <c>effectText</c> (594–608): a weapon bonus in words, its parts in a fixed order joined by " · " ("+15% final
    /// power · +7 Accuracy · −3% spell cost · Attacks deal Fire damage"). FE's <c>doubled</c> flag, which nothing passes,
    /// isn't ported.
    /// </summary>
    public static string EffectText(ForgeBonus effect)
    {
        var lines = new List<string>();
        void Signed(double value, string label, string unit = "%") => lines.Add($"{(value > 0 ? "+" : Minus)}{Js(Math.Abs(value))}{unit} {label}");
        if (Set(effect.FinalPct))
            Signed(effect.FinalPct!.Value, "final power");
        if (Set(effect.BasePowerPct))
            Signed(effect.BasePowerPct!.Value, "base power");
        if (Set(effect.PrimaryPct))
            Signed(effect.PrimaryPct!.Value, "primary scaling");
        if (Set(effect.SecondaryPct))
            Signed(effect.SecondaryPct!.Value, "secondary scaling");
        if (Set(effect.Hit))
            Signed(effect.Hit!.Value, "Accuracy", "");
        if (Set(effect.Crit))
            Signed(effect.Crit!.Value, "Crit Rating", "");
        if (Set(effect.Pierce))
            Signed(effect.Pierce!.Value, "armor pierce");
        if (Set(effect.SpellCost))
            lines.Add($"{Minus}{Js(effect.SpellCost!.Value)}% spell cost");
        if (Set(effect.PricePct))
            Signed(effect.PricePct!.Value, "price");
        if (!string.IsNullOrEmpty(effect.Element))
            lines.Add($"Attacks deal {ElementName(effect.Element)} damage");
        return string.Join(Between, lines);
    }

    /// <summary>FE's <c>runeText</c> (609–614): what a rune does on a weapon.</summary>
    public string RuneText(string runeId)
    {
        var effect = Runes[runeId].Effect;
        if (!string.IsNullOrEmpty(effect.SecondaryStat))
            return $"Secondary scaling becomes {StatNames.GetValueOrDefault(effect.SecondaryStat) ?? "undefined"}";
        if (!string.IsNullOrEmpty(effect.Element))
            return $"{Js(ElementSharePercent)}% of the weapon's damage is dealt as {ElementName(effect.Element)} damage";
        return EffectText(effect);
    }

    /// <summary>
    /// FE's <c>armorEffectText</c> (1009–1024): an armour bonus in words, in a fixed order (each resistance in its order)
    /// joined by " · " (FE's <c>doubled</c> flag, which nothing passes, isn't ported).
    /// </summary>
    public static string ArmorEffectText(ForgeBonus effect)
    {
        var lines = new List<string>();
        void Signed(double value, string text) => lines.Add($"{(value > 0 ? "+" : Minus)}{Js(Math.Abs(value))}{text}");
        if (Set(effect.ArmorPct))
            Signed(effect.ArmorPct!.Value, "% armor");
        if (Set(effect.TotalArmorPct))
            Signed(effect.TotalArmorPct!.Value, "% total armor");
        if (Set(effect.Evasion))
            Signed(effect.Evasion!.Value, " Evasion");
        if (Set(effect.HpPct))
            Signed(effect.HpPct!.Value, "% max HP");
        foreach (var (element, amount) in effect.Resist ?? new Dictionary<string, double>())
            Signed(amount, $"% {ElementName(element)} resistance");
        if (Set(effect.ResistAll))
            Signed(effect.ResistAll!.Value, "% resistance to every element");
        if (Set(effect.SpellCost))
            lines.Add($"{Minus}{Js(effect.SpellCost!.Value)}% spell cost");
        if (Set(effect.Thorns))
            lines.Add($"melee attackers take {Js(effect.Thorns!.Value)}% of their damage back");
        if (Set(effect.Lifesteal))
            lines.Add($"heal {Js(effect.Lifesteal!.Value)}% of weapon damage dealt");
        if (Set(effect.CritDefense))
            lines.Add($"{Minus}{Js(effect.CritDefense!.Value)} Crit Rating for attacks against you");
        if (Set(effect.PricePct))
            Signed(effect.PricePct!.Value, "% price");
        return string.Join(Between, lines);
    }

    /// <summary>FE's <c>armorRuneText</c> (1025–1030): what a rune does on armour.</summary>
    public string ArmorRuneText(string runeId)
    {
        var rune = Runes[runeId];
        if (rune.Group == "element")
            return $"+{Js(ArmorRuneResist)}% {ElementName(rune.Effect.Element)} resistance";
        if (rune.Group == "scaling")
            return $"Armor scaling becomes {StatNames.GetValueOrDefault(rune.Effect.SecondaryStat ?? "") ?? "undefined"}";
        return ArmorEffectText(rune.ArmorEffect ?? new ForgeBonus());
    }

    /// <summary>
    /// FE's <c>armorStatPrefix</c> (1031–1036): "Matching" for armour of one maker, else the largest of Fortified (armour and
    /// total armour %), Nimble, Hardy, Resistant (the largest resistance), Spiked, Thirsting and Arcane above 0.
    /// </summary>
    string ArmorStatPrefix(ForgeSpec spec, ForgeArmorTotals sum)
    {
        if (spec.Parts.All(part => part!.Maker == spec.Parts[0]!.Maker))
            return "Matching";
        (string Word, double Score)[] scores =
        [
            ("Fortified", sum.ArmorPct + sum.TotalArmorPct), ("Nimble", sum.Evasion), ("Hardy", sum.HpPct), ("Resistant", sum.Resist.Values.Aggregate(0.0, Math.Max)),
            ("Spiked", sum.Thorns), ("Thirsting", sum.Lifesteal), ("Arcane", sum.SpellCost),
        ];
        return Best(scores) ?? "";
    }

    /// <summary>
    /// FE's <c>armorName</c> (1037–1042): a masterwork's its own prefix and name; armour's its rune word (two element runes
    /// "Warded", one its element's, else "Runed" with runes), prefix, main material and type.
    /// </summary>
    public string ArmorName(ForgeSpec spec, ForgeArmorTotals? sum = null)
    {
        sum ??= ArmorTotals(spec);
        if (!string.IsNullOrEmpty(spec.Masterwork))
            return Joined(MasterworkArmorPrefixes.GetValueOrDefault(ArmorStatPrefix(spec, sum)) ?? "", Masterworks[spec.Masterwork].Name);
        var elements = spec.Runes.Where(id => Runes[id].Group == "element").ToList();
        var runePrefix = elements.Count > 1 ? "Warded"
            : elements.Count > 0 ? ArmorElementPrefix.GetValueOrDefault(Runes[elements[0]].Effect.Element ?? "")
            : spec.Runes.Count > 0 ? "Runed" : "";
        return Joined(runePrefix, ArmorStatPrefix(spec, sum), Materials[spec.Parts[0]!.Material].Name, Armors[spec.Type].Name);
    }

    /// <summary>
    /// FE's <c>armorDescription</c> (1045–1056): a masterwork's "A masterwork chainmail with plates of …, … and …" and its
    /// story; armour's its noun, its parts (plates and fittings without "a") and its main maker's flavour.
    /// </summary>
    public string ArmorDescription(ForgeSpec spec)
    {
        var armor = Armors[spec.Type];
        var main = spec.Parts[0]!;
        var rest = spec.Parts.Skip(1).Select(part => part!).ToList();
        if (!string.IsNullOrEmpty(spec.Masterwork))
        {
            var def = Masterworks[spec.Masterwork];
            string MasterworkPiece(ForgePart part)
            {
                var shape = Lower(ArmorParts[part.Shape].Name);
                return $"{Article(shape)} {shape} of {Materials[part.Material].Name} by {ByName(part.Maker)}";
            }
            return $"{UniqueNoun(def)} {Lower(armor.Name)} with {MasterworkPiece(main)}, {string.Join(" and ", rest.Select(MasterworkPiece))}. {def.Story}";
        }
        string Piece(ForgePart part)
        {
            var shape = Lower(ArmorParts[part.Shape].Name);
            return $"{(part.Shape is "plates" or "fittings" ? "" : "a ")}{shape} of {Materials[part.Material].Name} by {ByName(part.Maker)}";
        }
        var noun = ArmorNouns.GetValueOrDefault(spec.Type) ?? $"{(StartsWithVowel(armor.Name) ? "An" : "A")} {Lower(armor.Name)}";
        return $"{noun} with {Piece(main)}, {string.Join(" and ", rest.Select(Piece))}. {Makers[main.Maker].Armor!.Flavor}";
    }

    /// <summary>
    /// FE's <c>masterworkDescription</c> (1500–1506): "A masterwork longsword with a long blade of Mythilium by Roundtable, a
    /// crossguard of … and …" (one other part: " and "), and its story.
    /// </summary>
    string MasterworkDescription(ForgeSpec spec)
    {
        var def = Masterworks[spec.Masterwork!];
        var weapon = Weapons[spec.Type];
        string Piece(ForgePart part)
        {
            var shape = Lower(Shapes[part.Shape].Name);
            return $"{Article(shape)} {shape} of {Materials[part.Material].Name} by {ByName(part.Maker)}";
        }
        var others = spec.Parts.Skip(1).Where(part => part is not null).Select(part => Piece(part!)).ToList();
        return $"{UniqueNoun(def)} {Lower(weapon.Name)} with {Piece(spec.Parts[0]!)}{(others.Count > 1 ? ", " : others.Count > 0 ? " and " : "")}{string.Join(" and ", others)}. {def.Story}";
    }

    /// <summary>
    /// FE's <c>casterEffects</c> (667–677): every spell effect of a staff or wand with the part it comes from: the jewel's
    /// cost cut or the gem's power by tier, for its stone's element; an Abyss jewel's or gem's maker's; the handle's and its
    /// maker's; the ink's and the inscription's maker's.
    /// </summary>
    public IReadOnlyList<(ForgeCasterEffect Effect, string Source)> CasterEffects(ForgeSpec spec)
    {
        var weapon = Weapons[spec.Type];
        var (main, handle, inscription) = (spec.Parts[0]!, spec.Parts[1]!, spec.Parts[2]!);
        var list = new List<(ForgeCasterEffect, string)>();
        void Add(IEnumerable<ForgeCasterEffect> effects, string source) => list.AddRange(effects.Select(effect => (effect, source)));
        Add([new ForgeCasterEffect { Stat = weapon.Caster == "jewel" ? "cost" : "power", Amount = Tiers[main.Tier ?? 0].Value, Element = Stones[main.Material].Element }], "main");
        // A mod's masterwork may have a main maker who makes no staffs or wands.
        if (Makers[main.Maker].Caster is { FromMainPart: true } maker)
            Add(maker.Effects, "main-maker");
        Add(Materials[handle.Material].Handle!.Effects, "handle");
        Add(Makers[handle.Maker].Caster!.Effects, "handle-maker");
        Add(Inks[inscription.Material].Effects, "inscription");
        Add(Makers[inscription.Maker].Caster!.Effects, "inscription-maker");
        return list;
    }

    /// <summary>FE's <c>spellEffectKey</c> (678): effects of the same stat, categories, element and excluded element are of a kind.</summary>
    static string SpellEffectKey(ForgeCasterEffect effect) =>
        string.Join("|", effect.Stat, string.Join("+", effect.Categories ?? []), effect.Element ?? "", effect.ExcludeElement ?? "");

    /// <summary>
    /// FE's <c>mergeSpellEffects</c> (680–688) and <c>casterItemEffects</c> (690–699): spell effects of a kind added up, in
    /// the order each kind first comes, those adding to 0 left out. A staff's or wand's own effects (GM3-P54) are its
    /// <see cref="CasterEffects"/> merged.
    /// </summary>
    public static IReadOnlyList<ForgeCasterEffect> MergeSpellEffects(IEnumerable<ForgeCasterEffect> effects)
    {
        var merged = new OrderedDictionary<string, ForgeCasterEffect>(StringComparer.Ordinal);
        foreach (var effect in effects)
        {
            var key = SpellEffectKey(effect);
            merged[key] = merged.TryGetValue(key, out var first) ? first with { Amount = first.Amount + effect.Amount } : effect;
        }
        return [.. merged.Values.Where(effect => effect.Amount != 0)];
    }

    /// <summary>
    /// FE's <c>spellEffectText</c> (701–707): a spell effect in words: "−15% Fire spell cost", "+5% offensive spell power",
    /// "+8% offensive spell cost (not Blood)"; a positive cost amount is a discount.
    /// </summary>
    public static string SpellEffectText(ForgeCasterEffect effect)
    {
        var scope = Joined(!string.IsNullOrEmpty(effect.Element) ? ElementNames.GetValueOrDefault(effect.Element) : "",
            effect.Categories is not null ? string.Join(" and ", effect.Categories.Select(category => CategoryWords.GetValueOrDefault(category) ?? "")) : "");
        var subject = scope.Length > 0 ? scope + " spell" : "spell";
        var amount = Js(Math.Abs(effect.Amount));
        if (effect.Stat == "cost")
            return $"{(effect.Amount > 0 ? Minus : "+")}{amount}% {subject} cost{(!string.IsNullOrEmpty(effect.ExcludeElement) ? $" (not {ElementName(effect.ExcludeElement)})" : "")}";
        return $"{(effect.Amount >= 0 ? "+" : Minus)}{amount}% {subject} power";
    }

    /// <summary>FE's <c>casterName</c> (708–711): its ink's element word, its stone and its type ("Igniting Ruby Wand").</summary>
    public string CasterName(ForgeSpec spec) =>
        $"{ElementPrefix.GetValueOrDefault(Inks[spec.Parts[2]!.Material].Element) ?? "undefined"} {Stones[spec.Parts[0]!.Material].Name} {Weapons[spec.Type].Name}";

    /// <summary>FE's <c>casterDescription</c> (712–716): its three parts by their makers and its main maker's flavour.</summary>
    public string CasterDescription(ForgeSpec spec)
    {
        var weapon = Weapons[spec.Type];
        var (main, handle, inscription) = (spec.Parts[0]!, spec.Parts[1]!, spec.Parts[2]!);
        var handleName = Materials[handle.Material].Name;
        var inkName = Inks[inscription.Material].Name;
        return $"A spell {Lower(weapon.Name)} with a {Tiers[main.Tier ?? 0].Name} {Stones[main.Material].Name} {weapon.Caster} by {ByName(main.Maker)}, "
            + $"{Article(handleName)} {handleName} handle by {ByName(handle.Maker)} and {Article(inkName)} {inkName} inscription by {ByName(inscription.Maker)}. {Makers[main.Maker].Flavor}";
    }

    /// <summary>
    /// FE's <c>describePart</c> (736–750) and <c>describeArmorPart</c> (1082–1086): a part's shape, maker, material, rarity
    /// and what it does (a weapon's material doubled on the main part, its maker's bonus on the others; a staff's or wand's
    /// part's spell effects merged); none where the piece has no part.
    /// </summary>
    public ForgePartText? DescribePart(ForgeSpec spec, int index)
    {
        if (index < 0 || index >= spec.Parts.Count || spec.Parts[index] is not { } part)
            return null;
        var maker = Makers[part.Maker];
        if (IsArmorSpec(spec))
        {
            var armorMaterial = Materials[part.Material];
            return new ForgePartText(ArmorParts[part.Shape].Name, maker.Name, part.Maker, index == 0, armorMaterial.Name, armorMaterial.Rarity, null,
                ArmorEffectText(Merge(Scale(armorMaterial.Armor!.Bonus, index == 0 ? 2 : 1), index > 0 ? maker.Armor!.Bonus : null)));
        }
        var shape = Shapes[part.Shape].Name;
        if (IsCasterSpec(spec))
        {
            string[] sources = index switch { 0 => ["main", "main-maker"], 1 => ["handle", "handle-maker"], _ => ["inscription", "inscription-maker"] };
            var effects = string.Join(Between, MergeSpellEffects(CasterEffects(spec).Where(e => sources.Contains(e.Source)).Select(e => e.Effect)).Select(SpellEffectText));
            return index switch
            {
                0 => new ForgePartText(shape, maker.Name, part.Maker, true, $"{Tiers[part.Tier ?? 0].Name} {Stones[part.Material].Name}", null, Stones[part.Material].Element, effects),
                1 => new ForgePartText(shape, maker.Name, part.Maker, false, Materials[part.Material].Name, Materials[part.Material].Rarity, null, effects),
                _ => new ForgePartText(shape, maker.Name, part.Maker, false, Inks[part.Material].Name, null, Inks[part.Material].Element, effects),
            };
        }
        var material = Materials[part.Material];
        return new ForgePartText(shape, maker.Name, part.Maker, index == 0, material.Name, material.Rarity, null,
            EffectText(Merge(Scale(material.Weapon!.Bonus, index == 0 ? 2 : 1), index > 0 ? maker.Bonus : null)));
    }
}
