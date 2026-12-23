using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// The old game's visits to its shops (the oracle's <c>town-trade</c>) made again with the port's rules (GM6 step A4;
/// Docs/Game/Towns.md, "How it works"): each purchase and each sale from the state the old game was in, and the purse, the
/// pack, the favourites, the shelf and the shop's words after it. Where the port parts from it on purpose the test says why and
/// counts how often.
/// </summary>
public class OldTradeTests
{
    const string Tome = "consumable-archived-spell-";
    static readonly TradeRules Trade = new(ItemRulesTests.Rules);

    // What the old game had before an action: the port acts from there.
    sealed class Visit
    {
        public required ActorSheet Hero;
        public required List<ActorSheet> Companions;
        public required string Settlement;
        public ShopStocks Stocks = new();
        public ShopKind Shop;
        public bool Salesman;
        public int Sold;

        public TradeBonuses Bonuses => Trade.BonusesOf([Hero, .. Companions], Salesman ? 20 : 0);
    }

    static ActorSheet Sheet(JsonElement person)
    {
        var worn = new ActorEquipment();
        if (person.TryGetProperty("equipment", out var slots))
            foreach (var slot in EquipmentSlots.All)
                worn = worn.With(slot, slots.TryGetProperty(EquipmentSlots.Key(slot), out var id) ? id.GetString() : null);
        return new()
        {
            Level = person.TryGetProperty("level", out var level) ? level.GetInt32() : 1,
            Purse = PurseOf(person.TryGetProperty("purse", out var purse) ? purse : default),
            Gear = new() { Items = Ids(person, "items"), Favourites = Ids(person, "favourites"), Equipment = worn },
        };
    }

    static Purse PurseOf(JsonElement coins)
    {
        int At(int place) => coins.ValueKind == JsonValueKind.Array && place < coins.GetArrayLength() && coins[place].ValueKind == JsonValueKind.Number ? coins[place].GetInt32() : 0;
        return new() { Silver = At(0), Gold = At(1), Platinum = At(2) };
    }

    static List<string> Ids(JsonElement of, string name) => of.TryGetProperty(name, out var ids) ? [.. ids.EnumerateArray().Select(id => id.GetString()!)] : [];

    static readonly Dictionary<string, ShopKind> Shops = new() { ["blacksmith"] = ShopKind.Blacksmith, ["tailor"] = ShopKind.Tailor, ["general"] = ShopKind.General };

    // The old change of the shelves: a shelf's new counts by id, or the whole shelf, or none any more.
    static ShopStocks After(ShopStocks stocks, string settlement, JsonElement change)
    {
        if (change.ValueKind == JsonValueKind.Null)
            return new();
        var stock = stocks.Settlements.GetValueOrDefault(settlement) ?? new();
        foreach (var shelf in change.EnumerateObject().Where(shelf => Shops.ContainsKey(shelf.Name)))
        {
            var now = shelf.Name switch { "blacksmith" => stock.Blacksmith, "tailor" => stock.Tailor, _ => stock.General };
            now = shelf.Value.ValueKind switch
            {
                JsonValueKind.Array => [.. shelf.Value.EnumerateArray().Select(entry => new ShopEntry { Item = entry[0].GetString()!, Quantity = entry[1].GetInt32() })],
                JsonValueKind.Object => [.. now.Select(entry => shelf.Value.TryGetProperty(entry.Item, out var count) ? entry with { Quantity = count.GetInt32() } : entry)],
                _ => [],
            };
            stock = shelf.Name switch { "blacksmith" => stock with { Blacksmith = now }, "tailor" => stock with { Tailor = now }, _ => stock with { General = now } };
        }
        return stocks.With(settlement, stock);
    }

    static ActorSheet After(ActorSheet hero, JsonElement step)
    {
        var gear = hero.GearOrEmpty;
        if (step.TryGetProperty("pack", out _))
            gear = gear with { Items = Ids(step, "pack") };
        if (step.TryGetProperty("favourites", out _))
            gear = gear with { Favourites = Ids(step, "favourites") };
        return hero with { Gear = gear, Purse = step.TryGetProperty("purse", out var purse) ? PurseOf(purse) : hero.Purse };
    }

    [Fact]
    public void EveryPurchaseAndSaleIsTheOldShops()
    {
        int bought = 0, sold = 0, refused = 0, asked = 0, capped = 0, silent = 0, starsGone = 0, notThere = 0, tomes = 0;
        foreach (var visit in OldGameReference.Load("town-trade").Cases)
        {
            var (input, output) = (visit.Input, visit.Output);
            var name = input.GetProperty("name").GetString()!;
            if (input.GetProperty("place")[1].ValueKind == JsonValueKind.Null)
                continue;
            var now = new Visit
            {
                Hero = Sheet(input.GetProperty("hero")), Settlement = input.GetProperty("place")[1].GetString()!,
                Companions = [.. input.TryGetProperty("companions", out var companions) ? companions.EnumerateArray().Select(Sheet) : []],
                Salesman = input.GetProperty("hero").TryGetProperty("classes", out var classes) && classes.TryGetProperty("salesman", out _),
                Sold = output.GetProperty("start").TryGetProperty("sold", out var already) ? already.GetInt32() : 0,
            };
            if (output.GetProperty("start").TryGetProperty("stock", out var stock))
                now.Stocks = After(now.Stocks, now.Settlement, stock);
            foreach (var (action, step) in input.GetProperty("actions").EnumerateArray().Zip(output.GetProperty("steps").EnumerateArray()))
            {
                var what = $"{name}: {action} -> {step}";
                var id = step.TryGetProperty("id", out var picked) ? picked.GetString()! : action.TryGetProperty("id", out var given) ? given.GetString()! : "";
                var said = step.TryGetProperty("said", out var words) ? words.GetString() : null;
                var question = step.TryGetProperty("asked", out var put) ? put.GetString() : null;
                switch (action.GetProperty("do").GetString())
                {
                    case "open":
                        now.Shop = Shops[action.GetProperty("shop").GetString()!];
                        break;
                    case "go":
                        now.Settlement = action.GetProperty("settlement").GetString() ?? "";
                        break;
                    // The old game says nothing where its window was closed or showed another tab.
                    case "buy" when said is not null:
                    {
                        var purchase = Trade.Buy(now.Shop, now.Settlement, id, now.Hero, now.Stocks, now.Bonuses);
                        if (step.TryGetProperty("refused", out _))
                        {
                            Assert.NotNull(purchase.Refusal);
                            Assert.Same(now.Hero, purchase.Hero);
                            Assert.Same(now.Stocks, purchase.Stocks);
                            // Fault T 16: it spoke of coins whatever the reason was.
                            if (purchase.Refusal is PurchaseRefusal.TooFewCoins or PurchaseRefusal.TooFewItems)
                                Assert.True(said == purchase.Message, $"{what}: {purchase.Message}");
                            else
                                notThere++;
                            refused++;
                            break;
                        }
                        Assert.True(purchase.Refusal is null, $"{what}: {purchase.Refusal}");
                        Assert.True(said == purchase.Message, $"{what}: {purchase.Message}");
                        Assert.True(purchase.Hero == After(now.Hero, step), $"{what}: {purchase.Hero.Gear} {purchase.Hero.Purse}");
                        Assert.True(purchase.Stocks.Equals(After(now.Stocks, now.Settlement, step.GetProperty("stock"))), what);
                        bought++;
                        break;
                    }
                    case "sell" or "sell-all" or "sell-rest" when said is not null || question is not null:
                    {
                        var kind = action.GetProperty("do").GetString();
                        // The spells' tomes are GM7's: until then nobody buys them.
                        if (now.Shop == ShopKind.General && (kind == "sell-rest" || id.StartsWith(Tome)) && now.Hero.GearOrEmpty.Items.Any(item => item.StartsWith(Tome)))
                        {
                            tomes++;
                            now.Sold = step.GetProperty("sold").GetInt32();
                            break;
                        }
                        var there = Trade.SellableIn(now.Shop, now.Hero);
                        IReadOnlyList<ShopEntry> wanted = kind == "sell-rest" ? Trade.UnstarredIn(now.Shop, now.Hero)
                            : kind == "sell" ? [new() { Item = id, Quantity = 1 }] : [.. there.Where(entry => entry.Item == id)];
                        var sale = Trade.Sell(now.Shop, now.Hero, wanted, now.Bonuses);
                        if (step.TryGetProperty("refused", out _))
                        {
                            Assert.Equal((said, 0), (sale.Message, sale.Count));
                            Assert.Same(now.Hero, sale.Hero);
                            refused++;
                            break;
                        }
                        // GM6-5: a shop never pays more than the piece would cost the hero.
                        var full = wanted.Sum(entry => entry.Quantity * SalePriceBefore(entry.Item, now.Bonuses));
                        if (sale.Silver < full)
                        {
                            Assert.True(now.Bonuses.TreasurePercent > 0, what);
                            capped++;
                        }
                        // No visit has a sale that lost a Silver by the old game's rounding (GM6-31).
                        Assert.True(sale.Silver <= full, what);
                        // GM6-7: it asks only for a favourite and before something rare goes with others.
                        var asks = Trade.QuestionBefore(now.Shop, now.Hero, wanted, kind == "sell" ? SaleScope.One : kind == "sell-all" ? SaleScope.Row : SaleScope.Unstarred, now.Bonuses);
                        if (question is not null && asks is null)
                            silent++;
                        else if (question is not null && sale.Silver == full)
                        {
                            Assert.True(question == asks, $"{what}: {asks}");
                            asked++;
                        }
                        if (said is null)
                            break;
                        var after = After(now.Hero, step);
                        Assert.Equal(step.GetProperty("sold").GetInt32(), now.Sold += sale.Count);
                        Assert.True(sale.Hero.GearOrEmpty.Items.SequenceEqual(after.GearOrEmpty.Items), what);
                        // T 12: the star goes with the last copy.
                        var stars = after.GearOrEmpty.Favourites.Where(sale.Hero.GearOrEmpty.Items.Contains).ToList();
                        Assert.Equal(stars, sale.Hero.GearOrEmpty.Favourites.Where(sale.Hero.GearOrEmpty.Items.Contains));
                        if (sale.Hero.GearOrEmpty.Favourites.Count < after.GearOrEmpty.Favourites.Count)
                            starsGone++;
                        if (sale.Silver == full)
                            Assert.True((said, after.Purse) == (sale.Message, sale.Hero.Purse), $"{what}: {sale.Message}");
                        sold++;
                        break;
                    }
                }
                // A look gives the window's texts, not the state.
                if (action.GetProperty("do").GetString() == "look")
                    continue;
                now.Hero = After(now.Hero, step);
                if (step.TryGetProperty("stock", out var changed))
                    now.Stocks = After(now.Stocks, now.Settlement, changed);
            }
        }
        // Everything the visits hold was compared: purchases, sales and refusals, and how often each change shows.
        Assert.Equal((301, 338, 157, 67), (bought, sold, refused, asked));
        Assert.Equal((3, 63, 18, 87, 2), (capped, silent, starsGone, notThere, tomes));
    }

    // What the old shops paid: with a Treasure Seeker up to the full price.
    static double SalePriceBefore(string id, TradeBonuses bonuses)
    {
        var price = ItemRulesTests.Rules.GetOrUnavailable(id).PriceSilver;
        var paid = Math.Floor(Math.Floor(price / 2) * (1 + bonuses.SalePercent / 100));
        return bonuses.TreasurePercent > 0 ? Math.Min(price, Math.Floor(paid * (1 + bonuses.TreasurePercent / 100))) : paid;
    }
}
