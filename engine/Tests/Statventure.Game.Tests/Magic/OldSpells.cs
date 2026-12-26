using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The converter of the seven spells the game keeps as they were (GM7 step A3; SP4; Docs/Game/Magic.md, "How it works", step A3): the old
/// game's records (<c>old-game/objects/spells.json</c>) made into <see cref="Spell"/>, and their JSON forms, which
/// <c>Assets/Data/data/spells/</c> holds (written with <c>STATVENTURE_SPELL_DATA=write</c>, <see cref="SpellDataTests"/>). A key or an effect
/// it doesn't know is refused, so nothing is dropped unseen. All other spells of the old game are made anew (GM7 steps A4 to A6).
/// </summary>
static class OldSpells
{
    /// <summary>The seven, in the old file's order.</summary>
    public static readonly IReadOnlyList<string> Kept =
    [
        "summon-imp-retinue-dark-summon", "vulcanic-charge-fire-unique", "thunderbolt-of-talos-lightning-unique", "wheel-of-the-year-nature-unique", "stonecrust-earth-unique",
        "war-horn-basic-unique", "call-the-storm-lightning-unique",
    ];

    /// <summary>
    /// The numbers of their texts that a place stands for now; [X] is the power's in every text. Thunderbolt of Talos' "4 AP and 32 Mana before modifiers" stay
    /// digits: a place names what the caster pays, with all modifiers.
    /// </summary>
    static readonly Dictionary<string, (string Old, string New)[]> Places = new()
    {
        ["summon-imp-retinue-dark-summon"] = [("Summon 3 ", "Summon {count} "), ("gain 100% increased", "gain {1.1.amount} increased"), ("deal 30% more", "deal {1.2.amount} more")],
        ["vulcanic-charge-fire-unique"] = [("additional 50% Fire", "additional {weapon} Fire"), ("Costs 5 AP", "Costs {actionPoints} AP")],
        ["wheel-of-the-year-nature-unique"] = [("loses 10% of all basic stats for 2 turns", "loses {autumn.amount} of all basic stats for {autumn.turns} turns"), ("loses 1 AP", "loses {winter.amount} AP")],
        ["stonecrust-earth-unique"] = [("recovers 5% of", "recovers {maxHp} of")],
    };

    /// <summary>Every spell of the old game by id, in its file's order.</summary>
    public static IReadOnlyDictionary<string, JsonElement> All => LazyAll.Value;

    static readonly Lazy<IReadOnlyDictionary<string, JsonElement>> LazyAll = new(() =>
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(TestPaths.OldGame, "objects", "spells.json")));
        return new OrderedDictionary<string, JsonElement>(json.RootElement.Clone().EnumerateArray().Select(spell => KeyValuePair.Create(spell.GetProperty("id").GetString()!, spell)));
    });

    /// <summary>The place among all spells: 10, 20, … in the old file's order, so that the new ones fit between.</summary>
    static int OrderOf(string id) => (All.Keys.ToList().IndexOf(id) + 1) * 10;

    /// <summary>The seven as the game has them.</summary>
    public static IReadOnlyDictionary<string, Spell> Records => LazyRecords.Value;

    static readonly Lazy<IReadOnlyDictionary<string, Spell>> LazyRecords = new(() => new OrderedDictionary<string, Spell>(Kept.Select(id => KeyValuePair.Create(id, Convert(id)))));

    /// <summary>Each one's JSON form by its file's path below <c>Assets/Data</c>.</summary>
    public static IReadOnlyDictionary<string, byte[]> Forms() => Records.ToDictionary(spell => $"{Spell.Folder}/{spell.Key}.json", spell => RecordSerializer.ToJsonUtf8(typeof(Spell), spell.Value), StringComparer.Ordinal);

    static Spell Convert(string id)
    {
        var old = All[id];
        Known(old, id, "id", "name", "element", "tier", "type", "manaCost", "actionPoints", "priceSilver", "basePower", "primary", "secondary", "unique", "catalogueAvailable", "shopAvailable",
            "requiredCasterEnemyId", "requiredCasterEnemyIds", "description", "effects", "seasonVariants");
        var effects = old.GetProperty("effects").EnumerateArray().SelectMany(effect => Parts(effect, id)).ToList();
        var power = Number(old, "basePower");
        var hasPower = power != 0 || Value(old, "primary") is not null;
        List<SpellSeason>? seasons = Value(old, "seasonVariants") is not { } variants ? null
            : [.. variants.EnumerateObject().Select(season => new SpellSeason { Season = season.Name, Name = Text(season.Value, "name"), Parts = [.. season.Value.GetProperty("effects").EnumerateArray().SelectMany(effect => Parts(effect, id))] })];
        // The parts of a spell with seasons stood in for the first of them.
        if (seasons is not null && !RecordsEqual(effects, seasons[0].Parts))
            throw new InvalidOperationException($"{id}: its effects aren't its first season's");
        return new()
        {
            Name = Text(old, "name"), Element = Text(old, "element"), Tier = (int)Number(old, "tier"),
            Kind = effects.Any(part => part is SpellPart.Summon) ? Spell.Summon : Text(old, "type") switch { "Damage" => Spell.Damage, "Support" => Spell.Support, var type => throw new InvalidOperationException($"{id}: {type}") },
            Target = effects.Any(part => part.To == SpellPart.Target) ? Spell.Enemy : Spell.Nobody,
            // What a record didn't say was 3 (Spark aside, which said nothing either).
            ActionPoints = Value(old, "actionPoints") is { } points ? points.GetInt32() : 3, Mana = (int)Number(old, "manaCost"), PriceSilver = (int)Number(old, "priceSilver"),
            Power = hasPower ? new()
            {
                Base = power, Primary = Text(old.GetProperty("primary"), "stat"), PrimaryRatio = Number(old.GetProperty("primary"), "multiplier"),
                Secondary = Text(old.GetProperty("secondary"), "stat"), SecondaryRatio = Number(old.GetProperty("secondary"), "multiplier"),
            } : null,
            Parts = seasons is null ? effects : [], Seasons = seasons,
            Casters = Value(old, "requiredCasterEnemyId") is { } one ? [one.GetString()!] : Value(old, "requiredCasterEnemyIds") is { } several ? [.. several.EnumerateArray().Select(caster => caster.GetString()!)] : null,
            InShops = old.GetProperty("shopAvailable").GetBoolean(), InCatalogue = old.GetProperty("catalogueAvailable").GetBoolean(),
            Description = Described(id, Text(old, "description")), Order = OrderOf(id),
        };
    }

    static string Described(string id, string text)
    {
        foreach (var (old, @new) in Places.GetValueOrDefault(id, []))
            text = text.Split(old) is [var before, var after] ? before + @new + after : throw new InvalidOperationException($"{id}: \"{old}\" isn't there once");
        return text.Replace("[X]", "{power}");
    }

    static IEnumerable<SpellPart> Parts(JsonElement effect, string id)
    {
        var type = Text(effect, "type");
        // What each may say, beside its type: anything else is refused, so nothing is dropped.
        Known(effect, $"{id}, {type}", ["type", "recipient", .. type switch
        {
            "summon-friendly" => ["enemyId", "count", "maxActive", "summonMaxHpPercent", "summonAttackDamagePercent"],
            "weapon-charge-all-enemies" => ["amount", "element"],
            "all-stats-percent" => ["amount", "durationTurns"],
            _ => new[] { "amount" },
        }]);
        var to = Text(effect, "recipient");
        double Amount() => Number(effect, "amount");
        void For(string recipient, string? amount = null)
        {
            if (to != recipient || amount is not null && effect.GetProperty("amount").ToString() != amount)
                throw new InvalidOperationException($"{id}: {effect}");
        }
        switch (type)
        {
            case "damage" or "heal" when to is SpellPart.Target or SpellPart.AllEnemies or SpellPart.AllAllies:
                For(to, "power");
                yield return type == "damage" ? new SpellPart.Damage { To = to, Percent = 100 } : new SpellPart.Heal { To = to, Percent = 100 };
                break;
            case "remove-random-debuff":
                For(SpellPart.AllAllies, "0");
                yield return new SpellPart.Cure { To = to, Amount = 1 };
                break;
            case "all-stats-percent":
                For(SpellPart.AllEnemies);
                yield return new SpellPart.Lasting { To = to, Effect = new AllStatsPercent { Amount = Amount() }, Turns = (int)Number(effect, "durationTurns") };
                break;
            case "root-ap":
                For(SpellPart.AllEnemies);
                yield return new SpellPart.ActionPoints { To = to, Amount = -(int)Amount() };
                break;
            case "weapon-charge-all-enemies":
                For(SpellPart.AllEnemies);
                if (Text(effect, "element") != Text(All[id], "element"))
                    throw new InvalidOperationException($"{id}: {effect}");
                yield return new SpellPart.WeaponAttack { To = to, WeaponPercent = Amount() };
                break;
            case "seal-wound":
                For(SpellPart.Self);
                yield return new SpellPart.SealWound { MaxHpPercent = Amount() };
                break;
            case "storm-surge":
                For(SpellPart.Self);
                yield return new SpellPart.StormSurge { Amount = (int)Amount() };
                break;
            case "summon-friendly":
                For(SpellPart.Self);
                List<SpellPart> meanwhile = [];
                if (Number(effect, "summonMaxHpPercent") is not 0 and var hp)
                    meanwhile.Add(new SpellPart.Lasting { To = SpellPart.Summoned, Effect = new MaxHpPercent { Amount = hp } });
                if (Number(effect, "summonAttackDamagePercent") is not 0 and var damage)
                    meanwhile.Add(new SpellPart.Lasting { To = SpellPart.Summoned, Effect = new OutgoingAttackDamagePercent { Amount = damage, AttackKinds = ["melee", "ranged"] } });
                yield return new SpellPart.Summon { Creature = Text(effect, "enemyId"), Count = (int)Number(effect, "count"), MostActive = (int)Number(effect, "maxActive"), While = meanwhile.Count > 0 ? meanwhile : null };
                break;
            default:
                throw new InvalidOperationException($"{id}: no part says {effect}");
        }
    }

    static bool RecordsEqual(IReadOnlyList<SpellPart> one, IReadOnlyList<SpellPart> other) =>
        RecordSerializer.ToJson(new SpellSeason { Parts = one }) == RecordSerializer.ToJson(new SpellSeason { Parts = other });

    static JsonElement? Value(JsonElement of, string name) => of.TryGetProperty(name, out var value) && value.ValueKind != JsonValueKind.Null ? value : null;
    static string Text(JsonElement of, string name) => Value(of, name)?.GetString() ?? "";
    static double Number(JsonElement of, string name) => Value(of, name)?.GetDouble() ?? 0;

    static void Known(JsonElement of, string what, params string[] keys)
    {
        if (of.EnumerateObject().Select(property => property.Name).Except(keys).ToList() is { Count: > 0 } unknown)
            throw new InvalidOperationException($"{what}: the converter doesn't know {string.Join(", ", unknown)}");
    }

    // ---------- Back again ----------

    /// <summary>
    /// A spell of the seven written back in the old game's form, apart from the converter: each field of the record under its old key, so
    /// that one the converter puts in the wrong place, or that the record can't say, fails <see cref="SpellDataTests"/>.
    /// </summary>
    public static JsonObject OldForm(string id, Spell spell)
    {
        static JsonObject? Share(string attribute, double ratio) => attribute.Length == 0 ? null : new() { ["stat"] = attribute, ["multiplier"] = ratio };
        var old = new JsonObject
        {
            ["id"] = id, ["name"] = spell.Name, ["element"] = spell.Element, ["tier"] = spell.Tier, ["type"] = spell.Kind == Spell.Damage ? "Damage" : "Support", ["manaCost"] = spell.Mana,
            ["actionPoints"] = spell.ActionPoints, ["priceSilver"] = spell.PriceSilver, ["basePower"] = spell.Power?.Base ?? 0,
            ["primary"] = spell.Power is { } first ? Share(first.Primary, first.PrimaryRatio) : null, ["secondary"] = spell.Power is { } second ? Share(second.Secondary, second.SecondaryRatio) : null,
            ["catalogueAvailable"] = spell.InCatalogue, ["shopAvailable"] = spell.InShops, ["description"] = SpellDataTests.Shown(spell),
            ["effects"] = Effects(spell.Seasons is [var opening, ..] ? opening.Parts : spell.Parts, spell),
        };
        // The six of a creature's own said so.
        if (spell.Casters is { } casters)
        {
            old["unique"] = true;
            if (casters.Count == 1)
                old["requiredCasterEnemyId"] = casters[0];
            else
                old["requiredCasterEnemyIds"] = new JsonArray([.. casters.Select(caster => JsonValue.Create(caster))]);
        }
        if (spell.Seasons is { } seasons)
            old["seasonVariants"] = new JsonObject(seasons.Select(season => KeyValuePair.Create(season.Season, (JsonNode?)new JsonObject { ["name"] = season.Name, ["effects"] = Effects(season.Parts, spell) })));
        return old;
    }

    static JsonArray Effects(IReadOnlyList<SpellPart> parts, Spell spell) => new([.. parts.Select(part => (JsonNode)(part switch
    {
        SpellPart.Damage { Percent: 100 } => new JsonObject { ["type"] = "damage", ["amount"] = "power", ["recipient"] = part.To },
        SpellPart.Heal { Percent: 100 } => new JsonObject { ["type"] = "heal", ["amount"] = "power", ["recipient"] = part.To },
        SpellPart.Cure { Amount: 1, First: null, Lowers: null, Newest: null } => new() { ["type"] = "remove-random-debuff", ["amount"] = 0, ["recipient"] = part.To },
        SpellPart.Lasting { Effect: AllStatsPercent of } lasting => new() { ["type"] = "all-stats-percent", ["amount"] = of.Amount, ["durationTurns"] = lasting.Turns, ["recipient"] = part.To },
        SpellPart.ActionPoints { Amount: < 0 } points => new() { ["type"] = "root-ap", ["amount"] = -points.Amount, ["recipient"] = part.To },
        SpellPart.WeaponAttack weapon => new() { ["type"] = "weapon-charge-all-enemies", ["amount"] = weapon.WeaponPercent, ["recipient"] = part.To, ["element"] = spell.Element },
        SpellPart.SealWound wound => new() { ["type"] = "seal-wound", ["amount"] = wound.MaxHpPercent, ["recipient"] = "self" },
        SpellPart.StormSurge surge => new() { ["type"] = "storm-surge", ["amount"] = surge.Amount, ["recipient"] = "self" },
        SpellPart.Summon summon => Called(summon),
        _ => throw new InvalidOperationException($"no old effect is {part}"),
    }))]);

    static JsonObject Called(SpellPart.Summon summon)
    {
        var effect = new JsonObject { ["type"] = "summon-friendly", ["enemyId"] = summon.Creature, ["count"] = summon.Count, ["maxActive"] = summon.MostActive };
        foreach (var part in summon.While ?? [])
            effect[part is SpellPart.Lasting { To: SpellPart.Summoned, Turns: null } lasting ? lasting.Effect switch
            {
                MaxHpPercent => "summonMaxHpPercent",
                OutgoingAttackDamagePercent { AttackKinds: ["melee", "ranged"] } => "summonAttackDamagePercent",
                _ => throw new InvalidOperationException($"no old effect is {part}"),
            } : throw new InvalidOperationException($"no old effect is {part}")] = lasting.Effect switch { MaxHpPercent hp => hp.Amount, OutgoingAttackDamagePercent damage => damage.Amount, _ => 0 };
        effect["recipient"] = "self";
        return effect;
    }
}
