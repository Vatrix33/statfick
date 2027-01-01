using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Packs;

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
    const string Rootbark = "armor-masterwork-rootbark-100-elmyt-hmwma-elhel-s2";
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
        // Nobody leaves loot, whose draws are BattleRewardsTests'.
        traits = (traits ?? new()) with { Boss = true, Bounty = new() { Keeps = sheet.Gear.Items } };
        return new(id, id, side, ActorRules.Settle(sheet, OldScenes.Rules.Sheets)) { Traits = traits, SummonedBy = summonedBy };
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
        Assert.Contains(new Fell("foe", "hero"), happened);
        Assert.Empty(Losses(happened, "hero"));

        // With a whole side down nobody's turn comes.
        (hero, foe) = (Hero(strength: 300), Foe(brooch));
        battle = New(Hits(), hero, foe);
        Hurt(hero, 1);
        Assert.Empty(battle.Attack(foe).SkipWhile(one => one is not Fell).OfType<TurnBegan>());
        Assert.Equal((null, BattleOutcome.Defeat), (battle.Current, battle.Outcome));
        // A thing without a will is no side.
        (hero, foe) = (Hero(strength: 300), Foe(brooch));
        battle = New(Hits(), hero, One("crystal", BattleSide.Party, 10, traits: new() { Inert = true }), foe);
        Hurt(hero, 1);
        battle.Attack(foe);
        Assert.Equal((null, BattleOutcome.Defeat), (battle.Current, battle.Outcome));
    }

    [Fact]
    public void ABlowTellsWhetherAGuardTookSomeOfIt()
    {
        (bool Guarded, double Lost) Between(BattleEffect heros, params BattleEffect[] foes)
        {
            var (hero, foe) = (Hero(new() { PrimaryHand = Sword }), Foe());
            var battle = New(Hits(), hero, foe);
            hero.Effects = [For(9, heros)];
            foe.Effects = [.. foes.Select((effect, i) => For(9, effect, $"test-{i}"))];
            var happened = battle.Attack(foe);
            return (happened.OfType<StrikeLanded>().Single().Guarded, Losses(happened, "foe").Sum(lost => lost.Amount));
        }
        (bool Guarded, double Lost) Blow(Stance stance, params BattleEffect[] effects) => Between(new BattleEffect.Stanced(Stance.None), [new BattleEffect.Stanced(stance), .. effects]);
        var (plain, guards, evades) = (Blow(Stance.None), Blow(Stance.Guard), Blow(Stance.Evade));
        Assert.Equal((false, true, false), (plain.Guarded, guards.Guarded, evades.Guarded));
        // Guard raises the Armor, Evade lowers it.
        Assert.True(guards.Lost < plain.Lost && plain.Lost < evades.Lost, $"{guards.Lost} < {plain.Lost} < {evades.Lost}");
        // What soaks up the rest comes after the guard.
        Assert.Equal((true, 0), Blow(Stance.Guard, new BattleEffect.TimedBarrier(100000)));
        // No Armor to raise, only what a stance leaves as it is; nothing gets through anyway; too little for the Armor to matter.
        Assert.False(Blow(Stance.Guard, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100), new BattleEffect.DefenseFlat(DefenseKeys.Armor, 60)).Guarded);
        // An Armor of 1 isn't raised by half of it, though it counts.
        BattleEffect one = new BattleEffect.DefensePercent(DefenseKeys.Armor, -96);
        Assert.Equal((false, Blow(Stance.None, one).Lost), Blow(Stance.Guard, one));
        Assert.True(Blow(Stance.None, one).Lost < Blow(Stance.Evade, one).Lost);
        Assert.Equal((false, 0), Blow(Stance.Guard, new BattleEffect.DamageTakenPercent(-100)));
        Assert.Equal((false, 1), Blow(Stance.Guard, new BattleEffect.DamageTakenPercent(-99.9)));
        // A blow no Armor stops goes past the guard too; and it is the one struck who guards.
        Assert.False(Between(new BattleEffect.ArmorPiercePercent(100), new BattleEffect.Stanced(Stance.Guard)).Guarded);
        Assert.True(Between(new BattleEffect.ArmorPiercePercent(50), new BattleEffect.Stanced(Stance.Guard)).Guarded);
        Assert.False(Between(new BattleEffect.Stanced(Stance.Guard)).Guarded);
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
            // An Executioner's Mark would strike the hurt one harder; the blow it splashes from struck one who isn't.
            var (hero, foe, other) = (Hero(new() { PrimaryHand = Kugelblitz, Artifact1 = Artifact("executioners-mark") }, strength: 200), Foe(), Foe(id: "other"));
            var battle = New(Hits(), hero, foe, other);
            Hurt(other, 200);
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
        // A Balancer passes no part of it on.
        var bearer = Foe(new() { Armor = Balancer });
        Assert.Empty(New(Hits(), Hero(new() { PrimaryHand = Keening }, strength: 200), foe = Foe(id: "first"), bearer) is var third ? third.Attack(foe).OfType<BurdenShared>() : []);
        foe = battle.Find("foe")!;
        Hurt(other, 5);
        Assert.Equal(new Saved("other", 1, new(CauseKind.Item, Artifact("second-chance-locket"), "Second Chance Locket")), battle.Attack(foe).OfType<Saved>().Single());
        Assert.Equal(1, other.Sheet.Hp);
    }

    [Fact]
    public void AnArrowtipRainFallsOnAllOthers()
    {
        var (hero, foe, other) = (Hero(new() { PrimaryHand = Kugelblitz, Artifact1 = Artifact("arrowtip-rain"), Artifact2 = Artifact("executioners-mark") }), Foe(), Foe(id: "other"));
        var battle = New(Hits(), hero, foe, other);
        // Nor what the shooter adds against somebody so hurt: the blow has its bonuses in it.
        Hurt(other, 200);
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
        // Whole fours count: four in a row strike alike.
        hero = Hero(new() { PrimaryHand = WingedHussar }, strength: 4000);
        battle = New([], hero, foe = Foe());
        double At(double evasion)
        {
            hero.Effects = [];
            hero.Effects = [For(9, new BattleEffect.DefenseFlat(DefenseKeys.Evasion, evasion - battle.ValuesOf(hero).Evasion))];
            Assert.Equal(evasion, battle.ValuesOf(hero).Evasion);
            return battle.OutlookOf(hero, foe)[0].Damage;
        }

        Assert.Equal((At(400), At(400)), (At(401), At(403)));
        Assert.True(At(404) > At(403));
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
        // The Locket is for an enemy's damage, not for its own side's.
        var cursed = Foe(new() { Artifact1 = Artifact("second-chance-locket") });
        var own = New([], Hero(), cursed);
        cursed.Effects = [For(9, new BattleEffect.Poison(9999)) with { By = "foe" }];
        Assert.Contains(new Fell("foe", "foe"), own.EndTurn());
        // Any damage: a poison too.
        foe.Effects = [.. foe.Effects, For(2, new BattleEffect.Poison(50))];
        var rise = Math.Floor(foe.MaxHp!.Value * 0.3);
        Assert.Contains(new RoseAgain("foe", rise, new(CauseKind.Effect, "tonic", "Tonic")), battle.EndTurn());
        Assert.Equal((rise, 1), (foe.Sheet.Hp, foe.Effects.Count));
        // Who has risen answers the blow with nothing worn.
        (hero, foe) = (Hero(new() { PrimaryHand = Sword }, strength: 300), Foe(new() { PrimaryHand = "weapon-masterwork-royal-trident-40-hmmyt-abrei-hmbir-s1" }));
        battle = New(Hits(2), hero, foe);
        foe.Effects = [For(9, new BattleEffect.RiseAgain(90), "tonic", "Tonic")];
        Hurt(foe, 5);
        battle.Attack(foe);
        Assert.Empty(foe.Effects);
        battle.Attack(foe);
        Assert.Single(foe.Effects);
    }

    [Fact]
    public void TheUndeadDefyDeathLessEachTime()
    {
        var (hero, foe) = (Hero(new() { PrimaryHand = Sword }, strength: 300), Foe(race: "undead"));
        // 80 %, then 60 %: 0.7 holds once. The event says at what chance.
        var battle = New([0, 0.999, 0.7, 0, 0.999, 0.7], hero, foe);
        Hurt(foe, 1);
        Assert.Contains(battle.Attack(foe), one => one is Saved { Cause.Kind: CauseKind.Race, Hp: 1, Chance: 80 });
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
        // What an ally takes less of as a rule of its own, or of an element, counts on its part (GM7-76); what is for blows alone doesn't.
        foreach (var (less, left) in new (BattleEffect, double)[]
            { (new BattleEffect.DamageTakenPercent(-50), 0.5), (new BattleEffect.Held(new IncomingAttackDamagePercent { Amount = -50, AttackKinds = ["melee"] }), 1) })
        {
            (hero, foe, second) = (Hero(new() { PrimaryHand = Sword }), Foe(worn), Foe(id: "second"));
            battle = New(Hits(), hero, foe, second);
            second.Effects = [For(9, less)];
            Assert.Equal(Math.Floor(away * left), Losses(battle.Attack(foe), "second").Single().Amount);
        }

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
        // Somebody stands by them, or the battle would be lost.
        var battle = New(Hits(4), hero, friend, Friend(id: "third"), foe);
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
        // Somebody else has raised the one it claimed: it has nothing to do.
        var early = New(Hits(), hero = Hero(new() { Artifact1 = Artifact("phoenix-plume") }), friend = Friend(), foe = Foe(new() { PrimaryHand = Sword }, strength: 900));
        early.EndTurn();
        Hurt(friend, 1);
        Assert.Contains(early.Attack(friend), one => one is PlumeKindled { Fighter: "friend", Wearer: "hero" });
        Hurt(friend, 7);
        while (early.Current != hero)
            Assert.DoesNotContain(early.EndTurn(), one => one is RoseAgain);
        Assert.Equal(7, friend.Sheet.Hp);
        (hero, foe) = (battle.Find("hero")!, battle.Find("foe")!);
        Hurt(hero, 1);
        Assert.DoesNotContain(battle.Attack(hero), one => one is PlumeKindled);
        // A summon is no hero.
        var (summon, wearer) = (Friend(id: "summon", summonedBy: "hero"), Hero(new() { Artifact1 = Artifact("phoenix-plume") }));
        battle = New(Hits(), wearer, summon, foe = Foe(new() { PrimaryHand = Sword }, strength: 900));
        battle.EndTurn();
        Hurt(summon, 1);
        Assert.DoesNotContain(battle.Attack(summon), one => one is PlumeKindled);
    }

    /// <summary>GM5-7: whoever falls as their turn starts has no other season then (the old game turned it all the same); once raised it comes with their next turn, whole.</summary>
    [Fact]
    public void ASeasonDoesntTurnForTheFallen()
    {
        static string[] Season(Fighter fighter) => [.. fighter.Effects.Where(timed => timed.Key.StartsWith("wearer-season:", StringComparison.Ordinal)).Select(timed => timed.Key["wearer-season:".Length..])];
        // Summer comes with the third turn, a poison's end before it.
        List<BattleEvent> DiesAsSummerComes(Battle battle, Fighter wearer)
        {
            while (wearer.Turns < 2)
                battle.EndTurn();
            wearer.Effects = [.. wearer.Effects, For(3, new BattleEffect.Poison(1e6))];
            var happened = new List<BattleEvent>();
            while (wearer.Turns < 3)
                happened.AddRange(battle.EndTurn());
            Assert.Contains(happened, one => one is Fell fell && fell.Fighter == wearer.Id);
            Assert.DoesNotContain(happened, one => one is SeasonTurned);
            Assert.Equal(0, wearer.Tally.Season);
            return happened;
        }
        var (hero, foe) = (Hero(new() { Armor = Rootbark }), Foe());
        Assert.IsType<BattleEnded>(DiesAsSummerComes(New([], hero, foe), hero)[^1]);

        var friend = Friend(new() { Armor = Rootbark });
        var battle = New([], hero = Hero(new() { Artifact1 = Artifact("phoenix-plume") }), friend, Foe());
        DiesAsSummerComes(battle, friend);
        while (!friend.Alive)
            battle.EndTurn();
        Assert.Equal((hero, 3, "spring"), (battle.Current, friend.Turns, Assert.Single(Season(friend))));
        var next = new List<BattleEvent>();
        while (battle.Current != friend)
            next.AddRange(battle.EndTurn());
        Assert.Equal(("friend", "Summer"), Assert.Single(next.OfType<SeasonTurned>()) is var turned ? (turned.Fighter, turned.Season) : default);
        Assert.Equal((4, 1), (friend.Turns, friend.Tally.Season));
        Assert.Equal(["summer", "summer"], Season(friend));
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

        // An answer is never answered.
        (hero, foe) = (Hero(new() { PrimaryHand = HellishRebuke }), Foe(new() { PrimaryHand = HellishRebuke }));
        battle = New(Hits(), hero, foe);
        foe.MaxMana = 1000;
        foe.Sheet = foe.Sheet with { Mana = 1000 };
        Hurt(hero, 2);
        hero.Effects = [For(9, new BattleEffect.Undying(0))];
        happened = battle.Attack(foe);
        Assert.Single(happened.OfType<Reacted>());
        Assert.Empty(happened.OfType<ReactionOffered>());

        // It answers enemies alone, not what lasts on its bearer by its own side's doing.
        (hero, foe) = (Hero(new() { PrimaryHand = HellishRebuke }), Foe());
        battle = New([], hero, foe);
        hero.Effects = [For(9, new BattleEffect.Poison(5)) with { By = "hero" }];
        battle.EndTurn();
        while (battle.Current != hero)
            battle.EndTurn();
        Assert.Equal((5, null), (hero.DamageSum, battle.Waiting));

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
        // Nor against a barrier that would take it all.
        (hero, foe) = (Hero(new() { PrimaryHand = Sword }, strength: 300), Foe(new() { PrimaryHand = HellishRebuke }));
        battle = New(Hits(), hero, foe);
        (foe.MaxMana, foe.Sheet, hero.Barrier) = (1000, foe.Sheet with { Mana = 1000 }, 1000);
        Assert.DoesNotContain(battle.Attack(foe), one => one is Reacted);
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
    public void ARunesElementDoesHalfTheDamage()
    {
        // Half of it the blade's, half the rune's, each against its own resistance: a full one to one of them halves the blow.
        const string Runed = "weapon-forged-longsword-60-rtiro-rtiro-rtoak-s1cin";
        double Against(params string[] immune)
        {
            var foe = Foe(traits: new() { Resistances = immune.ToDictionary(element => element, _ => 100.0) });
            foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100))];
            var hero = Hero(new() { PrimaryHand = Runed }, strength: 200);
            return New([], hero, foe).OutlookOf(hero, foe)[0].Damage;
        }

        var whole = Against();
        Assert.InRange(Against("fire"), whole / 2 - 1, whole / 2);
        Assert.Equal(Against("fire"), Against("physical"));
        Assert.Equal(0, Against("fire", "physical"));
    }

    [Fact]
    public void ATridentsWrathGrowsThreefoldAndABellNeverShrinksABarrier()
    {
        var (hero, foe) = (Hero(new() { PrimaryHand = "weapon-masterwork-royal-trident-40-hmmyt-abrei-hmbir-s1" }), Foe());
        var battle = New(Hits(5), hero, foe);
        battle.EndTurn();
        var grown = new List<double>();
        for (var blow = 0; blow < 4; blow++)
        {
            battle.Attack(hero);
            grown.Add(((BattleEffect.AttributePercent)hero.Effects.Single().Effect).Amount);
        }
        Assert.Equal([5.0, 10, 15, 15], grown);

        // Keening's echo goes past a barrier: the bell rings, and the bigger barrier stays.
        foreach (var barrier in new[] { 0.0, 1000 })
        {
            var friend = Friend(new() { Artifact1 = Artifact("wardens-bell") });
            battle = New(Hits(), hero = Hero(), friend, foe = Foe(new() { PrimaryHand = Keening }));
            battle.EndTurn();
            Hurt(hero, Math.Floor(hero.MaxHp!.Value * 0.29));
            hero.Barrier = barrier;
            var raised = battle.Attack(friend).OfType<BarrierRaised>().Single();
            Assert.Equal(("hero", Math.Max(barrier, Math.Floor(hero.MaxHp!.Value * 0.15)), "Warden's Bell"), (raised.Fighter, raised.Barrier, raised.Cause.Name));
            Assert.Equal(raised.Barrier, hero.Barrier);
        }
    }

    [Fact]
    public void WhatHealsByDamageAndByFalls()
    {
        // The Chalice: of a shot, and of a falling star, which is a spell.
        var chalice = Artifact("bloodmoon-chalice");
        var (hero, foe) = (Hero(new() { PrimaryHand = Kugelblitz, Artifact1 = chalice, Artifact2 = Artifact("battle-hymn-chime") }, strength: 200), Foe());
        var battle = New(Hits(2), hero, foe, Foe(id: "other"));
        Hurt(hero, 1);
        hero.Sheet = hero.Sheet with { Mana = 0 };
        var happened = battle.Attack(foe);
        Assert.Equal(Math.Floor(Losses(happened, "foe").Single().Amount * 0.1), happened.OfType<HpRestored>().Single().Amount);
        // The Chime: a share of HP and of Mana for each enemy that falls.
        Hurt(foe, 1);
        happened = battle.Attack(foe);
        Assert.Contains(happened, one => one is HpRestored { Cause.Name: "Battle Hymn Chime" } healed && healed.Amount == Math.Floor(hero.MaxHp!.Value * 0.05));
        Assert.Equal(Math.Floor(hero.MaxMana!.Value * 0.05), hero.Sheet.Mana);

        (hero, foe) = (Hero(new() { Artifact1 = Artifact("starfall-orb"), Artifact2 = chalice }), Foe());
        battle = New([0, 0, 0], hero, foe);
        Hurt(hero, 1);
        List<BattleEvent> NextStar()
        {
            var turn = battle.EndTurn();
            while (battle.Current != hero)
                turn = battle.EndTurn();
            return [.. turn];
        }

        // A mark against weapons is nothing to it.
        var star = Losses(NextStar(), "foe").Single().Amount;
        foe.Effects = [For(9, new BattleEffect.WeaponDamageTakenPercent(100))];
        Hurt(hero, 1);
        happened = NextStar();
        Assert.Equal(star, Losses(happened, "foe").Single().Amount);
        Assert.Equal(Math.Floor(Losses(happened, "foe").Single().Amount * 0.1), happened.OfType<HpRestored>().Single().Amount);
    }

    /// <summary>All of it (GM5-18): the shot and its splash, a second strike and the arrows that fall, an echo no barrier stops; not thorns.</summary>
    [Fact]
    public void AChaliceDrinksWhateverItsBearerDoes()
    {
        foreach (var (weapon, what) in new[]
        {
            ("weapon-masterwork-jackhammer-40-elmyt-abrei-hmbir-s1", "foe, other"),
            (Keening, "foe, other"),
            ("weapon-masterwork-noble-hero-40-rtmyt-abrei-bbsth-s1", "foe, other of the rain, foe, other of the rain"),
        })
        {
            var (hero, foe) = (Hero(new() { PrimaryHand = weapon, Artifact1 = Artifact("bloodmoon-chalice"), Artifact2 = Artifact("arrowtip-rain") }, strength: 200), Foe());
            var battle = New(Hits(), hero, foe, Foe(id: "other"));
            Hurt(hero, 1);
            var happened = battle.Attack(foe);
            var lost = happened.OfType<HpLost>().ToList();
            Assert.Equal(what, string.Join(", ", lost.Select(one => one.Fighter + (one.Cause.Name == "Arrowtip Rain" ? " of the rain" : ""))));
            Assert.Equal(lost.Select(one => Math.Floor(one.Amount * 0.1)).Where(drunk => drunk > 0), happened.OfType<HpRestored>().Select(one => one.Amount));
            Assert.All(happened.OfType<HpRestored>(), one => Assert.Equal(("hero", "Bloodmoon Chalice"), (one.Fighter, one.Cause.Name)));
        }

        var (spiked, striker) = (Hero(new() { Armor = "armor-masterwork-avalanche-40-rtmyt-abslk-abbor-s1", Artifact1 = Artifact("bloodmoon-chalice"), Artifact2 = Artifact("thornknot-brooch") }), Foe(new() { PrimaryHand = Sword }, strength: 4000));
        var thorns = New(Hits(), spiked, striker);
        thorns.EndTurn();
        Hurt(spiked, 2000);
        var pricked = thorns.Attack(spiked);
        Assert.Contains(pricked, one => one is HpLost { Fighter: "foe", Amount: >= 10 });
        Assert.Empty(pricked.OfType<HpRestored>());
    }

    [Fact]
    public void AnAvalancheBeginsAnewAfterItsLastCounter()
    {
        var (hero, foe) = (Hero(new() { Armor = "armor-masterwork-avalanche-40-rtmyt-abslk-abbor-s1" }), Foe());
        var battle = New(Hits(10), hero, foe);
        var counters = new List<int>();
        var slowed = 0;
        for (var turn = 0; turn < 2; turn++)
        {
            while (battle.Current != foe)
                battle.EndTurn();
            for (var blow = 0; blow < 5; blow++)
            {
                var happened = battle.Attack(hero);
                counters.AddRange(happened.OfType<Charged>().Select(charged => charged.Charges));
                slowed += happened.OfType<EffectBegan>().Count(began => began.Effect.Effect == new BattleEffect.AttributePercent(AttributeKeys.Speed, -30));
            }
            battle.EndTurn();
        }
        Assert.Equal([1, 2, 3, 4, 5, 6, 0, 1, 2, 3], counters);
        Assert.Equal(1, slowed);
    }

    [Fact]
    public void EnoughCritDefenseRulesOutACriticalHit()
    {
        // Bloody Mary adds 30 points against an Undead, but only where a critical hit is possible at all.
        const string Vital = "armor-forged-splint-mail-60-rtiro-rtlin-rtiro-s1vit", VitalShield = "armor-forged-tower-shield-60-rtiro-rtiro-rtoak-s1vit";
        double Chance(int luck, ActorEquipment? worn, string race)
        {
            var hero = Hero(new() { PrimaryHand = "weapon-masterwork-bloody-mary-1-bbmyt-abrei-rtrei-s0" });
            hero.Sheet = hero.Sheet with { Attributes = AttributeSet.From(key => key == AttributeKeys.Luck ? luck : key == AttributeKeys.Speed ? 60 : 0) };
            var foe = Foe(worn, race);
            var battle = New(Hits(), hero, foe);
            var rating = battle.NumbersOf(hero, battle.LoadoutOf(hero).Primary).CritRating;
            Assert.True(luck > 100 || rating is > 0 and <= 16, $"a rating of {rating}");
            battle.Attack(foe);
            // A blow that couldn't be critical makes the next one no likelier.
            Assert.Equal(battle.OutlookOf(hero, foe)[0].CriticalPercent > 0 ? 1 : 0, hero.Tally.HitsWithoutCrit);
            hero.Tally = FighterTally.None;
            return battle.OutlookOf(hero, foe)[0].CriticalPercent;
        }

        var worn = new ActorEquipment { Armor = Vital, OffHand = VitalShield };
        Assert.True(Chance(0, null, "undead") > Chance(0, null, "human") + 10);
        Assert.Equal((0, 0), (Chance(0, worn, "undead"), Chance(0, worn, "human")));
        Assert.True(Chance(200, worn, "human") is > 0 and var less && less < Chance(200, null, "human"));
    }

    [Fact]
    public void AFirstStrikesBonusIsTheWholeActionsAndASeventhCycleTriples()
    {
        var (hero, foe) = (Hero(new() { PrimaryHand = Dagger, OffHand = Dagger, Artifact1 = Artifact("first-light-pin") }, strength: 400), Foe());
        var battle = New(Hits(4), hero, foe);
        double[] Said() => [.. battle.OutlookOf(hero, foe).Select(strike => strike.Damage)];
        var first = Said();
        Assert.Equal(first, Losses(battle.Attack(foe), "foe").Select(lost => lost.Amount));
        var second = Said();
        Assert.True(first[0] > second[0] && first[1] > second[1], $"{first[0]}, {first[1]}; then {second[0]}, {second[1]}");
        Assert.Equal(second, Losses(battle.Attack(foe), "foe").Select(lost => lost.Amount));

        // A spell can be the first as well, and the bonus ends with it.
        (hero, foe) = (Hero(new() { PrimaryHand = Dagger, OffHand = Dagger, Artifact1 = Artifact("first-light-pin") }, strength: 400), Foe());
        battle = New(Hits(4), hero, foe);
        Assert.Equal(first, Said());
        battle.Happened(() => battle.StrikeWith(ElementScenes.HitOf(hero, "none", 50), [foe], new()));
        Assert.Equal(second, Said());

        // A tenth more for each wound since its last blow; at seven, thrice the damage.
        (hero, foe) = (Hero(new() { PrimaryHand = Sword, Armor = "armor-masterwork-seventh-cycle-40-hmmyt-hmslk-hmbor-s1" }, strength: 200), Foe(speed: 70));
        battle = New(Hits(9), hero, foe);
        foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100))];
        var plain = Said()[0];
        for (var wounds = 1; wounds <= 8; wounds++)
        {
            while (battle.Current != foe || battle.ActionPoints < 1)
                battle.EndTurn();
            battle.Attack(hero);
            var more = wounds >= 7 ? 3 : 1 + wounds / 10.0;
            Assert.InRange(Said()[0], plain * more - 2, plain * more + 2);
        }
        while (battle.Current != hero)
            battle.EndTurn();
        Assert.Equal(200, battle.Attack(foe).OfType<PowerReleased>().Single().Percent);
        Assert.InRange(Said()[0], plain - 1, plain + 1);
    }

    [Fact]
    public void AShatterStoneCracksThreeTimes()
    {
        var (hero, foe) = (Hero(new() { Artifact1 = Artifact("shatter-stone") }), Foe());
        var battle = New(Hits(5), hero, foe);
        var cracks = new List<double>();
        for (var blow = 0; blow < 5; blow++)
        {
            battle.Attack(foe);
            cracks.Add(((BattleEffect.DefensePercent)foe.Effects.Single().Effect).Amount);
        }
        Assert.Equal([1.0, 2, 3, 3, 3], cracks.Select(crack => crack / cracks[0]));
    }

    [Fact]
    public void WhatCantTakeHoldIsNotDrawnFor()
    {
        var satyr = Foe(race: "satyr");
        var happened = New(Hits(), Hero(new() { PrimaryHand = Sword, Artifact1 = Artifact("burning-brand"), Artifact2 = Artifact("frostbite-charm") }), satyr).Attack(satyr);
        Assert.Empty(happened.OfType<EffectBegan>());
    }

    [Fact]
    public void AnImpshieldHoldsOffItsRaces()
    {
        double By(string race, ActorEquipment? worn)
        {
            var (hero, foe) = (Hero(new() { PrimaryHand = Sword }, race, strength: 300), Foe(worn));
            var battle = New([], hero, foe);
            foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100))];
            return battle.OutlookOf(hero, foe)[0].Damage;
        }

        var shield = new ActorEquipment { OffHand = "armor-masterwork-impshield-40-abmyt-hmdws-hmsca-s1" };
        Assert.Equal(By("human", null), By("human", shield));
        Assert.InRange(By("impid", shield), By("impid", null) * 0.85 - 1, By("impid", null) * 0.85);
    }

    [Fact]
    public void AMoneyshotsFifthAttackPaysOut()
    {
        var (hero, foe) = (Hero(new() { PrimaryHand = "weapon-masterwork-moneyshot-40-olmyt-abrei-hmsth-s1" }, strength: 200), Foe());
        var battle = New([], hero, foe);
        foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100))];
        var plain = battle.OutlookOf(hero, foe)[0];
        hero.Tally = hero.Tally with { CountedAttacks = 4 };
        var fifth = battle.OutlookOf(hero, foe)[0];
        Assert.InRange(fifth.Damage, plain.Damage * 1.5 - 1, plain.Damage * 1.5 + 1);
        Assert.InRange(fifth.CriticalDamage, plain.CriticalDamage * 3 - 3, plain.CriticalDamage * 3 + 3);
    }

    [Fact]
    public void AGiantslayerGrowsWithItsPreyUpToAMost()
    {
        double Against(double times, bool armored = false)
        {
            var (hero, foe) = (Hero(new() { PrimaryHand = "weapon-masterwork-giantslayer-40-rtmyt-abrei-rtrei-s1" }, strength: 200), Foe(traits: new() { BaseArmor = 100 }));
            var battle = New([], hero, foe);
            foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, armored ? 200 : -100))];
            foe.MaxHp = hero.MaxHp * times;
            return battle.OutlookOf(hero, foe)[0].Damage;
        }

        // A tenth for each 20 % its prey is larger, six at the most.
        var same = Against(1);
        foreach (var (times, percent) in new[] { (1.1, 0), (1.2, 10), (1.5, 20), (2.2, 60), (20, 60) })
            Assert.InRange(Against(times), same * (1 + percent / 100.0) - 2, same * (1 + percent / 100.0) + 2);
        // And a fifth of its Armor doesn't count.
        Assert.True(Against(2.2, armored: true) > Against(1, armored: true) * 1.65);
    }

    [Fact]
    public void WhatIsForMeleeIsNotForAShot()
    {
        // Wraithguard guards its wearer for a melee hit, the more the rarer the weapon; Rootbark's autumn strikes back at one.
        foreach (var (weapon, melee) in new[] { (Sword, true), (Kugelblitz, false) })
        {
            var (hero, foe) = (Hero(new() { PrimaryHand = weapon, Artifact1 = Artifact("wraithguard") }), Foe());
            var battle = New(Hits(), hero, foe);
            foe.Effects = [For(9, new BattleEffect.MeleeRetaliation(50, "nature"))];
            battle.Attack(foe);
            var rank = ItemNames.Rarities.ToList().IndexOf(OldScenes.Rules.Items.Get(weapon)!.Rarity) + 1;
            Assert.Equal(melee ? [-10.0 * rank] : [], hero.Effects.Select(timed => ((BattleEffect.DamageTakenPercent)timed.Effect).Amount));
            Assert.Equal(melee, hero.DamageHistory.Any(damage => damage.Element == "nature"));
        }
    }

    [Fact]
    public void AWardingCordWaitsForAnEnemy()
    {
        var hero = Hero(new() { Artifact1 = Artifact("warding-cord") });
        var foe = Foe(new() { PrimaryHand = Sword }, strength: 300);
        var battle = New(Hits(2), hero, foe);
        hero.Effects = [For(2, new BattleEffect.Poison(100)) with { By = "hero" }];
        battle.EndTurn();
        while (battle.Current != hero)
            battle.EndTurn();
        Assert.Equal(100, hero.DamageSum);
        while (battle.Current != foe)
            battle.EndTurn();
        // A quarter less, once.
        var said = battle.OutlookOf(foe, hero)[0].Damage;
        var softened = battle.Attack(hero);
        Assert.Equal(Math.Floor(said * 0.75), Losses(softened, "hero").Single().Amount);
        Assert.Equal(said - Math.Floor(said * 0.75), softened.OfType<DamageSoftened>().Single().Amount);
        Assert.Equal(said, Losses(battle.Attack(hero), "hero").Single().Amount);
    }

    [Fact]
    public void ANobleHeroStrikesTheStandingAgain()
    {
        var bow = new ActorEquipment { PrimaryHand = "weapon-masterwork-noble-hero-40-rtmyt-abrei-bbsth-s1" };
        var (hero, foe) = (Hero(bow, strength: 200), Foe());
        var battle = New(Hits(2), hero, foe, Foe(id: "other"));
        var twice = battle.Attack(foe);
        Assert.Equal(2, Losses(twice, "foe").Count);
        Assert.Equal(Losses(twice, "foe")[0].Amount, Losses(twice, "foe")[1].Amount);
        Hurt(foe, 1);
        var once = battle.Attack(foe);
        Assert.Empty(once.OfType<StruckAgain>());
        Assert.Single(once.OfType<Fell>());
    }

    [Fact]
    public void AnAnvilHammersArmorStrikesByTheAttacksFactor()
    {
        double Extra(double evaded)
        {
            var (hero, foe) = (Hero(new() { PrimaryHand = "weapon-masterwork-anvil-hammer-40-hfmyt-abrei-rtrei-s1", Armor = "armor-masterwork-godforged-plate-40-hfmyt-hmslk-hmbor-s1" }), Foe());
            var battle = New(Hits(), hero, foe);
            foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100))];
            foe.MaxHp = 1e6;
            Hurt(foe, 1e6);
            hero.Tally = hero.Tally with { EvadedPercent = evaded };
            var losses = Losses(battle.Attack(foe), "foe");
            Assert.Equal((2, 0), (losses.Count, hero.Tally.EvadedPercent));
            return losses[1].Amount;
        }

        Assert.InRange(Extra(100), Extra(0) * 2, Extra(0) * 2 + 1);
    }

    [Fact]
    public void ASoulboundBarrierIsStrongestAtFullHp()
    {
        double Star(double hpPercent)
        {
            var (hero, foe) = (Hero(), Foe(new() { Armor = "armor-masterwork-soulbound-barrier-40-immyt-hmslk-hmsth-s1" }));
            hero.Sheet = hero.Sheet with { Gear = Hero(new() { Artifact1 = Artifact("starfall-orb") }).Sheet.Gear };
            var battle = New([0, 0], hero, foe);
            var before = foe.DamageSum;
            Hurt(foe, Math.Floor(foe.MaxHp!.Value * hpPercent / 100));
            battle.EndTurn();
            while (battle.Current != hero)
                battle.EndTurn();
            return foe.DamageSum - before;
        }

        // Half at full HP, a point less for every 2 % missing.
        Assert.InRange(Star(50), Star(100) * 1.5 - 1.5, Star(100) * 1.5 + 1.5);
    }

    [Fact]
    public void AStuntedSwordHatesGoblins()
    {
        double Against(string race, double hpPercent)
        {
            var (hero, foe) = (Hero(new() { PrimaryHand = "weapon-masterwork-stunted-sword-40-olmyt-abrei-rtrei-s1" }, strength: 300), Foe(race: race));
            var battle = New([], hero, foe);
            foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100))];
            Hurt(foe, Math.Floor(foe.MaxHp!.Value * hpPercent / 100));
            return battle.OutlookOf(hero, foe)[0].Damage;
        }

        // A quarter more against anyone below 30 %, half as much again against a goblin.
        var (goblin, human) = (Against("goblin", 100), Against("human", 100));
        Assert.InRange(Against("human", 30), human * 1.25 - 1, human * 1.25 + 1);
        Assert.InRange(Against("goblin", 30), goblin * 1.5 - 1, goblin * 1.5 + 1);
        Assert.Equal(goblin, Against("goblin", 31));
    }

    // The game's rules with another effect on one of its masterworks, as a mod may have it.
    static void Modded(string masterwork, string effect, string now, string more, Action<BattleRules> check)
    {
        var folder = Directory.CreateTempSubdirectory("statventure-battle-");
        try
        {
            var game = Path.Combine(RaceOracle.Engine, "Assets", "Data");
            var path = Path.Combine("data", "forge", "masterworks", masterwork + ".json");
            var record = File.ReadAllText(Path.Combine(game, path));
            var changed = record.Replace($"\"$type\": \"effect.{effect}\",", $"\"$type\": \"effect.{now}\", {more}").Replace($"\"effect.{effect}\": 1", $"\"effect.{now}\": 1");
            Assert.NotEqual(record, changed);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder.FullName, path))!);
            File.WriteAllText(Path.Combine(folder.FullName, path), changed);
            using var data = new VirtualFileSystem([Mount.Folder(game), Mount.Folder(folder.FullName)]);
            check(new(ItemRules.Load(data), OldScenes.Rules.Sheets));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    [Fact]
    public void WhatOnlyAModsGearHas()
    {
        // Mana for an element's damage: a share of the maximum, for that element alone.
        Modded("doctors-orders", "healing-given-percent", "restore-mana-on-elemental-hit-percent", "\"element\": \"fire\",", rules =>
        {
            foreach (var (element, share) in new[] { ("fire", 0.5), ("ice", 0) })
            {
                var hero = Hero(new() { Armor = "armor-masterwork-doctors-orders-40-immyt-hmslk-hmsth-s1" });
                var battle = New(rules, [], hero, Foe());
                hero.Sheet = hero.Sheet with { Mana = 0 };
                hero.Effects = [For(3, new BattleEffect.Burn(1, element))];
                battle.EndTurn();
                while (battle.Current != hero)
                    battle.EndTurn();
                Assert.Equal(Math.Floor(hero.MaxMana!.Value * share), hero.Sheet.Mana);
            }
        });

        // More against the slower: 40 %, as Keening has it for its echo.
        Modded("keening", "unreducible-cleave-percent", "damage-percent-vs-slower", "", rules =>
        {
            double Against(int speed)
            {
                var (hero, foe) = (Hero(new() { PrimaryHand = Keening }, strength: 200, speed: 60), Foe(speed: speed));
                var battle = New(rules, [], hero, foe);
                foe.Effects = [For(9, new BattleEffect.DefensePercent(DefenseKeys.Armor, -100))];
                return battle.OutlookOf(hero, foe)[0].Damage;
            }

            Assert.Equal(Against(60), Against(90));
            Assert.InRange(Against(59), Against(60) * 1.4 - 1, Against(60) * 1.4 + 1);
        });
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
