using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Shops;

/// <summary>
/// Makes the shops' goods and says how long they stay (GM6 step A3; Docs/Game/Towns.md, "How it works"): the old
/// <c>generateStock</c> (<c>old-game/scripts/shop.js</c>) and, in <c>StockMaker.Apothecary.cs</c>, the Apothecary's. Every
/// draw is taken from the source given, in the old order (GM6-P2), so a whole stock can be held to the old game's.
/// <para>
/// Goods are made when a shop is first looked into in a window and stay until it is over (<see cref="StockUp"/>), whatever is on the
/// shelves: one that couldn't be filled stays as it is (the old game made it anew at every look), and no other shop's or
/// settlement's change touches them (GM6-P5).
/// </para>
/// </summary>
public sealed partial class StockMaker(ItemRules items, ShopGoods goods, StockSettings? settings = null)
{
    const double HigherSpellChance = 0.1;
    const double TenthTierChance = 0.03;

    /// <summary>How much a castle city's shops have, and a town's: pieces and kinds, and the fewest and most of a good there is more than one of.</summary>
    sealed record Sizes(int Weapons, int Smith, int Clothes, int Goods, int Casters, int Spells, int Potions, int RarerIngredients, int Fewest, int Most);

    static readonly Sizes CastleCity = new(Weapons: 5, Smith: 9, Clothes: 6, Goods: 8, Casters: 6, Spells: 12, Potions: 8, RarerIngredients: 5, Fewest: 3, Most: 6);
    static readonly Sizes Town = new(Weapons: 3, Smith: 6, Clothes: 4, Goods: 5, Casters: 0, Spells: 0, Potions: 5, RarerIngredients: 3, Fewest: 2, Most: 4);

    static Sizes SizesOf(ShopSettlement settlement) => settlement.CastleCity ? CastleCity : Town;

    public StockSettings Settings { get; } = settings ?? new();

    /// <summary>
    /// The stocks with a settlement's goods of now: the very same stocks while its goods last, else with new ones for the hero's
    /// level (the caller then saves the game). A level gained meanwhile changes nothing before the next window.
    /// </summary>
    public ShopStocks StockUp(ShopStocks stocks, ShopSettlement settlement, double level, double minutes, Func<double> random) =>
        stocks.Settlements.TryGetValue(settlement.Id, out var kept) && !StockRules.GoodsChanged(kept.Window, minutes, Settings.WindowMinutes)
            ? stocks
            : stocks.With(settlement.Id, Make(settlement, level, random) with { Window = StockRules.Window(minutes, Settings.WindowMinutes) });

    /// <summary>
    /// A settlement's goods, in the old order of draws: its own offers, weapons, armour, clothing, the General Store's kinds, a
    /// castle city's spells, staffs and wands, then how many there are of the General Store's.
    /// </summary>
    SettlementStock Make(ShopSettlement settlement, double level, Func<double> random)
    {
        var sizes = SizesOf(settlement);
        // The settlement's own offers take places of the armour; one that can't be made leaves its place to it.
        List<string> offers = [.. ShopOffers.In(items, settlement).Select(offer => IdOf(offer, level, random)).OfType<string>()];
        // Of the weapons only staffs and wands can be Vampiric.
        var weapons = Forged(sizes.Weapons, () => items.Forge.Generate(new() { Level = level, CasterShare = 0 }, random));
        var armour = Forged(sizes.Smith - sizes.Weapons - offers.Count, () => Armour(clothing: false));
        var clothes = Forged(sizes.Clothes, () => Armour(clothing: true));
        // What is always there takes places of the General Store's (GM6-28).
        var always = goods.General.Where(good => Settings.AlwaysInGeneralStores.Contains(good.Id)).ToList();
        var drawn = StockRules.Goods(goods.General.Except(always), sizes.Goods - always.Count, level, random);
        var spells = DrawSpells(sizes.Spells, level, random);
        var casters = Forged(sizes.Casters, () => items.Forge.Generate(new() { Level = level, AllowVampiric = settlement.Vampiric, CasterShare = 1 }, random));
        return new()
        {
            Blacksmith = Single([.. offers, .. weapons, .. armour]),
            Tailor = Single(clothes),
            General = [.. drawn.Concat(always).Select(good => Several(good, sizes, random))],
            Tower = Single(casters),
            Spells = [.. spells.Select(spell => spell.Id)],
        };

        ForgeSpec Armour(bool clothing) => items.Forge.GenerateArmor(new()
        {
            Level = level, AllowVampiric = settlement.Vampiric,
            Types = [.. items.Forge.ArmorIds.Where(id => items.Forge.Tables.Armors[id].Category == "clothing" == clothing)],
        }, random);
    }

    /// <summary>What lies on the shelf for an offer: a masterwork forged at the hero's level, none when it can't be; an artifact as it is found at that level.</summary>
    string? IdOf(ShopOffer offer, double level, Func<double> random) =>
        offer.Masterwork ? Made(() => items.Forge.GenerateMasterwork(offer.Id, level, random)!)?.Id
        : items.Catalogue.Artifacts[offer.Id].Levelled ? MasterworkArtifacts.IdAt(offer.Id, level)
        : offer.Id;

    /// <summary>
    /// Forges <paramref name="count"/> pieces no two of which have the same name (two that differ only in a hidden part would read as
    /// the same). A piece that is there already, or that can't be made, is thrown away, its draws spent; after ten tries a piece and
    /// ten more the shelf stays short (<c>forgeDistinct</c>).
    /// </summary>
    List<string> Forged(int count, Func<ForgeSpec> make)
    {
        var made = new List<GameItem>();
        for (var attempt = 0; made.Count < count && attempt < count * 10 + 10; attempt++)
            if (Made(make) is { } piece && !made.Any(other => other.Name == piece.Name))
                made.Add(piece);
        return [.. made.Select(piece => piece.Id)];
    }

    /// <summary>
    /// A forged piece as its id reads, which is what the buyer gets; none when the forge can't make it or no rule can read its id. Only
    /// a mod's data does that (two mods with one code, a new type of staff), and it costs the shelf that piece alone.
    /// </summary>
    GameItem? Made(Func<ForgeSpec> make)
    {
        try
        {
            return items.Get(items.Forge.Encode(make()));
        }
        catch (ForgeRulesException)
        {
            return null;
        }
    }

    /// <summary>
    /// A Magic Tower's spells: the hero can learn all of them, but one time in ten the last is one up to ten levels above, and of
    /// the tenth tier only three times in a hundred of these.
    /// </summary>
    internal List<ShopSpell> DrawSpells(int count, double level, Func<double> random)
    {
        if (count == 0)
            return [];
        var spells = StockRules.Spells(goods.Spells.Where(spell => LearnedFrom(spell) <= level), count, level, random);
        var higher = goods.Spells.Where(spell => LearnedFrom(spell) > level && LearnedFrom(spell) <= level + 10).ToList();
        if (spells.Count > 0 && higher.Count > 0 && random() < HigherSpellChance)
        {
            var spell = StockRules.Spells(higher, 1, level, random)[0];
            if (spell.Tier != 10 || random() < TenthTierChance)
                spells[^1] = spell;
        }
        return spells;
    }

    /// <summary>The level a spell can be learned from: 1, then every ten levels a tier (<c>spellTierMinimumLevel</c>).</summary>
    static int LearnedFrom(ShopSpell spell) => Math.Max(1, (spell.Tier - 1) * 10);

    static List<ShopEntry> Single(IEnumerable<string> ids) => [.. ids.Select(id => new ShopEntry { Item = id, Quantity = 1 })];

    /// <summary>A good there are several of, with one draw.</summary>
    static ShopEntry Several(ShopGood good, Sizes sizes, Func<double> random) => new() { Item = good.Id, Quantity = StockRules.Between(sizes.Fewest, sizes.Most, random) };
}
