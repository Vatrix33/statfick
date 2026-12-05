using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Items;

/// <summary>
/// An artifact (record <c>item.artifact</c>, the kind at <c>data/items/artifacts</c>; an entry of the old
/// <c>objects/artifacts.json</c>, by its id): a worn trinket with its effects. A masterwork artifact (one with a price ramp
/// or a ramp) is made at the level it is found at (<see cref="MasterworkArtifacts"/>): its ramped numbers and price on a
/// straight line through Levels 1 and 80, its description a template. Left out: <c>look</c> and <c>placeholderArt</c> (the
/// models replace them). <c>playerSellable</c>, <c>droppable</c> and <c>shopOffer</c>, which the old loader read for every
/// item and no artifact sets, are kept for the shops and the loot (GM3-P56), their rules later milestones'.
/// </summary>
[Kind("Artifact", ItemNames.ArtifactsFolder, Rule = typeof(ArtifactNameRule))]
[Help("An artifact: a worn trinket with its effects. A masterwork artifact is made at the level it is found at, its numbers and price rising along its ramps.")]
[Record("item.artifact", 1)]
public sealed record ItemArtifact
{
    [Field(1)] [Help("name: the artifact's name (its first letter shown as a capital).")] public string Name { get; init; } = "";
    [Field(2)] [Help("rarity: the artifact's rarity.")] [Choices("common", "uncommon", "rare", "epic", "legendary", "masterwork", "exotic")]
    public string Rarity { get; init; } = "common";
    [Field(3)] [Help("priceSilver: its price in silver, a whole number (a masterwork artifact with a price ramp: the ramp's at its level instead).")] [Unit("silver")]
    public double PriceSilver { get; init; }
    [Field(4)] [Help("priceRamp: a masterwork artifact's price at Level 1 and at Level 80, two whole numbers; between and past them on the same straight line, to the nearest 100 (not set: priceSilver at every level).")]
    [Unit("silver")]
    public IReadOnlyList<double>? PriceRamp { get; init; }
    [Field(5)] [Help("description: what the catalogue says of it; a masterwork artifact's is a template, {amount} and {amount2} its first two effects' amounts and {strength} its first effect's strength at its level.")]
    public string Description { get; init; } = "";
    [Field(6)] [Help("effects: what it does while worn.")] public IReadOnlyList<Effect> Effects { get; init; } = [];
    [Field(7)] [Help("A masterwork artifact's effects that rise with its level, each with its ramp and rampDecimals (the old effects' own).")]
    public IReadOnlyList<ItemArtifactRamp> Ramps { get; init; } = [];
    [Field(8)] [Help("shopAvailable: shops can stock it.")] public bool ShopAvailable { get; init; } = true;
    [Field(9)] [Help("automaticDrop: it can drop from battles on its own.")] public bool AutomaticDrop { get; init; } = true;
    [Field(10)] [Help("catalogueAvailable: the catalogue shows it.")] public bool CatalogueAvailable { get; init; } = true;
    [Field(11)] [Help("playerSellable: the hero can sell it to a shop (the shops' rule comes in a later version of the game).")] public bool PlayerSellable { get; init; } = true;
    [Field(12)] [Help("droppable: it can drop as loot at all (the loot's rule comes in a later version of the game).")] public bool Droppable { get; init; } = true;
    [Field(13)] [Help("shopOffer: the settlement whose shop offers it for an item (not set: none; the shops' rule comes in a later version of the game).")]
    public ItemShopOffer? ShopOffer { get; init; }
    [Field(14)] [Help("Where it comes in the catalogue (artifacts.json's order): lower first, the same number by id. The game's are 10, 20, … in the old order.")]
    public int Order { get; init; }

    /// <summary>A masterwork artifact: made at a level, its plain id the Level 80 copy (app.js 3535: a price ramp or a ramp).</summary>
    public bool Levelled => PriceRamp is not null || Ramps.Count > 0;

    /// <summary>
    /// The effect kinds an artifact may hold (the old <c>parseArtifactEffects</c>' list with <c>ARTIFACT_EFFECT_KINDS</c>,
    /// app.js 252–264 and 3298–3305: 65 kinds); any other the old loader refused as an unknown kind.
    /// </summary>
    public static IReadOnlySet<Type> EffectKinds => Kinds.Value;

    static readonly Lazy<IReadOnlySet<Type>> Kinds = new(() => new HashSet<Type>(ArtifactKindNames.Select(name => Effect.Types[name])));

    /// <summary>The 65 kinds' type strings in the old lists' order.</summary>
    public static readonly IReadOnlyList<string> ArtifactKindNames =
    [
        "stat-flat", "stat-percent", "stat-permanent-percent", "max-hp-flat", "max-hp-percent", "max-mana-flat", "max-mana-percent",
        "weapon-power-flat", "weapon-power-percent", "armor-flat", "armor-percent",
        "evasion-flat", "evasion-percent", "weapon-hit-flat", "weapon-hit-percent", "weapon-crit-flat", "spell-cost-flat", "spell-cost-percent",
        "spell-power-flat", "spell-power-percent",
        "trap-limit-flat", "low-hp-turn-start-heal-percent", "low-hp-summon", "melee-hit-guard-per-rarity", "ranged-splash-percent",
        "money-percent", "exp-percent", "weapon-lifesteal-percent", "damage-lifesteal-percent", "melee-thorns-percent",
        "turn-start-heal-percent", "turn-start-mana-percent", "first-hit-guard-percent", "first-strike-damage-percent",
        "damage-percent-vs-race", "element-resistance-percent", "healing-received-percent", "healing-given-percent",
        "incoming-spell-damage-percent", "spell-hit-mana-percent", "damage-percent-vs-low-hp", "damage-percent-vs-larger-max-hp",
        "battle-start-weapon-power-percent", "free-spell-chance", "battle-start-barrier-percent", "battle-start-party-stats-percent",
        "on-hit-burn", "on-hit-slow", "on-hit-armor-shred", "turn-start-cleanse-chance", "kill-restore-percent",
        "evade-next-attack-percent", "death-save", "spell-chain-percent", "first-turn-ap", "ally-low-hp-barrier",
        "on-hit-stun-chance", "on-hit-poison", "low-hp-fury", "party-revive", "turn-start-star", "party-damage-armor-percent",
        "crit-damage-percent", "all-money-percent", "luck-per-platinum",
    ];

    /// <summary>The name has text (the old <c>name must be a nonempty string</c>).</summary>
    [Check]
    static void Named(ItemArtifact artifact, CheckContext check)
    {
        if (JsValues.Trim(artifact.Name).Length == 0)
            check.Report(RecordPath.Root.Field("name"), "the artifact has no name");
    }

    /// <summary>The price is a whole number of 0 or more (<c>priceSilver must be a nonnegative integer</c>).</summary>
    [Check]
    static void PricedInWholeSilver(ItemArtifact artifact, CheckContext check)
    {
        if (!ItemChecks.IsWholeAtLeast(artifact.PriceSilver, 0))
            check.Report(RecordPath.Root.Field("priceSilver"), $"the price is a whole number of silver, 0 or more, not {JsValues.ToJsString(artifact.PriceSilver)}");
    }

    /// <summary>
    /// A price ramp only on a masterwork, two whole numbers of 0 or more (the old <c>priceRamp gives a masterwork artifact's price
    /// at Levels 1 and 80</c>, app.js 3531); ramps only on a masterwork (<c>only masterwork artifacts have level ramps</c>, 3509).
    /// </summary>
    [Check]
    static void RampsOnMasterworks(ItemArtifact artifact, CheckContext check)
    {
        var masterwork = JsValues.ToLowerCase(artifact.Rarity) == "masterwork";
        if (artifact.PriceRamp is { } price && (!masterwork || price.Count != 2 || !price.All(value => ItemChecks.IsWholeAtLeast(value, 0))))
            check.Report(RecordPath.Root.Field("priceRamp"), masterwork
                ? "a price ramp is two whole numbers of silver, 0 or more: the prices at Levels 1 and 80"
                : "only a masterwork artifact has a price ramp");
        if (artifact.Ramps.Count > 0 && !masterwork)
            check.Report(RecordPath.Root.Field("ramps"), "only a masterwork artifact has level ramps");
    }

    /// <summary>
    /// Each ramp is of one of its effects, one ramp an effect (the old effect held one <c>ramp</c>), and gives the fields the
    /// old ramps took (<c>amount</c>, <c>strengthPercent</c>) two numbers each, with 1 or 2 decimals when it says
    /// (<c>a ramp gives a field's values at Levels 1 and 80</c>, <c>rampDecimals (1 or 2) goes with a level ramp</c>, app.js
    /// 3511–3519).
    /// </summary>
    [Check]
    static void RampsOfItsEffects(ItemArtifact artifact, CheckContext check)
    {
        var seen = new HashSet<int>();
        for (var i = 0; i < artifact.Ramps.Count; i++)
        {
            var ramp = artifact.Ramps[i];
            var at = RecordPath.Root.Field("ramps").Index(i);
            if (ramp.Effect < 0 || ramp.Effect >= artifact.Effects.Count)
                check.Report(at.Field("effect"), $"no effect {ramp.Effect}: the artifact's effects are numbered from 0 to {artifact.Effects.Count - 1}");
            else if (!seen.Add(ramp.Effect))
                check.Report(at.Field("effect"), $"effect {ramp.Effect} has a ramp already");
            foreach (var (field, pair) in ramp.Ramp)
                if (field is not ("amount" or "strengthPercent") || pair.Count != 2 || !pair.All(double.IsFinite))
                    check.Report(at.Field("ramp").Key(field), field is ("amount" or "strengthPercent")
                        ? "a ramp gives its field's values at Levels 1 and 80: two numbers"
                        : $"a ramp ramps amount or strengthPercent, not \"{field}\"");
            if (ramp.RampDecimals is { } decimals && decimals is not (1 or 2))
                check.Report(at.Field("rampDecimals"), $"a ramp rounds to 1 or 2 decimals, not {JsValues.ToJsString(decimals)}");
        }
    }

    /// <summary>A shop offer's ids are ids and its cost quantity a whole number of 1 or more (app.js 3383–3389).</summary>
    [Check]
    static void OfferedForAnItem(ItemArtifact artifact, CheckContext check)
    {
        if (artifact.ShopOffer is { } offer)
            ItemChecks.ShopOffer(offer, RecordPath.Root.Field("shopOffer"), check);
    }

    /// <summary>Each effect is one the old artifacts' loader took, with the values it took (app.js 3468–3526; <see cref="ItemChecks.ArtifactEffect"/>).</summary>
    [Check]
    static void EffectsTheLoaderTook(ItemArtifact artifact, CheckContext check)
    {
        for (var i = 0; i < artifact.Effects.Count; i++)
            ItemChecks.ArtifactEffect(artifact.Effects[i], RecordPath.Root.Field("effects").Index(i), check);
    }
}

/// <summary>
/// A masterwork artifact's ramp of one effect (record <c>item.artifact.ramp</c>; the old effect's own <c>ramp</c> and
/// <c>rampDecimals</c>, held beside the effects since the effect records are the races' and the forge's too).
/// </summary>
[Record("item.artifact.ramp", 1)]
[Help("One of a masterwork artifact's effects along the levels: its fields at Level 1 and at Level 80, between and past them on the same straight line, rounded.")]
public sealed record ItemArtifactRamp
{
    [Field(1)] [Help("The effect, by its place in the effects (the first is 0).")] public int Effect { get; init; }
    [Field(2)] [Help("ramp: each field ramped (amount or strengthPercent) with its values at Level 1 and at Level 80.")]
    public IReadOnlyDictionary<string, IReadOnlyList<double>> Ramp { get; init; } = new Dictionary<string, IReadOnlyList<double>>();
    [Field(3)] [Help("rampDecimals: the decimals the values are rounded to, 1 or 2 (not set: 1); with 2, the description shows both.")]
    public double? RampDecimals { get; init; }
}

/// <summary>
/// An item's offer in a settlement's shop (record <c>item.shop-offer</c>; the old <c>shopOffer</c> any item could have, app.js
/// 3383–3389): the same fields as the forge's <c>forge.masterwork.shop-offer</c>, which the shops' milestone (GM6) may fold
/// with it.
/// </summary>
[Record("item.shop-offer", 1)]
[Help("Where an item is offered and what it costs: a region's settlement, and a quantity of an item.")]
public sealed record ItemShopOffer
{
    [Field(1)] [Help("regionId: the region of the settlement.")] public string RegionId { get; init; } = "";
    [Field(2)] [Help("settlementId: the settlement whose shop offers it.")] public string SettlementId { get; init; } = "";
    [Field(3)] [Help("costItemId: the item it costs.")] public string CostItemId { get; init; } = "";
    [Field(4)] [Help("costQuantity: how many of the item.")] public double CostQuantity { get; init; }
}
