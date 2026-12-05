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

    static void Flag(JsonObject o, string key, bool value)
    {
        if (!value)
            o[key] = false;
    }
}
