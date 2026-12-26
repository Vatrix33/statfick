using Statventure.Game.Data;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// How fighters nobody leads choose (GM5 step A10; Docs/Game/Combat.md, "How it works", step A10), rule by rule: what each thing is worth
/// is counted here once more from what really happens as it is done. Beside the old game: <see cref="RankingTests"/> and <see cref="OldMindTests"/>.
/// </summary>
public class MindTests
{
    static string Id(string name) => $"consumable-{name.ToLowerInvariant().Replace("'", "").Replace(' ', '-')}";

    // A foe with a sword and these in its pack.
    static Fighter Armed(string id = "foe", ClassKit? kit = null, int speed = 40, params string[] pack) => Carrying(Foe(kit, id, worn: new() { PrimaryHand = Sword }, speed: speed), [.. pack.Select(Id)]);

    // The battle at a moment of a fighter's own turn, with so many points: a copy that has no draws to give.
    static Battle Turn(Battle battle, string id = "foe", double points = 5) => battle.InTurnOf(battle.Find(id)!, points);
    static Battle Turn(Fighter hero, Fighter foe, double points = 5) => Turn(Begun(hero, foe).Battle, foe.Id, points);

    static Judgement Of(Battle battle) => new(battle, battle.Current!);
    static List<Choice> Items(Battle battle) => [.. Mind.Items(Of(battle))];
    static Choice? Item(Battle battle, string name, string? target = null) => Items(battle).SingleOrDefault(choice => choice.Name == Id(name) && (target is null || choice.Target == target));
    static Choice Attack(Battle battle, string target = "hero") => Mind.Attacks(Of(battle)).Single(choice => choice.Target == target);
    static Choice? Stand(Battle battle) => Mind.Stances(Of(battle), [.. Mind.Attacks(Of(battle))]).SingleOrDefault();
    static void Bear(Fighter fighter, params BattleEffect[] effects) => fighter.Effects = [.. fighter.Effects, .. effects.Select((effect, i) => For(fighter.Turns + 4, effect, $"test-{i}"))];

    static double Mean(StrikeOutlook strike) => strike.HitPercent / 100 * (strike.Damage + strike.CriticalPercent / 100 * (strike.CriticalDamage - strike.Damage));
    static double Blow(Battle battle, string from, string to) => battle.OutlookOf(battle.Find(from)!, battle.Find(to)!).Sum(Mean);

    // What really comes of an item on one who is left in peace afterwards: the HP it loses, or gets back, at the starts of its turns.
    static double Comes(string item, string on, double share = 1)
    {
        var table = Begun(Hero(), Armed(pack: item));
        table.UntilTurnOf(table.Battle.Find("foe")!);
        var bearer = table.Battle.Find(on)!;
        Hurt(bearer, bearer.MaxHp!.Value * share);
        table.Do(battle => battle.Use(Id(item), bearer), 0.999);
        var happened = Enumerable.Range(0, 20).SelectMany(_ => table.Do(battle => battle.EndTurn())).ToList();
        return Losses(happened, on).Sum(lost => lost.Amount) + happened.OfType<HpRestored>().Where(one => one.Fighter == on).Sum(one => one.Amount);
    }

    // Twice each HP, and an item's share.
    const double PerHp = 2 * 0.85;

    [Fact]
    public void WhoeverNoPlayerLeadsChooses()
    {
        var battle = Begun(Hero(), Friend(), Friend(id: "wolf", summonedBy: "hero"), Foe(), Foe(id: "rat", summonedBy: "foe")).Battle;
        Assert.Equal(["wolf", "foe", "rat"], battle.Fighters.Where(Mind.Leads).Select(fighter => fighter.Id));
    }

    [Fact]
    public void EveryWayAnActionCanGoIsTried()
    {
        var battle = Turn(Hero(), Armed());
        var (look, hp) = (battle.OutlookOf(battle.Current!, battle.Find("hero")!)[0], battle.Find("hero")!.Sheet.Hp);
        var ways = battle.WaysOf(trying => trying.Attack(trying.Find("hero")!)).ToList();
        var (hit, critical) = (look.HitPercent / 100, look.CriticalPercent / 100);
        Assert.Equal(new[] { (hit * (1 - critical), look.Damage), (hit * critical, look.CriticalDamage), (1 - hit, 0) }.Select(way => (Math.Round(way.Item1, 9), way.Item2)).Order(),
            ways.Select(way => (Math.Round(way.Chance, 9), (double)hp - way.After.Find("hero")!.Sheet.Hp)).Order());
        // The copies are as if it had been done; the battle is as it was.
        Assert.All(ways, way => Assert.Equal((3, "foe"), (way.After.ActionPoints, way.After.Current?.Id)));
        Assert.Equal((5, hp), (battle.ActionPoints, battle.Find("hero")!.Sheet.Hp));
        // What takes no draw goes one way.
        Assert.Equal(1, Assert.Single(battle.WaysOf(trying => trying.Guard())).Chance);
    }

    /// <summary>What takes every harm away does it in one way, however many there are: eight could go in 336 orders, and judging each of them took half a second.</summary>
    [Fact]
    public void WhatTakesEverythingAwayGoesOneWay()
    {
        List<(double Chance, int Left)> Ways(string item, int harms)
        {
            var foe = Armed(pack: item);
            Bear(foe, [.. Enumerable.Range(0, harms).Select<int, BattleEffect>(i => i % 2 == 1 ? new BattleEffect.Poison(i) : new BattleEffect.AttributePercent(AttributeKeys.All[i % 7], -5))]);
            // Which are left, as a number: 1 for the first, 2 for the second, 4 for the third.
            return [.. Turn(Hero(), foe).WaysOf(trying => trying.Use(Id(item), trying.Current!)).Select(way => (Math.Round(way.Chance, 9), way.After.Current!.Effects.Where(timed => timed.Curable).Sum(timed => 1 << int.Parse(timed.Key[5..]))))];
        }
        Assert.Equal((1, 0), Assert.Single(Ways("Purging Elixir", 8)));
        // One that takes two away.
        Assert.Equal((1, 0), Assert.Single(Ways("Clarity Draught", 1)));
        Assert.Equal((1, 0), Assert.Single(Ways("Clarity Draught", 2)));
        Assert.Equal(new[] { 1, 1, 2, 2, 4, 4 }.Select(left => (Math.Round(1 / 6.0, 9), left)), Ways("Clarity Draught", 3).OrderBy(way => way.Left));
        // Where a poison goes first, it is the only one that may.
        Assert.Equal((1, 1), Assert.Single(Ways("Antidote", 2)));
    }

    [Fact]
    public void WhatIsUnlikelyPartsNoFurther()
    {
        // A die of a hundred sides, which must show its highest, before a blow: each side is a way, and none of them parts again.
        var skill = Does(Target(new WeaponStrike())) with { DieSides = 100 };
        var battle = Turn(Hero(), Armed(kit: Skills(skill)));
        var ways = battle.WaysOf(trying => trying.UseSkill("test:skill", trying.Find("hero"))).ToList();
        Assert.Equal(100, ways.Count);
        Assert.Equal(1, ways.Sum(way => way.Chance), 9);
        // With one of ten every way of the blow after it is tried.
        ways = Turn(Hero(), Armed(kit: Skills(skill with { DieSides = 10 }))).WaysOf(trying => trying.UseSkill("test:skill", trying.Find("hero"))).ToList();
        Assert.Equal((12, 1), (ways.Count, Math.Round(ways.Sum(way => way.Chance), 9)));
        // Past that the likelier comes: here that no chance of 30 % does.
        var came = false;
        ways = battle.WaysOf(trying =>
        {
            var last = Enumerable.Range(0, 7).Aggregate(true, (all, _) => all & trying.Roll(50));
            came |= last && trying.Roll(30);
        }).ToList();
        Assert.Equal((128, false), (ways.Count, came));
        // One of several is each as likely, and an amount by chance its middle.
        var foe = Armed(pack: "Clarity Draught");
        battle = Turn(Hero(), foe);
        Bear(battle.Current!, new BattleEffect.Poison(5), new BattleEffect.DefensePercent("armor", -5), new BattleEffect.HealingPercent(-5));
        Assert.Equal([1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0, 1 / 6.0], battle.WaysOf(trying => trying.Use(Id("Clarity Draught"), trying.Current)).Select(way => way.Chance), (one, other) => Math.Abs(one - other) < 1e-9);
        battle = Turn(Hero(), Armed(kit: Kit(new MeleeRandomBonusDamage { Chance = 100, Minimum = 5, Maximum = 25 })));
        var plain = Turn(Hero(), Armed());
        double Most(Battle of) => of.WaysOf(trying => trying.Attack(trying.Find("hero")!)).MaxBy(way => way.Chance).After.Find("hero")!.DamageSum;
        Assert.Equal(Most(plain) + 15, Most(battle));
    }

    [Fact]
    public void AnAttackIsWorthItsDamageAndWhomItStrikes()
    {
        var battle = Turn(Hero(), Armed());
        var (hero, foe) = (battle.Find("hero")!, battle.Current!);
        var attack = Attack(battle);
        var harm = Blow(battle, "foe", "hero");
        Assert.Equal((ChoiceKind.Attack, 2, true, 0), (attack.Kind, attack.Tactics.ActionPoints, attack.Tactics.AtEnemy, attack.Tactics.KillChance));
        Assert.Equal(harm, attack.Tactics.Damage, 9);
        // 4 for each HP by the points it costs; then how dangerous the target is, a turn's blows of its.
        var threat = Blow(battle, "hero", "foe") * 2 * 1.5 + 40 * 0.15;
        var plain = harm * 4 / 2 + threat / foe.MaxHp!.Value * 12;
        Assert.Equal(plain, attack.Score, 6);
        void Adds(double more, Action<Fighter, Fighter> change)
        {
            var changed = battle.InTurnOf(foe, 5);
            change(changed.Find("hero")!, changed.Current!);
            Assert.Equal(more, Attack(changed).Score - plain, 6);
        }
        Adds(3, (_, own) => own.Memory = new() { Focus = "hero" });
        Adds(2, (target, _) => target.Meter = 600);
        Adds(3, (target, _) => target.Meter = 990);
        Adds(9 * 0.4, (target, _) => (target.MaxHp, target.Sheet) = (1000, target.Sheet with { Hp = 600 }));
        // One who loses its turn anyway.
        Adds(-3, (target, _) => target.Effects = [For(target.Turns + 2, new BattleEffect.Stun())]);
        // One it can bring down: no more than what is left counts as damage, but the fall does.
        battle.Find("hero")!.Sheet = hero.Sheet with { Hp = 10 };
        attack = Attack(battle);
        var hits = battle.OutlookOf(foe, hero)[0].HitPercent / 100;
        Assert.Equal((Math.Round(hits, 9), Math.Round(hits * 10, 9)), (attack.Tactics.KillChance, Math.Round(attack.Tactics.Damage, 9)));
        Assert.Equal(hits * 10 * 4 / 2 + threat / foe.MaxHp!.Value * 12 + 9 * (1 - 10 / hero.MaxHp!.Value) + hits * 36, attack.Score, 6);
    }

    [Fact]
    public void AnAttackCountsByThePointsItCosts()
    {
        // Fists take 1 of them, not 2.
        var battle = Turn(Hero(), Foe(worn: new()));
        var attack = Attack(battle);
        Assert.Equal(1, attack.Tactics.ActionPoints);
        Assert.Equal(Blow(battle, "foe", "hero") * 4 + Of(battle).Priority(battle.Find("hero")!, 0), attack.Score, 6);
    }

    [Fact]
    public void WhoActsSoonIsSaidToTheRanking()
    {
        var battle = Turn(Hero(), Armed());
        bool Soon(double meter)
        {
            battle.Find("hero")!.Meter = meter;
            return Attack(battle).Tactics.TargetActsSoon;
        }
        Assert.Equal((false, true), (Soon(750), Soon(751)));
    }

    [Fact]
    public void OthersOfItsSideDrawItToTheSameEnemy()
    {
        var battle = Turn(Begun(Hero(), Friend(), Armed(), Foe(id: "other")).Battle);
        var before = (Attack(battle).Score, Attack(battle, "friend").Score);
        battle.Find("other")!.Memory = new() { Focus = "friend" };
        Assert.Equal((before.Item1, Math.Round(before.Item2 + 2, 9)), (Attack(battle).Score, Math.Round(Attack(battle, "friend").Score, 9)));
        Assert.Equal("friend", Mind.SituationOf(Of(battle)).TeamFocus);
        // The fallen draw nobody, nor does an enemy who fell.
        battle.Find("friend")!.Sheet = battle.Find("friend")!.Sheet with { Hp = 0 };
        Assert.Null(Mind.SituationOf(Of(battle)).TeamFocus);
    }

    [Fact]
    public void WhatABlowCostsItselfNeverStopsIt()
    {
        var battle = Turn(Hero(), Armed());
        var plain = Attack(battle).Score;
        // Spikes that do a share of the blow back.
        battle.Find("hero")!.Effects = [For(9, new BattleEffect.MeleeRetaliation(20, "physical"))];
        var spiked = Attack(battle).Score;
        Assert.InRange(spiked, plain * 0.5, plain - 1);
        // Each HP lost by it as if somebody healed it, by the points of the attack.
        var foe = battle.Current!;
        var lost = battle.WaysOf(trying => trying.Attack(trying.Find("hero")!)).Sum(way => way.Chance * (foe.Sheet.Hp - way.After.Find("foe")!.Sheet.Hp));
        Assert.Equal(plain - lost * 1.6 / 2, spiked, 6);
        // It would die of these; with nothing better it strikes all the same, a quarter as gladly.
        battle.Find("hero")!.Effects = [For(9, new BattleEffect.MeleeRetaliation(5000, "physical"))];
        Assert.Equal(plain / 4, Attack(battle).Score, 6);
        Assert.Equal(ChoiceKind.Attack, Mind.Choices(battle).First(choice => choice.Kind == ChoiceKind.Attack).Kind);
    }

    [Fact]
    public void AnEnemysBarrierCountsOnce()
    {
        var battle = Turn(Hero(), Armed());
        var (harm, plain) = (Blow(battle, "foe", "hero"), Attack(battle).Score);
        foreach (var worn in new Action<Fighter>[] { hero => hero.Barrier = 500, hero => hero.Effects = [For(9, new BattleEffect.TimedBarrier(500))] })
        {
            var behind = battle.InTurnOf(battle.Current!, 5);
            worn(behind.Find("hero")!);
            var attack = Attack(behind);
            Assert.Equal(harm * 0.35, attack.Tactics.Damage, 9);
            Assert.Equal(plain - harm * 0.65 * 4 / 2, attack.Score, 6);
        }
    }

    [Fact]
    public void APoisonIsWorthWhatItWillTake()
    {
        var battle = Turn(Hero(), Armed(pack: ["Toxic Vial", "Viper Flask"]));
        var hero = battle.Find("hero")!;
        var vial = Item(battle, "Toxic Vial", "hero")!;
        // Turn by turn, as it will really go (everybody here is a boss, so half of it), not a fixed weight for its amount.
        Assert.True(Comes("Toxic Vial", "hero") > 20);
        Assert.Equal(Comes("Toxic Vial", "hero") * PerHp, vial.Score, 6);
        Assert.Equal((true, true, true, false, 0), (vial.Tactics.AtEnemy, vial.Tactics.Control, vial.Tactics.FreshControl, vial.Tactics.Support, vial.Tactics.Damage));
        // The flask spoils healing too: a tenth for each percent and turn, half a point on a wounded one.
        var flask = battle.WaysOf(trying => trying.Use(Id("Viper Flask"), trying.Find("hero"))).First().After.Find("hero")!.Effects.Single(timed => timed.Effect is BattleEffect.HealingPercent);
        var spoiled = -((BattleEffect.HealingPercent)flask.Effect).Amount * (flask.Ends!.Value - hero.Turns);
        Assert.True(spoiled > 20);
        Assert.Equal(Comes("Viper Flask", "hero") * PerHp + spoiled * 0.1 * 0.85, Item(battle, "Viper Flask", "hero")!.Score, 6);
        Hurt(hero, hero.MaxHp!.Value * 0.59);
        Assert.Equal(Comes("Viper Flask", "hero") * PerHp + spoiled * 0.5 * 0.85, Item(battle, "Viper Flask", "hero")!.Score, 6);
    }

    [Fact]
    public void WhatIsThereAlreadyOrCantTakeHoldIsWorthNothing()
    {
        var battle = Turn(Hero(), Armed(pack: ["Toxic Vial", "Toxic Vial", "Titan's Draught", "Titan's Draught", "Paralytic Toxin", "Blinding Powder"]));
        var again = battle.WaysOf(trying => trying.Use(Id("Toxic Vial"), trying.Find("hero"))).First().After;
        Assert.NotNull(Item(battle, "Toxic Vial"));
        Assert.Null(Item(Turn(again), "Toxic Vial"));
        again = battle.WaysOf(trying => trying.Use(Id("Titan's Draught"), trying.Current)).First().After;
        Assert.NotNull(Item(battle, "Titan's Draught", "foe"));
        Assert.Null(Item(Turn(again), "Titan's Draught", "foe"));
        // Nobody can put harm on one who is immune, nor stun one who can't be.
        var warded = Turn(battle);
        warded.Find("hero")!.Effects = [For(9, new BattleEffect.DebuffImmune())];
        Assert.Equal([Id("Titan's Draught")], Items(warded).Select(choice => choice.Name));
        var stun = Item(battle, "Paralytic Toxin")!.Score;
        var steadfast = Turn(battle);
        steadfast.Find("hero")!.Effects = [For(9, new BattleEffect.Steadfast())];
        Assert.True((Item(steadfast, "Paralytic Toxin")?.Score ?? 0) < stun / 4);
    }

    [Fact]
    public void AStunIsWorthTheTurnItTakes()
    {
        var battle = Turn(Hero(), Armed(pack: "Paralytic Toxin"));
        // 18 % (a boss's half of 35) that both blows of its next turn don't come, and the two points it takes off cost the next one that does a blow (GM5-193).
        Assert.Equal((0.18 * 2 + 1) * Blow(battle, "hero", "foe") * PerHp, Item(battle, "Paralytic Toxin")!.Score, 6);
    }

    [Fact]
    public void NobodyDrinksWhatHelpsNothing()
    {
        // Nobody knows a spell yet: more spell power, cheaper spells, wards against elements nobody has.
        var battle = Turn(Hero(), Armed(pack: ["Arcane Draught", "Archmage's Elixir", "Spellward Potion", "Tidal Ward", "Mindrot Toxin", "Antidote", "Potion of Health", "Potion of Mana"]));
        Assert.Empty(Items(battle));
        Assert.All(Mind.Choices(battle), choice => Assert.Equal(ChoiceKind.Attack, choice.Kind));
    }

    [Fact]
    public void WhatChangesNothingIsWorthNothingAndWhatDoesSomething()
    {
        // Mind makes no sword hit harder, but for one whose blows grow with it (fault 22).
        double Worth(ClassKit? kit)
        {
            var battle = Turn(Hero(), Armed(kit: kit));
            return Of(battle).Try(trying => trying.Current!.Effects = [For(9, new BattleEffect.AttributePercent(AttributeKeys.Mind, 50))], null).Good;
        }
        Assert.Equal(0, Worth(null));
        Assert.True(Worth(Kit(new WeaponScaling { Amount = 1, Stat = AttributeKeys.Mind })) > 10);
    }

    [Fact]
    public void HealingIsWorthMoreTheWorseTheWounds()
    {
        var battle = Turn(Hero(), Armed(pack: ["Potion of Health", "Mending Draught"]));
        var foe = battle.Current!;
        var most = foe.MaxHp!.Value;
        Choice? At(double share)
        {
            Hurt(foe, most * share);
            return Item(battle, "Potion of Health");
        }
        var healed = 50 + most * 15 / 100;
        double Heals(Battle on) => on.WaysOf(trying => trying.Use(Id("Potion of Health"), trying.Current)).First().After.Current!.Sheet.Hp - on.Current!.Sheet.Hp;
        // None where most of it would be wasted; then 1.6 for each HP, up to 2.6 more the fewer are left; and 18 more in need.
        Assert.Null(At(0.81));
        foreach (var share in new[] { 0.8, 0.5, 0.31, 0.29 })
        {
            var potion = At(share)!;
            var (hp, health) = (Heals(battle), foe.Sheet.Hp / most);
            Assert.InRange(hp, 1, healed);
            Assert.Equal((hp * (1.6 + (1 - health) * 2.6) + (share < 0.3 ? 18 : 0)) * 0.85, potion.Score, 6);
            Assert.Equal((hp, health, most, true, true), (potion.Tactics.Healing, potion.Tactics.RecipientHealth, potion.Tactics.RecipientMaxHp, potion.Tactics.SelfHeal, potion.Tactics.Support));
        }
        // What comes back turn by turn is twice each HP that does.
        Hurt(foe, most);
        Assert.True(Comes("Mending Draught", "foe", 0.5) > 20);
        Assert.Equal(Comes("Mending Draught", "foe", 0.5) * PerHp, Item(battle, "Mending Draught")!.Score, 6);
    }

    [Fact]
    public void ItHealsAnAllyAsGladly()
    {
        var battle = Turn(Begun(Hero(), Armed(pack: "Potion of Health"), Foe(id: "other")).Battle);
        var other = battle.Find("other")!;
        Hurt(other, other.MaxHp!.Value * 0.25);
        var potion = Items(battle).Single();
        Assert.Equal(("other", false, other.Sheet.Hp / other.MaxHp!.Value), (potion.Target, potion.Tactics.SelfHeal, potion.Tactics.RecipientHealth));
        // Harmed it is an ally all the same: only an enemy is aimed at.
        Assert.False(potion.Tactics.AtEnemy);
    }

    [Fact]
    public void AnItemThatStrikesCountsAsABlow()
    {
        // None of the game's does yet: a flask that would do 30 damage, a third of the time enough.
        var battle = Turn(Hero(), Armed());
        var flask = new Choice(ChoiceKind.Item, "flask", "hero", 0, new(Battle.ItemCost));
        Hurt(battle.Find("hero")!, 20);
        var worth = Mind.UseOf(Of(battle), flask, battle.Find("hero")!, trying =>
        {
            if (trying.Roll(50))
                Hurt(trying.Find("hero")!, 0);
        })!;
        Assert.Equal((10 * 4 + 0.5 * 34) * 0.85, worth.Score, 9);
        Assert.Equal((10, 0.5, true), (worth.Tactics.Damage, worth.Tactics.KillChance, worth.Tactics.AtEnemy));
    }

    /// <summary>GM5-78: nobody knows a spell yet, so nobody drinks for Mana, whoever leads themselves: an enemy or somebody summoned to the player's side.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NobodyWithoutSpellsDrinksForMana(bool summoned)
    {
        string[] pack = ["Potion of Mana", "Potion of Ultimate Mana", "Clarity Draught", "Panacea"];
        var battle = Turn(Begun(Hero(), Armed(pack: pack), Carrying(Friend(summonedBy: "hero", worn: new() { PrimaryHand = Sword }), [.. pack.Select(Id)])).Battle, summoned ? "friend" : "foe");
        var drinker = battle.Current!;
        Assert.True(Mind.Leads(drinker));
        drinker.Sheet = drinker.Sheet with { Mana = 0 };
        // It would bring much, and lasting Mana would too.
        var after = battle.WaysOf(trying => trying.Use(Id("Potion of Mana"), trying.Current)).First().After.Current!;
        Assert.True(after.Sheet.Mana > 20);
        var tried = Of(battle).Try(trying => trying.Use(Id("Potion of Mana"), trying.Current), null);
        Assert.Equal((0, after.Sheet.Mana), (tried.Good, tried.ManaRestored));
        Assert.Empty(Items(battle));
        // What gives HP too is drunk for those, and no more for the Mana with them.
        drinker.Sheet = drinker.Sheet with { Hp = (int)(drinker.MaxHp!.Value / 2) };
        double Panacea() => Item(battle, "Panacea")!.Score;
        var empty = Panacea();
        drinker.Sheet = drinker.Sheet with { Mana = (int)drinker.MaxMana!.Value };
        Assert.Equal(Panacea(), empty, 9);
        Assert.Single(Items(battle));
    }

    [Fact]
    public void MorePointsAreWorthTheBlowsTheyMake()
    {
        // Three turns with 6 Action Points instead of 5: a blow more in each.
        var battle = Turn(Hero(), Armed(pack: "Draught of Haste"));
        Assert.Equal(3 * Blow(battle, "foe", "hero") * PerHp, Item(battle, "Draught of Haste")!.Score, 6);
    }

    [Fact]
    public void WhoWouldFallIsKeptByWhatKeepsIt()
    {
        var battle = Turn(Hero(), Armed(pack: ["Undying Draught", "Bulwark Potion"]));
        // Unhurt it has only what the draught heals as it ends.
        Assert.Equal(Comes("Undying Draught", "foe", 0.5) * PerHp, Item(battle, "Undying Draught")!.Score, 6);
        // A barrier keeps as many HP as it soaks up.
        var barrier = battle.WaysOf(trying => trying.Use(Id("Bulwark Potion"), trying.Current)).First().After.Current!.BarrierTotal;
        Assert.Equal((true, Math.Round(barrier * PerHp, 6)), (barrier > 50, Math.Round(Item(battle, "Bulwark Potion")!.Score, 6)));
        // About to fall it has two more turns of blows by the draught, for the blows that would end it leave it standing.
        Hurt(battle.Current!, 20);
        var draught = Item(battle, "Undying Draught")!;
        Assert.InRange(draught.Score, 3.5 * Blow(battle, "foe", "hero") * PerHp, 5 * Blow(battle, "foe", "hero") * PerHp);
    }

    [Fact]
    public void ATrapIsWorthWhatItDoesOnce()
    {
        var battle = Turn(Hero(), Armed(pack: ["Sentry Trap", "Tripwire"]));
        var most = battle.Current!.MaxHp!.Value;
        var trap = Item(battle, "Sentry Trap")!;
        Assert.Equal((9 + Math.Min(18, Math.Max(25, most * 10 / 100))) * 0.85, trap.Score, 6);
        Assert.False(trap.Tactics.Support);
        Assert.Equal((9 + Math.Min(18, most * 2 / 100)) * 0.85, Item(battle, "Tripwire")!.Score, 6);
        // Laid once it is there.
        battle = Turn(battle.WaysOf(trying => trying.Use(Id("Tripwire"))).First().After);
        Assert.Null(Item(battle, "Tripwire"));
    }

    [Fact]
    public void ItStandsWhereThatKeepsEnoughOff()
    {
        // One against one, unhurt, the blows to come small beside its HP: no.
        Assert.Null(Stand(Turn(Hero(), Armed())));
        double Kept(Battle battle, string stance)
        {
            var after = battle.Copy();
            if (stance == "Guard")
                after.Guard();
            else
                after.Evade();
            return Of(battle).PressureNow - Of(battle).PressureAfter(after);
        }
        void Stands(Battle battle, double more)
        {
            var (guard, evade) = (Kept(battle, "Guard"), Kept(battle, "Evade"));
            var health = battle.Current!.Sheet.Hp / battle.Current!.MaxHp!.Value;
            var stance = Stand(battle)!;
            Assert.Equal((evade >= guard ? "Evade" : "Guard", 2, null), (stance.Name, stance.Tactics.ActionPoints, stance.Target));
            Assert.Equal(Math.Max(guard, evade) * 2 + (1 - health) * 12 + more, stance.Score, 6);
        }
        // Outnumbered; wounded; about to fall.
        Stands(Turn(Begun(Hero(worn: new() { PrimaryHand = Sword }), Friend(worn: new() { PrimaryHand = Sword }), Armed()).Battle), 0);
        var battle = Turn(Hero(), Armed());
        Hurt(battle.Current!, battle.Current!.MaxHp!.Value * 0.61);
        Stands(battle, 0);
        Hurt(battle.Current!, 5);
        Stands(battle, 24);
        // The last two points rather end the enemy.
        battle.Find("hero")!.Sheet = battle.Find("hero")!.Sheet with { Hp = 1 };
        Stands(battle, 24);
        battle = Turn(battle, points: 2);
        Stands(battle, battle.OutlookOf(battle.Current!, battle.Find("hero")!)[0].HitPercent > 50 ? 0 : 24);
        // In full plate Guard keeps more off than Evade.
        battle = Turn(Hero(), Foe(worn: new() { PrimaryHand = Sword, Armor = Plate, OffHand = Buckler }));
        Hurt(battle.Current!, 50);
        Stands(battle, Of(battle).PressureNow >= 50 ? 24 : 0);
        Assert.Equal("Guard", Stand(battle)!.Name);
        // Who stands already doesn't again, though Evade would do it better; nor one with too few points.
        battle = Turn(Hero(), Armed());
        Hurt(battle.Current!, 50);
        Assert.Equal("Evade", Stand(battle)!.Name);
        Assert.True(Kept(Turn(battle.WaysOf(trying => trying.Guard()).Single().After), "Evade") > 10);
        Assert.Null(Stand(Turn(battle.WaysOf(trying => trying.Guard()).Single().After)));
        Assert.Null(Stand(Turn(battle, points: 1)));
    }

    [Fact]
    public void ItStandsOnlyInNeed()
    {
        var battle = Turn(Hero(), Armed());
        var foe = battle.Current!;
        var most = foe.MaxHp!.Value;
        bool At(double share)
        {
            Hurt(foe, most * share);
            return Stand(battle) is not null;
        }
        // Below 62 % of its HP.
        Assert.Equal((false, true), (At(0.63), At(0.61)));
        // Or if what comes is more than 22 % of them, however whole it is.
        var pressure = Of(battle).PressureNow / Math.Min(1, (0.55 + 0.39 * 1.5) * 1.8) * 0.99;
        bool Frail(double share)
        {
            foe.MaxHp = Math.Round(pressure / share);
            Hurt(foe, foe.MaxHp.Value);
            Assert.Equal(share, Of(battle).PressureNow / foe.MaxHp.Value, 2);
            return Stand(battle) is not null;
        }
        Assert.Equal((false, true), (Frail(0.205), Frail(0.24)));
        // Never where next to nothing comes.
        foe.MaxHp = most;
        battle.Find("hero")!.Effects = [For(99, new BattleEffect.AttributePercent(AttributeKeys.Speed, -100))];
        Assert.False(At(0.3));
        // In a duel it isn't outnumbered, whoever else stands there.
        battle = Turn(Begun(Hero(), Friend(), Armed()).Battle);
        battle.Find("hero")!.Meter = 0;
        Assert.NotNull(Stand(battle));
        battle.Find("hero")!.Effects = [For(9, new BattleEffect.Duel("foe"))];
        battle.Current!.Effects = [For(9, new BattleEffect.Duel("hero"))];
        Assert.Null(Stand(battle));
    }

    [Fact]
    public void ItSeesItsOwnSituation()
    {
        var battle = Turn(Begun(Hero(), Friend(), Foe(id: "a"), Foe(id: "b"), Foe(id: "c"), Armed()).Battle, points: 3);
        foreach (var (id, focus) in new[] { ("a", "hero"), ("b", "friend"), ("c", "friend"), ("foe", "hero") })
            battle.Find(id)!.Memory = new() { Focus = focus };
        battle.Current!.Turns = 7;
        var now = Mind.SituationOf(Of(battle));
        // Most of the others are after the friend; its own choice doesn't count among theirs.
        Assert.Equal((7, 3, 2, "friend", "hero", "fighter", 0), (now.Turn, now.ActionPoints, now.Enemies, now.TeamFocus, now.Memory.Focus, now.Role, now.Spells));
        var foe = battle.Current;
        Assert.Equal([Of(battle).PressureNow, foe.Sheet.Hp, foe.MaxHp!.Value, foe.Sheet.Mana, foe.MaxMana!.Value], [now.Pressure, now.Hp, now.MaxHp, now.Mana, now.MaxMana]);
        battle.Find("c")!.Memory = MindMemory.None;
        battle.Find("b")!.Memory = MindMemory.None;
        battle.Find("a")!.Memory = new() { Focus = "friend" };
        Assert.Equal("friend", Mind.SituationOf(Of(battle)).TeamFocus);
    }

    [Fact]
    public void WhatIsForbiddenIsNoChoice()
    {
        var battle = Turn(Hero(), Armed(kit: Kit(new ActionRestriction { AllowedActions = ["evade"] }), pack: "Toxic Vial"));
        Hurt(battle.Current!, 5);
        Assert.Equal(["Evade"], Mind.Choices(battle).Select(choice => choice.Name));
    }

    [Fact]
    public void InADuelOnlyThePartnerCounts()
    {
        var battle = Turn(Begun(Hero(), Friend(worn: new() { PrimaryHand = Sword }), Armed(pack: "Toxic Vial"), Foe(id: "other")).Battle);
        Assert.Equal(["friend", "hero"], Mind.Choices(battle).Where(choice => choice.Kind == ChoiceKind.Attack).Select(choice => choice.Target!).Order());
        var both = Of(battle).PressureNow;
        battle.Find("hero")!.Effects = [For(9, new BattleEffect.Duel("foe"))];
        battle.Current!.Effects = [For(9, new BattleEffect.Duel("hero"))];
        Assert.Equal(["hero"], Mind.Choices(battle).Where(choice => choice.Kind == ChoiceKind.Attack).Select(choice => choice.Target!));
        Assert.Equal(["hero"], Items(battle).Select(choice => choice.Target!));
        Assert.Equal(1, Mind.SituationOf(Of(battle)).Enemies);
        // The other can't turn against it any more, and the partner against nobody else.
        var alone = Turn(Begun(Hero(), Armed()).Battle);
        Assert.Equal(Of(alone).PressureNow, Of(battle).PressureNow, 6);
        Assert.NotEqual(both, Of(battle).PressureNow);
    }

    [Fact]
    public void WhoDrawsLessAttentionIsStruckLessGladly()
    {
        var table = Begun(Hero(Kit(new TargetPriorityFlat { Amount = -10 })), Friend(), Friend(id: "wolf", summonedBy: "friend"), Armed());
        var battle = Turn(table.Battle);
        var (hidden, plain) = (Attack(battle).Score, Attack(Turn(Begun(Hero(), Friend(), Friend(id: "wolf", summonedBy: "friend"), Armed()).Battle)).Score);
        Assert.Equal(plain - 10, hidden, 6);
        // What is put on it for some turns counts as well. (More attention is harm, less is none.)
        Assert.Equal((true, false), (new BattleEffect.Held(new TargetPriorityFlat { Amount = 10 }).Harmful, new BattleEffect.Held(new TargetPriorityFlat { Amount = -10 }).Harmful));
        battle.Find("hero")!.Effects = [For(9, new BattleEffect.Held(new TargetPriorityFlat { Amount = -30 }))];
        Assert.Equal(plain - 40, Attack(battle).Score, 6);
        var drawn = Begun(Hero(Skills(Does(Target(new TargetPriorityFlat { Amount = 10 }, 2)))), Foe());
        drawn.Use(drawn.Battle.Find("foe"));
        Assert.Equal(new BattleEffect.Held(new TargetPriorityFlat { Amount = 10 }), drawn.Battle.Find("foe")!.Effects.Single().Effect);
        // With nobody left but a summon it draws all there is.
        var friend = battle.Find("friend")!;
        friend.Sheet = friend.Sheet with { Hp = 0 };
        var alone = Attack(battle).Score;
        battle.Find("hero")!.Effects = [];
        Assert.Equal(alone, Attack(battle).Score, 6);
    }

    [Fact]
    public void AWeaponThatCantMissFindsTheOpenOne()
    {
        var battle = Turn(Hero(), Armed());
        var harm = Attack(battle).Tactics.Damage;
        void Opens(BattleEffect effect)
        {
            var open = Turn(battle);
            open.Find("hero")!.Effects = [For(9, effect)];
            var attack = Attack(open);
            Assert.Equal(Attack(battle).Score + (attack.Tactics.Damage - harm) * 4 / 2 + 3, attack.Score, 6);
        }
        Opens(new BattleEffect.WeaponPowerTakenPercent(20));
        Opens(new BattleEffect.Held(new IncomingWeaponHitAlways()));
        var closed = Turn(battle);
        closed.Find("hero")!.Effects = [For(9, new BattleEffect.WeaponPowerTakenPercent(-20))];
        Assert.Equal(Attack(battle).Score + (Attack(closed).Tactics.Damage - harm) * 4 / 2, Attack(closed).Score, 6);
    }

    [Fact]
    public void AnIntentIsReadAsItsTurnWouldGo()
    {
        var reads = Skills(Does(Target(new ReadIntent())));
        IntentRead Read(Action<Fighter> foe, params string[] pack)
        {
            var table = Begun(Hero(reads), Armed(pack: pack));
            foe(table.Battle.Find("foe")!);
            var before = table.Battle.Find("foe")!.Meter;
            var told = table.Use(table.Battle.Find("foe")).OfType<IntentRead>().Single();
            Assert.Equal((before, 0), (table.Battle.Find("foe")!.Meter, table.Battle.Find("foe")!.Turns));
            return told;
        }
        var strikes = Read(_ => { });
        Assert.Equal(("hero", "foe", ChoiceKind.Attack, null, "hero", "Skill"), (strikes.Reader, strikes.Fighter, strikes.Kind, strikes.Name, strikes.Target, strikes.Cause.Name));
        // Wounded badly it would drink; stunned it does nothing; and poison may end it before.
        var drinks = Read(foe => Hurt(foe, foe.MaxHp!.Value * 0.2), "Potion of Ultimate Health");
        Assert.Equal((ChoiceKind.Item, Id("Potion of Ultimate Health"), "foe"), (drinks.Kind, drinks.Name, drinks.Target));
        Assert.Null(Read(foe => foe.Effects = [For(2, new BattleEffect.Stun())]).Kind);
        // Nor does it drink if its turn starts by closing its wounds.
        Assert.Equal(ChoiceKind.Attack, Read(foe =>
        {
            Hurt(foe, foe.MaxHp!.Value * 0.2);
            foe.Effects = [For(9, new BattleEffect.Regeneration(500, 0))];
        }, "Potion of Ultimate Health").Kind);
        Assert.Null(Read(foe =>
        {
            Hurt(foe, 5);
            foe.Effects = [For(3, new BattleEffect.Poison(50))];
        }).Kind);
        // Nothing is read where the skill is only tried.
        var way = Assert.Single(Begun(Hero(reads), Armed()).Battle.WaysOf(trying => Assert.Empty(trying.UseSkill("test:skill", trying.Find("foe")).OfType<IntentRead>())));
        Assert.Equal(1, way.Chance);
    }

    [Fact]
    public void WhoWillLoseItsTurnThreatensLittle()
    {
        var battle = Turn(Hero(), Armed());
        var pressure = Of(battle).PressureNow;
        var stunned = Turn(battle);
        stunned.Find("hero")!.Effects = [For(stunned.Find("hero")!.Turns + 1, new BattleEffect.Stun())];
        Assert.Equal(pressure * 0.2, Of(stunned).PressureNow, 6);
        // Who won't live to have a turn doesn't.
        var dying = Turn(battle);
        Hurt(dying.Find("hero")!, 5);
        dying.Find("hero")!.Effects = [For(99, new BattleEffect.Poison(100))];
        Assert.Equal(0, Of(dying).PressureNow);
        // Two points less make one blow less.
        var rooted = Turn(battle);
        rooted.Find("hero")!.Waiting = new(2, 0, 0);
        Assert.Equal(pressure / 2, Of(rooted).PressureNow, 6);
    }

    [Fact]
    public void AnAllyInNeedIsOneWhoCanBeHealed()
    {
        bool Need(string? race, double share)
        {
            var battle = Turn(Begun(Hero(), Armed(), Foe(id: "other", race: race)).Battle);
            Hurt(battle.Find("other")!, battle.Find("other")!.MaxHp!.Value * share);
            return Mind.SituationOf(Of(battle)).AllyInNeed;
        }
        Assert.True(Need(null, 0.34));
        Assert.False(Need(null, 0.36));
        Assert.False(Need("undead", 0.34));
    }

    [Fact]
    public void ItDoesWhatItChoseAndRemembersIt()
    {
        var table = Begun(Hero(), Armed(pack: "Tripwire"));
        table.UntilTurnOf(table.Battle.Find("foe")!);
        var foe = table.Battle.Current!;
        var turn = foe.Turns;
        var chosen = Mind.Choices(table.Battle).ToList();
        Assert.Equal(ChoiceKind.Attack, chosen[0].Kind);
        var happened = table.Do(Mind.Act, Lands);
        var lost = Losses(happened, "hero").Sum(one => one.Amount);
        Assert.True(lost > 0);
        Assert.Equal((3, "hero", null), (table.Battle.ActionPoints, foe.Memory.Focus, foe.Memory.Plan));
        Assert.Equal([new("attack", ChoiceKind.Attack, turn, 0, "hero", lost)], foe.Memory.History);
        // Until nothing is worth doing: then its turn is over.
        for (var i = 0; i < 9 && table.Battle.Current == foe; i++)
            table.Do(battle => Mind.Act(battle, Mind.Choices(battle).FirstOrDefault(choice => choice.Kind == ChoiceKind.Item)), table.Battle.ActionPoints == 3 ? [0.999] : []);
        Assert.Equal("hero", table.Battle.Current!.Id);
        Assert.Equal([ChoiceKind.Attack, ChoiceKind.Item], foe.Memory.History.Select(deed => deed.Kind));
        // The trap was aimed at nobody: it is still after the hero.
        Assert.Equal("hero", foe.Memory.Focus);
    }

    [Fact]
    public void NobodyChoosesWhileAnAnswerIsOwedOrAllIsOver()
    {
        var battle = Begun(Hero(), Foe()).Battle;
        Assert.NotEmpty(Mind.Choices(battle));
        battle.Find("foe")!.Sheet = battle.Find("foe")!.Sheet with { Hp = 0 };
        battle.EndTurn();
        Assert.Equal(BattleOutcome.Victory, battle.Outcome);
        Assert.Empty(Mind.Choices(battle));
        Assert.Empty(Mind.Choices(new(Rules, [Hero(), Foe()])));
        // A hero who may answer the blow is asked first; a turn only thought of has no such question open.
        var table = Begun(Hero(worn: new() { PrimaryHand = "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred" }), Armed());
        table.UntilTurnOf(table.Battle.Find("foe")!);
        table.Do(asked => asked.Attack(asked.Find("hero")!), Lands);
        Assert.NotNull(table.Battle.Waiting);
        Assert.Empty(Mind.Choices(table.Battle));
        Assert.NotEmpty(Mind.Choices(Turn(table.Battle)));
    }

    [Fact]
    public void TwentyFightersChooseInTime()
    {
        // Ten on each side with three kinds of items: a quarter of a second for a choice in a debug build on four slow cores. The old suite
        // allowed a second; the bound here only catches what would freeze the game, on any machine.
        string[] pack = ["Toxic Vial", "Titan's Draught", "Potion of Health"];
        var random = new System.Random(7);
        var battle = new Battle(Rules, [.. Enumerable.Range(0, 10).Select(i => Friend(id: $"friend-{i}", worn: new() { PrimaryHand = Dagger, OffHand = Dagger })), .. Enumerable.Range(0, 10).Select(i => Armed($"foe-{i}", null, 40, pack))], random.NextDouble);
        battle.Start();
        var slowest = TimeSpan.Zero;
        var clock = new System.Diagnostics.Stopwatch();
        for (var step = 0; step < 400 && battle.Fighters.Any(fighter => fighter.Alive && Mind.Leads(fighter) && fighter.Memory.History.Count == 0); step++)
            if (Mind.Leads(battle.Current!))
            {
                clock.Restart();
                Mind.Act(battle);
                slowest = slowest > clock.Elapsed ? slowest : clock.Elapsed;
            }
            else
                battle.EndTurn();
        Assert.All(battle.Fighters.Where(Mind.Leads), fighter => Assert.NotEmpty(fighter.Memory.History));
        Assert.InRange(slowest, TimeSpan.FromMilliseconds(0.01), TimeSpan.FromSeconds(10));
    }
}
