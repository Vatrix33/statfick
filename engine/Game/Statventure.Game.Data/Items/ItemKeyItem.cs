using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Items;

/// <summary>
/// A key item (record <c>item.key-item</c>, the kind at <c>data/items/key-items</c>; an entry of the old
/// <c>objects/key-items.json</c>, by its id): a quest's item with no use of its own, never in a shop (the old loader refused
/// one with <c>shopAvailable</c> other than false, so the record has no such field). Left out: its <c>type</c>, always
/// <c>key-item</c>. <c>playerSellable</c>, <c>droppable</c> and <c>automaticDrop</c>, which the old game read for any item
/// (shop.js 287, combat.js 1403, 1407), are kept, their rules later milestones'.
/// </summary>
[Kind("Key item", ItemNames.KeyItemsFolder, Rule = typeof(KeyItemNameRule))]
[Help("A key item: something a quest asks for or gives, with no use of its own, never sold in a shop.")]
[Record("item.key-item", 1)]
public sealed record ItemKeyItem
{
    [Field(1)] [Help("name: the key item's name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("rarity: its rarity.")] [Choices("common", "uncommon", "rare", "epic", "legendary", "masterwork", "exotic")]
    public string Rarity { get; init; } = "common";
    [Field(3)] [Help("description: what the catalogue says of it.")] public string Description { get; init; } = "";
    [Field(4)] [Help("priceSilver: its price in silver, a whole number.")] [Unit("silver")] public double PriceSilver { get; init; }
    [Field(5)] [Help("catalogueAvailable: the catalogue shows it.")] public bool CatalogueAvailable { get; init; } = true;
    [Field(6)] [Help("playerSellable: the hero can sell it to a shop (the shops' rule comes in a later version of the game).")] public bool PlayerSellable { get; init; } = true;
    [Field(7)] [Help("droppable: it can drop as loot at all (the loot's rule comes in a later version of the game).")] public bool Droppable { get; init; } = true;
    [Field(8)] [Help("automaticDrop: it can drop from battles on its own (the loot's rule comes in a later version of the game).")] public bool AutomaticDrop { get; init; } = true;
    [Field(9)] [Help("Where it comes in the catalogue (key-items.json's order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }

    /// <summary>The name has text and the price is a whole number of 0 or more (combat.js 6362).</summary>
    [Check]
    static void NamedAndPriced(ItemKeyItem item, CheckContext check)
    {
        if (JsValues.Trim(item.Name).Length == 0)
            check.Report(RecordPath.Root.Field("name"), "the key item has no name");
        if (!ItemChecks.IsWholeAtLeast(item.PriceSilver, 0))
            check.Report(RecordPath.Root.Field("priceSilver"), $"the price is a whole number of silver, 0 or more, not {JsValues.ToJsString(item.PriceSilver)}");
    }
}
