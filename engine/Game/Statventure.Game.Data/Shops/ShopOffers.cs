using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Shops;

/// <summary>Something one settlement alone sells, for an item instead of coins: a masterwork of the forge by its key, or an artifact by its id.</summary>
public sealed record ShopOffer(string Id, bool Masterwork, ItemOffer Terms);

/// <summary>
/// The settlements' own offers (Bloody Mary in Ravenwatch). The data has two forms of them, a masterwork's
/// (<see cref="Forge.ForgeShopOffer"/>) and an artifact's (<see cref="ItemShopOffer"/>), with the same fields; this is the one
/// place that reads both (GM3-P56).
/// </summary>
public static class ShopOffers
{
    /// <summary>
    /// What a settlement offers: the artifacts, then the masterworks (the old <c>masterworkOffers</c>), each in its data's order.
    /// One whose cost isn't a whole number of its item, 1 or more, is left out: it would give the piece away (only a mod's can be so).
    /// </summary>
    public static IReadOnlyList<ShopOffer> In(ItemRules items, ShopSettlement settlement)
    {
        var artifacts = from artifact in items.Catalogue.Artifacts
                        where artifact.Value.ShopOffer is not null
                        let offer = artifact.Value.ShopOffer
                        select new ShopOffer(artifact.Key, false, new(offer.RegionId, offer.SettlementId, offer.CostItemId, offer.CostQuantity));
        var masterworks = from masterwork in items.Forge.Tables.Masterworks
                          where masterwork.Value.ShopOffer is not null
                          let offer = masterwork.Value.ShopOffer
                          select new ShopOffer(masterwork.Key, true, new(offer.RegionId, offer.SettlementId, offer.CostItemId, offer.CostQuantity));
        return [.. artifacts.Concat(masterworks).Where(offer => offer.Terms.RegionId == settlement.RegionId && offer.Terms.SettlementId == settlement.Id
            && ItemChecks.IsWholeAtLeast(offer.Terms.CostQuantity, 1))];
    }
}
