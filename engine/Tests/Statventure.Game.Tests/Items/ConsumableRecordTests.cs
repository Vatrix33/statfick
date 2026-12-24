using Statventure.Core;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The consumables', the ingredients' and the recipes' kinds and the <c>effect</c> union's version 3 as records (GM6 step A2;
/// Docs/Game/Towns.md, "How it works", step A2): their fixtures for the layout guard, version 2's values read as today's,
/// the kinds as the editor sees them, their name rules, what their checks refuse, and the catalogue's order and what it
/// leaves out.
/// </summary>
public class ConsumableRecordTests
{
    /// <summary>The 27 kinds the union got with version 3, in its order, each field set.</summary>
    static IReadOnlyList<Effect> Version3Kinds { get; } =
    [
        new Heal { Amount = 40, MaxPercent = 15 }, new RestoreMana { Amount = 15, MaxPercent = 12.5 }, new Cure { Amount = 2, PoisonFirst = true }, new RootAp { Amount = 1 },
        new PoisonDot { Amount = 35, PercentMaxHp = 5 }, new StunChance { Amount = 40 }, new AllStatsPercent { Amount = -15 },
        new DefensePercent { Target = "evasion", Amount = 25 }, new CritChancePercent { Amount = 20 }, new ArmorPiercePercent { Amount = 30 },
        new OutgoingAttackDamagePercent { Amount = -20, AttackKinds = ["melee", "ranged"] }, new EliteDamagePercent { Amount = 25 },
        new IncomingWeaponDamagePercent { Amount = -20 }, new TurnStartAp { Amount = 1 }, new ControlImmune(), new DebuffImmune(),
        new BarrierPercent { Amount = 25 }, new RiseAgainPercent { Amount = 30 }, new Undying { HealPercent = 20 },
        new TrapSpring { Amount = 10, Cap = 400 }, new TrapSpellRune { Amount = 30 }, new TrapSentry { Amount = 5, Cap = 150 }, new TrapTripwire { Amount = 1 },
        new TrapSmoke { Amount = 30 }, new TrapFrostGlyph { Amount = 50, DurationTurns = 3 }, new TrapWeightedNet(), new TrapGravityWell { Amount = 25 },
    ];

    /// <summary>A consumable with an effect of each kind that can be applied: the 27 and the 13 the union had, its elements and Mana share (version 2 of those two) set, each receiver, an aftermath.</summary>
    internal static ItemConsumable EveryApplied()
    {
        IReadOnlyList<Effect> earlier =
        [
            new StatPercent { Target = "luck", Amount = 10 }, new StatPermanentPercent { Target = "speed", Amount = 5 }, new DefensePermanentPercent { Target = "armor", Amount = 5 },
            new SpellPowerPercent { Amount = 12 }, new SpellCostPercent { Amount = 50 }, new WeaponHitPercent { Amount = -20 }, new CritDamagePercent { Amount = 30 },
            new IncomingSpellDamagePercent { Amount = -20 }, new IncomingSpellMissChance { Amount = 25 }, new IncomingRaceDamagePercent { RaceIds = ["dragonborn"], Amount = -10 },
            new ElementResistancePercent { Amount = 25, Elements = ["dark", "death"] }, new HealingReceivedPercent { Amount = -50 }, new TurnStartRestorePercent { Hp = 8, Mana = 6 },
        ];
        string[] receivers = [AppliedEffect.Self, AppliedEffect.FriendlyTarget, AppliedEffect.Target, AppliedEffect.AllAllies, AppliedEffect.AllEnemies];
        return new()
        {
            Name = "every applied effect", Rarity = "exotic", Description = "All of it.", PriceSilver = 125000, Use = ItemConsumable.Potion, Resource = ItemConsumable.Mana,
            OutsideBattle = true, Order = 720,
            Effects = [.. Version3Kinds.Concat(earlier).Select((effect, i) => new AppliedEffect
            {
                Effect = effect, Recipient = effect is TrapSentry ? AppliedEffect.FriendlyTarget : receivers[i % receivers.Length],
                DurationTurns = AppliedEffect.Kinds[effect.GetType()] ? i % 4 + 1 : null,
                Aftermath = effect is AllStatsPercent ? [new EffectAftermath { Effect = new AllStatsPercent { Amount = -15 }, DurationTurns = 2 }] : [],
            })],
        };
    }

    [Fact]
    public void TheKindsFixturesExist()
    {
        var every = EveryApplied();
        // All but what the classes brought (version 4: ClassRecordTests).
        Assert.Equal(AppliedEffect.Kinds.Keys.Intersect(Effect.Types.Values.Take(153)).OrderBy(t => t.Name), every.Effects.Select(e => e.Effect.GetType()).OrderBy(t => t.Name));
        Assert.Empty(RecordChecks.Check(every));
        LibraryRecords.Ensure("every-applied-effect", every);
        // The game's own: a trap, the Elixir of Ascendance with its toll, an ingredient and a recipe known from the start.
        var items = ItemDataTests.Committed();
        LibraryRecords.Ensure("spring-trap", items.Consumables["consumable-spring-trap"]);
        LibraryRecords.Ensure("elixir-of-ascendance", items.Consumables["consumable-elixir-of-ascendance"]);
        LibraryRecords.Ensure("meadowmint", items.Ingredients["ingredient-meadowmint"]);
        LibraryRecords.Ensure("potion-of-lesser-health", items.Recipes["consumable-potion-of-lesser-health"]);
        Assert.Superset(new HashSet<(string, int)> { ("effect", 3), ("effect.element-resistance-percent", 2), ("effect.turn-start-restore-percent", 2) },
            LibraryRecords.Table("item.consumable", "every-applied-effect", ".rec").ToHashSet());
        Assert.Equal(1, items.Consumables.Values.Count(c => c.Effects.Any(e => e.Aftermath.Count > 0)));
    }

    /// <summary>
    /// The union's version 2 (the fixture of an artifact with one of each of its 126 kinds, GM3 step 8) read as today's, 4: every
    /// effect kept, a restore's Mana share 0 and a resistance's elements none; written again at version 4. The 27 new kinds are
    /// no kinds of version 2's: data that says it holds version 2 can't name one.
    /// </summary>
    [Fact]
    public void TheVersion2EffectsReadAsToday()
    {
        foreach (var form in new[] { ".json", ".rec" })
        {
            Assert.Superset(new HashSet<(string, int)> { ("effect", 2), ("effect.element-resistance-percent", 1), ("effect.turn-start-restore-percent", 1) },
                LibraryRecords.Table("item.artifact", "every-effect", form).ToHashSet());
            var read = (ItemArtifact)LibraryRecords.Load("item.artifact", "every-effect", form);
            Assert.Equal(LibraryRecords.Json(typeof(ItemArtifact), ItemRecordTests.EveryEffect()), LibraryRecords.Json(typeof(ItemArtifact), read));
            var restore = read.Effects.OfType<TurnStartRestorePercent>().Single();
            Assert.Equal(0, restore.Mana);
            Assert.NotEqual(0, restore.Hp);
            var resistance = read.Effects.OfType<ElementResistancePercent>().Single();
            Assert.Empty(resistance.Elements);
            Assert.NotEqual("", resistance.Element);
            var again = RecordSerializer.ToJson(typeof(ItemArtifact), read);
            Assert.Contains("\"effect\": 4", again);
            Assert.Contains("\"effect.turn-start-restore-percent\": 2", again);
            Assert.Contains("\"effect.element-resistance-percent\": 2", again);
        }
        Assert.Equal(Version3Kinds.Select(e => e.GetType()), Effect.Types.Values.Skip(126).Take(27));
        var trap = RecordSerializer.ToJson(typeof(ItemConsumable), new ItemConsumable { Name = "Net", Use = "trap", Effects = [new AppliedEffect { Effect = new TrapWeightedNet() }] });
        Assert.Single(((ItemConsumable)RecordSerializer.FromJson(typeof(ItemConsumable), System.Text.Encoding.UTF8.GetBytes(trap))).Effects);
        Assert.Throws<RecordFormatException>(() => RecordSerializer.FromJson(typeof(ItemConsumable), System.Text.Encoding.UTF8.GetBytes(trap.Replace("\"effect\": 4", "\"effect\": 2"))));
    }

    /// <summary>The kinds as the editor sees them: their names, folders and fields in order, their lists of choices.</summary>
    [Fact]
    public void TheKindsAreKindsOfTheGamesData()
    {
        void Kind(Type type, string name, string display, string folder, params string[] fields)
        {
            var shape = RecordShape.Of(type);
            Assert.Equal((name, display, folder, true), (shape.Name, shape.DisplayName, shape.Folder, shape.IsPackKind));
            Assert.Equal(fields, shape.Fields.Select(f => f.JsonName));
        }
        Kind(typeof(ItemConsumable), "item.consumable", "Consumable", "data/items/consumables",
            "name", "rarity", "description", "priceSilver", "use", "resource", "outsideBattle", "effects", "order");
        Kind(typeof(ItemIngredient), "item.ingredient", "Ingredient", "data/items/ingredients", "name", "rarity", "description", "priceSilver", "order");
        Kind(typeof(AlchemyRecipe), "alchemy.recipe", "Recipe", "data/alchemy/recipes", "product", "ingredients", "knownFromStart", "order");
        var consumable = RecordShape.Of(typeof(ItemConsumable));
        Assert.Equal(["potion", "poison", "trap", "camp"], consumable.Field("use")!.Choices);
        Assert.Equal(["none", "health", "mana"], consumable.Field("resource")!.Choices);
        Assert.Equal(ItemNames.Rarities, consumable.Field("rarity")!.Choices);
        Assert.Equal(ItemNames.Rarities, RecordShape.Of(typeof(ItemIngredient)).Field("rarity")!.Choices);
        Assert.Equal(["self", "friendly-target", "target", "all-allies", "all-enemies", "summons"], RecordShape.Of(typeof(AppliedEffect)).Field("recipient")!.Choices);
        // Neither part has a folder of its own: it is written inside a consumable.
        Assert.Null(RecordShape.Of(typeof(AppliedEffect)).Folder);
        Assert.Null(RecordShape.Of(typeof(EffectAftermath)).Folder);
    }

    /// <summary>The name rules (the old ids' starts), and a recipe's name, which is free.</summary>
    [Fact]
    public void TheKindsAreNamedByTheOldIds()
    {
        Assert.Equal("data/items/consumables/consumable-x", ItemNames.ConsumablePath("consumable-x"));
        Assert.Equal("data/items/ingredients/ingredient-x", ItemNames.IngredientPath("ingredient-x"));
        Assert.Equal("data/alchemy/recipes/x", ItemNames.RecipePath("x"));
        foreach (var bad in new[] { "x", "consumable-", "consumable-a/b", "ingredient-x", "" })
            Assert.Throws<ArgumentException>(() => ItemNames.ConsumablePath(bad));
        foreach (var bad in new[] { "x", "ingredient-", "ingredient-a/b", "consumable-x", "" })
            Assert.Throws<ArgumentException>(() => ItemNames.IngredientPath(bad));
        Assert.Throws<ArgumentException>(() => ItemNames.RecipePath("a/b"));
        Assert.Null(ConsumableNameRule.Instance.NameOf(ItemNames.ConsumablesFolder, "data/items/consumables/x"));
        Assert.Null(IngredientNameRule.Instance.NameOf(ItemNames.IngredientsFolder, "data/items/ingredients/x"));
    }

    static string[] Problems(object record) => [.. RecordChecks.Check(record).Select(p => p.ToString())];

    static ItemConsumable Draught(params AppliedEffect[] effects) => new() { Name = "Draught", Use = "potion", PriceSilver = 100, Effects = effects };

    static AppliedEffect Lasting(Effect effect, int? turns = 3, string recipient = "target") => new() { Effect = effect, Recipient = recipient, DurationTurns = turns };

    /// <summary>What the old loader refused of an entry (combat.js 6352–6357), and what each use means.</summary>
    [Fact]
    public void AConsumableDoesWhatItsUseSays()
    {
        var good = Draught(new AppliedEffect { Effect = new Heal { Amount = 5 } });
        Assert.Empty(Problems(good));
        Assert.Equal(["the consumable has no name (at $.name)"], Problems(good with { Name = " " }));
        foreach (var price in new[] { -1, 2.5, double.NaN })
            Assert.Single(Problems(good with { PriceSilver = price }), p => p.EndsWith("(at $.priceSilver)", StringComparison.Ordinal));
        foreach (var use in new[] { "potion", "poison", "trap" })
            Assert.Equal(["it does nothing: give it an effect (at $.effects)"], Problems(good with { Use = use, Effects = [] }));
        Assert.Empty(Problems(good with { Use = "camp", Effects = [] }));
        Assert.Equal(["camping supplies have no effects: they are used on the map (at $.effects)"], Problems(good with { Use = "camp" }));
        // A poison's effects go to enemies.
        var poison = Draught(Lasting(new PoisonDot { Amount = 5 }), Lasting(new WeaponHitPercent { Amount = -5 }, recipient: "all-enemies")) with { Use = "poison" };
        Assert.Empty(Problems(poison));
        foreach (var friend in new[] { "self", "friendly-target", "all-allies" })
            Assert.Equal(["a poison is thrown at an enemy (target) or at all of them (all-enemies) (at $.effects[1].recipient)"],
                Problems(poison with { Effects = [poison.Effects[0], poison.Effects[1] with { Recipient = friend }] }));
        // Only a potion is one of the ten, or drunk outside a battle.
        Assert.Empty(Problems(good with { Resource = "health", OutsideBattle = true }));
        Assert.Equal(["only a potion is a Health or a Mana Potion (at $.resource)", "only a potion is drunk outside a battle (at $.outsideBattle)"],
            Problems(poison with { Resource = "mana", OutsideBattle = true }));
        Assert.Equal("the ingredient has no name (at $.name)", Assert.Single(Problems(new ItemIngredient { PriceSilver = 5 })));
        Assert.Single(Problems(new ItemIngredient { Name = "Leaf", PriceSilver = 0.5 }), p => p.EndsWith("(at $.priceSilver)", StringComparison.Ordinal));
        Assert.Empty(Problems(new ItemIngredient { Name = "Leaf", PriceSilver = 5 }));
    }

    /// <summary>What the old battle refused of an effect it was to apply (<c>effectsUsable</c>, combat.js 2855–2879), and that turns stand where the effect lasts and only there.</summary>
    [Fact]
    public void AnAppliedEffectIsOneTheBattleCanApply()
    {
        string[] Of(AppliedEffect applied) => [.. Problems(Draught(applied)).Select(p => p.Replace("$.effects[0]", "$"))];
        Assert.Empty(Of(Lasting(new StatPercent { Target = "luck", Amount = 5 })));
        Assert.Equal(["stat-flat is an effect of a race or of what is worn: it can't be put on somebody for a while (at $.effect)"], Of(Lasting(new StatFlat { Target = "luck", Amount = 5 })));
        foreach (var turns in new int?[] { null, 0, -1 })
            Assert.Equal(["poison-dot lasts: give it 1 turn or more (at $.durationTurns)"], Of(Lasting(new PoisonDot { Amount = 5 }, turns)));
        Assert.Empty(Of(Lasting(new PoisonDot { Amount = 5 }, 1)));
        foreach (var effect in Version3Kinds.Where(e => !AppliedEffect.Kinds[e.GetType()]))
        {
            Assert.Empty(Of(Lasting(effect, null, "friendly-target")));
            Assert.Equal([$"{effect.Type} acts at once: it has no turns (at $.durationTurns)"], Of(Lasting(effect, 2, "friendly-target")));
        }
        Assert.Equal(12, Version3Kinds.Count(e => !AppliedEffect.Kinds[e.GetType()]));
        Assert.Equal(["the amount is a number (at $.effect.amount)", "the maxPercent is a number (at $.effect.maxPercent)"],
            Of(Lasting(new Heal { Amount = double.NaN, MaxPercent = double.PositiveInfinity }, null)));
        Assert.Equal(["the maxPercent is 0 or more, not -1 (at $.effect.maxPercent)"], Of(Lasting(new Heal { MaxPercent = -1 }, null)));
        Assert.Equal(["the maxPercent is 0 or more, not -1 (at $.effect.maxPercent)"], Of(Lasting(new RestoreMana { MaxPercent = -1 }, null)));
        Assert.Equal(["the cap is 0 or more, not -1 (at $.effect.cap)"], Of(Lasting(new TrapSpring { Cap = -1 }, null)));
        Assert.Equal(["the cap is 0 or more, not -1 (at $.effect.cap)"], Of(Lasting(new TrapSentry { Cap = -1 }, null, "friendly-target")));
        foreach (var turns in new[] { 0, 1.5 })
            Assert.Equal(["the enemy is slowed for a whole number of turns, 1 or more (at $.effect.durationTurns)"], Of(Lasting(new TrapFrostGlyph { Amount = 50, DurationTurns = turns }, null)));
        Assert.Equal(["a Sentry Trap is laid around whom the user picks: friendly-target (at $.recipient)"], Of(Lasting(new TrapSentry { Amount = 5, Cap = 9 }, null, "self")));
        foreach (var effect in new Effect[] { new StatPercent { Target = "charm" }, new StatPermanentPercent { Target = "charm" } })
            Assert.StartsWith("\"charm\" isn't an attribute: ", Assert.Single(Of(Lasting(effect))));
        Assert.StartsWith("\"charm\" isn't a defence: ", Assert.Single(Of(Lasting(new DefensePermanentPercent { Target = "charm" }))));
        // The artifact's one element and the applied effect's list of them are two fields; each is refused in the other's place.
        Assert.Single(Of(Lasting(new ElementResistancePercent { Amount = 5, Element = "fire" })), p => p.EndsWith("(at $.effect.element)", StringComparison.Ordinal));
        Assert.Empty(Of(Lasting(new ElementResistancePercent { Amount = 5 })));
        Assert.Single(Problems(new ItemArtifact { Name = "Ward", Rarity = "rare", Effects = [new ElementResistancePercent { Amount = 5, Element = "fire", Elements = ["ice"] }] }),
            p => p.EndsWith("(at $.effects[0].elements)", StringComparison.Ordinal));
    }

    /// <summary>What follows an effect as it ends lasts for turns, and only an effect that ends leaves something behind.</summary>
    [Fact]
    public void AnAftermathFollowsWhatLasts()
    {
        var toll = new EffectAftermath { Effect = new AllStatsPercent { Amount = -15 }, DurationTurns = 2 };
        var good = Lasting(new AllStatsPercent { Amount = 30 }, recipient: "self") with { Aftermath = [toll] };
        Assert.Empty(Problems(Draught(good)));
        Assert.Equal(["heal acts at once: nothing follows as it ends (at $.effects[0].aftermath)"],
            Problems(Draught(good with { Effect = new Heal { Amount = 5 }, DurationTurns = null })));
        Assert.Equal(["it lasts 1 turn or more (at $.effects[0].aftermath[0].durationTurns)"], Problems(Draught(good with { Aftermath = [toll with { DurationTurns = 0 }] })));
        Assert.Equal(["root-ap acts at once: what follows an effect lasts for turns (at $.effects[0].aftermath[0].effect)"],
            Problems(Draught(good with { Aftermath = [toll with { Effect = new RootAp { Amount = 1 } }] })));
        Assert.EndsWith("(at $.effects[0].aftermath[0].effect.target)",
            Assert.Single(Problems(Draught(good with { Aftermath = [toll with { Effect = new StatPercent { Target = "charm", Amount = 1 } }] }))));
    }

    /// <summary>A recipe takes three ingredients, one of them twice if it likes, all of them and the product entries of the game's data.</summary>
    [Fact]
    public void ARecipeIsOfThreeIngredientsTheGameHas()
    {
        var good = ItemDataTests.Committed().Recipes["consumable-antidote"];
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        var lookup = TestLooks.Lookup(data);
        string[] Of(AlchemyRecipe recipe) => [.. RecordChecks.Check(recipe, data, lookup).Select(p => p.ToString())];
        Assert.Empty(Of(good));
        Assert.Empty(Of(good with { Ingredients = ["ingredient-saltcrust", "ingredient-saltcrust", "ingredient-riverreed"] }));
        Assert.Equal(["a recipe takes 3 ingredients, not 2 (at $.ingredients)"], Of(good with { Ingredients = [.. good.Ingredients.Take(2)] }));
        Assert.Equal(["a recipe takes 3 ingredients, not 4 (at $.ingredients)"], Of(good with { Ingredients = [.. good.Ingredients, good.Ingredients[0]] }));
        Assert.EndsWith("(at $.product)", Assert.Single(Of(good with { Product = "consumable-nothing" })));
        Assert.EndsWith("(at $.ingredients[1])", Assert.Single(Of(good with { Ingredients = ["ingredient-saltcrust", "ingredient-nothing", "ingredient-riverreed"] })));
    }

    /// <summary>
    /// GM6-38: a mod's recipe of three ingredients another recipe takes is refused, both named, in whatever order they stand; one that
    /// changes a recipe of the game's replaces its entry. Of what is there all the same (two mods, each right alone) the recipe that was
    /// there first stays: a mod's never pushes out the game's, whatever its place in the list says.
    /// </summary>
    [Fact]
    public void ThreeIngredientsAreOneRecipes()
    {
        const string Health = "consumable-potion-of-lesser-health", Mana = "consumable-potion-of-lesser-mana", Tea = "moon-tea";
        var game = ItemDataTests.Committed();
        var (health, mana) = (game.Recipes[Health], game.Recipes[Mana]);
        IReadOnlyList<string> three = ["ingredient-saltcrust", "ingredient-saltcrust", "ingredient-riverreed"];
        var tea = new AlchemyRecipe { Product = "consumable-antidote", Ingredients = [.. health.Ingredients.Reverse()] };

        void With((string Name, AlchemyRecipe Recipe)[][] mods, Action<ItemCatalogue, Func<string, string[]>> check)
        {
            using var folder = new ScratchFolder();
            for (var i = 0; i < mods.Length; i++)
                foreach (var (name, recipe) in mods[i])
                {
                    var file = folder[$"{i}/{ItemNames.RecipePath(name)}.json"];
                    Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                    File.WriteAllBytes(file, RecordSerializer.ToJsonUtf8(typeof(AlchemyRecipe), recipe));
                }
            using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), .. mods.Select((_, i) => Mount.Folder(folder[$"{i}"]))]);
            var lookup = TestLooks.Lookup(data);
            check(ItemCatalogue.Read(data), name => [.. RecordChecks.Check(data.Load<AlchemyRecipe>(ItemNames.RecipePath(name)), data, lookup).Select(p => p.ToString())]);
        }
        void Stays(ItemCatalogue items, string kept, string gone, IReadOnlyList<string> ingredients)
        {
            Assert.Equal(kept, items.RecipeOf(ingredients));
            Assert.True(items.Recipes.ContainsKey(kept));
            Assert.False(items.Recipes.ContainsKey(gone));
        }

        foreach (var order in new[] { 0, 5000 })
            With([[(Tea, tea with { Order = order })]], (items, problems) =>
            {
                var said = $"2 recipes take these three ingredients ({(order == 0 ? $"{Tea}, {Health}" : $"{Health}, {Tea}")}): they brew one thing, so each recipe needs its own three (at $.ingredients)";
                Assert.Equal([said], problems(Tea));
                Assert.Equal([said], problems(Health));
                Assert.Empty(problems(Mana));
                Stays(items, Health, Tea, health.Ingredients);
                Assert.Equal(game.Recipes.Keys, items.Recipes.Keys);
            });
        // Two of too few: that is what is wrong with them.
        var two = tea with { Ingredients = [.. three.Take(2)] };
        With([[(Tea, two), ("sun-tea", two)]], (_, problems) => Assert.Equal(["a recipe takes 3 ingredients, not 2 (at $.ingredients)"], problems(Tea)));
        // Its own three: in its place in the list.
        With([[(Tea, tea with { Ingredients = three })]], (items, problems) =>
        {
            Assert.Empty(problems(Tea));
            Assert.Equal([Tea, .. game.Recipes.Keys], items.Recipes.Keys);
        });
        // The game's recipe changed: another product of the same three, or other ingredients, which sets its three free.
        With([[(Health, health with { Product = "consumable-antidote" })]], (items, problems) =>
        {
            Assert.Empty(problems(Health));
            Assert.Equal(("consumable-antidote", Health), (items.Recipes[Health].Product, items.RecipeOf(health.Ingredients)));
        });
        With([[(Health, health with { Ingredients = three }), (Tea, tea)]], (items, problems) =>
        {
            Assert.Empty(problems(Health).Concat(problems(Tea)));
            Assert.Equal((Health, Tea), (items.RecipeOf(three), items.RecipeOf(health.Ingredients)));
        });
        // Two mods: the later one's is left out, though it stands first in the list.
        With([[("b", tea with { Ingredients = three, Order = 5000 })], [("a", tea with { Ingredients = three })]], (items, _) => Stays(items, "b", "a", three));
        // But the game's stays, the later mod's change with it.
        With([[(Tea, tea with { Ingredients = three })], [(Health, health with { Ingredients = three })]], (items, _) => Stays(items, Health, Tea, three));
        // Two of the game's, each changed by a mod: the earlier mod's.
        With([[(Mana, mana with { Ingredients = three })], [(Health, health with { Ingredients = three })]], (items, _) => Stays(items, Mana, Health, three));
        With([[(Health, health with { Ingredients = three })], [(Mana, mana with { Ingredients = three })]], (items, _) => Stays(items, Health, Mana, three));
    }

    /// <summary>
    /// The catalogue over the new kinds: in their order, then by id; an entry that doesn't read keeps only itself out (GM6-P6;
    /// the game's own loading refuses it); a recipe of something the catalogue hasn't, and one of the same three ingredients as a
    /// recipe before it, whatever their order, likewise.
    /// </summary>
    [Fact]
    public void OneBadEntryKeepsOnlyItselfOut()
    {
        using var folder = new ScratchFolder();
        void Text(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[path])!);
            File.WriteAllText(folder[path], text);
        }
        void Write(string path, object record) => Text($"data/{path}.json", RecordSerializer.ToJson(record.GetType(), record));
        foreach (var (name, order) in new[] { ("b", 20), ("a", 20), ("c", 10) })
        {
            Write($"items/consumables/consumable-{name}", Draught() with { Name = name, Order = order });
            Write($"items/ingredients/ingredient-{name}", new ItemIngredient { Name = name, Order = order });
        }
        AlchemyRecipe Of(string product, int order, params string[] ingredients) =>
            new() { Product = "consumable-" + product, Ingredients = [.. ingredients.Select(i => "ingredient-" + i)], Order = order };
        Write("alchemy/recipes/second", Of("a", 20, "a", "b", "c"));
        Write("alchemy/recipes/first", Of("b", 10, "a", "a", "c"));
        void Whole(ItemCatalogue items)
        {
            Assert.Equal(["consumable-c", "consumable-a", "consumable-b"], items.Consumables.Keys);
            Assert.Equal(["ingredient-c", "ingredient-a", "ingredient-b"], items.Ingredients.Keys);
            Assert.Equal(["first", "second"], items.Recipes.Keys);
            Assert.Equal("second", items.RecipeOf(["ingredient-c", "ingredient-a", "ingredient-b"]));
            Assert.Equal("first", items.RecipeOf(["ingredient-a", "ingredient-c", "ingredient-a"]));
        }
        using (var data = new VirtualFileSystem([Mount.Folder(folder.Root)]))
            Whole(ItemCatalogue.Load(data));
        void OnlyOut(string path, string refusal)
        {
            using (var data = new VirtualFileSystem([Mount.Folder(folder.Root)]))
            {
                Assert.Contains(refusal, Assert.Throws<DataFileException>(() => ItemCatalogue.Load(data)).Message);
                Whole(ItemCatalogue.Read(data));
            }
            File.Delete(folder[$"data/{path}.json"]);
        }
        Text("data/items/consumables/consumable-d.json", "{ \"$types\": { \"item.consumable\": 1 }, \"name\": 5 }");
        OnlyOut("items/consumables/consumable-d", "consumable-d");
        Write("items/ingredients/ingredient-d", new ItemKeyItem { Name = "Not an ingredient" });
        OnlyOut("items/ingredients/ingredient-d", "not item.ingredient");
        Write("alchemy/recipes/other", Of("d", 5, "a", "a", "a"));
        OnlyOut("alchemy/recipes/other", "no consumable \"consumable-d\" to brew");
        Write("alchemy/recipes/other", Of("a", 5, "a", "d", "a"));
        OnlyOut("alchemy/recipes/other", "no ingredient \"ingredient-d\"");
        Write("alchemy/recipes/other", Of("a", 5, "a", "a"));
        OnlyOut("alchemy/recipes/other", "2 ingredients: a recipe takes 3");
        Write("alchemy/recipes/other", Of("c", 30, "c", "b", "a"));
        OnlyOut("alchemy/recipes/other", "another recipe before it takes the same three ingredients");
        // Named otherwise than its kind's rule says: passed over, no refusal.
        Write("items/consumables/d", Draught());
        using (var data = new VirtualFileSystem([Mount.Folder(folder.Root)]))
            Assert.Equal(3, ItemCatalogue.Load(data).Consumables.Count);
    }
}
