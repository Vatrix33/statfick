using System.Text.Json;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The converter of the old item files (GM3 step 8, Docs/Game/Arms.md, "How it works", step 8; GM6 step A2, Docs/Game/Towns.md):
/// each entry of <c>objects/artifacts.json</c>, <c>objects/key-items.json</c>, <c>objects/consumables.json</c> and of
/// <c>alchemy-data.js</c>'s ingredients and recipes (JavaScript: read from the oracle's <c>town-data.json</c>, which has them
/// as loaded) made into its record at its path (<c>data/items/artifacts/&lt;id&gt;</c>, …, <c>data/alchemy/recipes/&lt;id&gt;</c>),
/// each kind's <c>order</c> 10, 20, … in its file's order, and their JSON forms, which <c>Assets/Data/data/items/</c> and
/// <c>data/alchemy/</c> hold (written with <c>STATVENTURE_ITEM_DATA=write</c>, <c>ItemDataTests</c>). The values are the file's as
/// written (the loader's cleaning is <see cref="ArtifactLoading"/>'s); an artifact effect's <c>ramp</c> and <c>rampDecimals</c>
/// move to the artifact's <c>ramps</c>. A key the converter doesn't know, a key the old loader required that isn't there, and a
/// value the record can't hold are refused (<see cref="InvalidDataException"/>), so nothing is dropped unseen: only the
/// artifacts' <c>look</c> and <c>placeholderArt</c> are left out (Arms.md, "The records"), the key items' <c>type</c> (the old
/// loader made every one <c>key-item</c>) and <c>shopAvailable</c> (it refused any but false), a consumable's <c>alchemy</c> and a
/// poison's <c>element</c> (each must be what the record says without it), and the numbers of an effect that the old battle
/// never read (<see cref="UnreadNumbers"/>). The three cures' texts and use outside a battle are the user's
/// (GM6-12, GM5-25, <see cref="Cures"/>), and so are the Triage Pouch's text (GM6-23) and "Accuracy" in place of "hit chance"
/// (GM6-64; both <see cref="OldGameReference.Reworded"/>), and what Tripwire and Paralytic Toxin take (GM5-193, <see cref="Losses"/>).
/// </summary>
static class OldItemFiles
{
    public static string ArtifactsFile => Path.Combine(TestPaths.OldGame, "objects", "artifacts.json");
    public static string KeyItemsFile => Path.Combine(TestPaths.OldGame, "objects", "key-items.json");

    /// <summary>The artifacts' keys the record leaves out.</summary>
    public static readonly IReadOnlyList<string> ArtifactKeysLeftOut = ["look", "placeholderArt"];

    /// <summary>The key items' keys the record leaves out.</summary>
    public static readonly IReadOnlyList<string> KeyItemKeysLeftOut = ["type", "shopAvailable"];

    public static string ConsumablesFile => Path.Combine(TestPaths.OldGame, "objects", "consumables.json");

    /// <summary>
    /// GM6-12 (the user, 2026-12-21): the three potions that only cure work only in a battle, where alone there is something to
    /// cure, and say so. The old descriptions as they were; the new ones add <see cref="OnlyInBattle"/> and change nothing else.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Cures = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["consumable-antidote"] = "Removes one negative effect (a poison first, if any).",
        ["consumable-clarity-draught"] = "Removes up to two negative effects.",
        ["consumable-purging-elixir"] = "Removes every negative effect; none can take hold until your next turn. The protection lasts until your next turn.",
    };

    /// <summary>
    /// What the Purging Elixir says now, before <see cref="OnlyInBattle"/>: handed to an ally it lasts through the ally's whole next
    /// turn, as every effect of one turn does (GM5-16, GM5-25), so it counts a turn as the Panacea counts its two.
    /// </summary>
    public const string PurgingElixir = "Removes every negative effect, and none can take hold. The protection lasts 1 turn.";

    public const string OnlyInBattle = " Only in battle.";

    /// <summary>What one of the <see cref="Cures"/> says now.</summary>
    public static string CureText(string id) => (id == "consumable-purging-elixir" ? PurgingElixir : Cures[id]) + OnlyInBattle;

    /// <summary>
    /// GM5-193 (the user, 2026-12-25): what these two take off their target's next turn is <see cref="LostNow"/> Action Points, as
    /// Shocked and Topple take since GM5-156; in the old game it was <see cref="LostBefore"/>, which takes nothing from an enemy
    /// with weapons. Their texts say so (<see cref="OldGameReference.Reworded"/>).
    /// </summary>
    public static readonly IReadOnlyList<string> Losses = ["consumable-tripwire", "consumable-paralytic-toxin"];

    public const double LostBefore = 1, LostNow = 2;

    /// <summary>What a consumable takes off its target's next turn, by what takes it.</summary>
    public static IReadOnlyList<double> Lost(ItemConsumable record) =>
        [.. record.Effects.Select(applied => applied.Effect).Select(effect => (effect as RootAp)?.Amount ?? (effect as TrapTripwire)?.Amount).OfType<double>()];

    /// <summary>The same consumable, taking <paramref name="amount"/> Action Points off its target's next turn.</summary>
    public static ItemConsumable Taking(ItemConsumable record, double amount) => record with
    {
        Effects = [.. record.Effects.Select(applied => applied with
        {
            Effect = applied.Effect switch
            {
                RootAp root => root with { Amount = amount },
                TrapTripwire wire => wire with { Amount = amount },
                var other => other,
            },
        })],
    };

    /// <summary>
    /// The old applied effects' numbers nothing read, by the effect's type: an immunity's, a Weighted Net's and Undying's
    /// <c>amount: 1</c>, and a turn's restore's <c>amount: 0</c> (its shares are <c>hp</c> and <c>mana</c>).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, double> UnreadNumbers = new Dictionary<string, double>(StringComparer.Ordinal)
    {
        ["debuff-immune"] = 1, ["control-immune"] = 1, ["undying"] = 1, ["trap-weighted-net"] = 1, ["turn-start-restore-percent"] = 0,
    };

    static readonly Lazy<IReadOnlyList<(string Id, ItemArtifact Record)>> ArtifactList = new(() => Artifacts(OldGameReference.Reword(File.ReadAllText(ArtifactsFile))));
    static readonly Lazy<IReadOnlyList<(string Id, ItemKeyItem Record)>> KeyItemList = new(() => KeyItems(File.ReadAllText(KeyItemsFile)));

    static readonly Lazy<IReadOnlyList<(string Id, ItemConsumable Record)>> ConsumableList = new(() => Consumables(OldGameReference.Reword(File.ReadAllText(ConsumablesFile))));
    static readonly Lazy<IReadOnlyList<(string Id, ItemIngredient Record)>> IngredientList = new(() =>
        [.. AlchemyOracle.Ingredients.Select((raw, i) => Ingredient(raw, (i + 1) * 10, $"ingredient {i + 1}"))]);
    static readonly Lazy<IReadOnlyList<(string Id, AlchemyRecipe Record)>> RecipeList = new(() =>
        [.. AlchemyOracle.Recipes.Select((raw, i) => Recipe(raw, AlchemyOracle.StartingRecipes, (i + 1) * 10, $"recipe {i + 1}"))]);

    /// <summary>The 85 artifacts of the old file, in its order.</summary>
    public static IReadOnlyList<(string Id, ItemArtifact Record)> FileArtifacts => ArtifactList.Value;

    /// <summary>The 5 key items of the old file, in its order.</summary>
    public static IReadOnlyList<(string Id, ItemKeyItem Record)> FileKeyItems => KeyItemList.Value;

    /// <summary>The 71 consumables of the old file, in its order.</summary>
    public static IReadOnlyList<(string Id, ItemConsumable Record)> FileConsumables => ConsumableList.Value;

    /// <summary>The 56 ingredients of alchemy-data.js, in its order.</summary>
    public static IReadOnlyList<(string Id, ItemIngredient Record)> FileIngredients => IngredientList.Value;

    /// <summary>The 62 recipes of alchemy-data.js, in its order.</summary>
    public static IReadOnlyList<(string Id, AlchemyRecipe Record)> FileRecipes => RecipeList.Value;

    /// <summary>Every record the converter makes, at its entry path.</summary>
    public static IReadOnlyList<(string Path, object Record)> Records =>
    [
        .. FileArtifacts.Select(e => (ItemNames.ArtifactPath(e.Id)!, (object)e.Record)),
        .. FileKeyItems.Select(e => (ItemNames.KeyItemPath(e.Id)!, (object)e.Record)),
        .. FileConsumables.Select(e => (ItemNames.ConsumablePath(e.Id)!, (object)e.Record)),
        .. FileIngredients.Select(e => (ItemNames.IngredientPath(e.Id)!, (object)e.Record)),
        .. FileRecipes.Select(e => (ItemNames.RecipePath(e.Id)!, (object)e.Record)),
    ];

    /// <summary>Each record's JSON form by its file's path below <c>Assets/Data</c> (<c>data/items/artifacts/artifact-….json</c>).</summary>
    public static IReadOnlyDictionary<string, byte[]> Forms() =>
        Records.ToDictionary(r => r.Path + ".json", r => RecordSerializer.ToJsonUtf8(r.Record.GetType(), r.Record), StringComparer.Ordinal);

    public static IReadOnlyList<(string Id, ItemArtifact Record)> Artifacts(string text)
    {
        using var document = JsonDocument.Parse(text);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("artifacts.json isn't a list");
        return [.. document.RootElement.EnumerateArray().Select((raw, i) => Artifact(raw, (i + 1) * 10, $"artifact {i + 1}"))];
    }

    public static IReadOnlyList<(string Id, ItemKeyItem Record)> KeyItems(string text)
    {
        using var document = JsonDocument.Parse(text);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("key-items.json isn't a list");
        return [.. document.RootElement.EnumerateArray().Select((raw, i) => KeyItem(raw, (i + 1) * 10, $"key item {i + 1}"))];
    }

    public static IReadOnlyList<(string Id, ItemConsumable Record)> Consumables(string text)
    {
        using var document = JsonDocument.Parse(text);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("consumables.json isn't a list");
        return [.. document.RootElement.EnumerateArray().Select((raw, i) => Consumable(raw, (i + 1) * 10, $"consumable {i + 1}"))];
    }

    /// <summary>An old artifact entry as its id and record.</summary>
    public static (string Id, ItemArtifact Record) Artifact(JsonElement raw, int order, string where)
    {
        Known(raw, where, "id", "name", "rarity", "priceSilver", "description", "effects", "shopAvailable", "automaticDrop", "catalogueAvailable",
            "playerSellable", "droppable", "shopOffer", "priceRamp", "look", "placeholderArt");
        var effects = new List<Effect>();
        var ramps = new List<ItemArtifactRamp>();
        var list = Required(raw, "effects", where);
        if (list.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"{where}: effects isn't a list");
        foreach (var (effect, i) in list.EnumerateArray().Select((e, i) => (e, i)))
        {
            var at = $"{where}'s effect {i + 1}";
            if (effect.ValueKind != JsonValueKind.Object || !effect.TryGetProperty("amount", out var amount) || amount.ValueKind != JsonValueKind.Number)
                throw new InvalidDataException($"{at}: an artifact's effect has a numeric amount");
            effects.Add(OldEffects.FromOld(effect, at, ["ramp", "rampDecimals"]));
            var hasRamp = effect.TryGetProperty("ramp", out var ramp) && ramp.ValueKind != JsonValueKind.Null;
            var hasDecimals = effect.TryGetProperty("rampDecimals", out var decimals) && decimals.ValueKind != JsonValueKind.Null;
            if (hasDecimals && !hasRamp)
                throw new InvalidDataException($"{at}: rampDecimals without a ramp");
            if (!hasRamp)
                continue;
            if (ramp.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException($"{at}: a ramp isn't an object of fields");
            var fields = new OrderedDictionary<string, IReadOnlyList<double>>(StringComparer.Ordinal);
            foreach (var field in ramp.EnumerateObject())
                fields.Add(field.Name, Numbers(field.Value, $"{at}'s ramp of {field.Name}"));
            ramps.Add(new ItemArtifactRamp { Effect = i, Ramp = fields, RampDecimals = hasDecimals ? Number(decimals, $"{at}'s rampDecimals") : null });
        }
        var record = new ItemArtifact
        {
            Name = Text(raw, "name", where), Rarity = Text(raw, "rarity", where), PriceSilver = Number(Required(raw, "priceSilver", where), $"{where}'s priceSilver"),
            PriceRamp = raw.TryGetProperty("priceRamp", out var priceRamp) && priceRamp.ValueKind != JsonValueKind.Null ? Numbers(priceRamp, $"{where}'s priceRamp") : null,
            Description = Text(raw, "description", where), Effects = effects, Ramps = ramps,
            ShopAvailable = Flag(raw, "shopAvailable"), AutomaticDrop = Flag(raw, "automaticDrop"), CatalogueAvailable = Flag(raw, "catalogueAvailable"),
            PlayerSellable = Flag(raw, "playerSellable"), Droppable = Flag(raw, "droppable"),
            ShopOffer = raw.TryGetProperty("shopOffer", out var offer) && offer.ValueKind != JsonValueKind.Null ? ShopOffer(offer, $"{where}'s shopOffer") : null,
            Order = order,
        };
        return (Text(raw, "id", where), record);
    }

    /// <summary>An old key-item entry as its id and record (its <c>shopAvailable</c> must be false, as the old loader required).</summary>
    public static (string Id, ItemKeyItem Record) KeyItem(JsonElement raw, int order, string where)
    {
        Known(raw, where, "id", "name", "type", "rarity", "description", "priceSilver", "catalogueAvailable", "shopAvailable", "playerSellable", "droppable", "automaticDrop");
        if (!raw.TryGetProperty("shopAvailable", out var shops) || shops.ValueKind != JsonValueKind.False)
            throw new InvalidDataException($"{where}: a key item's shopAvailable is false");
        var record = new ItemKeyItem
        {
            Name = Text(raw, "name", where), Rarity = Text(raw, "rarity", where), Description = Text(raw, "description", where),
            PriceSilver = Number(Required(raw, "priceSilver", where), $"{where}'s priceSilver"), CatalogueAvailable = Flag(raw, "catalogueAvailable"),
            PlayerSellable = Flag(raw, "playerSellable"), Droppable = Flag(raw, "droppable"), AutomaticDrop = Flag(raw, "automaticDrop"), Order = order,
        };
        return (Text(raw, "id", where), record);
    }

    /// <summary>An old consumable entry as its id and record: its marks as one use, the three cures as GM6-12 has them.</summary>
    public static (string Id, ItemConsumable Record) Consumable(JsonElement raw, int order, string where)
    {
        Known(raw, where, "id", "name", "description", "rarity", "priceSilver", "effects", "alchemy", "potion", "outsideBattle", "poison", "element", "potionResource", "mapAction");
        var id = Text(raw, "id", where);
        var (potion, poison, camp) = (Mark(raw, "potion", where), Mark(raw, "poison", where), raw.TryGetProperty("mapAction", out var action));
        if (camp && action.GetString() != "camp")
            throw new InvalidDataException($"{where}: a map action the port doesn't have: {action}");
        if ((potion ? 1 : 0) + (poison ? 1 : 0) + (camp ? 1 : 0) > 1)
            throw new InvalidDataException($"{where}: more than one use");
        var resource = raw.TryGetProperty("potionResource", out var which)
            ? which.GetString() switch
            {
                "hp" => ItemConsumable.Health,
                "mana" => ItemConsumable.Mana,
                _ => throw new InvalidDataException($"{where}: a potionResource the port doesn't have: {which}"),
            }
            : ItemConsumable.NoResource;
        var list = Required(raw, "effects", where);
        if (list.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException($"{where}: effects isn't a list");
        var record = new ItemConsumable
        {
            Name = Text(raw, "name", where), Rarity = Text(raw, "rarity", where), Description = Text(raw, "description", where),
            PriceSilver = Number(Required(raw, "priceSilver", where), $"{where}'s priceSilver"),
            Use = potion ? ItemConsumable.Potion : poison ? ItemConsumable.Poison : camp ? ItemConsumable.Camp : ItemConsumable.Trap,
            Resource = resource, OutsideBattle = Mark(raw, "outsideBattle", where),
            Effects = [.. list.EnumerateArray().Select((e, i) => Applied(e, $"{where}'s effect {i + 1}"))], Order = order,
        };
        if (record.IsAlchemy != Mark(raw, "alchemy", where))
            throw new InvalidDataException($"{where}: alchemy isn't what its use says");
        if ((raw.TryGetProperty("element", out var element) ? element.GetString() : null) != (poison ? "nature" : null))
            throw new InvalidDataException($"{where}: a poison's element, and only a poison's, is nature");
        if (Cures.TryGetValue(id, out var text))
        {
            if (record.Description != text || !record.OutsideBattle)
                throw new InvalidDataException($"{where}: not the cure GM6-12 was asked about");
            record = record with { Description = CureText(id), OutsideBattle = false };
        }
        if (Losses.Contains(id))
        {
            if (Lost(record) is not [LostBefore])
                throw new InvalidDataException($"{where}: it doesn't take what GM5-193 was asked about");
            record = Taking(record, LostNow);
        }
        return (id, record);
    }

    /// <summary>An old applied effect (keyed <c>type</c>, its receiver, turns and aftermath among its members) as its record.</summary>
    static AppliedEffect Applied(JsonElement raw, string where) => new()
    {
        Effect = Bare(raw, where),
        Recipient = Text(raw, "recipient", where),
        DurationTurns = OldEffects.IsLaidWithTurns(raw) ? null : Turns(raw, where),
        Aftermath = raw.TryGetProperty("aftermath", out var aftermath)
            ? [.. aftermath.EnumerateArray().Select((e, i) => new EffectAftermath { Effect = Bare(e, $"{where}'s aftermath {i + 1}"), DurationTurns = Turns(e, where) ?? 1 })]
            : [],
    };

    static int? Turns(JsonElement raw, string where)
    {
        if (!raw.TryGetProperty("durationTurns", out var turns))
            return null;
        var number = Number(turns, $"{where}'s durationTurns");
        return number == Math.Floor(number) ? (int)number : throw new InvalidDataException($"{where}: durationTurns isn't whole");
    }

    static Effect Bare(JsonElement raw, string where)
    {
        var skip = new List<string> { "recipient", "aftermath" };
        if (!OldEffects.IsLaidWithTurns(raw))
            skip.Add("durationTurns");
        if (UnreadNumbers.TryGetValue(Text(raw, "type", where), out var unread))
            skip.Add(Number(Required(raw, "amount", where), where) == unread ? "amount" : throw new InvalidDataException($"{where}: an amount nothing read isn't {unread}"));
        return OldEffects.FromOld(raw, where, skip, "type");
    }

    /// <summary>An ingredient of alchemy-data.js as its id and record (its category and drawing are app.js's).</summary>
    public static (string Id, ItemIngredient Record) Ingredient(JsonElement raw, int order, string where)
    {
        Known(raw, where, "id", "name", "rarity", "priceSilver", "description", "category", "type", "shopAvailable", "catalogueAvailable");
        return (Text(raw, "id", where), new()
        {
            Name = Text(raw, "name", where), Rarity = Text(raw, "rarity", where), Description = Text(raw, "description", where),
            PriceSilver = Number(Required(raw, "priceSilver", where), $"{where}'s priceSilver"), Order = order,
        });
    }

    /// <summary>A recipe of alchemy-data.js as its id (its product's) and record; the product's name, rarity and price are the consumable's.</summary>
    public static (string Id, AlchemyRecipe Record) Recipe(JsonElement raw, IReadOnlyCollection<string> starting, int order, string where)
    {
        Known(raw, where, "id", "ingredients", "name", "rarity", "price");
        var id = Text(raw, "id", where);
        return (id, new()
        {
            Product = id, Ingredients = [.. Required(raw, "ingredients", where).EnumerateArray().Select(i => i.GetString()!)],
            KnownFromStart = starting.Contains(id), Order = order,
        });
    }

    /// <summary>A mark of the old files: true or not there.</summary>
    static bool Mark(JsonElement value, string key, string where) => value.TryGetProperty(key, out var mark)
        && (mark.ValueKind == JsonValueKind.True ? true : throw new InvalidDataException($"{where}: {key} isn't true"));

    static ItemShopOffer ShopOffer(JsonElement offer, string where)
    {
        if (offer.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException($"{where}: not an object");
        Known(offer, where, "regionId", "settlementId", "costItemId", "costQuantity");
        return new()
        {
            RegionId = Text(offer, "regionId", where), SettlementId = Text(offer, "settlementId", where), CostItemId = Text(offer, "costItemId", where),
            CostQuantity = Number(Required(offer, "costQuantity", where), $"{where}'s costQuantity"),
        };
    }

    static void Known(JsonElement value, string where, params string[] keys)
    {
        if (value.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException($"{where}: not an object");
        foreach (var p in value.EnumerateObject())
            if (!keys.Contains(p.Name, StringComparer.Ordinal))
                throw new InvalidDataException($"{where}: an old key the converter doesn't know: {p.Name}");
    }

    static JsonElement Required(JsonElement value, string key, string where) =>
        value.TryGetProperty(key, out var member) ? member : throw new InvalidDataException($"{where}: no {key}");

    static string Text(JsonElement value, string key, string where) =>
        Required(value, key, where) is { ValueKind: JsonValueKind.String } text ? text.GetString()! : throw new InvalidDataException($"{where}: {key} isn't a text");

    static double Number(JsonElement value, string where) =>
        value.ValueKind == JsonValueKind.Number ? value.GetDouble() : throw new InvalidDataException($"{where}: not a number");

    static IReadOnlyList<double> Numbers(JsonElement value, string where) =>
        value.ValueKind == JsonValueKind.Array ? [.. value.EnumerateArray().Select(n => Number(n, where))] : throw new InvalidDataException($"{where}: not a list");

    /// <summary>A flag as the old loader read it: <c>!== false</c> (absent, or anything but false, is true).</summary>
    static bool Flag(JsonElement value, string key) => !(value.TryGetProperty(key, out var flag) && flag.ValueKind == JsonValueKind.False);
}
