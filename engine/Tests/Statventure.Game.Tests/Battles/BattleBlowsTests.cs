using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Tests;

/// <summary>
/// The blows by hand (GM5 step A4): what the port does on purpose unlike the old game (Docs/Game/Combat.md, the faults 7, 13,
/// 18, 20, 25, 26, 27 and 31), and what <see cref="OldBlowsTests"/>' scenes never show.
/// </summary>
public class BattleBlowsTests
{
    const string Sword = "weapon-forged-longsword-30-abdam-hfoak-hfque-s0";
    const string Dagger = "weapon-forged-dagger-30-abdam-hfoak-hfque-s0";
    const string QuasarJet = "weapon-masterwork-quasar-jet-40-rtmyt-abrei-rtrei-s1";
    const string Kugelblitz = "weapon-masterwork-kugelblitz-40-ctmyt-abrei-hmsth-s1";
    const string Keening = "weapon-masterwork-keening-40-elmyt-abrei-hmbir-s1";
    const string Sunder = "weapon-masterwork-sunder-40-hfmyt-abrei-rtrei-s1";
    const string GoldenApex = "weapon-masterwork-golden-apex-40-imdia3-hfsta-elwht";
    const string HellishRebuke = "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred";
    const string Fletcher = "weapon-masterwork-fletcher-40-abexi-abrei-rtrei-s1";
    const string WingedHussar = "weapon-masterwork-winged-hussar-40-rtexi-abrei-rtrei-s1";
    const string ToughOut = "armor-masterwork-tough-out-40-hfmyt-hmdws-hmsca-s1";
    const string Balancer = "armor-masterwork-connected-balancer-40-bbmyt-abslk-abbor-s1";
    const string Hexbane = "armor-masterwork-hexbane-coat-40-bbmyt-hmslk-hmsth-s1";
    const string Vampiric = "armor-forged-brigandine-1-vpiro-vplin-vpiro-s0";
    static string Artifact(string name) => $"artifact-{name}-artifact";

    static Fighter One(string id, BattleSide side, int speed, ActorEquipment? worn = null, string? race = null, FighterTraits? traits = null, int strength = 50, string? summonedBy = null)
    {
        worn ??= new();
        var sheet = new ActorSheet
        {
            Race = race, Level = 40, Hp = int.MaxValue, Mana = int.MaxValue,
            Attributes = AttributeSet.From(key => key switch { AttributeKeys.Speed => speed, AttributeKeys.Strength => strength, AttributeKeys.Vitality => 600, _ => 50 }),
            Gear = new() { Equipment = worn, Items = [.. EquipmentSlots.All.Select(slot => worn[slot]).OfType<string>().Distinct()] },
        };
        return new(id, id, side, ActorRules.Settle(sheet, OldScenes.Rules.Sheets)) { Traits = traits ?? new(), SummonedBy = summonedBy };
    }

    static Fighter Hero(ActorEquipment? worn = null, string? race = null, int speed = 60, int strength = 50) => One("hero", BattleSide.Party, speed, worn, race, strength: strength);
    static Fighter Friend(ActorEquipment? worn = null, string? race = null, string id = "friend", string? summonedBy = null) => One(id, BattleSide.Party, 30, worn, race, summonedBy: summonedBy);
    static Fighter Foe(ActorEquipment? worn = null, string? race = null, string id = "foe", FighterTraits? traits = null, int strength = 50, int speed = 40) =>
        One(id, BattleSide.Enemies, speed, worn, race, traits, strength);

    // A battle begun with these draws; one more than given throws.
    static Battle New(double[] draws, params Fighter[] fighters) => New(OldScenes.Rules, draws, fighters);

    static Battle New(BattleRules rules, double[] draws, params Fighter[] fighters)
    {
        var left = new Queue<double>(draws);
        var battle = new Battle(rules, fighters, () => left.Dequeue());
        battle.Start();
        return battle;
    }

    // Hits, and strikes no critical blow.
    static double[] Hits(int blows = 1) => [.. Enumerable.Repeat(new[] { 0.0, 0.999 }, blows).SelectMany(one => one)];

    static void Hurt(Fighter fighter, double hp) => fighter.Sheet = fighter.Sheet with { Hp = (int)hp };
    static TimedEffect For(int ends, BattleEffect effect, string key = "test", string name = "Test") => new(key, name, effect) { Ends = ends };
    static List<HpLost> Losses(IEnumerable<BattleEvent> happened, string id) => [.. happened.OfType<HpLost>().Where(lost => lost.Fighter == id)];

    [Fact]
    public void ARefusedAttackDrawsAndChangesNothing()
    {
        var (hero, friend, foe) = (Hero(new() { PrimaryHand = Sword }), Friend(), Foe());
        var before = new Battle(OldScenes.Rules, [Hero(), Foe()]);
        Assert.Equal(Refusal.NotItsTurn, before.WhyNotAttack(before.Fighters[1]));
        var battle = New(Hits(2), hero, friend, foe);
        Assert.Equal((Refusal.NoTarget, Refusal.NoTarget, null), (battle.WhyNotAttack(hero), battle.WhyNotAttack(friend), battle.WhyNotAttack(foe)));
        // Two attacks with a held weapon of 2 Action Points out of 5; the third would cost more than is left (fault 18).
        Assert.Equal(3, battle.Attack(foe).OfType<AttackBegan>().Single().ActionPoints);
        battle.Attack(foe);
        var (hp, points) = (foe.Sheet.Hp, battle.ActionPoints);
        Assert.Equal((1.0, Refusal.TooFewActionPoints), (points, battle.WhyNotAttack(foe)));
        Assert.Throws<InvalidOperationException>(() => battle.Attack(foe));
        Assert.Equal((hp, points), (foe.Sheet.Hp, battle.ActionPoints));
        Hurt(foe, 0);
        Assert.Equal(Refusal.NoTarget, battle.WhyNotAttack(foe));
        // Bare hands cost one.
        var fists = New(Hits(5), Hero(), foe = Foe());
        for (var blow = 0; blow < 5; blow++)
            fists.Attack(foe);
        Assert.Equal((0.0, 5), (fists.ActionPoints, foe.DamageHistory.Count));
    }

    [Fact]
    public void WhoFallsStrikesNoMoreAndTheNextHasTheTurn()
    {
        // Felled by spikes, the hero's off hand stays still (fault 7), and what fell spikes nobody (fault 20).
        var brooch = new ActorEquipment { Artifact1 = Artifact("thornknot-brooch") };
        var (hero, friend, foe) = (Hero(new() { PrimaryHand = Dagger, OffHand = Dagger }), Friend(), Foe(brooch));
        var battle = New(Hits(), hero, friend, foe);
        Hurt(hero, 1);
        var happened = battle.Attack(foe);
        Assert.Single(happened.OfType<StrikeLanded>());
        Assert.Equal(new Fell("hero", "foe"), Assert.Single(happened.OfType<Fell>()));
        Assert.Equal("foe", Assert.IsType<TurnBegan>(happened[^1]).Fighter);

        (hero, foe) = (Hero(new() { PrimaryHand = Dagger, OffHand = Dagger }), Foe(brooch));
        battle = New(Hits(), hero, foe);
        Hurt(foe, 1);
        happened = battle.Attack(foe);
        Assert.Equal(new Fell("foe", "hero"), happened[^1]);
        Assert.Empty(Losses(happened, "hero"));

        // With a whole side down nobody's turn comes.
        (hero, foe) = (Hero(strength: 300), Foe(brooch));
        battle = New(Hits(), hero, foe);
        Hurt(hero, 1);
        Assert.IsType<Fell>(battle.Attack(foe)[^1]);
        Assert.Null(battle.Current);
    }

    [Fact]
    public void WhatGetsThroughIsAtLeastOne()
    {
        // The old game's factor after Armor made a blow of 1 one of 0 (fault 13).
        var (hero, foe) = (Hero(strength: 1), Foe());
        var battle = New(Hits(3), hero, foe);
        foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, 900)), For(9, new BattleEffect.DamageTakenPercent(-90), "guard")];
        Assert.Equal(1, Losses(battle.Attack(foe), "foe").Single().Amount);
        Assert.Equal(1, battle.OutlookOf(hero, foe)[0].Damage);
        // Nothing gets through a full ward, nor an immunity.
        foe.Effects = [For(9, new BattleEffect.DamageTakenPercent(-100))];
        Assert.Empty(Losses(battle.Attack(foe), "foe"));
        var stone = Foe(traits: new() { Resistances = new Dictionary<string, double> { ["physical"] = 100 } });
        Assert.Empty(Losses(New(Hits(), Hero(), stone).Attack(stone), "foe"));
    }

    [Fact]
    public void ASplashIsAShareOfTheBlowAndNoBonusCountsTwice()
    {
        // Kugelblitz: 15 % to every other enemy, through its own Armor (GM5-9, fault 31).
        (double Blow, double Splash) Shot(double bonus, double armor)
        {
            var (hero, foe, other) = (Hero(new() { PrimaryHand = Kugelblitz }, strength: 200), Foe(), Foe(id: "other"));
            var battle = New(Hits(), hero, foe, other);
            hero.Effects = [For(9, new BattleEffect.DamagePercent(bonus))];
            other.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, armor))];
            var happened = battle.Attack(foe);
            // Both are marked, until their next turn is over (fault 25).
            Assert.All([foe, other], struck => Assert.Equal((new BattleEffect.SpellCostPercent(-50), 2), (struck.Effects[^1].Effect, struck.Effects[^1].Ends)));
            return (Losses(happened, "foe").Single().Amount, Losses(happened, "other").Single().Amount);
        }

        var (plain, raised) = (Shot(0, -100), Shot(50, -100));
        Assert.Equal(Math.Floor(plain.Blow * 0.15), plain.Splash);
        Assert.InRange(raised.Blow, plain.Blow * 1.5 - 1, plain.Blow * 1.5 + 1);
        Assert.Equal(Math.Floor(raised.Blow * 0.15), raised.Splash);
        Assert.InRange(Shot(0, 200).Splash, 1, plain.Splash - 1);
    }

    [Fact]
    public void UnreducibleDamageGoesPastGuardsButNotPastWhatSavesALife()
    {
        var (hero, foe, other) = (Hero(new() { PrimaryHand = Keening }, strength: 200), Foe(), Foe(new() { Artifact1 = Artifact("warding-cord"), Artifact2 = Artifact("second-chance-locket") }, id: "other"));
        var battle = New(Hits(2), hero, foe, other);
        other.Barrier = 500;
        var happened = battle.Attack(foe);
        Assert.Equal((Math.Floor(Losses(happened, "foe").Single().Amount * 0.4), 0.0), (Losses(happened, "other").Single().Amount, Losses(happened, "other").Single().Absorbed));
        Assert.Equal(500, other.Barrier);
        Hurt(other, 5);
        Assert.Equal(new Saved("other", 1, new(CauseKind.Item, Artifact("second-chance-locket"), "Second Chance Locket")), battle.Attack(foe).OfType<Saved>().Single());
        Assert.Equal(1, other.Sheet.Hp);
    }

    [Fact]
    public void AnArrowtipRainFallsOnAllOthers()
    {
        var (hero, foe, other) = (Hero(new() { PrimaryHand = Kugelblitz, Artifact1 = Artifact("arrowtip-rain"), Artifact2 = Artifact("sunforged-sigil") }), Foe(), Foe(id: "other"));
        var battle = New(Hits(), hero, foe, other);
        other.Effects = [For(9, new BattleEffect.DamageTakenPercent(-50))];
        var happened = battle.Attack(foe);
        var blow = Losses(happened, "foe").Single().Amount;
        // Its own defences but what lowers all damage don't count.
        Assert.Equal(Math.Floor(blow * 0.25 * 0.5), Losses(happened, "other").Single(lost => lost.Cause.Name == "Arrowtip Rain").Amount);
    }

    [Fact]
    public void AFletchersHitsEachTakeTheirOwnPartOfTheArmor()
    {
        var (hero, foe) = (Hero(new() { PrimaryHand = Fletcher }), Foe());
        // A hit, a hit, and the second strike critically.
        var battle = New([0, 0.999, 0, 0], hero, foe);
        var armor = battle.ValuesOf(foe).Armor;
        battle.Attack(foe);
        Assert.Equal(Math.Floor(armor * 0.8), battle.ValuesOf(foe).Armor);
        battle.Attack(foe);
        Assert.Equal([-20.0, -40], foe.Effects.Select(timed => ((BattleEffect.DefensePercent)timed.Effect).Amount));
        Assert.Equal(Math.Floor(armor * (1 - 60 / 100.0)), battle.ValuesOf(foe).Armor);
        // One whole turn of the one who was struck.
        battle.EndTurn();
        Assert.Equal(("foe", 2), (battle.Current!.Id, foe.Effects.Count));
        battle.EndTurn();
        while (battle.Current != foe)
            battle.EndTurn();
        Assert.Empty(foe.Effects);
        // A Satyr takes none.
        var satyr = Foe(race: "satyr");
        New(Hits(), Hero(new() { PrimaryHand = Fletcher }), satyr).Attack(satyr);
        Assert.Empty(satyr.Effects);
    }

    [Fact]
    public void AWingedHussarStrikesByItsEvasion()
    {
        var (hero, foe) = (Hero(new() { PrimaryHand = WingedHussar }), Foe());
        var battle = New([], hero, foe);
        foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100))];
        var weapon = battle.LoadoutOf(hero).Primary;
        double Expected() => Math.Floor(battle.NumbersOf(hero, weapon).Power * (1 + Math.Floor(battle.ValuesOf(hero).Evasion / 4) / 100));
        var plain = battle.OutlookOf(hero, foe)[0].Damage;
        Assert.InRange(plain, Expected() - 1, Expected() + 1);
        hero.Effects = [For(9, new BattleEffect.DefenseFlat(DefenseKeys.Evasion, 200))];
        Assert.InRange(battle.OutlookOf(hero, foe)[0].Damage, Expected() - 1, Expected() + 1);
        Assert.True(battle.OutlookOf(hero, foe)[0].Damage >= Math.Floor(plain * 1.35), "50 % more points of percent at 200 more Evasion");
    }

    [Fact]
    public void AToughOutHoldsByChanceEveryTimeAgainstEnemies()
    {
        // Every lethal blow rolls: 24 % holds, 25 % doesn't.
        var (hero, foe) = (Hero(new() { PrimaryHand = Sword }), Foe(new() { OffHand = ToughOut }));
        var battle = New([0, 0.999, 0.24, 0, 0.999, 0.25], hero, foe);
        Hurt(foe, 5);
        Assert.Equal((4.0, 1), (Losses(battle.Attack(foe), "foe").Single().Amount, foe.Sheet.Hp));
        Assert.Contains(new Fell("foe", "hero"), battle.Attack(foe));
        // A blow that isn't lethal draws nothing for it, nor does damage of its own side's making.
        (hero, foe) = (Hero(new() { PrimaryHand = Sword }), Foe(new() { OffHand = ToughOut }));
        battle = New(Hits(), hero, foe);
        battle.Attack(foe);
        foe.Effects = [For(9, new BattleEffect.Poison(9999)) with { By = "foe" }];
        Assert.Contains(new Fell("foe", "foe"), battle.EndTurn());
    }

    [Fact]
    public void WhatSavesALifeActsInItsOrder()
    {
        // The Locket once, then the draught, which stays, then the tonic, which is used up.
        var (hero, foe) = (Hero(new() { PrimaryHand = Sword }, strength: 300), Foe(new() { Artifact1 = Artifact("second-chance-locket") }));
        var battle = New(Hits(2), hero, foe);
        foe.Effects = [For(9, new BattleEffect.RiseAgain(30), "tonic", "Tonic"), For(9, new BattleEffect.Undying(0), "draught", "Draught")];
        Hurt(foe, 5);
        Assert.Equal("Second Chance Locket", battle.Attack(foe).OfType<Saved>().Single().Cause.Name);
        Assert.Equal("Draught", battle.Attack(foe).OfType<Saved>().Single().Cause.Name);
        Assert.Equal((1, 2), (foe.Sheet.Hp, foe.Effects.Count));
        foe.Effects = [.. foe.Effects.Where(timed => timed.Name == "Tonic")];
        // Any damage: a poison too.
        foe.Effects = [.. foe.Effects, For(2, new BattleEffect.Poison(50))];
        var rise = Math.Floor(foe.MaxHp!.Value * 0.3);
        Assert.Contains(new RoseAgain("foe", rise, new(CauseKind.Effect, "tonic", "Tonic")), battle.EndTurn());
        Assert.Equal((rise, 1), (foe.Sheet.Hp, foe.Effects.Count));
    }

    [Fact]
    public void TheUndeadDefyDeathLessEachTime()
    {
        var (hero, foe) = (Hero(new() { PrimaryHand = Sword }, strength: 300), Foe(race: "undead"));
        // 80 %, then 60 %: 0.7 holds once.
        var battle = New([0, 0.999, 0.7, 0, 0.999, 0.7], hero, foe);
        Hurt(foe, 1);
        Assert.Contains(battle.Attack(foe), one => one is Saved { Cause.Kind: CauseKind.Race, Hp: 1 });
        Assert.Contains(new Fell("foe", "hero"), battle.Attack(foe));
        // Not against some elements, and no thing without a will.
        foreach (var traits in new[] { new FighterTraits { Inert = true }, new FighterTraits() })
        {
            (hero, foe) = (Hero(new() { PrimaryHand = Sword }, strength: 300), Foe(race: "undead", traits: traits));
            battle = New(traits.Inert ? Hits() : [], hero, foe, Foe(id: "other", speed: 10));
            Hurt(foe, 1);
            foe.Effects = traits.Inert ? [] : [For(9, new BattleEffect.Burn(100, "holy"))];
            Assert.Contains(traits.Inert ? battle.Attack(foe) : battle.EndTurn(), one => one is Fell);
        }
    }

    [Fact]
    public void ABalancersBurdenIsSharedOnce()
    {
        var worn = new ActorEquipment { Armor = Balancer };
        var (hero, foe) = (Hero(new() { PrimaryHand = Sword }), Foe(worn));
        // The second wears one as well, and passes nothing on; the thing without a will takes no part.
        var (second, third, thing) = (Foe(worn, id: "second"), Foe(id: "third"), Foe(id: "thing", traits: new() { Inert = true }));
        var battle = New(Hits(), hero, foe, second, third, thing);
        var blow = battle.OutlookOf(hero, foe)[0].Damage;
        var happened = battle.Attack(foe);
        var (away, each) = (Math.Floor(blow / 2), Math.Floor(Math.Floor(blow / 2) / 2));
        Assert.Equal((blow - away, each, each), (Losses(happened, "foe").Single().Amount, Losses(happened, "second").Single().Amount, Losses(happened, "third").Single().Amount));
        Assert.Equal((away, each, 2, false), happened.OfType<BurdenShared>().Select(shared => (shared.Amount, shared.Each, shared.Allies, shared.Healing)).Single());
        Assert.Empty(Losses(happened, "thing"));

        // Healing is shared as well, whatever heals (fault 27); with nobody there the part is lost.
        var (healed, friend) = (Hero(worn), Friend());
        battle = New([], healed, friend, Foe());
        (healed.Effects, var hp) = ([For(9, new BattleEffect.Regeneration(10, 0))], 100);
        Hurt(healed, hp);
        Hurt(friend, hp);
        while (battle.Current != healed || healed.Turns < 2)
            happened = battle.EndTurn();
        var heal = Math.Floor(healed.MaxHp!.Value * 0.1);
        Assert.Equal((heal - Math.Floor(heal / 2), Math.Floor(heal / 2)), (healed.Sheet.Hp - hp, friend.Sheet.Hp - hp));
        Hurt(friend, 0);
        Hurt(healed, hp);
        while (battle.Current != healed || healed.Turns < 3)
            battle.EndTurn();
        Assert.Equal((heal - Math.Floor(heal / 2), 0), (healed.Sheet.Hp - hp, friend.Sheet.Hp));
    }

    [Fact]
    public void VampiricArmorHealsTheLiving()
    {
        // An Undead can't be healed by anything (fault 26).
        foreach (var race in new[] { null, "undead" })
        {
            var (hero, foe) = (Hero(new() { PrimaryHand = Sword, Armor = Vampiric }, race, strength: 200), Foe());
            var battle = New(Hits(), hero, foe);
            Hurt(hero, 10);
            var happened = battle.Attack(foe);
            var share = OldScenes.Rules.Items.Get(Vampiric)!.Lifesteal;
            Assert.True(share > 0, "it is a vampiric armour");
            Assert.Equal(race is null ? 10 + Math.Floor(Losses(happened, "foe").Single().Amount * share / 100) : 10, hero.Sheet.Hp);
        }
    }

    [Fact]
    public void APlumeRaisesTheFirstFallenHeroOnce()
    {
        // The wearer's own fall counts: it keeps its place, and rises as its turn comes.
        var (hero, friend, foe) = (Hero(new() { Artifact1 = Artifact("phoenix-plume") }), Friend(), Foe(new() { PrimaryHand = Sword }, strength: 900));
        var battle = New(Hits(4), hero, friend, foe);
        battle.EndTurn();
        Hurt(hero, 1);
        Hurt(friend, 1);
        var plume = new Cause(CauseKind.Item, Artifact("phoenix-plume"), "Phoenix Plume");
        Assert.Contains(new PlumeKindled("hero", "hero", plume), battle.Attack(hero));
        // Another's fall waits for no one now: the Plume has its one.
        Assert.DoesNotContain(battle.Attack(friend), one => one is PlumeKindled);
        var happened = battle.EndTurn();
        var hp = Math.Floor(hero.MaxHp!.Value * 0.3);
        Assert.Contains(new RoseAgain("hero", hp, plume), happened);
        Assert.Equal(("hero", hp), (battle.Current!.Id, hero.Sheet.Hp));
        while (battle.Current != foe)
            battle.EndTurn();
        Hurt(hero, 1);
        Assert.DoesNotContain(battle.Attack(hero), one => one is PlumeKindled);
        // A summon is no hero.
        var (summon, wearer) = (Friend(id: "summon", summonedBy: "hero"), Hero(new() { Artifact1 = Artifact("phoenix-plume") }));
        battle = New(Hits(), wearer, summon, foe = Foe(new() { PrimaryHand = Sword }, strength: 900));
        battle.EndTurn();
        Hurt(summon, 1);
        Assert.DoesNotContain(battle.Attack(summon), one => one is PlumeKindled);
    }

    [Fact]
    public void AGolemComesOnceWhenItsMasterIsHurt()
    {
        var called = new List<string>();
        var golem = One("golem", BattleSide.Party, 10).Sheet;
        var rules = new BattleRules(ItemRulesTests.Rules, OldScenes.Rules.Sheets)
        {
            Creature = id =>
            {
                called.Add(id);
                return id == "steelguard-golem-level-35" ? new(id, "Steelguard Golem", golem, new() { BaseArmor = 65 }) : null;
            },
        };
        var (hero, foe) = (Hero(new() { Artifact1 = Artifact("titanfall") }), Foe(new() { PrimaryHand = Sword }));
        var battle = New(rules, Hits(2), hero, foe);
        battle.EndTurn();
        Hurt(hero, Math.Floor(hero.MaxHp!.Value / 2) + 1);
        var titanfall = new Cause(CauseKind.Item, Artifact("titanfall"), "Titanfall");
        Assert.Contains(new Summoned("summon-1", "hero", titanfall), battle.Attack(hero));
        var came = battle.Find("summon-1")!;
        var whole = New([], One("golem", BattleSide.Party, 10, traits: new() { BaseArmor = 65 }), Foe()).Find("golem")!.MaxHp!.Value;
        Assert.Equal(("Steelguard Golem", BattleSide.Party, "hero", false, 0.0), (came.Name, came.Side, came.SummonedBy, came.IsHero, came.Meter));
        // 130 % of its strength.
        Assert.Equal((Math.Floor(whole * 1.3), Math.Floor(whole * 1.3)), (came.MaxHp!.Value, came.Sheet.Hp));
        Assert.Equal(new BattleEffect.DamagePercent(30), Assert.Single(came.Effects).Effect);
        battle.Attack(hero);
        Assert.Equal(["steelguard-golem-level-35"], called);
    }

    [Fact]
    public void AHeroIsAskedBeforeItAnswersDamage()
    {
        Battle Struck(out Fighter hero, out Fighter foe)
        {
            (hero, foe) = (Hero(new() { PrimaryHand = HellishRebuke }), Foe(new() { PrimaryHand = Sword }, strength: 300));
            var battle = New(Hits(), hero, foe);
            battle.EndTurn();
            var offered = Assert.IsType<ReactionOffered>(battle.Attack(hero)[^1]).Reaction;
            var lost = hero.DamageHistory.Count == 1 ? hero.DamageSum : 0;
            Assert.Equal((offered, "hero", "foe", lost, lost / 5, "fire", 50.0), (battle.Waiting, offered.Fighter, offered.Attacker, offered.Damage, offered.Power, offered.Element, offered.ManaCost));
            // Until then nobody acts.
            Assert.Equal(Refusal.AnswerFirst, battle.WhyNotAttack(hero));
            var (attacked, asked) = (hero, battle);
            Assert.Throws<InvalidOperationException>(() => asked.EndTurn());
            Assert.Throws<InvalidOperationException>(() => asked.Attack(attacked));
            return battle;
        }

        var battle = Struck(out var hero, out var foe);
        var (hp, mana) = (foe.Sheet.Hp, hero.Sheet.Mana);
        Assert.Equal([new ReactionDeclined(battle.Waiting!)], battle.Answer(false));
        Assert.Equal((hp, mana, null), (foe.Sheet.Hp, hero.Sheet.Mana, battle.Waiting));
        Assert.Throws<InvalidOperationException>(() => battle.Answer(true));

        battle = Struck(out hero, out foe);
        var power = battle.Waiting!.Power;
        var happened = battle.Answer(true);
        Assert.IsType<Reacted>(happened[0]);
        Assert.Equal((mana - 50, Math.Floor(power)), (hero.Sheet.Mana, Losses(happened, "foe").Single().Amount));
        Assert.Null(battle.Waiting);

        // An enemy decides by itself: not for less than a tenth of the price, unless it kills, nor into its last tenth of Mana.
        foreach (var (foesMana, herosHp, answers) in new[] { (1000, 1000, true), (55, 1000, false), (55, 1, true), (49, 1, false) })
        {
            (hero, foe) = (Hero(new() { PrimaryHand = Sword }, strength: 300), Foe(new() { PrimaryHand = HellishRebuke }));
            battle = New(Hits(), hero, foe);
            foe.MaxMana = 1000;
            foe.Sheet = foe.Sheet with { Mana = foesMana };
            Hurt(hero, herosHp);
            Assert.Equal(answers, battle.Attack(foe).Any(one => one is Reacted));
        }
    }

    [Fact]
    public void LightSplitsIntoFourElementsByThreeDraws()
    {
        // The first, then the last, then the first of what is left: fire, death, water.
        // One who strikes with Basic damage by nature shows it before spells do (GM7).
        static Fighter Striker() => One("hero", BattleSide.Party, 60, new() { PrimaryHand = GoldenApex }, traits: new() { AttackElement = "basic" }, strength: 200);
        var (hero, foe) = (Striker(), Foe());
        var battle = New([0, 0.999, 0, 0.999, 0], hero, foe);
        var happened = battle.Attack(foe);
        var parts = happened.OfType<LightSplit>().Single().Parts;
        Assert.Equal(["basic", "fire", "death", "water"], parts.Select(part => part.Element));
        Assert.Equal(parts.Sum(part => part.Amount), Losses(happened, "foe").Single().Amount);
        // The outlook is the mean: the same with nothing resisted, less by three elevenths of a quarter where one of the others is.
        Assert.Equal(parts.Sum(part => part.Amount), battle.OutlookOf(hero, foe)[0].Damage);
        var warded = Foe(traits: new() { Resistances = new Dictionary<string, double> { ["fire"] = 100 } });
        battle = New([], hero = Striker(), warded);
        Assert.Equal(parts[0].Amount * 4 - parts[0].Amount * 3 / 11, battle.OutlookOf(hero, warded)[0].Damage, 9);
    }

    [Fact]
    public void ASunderedPoolIsSharedToTheLastPoint()
    {
        var (hero, friend, foe) = (Hero(new() { PrimaryHand = Sunder }), Friend(), Foe());
        var (summon, fallen) = (Friend(id: "summon", summonedBy: "hero"), Friend(id: "fallen"));
        var battle = New(Hits(), hero, friend, summon, fallen, foe);
        Hurt(fallen, 0);
        foreach (var one in battle.Fighters)
            one.Sheet = one.Sheet with { Mana = one == foe ? 159 : 0 };
        battle.Attack(foe);
        // 15 of 159: 8 to the first, 7 to the next, none to a summon or the fallen.
        Assert.Equal([8, 7, 0, 0, 144], battle.Fighters.Select(one => one.Sheet.Mana));
    }

    [Fact]
    public void ASpellSentBackIsNotSentBackAgain()
    {
        // A falling star is a spell: a Hexbane Coat sends a quarter of it back, and the other's coat not that.
        var coat = new ActorEquipment { Armor = Hexbane, Artifact1 = Artifact("starfall-orb"), Artifact2 = Artifact("stormcatcher-coil") };
        var (hero, foe) = (Hero(coat), Foe(new() { Armor = Hexbane, Artifact1 = Artifact("stormcatcher-coil") }));
        hero.Sheet = hero.Sheet with { Mana = 0 };
        var battle = new Battle(OldScenes.Rules, [hero, foe], () => 0);
        var happened = battle.Start();
        var star = Assert.Single(Losses(happened, "foe"));
        var back = Assert.Single(Losses(happened, "hero"));
        // The coat's ward of a tenth comes after what its cloth resists.
        double Against(Fighter fighter, double power) => Math.Max(1, Math.Floor(CombatRules.Damage(power, 0, battle.ResistanceOf(fighter, "holy", spell: true), false, 0) * 0.9));
        Assert.Equal(Against(foe, Math.Floor(hero.MaxMana!.Value * 0.15)), star.Amount);
        Assert.Equal((Against(hero, star.Amount * 0.25), "foe", "holy"), (back.Amount, back.By, back.Element));
        // Both spells feed the coils of those they hurt.
        Assert.Equal((Math.Floor(hero.MaxMana.Value * 0.04), foe.MaxMana), (hero.Sheet.Mana, foe.Sheet.Mana));
    }

    [Fact]
    public void AnOutlookChangesNothing()
    {
        var (hero, foe) = (Hero(new() { PrimaryHand = QuasarJet }), Foe());
        var battle = New([0], hero, foe);
        // It never misses, and draws nothing for it: a critical hit, whose light the next strike will have.
        var first = battle.OutlookOf(hero, foe)[0];
        Assert.Equal(100, first.HitPercent);
        Assert.Equal(first.CriticalDamage, Losses(battle.Attack(foe), "foe").Single().Amount);
        var state = (hero.Tally, foe.Sheet, hero.Effects.Count, battle.ActionPoints);
        var next = battle.OutlookOf(hero, foe)[0];
        Assert.InRange(next.Damage, first.Damage * 1.3 - 1, first.Damage * 1.4);
        Assert.Equal(state, (hero.Tally, foe.Sheet, hero.Effects.Count, battle.ActionPoints));
        // Misses in a row make a critical hit likelier.
        hero.Tally = hero.Tally with { HitsWithoutCrit = 3 };
        Assert.True(battle.OutlookOf(hero, foe)[0].CriticalPercent > next.CriticalPercent);
        // The off hand strikes with a quarter.
        var two = Hero(new() { PrimaryHand = Dagger, OffHand = Dagger }, strength: 400);
        battle = New([], two, foe = Foe());
        foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100))];
        var both = battle.OutlookOf(two, foe);
        Assert.Equal((2, true, Math.Floor(both[0].Damage / 4)), (both.Count, both[1].OffHand, both[1].Damage));
    }
}
