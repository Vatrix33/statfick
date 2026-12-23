using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Items;

/// <summary>
/// A consumable (record <c>item.consumable</c>, the kind at <c>data/items/consumables</c>; GM6 step A2, GM6-P6; an entry of the
/// old <c>objects/consumables.json</c>, by its id): a potion, a poison, a trap or the camping supplies, used up by using it. The
/// old marks <c>potion</c>, <c>poison</c> and <c>mapAction: "camp"</c> are one <see cref="Use"/> (no mark: a trap). Left out,
/// because it follows: <c>alchemy</c> (<see cref="IsAlchemy"/>), a poison's <c>element</c> (always Nature) and the category. The
/// checks are what the old loader refused (combat.js 6352–6357 with <c>effectsUsable</c>, <see cref="AppliedEffect"/>'s) and
/// what its uses mean.
/// </summary>
[Kind("Consumable", ItemNames.ConsumablesFolder, Rule = typeof(ConsumableNameRule))]
[Help("A consumable: a potion, a poison, a trap or camping supplies. Using it uses it up.")]
[Record("item.consumable", 1)]
public sealed record ItemConsumable
{
    /// <summary>Drunk, or handed to an ally.</summary>
    public const string Potion = "potion";
    /// <summary>Thrown at an enemy, or at all of them.</summary>
    public const string Poison = "poison";
    /// <summary>Laid in a battle.</summary>
    public const string Trap = "trap";
    /// <summary>Used on the map to camp anywhere.</summary>
    public const string Camp = "camp";

    /// <summary>Not one of the ten Health and Mana Potions.</summary>
    public const string NoResource = "none";
    public const string Health = "health";
    public const string Mana = "mana";

    [Field(1)] [Help("name: the consumable's name.")] public string Name { get; init; } = "";
    [Field(2)] [Help("rarity: its rarity.")] [Choices("common", "uncommon", "rare", "epic", "legendary", "masterwork", "exotic")]
    public string Rarity { get; init; } = "common";
    [Field(3)] [Help("description: what its details say it does.")] public string Description { get; init; } = "";
    [Field(4)] [Help("priceSilver: its price in silver, a whole number.")] [Unit("silver")] public double PriceSilver { get; init; }
    [Field(5)] [Help("How it is used: drunk or handed to an ally (potion), thrown at enemies (poison), laid in a battle (trap), or used on the map to camp anywhere (camp).")]
    [Choices(Potion, Poison, Trap, Camp)]
    public string Use { get; init; } = Potion;
    [Field(6)] [Help("potionResource: a Health or a Mana Potion, always on the Apothecary's shelf from its rarity's level on (none: any other potion).")]
    [Choices(NoResource, Health, Mana)]
    public string Resource { get; init; } = NoResource;
    [Field(7)] [Help("outsideBattle: a potion that can be drunk outside a battle too, from the pack.")] public bool OutsideBattle { get; init; }
    [Field(8)] [Help("effects: what it does, in order (camping supplies have none).")] public IReadOnlyList<AppliedEffect> Effects { get; init; } = [];
    [Field(9)] [Help("Where it comes in the catalogue (consumables.json's order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }

    /// <summary>
    /// Whether the Apothecary draws it for her shelf (the old <c>alchemy</c>, true of exactly these 52): a poison, or a potion that
    /// isn't one of the ten Health and Mana Potions, which she always has.
    /// </summary>
    public bool IsAlchemy => Use == Poison || Use == Potion && Resource == NoResource;

    /// <summary>The name has text and the price is a whole number of 0 or more (combat.js 6355).</summary>
    [Check]
    static void NamedAndPriced(ItemConsumable item, CheckContext check) => ItemChecks.NamedAndPriced(item.Name, item.PriceSilver, "consumable", check);

    /// <summary>
    /// Effects, but none for camping supplies (combat.js 6353: only <c>mapAction: "camp"</c> has none); a poison's go to enemies;
    /// only a potion is a Health or Mana Potion or is drunk outside a battle.
    /// </summary>
    [Check]
    static void DoesWhatItsUseSays(ItemConsumable item, CheckContext check)
    {
        var effects = RecordPath.Root.Field("effects");
        if (item.Use == Camp && item.Effects.Count > 0)
            check.Report(effects, "camping supplies have no effects: they are used on the map");
        if (item.Use != Camp && item.Effects.Count == 0)
            check.Report(effects, "it does nothing: give it an effect");
        if (item.Use == Poison)
            for (var i = 0; i < item.Effects.Count; i++)
                if (item.Effects[i].Recipient is not (AppliedEffect.Target or AppliedEffect.AllEnemies))
                    check.Report(effects.Index(i).Field("recipient"), $"a poison is thrown at an enemy ({AppliedEffect.Target}) or at all of them ({AppliedEffect.AllEnemies})");
        if (item.Use != Potion && item.Resource != NoResource)
            check.Report(RecordPath.Root.Field("resource"), "only a potion is a Health or a Mana Potion");
        if (item.Use != Potion && item.OutsideBattle)
            check.Report(RecordPath.Root.Field("outsideBattle"), "only a potion is drunk outside a battle");
    }
}
