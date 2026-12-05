using Statventure.Records;

namespace Statventure.Game.Data.Effects;

/// <summary>
/// What the labels name besides the effect (the old <c>artifactEffectLabel</c>'s lookups): the races' and the classes' names by
/// id (the race catalogue's, the class catalogue's: an id with no entry, or an entry with no name, shows as the id), and the
/// forge's text for a caster's spell effect with categories or an excluded element (the old label's first branch,
/// <c>ForgeRules.spellEffectText</c>: step 7's <c>ForgeRules.SpellEffectText</c>, which step 12 gives here; none: such an
/// effect has no label of this class's).
/// </summary>
public sealed record EffectLabelNames
{
    public static EffectLabelNames None { get; } = new();

    /// <summary>The races' names by id.</summary>
    public IReadOnlyDictionary<string, string> Races { get; init; } = new Dictionary<string, string>();

    /// <summary>The classes' names by id (GM8's catalogue; until then the ids show).</summary>
    public IReadOnlyDictionary<string, string> Classes { get; init; } = new Dictionary<string, string>();

    /// <summary>The forge's text of a <c>spell-cost-percent</c> or <c>spell-power-percent</c> with categories or an excluded element.</summary>
    public Func<Effect, string>? SpellEffectText { get; init; }

    internal string Race(string id) => Races.TryGetValue(id, out var name) && name.Length > 0 ? name : id;

    internal string Class(string id) => Classes.TryGetValue(id, out var name) && name.Length > 0 ? name : id;
}

/// <summary>
/// The effects' labels (GM3 step 8; Docs/Game/Arms.md, "How it works", step 8): the old <c>artifactEffectLabel</c>
/// (old-game/scripts/app.js 3786–3925), the line an item's details and the catalogue show for each of its effects, for every
/// kind: the 110 the old function names (<c>damage-percent-vs-race</c> twice there, the later "and" form the one that
/// counts) and the races' 16 kinds it doesn't, whose label is their type string, as there. Then " · Tier N or higher",
/// " · Tier N or lower" and " · Summon spells only" where the effect says. Numbers as the old function writes them:
/// <c>formatValue</c> where it calls it (<see cref="JsValues.FormatValue"/>), JavaScript's <c>String</c> where it adds a number
/// to a text (<see cref="JsValues.ToJsString"/>); "−" (U+2212) as there. A field the old object lacked reads as the record's
/// default (its number, an empty list or text), where the old text showed "undefined" or "NaN"; a field the record leaves
/// unset (<c>maxAmount</c>) shows as the old one did, "undefined".
/// </summary>
public static class EffectLabels
{
    const string Minus = "−";

    /// <summary>The old label of <paramref name="effect"/>, its races and classes named by <paramref name="names"/>.</summary>
    public static string Label(Effect effect, EffectLabelNames? names = null)
    {
        names ??= EffectLabelNames.None;
        if (effect is SpellCostPercent { } cost && (cost.Categories.Count > 0 || cost.ExcludeElement.Length > 0)
            || effect is SpellPowerPercent { } power && (power.Categories.Count > 0 || power.ExcludeElement.Length > 0))
        {
            var text = names.SpellEffectText?.Invoke(effect)
                ?? throw new InvalidOperationException($"{effect.Type} with categories or an excluded element is labelled by the forge's spellEffectText (ForgeRules.SpellEffectText), which EffectLabelNames.SpellEffectText gives");
            return Capital(text);
        }
        return Body(effect, names) + Suffix(effect);
    }

    /// <summary>The tiers' and summons' ends of a label (app.js 3924).</summary>
    static string Suffix(Effect effect)
    {
        var (minTier, maxTier, summonOnly) = effect switch
        {
            SpellCostPercent e => (e.MinTier, e.MaxTier, e.SummonOnly),
            SpellPowerPercent e => (null, e.MaxTier, false),
            SpellCostFlat e => (null, e.MaxTier, false),
            SpellPowerFlat e => ((double?)null, e.MaxTier, false),
            _ => (null, null, false),
        };
        return (minTier is { } min ? $" · Tier {JsValues.ToJsString(min)} or higher" : "")
            + (maxTier is { } max ? $" · Tier {JsValues.ToJsString(max)} or lower" : "")
            + (summonOnly ? " · Summon spells only" : "");
    }

    static string Body(Effect effect, EffectLabelNames names)
    {
        var amount = Amount(effect);
        var abs = JsValues.FormatValue(Math.Abs(amount));
        string Change(string suffix = "") => (amount >= 0 ? "+" : Minus) + abs + suffix;
        string Reduction(string suffix = "") => (amount >= 0 ? Minus : "+") + abs + suffix;
        string N(double value) => JsValues.ToJsString(value);
        string F(double value) => JsValues.FormatValue(value);
        string Races(IEnumerable<string> ids, string by) => string.Join(by, ids.Select(names.Race));
        string Weapon(string type) => type.Length > 0 ? ItemTypeLabel(type) : "Weapon";
        string Spell(string element) => element.Length > 0 ? Capital(element) + " spell" : "Spell";
        string Stat(string target) => StatShort(target) ?? target;
        return effect switch
        {
            StatFlat e => Stat(e.Target) + " " + Change(),
            StatPercent e => Stat(e.Target) + " " + Change("%"),
            StatPermanentPercent e => Stat(e.Target) + " " + Change("%") + " permanent",
            MaxHpFlat => "Max HP " + Change(),
            MaxHpPercent => "Max HP " + Change("%"),
            MaxManaFlat => "Max Mana " + Change(),
            MaxManaPercent => "Max Mana " + Change("%"),
            WeaponPowerFlat e => Weapon(e.WeaponType) + " power " + Change(),
            WeaponPowerPercent e => Weapon(e.WeaponType) + " power " + Change("%"),
            ArmorFlat => "Armor " + Change(),
            ArmorPercent => "Armor " + Change("%"),
            EvasionFlat => "Evasion " + Change(),
            EvasionPercent => "Evasion " + Change("%"),
            WeaponHitFlat e => Weapon(e.WeaponType) + " Accuracy " + Change(),
            WeaponHitPercent e => Weapon(e.WeaponType) + " Accuracy " + Change("%"),
            WeaponCritFlat e => Weapon(e.WeaponType) + " Crit Rating " + Change(),
            SpellCostFlat e => Spell(e.Element) + " cost " + Reduction(),
            SpellCostPercent e => Spell(e.Element) + " cost " + Reduction("%"),
            SpellPowerFlat e => Spell(e.Element) + " power " + Change(),
            SpellPowerPercent e => Spell(e.Element) + " power " + Change("%"),
            TrapLimitFlat => "Active trap limit " + Change(),
            LowHpTurnStartHealPercent e => "At turn start below " + N(e.ThresholdPercent) + "% HP, restore " + abs + "% maximum HP",
            LowHpSummon e => "Once per combat below " + N(e.ThresholdPercent) + "% HP: summon " + abs + " Steelguard Golem to protect allies"
                + (e.StrengthPercent is { } strength ? " (" + F(strength) + "% of its strength)" : ""),
            DamagePercentVsSlower => "Damage against slower targets " + Change("%"),
            DamagePercentVsWounded e => "Damage against targets at or below " + N(JsValues.ToNumber(e.HpPercent, 30)) + "% HP " + Change("%")
                + string.Concat(e.RaceBonus.Select(bonus =>
                {
                    var name = names.Race(bonus.Key);
                    return ", +" + N(bonus.Value) + "% against " + name + (name.EndsWith('s') ? "" : "s");
                })),
            ElementResistance e => AndLast(string.Join(", ", e.Elements.Select(Capital))) + " damage taken " + Minus + N(e.Amount) + "%",
            CritVsTargets e => "Against " + string.Join(" or ", e.ClassIds.Select(names.Class).Concat(e.RaceIds.Select(names.Race)))
                + " enemies: crit chance +" + N(e.Chance) + " points, crit damage +" + N(e.Damage) + "%",
            DamagePercentVsRace e => "Damage against " + Races(e.RaceIds, " and ") + " " + Change("%"),
            DamageAndPierceVsLargerMaxHp e => e.StepPercent != 0 && !double.IsNaN(e.StepPercent)
                ? "Against bigger targets: damage +" + abs + "% for every " + N(e.StepPercent) + "% more max HP than yours (up to +" + Undefined(e.MaxAmount)
                    + "%), Armor Pierce +" + N(e.ArmorPiercePercent) + "%"
                : "Against targets with at least " + N(e.ThresholdPercent) + "% more max HP: damage " + Change("%") + ", Armor Pierce +" + N(e.ArmorPiercePercent) + "%",
            BonusBasicAttackPercent e => "Each hit: +" + abs + "% Basic damage; Armor Pierce +" + N(e.ArmorPiercePercent) + "%",
            GoldenApexChoice => "Before each spell: choose all-enemy effects with +35% damage, or +100% unreducible damage",
            AlwaysHit => "Never misses",
            CriticalChainDamagePercent e => "Each critical hit charges your next attack with +" + abs + "% damage; every further critical hit in a row adds another +"
                + abs + "%, up to +" + Undefined(e.MaxAmount) + "%. A hit that is not critical uses the charge up",
            PrismBasicDamage => "Your Basic damage splits into four quarters: one stays Basic, the other three become random other elements",
            UnreducibleCleavePercent => "Other enemies take " + abs + "% of attack damage, unreducible",
            CleavePercent => "Other enemies take " + abs + "% of attack damage; their defenses apply",
            SpellReflectPercent => "When an enemy's spell damages you, " + abs + "% of the damage strikes its caster back in the spell's element; their defenses apply",
            ExtraTargetSpell => "A single-target spell can take a second target for " + abs + "% more Mana",
            SecondStrike => "Deals " + abs + "% less damage, but each hit strikes the target again for the same amount. The second strike counts as a weapon attack",
            FifthAttackBoost e => "Every " + F(e.Every) + "th attack with it in a battle deals " + abs + "% more damage (" + F(e.CriticalAmount)
                + "% more if it is a critical hit) and echoes " + F(e.EchoPercent) + "% of the damage dealt to every other enemy; their defenses apply",
            ArmorPierceBonus => "Attacks ignore " + abs + "% more of the target's Armor (added to its Armor Pierce, up to 100%)",
            StunOnHitChance => abs + "% on hit: stun the target for 1 turn",
            TurnAndSpeedLock => "Its wielder's turn meter can't be pushed back and their Speed can't be lowered",
            SpellCostMarkOnDamage => "Enemies it damages are marked until the end of their next turn: their spells cost " + abs + "% more Mana",
            ArmorBreakOnHit e => "Every hit removes " + abs + "% of the target's Armor for " + N(e.DurationTurns) + " turn" + (e.DurationTurns == 1 ? "" : "s")
                + " (" + F(e.CritAmount) + "% on a critical hit); each hit stacks",
            LethalSurviveChance => "When damage would bring you to 0 HP: " + abs + "% chance to survive at 1 HP instead",
            DamagePerEvasion e => "Damage +" + abs + "% for every " + F(e.Evasion) + " Evasion",
            PerRuneDamagePierce => "Every rune attached: +" + abs + "% damage and +" + abs + " Armor Pierce (counted in its stats)",
            SharedBurden => "Damage and healing you receive in battle " + Minus + abs + "%; the part taken off is shared equally by your living allies, summons included",
            AvalancheCounters e => "Each damage taken adds a counter; at " + N(e.Maximum) + " every enemy loses " + abs + "% Speed for " + N(e.DurationTurns) + " turns and the counters reset",
            WeaponPowerFromArmorPercent => "Gain weapon power equal to " + abs + "% of current Armor (Armor is retained)",
            ArmorFromMaxHpPercent => "Gain Armor equal to " + abs + "% of maximum HP",
            HealingGivenPercent => "Every heal you cause in battle (spells, skills, items, heals over time, lifesteal, regeneration) " + Change("%")
                + "; a heal you give yourself takes only this bonus",
            HealingReceivedPercent => "Healing you receive in battle " + Change("%") + " (resting and camping are not raised)",
            MissingHpSpellWard e => "Spell damage reduced by " + abs + "% at full HP, decreasing by 1 point per " + N(e.MissingHpPercentPerPoint) + "% HP missing",
            PartyManaDrainOnHitPercent => "On hit: drain " + abs + "% current Mana and share it with your party",
            BonusDamageFromArmorPercent => "On damaging hit: deal " + abs + "% of your Armor as bonus damage",
            ManaRetaliation e => "After taking damage: optionally spend " + N(e.ManaCost) + " Mana to return " + abs + "% as "
                + Capital(e.Element.Length > 0 ? e.Element : "fire") + " damage (0 AP)",
            DamageCharge e => "Taking damage: +" + abs + "% next attack/spell damage per charge; at " + N(e.Maximum) + " charges: +" + N(e.FullBonusPercent)
                + "% instead; charges consumed on use",
            MarkOnHit e => N(e.Chance) + "% on hit: mark for " + N(e.DurationTurns) + " turns; melee/ranged damage taken +" + abs + "%",
            AllStatsOnNonbasicSpellDamagePerTier e => "After non-Basic spell damage: all basic stats +" + abs + "% per spell tier for " + N(e.DurationTurns)
                + " turns (strongest bonus; refreshes)",
            MeleeHitGuardPerRarity => "After a melee hit: " + Minus + abs + "% damage taken per weapon rarity until your next turn",
            // The stacked bonus multiplies the formatted text (a string times a number in JavaScript: the text read as a number).
            AllStatsOnDamage e => e.MaxStacks > 1
                ? "After taking damage: all basic stats +" + abs + "% for " + N(e.DurationTurns) + " turns, stacking up to +" + N(TextNumber(abs) * e.MaxStacks)
                    + "% (each hit refreshes)"
                : "After taking damage: all basic stats +" + abs + "% for " + N(e.DurationTurns) + " turns (refreshes)",
            RangedSplashPercent => "Ranged hits deal " + abs + "% of their damage to all other enemies",
            SummonEmpowerment e => "Your summons gain +" + abs + "% maximum HP, +" + N(e.ManaPercent) + "% maximum Mana and +" + N(e.DamagePercent) + "% damage",
            OffhandArmorPiercePercent => "Off-hand attacks gain " + abs + "% Armor Pierce",
            WeaponCritPercentVsClass e => "Crit Chance ×" + F(1 + e.Amount / 100) + " against " + string.Join(" or ", e.ClassIds.Select(names.Class)) + " classes",
            DefenseCap e => (e.Target == "evasion" ? "Evasion" : "Armor") + " cannot exceed " + abs,
            TurningSeasons e => "Turning Seasons, changing every " + N(e.Turns != 0 && !double.IsNaN(e.Turns) ? e.Turns : 2) + " of your turns: "
                + string.Join(" · ", e.Seasons.Select(season => season.Name + ": " + string.Join(", ", SeasonParts(season)))),
            AbsorbElementSpellChance e => N(e.Chance) + "% chance to absorb a hostile " + (e.Element.Length > 0 ? Capital(e.Element) + " " : "") + "spell and regain the Mana it cost",
            IncomingRaceDamagePercent e => "Damage taken from " + Races(e.RaceIds, " or ") + " " + Change("%"),
            SpellAddElement e => "Non-" + Capital(e.Element) + " spells also gain the " + Capital(e.Element) + " element",
            IncomingSpellDamagePercent e => "Incoming " + (e.Element.Length > 0 ? Capital(e.Element) : "all") + " spell damage " + Change("%"),
            RestoreManaOnElementalHitPercent e => "After taking " + (e.Element.Length > 0 ? Capital(e.Element) : "elemental") + " damage, restore " + abs + "% maximum Mana",
            MoneyPercent => "Silver from battles " + Change("%"),
            AllMoneyPercent => "Money from all sources " + Change("%"),
            LuckPerPlatinum e => "Luck +" + N(Actors.JsNumbers.Round(JsValues.ToNumber(e.Amount) * 100) / 100) + " for every Platinum you hold",
            ExpPercent => "EXP from battles " + Change("%"),
            WeaponLifestealPercent => "Weapon hits heal you for " + abs + "% of the damage dealt",
            DamageLifestealPercent => "Damage you deal with weapons and spells heals you for " + abs + "% of it",
            MeleeThornsPercent => "Melee attackers take " + abs + "% of the damage they deal you",
            TurnStartHealPercent => "Restore " + abs + "% maximum HP at the start of your turn",
            TurnStartManaPercent => "Restore " + abs + "% maximum Mana at the start of your turn",
            FirstHitGuardPercent => "The first hit you take each battle deals " + abs + "% less damage",
            FirstStrikeDamagePercent => "Your first attack or spell that deals damage each battle deals +" + abs + "% damage",
            ElementResistancePercent e => Capital(e.Element.Length > 0 ? e.Element : "fire") + " damage you take " + Minus + abs + "%",
            SpellHitManaPercent => "When an enemy's spell damages you, restore " + abs + "% maximum Mana",
            DamagePercentVsLowHp e => "Damage against enemies below " + N(e.ThresholdPercent) + "% HP " + Change("%"),
            DamagePercentVsLargerMaxHp => "Damage against enemies with more maximum HP than you " + Change("%"),
            BattleStartWeaponPowerPercent e => "At battle start: weapon power " + Change("%") + " for " + N(e.DurationTurns) + " turns",
            FreeSpellChance => abs + "% chance a spell costs no Mana",
            BattleStartBarrierPercent => "At battle start: a barrier of " + abs + "% maximum HP",
            BattleStartPartyStatsPercent e => "At battle start: you and your allies get all attributes " + Change("%") + " for " + N(e.DurationTurns) + " turns",
            OnHitBurn e => N(e.Chance) + "% on weapon hit: burn for " + abs + "% of the target's maximum HP per turn for " + N(e.DurationTurns) + " turns",
            OnHitSlow e => N(e.Chance) + "% on weapon hit: the target's Speed " + Minus + abs + "% for " + N(e.DurationTurns) + " turns",
            OnHitArmorShred e => "Weapon hits: the target's Armor " + Minus + abs + "% for " + N(e.DurationTurns) + " turns, stacking up to " + N(e.MaxStacks) + " times",
            TurnStartCleanseChance => abs + "% at the start of your turn: remove one debuff from you",
            KillRestorePercent e => "When an enemy falls: restore " + abs + "% maximum HP"
                + (e.Mana is { } mana && mana != 0 && !double.IsNaN(mana) ? " and " + F(mana) + "% maximum Mana" : ""),
            EvadeNextAttackPercent => "After you evade an attack, your next weapon attack deals +" + abs + "% damage",
            DeathSave => "Once per battle, damage that would defeat you leaves you at " + abs + " HP",
            SpellChainPercent => "Damaging spells also strike one other random enemy for " + abs + "% of the damage",
            FirstTurnAp => "+" + abs + " AP on your first turn of each battle",
            AllyLowHpBarrier e => "The first time each ally drops below " + N(e.ThresholdPercent) + "% HP: a barrier of " + abs + "% of their maximum HP",
            OnHitStunChance => abs + "% on weapon hit: stun the target for 1 turn",
            OnHitPoison e => "Weapon hits poison the target for " + abs + "% of its maximum HP per turn for " + N(e.DurationTurns) + " turns",
            LowHpFury e => "Below " + N(e.ThresholdPercent) + "% HP: damage " + Change("%") + ", Evasion +" + F(OrZero(e.Evasion)),
            PartyRevive => "Once per battle, the first of your heroes to fall rises at " + abs + "% HP at the start of your next turn",
            TurnStartStar e => "At the start of your turn: " + Capital(e.Element.Length > 0 ? e.Element : "holy") + " damage equal to " + abs + "% of your maximum Mana to a random enemy",
            PartyDamageArmorPercent e => "You and every ally: damage " + Change("%") + ", Armor +" + F(OrZero(e.Armor)) + "%",
            CritDamagePercent => "Critical hits deal " + Change("%") + " damage",
            // The races' kinds the old function doesn't name: their type string (labels[effect.kind] || effect.kind).
            _ => effect.Type,
        };
    }

    /// <summary>A season's parts (app.js 3874–3877): the HP it regains, then its effects but <c>spell-power-percent</c>, those of the three types the label names (the others pass by).</summary>
    static IEnumerable<string> SeasonParts(TurningSeason season)
    {
        if (season.RegenHpPercent != 0 && !double.IsNaN(season.RegenHpPercent))
            yield return "regain " + JsValues.ToJsString(season.RegenHpPercent) + "% max HP each turn";
        foreach (var entry in season.Effects)
        {
            var text = entry.Type switch
            {
                "spell-power-percent" => null,
                "outgoing-attack-damage-percent" => "+" + JsValues.ToJsString(entry.Amount) + "% damage dealt",
                "melee-retaliation-percent" => "melee attackers take " + JsValues.ToJsString(entry.Amount) + "% of their damage back",
                "incoming-weapon-damage-percent" => (entry.Amount < 0 ? Minus : "+") + JsValues.ToJsString(Math.Abs(entry.Amount)) + "% damage taken",
                _ => null,
            };
            if (text is { Length: > 0 })
                yield return text;
        }
    }

    /// <summary>The effect's amount (<c>effect.amount</c>), NaN for a kind without one (as the old <c>undefined</c> computes).</summary>
    static double Amount(Effect effect) =>
        RecordShape.Of(effect.GetType()).Field("amount") is { } field && field.Get(effect) is double amount ? amount : double.NaN;

    /// <summary>A number the record may leave unset, as JavaScript adds it to a text: "undefined" when unset.</summary>
    static string Undefined(double? value) => value is { } number ? JsValues.ToJsString(number) : "undefined";

    /// <summary><c>value || 0</c> for a number the record may leave unset.</summary>
    static double OrZero(double? value) => value is { } number && number != 0 && !double.IsNaN(number) ? number : 0;

    /// <summary>A formatted number read back as JavaScript reads a numeric text (<c>Number("2.5")</c>).</summary>
    static double TextNumber(string text) =>
        double.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : double.NaN;

    /// <summary>The last ", " of a list as " and " (<c>.replace(/, ([^,]*)$/, " and $1")</c>): only when no comma follows it.</summary>
    static string AndLast(string text)
    {
        var at = text.LastIndexOf(", ", StringComparison.Ordinal);
        return at >= 0 && text.IndexOf(',', at + 2) < 0 ? text[..at] + " and " + text[(at + 2)..] : text;
    }

    /// <summary>
    /// <c>text.charAt(0).toUpperCase() + text.slice(1)</c> (the old <c>spellElementLabel</c> and its kin): the first UTF-16 unit in
    /// capitals by its simple mapping (JavaScript's full mapping makes some letters two, as ß "SS": no element or type has one).
    /// </summary>
    public static string Capital(string text) => text.Length == 0 ? "" : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>The old <c>itemTypeLabel</c> (app.js 3735–3738).</summary>
    public static string ItemTypeLabel(string type) => type switch
    {
        "artifact" => "Artifact",
        "key-item" => "Key Item",
        "meele" or "melee" => "Melee",
        "ranged" => "Ranged",
        "magic-wand" => "Magic Wand",
        "spell-staff" => "Spell Staff",
        "heavy" => "Heavy",
        "light" => "Light",
        "clothing" => "Clothing",
        "shield" => "Shield",
        _ => Capital(type),
    };

    /// <summary>An attribute's short name (<c>statDefinitions</c>' <c>short</c>, app.js 285–294), or null for a key that isn't one.</summary>
    public static string? StatShort(string key) => key switch
    {
        AttributeKeys.Strength => "STR",
        AttributeKeys.Vitality => "VIT",
        AttributeKeys.Mind => "MND",
        AttributeKeys.Dexterity => "DEX",
        AttributeKeys.Intelligence => "INT",
        AttributeKeys.Wisdom => "WIS",
        AttributeKeys.Speed => "SPD",
        AttributeKeys.Luck => "LCK",
        _ => null,
    };
}
