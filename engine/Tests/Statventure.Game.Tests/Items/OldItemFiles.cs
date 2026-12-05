using System.Text.Json;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The converter of the old item files (GM3 step 8; Docs/Game/Arms.md, "How it works", step 8): each entry of
/// <c>objects/artifacts.json</c> and <c>objects/key-items.json</c> made into its record at its path
/// (<c>data/items/artifacts/&lt;id&gt;</c>, <c>data/items/key-items/&lt;id&gt;</c>), each kind's <c>order</c> 10, 20, … in its
/// file's order, and their JSON forms, which <c>Assets/Data/data/items/</c> holds (written with
/// <c>STATVENTURE_ITEM_DATA=write</c>, <c>ItemDataTests</c>). The values are the file's as written (the loader's cleaning is
/// <see cref="ArtifactLoading"/>'s); an artifact effect's <c>ramp</c> and <c>rampDecimals</c> move to the artifact's
/// <c>ramps</c>. A key the converter doesn't know, a key the old loader required that isn't there, and a value the record
/// can't hold are refused (<see cref="InvalidDataException"/>), so nothing is dropped unseen: only the artifacts'
/// <c>look</c> and <c>placeholderArt</c> are left out (Arms.md, "The records"), and the key items' <c>type</c> (the old
/// loader made every one <c>key-item</c>) and <c>shopAvailable</c> (it refused any but false).
/// </summary>
static class OldItemFiles
{
    public static string ArtifactsFile => Path.Combine(TestPaths.OldGame, "objects", "artifacts.json");
    public static string KeyItemsFile => Path.Combine(TestPaths.OldGame, "objects", "key-items.json");

    /// <summary>The artifacts' keys the record leaves out.</summary>
    public static readonly IReadOnlyList<string> ArtifactKeysLeftOut = ["look", "placeholderArt"];

    /// <summary>The key items' keys the record leaves out.</summary>
    public static readonly IReadOnlyList<string> KeyItemKeysLeftOut = ["type", "shopAvailable"];

    static readonly Lazy<IReadOnlyList<(string Id, ItemArtifact Record)>> ArtifactList = new(() => Artifacts(File.ReadAllText(ArtifactsFile)));
    static readonly Lazy<IReadOnlyList<(string Id, ItemKeyItem Record)>> KeyItemList = new(() => KeyItems(File.ReadAllText(KeyItemsFile)));

    /// <summary>The 85 artifacts of the old file, in its order.</summary>
    public static IReadOnlyList<(string Id, ItemArtifact Record)> FileArtifacts => ArtifactList.Value;

    /// <summary>The 5 key items of the old file, in its order.</summary>
    public static IReadOnlyList<(string Id, ItemKeyItem Record)> FileKeyItems => KeyItemList.Value;

    /// <summary>Every record the converter makes, at its entry path.</summary>
    public static IReadOnlyList<(string Path, object Record)> Records =>
    [
        .. FileArtifacts.Select(e => (ItemNames.ArtifactPath(e.Id)!, (object)e.Record)),
        .. FileKeyItems.Select(e => (ItemNames.KeyItemPath(e.Id)!, (object)e.Record)),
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
