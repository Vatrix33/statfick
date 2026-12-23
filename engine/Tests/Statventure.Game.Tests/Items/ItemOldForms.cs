using System.Text.Json.Nodes;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// The items' records written back in the old files' forms (GM3 step 8), for the tests that hold each record to its old
/// entry (<c>ItemDataTests</c>): each field under its old key, a flag only when false (the old files write it so but a key
/// item's <c>catalogueAvailable</c>, always written), an effect as <see cref="OldEffects.ToOld"/> writes it with its ramp
/// put back. Written apart from the converter (<see cref="OldItemFiles"/>), so a field the converter puts in the wrong
/// place fails here; compared with <see cref="ForgeOldForms.Difference"/>.
/// </summary>
static class ItemOldForms
{
    public static JsonObject Artifact(string id, ItemArtifact a)
    {
        var o = new JsonObject { ["id"] = id, ["name"] = a.Name, ["rarity"] = a.Rarity, ["priceSilver"] = a.PriceSilver, ["description"] = a.Description };
        var effects = new JsonArray();
        for (var i = 0; i < a.Effects.Count; i++)
        {
            var effect = OldEffects.ToOld(a.Effects[i]);
            foreach (var ramp in a.Ramps.Where(r => r.Effect == i))
            {
                var fields = new JsonObject();
                foreach (var (field, pair) in ramp.Ramp)
                    fields[field] = new JsonArray([.. pair.Select(v => (JsonNode)JsonValue.Create(v))]);
                effect["ramp"] = fields;
                if (ramp.RampDecimals is { } decimals)
                    effect["rampDecimals"] = decimals;
            }
            effects.Add(effect);
        }
        o["effects"] = effects;
        if (a.PriceRamp is { } priceRamp)
            o["priceRamp"] = new JsonArray([.. priceRamp.Select(v => (JsonNode)JsonValue.Create(v))]);
        Flag(o, "shopAvailable", a.ShopAvailable);
        Flag(o, "automaticDrop", a.AutomaticDrop);
        Flag(o, "catalogueAvailable", a.CatalogueAvailable);
        Flag(o, "playerSellable", a.PlayerSellable);
        Flag(o, "droppable", a.Droppable);
        if (a.ShopOffer is { } offer)
            o["shopOffer"] = new JsonObject
            {
                ["regionId"] = offer.RegionId, ["settlementId"] = offer.SettlementId, ["costItemId"] = offer.CostItemId, ["costQuantity"] = offer.CostQuantity,
            };
        return o;
    }

    public static JsonObject KeyItem(string id, ItemKeyItem k)
    {
        var o = new JsonObject
        {
            ["id"] = id, ["name"] = k.Name, ["rarity"] = k.Rarity, ["description"] = k.Description, ["priceSilver"] = k.PriceSilver,
            ["catalogueAvailable"] = k.CatalogueAvailable,
        };
        Flag(o, "playerSellable", k.PlayerSellable);
        Flag(o, "droppable", k.Droppable);
        Flag(o, "automaticDrop", k.AutomaticDrop);
        return o;
    }

    /// <summary>A consumable's old entry: its use as its marks, <c>alchemy</c> and a poison's <c>element</c> as they follow from it, a flag only when true.</summary>
    public static JsonObject Consumable(string id, ItemConsumable c)
    {
        var o = new JsonObject { ["id"] = id, ["name"] = c.Name, ["description"] = c.Description, ["rarity"] = c.Rarity, ["priceSilver"] = c.PriceSilver };
        if (c.Use == "potion")
            o["potion"] = true;
        if (c.Use == "poison")
            (o["poison"], o["element"]) = (true, "nature");
        if (c.Use == "camp")
            o["mapAction"] = "camp";
        if (c.Resource != "none")
            o["potionResource"] = c.Resource == "health" ? "hp" : c.Resource;
        if (c.IsAlchemy)
            o["alchemy"] = true;
        if (c.OutsideBattle)
            o["outsideBattle"] = true;
        o["effects"] = new JsonArray([.. c.Effects.Select(applied =>
        {
            var effect = Applied(applied.Effect);
            effect["recipient"] = applied.Recipient;
            if (applied.DurationTurns is { } turns)
                effect["durationTurns"] = turns;
            if (applied.Aftermath.Count > 0)
                effect["aftermath"] = new JsonArray([.. applied.Aftermath.Select(after =>
                {
                    var toll = Applied(after.Effect);
                    toll["durationTurns"] = after.DurationTurns;
                    return (JsonNode)toll;
                })]);
            return (JsonNode)effect;
        })]);
        return o;
    }

    /// <summary>An applied effect's old object, keyed <c>type</c>, with the number nothing read (<see cref="OldItemFiles.UnreadNumbers"/>) back in its place.</summary>
    static JsonObject Applied(Statventure.Game.Data.Effects.Effect effect)
    {
        var old = OldEffects.ToOld(effect);
        old.Remove("kind");
        old["type"] = effect.Type;
        if (OldItemFiles.UnreadNumbers.TryGetValue(effect.Type, out var unread))
            old["amount"] = unread;
        return old;
    }

    public static JsonObject Ingredient(string id, ItemIngredient i) => new()
    {
        ["id"] = id, ["name"] = i.Name, ["rarity"] = i.Rarity, ["priceSilver"] = i.PriceSilver, ["description"] = i.Description,
        ["category"] = "ingredient", ["type"] = "ingredient", ["catalogueAvailable"] = true, ["shopAvailable"] = false,
    };

    static void Flag(JsonObject o, string key, bool value)
    {
        if (!value)
            o[key] = false;
    }
}
