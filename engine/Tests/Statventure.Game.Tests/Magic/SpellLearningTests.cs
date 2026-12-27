using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Shops;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// Learning a spell and unlearning it (<see cref="SpellLearning"/>, GM7 step A17) by hand, and what each of the 549 new spells asks; the old game's visits are
/// <see cref="OldMagicShopTests"/>'.
/// </summary>
public class SpellLearningTests
{
    const string Bolt = "fire-bolt-fire-damage", Wolf = "summon-wolf", Own = "a-creatures-own", Lost = "a-lost-mods-spell";

    /// <summary>A spell of each kind that a refusal needs, and one of every tier ("tier-1" to "tier-10").</summary>
    internal static SpellCatalogue Catalogue(params string[] creatures) => new(new Dictionary<string, Spell>
    {
        [Bolt] = new() { Name = "Fire Bolt", Element = "fire", Tier = 1, PriceSilver = 650, InShops = true, Power = new() { Base = 100 }, Augments = ["power", "penetration", "strength", "duration", "chance", "mana"] },
        [Wolf] = new() { Name = "Summon - Wolf", Kind = Spell.Summon, Tier = 1, PriceSilver = 700, InShops = true, Parts = [new SpellPart.Summon { Creature = "wolf" }] },
        [Own] = new() { Name = "Imp Retinue", Tier = 5, PriceSilver = 9000, InShops = false },
    }.Concat(Enumerable.Range(1, 10).Select(tier => KeyValuePair.Create($"tier-{tier}", new Spell { Name = $"Tier {tier}", Tier = tier, PriceSilver = tier * 1000, InShops = true }))).ToDictionary(), creatures);

    static readonly SpellLearning Learning = new(Catalogue());

    internal static Purse Coins(double silver) => ShopRules.Earn(new(), silver);
    internal static ActorSheet Hero(int level, double silver, params KnownSpell[] spells) => new() { Level = level, Purse = Coins(silver), Spells = spells.Length == 0 ? null : spells };
    internal static KnownSpell Ranked(string id, long paid, params (string Word, int Ranks)[] ranks) => new() { Id = id, Ranks = ranks.ToDictionary(one => one.Word, one => one.Ranks), PaidSilver = paid };
    internal static double Worth(Learner who) => ShopRules.WalletValue(who.Hero.Purse);

    // Refused: the reason and the words, and nobody and nothing changed.
    static void Refused(SpellLesson lesson, Learner who, LearningRefusal why, string message)
    {
        Assert.Equal((why, message), (lesson.Refusal!.Value, lesson.Message));
        Assert.Same(who, lesson.Who);
    }

    // ---------- Learning ----------

    [Fact]
    public void ASpellLearnedComesAfterThoseKnownAndIsPaid()
    {
        var first = Ranked("tier-1", 300, ("mana", 2));
        var who = new Learner(Hero(5, 651, first));
        Assert.Null(Learning.WhyNot(Bolt, who, 650));
        var lesson = Learning.Learn(Bolt, who, 650);
        Assert.Equal((null, "Fire Bolt learned for 6 Gold · 50 Silver."), (lesson.Refusal, lesson.Message));
        Assert.Equal(who.Hero with { Purse = new() { Silver = 1 }, Spells = [first, new() { Id = Bolt }] }, lesson.Who.Hero);
        // Exactly enough, by one who knows nothing yet; and for nothing, with an empty purse.
        Assert.Equal(Hero(5, 0, new KnownSpell { Id = Bolt }), Learning.Learn(Bolt, new(Hero(5, 650)), 650).Who.Hero);
        var free = Learning.Learn(Bolt, new(Hero(5, 0)), 0);
        Assert.Equal((null, "Fire Bolt learned for 0 Silver."), (free.Refusal, free.Message));
        // A Silver short.
        who = new(Hero(5, 649));
        Refused(Learning.Learn(Bolt, who, 650), who, LearningRefusal.TooFewCoins, "You do not have enough coin to learn that spell.");
        Assert.Equal((LearningRefusal.TooFewCoins, "You do not have enough coin to learn that spell."), Learning.WhyNot(Bolt, who, 650));
    }

    [Fact]
    public void WhatCantBeLearnedChangesNothing()
    {
        var who = new Learner(Hero(5, 1_000_000, new KnownSpell { Id = Bolt }));
        Refused(Learning.Learn(Bolt, who, 650), who, LearningRefusal.AlreadyKnown, "Fire Bolt is known already.");
        Refused(Learning.Learn("nothing", who, 0), who, LearningRefusal.NotTaught, "That spell is no longer on offer.");
        // One that only a creature has is learned nowhere, and a summon when its creature is there (GM7-10).
        Refused(Learning.Learn(Own, who, 0), who, LearningRefusal.NotTaught, "That spell is no longer on offer.");
        Refused(Learning.Learn(Wolf, who, 700), who, LearningRefusal.NoCreature, "Summon - Wolf can't be learned yet: what it calls isn't there.");
        Assert.Null(new SpellLearning(Catalogue("bear")).Learn(Wolf, who, 700).Who.Knows(Wolf));
        Assert.NotNull(new SpellLearning(Catalogue("bear", "wolf")).Learn(Wolf, who, 700).Who.Knows(Wolf));
        // The level is asked before the money.
        var poor = new Learner(Hero(5, 0));
        Refused(Learning.Learn("tier-4", poor, 5500), poor, LearningRefusal.LevelTooLow, "Tier 4 is learned from level 20.");
    }

    /// <summary>Tier 1 from level 1, then every ten levels a tier, and each up to ten levels early.</summary>
    [Fact]
    public void ATierIsLearnedUpToTenLevelsEarly()
    {
        Assert.Equal([1, 10, 20, 30, 40, 50, 60, 70, 80, 90], Enumerable.Range(1, 10).Select(SpellLearning.LevelOf));
        for (var level = 1; level <= 100; level++)
            Assert.Equal(Enumerable.Range(1, 10).Where(tier => tier <= 2 || (tier - 1) * 10 - level <= 10), Enumerable.Range(1, 10).Where(tier => Learning.WhyNot($"tier-{tier}", new(Hero(level, 100_000)), 0) is null));
    }

    [Fact]
    public void ThePriceIsLowerByThePercentsTogether()
    {
        double Price(double discount, int silver = 650) => SpellLearning.PriceOf(new() { PriceSilver = silver }, discount);
        // A part of a Silver is dropped; a whole one isn't lost to a double's rounding (GM6-31: the old Lesser Heal cost a Scholar 489).
        Assert.Equal([650, 455, 292, 0, 0, 490], new[] { Price(0), Price(30), Price(55), Price(100), Price(130), Price(30, 700) });
        MagicShops tower = new(ItemRulesTests.Rules, Catalogue(), MagicPlace.Tower), institute = new(ItemRulesTests.Rules, Catalogue(), MagicPlace.Institute);
        var bolt = Catalogue().Spells[Bolt];
        // The Institute's fifth is off what is left, to the nearest.
        Assert.Equal((650, 520, 455, 364, 292, 234), (tower.PriceOf(bolt), institute.PriceOf(bolt), tower.PriceOf(bolt, 30), institute.PriceOf(bolt, 30), tower.PriceOf(bolt, 55), institute.PriceOf(bolt, 55)));
    }

    // ---------- Unlearning ----------

    [Fact]
    public void WhatLearningCostIsGoneAndHalfOfTheRanksComesBack()
    {
        var after = new KnownSpell { Id = "tier-2" };
        var who = new Learner(Hero(5, 100, new() { Id = Bolt }, after));
        Assert.Equal("Unlearn Fire Bolt? You will need to learn or purchase it again.", Learning.QuestionBeforeUnlearning(Bolt, who));
        var lesson = Learning.Unlearn(Bolt, who);
        Assert.Equal((null, "Fire Bolt unlearned"), (lesson.Refusal, lesson.Message));
        Assert.Equal(who.Hero with { Spells = [after] }, lesson.Who.Hero);
        // Nothing came back, so the purse is the very one it was, coins and all.
        Assert.Same(who.Hero.Purse, lesson.Who.Hero.Purse);
        // Who knows no more is as one who never knew any.
        Assert.Null(Learning.Unlearn("tier-2", lesson.Who).Who.Hero.Spells);

        who = new(Hero(5, 100, Ranked(Bolt, 391, ("power", 2), ("mana", 1)), after));
        Assert.Equal("Unlearn Fire Bolt? You will need to learn or purchase it again. Its 3 ranks are undone, and half of what they cost comes back: 1 Gold · 95 Silver.", Learning.QuestionBeforeUnlearning(Bolt, who));
        lesson = Learning.Unlearn(Bolt, who);
        Assert.Equal((null, "Fire Bolt unlearned. 1 Gold · 95 Silver paid back for its ranks."), (lesson.Refusal, lesson.Message));
        Assert.Equal(Hero(5, 295, after), lesson.Who.Hero);
        Assert.Equal("Unlearn Fire Bolt? You will need to learn or purchase it again. Its rank is undone, and half of what it cost comes back: 32 Silver.",
            Learning.QuestionBeforeUnlearning(Bolt, new(Hero(5, 0, Ranked(Bolt, 65, ("mana", 1))))));
        // Learned again it costs the whole price and has no ranks.
        lesson = Learning.Learn(Bolt, new(lesson.Who.Hero with { Purse = Coins(650) }), 650);
        Assert.Equal(Hero(5, 0, after, new() { Id = Bolt }), lesson.Who.Hero);
    }

    [Fact]
    public void OnlyAKnownSpellIsUnlearned()
    {
        var who = new Learner(Hero(5, 100, new() { Id = Own }, Ranked(Lost, 4000, ("power", 3))));
        foreach (var id in new[] { Bolt, "nothing", Lost }) // The last one's mod is gone: it isn't shown, and stays with its ranks (GM7-P14).
        {
            Assert.Null(Learning.QuestionBeforeUnlearning(id, who));
            Refused(Learning.Unlearn(id, who), who, LearningRefusal.NotKnown, "That spell isn't known.");
        }
        // A creature's own, which somebody was given, can go too.
        Assert.Equal([Lost], Learning.Unlearn(Own, who).Who.Hero.SpellsOrEmpty.Select(spell => spell.Id));
    }

    // ---------- A companion ----------

    /// <summary>The spells and the level are the companion's own, the money is the hero's.</summary>
    [Fact]
    public void TheHeroPaysForACompanion()
    {
        ActorSheet hero = Hero(90, 1000, new KnownSpell { Id = Bolt }), companion = Hero(10, 77) with { Race = "elf" };
        var who = new Learner(hero, companion);
        var lesson = Learning.Learn(Bolt, who, 650);
        Assert.Equal(new Learner(hero with { Purse = Coins(350) }, companion with { Spells = [new() { Id = Bolt }] }), lesson.Who);
        Refused(Learning.Learn(Bolt, lesson.Who, 100), lesson.Who, LearningRefusal.AlreadyKnown, "Fire Bolt is known already.");
        Refused(Learning.Learn("tier-4", who, 0), who, LearningRefusal.LevelTooLow, "Tier 4 is learned from level 20.");
        Refused(Learning.Learn(Bolt, who, 1001), who, LearningRefusal.TooFewCoins, "You do not have enough coin to learn that spell.");
        var ranked = new Learner(hero, companion with { Spells = [Ranked(Bolt, 200, ("power", 1))] });
        Assert.Equal(new Learner(hero with { Purse = Coins(1100) }, companion with { Spells = null }), Learning.Unlearn(Bolt, ranked).Who);
    }

    // ---------- The new spells ----------

    /// <summary>
    /// The 549 as the drafts have them. The 32 that call somebody have no part that says so yet (GM7 steps A5 and A6): here each has one, of a creature of its
    /// own name.
    /// </summary>
    internal static Dictionary<string, Spell> New { get; } = SpellDrafts.Made.ToDictionary(spell => spell.Key, spell => spell.Value.Kind == Spell.Summon ? spell.Value with { Parts = [new SpellPart.Summon { Creature = spell.Key }] } : spell.Value);

    /// <summary>Each of the 517 is taught at a Tower, from the first level that is offered it on, for what its draft says; the 32 summons once their creatures are there (GM7-10).</summary>
    [Fact]
    public void EveryNewSpellCanBeLearnedAtItsLevel()
    {
        var summons = New.Where(spell => spell.Value.Kind == Spell.Summon).Select(spell => spell.Key).ToList();
        SpellCatalogue without = new(New), with = new(New, summons);
        Assert.Equal((549, 32), (New.Count, summons.Count));
        foreach (var (spells, taught) in new[] { (without, New.Keys.Except(summons).ToList()), (with, New.Keys.ToList()) })
        {
            var goods = ShopGoods.Of(ItemRulesTests.Rules.Catalogue, spells);
            Assert.Equal(taught, goods.Spells.Select(spell => spell.Id));
            var tower = new MagicShops(ItemRulesTests.Rules, spells, MagicPlace.Tower, "alderkeep");
            var shelves = new TownState { Stocks = new ShopStocks().With("alderkeep", new SettlementStock { Spells = [.. New.Keys] }) };
            foreach (var spell in goods.Spells)
            {
                var (price, level) = (New[spell.Id].PriceSilver, Math.Max(1, (spell.Tier - 1) * 10 - 10));
                Assert.Equal(New[spell.Id].Tier, spell.Tier);
                var lesson = tower.Learn(spell.Id, new(Hero(level, price)), shelves);
                Assert.Equal((null, Hero(level, 0, new KnownSpell { Id = spell.Id })), (lesson.Refusal, lesson.Who.Hero));
                Assert.Equal(LearningRefusal.TooFewCoins, tower.Learn(spell.Id, new(Hero(level, price - 1)), shelves).Refusal);
                // Who is a level too young is told the one at which it was learned just now.
                var young = new Learner(Hero(level - 1, price));
                if (level > 1)
                    Refused(tower.Learn(spell.Id, young, shelves), young, LearningRefusal.LevelTooLow, $"{New[spell.Id].Name} is learned from level {level}.");
            }
            Assert.All(summons, id => Assert.Equal(spells == with ? null : LearningRefusal.NoCreature, tower.Learn(id, new(Hero(100, 1_000_000)), shelves).Refusal));
        }
    }

    /// <summary>A summon waits for each creature it calls, and comes on by itself once all their records are in the game's data (GM7-10). A file of the name that is no record isn't one.</summary>
    [Fact]
    public void ASummonComesWithItsCreatures()
    {
        const string retinue = "summon-imp-retinue-dark-summon", imp = "void-imp-monster-level-12";
        using var mod = new ScratchFolder();
        Directory.CreateDirectory(mod["data/creatures"]);
        var called = Assert.IsType<SpellPart.Summon>(Assert.Single(SpellDataTests.Committed().Spells[retinue].Parts));
        Assert.Equal(imp, called.Creature);
        var two = SpellDataTests.Committed().Spells[retinue] with { Parts = [called, called with { Creature = "wolf" }] };
        Directory.CreateDirectory(mod["data/spells"]);
        File.WriteAllText(mod["data/spells/two.json"], RecordSerializer.ToJson(two));
        (bool Imps, bool Both, bool None) There()
        {
            using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(mod.Root)]);
            var spells = SpellCatalogue.Read(data);
            return (spells.HasCreaturesOf(spells.Spells[retinue]), spells.HasCreaturesOf(spells.Spells["two"]), spells.HasCreaturesOf(new()));
        }
        Assert.Equal((false, false, true), There());
        File.WriteAllText(mod[$"data/creatures/{imp}"], "an imp");
        Assert.Equal((false, false, true), There());
        File.Delete(mod[$"data/creatures/{imp}"]);
        // Any record stands for a creature's here: theirs is GM9's.
        File.WriteAllText(mod[$"data/creatures/{imp}.json"], RecordSerializer.ToJson(two));
        Assert.Equal((true, false, true), There());
        File.WriteAllText(mod["data/creatures/wolf.json"], RecordSerializer.ToJson(two));
        Assert.Equal((true, true, true), There());
    }

    /// <summary>What a Tower and the Institute draw of them, at every level: each can be learned there by who looked in.</summary>
    [Fact]
    public void WhatIsDrawnCanBeLearned()
    {
        var spells = new SpellCatalogue(New);
        var shops = new StockMaker(ItemRulesTests.Rules, ShopGoods.Of(ItemRulesTests.Rules.Catalogue, spells));
        MagicShops tower = new(ItemRulesTests.Rules, spells, MagicPlace.Tower, "alderkeep"), institute = new(ItemRulesTests.Rules, spells, MagicPlace.Institute);
        var early = 0;
        for (var level = 1; level <= 100; level++)
        {
            var draws = Draws.From((ulong)level);
            var state = new TownState { Stocks = shops.StockUp(new(), OldTowns.Castle, level, 0, draws.Next), Institute = shops.StockUpInstitute(null, level, 0, draws.Next) };
            var who = new Learner(Hero(level, 1_000_000));
            Assert.Equal((12, 12), (tower.Goods(state, who.Hero).Spells.Count, institute.Goods(state, who.Hero).Spells.Count));
            Assert.All(tower.Goods(state, who.Hero).Spells, id => Assert.Null(tower.WhyNotLearn(id, who, state)));
            Assert.All(institute.Goods(state, who.Hero).Spells, id => Assert.Null(institute.WhyNotLearn(id, who, state)));
            // One in ten Towers has one the hero is too young for; the Institute never has.
            early += state.Stocks.Settlements["alderkeep"].Spells.Count(id => SpellLearning.LevelOf(New[id].Tier) > level);
            Assert.DoesNotContain(state.Institute!.Spells, id => SpellLearning.LevelOf(New[id].Tier) > level);
        }
        Assert.InRange(early, 5, 20);
    }
}
