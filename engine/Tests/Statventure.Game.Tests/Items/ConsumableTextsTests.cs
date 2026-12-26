using System.Net;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Screens.Catalogue;
using Statventure.Game.Screens.Inventory;

namespace Statventure.Game.Tests;

/// <summary>
/// The consumables' and ingredients' words and what the shops draw from them (GM6 step A2; Docs/Game/Towns.md, "How it
/// works", step A2) against the old game's (<c>town-data.json</c>, <see cref="AlchemyOracle"/>): each one as an item, its
/// effects in words, its details, where an ingredient is found, the General Store's and the Apothecary's pools, and the
/// recipe three ingredients make.
/// </summary>
public class ConsumableTextsTests
{
    static ItemRules Rules => ItemRulesTests.Rules;

    static string[] Details(string id)
    {
        var hero = new ActorSheet { Race = "human", Level = 40, Attributes = AttributeSet.All(50) };
        var state = new InventoryState(Rules, hero, Rules.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces)), DevMode: false);
        var markup = InventoryMarkup.Details(Rules.GetOrUnavailable(id), state);
        return [.. Regex.Split(markup, "<[^>]*>").Select(text => WebUtility.HtmlDecode(text).Trim()).Where(text => text.Length > 0)];
    }

    /// <summary>
    /// Every consumable is the old game's item (its name, rarity, price, category and labels; in the shops, sold by the hero for
    /// half) with the old details; the three cures' with GM6-12's description and without "also outside battle, from your pack", a
    /// trap's and Camping Supplies' with what they are in place of "Consumable", over the name, as the badge (GM6-75) and in the line under it (GM6-78).
    /// </summary>
    [Fact]
    public void EveryConsumableIsTheOldItemWithItsDetails()
    {
        var named = new List<string>();
        foreach (var shown in AlchemyOracle.ShownConsumables)
        {
            var id = shown.GetProperty("id").GetString()!;
            var item = Rules.Get(id);
            Assert.NotNull(item);
            Assert.False(item.Unavailable);
            Assert.Equal((shown.GetProperty("name").GetString(), shown.GetProperty("rarity").GetString(), shown.GetProperty("priceSilver").GetDouble(), "consumable", "consumable"),
                (item.Name, item.Rarity, item.PriceSilver, item.Category, item.Type));
            Assert.True(item.ShopAvailable && item.CatalogueAvailable && item.PlayerSellable && item.Droppable);
            var expected = AlchemyOracle.Details(shown);
            if (OldItemFiles.Cures.TryGetValue(id, out var old))
                expected = [.. expected.Select(text => text == old ? OldItemFiles.CureText(id) : text.Replace(" · also outside battle, from your pack", ""))];
            // (GM5-194.)
            if (id == "consumable-paralytic-toxin")
                expected = [.. expected.Select(text => text.Replace(" · half strength on bosses", ""))];
            if (expected.Contains("Consumable"))
            {
                var kind = id == "consumable-camping-supplies" ? "Supplies" : "Trap";
                Assert.Equal(["CONSUMABLE", "Consumable"], expected.Where(text => text.Equals("Consumable", StringComparison.OrdinalIgnoreCase)));
                expected = [.. expected.Select(text => text switch
                {
                    "Consumable" => kind,
                    "CONSUMABLE" => kind.ToUpperInvariant(),
                    "Consumable · 1 AP in combat" => "Trap · 1 AP in battle",
                    "Travel consumable · Used from the regional map" => "Supplies · Used from the regional map",
                    _ => text,
                })];
                named.Add(kind);
            }
            Assert.Equal(expected, Details(id));
        }
        Assert.Equal((8, 1), (named.Count(kind => kind == "Trap"), named.Count(kind => kind == "Supplies")));
        Assert.Equal(71, AlchemyOracle.ShownConsumables.Count);
    }

    /// <summary>Every ingredient is the old game's item with the old details, where it is found among them; no shop's general goods, but in Dev Mode's catalogue.</summary>
    [Fact]
    public void EveryIngredientIsTheOldItemWithItsDetails()
    {
        foreach (var shown in AlchemyOracle.ShownIngredients)
        {
            var id = shown.GetProperty("id").GetString()!;
            var item = Rules.Get(id);
            Assert.NotNull(item);
            Assert.Equal((shown.GetProperty("name").GetString(), shown.GetProperty("rarity").GetString(), shown.GetProperty("priceSilver").GetDouble(), "ingredient", "ingredient"),
                (item.Name, item.Rarity, item.PriceSilver, item.Category, item.Type));
            Assert.False(item.ShopAvailable);
            Assert.True(item.CatalogueAvailable && item.PlayerSellable);
            Assert.Equal(AlchemyOracle.Details(shown), Details(id));
        }
        Assert.Equal(56, AlchemyOracle.ShownIngredients.Count);
        // One the old tables don't know (a mod's) has no such line.
        Assert.Null(IngredientSources.Text("ingredient-of-a-mod"));
    }

    /// <summary>What a consumable's effects say in words is what the old <c>describeEffects</c> said, for all 71, but for a heal's or a restoring's fixed part (GM6-42).</summary>
    [Fact]
    public void TheEffectsAreTheOldWords()
    {
        var fixedParts = 0;
        foreach (var shown in AlchemyOracle.ShownConsumables)
        {
            var consumable = Rules.Catalogue.Consumables[shown.GetProperty("id").GetString()!];
            var words = EffectWords.Of(consumable.Effects.Select(e => e.Effect));
            foreach (var part in consumable.Effects.Select(e => e.Effect switch { Heal { Amount: > 0 } e1 => $"{e1.Amount} HP + ", RestoreMana { Amount: > 0 } e1 => $"{e1.Amount} Mana + ", _ => "" }).Where(part => part.Length > 0))
            {
                Assert.Contains(part, words);
                words = words.Replace(part, "");
                fixedParts++;
            }
            Assert.Equal(shown.GetProperty("inWords").GetString(), words);
        }
        Assert.Equal(10, fixedParts);
    }

    /// <summary>The old <c>describeEffect</c>'s branches that no consumable of the game reaches (a mod's can, and an Assimilator's meals).</summary>
    [Theory]
    [MemberData(nameof(OtherWords))]
    public void TheWordsNoConsumableHasAreTheOldOnesToo(Effect effect, string words) => Assert.Equal(words, EffectWords.Of(effect));

    public static TheoryData<Effect, string> OtherWords => new()
    {
        { new StatPercent { Target = "strength", Amount = -10 }, "−10% Strength" },
        { new ElementResistancePercent { Amount = 20 }, "+20% every element's resistance" },
        { new ElementResistancePercent { Amount = -20, Elements = ["fire"] }, "−20% Fire resistance" },
        { new TurnStartRestorePercent { Hp = 5, Mana = 5 }, "heals 5% of max HP each turn" },
        // GM6-42: what the old words left out.
        { new Heal { Amount = 25, MaxPercent = 10 }, "heals 25 HP + 10% of max HP" },
        { new Heal { Amount = 25 }, "heals 25 HP" },
        { new RestoreMana { Amount = 15, MaxPercent = 5 }, "restores 15 Mana + 5% of max Mana" },
        { new RestoreMana { MaxPercent = 5 }, "restores 5% of max Mana" },
        { new Cure { Amount = 1 }, "removes 1 negative effect" },
        { new Cure { Amount = 98 }, "removes 98 negative effects" },
        { new Cure { Amount = 99 }, "removes every negative effect" },
        { new DefensePercent { Target = "armor", Amount = -12.5 }, "−12.5% Armor" },
        { new TrapWeightedNet(), "trap-weighted-net" },
    };

    /// <summary>
    /// GM6-64: what changes Accuracy says "Accuracy". Nothing the game has says "hit chance", which is what comes of it against an
    /// enemy's Evasion, but for the critical hit's.
    /// </summary>
    [Fact]
    public void WhatChangesAccuracySaysSo()
    {
        var context = Rules.Context(SheetContext.Plain);
        var said = 0;
        foreach (var item in Rules.Catalogue.Consumables.Keys.Concat(Rules.Catalogue.Artifacts.Keys).Select(Rules.GetOrUnavailable))
        {
            var effects = item.Effects.Concat(item.Consumable?.Effects.Select(e => e.Effect) ?? []).ToList();
            var words = item.Description + "\n" + string.Join("\n", effects.Select(effect => EffectWords.Of(effect) + "\n" + Rules.EffectLabel(effect, context)));
            Assert.DoesNotContain("hit chance", words.Replace("critical hit chance", "", StringComparison.OrdinalIgnoreCase), StringComparison.OrdinalIgnoreCase);
            if (!effects.Any(effect => effect is WeaponHitFlat or WeaponHitPercent))
                continue;
            Assert.Contains("Accuracy", item.Description);
            said++;
        }
        Assert.Equal(6, said);
        Assert.Equal("+10% Accuracy with weapons. Lasts 3 turns.", Rules.GetOrUnavailable("consumable-hawkeye-drops").Description);
        Assert.Equal("−15% Accuracy", EffectWords.Of(new WeaponHitPercent { Amount = -15 }));
    }

    /// <summary>GM6-65, GM6-75: a consumable is called what it is used as, in the rows and in its details: over the name and as the badge.</summary>
    [Fact]
    public void AConsumablesKindIsItsUse()
    {
        Assert.Equal(["Poison 12", "Potion 50", "Supplies 1", "Trap 8"], Rules.Catalogue.Consumables.Keys.Select(id => ItemRules.ItemKindLabel(Rules.GetOrUnavailable(id)))
            .GroupBy(kind => kind).Select(kind => $"{kind.Key} {kind.Count()}").Order(StringComparer.Ordinal));
        string[] ids = ["consumable-viper-flask", "consumable-antidote", "consumable-camping-supplies", "consumable-spring-trap"];
        Assert.Equal(["Poison", "Potion", "Supplies", "Trap"], ids.Select(id => ItemRules.ItemKindLabel(Rules.GetOrUnavailable(id))));
        Assert.Equal(["POISON | Viper Flask | Uncommon | Poison", "POTION | Antidote | Common | Potion", "SUPPLIES | Camping Supplies | Common | Supplies", "TRAP | Spring Trap | Common | Trap"],
            ids.Select(id => string.Join(" | ", Details(id).Take(4))));
    }

    /// <summary>
    /// GM6-74: what a row calls an item is its category and its kind, or the one word both are: that is so of every artifact, key item
    /// and ingredient the game has, a masterwork artifact of a level among them, and of nothing else, nor of anything the forge makes.
    /// </summary>
    [Fact]
    public void AWordIsSaidOnce()
    {
        var (items, forge) = (Rules.Catalogue, Rules.Forge);
        static string Words(GameItem item) => string.Join(" · ", ItemRules.ItemWords(item));
        string[] Kinds(IEnumerable<string> ids) => [.. ids.Select(id => Words(Rules.GetOrUnavailable(id))).GroupBy(words => words).Select(words => $"{words.Key} {words.Count()}").Order(StringComparer.Ordinal)];
        Assert.Equal(["Artifact 85"], Kinds(items.Artifacts.Keys));
        Assert.Equal("Artifact", Words(Rules.GetOrUnavailable(MasterworkArtifacts.IdAt(items.Artifacts.First(artifact => artifact.Value.Levelled).Key, 33))));
        Assert.Equal(["Key Item 5"], Kinds(items.KeyItems.Keys));
        Assert.Equal(["Ingredient 56"], Kinds(items.Ingredients.Keys));
        Assert.Equal(["Consumable · Poison 12", "Consumable · Potion 50", "Consumable · Supplies 1", "Consumable · Trap 8"], Kinds(items.Consumables.Keys));
        Assert.Equal(["Rune · Elemental rune", "Rune · Empowering rune", "Rune · Scaling rune"], Kinds(forge.RuneIds.Select(rune => forge.RuneItemId(rune)!)).Select(kind => kind[..kind.LastIndexOf(' ')]));

        // What the forge makes: a piece of every type and every masterwork, each named by its type.
        var samples = new CatalogueSamples(Rules);
        var made = forge.WeaponIds.Select(type => (Category: "Weapon", Item: samples.Weapon(type, 40))).Concat(forge.ArmorIds.Select(type => (Category: "Armor", Item: samples.Armour(type, 40))))
            .Concat(forge.Tables.Masterworks.Keys.Select(key => samples.Masterwork(key, 40)).Select(item => (Category: item!.Category == "weapon" ? "Weapon" : "Armor", Item: item))).ToList();
        Assert.Equal(forge.WeaponIds.Count + forge.ArmorIds.Count + forge.Tables.Masterworks.Count, made.Count);
        Assert.All(made, piece =>
        {
            var words = ItemRules.ItemWords(piece.Item!);
            Assert.Equal(2, words.Count);
            Assert.Equal(piece.Category, words[0]);
            Assert.NotEqual(words[0], words[1]);
        });
        // What nothing loaded knows is no kind of its category.
        Assert.Equal("Artifact · Unavailable", Words(Rules.GetOrUnavailable("artifact-of-another-mod-artifact")));
    }

    static string[] Ids<T>(IEnumerable<KeyValuePair<string, T>> entries) => [.. entries.Select(e => e.Key)];

    /// <summary>What a General Store can sell beside weapons and armour, and what the Apothecary draws her shelf from, are the old pools in their order; the ten Health and Mana Potions are in neither.</summary>
    [Fact]
    public void TheShopsPoolsAreTheOldOnes()
    {
        var items = Rules.Catalogue;
        Assert.Equal(AlchemyOracle.List("General Store"), Ids(items.GeneralGoods));
        Assert.Equal(9, items.GeneralGoods.Count());
        Assert.Equal(AlchemyOracle.List("Apothecary's potions"), Ids(items.AlchemyGoods));
        Assert.Equal(52, items.AlchemyGoods.Count());
        Assert.Equal(AlchemyOracle.List("always at the Apothecary's").Order(StringComparer.Ordinal), Ids(items.Consumables.Where(c => c.Value.Resource != "none")).Order(StringComparer.Ordinal));
        Assert.Equal(AlchemyOracle.List("Apothecary's ingredients"), Ids(items.IngredientsOf("common")));
        foreach (var rarity in ItemNames.Rarities)
            Assert.Equal(AlchemyOracle.Ingredients.Where(i => i.GetProperty("rarity").GetString() == rarity).Select(i => i.GetProperty("id").GetString()!), Ids(items.IngredientsOf(rarity)));
    }

    /// <summary>Every recipe is found by its three ingredients in each of their six orders; two of them, four, or three of no recipe find none.</summary>
    [Fact]
    public void ThreeIngredientsMakeTheirRecipeInAnyOrder()
    {
        var items = Rules.Catalogue;
        int[][] orders = [[0, 1, 2], [0, 2, 1], [1, 0, 2], [1, 2, 0], [2, 0, 1], [2, 1, 0]];
        foreach (var (id, recipe) in items.Recipes)
            foreach (var order in orders)
                Assert.Equal(id, items.RecipeOf(order.Select(i => recipe.Ingredients[i])));
        Assert.Equal(62, items.Recipes.Count);
        var three = items.Recipes.Values.First().Ingredients;
        Assert.Null(items.RecipeOf(three.Take(2)));
        Assert.Null(items.RecipeOf([.. three, three[0]]));
        Assert.Null(items.RecipeOf([three[0], three[0], three[0]]));
        Assert.Null(items.RecipeOf([]));
    }
}
