using System.Text.Json.Nodes;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>Potions outside a battle where the port parts from the old game or its uses don't reach (GM6 step A6; <see cref="OldPotionTests"/> has the rest).</summary>
public class PotionRulesTests
{
    const string Health = "consumable-potion-of-lesser-health", Better = "consumable-potion-of-health", Mana = "consumable-potion-of-lesser-mana", Panacea = "consumable-panacea";
    const string DoctorsOrders = "armor-masterwork-doctors-orders-50-immyt-immyt-elsth-s1", Pouch = "artifact-triage-pouch-artifact", Thimble = "artifact-menders-thimble-artifact";

    static readonly ItemRules Items = ItemRulesTests.Rules;
    static readonly SheetContext Sheets = Items.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces));
    static readonly PotionRules Potions = new(Items, Sheets);

    static double NoDraw() => throw new InvalidOperationException("no draw");

    static ActorSheet Person(string race = "human", string[]? pack = null, string? robe = null, string? first = null, string? second = null, int vitality = 400) => new()
    {
        Race = race, Level = 30, Attributes = AttributeSet.All(40) with { Vitality = vitality }, Hp = 1, Mana = 1,
        Gear = new() { Items = pack ?? [Health, Better], Equipment = new() { Armor = robe, Artifact1 = first, Artifact2 = second } },
    };

    static double Full(ActorSheet sheet) => ActorRules.MaxHp(sheet, Sheets);

    /// <summary>GM6-13: what the drinker and the giver wear counts as in a battle (R12, R13, R25, R27, A17, A21).</summary>
    [Fact]
    public void EveryHealingBonusCounts()
    {
        double Healed(ActorSheet hero, ActorSheet? mira = null)
        {
            IReadOnlyList<Drinker> companions = mira is null ? [] : [new("bo", "Bo", Person()), new("mira", "Mira", mira)];
            var use = Potions.Drink(Better, mira is null ? null : "mira", hero, companions, PotionBonuses.None, NoDraw);
            Assert.Null(use.Refusal);
            var drinker = mira is null ? use.Hero : use.Companions[1].Sheet;
            Assert.Equal((1 + use.Hp, 0.0, 1.0), (drinker.Hp, use.Mana, drinker.Mana));
            Assert.Equal(mira is null ? $"You drink Potion of Health: +{use.Hp} HP." : $"Mira drinks Potion of Health: +{use.Hp} HP.", use.Message);
            // The other companion, and with one drinking the hero but for the pack, stay as they were.
            if (mira is not null)
                Assert.True(ReferenceEquals(use.Companions[0], companions[0]) && use.Hero with { Gear = hero.Gear } == hero);
            Assert.Equal([Health], use.Hero.GearOrEmpty.Items);
            return use.Hp;
        }

        var plain = Math.Floor(50 + Full(Person()) * 0.15);
        Assert.Equal(plain, Healed(Person()));
        // One's own: only the robe's larger half, times each artifact's.
        Assert.Equal(Math.Floor(plain * 1.5), Healed(Person(robe: DoctorsOrders)));
        Assert.Equal(Math.Floor(plain * 1.1), Healed(Person(first: Pouch)));
        Assert.Equal(Math.Floor(plain * 1.5 * 1.1 * 1.08), Healed(Person(robe: DoctorsOrders, first: Thimble, second: Pouch)));
        // A companion's: what the hero gives, times what they receive.
        Assert.Equal(plain, Healed(Person(), Person()));
        Assert.Equal(Math.Floor(plain * 1.5 * 1.08), Healed(Person(robe: DoctorsOrders, first: Thimble, second: Pouch), Person(first: Thimble)));
        Assert.Equal(Math.Floor(plain * 1.25 * 1.1), Healed(Person(), Person(robe: DoctorsOrders, first: Pouch)));
        Assert.Equal(Math.Floor(plain * 1.5 * 1.25), Healed(Person(robe: DoctorsOrders), Person(robe: DoctorsOrders)));
        Assert.Equal(4, new[] { plain, Math.Floor(plain * 1.25), Math.Floor(plain * 1.5), Math.Floor(plain * 1.5 * 1.25) }.Distinct().Count());
    }

    /// <summary>GM6-13: the Quartermaster's Shared Supplies and his 15 % (A 25). Mana takes no healing bonus.</summary>
    [Fact]
    public void AQuartermastersPotionsRestoreMoreAndAreSometimesKept()
    {
        var hero = Person(pack: [Panacea], robe: DoctorsOrders) with { Gear = new() { Items = [Panacea], Favourites = [Panacea], Equipment = new() { Armor = DoctorsOrders } } };
        var (hp, mana) = (Full(hero), ActorRules.MaxMana(hero, Sheets));
        var draws = Draws.Of([0.1499, 0.15]);
        var kept = Potions.Drink(Panacea, null, hero, [], new(5, 15), draws.Next);
        // Each step is floored: the potion's, then the gear's.
        var (healed, restored) = (Math.Floor(Math.Floor(hp * 42 / 100) * 1.5), Math.Floor(mana * 42 / 100));
        Assert.Equal((healed, restored, true), (kept.Hp, kept.Mana, kept.Kept));
        Assert.Equal($"You drink Panacea: +{healed} HP, +{restored} Mana. The potion is kept.", kept.Message);
        Assert.Equal(hero with { Hp = 1 + (int)healed, Mana = 1 + (int)restored }, kept.Hero);

        var gone = Potions.Drink(Panacea, null, hero, [], new(5, 15), draws.Next);
        Assert.Equal((false, $"You drink Panacea: +{healed} HP, +{restored} Mana."), (gone.Kept, gone.Message));
        Assert.Equal((0, 0), (gone.Hero.GearOrEmpty.Items.Count, gone.Hero.GearOrEmpty.Favourites.Count));
        // No draw is taken without a chance, nor for a potion that isn't drunk.
        Assert.Null(Potions.Drink(Panacea, null, hero, [], new(5), NoDraw).Refusal);
        Assert.NotNull(Potions.Drink(Health, null, hero, [], new(5, 15), NoDraw).Refusal);
        Assert.Equal(2, draws.Taken.Count);
        // The fixed part grows as well: 25 + 10 % is 26.25 + 10.5 %.
        Assert.Equal(Math.Floor(26.25 + Full(Person()) * 10.5 / 100), Potions.Drink(Health, null, Person(), [], new(5), NoDraw).Hp);
        // Mana's too: twice 10 + 5 %.
        var thirsty = Person(pack: [Mana]);
        Assert.Equal(Math.Floor(20 + ActorRules.MaxMana(thirsty, Sheets) * 10 / 100), Potions.Drink(Mana, null, thirsty, [], new(100), NoDraw).Mana);
    }

    /// <summary>GM6-13, A 5 and A 24: the hero and a companion alike, and the true reason.</summary>
    [Fact]
    public void NothingHealsAnUndead()
    {
        var (hero, mira) = (Person("undead", [Health, Panacea, Mana], DoctorsOrders), new Drinker("mira", "Mira", Person("undead")));
        var restored = Math.Floor(ActorRules.MaxMana(mira.Sheet, Sheets) * 40 / 100);
        foreach (var companion in new[] { null, "mira" })
        {
            PotionUse Drink(string id, ActorSheet hero, Drinker mira) => Potions.Drink(id, companion, hero, [mira], PotionBonuses.None, NoDraw);
            var (you, theirs) = companion is null ? ("you", "your") : ("Mira", "their");
            Assert.Equal((PotionRefusal.CantBeHealed, $"Potions can't heal {you}."), Said(Drink(Health, hero, mira)));
            // At full HP too: that isn't why.
            Assert.Equal((PotionRefusal.CantBeHealed, $"Potions can't heal {you}."), Said(Drink(Health, hero with { Hp = 9999 }, mira with { Sheet = mira.Sheet with { Hp = 9999 } })));
            // Panacea still gives its Mana, until that is full.
            var use = Drink(Panacea, hero, mira);
            Assert.Equal((0, restored, companion is null ? $"You drink Panacea: +{restored} Mana." : $"Mira drinks Panacea: +{restored} Mana."), (use.Hp, use.Mana, use.Message));
            Assert.Equal(1, companion is null ? use.Hero.Hp : use.Companions[0].Sheet.Hp);
            Assert.Equal((PotionRefusal.CantBeHealed, $"Potions can't heal {you}, and {theirs} Mana is full."), Said(Drink(Panacea, hero with { Mana = 999 }, mira with { Sheet = mira.Sheet with { Mana = 999 } })));
            Assert.Equal((PotionRefusal.FullStrength, "Already at full strength."), Said(Drink(Mana, hero with { Mana = 999 }, mira with { Sheet = mira.Sheet with { Mana = 999 } })));
        }
    }

    static (PotionRefusal?, string) Said(PotionUse use) => (use.Refusal, use.Message);

    /// <summary>
    /// GM6-40: each effect goes to whom its recipient names, as in a battle. Only a mod's potions name anybody but the one it is handed
    /// to: for the whole party the line says the sum, and the refusal is right when nobody gains anything.
    /// </summary>
    [Fact]
    public void EachEffectGoesToWhomItNames()
    {
        const string Round = "consumable-round-for-all", Selfish = "consumable-nip", Mixed = "consumable-toast", Kiss = "consumable-kiss";
        using var scratch = new ScratchFolder();
        var assets = Path.Combine(RaceOracle.Engine, "Assets", "Data");
        const string folder = "data/items/consumables";
        Directory.CreateDirectory(scratch[folder]);
        void Potion(string id, string name, params (Effect Effect, string Recipient)[] effects) =>
            File.WriteAllBytes(scratch[$"{folder}/{id}.json"], RecordSerializer.ToJsonUtf8(typeof(ItemConsumable), Items.Catalogue.Consumables[Health] with
            {
                Name = name, OutsideBattle = true, Effects = [.. effects.Select(e => new AppliedEffect { Effect = e.Effect, Recipient = e.Recipient })],
            }));
        var heal = new Heal { Amount = 50, MaxPercent = 10 };
        Potion(Round, "Round for All", (heal, AppliedEffect.AllAllies));
        Potion(Selfish, "Nip", (heal, AppliedEffect.Self));
        Potion(Mixed, "Toast", (heal, AppliedEffect.FriendlyTarget), (new RestoreMana { Amount = 7 }, AppliedEffect.Self));
        Potion(Kiss, "Kiss", (heal, AppliedEffect.Target), (new RestoreMana { Amount = 7 }, AppliedEffect.AllEnemies));
        using var data = new VirtualFileSystem([Mount.Folder(assets), Mount.Folder(scratch.Root)]);
        var potions = new PotionRules(ItemRules.Load(data), Sheets);

        string[] pack = [Round, Selfish, Mixed, Kiss];
        var hero = Person(pack: pack, robe: DoctorsOrders);
        Drinker bo = new("bo", "Bo", Person(vitality: 90)), mira = new("mira", "Mira", Person(vitality: 250));
        double Base(ActorSheet sheet) => Math.Floor(50 + Full(sheet) * 0.1);
        // The robe: half more on oneself, on others too, as in EveryHealingBonusCounts.
        var (his, bos, miras) = (Math.Floor(Base(hero) * 1.5), Math.Floor(Base(bo.Sheet) * 1.5), Math.Floor(Base(mira.Sheet) * 1.5));
        Assert.Equal(3, new[] { his, bos, miras }.Distinct().Count());
        (double, double, double) Hp(PotionUse use) => (use.Hero.Hp, use.Companions[0].Sheet.Hp, use.Companions[1].Sheet.Hp);
        PotionUse Drink(string id, string? to, ActorSheet hero, Drinker bo, Drinker mira) => potions.Drink(id, to, hero, [bo, mira], PotionBonuses.None, NoDraw);

        foreach (var to in new[] { null, "bo", "mira" })
        {
            var all = Drink(Round, to, hero, bo, mira);
            Assert.Equal(((1 + his, 1 + bos, 1 + miras), his + bos + miras, $"Everyone drinks Round for All: +{his + bos + miras} HP."), (Hp(all), all.Hp, all.Message));
            Assert.Equal([Selfish, Mixed, Kiss], all.Hero.GearOrEmpty.Items);
            // What is for the user is the hero's, whoever it is handed to.
            var own = Drink(Selfish, to, hero, bo, mira);
            Assert.Equal(((1 + his, 1.0, 1.0), $"You drink Nip: +{his} HP."), (Hp(own), own.Message));
            Assert.Equal((PotionRefusal.CantBeHealed, "Potions can't heal you."), Said(Drink(Selfish, to, hero with { Race = "undead" }, bo, mira)));
        }
        // Alone the hero is everybody.
        Assert.Equal($"You drink Round for All: +{his} HP.", potions.Drink(Round, null, hero, [], PotionBonuses.None, NoDraw).Message);
        // One draw for all, and one bonus.
        var draws = Draws.Of([0.1]);
        var kept = potions.Drink(Round, null, hero, [bo, mira], new(0, 15), draws.Next);
        Assert.Equal(($"Everyone drinks Round for All: +{his + bos + miras} HP. The potion is kept.", 1, true), (kept.Message, draws.Taken.Count, kept.Hero.GearOrEmpty.Items.Contains(Round)));

        // One who gains is enough. Whom nothing heals isn't healed, and doesn't keep the others from it.
        ActorSheet Whole(ActorSheet sheet) => sheet with { Hp = (int)Full(sheet), Mana = 999 };
        var (well, dead) = (bo with { Sheet = Whole(bo.Sheet) }, mira with { Sheet = mira.Sheet with { Race = "undead" } });
        var one = Drink(Round, null, hero, well, dead);
        Assert.Equal(((1 + his, (double)well.Sheet.Hp, 1.0), $"Everyone drinks Round for All: +{his} HP."), (Hp(one), one.Message));
        var last = Drink(Round, null, Whole(hero), well, mira);
        Assert.Equal($"Everyone drinks Round for All: +{miras} HP.", last.Message);
        foreach (var to in new[] { null, "bo", "mira" })
        {
            Assert.Equal((PotionRefusal.FullStrength, "Already at full strength."), Said(Drink(Round, to, Whole(hero), well, mira with { Sheet = Whole(mira.Sheet) })));
            Assert.Equal((PotionRefusal.FullStrength, "Already at full strength."), Said(Drink(Round, to, Whole(hero), well, dead)));
        }

        // Two of three: the one it is handed to is named; two of two are everyone.
        var toast = Drink(Mixed, "mira", hero, bo, mira);
        Assert.Equal(((1.0, 1.0, 1 + miras), 8, 1, $"Mira drinks Toast: +{miras} HP, +7 Mana."), (Hp(toast), toast.Hero.Mana, toast.Companions[1].Sheet.Mana, toast.Message));
        Assert.Equal($"Everyone drinks Toast: +{miras} HP, +7 Mana.", potions.Drink(Mixed, "mira", hero, [mira], PotionBonuses.None, NoDraw).Message);
        Assert.Equal($"You drink Toast: +{his} HP, +7 Mana.", Drink(Mixed, null, hero, bo, mira).Message);
        // An enemy's outside a battle, where there is none: it is for whoever it is handed to.
        var kiss = Drink(Kiss, "mira", hero, bo, mira);
        Assert.Equal(((1.0, 1.0, 1 + miras), 8, $"Mira drinks Kiss: +{miras} HP, +7 Mana."), (Hp(kiss), kiss.Companions[1].Sheet.Mana, kiss.Message));
    }

    [Fact]
    public void ARefusalSaysTheTrueReasonAndChangesNothing()
    {
        const string Antidote = "consumable-antidote", Tripwire = "consumable-tripwire", Vial = "consumable-toxic-vial";
        IReadOnlyList<Drinker> companions = [new("mira", "Mira", Person())];
        var hero = Person(pack: [Health, Mana, Panacea, Antidote, Tripwire, Vial, "consumable-camping-supplies", "ingredient-meadowmint", "a-thing-of-a-mod-that-is-gone"]);
        void Refused(PotionRefusal why, string message, string id, string? companion = null, ActorSheet? other = null)
        {
            var from = other ?? hero;
            var use = Potions.Drink(id, companion, from, companions, new(5, 100), NoDraw);
            Assert.Equal((why, message), Said(use));
            Assert.Equal((why, message), Potions.WhyNot(id, companion, from, companions));
            Assert.True(ReferenceEquals(from, use.Hero) && ReferenceEquals(companions, use.Companions));
            Assert.Equal((0, 0, false), (use.Hp, use.Mana, use.Kept));
        }

        // GM6-12: a cure is for a battle, however hurt the hero is.
        foreach (var id in new[] { Antidote, "consumable-clarity-draught", "consumable-purging-elixir", Tripwire, Vial, "consumable-draught-of-vigor" })
            Refused(PotionRefusal.OnlyInBattle, "Only in battle.", id);
        foreach (var id in new[] { "consumable-camping-supplies", "ingredient-meadowmint", "a-thing-of-a-mod-that-is-gone" })
            Refused(PotionRefusal.NotAPotion, "That is nothing to drink.", id);
        Refused(PotionRefusal.NotInPack, "Not in your pack.", Better);
        Refused(PotionRefusal.NobodyThere, "No such companion.", Health, "alda");
        var (hp, mana) = ((int)Full(hero), (int)ActorRules.MaxMana(hero, Sheets));
        Refused(PotionRefusal.FullStrength, "Already at full strength.", Health, null, hero with { Hp = hp });
        Refused(PotionRefusal.FullStrength, "Already at full strength.", Mana, null, hero with { Mana = mana });
        Refused(PotionRefusal.FullStrength, "Already at full strength.", Panacea, null, hero with { Hp = hp, Mana = mana });
        // One of the two is enough; the other stays, even above its maximum.
        Assert.Null(Potions.WhyNot(Panacea, null, hero with { Hp = hp }, []));
        var use = Potions.Drink(Panacea, null, hero with { Hp = hp - 1, Mana = 999 }, [], PotionBonuses.None, NoDraw);
        Assert.Equal((hp, 999, "You drink Panacea: +1 HP."), (use.Hero.Hp, use.Hero.Mana, use.Message));
        // The hero's pack, whoever drinks.
        Refused(PotionRefusal.NotInPack, "Not in your pack.", Health, "mira", hero with { Gear = new() });
    }

    [Fact]
    public void ThePackShowsUseForElevenPotions()
    {
        Assert.Equal([.. Items.Catalogue.Consumables.Where(entry => entry.Value.Resource != ItemConsumable.NoResource).Select(entry => entry.Key), Panacea],
            Items.Catalogue.Consumables.Keys.Where(id => PotionRules.DrunkOutside(Items.Get(id)!)));
        Assert.False(PotionRules.DrunkOutside(Items.Get("ingredient-meadowmint")!));

        // A mod's cure that calls itself good outside a battle would do nothing there.
        using var scratch = new ScratchFolder();
        var assets = Path.Combine(RaceOracle.Engine, "Assets", "Data");
        const string folder = "data/items/consumables";
        Directory.CreateDirectory(scratch["overlay/" + folder]);
        var cure = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, folder, "consumable-antidote.json")))!.AsObject();
        cure["outsideBattle"] = true;
        File.WriteAllText(Path.Combine(scratch["overlay/" + folder], "consumable-balm.json"), cure.ToJsonString());
        // And its potion that gives less than a whole HP is drunk for nothing, as in the old game.
        var drop = JsonNode.Parse(File.ReadAllText(Path.Combine(assets, folder, Health + ".json")))!.AsObject();
        drop["name"] = "Drop";
        drop["effects"]![0]!["effect"]!["amount"] = 0.5;
        drop["effects"]![0]!["effect"]!["maxPercent"] = 0;
        File.WriteAllText(Path.Combine(scratch["overlay/" + folder], "consumable-drop.json"), drop.ToJsonString());
        using var data = new VirtualFileSystem([Mount.Folder(assets), Mount.Folder(scratch["overlay"])]);
        var rules = ItemRules.Load(data);
        Assert.True(rules.Get("consumable-balm")!.Consumable!.OutsideBattle);
        Assert.False(PotionRules.DrunkOutside(rules.Get("consumable-balm")!));
        Assert.Equal((PotionRefusal.OnlyInBattle, "Only in battle."), new PotionRules(rules, Sheets).WhyNot("consumable-balm", null, Person(pack: ["consumable-balm"]), []));
        var nothing = new PotionRules(rules, Sheets).Drink("consumable-drop", null, Person(pack: ["consumable-drop"]), [], PotionBonuses.None, NoDraw);
        Assert.Equal(("You drink Drop: no change.", 0, 1), (nothing.Message, nothing.Hero.GearOrEmpty.Items.Count, nothing.Hero.Hp));
    }
}
