using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// What a change is worth to the one who chooses (GM5 step A10; <see cref="Judgement"/>), each rule counted here once more by hand: what is
/// lost and won at once, what the turns to come hold, who draws whose blows. The changes are made straight on the tried copies;
/// what real actions are worth is <see cref="MindTests"/>'.
/// </summary>
public class JudgementTests
{
    const double AtOnce = 1.6, Later = 2, Fall = 34;

    static Fighter Swordsman(string id, int speed = 40, ActorEquipment? worn = null) => Foe(id: id, worn: worn ?? new() { PrimaryHand = Sword }, speed: speed);

    /// <summary>A moment of the foe's own turn, with 5 Action Points: two blows of 2.</summary>
    static Battle Turn(params Fighter[] fighters) => Turn(Begun(fighters).Battle);
    static Battle Turn(Battle battle, double points = 5) => battle.InTurnOf(battle.Find("foe")!, points);
    static Battle Duel() => Turn(Hero(), Swordsman("foe"));

    static Judgement Of(Battle battle) => new(battle, battle.Current!);
    static Judgement.Outcome Try(Battle battle, Action<Battle> action, string? target = null) => Of(battle).Try(action, target);

    // What it is worth to the foe that this lasts on it from now on, or on another.
    static double Good(Battle battle, BattleEffect effect, int ends = 99) => Try(battle, trying => trying.Current!.Effects = [.. trying.Current!.Effects, For(ends, effect, "new")]).Good;
    static double Ill(Battle battle, BattleEffect effect, string on = "hero") => Try(battle, trying => trying.Find(on)!.Effects = [.. trying.Find(on)!.Effects, For(99, effect, "new")]).Ill;
    static readonly BattleEffect OneBlowMore = new BattleEffect.TurnActionPoints(1);

    static double Mean(StrikeOutlook strike) => strike.HitPercent / 100 * (strike.Damage + strike.CriticalPercent / 100 * (strike.CriticalDamage - strike.Damage));
    static double Blow(Battle battle, string from, string to) => battle.OutlookOf(battle.Find(from)!, battle.Find(to)!).Sum(Mean);
    static double InATurn(Battle battle, string from, string to) => Blow(battle, from, to) * Math.Floor(5.0 / battle.LoadoutOf(battle.Find(from)!).Cost);

    static void Hp(Battle battle, string id, double hp) => Hurt(battle.Find(id)!, hp);
    static double HpOf(Battle battle, string id) => battle.Find(id)!.Sheet.Hp;
    static double Health(Battle battle, string id) => HpOf(battle, id) / battle.Find(id)!.MaxHp!.Value;

    // How likely one is struck beside the others of its side: the more, the worse its wounds. Nobody here has any Armor.
    static double Weight(Battle battle, string id) => (0.55 + (1 - Health(battle, id)) * 1.5) * 1.8;

    // What the hero takes from the foe between two of its turns: two blows, and as it is the quicker one, a quarter more.
    static double Taken(Battle battle) => Blow(battle, "hero", "foe") * 2 * 1.25 * Math.Min(1, Weight(battle, "foe"));

    [Fact]
    public void WhatHappensAtOnceIsWeighedByWhoItHappensTo()
    {
        var battle = Turn(Hero(), Friend(), Swordsman("foe"), Swordsman("other"));
        void Loses(Fighter fighter, int hp) => Hurt(fighter, fighter.Sheet.Hp - hp);
        // An enemy's HP as they are, its Mana less, its barriers least.
        var outcome = Try(battle, trying => Loses(trying.Find("hero")!, 10), "hero");
        Assert.Equal((10, 0, 0, 0, 0), (outcome.Harm, outcome.Good, outcome.Ill, outcome.KillChance, outcome.Falls));
        outcome = Try(battle, trying => trying.Find("hero")!.Sheet = trying.Find("hero")!.Sheet with { Mana = battle.Find("hero")!.Sheet.Mana - 10 });
        Assert.Equal((6.5, 0), (outcome.Harm, outcome.Rest));
        // The target's fall is a chance, everybody else's counts by itself.
        outcome = Try(battle, trying => { Hurt(trying.Find("hero")!, 0); Hurt(trying.Find("friend")!, 0); }, "hero");
        Assert.Equal((1, 1, Fall), (outcome.KillChance, outcome.Falls, outcome.Rest));
        // The own side's HP by how wounded they are, and a fall.
        Hp(battle, "other", battle.Find("other")!.MaxHp!.Value / 4);
        var worth = 1.6 + (1 - Health(battle, "other")) * 2.6;
        outcome = Try(battle, trying => Loses(trying.Find("other")!, 10));
        Assert.Equal(-10 * worth, outcome.Good, 9);
        outcome = Try(battle, trying => Hurt(trying.Find("other")!, 0));
        Assert.Equal(-HpOf(battle, "other") * worth - Fall, outcome.Good, 9);
        // Who is down already is out of it.
        Hp(battle, "other", 0);
        Assert.Equal((0, 0, 0), (Try(battle, _ => { }).Good, Try(battle, _ => { }).Harm, Try(battle, _ => { }, "hero").KillChance));
        // What comes by chance counts by its chance. Mana lost is no loss without spells (GM5-78).
        Hp(battle, "foe", battle.Find("foe")!.MaxHp!.Value / 2);
        outcome = Try(battle, trying =>
        {
            if (!trying.Roll(25))
                return;
            var (own, theirs) = (trying.Current!, trying.Find("hero")!);
            own.Sheet = own.Sheet with { Hp = own.Sheet.Hp + 100, Mana = own.Sheet.Mana - 8 };
            own.Effects = [For(9, new BattleEffect.Trap(TrapKind.Sentry, 0, 12))];
            theirs.Sheet = theirs.Sheet with { Hp = 0 };
        }, "hero");
        Assert.Equal((25, 0.25, true, "foe"), (outcome.Healed, outcome.KillChance, outcome.Trap, outcome.Healing?.Id));
        Assert.Equal(25 * (1.6 + (1 - Health(battle, "foe")) * 2.6) + 0.25 * (9 + 12), outcome.Good, 6);
        Assert.Equal(HpOf(battle, "hero") / 4, outcome.Harm);
        // As sure as can be, in ten ways of a tenth each; and a trap that is likely is one.
        outcome = Try(battle, trying => Hurt(trying.Find("hero")!, trying.Index(10) * 0), "hero");
        Assert.Equal(1, outcome.KillChance);
        outcome = Try(battle, trying => trying.Current!.Effects = trying.Roll(75) ? [For(9, new BattleEffect.Trap(TrapKind.Sentry, 0, 12))] : []);
        Assert.True(outcome.Trap);
    }

    [Fact]
    public void HealingLooksAtTheWorstOff()
    {
        var battle = Turn(Hero(), Swordsman("foe"), Swordsman("other"));
        Hp(battle, "foe", battle.Find("foe")!.MaxHp!.Value / 2);
        void Heal(Battle trying)
        {
            foreach (var fighter in trying.Fighters.Where(fighter => fighter.Side == BattleSide.Enemies))
                Hurt(fighter, fighter.Sheet.Hp + 10);
        }
        foreach (var (share, worst) in new[] { (0.4, "other"), (0.6, "foe") })
        {
            Hp(battle, "other", battle.Find("other")!.MaxHp!.Value * share);
            var outcome = Try(battle, Heal);
            Assert.Equal((worst, 20), (outcome.Healing?.Id, outcome.Healed));
        }
    }

    [Fact]
    public void ATrapThatLiesAlreadyIsNotCountedAgain()
    {
        var battle = Duel();
        battle.Current!.Effects = [For(9, new BattleEffect.Trap(TrapKind.Sentry, 0, 15), "old")];
        Assert.Equal(0, Try(battle, _ => { }).Good);
        Assert.Equal(9 + 12, Try(battle, trying => trying.Current!.Effects = [.. trying.Current!.Effects, For(9, new BattleEffect.Trap(TrapKind.Smoke, 0, 12), "new")]).Good);
        // No trap is worth more than 18 for what it does.
        Assert.Equal(9 + 18, Good(battle, new BattleEffect.Trap(TrapKind.Sentry, 50, 12)));
    }

    [Fact]
    public void BlowsToComeCountAsLongAsThereIsSomebodyToStrike()
    {
        var battle = Duel();
        var (turn, taken) = (Blow(battle, "foe", "hero") * 2, Taken(battle));
        // Five turns are looked at: half a turn more of blows in each.
        Hp(battle, "hero", turn * 9);
        Assert.True(HpOf(battle, "foe") > taken * 5);
        Assert.Equal(Later * 5 * turn / 2, Good(battle, OneBlowMore), 6);
        // Not on the enemy who falls in this turn anyway, nor do harder blows then or a poison that would come too late.
        Hp(battle, "hero", turn * 0.9);
        Assert.Equal((0, 0, 0), (Good(battle, OneBlowMore), Good(battle, new BattleEffect.DamagePercent(50)), Good(battle, new BattleEffect.Poison(50))));
        // Who falls in the next one falls sooner by it, before it has struck back as often. A barrier has to go down as well.
        Hp(battle, "hero", turn);
        battle.Find("hero")!.Barrier = turn / 2;
        var left = HpOf(battle, "hero") + turn / 2 - turn;
        Assert.Equal(Later * (left / turn - left / (turn * 1.5)) * taken, Good(battle, OneBlowMore), 6);
    }

    [Fact]
    public void BlowsToComeCountAsLongAsItStands()
    {
        var battle = Duel();
        var turn = Blow(battle, "foe", "hero") * 2;
        // It falls in the middle of its third turn from now: of that one it has a half.
        Hp(battle, "foe", Blow(battle, "hero", "foe") * 2 * 1.25 * 2.5);
        var stands = HpOf(battle, "foe") / Taken(battle);
        Assert.InRange(stands, 2.4, 2.6);
        Assert.Equal(Later * stands * turn / 2, Good(battle, OneBlowMore), 6);
        // Healing at the start of a turn it doesn't live to see is none.
        Hp(battle, "foe", Taken(battle) / 2);
        Assert.Equal(0, Good(battle, new BattleEffect.Regeneration(100, 0)));
        // Both about to fall in the same turn: who is first?
        stands = HpOf(battle, "foe") / Taken(battle);
        Hp(battle, "hero", turn * 1.25);
        var left = HpOf(battle, "hero") - turn;
        Assert.Equal(Later * (left / turn - left / (turn * 1.5)) * Taken(battle), Good(battle, OneBlowMore), 6);
        // The hero would have outlived it, and by a blow more in each turn doesn't: all it had left is done, and some HP are kept.
        Hp(battle, "hero", turn * 1.6);
        left = HpOf(battle, "hero") - turn;
        Assert.True(left / turn > stands && left / (turn * 1.5) < stands);
        Assert.Equal(Later * (left - stands * turn + HpOf(battle, "foe") - left / (turn * 1.5) * Taken(battle)), Good(battle, OneBlowMore), 6);
        // It doesn't live to see a second turn, however long the hero does.
        Hp(battle, "hero", turn * 5);
        Assert.Equal(Later * stands * turn / 2, Good(battle, OneBlowMore), 6);
    }

    [Fact]
    public void NobodyStrikesAfterAPoisonThatEndsIt()
    {
        // It lives to see its next turn with a few HP, and the poison takes them as that starts. Its ally fights on.
        var battle = Turn(Hero(), Swordsman("foe"), Foe(id: "idle"));
        for (var i = 0; i < 9; i++)
            Hp(battle, "foe", InATurn(battle, "hero", "foe") * 1.25 * Weight(battle, "foe") / (Weight(battle, "foe") + Weight(battle, "idle")) + 3);
        Assert.InRange(Good(battle, OneBlowMore), Blow(battle, "foe", "hero") * Later, Blow(battle, "foe", "hero") * Later * 1.1);
        battle.Current!.Effects = [For(battle.Current!.Turns + 1, new BattleEffect.Poison(1000), "old")];
        Assert.Equal(0, Good(battle, OneBlowMore), 6);
    }

    [Fact]
    public void OthersOfItsSideStrikeToo()
    {
        // Two enemies of unlike Armor: a blow counts as the middle of both, and the slower ally has three turns in the time of four.
        var battle = Turn(Hero(), Friend(worn: new() { Armor = Plate }), Swordsman("foe"), Swordsman("other", speed: 30), Foe(id: "idle"));
        battle.Find("friend")!.Meter = 0;
        var (own, help) = ((Blow(battle, "foe", "hero") + Blow(battle, "foe", "friend")) / 2, (InATurn(battle, "other", "hero") + InATurn(battle, "other", "friend")) / 2 * 30 / 40);
        var fists = (InATurn(battle, "idle", "hero") + InATurn(battle, "idle", "friend")) / 2;
        Assert.True(Blow(battle, "foe", "hero") > Blow(battle, "foe", "friend") * 1.1);
        Assert.Equal(Later * 5 * own, Good(battle, OneBlowMore), 6);
        // The enemies are down in the middle of its next turn, the sooner with the others' help. What it takes until then is shared by three.
        double Falls(double blows, double left) => left / (blows * own + help + fists);
        Hp(battle, "friend", 60);
        Hp(battle, "hero", own * 2 + (own * 2 + help + fists) / 2 - 60);
        var left = HpOf(battle, "hero") + 60 - own * 2;
        own = (Blow(battle, "foe", "hero") + Blow(battle, "foe", "friend")) / 2;
        var taken = (InATurn(battle, "hero", "foe") * 1.25 + InATurn(battle, "friend", "foe") * 30 / 40) / 3;
        Assert.InRange(Falls(2, left), 0.4, 0.6);
        Assert.Equal(Later * (Falls(3, left) * 3 * own - Falls(2, left) * 2 * own + (Falls(2, left) - Falls(3, left)) * taken), Good(battle, OneBlowMore), 6);
        // In the turn after that: what everybody took in the one before is gone.
        Hp(battle, "hero", own * 2 + (own * 2 + help + fists) * 1.5 - 60);
        left = HpOf(battle, "hero") + 60 - own * 2;
        var (plain, more) = (Falls(2, left - own * 2 - help - fists), Falls(3, left - own * 3 - help - fists));
        Assert.InRange(more, 0.05, plain - 0.05);
        Assert.Equal(Later * (own + more * 3 * own - plain * 2 * own + (plain - more) * taken), Good(battle, OneBlowMore), 6);
    }

    [Fact]
    public void AQuickerOneHasMoreTurnsInTheSameTime()
    {
        var battle = Duel();
        var turn = Blow(battle, "foe", "hero") * 2;
        var quick = new BattleEffect.AttributePercent(AttributeKeys.Speed, 25);
        var after = Turn(battle);
        after.Current!.Effects = [For(99, quick)];
        Assert.Equal(turn, Blow(after, "foe", "hero") * 2);
        // A quarter more blows in the time of five turns, but not in the one it has now, and it takes as much in that time.
        Assert.Equal(Later * 5 * turn / 4, Good(battle, quick), 6);
        Assert.Equal(-Later * 5 * turn / 4, Good(battle, new BattleEffect.AttributePercent(AttributeKeys.Speed, -25)), 6);
        // An enemy is slowed the same way.
        Assert.Equal(Later * 5 * Blow(battle, "hero", "foe") * 2 / 4, Ill(battle, new BattleEffect.AttributePercent(AttributeKeys.Speed, -25)), 6);
    }

    [Fact]
    public void ABarrierKeepsWhatItSoaksUp()
    {
        var battle = Duel();
        // However its turn meter stands now: between two turns it is always a whole one.
        battle.Find("hero")!.Meter = 700;
        Assert.Equal(Later * 100, Try(battle, trying => trying.Current!.Barrier = 100).Good, 6);
        Assert.Equal(Later * Taken(battle) * 5, Try(battle, trying => trying.Current!.Barrier = 9000).Good, 6);
        // An enemy's that is worn down counts with the harm alone, whatever else is done to it.
        var poison = new BattleEffect.Poison(10);
        var poisoned = Ill(battle, poison);
        Assert.True(poisoned > 10);
        battle.Find("hero")!.Barrier = 100;
        var outcome = Try(battle, trying => trying.Find("hero")!.Barrier = 50);
        Assert.Equal((17.5, 0), (outcome.Harm, outcome.Rest));
        var plain = Ill(battle, poison);
        outcome = Try(battle, trying => (trying.Find("hero")!.Barrier, trying.Find("hero")!.Effects) = (50, [For(99, poison, "new")]));
        Assert.Equal((17.5, plain), (outcome.Harm, outcome.Ill));
        (battle.Find("hero")!.Barrier, battle.Find("hero")!.Effects) = (0, [For(99, new BattleEffect.TimedBarrier(100), "old")]);
        outcome = Try(battle, trying => trying.Find("hero")!.Effects = [For(99, new BattleEffect.TimedBarrier(50), "old")]);
        Assert.Equal((17.5, 0), (outcome.Harm, outcome.Rest));
        outcome = Try(battle, trying => trying.Find("hero")!.Effects = [For(99, new BattleEffect.TimedBarrier(50), "old"), For(99, poison, "new")]);
        Assert.Equal((17.5, Math.Round(plain, 6)), (outcome.Harm, Math.Round(outcome.Ill, 6)));
    }

    [Fact]
    public void PointsOfTheNextTurnCountByTheBlowsTheyTake()
    {
        var battle = Duel();
        var blow = Blow(battle, "hero", "foe");
        Assert.Equal((0, Math.Round(Later * blow, 6), Math.Round(Later * blow * 2, 6)), (Lose(1), Lose(2), Lose(5)));
        double Lose(int points) => Math.Round(Try(battle, trying => trying.Find("hero")!.Waiting = new(points, 0, 0)).Ill, 6);
        // So a shock, and a Topple, are worth one blow to whoever chooses, which they weren't with one point each (GM5-156).
        var elements = BattleElementsRecordTests.Game;
        Assert.Equal(Later * blow, Ill(battle, new BattleEffect.Status("shocked", elements.Statuses["shocked"], 1, 1, 0, [])), 6);
        Assert.Equal(Later * blow, Try(battle, trying => trying.Find("hero")!.Waiting = new(Stagger: elements.Reactions["topple"].ActionPoints)).Ill, 6);
    }

    [Fact]
    public void ManaThatComesBackIsWorthNothingWithoutSpells()
    {
        var battle = Duel();
        var foe = battle.Current!;
        foe.Sheet = foe.Sheet with { Mana = 0 };
        // What five starts of turns really bring.
        var later = Turn(battle);
        later.Current!.Effects = [For(99, new BattleEffect.Regeneration(0, 5))];
        for (var turn = 0; turn < 5; turn++)
            later.NextTurnOf(later.Current!);
        Assert.True(later.Current!.Sheet.Mana > 5);
        Assert.Equal(0, Good(battle, new BattleEffect.Regeneration(0, 5)));
    }

    [Fact]
    public void WorthOfHealingChangesByPercentAndTurn()
    {
        var battle = Duel();
        var foe = battle.Current!;
        Assert.Equal((10, 4), (Good(battle, new BattleEffect.HealingPercent(20)), Good(battle, new BattleEffect.HealingPercent(20), foe.Turns + 2)));
        // One that doesn't end by itself counts for five turns too.
        Assert.Equal(10, Try(battle, trying => trying.Current!.Effects = [For(9, new BattleEffect.HealingPercent(20)) with { Ends = null }]).Good, 9);
        foreach (var (share, worth) in new[] { (0.61, 10), (0.59, 50), (0.51, 50) })
        {
            Hp(battle, "foe", foe.MaxHp!.Value * share);
            Assert.Equal(worth, Good(battle, new BattleEffect.HealingPercent(20)), 9);
        }
    }

    [Fact]
    public void AWardIsWorthWhatItWillKeepOff()
    {
        const string Thunder = "artifact-thunderhead-crown-artifact";
        var ward = new BattleEffect.Steadfast();
        // Against one whose blows leave nothing, none.
        Assert.Equal(0, Good(Duel(), ward));
        // A blow that stuns costs a whole turn, and one comes in each turn.
        var battle = Turn(Hero(worn: new() { PrimaryHand = Sword, Artifact1 = Thunder }), Swordsman("foe"));
        var stuns = battle.InTurnOf(battle.Find("hero")!, 5).WaysOf(trying => trying.Attack(trying.Find("foe")!)).Where(way => way.After.Find("foe")!.Bears<BattleEffect.Stun>()).Sum(way => way.Chance);
        Assert.InRange(stuns, 0.03, 0.15);
        var worth = Later * stuns * Blow(battle, "foe", "hero") * 2;
        Assert.Equal(worth * 5, Good(battle, ward), 6);
        Assert.Equal(worth * 2, Good(battle, ward, battle.Current!.Turns + 2), 6);
        Assert.Equal(worth * 5, Good(battle, new BattleEffect.DebuffImmune()), 6);
        // One that is there already is worth nothing more; and of three as likely struck it keeps off a third.
        battle.Current!.Effects = [For(3, ward, "old")];
        Assert.Equal(0, Good(battle, ward));
        battle = Turn(Hero(worn: new() { PrimaryHand = Sword, Artifact1 = Thunder }), Swordsman("foe"), Foe(id: "one"), Foe(id: "two"));
        Assert.Equal(worth * 5 / 3, Good(battle, ward), 6);
        // What the blow would leave costs HP as well, and only what the ward is against counts.
        battle = Turn(Hero(worn: new() { PrimaryHand = Sword, Artifact1 = "artifact-venomglass-vial-artifact" }), Swordsman("foe"));
        var way = battle.InTurnOf(battle.Find("hero")!, 5).WaysOf(trying => trying.Attack(trying.Find("foe")!)).First(way => way.After.Find("foe")!.Bears<BattleEffect.Poison>());
        var venom = way.After.Find("foe")!.Effects.Single(timed => timed.Effect is BattleEffect.Poison);
        var hits = battle.OutlookOf(battle.Find("hero")!, battle.Current!)[0].HitPercent / 100;
        worth = -Good(battle, venom.Effect, venom.Ends!.Value) * hits * 5;
        Assert.True(worth > 10);
        Assert.Equal(0, Good(battle, ward));
        Assert.Equal(worth, Good(battle, new BattleEffect.DebuffImmune()), 6);
        // However steadfast it is.
        battle.Current!.Effects = [For(99, ward, "old")];
        Assert.Equal(worth, Good(battle, new BattleEffect.DebuffImmune()), 6);
    }

    /// <summary>Whoever can't strike at it now is nothing to be warded against, and nothing the program could stumble over.</summary>
    [Fact]
    public void AWardIsWorthNothingAgainstOneWhoCantStrike()
    {
        var ward = new BattleEffect.Steadfast();
        Battle Moment() => Turn(Hero(worn: new() { PrimaryHand = Sword, Artifact1 = "artifact-thunderhead-crown-artifact" }), Swordsman("foe"), Foe(id: "other"));
        var battle = Moment();
        Assert.True(Good(battle, ward) > 0);
        // In a duel with somebody else.
        battle.Find("hero")!.Effects = [For(99, new BattleEffect.Duel("other"))];
        battle.Find("other")!.Effects = [For(99, new BattleEffect.Duel("hero"))];
        Assert.Equal(0, Good(battle, ward));
        Assert.NotEmpty(Mind.Choices(Moment()));
    }

    [Fact]
    public void NoChanceComesTrueLookingAhead()
    {
        // A Cleansing Bead washes harm away by chance as a turn starts; nobody counts on it, and no number is drawn.
        var plain = Good(Duel(), new BattleEffect.Poison(10));
        Assert.True(plain < -10);
        Assert.Equal(plain, Good(Turn(Hero(), Swordsman("foe", worn: new() { PrimaryHand = Sword, Artifact1 = "artifact-cleansing-bead-artifact" })), new BattleEffect.Poison(10)), 6);
    }

    [Fact]
    public void ABlowThatMightEndItIsCountedWithoutTheOffHand()
    {
        var battle = Turn(Hero(worn: new() { PrimaryHand = Dagger, OffHand = Dagger }), Swordsman("foe"));
        var (hero, foe) = (battle.Find("hero")!, battle.Current!);
        (hero.Meter, foe.Meter) = (0, 0);
        var strikes = battle.OutlookOf(hero, foe);
        Assert.Equal(2, strikes.Count);
        var (first, second) = (strikes[0], Mean(strikes[1]));
        var (hit, critical, most) = (first.HitPercent / 100, first.CriticalPercent / 100, foe.MaxHp!.Value);
        // What one blow of the hero's is expected to do: the pressure on the foe by all that goes into it.
        double Pressed()
        {
            var attacks = Math.Floor(5.0 / battle.LoadoutOf(hero).Cost);
            return Of(battle).PressureNow / attacks / Math.Min(1, Weight(battle, "foe")) / 1.25;
        }
        Assert.Equal(Mean(first) + second, Pressed(), 6);
        // Few HP left: the first strike ends it, or only a critical one does; a miss always lets the second come. A barrier has to go too.
        Hp(battle, "foe", first.Damage - 1);
        Assert.Equal(Mean(first) + (1 - hit) * second, Pressed(), 6);
        foe.Barrier = 2;
        Assert.Equal(Mean(first) + (1 - hit * critical) * second, Pressed(), 6);
        foe.Barrier = 0;
        Hp(battle, "foe", first.CriticalDamage - 1);
        Assert.Equal(Mean(first) + (1 - hit * critical) * second, Pressed(), 6);
    }

    [Fact]
    public void HowMuchIsComingIsAMatterOfTimeAndOfWhoElseIsThere()
    {
        // Both as quick as each other, two swords against it, and an ally in full plate beside it.
        var battle = Turn(Hero(speed: 40), Friend(worn: new() { PrimaryHand = Sword }, speed: 40), Swordsman("foe"), Swordsman("other", worn: new() { PrimaryHand = Sword, Armor = Plate }));
        var (hero, friend, foe, other) = (battle.Find("hero")!, battle.Find("friend")!, battle.Current!, battle.Find("other")!);
        double Coming(double meter, double heros, double friends)
        {
            (foe.Meter, hero.Meter, friend.Meter) = (meter, heros, friends);
            return Of(battle).PressureNow;
        }
        double Share(double focus = 1) => focus * Weight(battle, "foe") / (focus * Weight(battle, "foe") + (0.55 + (1 - Health(battle, "other")) * 1.5) * (1 + 100 / battle.ValuesOf(other).Armor));
        Assert.True(battle.ValuesOf(other).Armor > 130);
        var one = Blow(battle, "hero", "foe") * 2;
        Assert.Equal(one, Blow(battle, "friend", "foe") * 2, 6);
        // By how much of their way to a turn they have before its next, a fifth of a turn at the least and a quarter more than one at the most.
        Assert.Equal(one * Share() * (0.8 + 0.5), Coming(500, 375, 0), 6);
        Assert.Equal(one * Share() * (1.25 + 0.2), Coming(100, 700, 0) - one * Share() * (0.9 - 0.2), 6);
        Assert.Equal(one * Share() * (0.2 + 1), Coming(950, 0, 950), 6);
        // Wounds draw blows, and whoever is after somebody already is three times as likely to stay.
        Hp(battle, "foe", foe.MaxHp!.Value * 0.6);
        Assert.Equal(one * Share() * 2, Coming(0, 0, 0), 6);
        hero.Memory = new() { Focus = "foe" };
        Assert.Equal(one * (Share() + Share(3)), Coming(0, 0, 0), 6);
        // Who has no Speed left threatens nobody, unless its turn has come already.
        hero.Effects = [For(99, new BattleEffect.AttributePercent(AttributeKeys.Speed, -100))];
        Assert.True(battle.MeterSpeedOf(hero) <= 0);
        Assert.Equal(one * Share(), Coming(0, 0, 0), 6);
        Assert.True(Coming(0, 1000, 0) > one * Share() * 1.5);
        // Nor does one who only stands there.
        battle = Turn(Hero(), One("post", BattleSide.Party, 60, worn: new() { PrimaryHand = Sword }, traits: new() { Inert = true }), Swordsman("foe"));
        Assert.Equal(Of(Duel()).PressureNow, Of(battle).PressureNow, 6);
    }

    [Fact]
    public void WhomToStrikeFirstHasItsLimits()
    {
        double Priority(int speed, double most, Action<Battle>? change = null)
        {
            var battle = Turn(Hero(speed: speed), Friend(), Swordsman("foe"), Swordsman("other"));
            battle.Current!.MaxHp = most;
            battle.Find("hero")!.Meter = 0;
            change?.Invoke(battle);
            return Of(battle).Priority(battle.Find("hero")!, 0);
        }
        // Its danger by a turn's blows, as quick as it is in bounds, beside the HP of the one who strikes; 14 at the most.
        var battle = Turn(Hero(speed: 40), Friend(), Swordsman("foe"), Swordsman("other"));
        double Danger(double haste) => (Blow(battle, "hero", "foe") * 2 * haste + 40 * 0.15) / 5000 * 12;
        Assert.Equal((Danger(1), Danger(0.65), Danger(1.6)), (Priority(40, 5000), Priority(4, 5000), Priority(400, 5000)), (one, other) =>
            Math.Abs(one.Item1 - other.Item1) + Math.Abs(one.Item2 - other.Item2) + Math.Abs(one.Item3 - other.Item3) < 1e-6);
        Assert.Equal(14, Priority(40, 50));
        // Only a living ally's choice draws it.
        Assert.Equal(Danger(1) + 2, Priority(40, 5000, on => on.Find("other")!.Memory = new() { Focus = "hero" }), 6);
        Assert.Equal(Danger(1), Priority(40, 5000, on => (on.Find("other")!.Memory, on.Find("other")!.Sheet) = (new() { Focus = "hero" }, on.Find("other")!.Sheet with { Hp = 0 })), 6);
        Assert.Equal(Danger(1), Priority(40, 5000, on => on.Find("friend")!.Memory = new() { Focus = "hero" }), 6);
    }

    [Fact]
    public void ATryEndsWithItsAction()
    {
        // The one who strikes falls by the spikes; the turn after it is no part of what it did.
        var battle = Turn(Hero(), Swordsman("foe"), Swordsman("other"));
        battle.Find("hero")!.Effects = [For(9, new BattleEffect.MeleeRetaliation(5000, "physical"))];
        var turns = battle.Fighters.Select(fighter => fighter.Turns).ToList();
        var fell = battle.WaysOf(trying => trying.Attack(trying.Find("hero")!)).Where(way => !way.After.Find("foe")!.Alive).ToList();
        Assert.NotEmpty(fell);
        Assert.All(fell, way => Assert.Equal(("foe", string.Join(' ', turns)), (way.After.Current?.Id, string.Join(' ', way.After.Fighters.Select(fighter => fighter.Turns)))));
        // A copy it was tried on is like any other afterwards: it has no draws to give.
        Assert.ThrowsAny<Exception>(() => Duel().WaysOf(trying => trying.Guard()).Single().After.Roll(50));
    }

    [Fact]
    public void LightThatSplitsIsTriedAsItsMiddle()
    {
        var battle = Turn(Hero(), One("foe", BattleSide.Enemies, 40, worn: new() { PrimaryHand = "weapon-masterwork-golden-apex-40-imdia3-hfsta-elwht" }, traits: new() { AttackElement = "basic" }));
        var look = battle.OutlookOf(battle.Current!, battle.Find("hero")!)[0];
        var ways = battle.WaysOf(trying => trying.Attack(trying.Find("hero")!)).ToList();
        Assert.Equal(3, ways.Count);
        Assert.Contains(ways, way => way.After.Find("hero")!.DamageSum == look.Damage);
    }

    /// <summary>What a spell adds to its bearer's blows is worth what it does more, and to an enemy as bad (GM7 step A10).</summary>
    [Fact]
    public void AChargeOnAWeaponCounts()
    {
        static BattleEffect Charge(double power) => new BattleEffect.Charge(new(), new("fire", power, 0, 0));
        Assert.True(Good(Duel(), Charge(10)) > 0);
        Assert.True(Good(Duel(), Charge(30)) > Good(Duel(), Charge(10)));
        Assert.True(Ill(Duel(), Charge(30)) < 0);
    }
}
