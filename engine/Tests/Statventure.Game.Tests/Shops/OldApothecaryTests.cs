using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// The old Apothecary (the oracle's <c>town-brewing</c>; GM6 step A6; Docs/Game/Towns.md, "How it works") beside the port's rules
/// (<see cref="AlchemyRules"/>, <see cref="TradeRules"/>): what every three ingredients make, and her visits made again, each
/// click from the state the old game was in: the purse, the pack, the favourites, the shelves, the recipes, the boxes and the
/// words after it, and what the window read. Where the port parts from it on purpose the test names the fault or decision and
/// counts the clicks.
/// </summary>
public partial class OldApothecaryTests
{
    static readonly ItemRules Items = ItemRulesTests.Rules;
    static readonly TradeRules Trade = new(Items);
    static readonly AlchemyRules Alchemy = new(Items);
    static readonly IReadOnlyList<string> EveryRecipe = [.. Items.Catalogue.Recipes.Keys];

    static IEnumerable<(JsonElement Input, JsonElement Output)> Cases => OldGameReference.Load("town-brewing").Cases;

    // ---------- What makes what ----------

    [Fact]
    public void EveryThreeIngredientsMakeWhatTheyMade()
    {
        var ids = Items.Catalogue.Ingredients.Keys.ToList();
        ActorGear pack = new() { Items = [.. ids, .. ids, .. ids] };
        foreach (var size in new[] { 2, 3 })
        {
            var old = Cases.Single(c => c.Input.TryGetProperty("every", out var every) && every.GetInt32() == size).Output;
            var found = new List<string>();
            var tried = 0;
            Next(0, Cauldron.Empty);
            Assert.Equal(old.GetProperty("tried").GetInt32(), tried);
            Assert.Equal(old.GetProperty("found").EnumerateArray().Select(row => string.Join(" ", row.EnumerateArray().Select(id => id.GetString()))), found);
            Assert.Equal(size == 3 ? 62 : 0, found.Count);

            void Next(int from, Cauldron boxes)
            {
                if (boxes.Filled.Count == size)
                {
                    tried++;
                    if (Alchemy.Makes(boxes, EveryRecipe) is { } recipe)
                        found.Add(string.Join(" ", [.. boxes.Filled, recipe]));
                    return;
                }
                for (var at = from; at < ids.Count; at++)
                    Next(at, Alchemy.Put(boxes, ids[at], pack, []).Cauldron);
            }
        }
    }

    [Fact]
    public void TheOrderInTheBoxesDoesntMatter()
    {
        var recipes = 0;
        foreach (var (input, output) in Cases.Where(c => c.Input.TryGetProperty("orders", out _)))
        {
            var three = Texts(input, "orders");
            int[][] orders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];
            var hero = new ActorSheet { Gear = new() { Items = three } };
            Assert.Equal(output.EnumerateArray().Select(id => id.GetString()), orders.Select(order =>
                Alchemy.Brew(order.Aggregate(Cauldron.Empty, (boxes, at) => Alchemy.Put(boxes, three[at], hero.GearOrEmpty, []).Cauldron), hero, EveryRecipe).Product));
            recipes++;
        }
        Assert.Equal(62, recipes);
    }

    // ---------- The visits ----------

    /// <summary>What the port does otherwise on purpose: why, and how many clicks of how many visits show it, with their names where they are few.</summary>
    static readonly Dictionary<string, string> OnPurpose = new()
    {
        ["A 14: the game can be closed on a finished potion, which was lost then"] = "1 in 1: the game closed on a finished potion",
        ["A 16, GM6-3: the open window shows the new goods at once"] = "1 in 1: the window ends with the Apothecary open",
        ["A 17: what lies in a box can't be sold"] = "2 in 2: an ingredient sold out of its box, random-3",
        ["A 18: a favourite's star goes with its last copy"] = "11 in 9",
        ["A 21: a reason where the old game was silent, BoxEmpty"] = "4 in 4",
        ["A 21: a reason where the old game was silent, BoxesFull"] = "20 in 10",
        ["A 21: a reason where the old game was silent, NotAnIngredient"] = "1 in 1: what isn't an ingredient or isn't carried",
        ["A 21: a reason where the old game was silent, UnknownRecipe"] = "2 in 2: a recipe not known, by the recipe's button, something lacking",
        ["GM6-4, A 21: nothing waits on the cauldron, so the boxes can be filled again at once"] = "4 in 1: a second before the first is taken",
        ["GM6-7: it asks first, for a favourite or something rare among many"] = "16 in 11",
        ["GM6-P4: a word where the old game was silent, AlreadyKnown"] = "1 in 1: recipes on offer",
        ["GM6-P4: a word where the old game was silent, NotThere"] = "2 in 1: a recipe that isn't on offer",
        ["T 16, GM6-P4: a refused purchase names the thing and says whether it is sold out or gone"] = "9 in 4",
    };

    [Fact]
    public void EveryVisitGoesAsItWent()
    {
        var wrong = new List<string>();
        var differs = new Dictionary<string, List<string>>();
        var done = new SortedDictionary<string, int>();
        var visits = Cases.Where(c => c.Input.TryGetProperty("name", out _)).ToList();
        Assert.Equal(92, visits.Count);
        foreach (var (input, output) in visits)
        {
            var visit = new Visit(input.GetProperty("name").GetString()!, input, output.GetProperty("start"), wrong, differs, done);
            foreach (var (action, step) in input.GetProperty("actions").EnumerateArray().Zip(output.GetProperty("steps").EnumerateArray()))
                visit.Play(action, step);
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count}\n" + string.Join("\n", wrong));
        var told = differs.ToDictionary(one => one.Key, one => $"{one.Value.Count} in {one.Value.Distinct().Count()}" + (one.Value.Distinct().Count() < 4 ? ": " + string.Join(", ", one.Value.Distinct()) : ""));
        Assert.Equal(Lines(OnPurpose), Lines(told));
        // Everything the visits hold was compared.
        Assert.Equal("boxes 199, boxes refused 72, brew 84, brew refused 68, buy 104, buy refused 12, collect 80, look at brewing 21, look at ingredients 2, look at potions 10, "
            + "look at recipes 8, look at sell 5, no button 5, recipe 17, recipe refused 22, sell 55, sell all 26, sell refused 1", string.Join(", ", done.Select(one => $"{one.Key} {one.Value}")));
    }

    static string Lines(Dictionary<string, string> of) => string.Join("\n", of.Select(one => $"{one.Key}: {one.Value}").Order(StringComparer.Ordinal));

    /// <summary>
    /// One visit. The state before each click is the old game's: the only thing the port has elsewhere is a brewed potion, which the
    /// old game kept on the cauldron until it was collected and which is at the pack's end here (GM6-4).
    /// </summary>
    sealed partial class Visit(string name, JsonElement input, JsonElement start, List<string> wrong, Dictionary<string, List<string>> differs, SortedDictionary<string, int> done)
    {
        readonly double _salePercent = input.GetProperty("hero").TryGetProperty("classes", out var classes) && classes.TryGetProperty("salesman", out _) ? 20 : 0;
        string _place = input.GetProperty("place")[1].GetString()!;
        string _menu = "";
        ActorSheet _hero = new()
        {
            Level = input.GetProperty("hero").GetProperty("level").GetInt32(), Purse = PurseOf(start.GetProperty("purse")),
            Gear = new() { Items = Texts(start, "pack"), Favourites = Texts(start, "favourites"), Equipment = new() { Artifact1 = Worn(start) } },
        };
        IReadOnlyList<string> _learned = LearnedOf(start);
        ShopStocks _stocks = Shelved(new(), input.GetProperty("place")[1].GetString()!, start);
        Cauldron _boxes = Cauldron.Empty;
        string? _waiting;
        int _sold = Number(start, "sold"), _brewed = Number(start, "brewed");
        string _click = "";

        static string? Worn(JsonElement of) => of.TryGetProperty("worn", out var worn) && worn.TryGetProperty("artifact1", out var id) ? id.GetString() : null;

        void Same(string what, string? theirs, string? ours)
        {
            if (theirs != ours)
                wrong.Add($"{name}: {_click}: {what}: \"{theirs}\", port \"{ours}\"");
        }

        void Differs(string why) => (differs.TryGetValue(why, out var names) ? names : differs[why] = []).Add(name);

        void Done(string what) => done[what] = done.GetValueOrDefault(what) + 1;

        ActorSheet Hero => _waiting is null ? _hero : _hero with { Gear = _hero.GearOrEmpty.With(_waiting) };

        public void Play(JsonElement action, JsonElement step)
        {
            _click = action.ToString();
            var kind = action.GetProperty("do").GetString()!;
            var id = Text(step, "id") ?? Text(action, "id") ?? "";
            var said = Text(step, "said");
            // No such button there: the window's to see to.
            if (step.TryGetProperty("nothing", out _) || kind == "buy-recipe" && _menu != "recipes")
            {
                Done("no button");
                return;
            }
            if (kind == "look")
            {
                Look(step);
                return;
            }
            if (step.TryGetProperty("draws", out _))
                _stocks = Shelved(_stocks, _place, step);
            var hero = Hero;
            switch (kind)
            {
                case "open":
                    (_menu, _boxes) = ("potions", Cauldron.Empty);
                    break;
                case "menu":
                    _menu = action.GetProperty("to").GetString()!;
                    break;
                case "go":
                    _place = action.GetProperty("settlement").GetString()!;
                    break;
                case "put" or "take" or "choose-recipe" when _waiting is not null:
                    Same("said", null, said);
                    Differs("GM6-4, A 21: nothing waits on the cauldron, so the boxes can be filled again at once");
                    break;
                case "put":
                    Boxes(Alchemy.Put(_boxes, id, hero.GearOrEmpty, _learned), step);
                    break;
                case "take":
                    Boxes(Alchemy.Take(_boxes, action.GetProperty("box").GetInt32()), step);
                    break;
                case "clear":
                    Boxes(AlchemyRules.Clear(), step);
                    break;
                case "choose-recipe":
                    Boxes(Alchemy.Fill(_boxes, id, hero.GearOrEmpty, _learned), step);
                    break;
                case "brew":
                    Brew(hero, step);
                    return;
                case "collect" or "close":
                    // What was brewed lay in the port's pack already.
                    Same("said", _waiting is null ? null : $"{Items.Get(_waiting)!.Name} goes into your pack.", said);
                    if (_waiting is not null)
                        Done("collect");
                    if (kind == "close")
                        _boxes = Cauldron.Empty;
                    _waiting = null;
                    After(step);
                    Same("pack", Listed(hero), Listed(_hero));
                    return;
                case "load":
                    if (_waiting is not null)
                        Differs("A 14: the game can be closed on a finished potion, which was lost then");
                    (_waiting, _boxes) = (null, Cauldron.Empty);
                    break;
                case "buy":
                    Buy(id, hero, step);
                    return;
                case "buy-recipe":
                    Learn(id, hero, step);
                    return;
                case "sell" or "sell-all":
                    Sell(id, kind == "sell-all", hero, step);
                    return;
                case "wait" or "spend":
                    break;
                default:
                    throw new NotSupportedException(_click);
            }
            After(step);
        }

        // The state after a click as the old game had it: the port acts from there.
        void After(JsonElement step)
        {
            _hero = Changed(step);
            if (step.TryGetProperty("recipes", out _))
                _learned = LearnedOf(step);
            _stocks = Shelved(_stocks, _place, step);
            (_sold, _brewed) = (Number(step, "sold", _sold), Number(step, "brewed", _brewed));
        }

        ActorSheet Changed(JsonElement step)
        {
            var gear = _hero.GearOrEmpty;
            return _hero with
            {
                Purse = step.TryGetProperty("purse", out var purse) ? PurseOf(purse) : _hero.Purse,
                Gear = gear with
                {
                    Items = step.TryGetProperty("pack", out _) ? Texts(step, "pack") : gear.Items,
                    Favourites = step.TryGetProperty("favourites", out _) ? Texts(step, "favourites") : gear.Favourites,
                },
            };
        }

        void Boxes(CauldronStep ours, JsonElement step)
        {
            var said = Text(step, "said");
            Same("refused", step.TryGetProperty("refused", out _) || said is null ? "refused" : "", ours.Refusal is null ? "" : "refused");
            if (ours.Refusal is not null)
                Assert.Same(_boxes, ours.Cauldron);
            if (said is null)
                Differs($"A 21: a reason where the old game was silent, {ours.Refusal}");
            else
                Same("said", said, ours.Message);
            Done(ours.Refusal is null ? "boxes" : "boxes refused");
            _boxes = ours.Cauldron;
        }

        void Brew(ActorSheet hero, JsonElement step)
        {
            var ours = Alchemy.Brew(_boxes, hero, _learned);
            if (_waiting is not null)
            {
                Same("said", null, Text(step, "said"));
                Differs("GM6-4, A 21: nothing waits on the cauldron, so the boxes can be filled again at once");
                return;
            }
            if (step.TryGetProperty("refused", out _))
            {
                Same("said", Text(step, "said"), ours.Message);
                Assert.True(ours is { Refusal: not null, Product: null } && ReferenceEquals(ours.Hero, hero) && ReferenceEquals(ours.Cauldron, _boxes), $"{name}: {_click}");
                Done("brew refused");
                return;
            }
            Same("refused", "", ours.Refusal?.ToString() ?? "");
            Same("brewed", Number(step, "brewed").ToString(CultureInfo.InvariantCulture), (_brewed + (ours.Product is null ? 0 : 1)).ToString(CultureInfo.InvariantCulture));
            After(step);
            (_waiting, _boxes) = (ours.Product, Cauldron.Empty);
            Same("pack", Listed(Hero), Listed(ours.Hero));
            Same("said", Text(step, "said")!.Replace(" is ready to collect.", " goes into your pack.", StringComparison.Ordinal), ours.Message);
            Same("boxes", "", string.Join(" ", ours.Cauldron.Filled));
            Stars(ours.Hero);
            Done("brew");
        }

        // A favourite's star: the old game took it off only when the last copy was drunk or handed in.
        void Stars(ActorSheet ours)
        {
            var (theirs, stars) = (Hero.GearOrEmpty.Favourites, ours.GearOrEmpty.Favourites);
            Same("favourites", string.Join(" ", theirs.Where(ours.GearOrEmpty.Items.Contains)), string.Join(" ", stars));
            if (stars.Count < theirs.Count)
                Differs("A 18: a favourite's star goes with its last copy");
            _hero = _hero with { Gear = _hero.GearOrEmpty with { Favourites = stars } };
        }

        static string Listed(ActorSheet hero) => string.Join(" ", hero.GearOrEmpty.Items);

        void Buy(string id, ActorSheet hero, JsonElement step)
        {
            var ours = Trade.Buy(ShopKind.Apothecary, _place, id, hero, _stocks, TradeBonuses.None, OldTowns.Shops.AlwaysAtApothecary(hero.Level));
            var said = Text(step, "said");
            if (step.TryGetProperty("refused", out _))
            {
                Assert.True(ReferenceEquals(ours.Hero, hero) && ReferenceEquals(ours.Stocks, _stocks), $"{name}: {_click}");
                var there = _stocks.Apothecaries.GetValueOrDefault(_place) is { } shelf && shelf.Potions.Concat(shelf.Ingredients).Any(entry => entry.Item == id);
                if (said == "That is not on the shelves.")
                {
                    Same("refusal", (there ? PurchaseRefusal.SoldOut : PurchaseRefusal.NotThere).ToString(), ours.Refusal.ToString());
                    Differs("T 16, GM6-P4: a refused purchase names the thing and says whether it is sold out or gone");
                }
                else
                {
                    Same("said", said, ours.Message);
                    Same("refusal", PurchaseRefusal.TooFewCoins.ToString(), ours.Refusal.ToString());
                }
                Done("buy refused");
                return;
            }
            Same("said", said, ours.Message);
            After(step);
            Same("purse", _hero.Purse.ToString(), ours.Hero.Purse.ToString());
            Same("pack", Sorted(Hero), Sorted(ours.Hero));
            if (_waiting is null)
                Same("pack's order", Listed(Hero), Listed(ours.Hero));
            Assert.True(_stocks.Equals(ours.Stocks), $"{name}: {_click}: the shelves");
            Done("buy");
        }

        static string Sorted(ActorSheet hero) => string.Join(" ", hero.GearOrEmpty.Items.Order(StringComparer.Ordinal));

        void Learn(string id, ActorSheet hero, JsonElement step)
        {
            var ours = Alchemy.Learn(_place, id, hero, _learned, _stocks, TradeBonuses.None);
            var said = Text(step, "said");
            if (step.TryGetProperty("refused", out _) || said is null)
            {
                Assert.True(ours.Refusal is not null && ReferenceEquals(ours.Hero, hero) && ReferenceEquals(ours.Learned, _learned), $"{name}: {_click}");
                if (said is null)
                    Differs($"GM6-P4: a word where the old game was silent, {ours.Refusal}");
                else
                    Same("said", said, ours.Message);
                Done("recipe refused");
                return;
            }
            Same("said", said, ours.Message);
            After(step);
            Same("purse", _hero.Purse.ToString(), ours.Hero.Purse.ToString());
            Same("recipes", string.Join(" ", _learned), string.Join(" ", ours.Learned));
            Done("recipe");
        }

        void Sell(string id, bool all, ActorSheet hero, JsonElement step)
        {
            if (Text(step, "said") is not { } said)
            {
                Assert.DoesNotContain(Trade.SellableIn(ShopKind.Apothecary, hero, _boxes.Filled), entry => entry.Item == id);
                Done("sell refused");
                return;
            }
            var bonuses = Trade.BonusesOf([hero], _salePercent);
            var there = Trade.SellableIn(ShopKind.Apothecary, hero, _boxes.Filled).Where(entry => entry.Item == id).ToList();
            IReadOnlyList<ShopEntry> wanted = all ? there : [new() { Item = id, Quantity = 1 }];
            var ours = Trade.Sell(ShopKind.Apothecary, hero, wanted, bonuses, _boxes.Filled);
            if (_boxes.Count(id) > 0)
            {
                Assert.Equal(hero.GearOrEmpty.Count(id) - _boxes.Count(id), there.Sum(entry => entry.Quantity));
                Differs("A 17: what lies in a box can't be sold");
                After(step);
                return;
            }
            if (Trade.QuestionBefore(ShopKind.Apothecary, hero, wanted, all ? SaleScope.Row : SaleScope.One, bonuses) is not null)
                Differs("GM6-7: it asks first, for a favourite or something rare among many");
            Same("said", said, ours.Message);
            Same("sold", Number(step, "sold").ToString(CultureInfo.InvariantCulture), (_sold + ours.Count).ToString(CultureInfo.InvariantCulture));
            After(step);
            Same("purse", _hero.Purse.ToString(), ours.Hero.Purse.ToString());
            Same("pack", Listed(Hero), Listed(ours.Hero));
            Stars(ours.Hero);
            Done(all ? "sell all" : "sell");
        }

        // ---------- What the window read ----------

        void Look(JsonElement window)
        {
            Done("look at " + _menu);
            var rows = window.TryGetProperty("rows", out var list) ? list.EnumerateArray().ToList() : [];
            string Row(JsonElement row) => $"{Text(row, "id")} | {Text(row, "about")} | {Text(row, "price")} | {string.Join(", ", Texts(row, "buttons"))}";
            var ours = _menu switch
            {
                "potions" or "ingredients" => Goods(),
                "recipes" => Alchemy.Offered(Shelves, _learned).Select(id => $"{id} | {Rare(Product(id))} {(Product(id).Consumable!.Use == ItemConsumable.Poison ? "Poison" : "Potion")} recipe | {ShopRules.FormatPrice(Alchemy.PriceOf(id, TradeBonuses.None))} | "
                    + (ShopRules.Spend(_hero.Purse, Alchemy.PriceOf(id, TradeBonuses.None)) is null ? "Cannot afford" : "Buy")),
                "brewing" => Alchemy.Known(_learned).Select(id => $"{id} | {Rare(Product(id))} {string.Join(" · ", Items.Catalogue.Recipes[id].Ingredients.Select(one => $"{Items.Get(one)!.Name} ×{_hero.GearOrEmpty.Count(one)}"))} |  | "
                    + (Alchemy.Lacking(id, _hero.GearOrEmpty).Count == 0 ? "Use" : "View")),
                _ => Sales(),
            };
            var theirs = rows.Select(Row).ToList();
            // Gone with the window that ended; the old one went on showing them.
            if (_stocks.Apothecaries.Count == 0 && _menu == "potions")
            {
                Differs("A 16, GM6-3: the open window shows the new goods at once");
                return;
            }
            Same("rows", string.Join("\n", theirs), string.Join("\n", ours));
            if (_menu == "ingredients")
                Same("rarer ones", RarerNumber().Match(Text(window, "description")!).Value, OldTowns.Shops.RarerIngredients(Shelves).ToString(CultureInfo.InvariantCulture));
            if (_menu != "brewing")
                return;
            Same("known", $"Known recipes: {Alchemy.Known(_learned).Count} of {Items.Catalogue.Recipes.Count}", Text(window, "refresh"));
            var cauldron = window.GetProperty("cauldron");
            Same("boxes", string.Join(", ", Texts(cauldron, "boxes")), string.Join(", ", _boxes.Boxes.Select((id, at) => id is null ? $"Box {at + 1}" : Items.Get(id)!.Name)));
            Same("your ingredients", string.Join(", ", Texts(cauldron, "pack").Select(chip => chip.Replace(" (off)", "", StringComparison.Ordinal))).Replace("×-1", "×0", StringComparison.Ordinal),
                string.Join(", ", Alchemy.Loose(_boxes, _hero.GearOrEmpty).Select(entry => $"{Items.Get(entry.Item)!.Name} ×{entry.Quantity}")));
            var made = Alchemy.Makes(_boxes, _learned);
            Same("field", string.Join(", ", Texts(cauldron, "field")), _waiting is not null ? $"{Items.Get(_waiting)!.Name}, Ready to collect"
                : made is not null ? $"{Product(made).Name}, These make {Product(made).Name}"
                : _boxes.Filled.Count switch { 3 => "No known recipe, These three make nothing you know", 0 => "Three ingredients", var filled => $"Add {3 - filled} more" });
        }

        ApothecaryStock Shelves => _stocks.Apothecaries.GetValueOrDefault(_place) ?? new();

        static GameItem Product(string recipe) => Items.Get(Items.Catalogue.Recipes[recipe].Product)!;

        static string Rare(GameItem item) => char.ToUpperInvariant(item.Rarity[0]) + item.Rarity[1..];

        IEnumerable<string> Goods()
        {
            var always = OldTowns.Shops.AlwaysAtApothecary(_hero.Level);
            var goods = _menu == "potions" ? always.Select(id => (id, Count: (int?)null)).Concat(Shelves.Potions.Select(entry => (entry.Item, (int?)entry.Quantity))) : Shelves.Ingredients.Select(entry => (id: entry.Item, Count: (int?)entry.Quantity));
            foreach (var (id, count) in goods)
            {
                var item = Items.Get(id)!;
                var button = Trade.Buy(ShopKind.Apothecary, _place, id, _hero, _stocks, TradeBonuses.None, always).Refusal switch
                {
                    null => "Buy",
                    PurchaseRefusal.SoldOut => "Sold out",
                    PurchaseRefusal.TooFewCoins => "Cannot afford",
                    var other => other.ToString(),
                };
                yield return $"{id} | {Rare(item)} {(item.Category == "ingredient" ? "Ingredient" : item.Consumable!.Use == ItemConsumable.Poison ? "Poison" : "Potion")} · "
                    + $"{(count is null ? "always in stock" : $"×{count} available")} · ×{_hero.GearOrEmpty.Count(id)} owned | {ShopRules.FormatPrice(TradeRules.PriceOf(item, TradeBonuses.None))} | {button}";
            }
        }

        IEnumerable<string> Sales()
        {
            var bonuses = Trade.BonusesOf([_hero], _salePercent);
            return Trade.SellableIn(ShopKind.Apothecary, _hero, _boxes.Filled).Select(entry => (entry, item: Items.Get(entry.Item)!)).Select(row =>
                $"{row.entry.Item} | {Rare(row.item)} {(row.item.Category == "ingredient" ? "Ingredient" : "Consumable")}{(_hero.GearOrEmpty.Favourites.Contains(row.entry.Item) ? " · ★ Favorite" : "")} · ×{row.entry.Quantity} sellable | "
                + $"{ShopRules.FormatPrice(TradeRules.SalePriceOf(row.item, bonuses))} each | Sell one, Sell all ({row.entry.Quantity})");
        }

        [GeneratedRegex(@"\d+")]
        private static partial Regex RarerNumber();
    }

    static string? Text(JsonElement of, string name) => of.TryGetProperty(name, out var text) ? text.GetString() : null;
    static string[] Texts(JsonElement of, string name) => of.TryGetProperty(name, out var list) ? [.. list.EnumerateArray().Select(one => one.GetString()!)] : [];
    static int Number(JsonElement of, string name, int otherwise = 0) => of.TryGetProperty(name, out var number) ? number.GetInt32() : otherwise;
    // A coin the hero has none of can be missing.
    static Purse PurseOf(JsonElement coins)
    {
        int At(int place) => coins[place].ValueKind == JsonValueKind.Number ? coins[place].GetInt32() : 0;
        return new() { Silver = At(0), Gold = At(1), Platinum = At(2) };
    }

    // The old list began with the two that everybody knows.
    static List<string> LearnedOf(JsonElement of) => [.. Texts(of, "recipes").Where(id => !Items.Catalogue.Recipes[id].KnownFromStart)];

    // The Apothecary's shelves after a change: the new counts by id, or a whole shelf, or none any more.
    static ShopStocks Shelved(ShopStocks stocks, string settlement, JsonElement step)
    {
        if (!step.TryGetProperty("stock", out var change) || !change.EnumerateObject().Any(shelf => shelf.Name is "potions" or "ingredients" or "recipes"))
            return stocks;
        if (change.EnumerateObject().Any(shelf => shelf is { Name: "potions", Value.ValueKind: JsonValueKind.Null }))
            return new();
        IReadOnlyList<ShopEntry> Shelf(string name, IReadOnlyList<ShopEntry> now) => !change.TryGetProperty(name, out var to) ? now
            : to.ValueKind == JsonValueKind.Array ? [.. to.EnumerateArray().Select(entry => new ShopEntry { Item = entry[0].GetString()!, Quantity = entry[1].GetInt32() })]
            : [.. now.Select(entry => to.TryGetProperty(entry.Item, out var count) ? entry with { Quantity = count.GetInt32() } : entry)];
        var stock = stocks.Apothecaries.GetValueOrDefault(settlement) ?? new();
        return stocks.With(settlement, stock with
        {
            Potions = Shelf("potions", stock.Potions), Ingredients = Shelf("ingredients", stock.Ingredients), Recipes = change.TryGetProperty("recipes", out _) ? Texts(change, "recipes") : stock.Recipes,
        });
    }
}
