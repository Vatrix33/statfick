using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// What a fall earns and how a battle ends, by hand (GM5 step A9): what the port does on purpose unlike the old game
/// (Docs/Game/Combat.md, GM5-2 and GM5-7, the faults 5, 17 and 21), and what <see cref="OldRewardsTests"/>' scenes never show.
/// </summary>
public class BattleRewardsTests
{
    const string Sword = "weapon-forged-longsword-30-abdam-hfoak-hfque-s0";
    const string Mail = "armor-forged-brigandine-1-vpiro-vplin-vpiro-s0";
    const string QuasarJet = "weapon-masterwork-quasar-jet-40-rtmyt-abrei-rtrei-s1";
    const string Potion = "consumable-potion-of-health";
    const string Quill = "artifact-studious-quill-artifact", Coin = "artifact-bandits-coin-artifact", Seeker = "artifact-treasure-seeker-artifact";
    static string Rune => Rules.Items.Forge.RuneItemId(Rules.Items.Forge.Tables.Runes.First().Key)!;
    const string Thorns = "artifact-thornknot-brooch-artifact", Rebuke = "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred";
    const string Plume = "artifact-phoenix-plume-artifact";

    // An enemy of level 40 is worth this.
    const double Exp = 373, Silver = 120;

    static BattleRules Rules => OldScenes.Rules;

    // The first Exotic, as somebody carries it.
    static readonly string Exotic = Rules.Items.Forge.Encode(Rules.Items.Forge.GenerateMasterwork(Rules.Items.Forge.Tables.Masterworks.First(one => one.Value.Exotic).Key, 40, () => 0.5)!)!;

    static Fighter One(string id, BattleSide side, int speed, string[] worn, FighterTraits? traits = null, string? summonedBy = null, int level = 40, int luck = 0, string? race = null)
    {
        var equipment = new ActorEquipment
        {
            PrimaryHand = worn.FirstOrDefault(item => item.StartsWith("weapon")), Artifact1 = worn.Where(item => item.StartsWith("artifact")).ElementAtOrDefault(0),
            Artifact2 = worn.Where(item => item.StartsWith("artifact")).ElementAtOrDefault(1),
        };
        var sheet = new ActorSheet
        {
            Race = race, Level = level, Hp = int.MaxValue, Mana = int.MaxValue, Purse = new(),
            Attributes = AttributeSet.From(key => key switch { AttributeKeys.Speed => speed, AttributeKeys.Luck => luck, AttributeKeys.Vitality => 600, _ => 50 }),
            Gear = new() { Equipment = equipment, Items = worn },
        };
        return new(id, id, side, ActorRules.Settle(sheet, Rules.Sheets)) { Traits = traits ?? new(), SummonedBy = summonedBy };
    }

    static Fighter Hero(params string[] worn) => One("hero", BattleSide.Party, 60, worn);
    static Fighter Friend(params string[] worn) => One("friend", BattleSide.Party, 10, worn);
    // The usual foe is a boss that carries nothing: no draw at its fall.
    static Fighter Foe(string id = "foe", string? summonedBy = null, FighterTraits? traits = null, int speed = 40) =>
        One(id, BattleSide.Enemies, speed, [], traits ?? new() { Boss = true }, summonedBy);

    // A battle begun with these draws; one more than given throws, and none may be left.
    static Battle New(params Fighter[] fighters) => New([], fighters);

    static Battle New(double[] draws, params Fighter[] fighters)
    {
        var left = new Queue<double>(draws);
        var battle = new Battle(Rules, fighters, () => left.Dequeue());
        battle.Start();
        return battle;
    }

    static void Hurt(Fighter fighter, double hp) => fighter.Sheet = fighter.Sheet with { Hp = (int)hp };
    static TimedEffect For(BattleEffect effect, string? by = null, string key = "test") => new(key, "Test", effect) { Ends = 99, By = by };
    static BattleEffect Deadly => new BattleEffect.Poison(1e6);

    // What a foe's fall brings: its own draws, the last one of them the end of what may be drawn.
    static List<string> LeftBy(FighterTraits traits, double[] draws, string[]? carried = null, Fighter? hero = null, int level = 40, BattleRules? rules = null)
    {
        hero ??= Hero();
        var foe = One("foe", BattleSide.Enemies, 40, [], traits, level: level);
        foe.Sheet = foe.Sheet with { Gear = new() { Items = carried ?? [] } };
        var left = new Queue<double>(draws);
        var battle = new Battle(rules ?? Rules, [hero, foe], () => left.Dequeue());
        battle.Start();
        Hurt(foe, 0);
        battle.EndTurn();
        Assert.Empty(left);
        Assert.Equal(BattleOutcome.Victory, battle.Outcome);
        Assert.All(battle.Spoils.Loot, loot => Assert.Equal("foe", loot.From));
        return [.. battle.Spoils.Loot.Select(loot => loot.Item)];
    }

    static readonly FighterTraits Boss = new() { Boss = true };

    // What a hero alone gets for one fall.
    static readonly Dictionary<string, double> Got = new() { ["hero"] = Exp };

    [Fact]
    public void AKillIsCreditedOnceToWhoeverCausedIt()
    {
        // However it came: a burn's, a poison's or a delayed loss's kill was nobody's in the old game (fault 5).
        foreach (var effect in new[] { Deadly, new BattleEffect.Burn(100, "fire"), new BattleEffect.DelayedLoss(1e6) })
        {
            var (hero, foe) = (Hero(), Foe());
            var battle = New(hero, foe, Foe("other"));
            foe.Effects = [For(effect, "hero") with { Ends = foe.Turns + 1 }];
            var happened = battle.EndTurn().ToList();
            var fell = happened.IndexOf(new Fell("foe", "hero"));
            Assert.True(fell >= 0, $"{effect} kills");
            Assert.Equal(new KillCredited("hero", "foe", 1), happened[fell + 1]);
            Assert.Equal((1, 0), (hero.Tally.Kills, foe.Tally.Kills));
        }

        // A summon's goes to who called it; nobody's, one of their own's and a summon's fall to nobody.
        foreach (var (by, victimSummoned, credited) in new[] { ("wolf", false, "friend"), ("friend", false, "friend"), ("friend", true, null), ("other", false, null), (null, false, null) })
        {
            var (hero, friend, wolf) = (Hero(), Friend(), One("wolf", BattleSide.Party, 5, [], summonedBy: "friend"));
            var (foe, other) = (Foe(summonedBy: victimSummoned ? "other" : null), Foe("other", speed: 1));
            var battle = New(hero, friend, wolf, foe, other);
            foe.Effects = [For(Deadly, by)];
            var happened = battle.EndTurn();
            Assert.Contains(new Fell("foe", by), happened);
            Assert.Equal(credited is null ? [] : [new KillCredited(credited, "foe", 1)], happened.OfType<KillCredited>());
            Assert.Equal(credited is null ? 0 : 1, battle.Fighters.Sum(fighter => fighter.Tally.Kills));
        }

        // Who has risen and falls again counts once; the next one is the second.
        {
            var (hero, friend, foe) = (Hero(Plume), Friend(), Foe());
            var battle = New(hero, friend, foe);
            foreach (var (victim, kills, told) in new[] { (friend, 1, 1), (friend, 1, 0), (hero, 2, 1) })
            {
                Hurt(friend, 50);
                victim.Effects = [For(Deadly, "foe")];
                var credits = new List<KillCredited>();
                while (victim.Alive && battle.Outcome is null)
                    credits.AddRange(battle.EndTurn().OfType<KillCredited>());
                Assert.Equal((kills, told), (foe.Tally.Kills, credits.Count));
                victim.Effects = [];
            }
        }
    }

    [Fact]
    public void EverybodyLearnsWhoCan()
    {
        // The hero even from the ground, a companion only standing, nobody at the cap; a Quill adds to its wearer's own.
        var (hero, friend, fallen, master) = (Hero(Quill, Quill), Friend(), One("fallen", BattleSide.Party, 5, []), One("master", BattleSide.Party, 5, [], level: 100));
        var battle = New(hero, friend, fallen, master, Foe(), Foe("other"));
        Hurt(hero, 0);
        Hurt(fallen, 0);
        Hurt(battle.Find("foe")!, 0);
        Assert.Equal([new Paid("foe", Exp, Silver)], battle.EndTurn().OfType<Paid>());
        Assert.Equal((Math.Floor(Exp * 1.2), Exp, 0.0, 0.0), (hero.Sheet.Experience, friend.Sheet.Experience, fallen.Sheet.Experience, master.Sheet.Experience));
        // It is on the sheets while the battle goes on, and paid once.
        Assert.Null(battle.Outcome);
        Assert.Equal((Exp, Silver), (battle.Spoils.Experience, battle.Spoils.Silver));
        Assert.Empty(battle.EndTurn().OfType<Paid>());
        // The next one's comes on top.
        Hurt(battle.Find("other")!, 0);
        battle.EndTurn();
        Assert.Equal((2 * Exp, 2 * Silver, 2 * Exp), (battle.Spoils.Experience, battle.Spoils.Silver, friend.Sheet.Experience));
        // What each really got is what is shown (GM5-27): the Quills' part in it, and nobody who got none.
        Assert.Equal(new Dictionary<string, double> { ["hero"] = 2 * Math.Floor(Exp * 1.2), ["friend"] = 2 * Exp }, battle.Spoils.Learned);
        // Their levels are taken on the sheet afterwards.
        Assert.Equal(40, friend.Sheet.Level);

        // What a kind and a file make of it, rounded once.
        foreach (var (traits, experience, silver) in new (FighterTraits, double, double)[]
        {
            (new(), 373, 120), (new() { Sparkling = true }, 4103, 120), (new() { Empowered = true }, 447, 120), (new() { Sparkling = true, Empowered = true }, 4923, 120),
            (new() { Bounty = new() { ExperienceFactor = 1.5, SilverFactor = 0.51 } }, 559, 62), (new() { Bounty = new() { ExperienceFactor = -1, SilverFactor = -1 } }, 0, 1), (new() { Inert = true }, 373, 120),
        })
        {
            hero = Hero();
            var random = new Queue<double>([.. traits.Sparkling ? new[] { 0.99, 0.99 } : [], .. traits.Inert ? Array.Empty<double>() : [0.99]]);
            battle = new Battle(Rules, [hero, Foe(traits: traits), Foe("other")], () => random.Dequeue());
            battle.Start();
            Hurt(battle.Find("foe")!, 0);
            battle.EndTurn();
            Assert.Equal((experience, silver, 0), (battle.Spoils.Experience, battle.Spoils.Silver, random.Count));
        }

        // One who falls as the next turn starts, after somebody fell in their own, pays in the same action.
        {
            var spiked = One("foe", BattleSide.Enemies, 40, [Thorns], Boss);
            var (striker, other) = (Hero(Sword), Foe("other", speed: 39));
            battle = New([0, 0.999], striker, Friend(), spiked, other, Foe("last", speed: 1));
            Hurt(striker, 1);
            (spiked.Effects, other.Effects) = ([For(new BattleEffect.Stun())], [For(Deadly, "friend")]);
            var struck = battle.Attack(spiked);
            Assert.Equal(["hero", "other"], struck.OfType<Fell>().Select(fell => fell.Fighter));
            Assert.Equal(["other"], struck.OfType<Paid>().Select(paid => paid.Enemy));
        }
        // And one felled by a summon's answer to its blow pays before the next turn.
        {
            var (wolf, biter) = (One("wolf", BattleSide.Party, 5, [Rebuke], summonedBy: "hero"), One("foe", BattleSide.Enemies, 90, [Sword], Boss with { Bounty = new() { Keeps = [Sword] } }));
            wolf.Sheet = wolf.Sheet with { Mana = 1000 };
            battle = New([0, 0.999], Hero(), wolf, biter, Foe("other"));
            (wolf.MaxMana, wolf.Sheet) = (1000, wolf.Sheet with { Mana = 1000 });
            Hurt(biter, 1);
            var bitten = battle.Attack(wolf).Select(one => one is KillCredited credited ? $"{credited.Fighter}'s kill" : one.GetType().Name).ToList();
            Assert.Equal(["Fell", "hero's kill", "Paid", "TurnBegan"], bitten[bitten.IndexOf("Fell")..]);
        }

        // What was called into the battle is worth nothing, and hands nothing out.
        battle = New(hero = Hero(), Foe(summonedBy: "other", traits: new()), Foe("other"));
        Hurt(battle.Find("foe")!, 0);
        Assert.Empty(battle.EndTurn().OfType<Paid>());
        Assert.Equal((0.0, BattleSpoils.None), (hero.Sheet.Experience, battle.Spoils));
    }

    [Fact]
    public void SilverGrowsWithThePartysCoins()
    {
        // Coins add up over the party, the fallen's too; of Treasure Seekers the best one counts.
        (string[] Hero, string[] Friend, double Silver)[] cases =
        [
            ([Coin], [], 138), ([Coin, Coin], [], 156), ([], [Coin], 138), ([Coin], [Coin], 156),
            ([Seeker], [], Seek(1)), ([], [Seeker], Seek(1)), ([Seeker], [Seeker], Seek(1)), ([Coin, Seeker], [Coin], Seek(1.3)),
        ];
        // The Treasure Seeker as the catalogue has it, at its lowest level.
        static double Seek(double coins)
        {
            var amount = Rules.Items.Get(Seeker)!.Effects.OfType<AllMoneyPercent>().Single().Amount;
            Assert.True(amount > 0, "it seeks something");
            return Math.Ceiling(Silver * coins * (1 + amount / 100));
        }
        foreach (var (worn, friends, silver) in cases)
        {
            var (hero, friend) = (Hero(worn), Friend(friends));
            hero.Sheet = hero.Sheet with { Purse = new() { Silver = 60 } };
            var battle = New(hero, friend, Foe());
            Hurt(friend, 0);
            Hurt(battle.Find("foe")!, 0);
            battle.EndTurn();
            Assert.Equal(silver, battle.Spoils.Silver);
            Assert.Equal((60 + silver, 0), (hero.Sheet.Purse.Silver + 100 * hero.Sheet.Purse.Gold, friend.Sheet.Purse.Silver + friend.Sheet.Purse.Gold));
        }
    }

    [Fact]
    public void ADefeatBeatsAVictory()
    {
        // The last foe and the hero have fallen by one deed: lost, as in the old game, but what the foe paid stays, not its loot.
        var (hero, foe) = (Hero(), Foe());
        foe.Sheet = foe.Sheet with { Gear = new() { Items = [Potion] } };
        var battle = New(hero, foe);
        Hurt(foe, 0);
        Hurt(hero, 0);
        var happened = battle.EndTurn();
        Assert.Equal(new BattleEnded(BattleOutcome.Defeat, Exp, Silver), happened[^1]);
        Assert.Equal((BattleOutcome.Defeat, Exp, 20, 1), (battle.Outcome, hero.Sheet.Experience, hero.Sheet.Purse.Silver, hero.Sheet.Purse.Gold));
        Assert.Equal(new BattleSpoils { Experience = Exp, Silver = Silver, Learned = Got }, battle.Spoils);
        Assert.Empty(happened.Where(one => one is WonAlone or WonUnhurt));
        // Nobody is healed and nothing is lost.
        Assert.Equal(0, hero.Sheet.Hp);
    }

    [Fact]
    public void ABattleGoesOnWhileBothSidesStand()
    {
        // An enemy's summon or a thing holds off the victory; a companion the defeat, but neither a summon nor a thing does.
        foreach (var (left, over) in new (Fighter, BattleOutcome?)[]
        {
            (Foe("left", summonedBy: "foe"), null), (Foe("left", traits: new() { Inert = true }), null), (One("left", BattleSide.Party, 5, []), BattleOutcome.Victory),
        })
        {
            var battle = New(Hero(), Foe(), left);
            Hurt(battle.Find("foe")!, 0);
            battle.EndTurn();
            Assert.Equal(over, battle.Outcome);
        }
        foreach (var (left, over) in new (Fighter, BattleOutcome?)[]
        {
            (Friend(), null), (One("left", BattleSide.Party, 5, [], summonedBy: "hero"), BattleOutcome.Defeat), (One("left", BattleSide.Party, 5, [], new() { Inert = true }), BattleOutcome.Defeat),
        })
        {
            var battle = New(Hero(), Foe(), left);
            Hurt(battle.Find("hero")!, 0);
            battle.EndTurn();
            Assert.Equal(over, battle.Outcome);
        }
        // A Phoenix Plume that waits doesn't hold the defeat off.
        var lost = New(Hero(Plume), Foe());
        lost.Find("hero")!.Effects = [For(Deadly, "foe")];
        while (lost.Outcome is null)
            lost.EndTurn();
        Assert.Equal(BattleOutcome.Defeat, lost.Outcome);
    }

    [Fact]
    public void TheLootWaitsUntilItIsTaken()
    {
        var (hero, foe) = (Hero(), Foe());
        foe.Sheet = foe.Sheet with { Gear = new() { Items = [Potion, Potion] } };
        hero.Sheet = hero.Sheet with { Gear = new() { Items = [Sword], Equipment = new() { PrimaryHand = Sword }, Favourites = [Sword] } };
        var battle = New(hero, foe);
        Hurt(foe, 0);
        battle.EndTurn();
        var spoils = battle.Spoils;
        Assert.Equal(new BattleSpoils { Experience = Exp, Silver = Silver, Learned = Got, Loot = [new(Potion, "foe"), new(Potion, "foe")] }, spoils);
        // Not taken it is nobody's; taken it goes to the end of the pack, and changes nothing else.
        Assert.Equal([Sword], hero.Sheet.GearOrEmpty.Items);
        var taken = spoils.Take(hero.Sheet);
        Assert.Equal([Sword, Potion, Potion], taken.GearOrEmpty.Items);
        Assert.Equal(hero.Sheet, taken with { Gear = taken.GearOrEmpty with { Items = [Sword] } });
        // A piece whose data isn't there is kept all the same: the old game lost potions and key items that way (fault 21).
        Assert.Equal([Sword, "no-such-item"], new BattleSpoils { Loot = [new("no-such-item", "foe")] }.Take(hero.Sheet).GearOrEmpty.Items);
        // One without any gear can take it too; nothing taken is nothing changed.
        Assert.Equal([Potion], new BattleSpoils { Loot = [new(Potion, "foe")] }.Take(hero.Sheet with { Gear = null }).GearOrEmpty.Items);
        Assert.Same(hero.Sheet, BattleSpoils.None.Take(hero.Sheet));
        // Two are the same by what is in them.
        Assert.NotEqual(spoils, spoils with { Loot = [new(Potion, "foe"), new(Potion, "other")] });
        Assert.NotEqual(spoils, spoils with { Silver = 1 });
        Assert.NotEqual(spoils, spoils with { Experience = 1 });
        Assert.NotEqual(spoils, spoils with { Learned = new Dictionary<string, double>() });
        Assert.NotEqual(spoils with { Learned = new Dictionary<string, double>() }, spoils);
        Assert.NotEqual(spoils, spoils with { Learned = new Dictionary<string, double> { ["hero"] = 1 } });
        Assert.NotEqual(spoils, spoils with { Learned = new Dictionary<string, double> { ["friend"] = Exp } });
        Assert.Equal(spoils, spoils with { Learned = new Dictionary<string, double>(spoils.Learned) });
        Assert.Equal(spoils.GetHashCode(), (spoils with { Loot = [.. spoils.Loot] }).GetHashCode());
    }

    [Fact]
    public void WhoGetsAwayKeepsWhatWasPaidAndLeavesTheLoot()
    {
        var (hero, foe) = (Hero(), Foe());
        foe.Sheet = foe.Sheet with { Gear = new() { Items = [Potion] } };
        var battle = New([0], hero, foe, Foe("other"));
        Hurt(foe, 0);
        battle.Guard();
        Assert.Equal([new Loot(Potion, "foe")], battle.Spoils.Loot);
        Assert.Equal(new BattleEnded(BattleOutcome.Escaped, Exp, Silver), battle.Run()[^1]);
        Assert.Equal((BattleOutcome.Escaped, Exp, 1), (battle.Outcome, hero.Sheet.Experience, hero.Sheet.Purse.Gold));
        Assert.Equal(new BattleSpoils { Experience = Exp, Silver = Silver, Learned = Got }, battle.Spoils);
        // Whatever stands or lies then: away is away.
        battle = New([0], Hero(), foe = Foe());
        Hurt(foe, 0);
        Assert.Equal(new BattleEnded(BattleOutcome.Escaped, 0, 0), battle.Run()[^1]);
    }

    [Fact]
    public void WithTheBattleAllItDidToAnybodyIsOver()
    {
        var (hero, friend, foe) = (Hero("artifact-banner-of-kings-artifact"), Friend(), Foe());
        friend.Sheet = friend.Sheet with { Gear = new() { Equipment = new() { Armor = Mail }, Items = [Mail] } };
        var battle = New([0], hero, friend, foe, Foe("other"));
        foreach (var fighter in battle.Fighters)
        {
            fighter.Effects = [For(new BattleEffect.AttributePercent(AttributeKeys.Strength, 10))];
            (fighter.Barrier, fighter.Waiting) = (50, new(1, 2, 3));
            fighter.Tally = (fighter.Tally with { Kills = 2 }).WithCharges(Rules.Items.Get(Coin)!, Rules.Items.Get(Coin)!.Effects[0], 3).Mark("bell");
        }
        var armor = battle.ValuesOf(friend).Armor;
        // The battle's maxima may be above their own.
        hero.Sheet = hero.Sheet with { Hp = 77, Mana = 5 };
        var own = friend.Sheet;
        friend.Sheet = friend.Sheet with { Hp = own.Hp + 40, Mana = own.Mana + 30 };
        foe.Sheet = foe.Sheet with { Hp = foe.Sheet.Hp + 40 };
        var theirs = foe.Sheet;
        battle.Run();
        Assert.True(armor > battle.ValuesOf(friend).Armor, "the banner is gone");
        foreach (var fighter in battle.Fighters)
        {
            Assert.Equal((0, 0.0, WaitingLosses.None, 0), (fighter.Effects.Count, fighter.BarrierTotal, fighter.Waiting, fighter.Tally.Charges.Count));
            // What it counted is there to be read.
            Assert.Equal((2, true), (fighter.Tally.Kills, fighter.Tally.Once.Contains("bell")));
        }
        Assert.Equal((77, 5, own, theirs), (hero.Sheet.Hp, hero.Sheet.Mana, friend.Sheet, foe.Sheet));

        // Nothing can be done any more, and nobody is next.
        Assert.Equal((null, 0.0, Refusal.NotItsTurn), (battle.Current, battle.ActionPoints, battle.WhyNotAttack(foe)));
        Assert.Empty(battle.Forecast());
        Assert.Contains("over", Assert.Throws<InvalidOperationException>(() => battle.EndTurn()).Message);
        Assert.Throws<InvalidOperationException>(() => battle.Attack(foe));
        Assert.Throws<InvalidOperationException>(() => battle.Run());
        Assert.Equal(BattleOutcome.Escaped, battle.Copy().Outcome);
    }

    [Fact]
    public void WithTheLastEnemysFallNothingMoreHurtsAnybody()
    {
        // GM5-26: it dies of its poison as its turn starts. In the old game the hero's burn still struck then, and could lose the battle.
        var (hero, foe) = (Hero(), Foe());
        var battle = New(hero, foe);
        hero.Effects = [For(new BattleEffect.Burn(1e6, "fire"))];
        foe.Effects = [For(Deadly, "hero")];
        var happened = battle.EndTurn();
        Assert.Equal((BattleOutcome.Victory, true), (battle.Outcome, hero.Alive));
        Assert.DoesNotContain(happened, one => one is TurnBegan or HpLost { Fighter: "hero" });
        // As long as another stands it goes on.
        (hero, foe) = (Hero(), Foe());
        battle = New(hero, foe, Foe("other", speed: 1));
        hero.Effects = [For(new BattleEffect.Burn(1e6, "fire"))];
        foe.Effects = [For(Deadly, "hero")];
        battle.EndTurn();
        Assert.Equal((BattleOutcome.Defeat, false), (battle.Outcome, hero.Alive));
    }

    [Fact]
    public void ATryOnACopyPaysNobody()
    {
        var (hero, foe) = (Hero(), Foe(traits: new()));
        var battle = New(hero, foe);
        foe.Effects = [For(Deadly, "hero")];
        // The copy wins without a draw: the real one would have one.
        var copy = battle.Copy();
        Assert.Equal(new BattleEnded(BattleOutcome.Victory, 0, 0), copy.EndTurn()[^1]);
        Assert.Equal((null, BattleSpoils.None, 0.0), (battle.Outcome, battle.Spoils, copy.Find("hero")!.Sheet.Experience));
        // The forecast sees the end coming, and after it nobody.
        Assert.Empty(battle.Forecast());
        Assert.Throws<InvalidOperationException>(() => battle.EndTurn());

        // What it brought so far is the copy's as well.
        battle = New(Hero(), foe = Foe(), Foe("other"));
        Hurt(foe, 0);
        battle.EndTurn();
        Assert.Equal((Exp, battle.Spoils), (battle.Copy().Spoils.Experience, battle.Copy().Spoils));
        Assert.NotEmpty(battle.Forecast());
    }

    [Fact]
    public void HowAHeroWonIsTold()
    {
        // Alone: nobody else of their side stands, a summon counts. Unhurt: no HP lost to anything, a burn too, which the old game
        // didn't count. A summon wins neither.
        List<string> Won(Action<Fighter, Fighter, Fighter> before)
        {
            var (hero, friend, wolf, foe) = (Hero(), Friend(), One("wolf", BattleSide.Party, 5, [], summonedBy: "hero"), Foe());
            var battle = New(hero, friend, wolf, foe);
            before(hero, friend, wolf);
            while (battle.Current != hero || hero.Turns < 3)
                battle.EndTurn();
            Hurt(foe, 0);
            return [.. battle.EndTurn().Select(one => one switch { WonAlone alone => $"{alone.Fighter} alone", WonUnhurt unhurt => $"{unhurt.Fighter} unhurt", _ => null }).OfType<string>()];
        }
        Assert.Equal(["hero unhurt", "friend unhurt"], Won((_, _, _) => { }));
        Assert.Equal(["hero unhurt"], Won((_, friend, _) => Hurt(friend, 0)));
        Assert.Equal(["friend unhurt"], Won((hero, _, _) => hero.Effects = [For(new BattleEffect.Burn(1, "fire"), "foe")]));
        Assert.Equal(["hero alone", "hero unhurt"], Won((_, friend, wolf) => { Hurt(friend, 0); Hurt(wolf, 0); }));
        // What is missing from before the battle isn't lost in it.
        Assert.Equal(["hero unhurt", "friend unhurt"], Won((hero, _, _) => Hurt(hero, 9)));
    }

    [Fact]
    public void WhatIsCarriedIsLeftByChance()
    {
        // A weapon, armour or artifact at 40 %, each with a draw; potions, masterworks and Exotics always, without one.
        Assert.Equal([Coin, Potion, QuasarJet, Exotic], LeftBy(Boss, [0.4, 0.3999, 0.4], [Sword, Coin, Mail, Potion, QuasarJet, Exotic]));
        Assert.Equal([Mail], LeftBy(Boss, [0.3999], [Mail]));
        // Never, and without a draw: what its file keeps, what can't drop (a rune), what doesn't drop by itself, what nobody knows.
        Assert.Empty(LeftBy(Boss with { Bounty = new() { Keeps = [Sword, Potion] } }, [], [Sword, Potion, Rune, Seeker, "no-such-item"]));
        // What is forged stays as it was carried, whatever the hero's level.
        Assert.Equal([Sword], LeftBy(Boss, [0], [Sword], One("hero", BattleSide.Party, 60, [], level: 7)));
        // What it carries comes before its ingredients, those before its table, that before a Sparkling one's masterworks.
        var all = Boss with { Sparkling = true, Bounty = new() { SureIngredients = ["ingredient-imp-horn"], Drops = [new(Quill, 50)] } };
        Assert.Equal([Sword, "ingredient-imp-horn", Quill, MasterworkArtifacts.IdAt(Seeker, 40)], LeftBy(all, [0.39, 0.99, 0.49, 0, 0.69, 0.98, 0.9999], [Sword]));
    }

    [Fact]
    public void IngredientsComeByTheirWeights()
    {
        // The old game's own checks (checkIngredientDrops): one try at 25 %, two at 50 % from an elite one, one pick for each.
        IReadOnlyList<IngredientDrop> own = [new("ingredient-glowcap"), new("ingredient-jungle-orchid"), new("ingredient-old-growth-amber")];
        double Weight(string id) => Rules.Items.Get(id)!.Rarity switch { "common" => 10, "uncommon" => 5, "rare" => 2, "epic" => 1, _ => 0.5 };
        var all = own.Sum(one => Weight(one.Item));
        var traits = Boss with { Bounty = new() { Ingredients = own } };
        Assert.Empty(LeftBy(traits, [0.25]));
        Assert.Equal(["ingredient-glowcap"], LeftBy(traits, [0.2499, 0]));
        Assert.Equal(["ingredient-old-growth-amber"], LeftBy(traits, [0, 0.9999]));
        var first = Weight(own[0].Item) / all;
        Assert.Equal(["ingredient-glowcap"], LeftBy(traits, [0, first - 1e-6]));
        Assert.Equal(["ingredient-jungle-orchid"], LeftBy(traits, [0, first + 1e-6]));
        Assert.Equal(["ingredient-glowcap", "ingredient-old-growth-amber"], LeftBy(traits with { Empowered = true }, [0.4999, 0, 0.4999, 0.9999]));
        Assert.Equal(["ingredient-glowcap"], LeftBy(traits with { Empowered = true }, [0.5, 0.4, 0]));
        Assert.Equal(["ingredient-glowcap"], LeftBy(traits with { Sparkling = true }, [0.5, 0.4, 0, 0.99, 0.99]));
        // A seldom one has half its weight.
        var seldom = Boss with { Bounty = new() { Ingredients = [own[0] with { Seldom = true }, new("ingredient-stormcap")] } };
        var share = Weight(own[0].Item) / 2 / (Weight(own[0].Item) / 2 + Weight("ingredient-stormcap"));
        Assert.Equal(["ingredient-glowcap"], LeftBy(seldom, [0, share - 1e-6]));
        Assert.Equal(["ingredient-stormcap"], LeftBy(seldom, [0, share + 1e-6]));
        // By rarity, from common to legendary.
        foreach (var (rarity, weight) in new[] { ("common", 10.0), ("uncommon", 5), ("rare", 2), ("epic", 1), ("legendary", 0.5) })
            if (Rules.Items.Catalogue.Ingredients.FirstOrDefault(one => one.Value.Rarity == rarity).Key is { } id && Rules.Items.Catalogue.Ingredients.First(one => one.Value.Rarity == "common" && one.Key != id).Key is { } common)
            {
                var pair = Boss with { Bounty = new() { Ingredients = [new(id), new(common)] } };
                Assert.Equal([id], LeftBy(pair, [0, weight / (weight + 10) - 1e-6]));
                Assert.Equal([common], LeftBy(pair, [0, weight / (weight + 10) + 1e-6]));
            }
        // On the border it is the next one's.
        Assert.Equal([own[1].Item], LeftBy(Boss with { Bounty = new() { Ingredients = [own[0], own[1] with { Item = own[0].Item }, own[1]] } }, [0, 2 * Weight(own[0].Item) / (2 * Weight(own[0].Item) + Weight(own[1].Item))]));
        // A boss leaves one of its own for certain, each other at 35 %, and none of the usual ones.
        // What nobody knows isn't there to be drawn, sure or not (GM5-150).
        Assert.Equal(["ingredient-imp-horn"], LeftBy(Boss with { Bounty = new() { SureIngredients = ["a-mod-herb", "ingredient-imp-horn"] } }, [0]));
        Assert.Equal([own[0].Item], LeftBy(Boss with { Bounty = new() { SureIngredients = ["a-mod-herb"], Ingredients = [new("a-mod-herb"), own[0]] } }, [0, 0]));
        Assert.Empty(LeftBy(Boss with { Bounty = new() { Ingredients = [new("a-mod-herb")] } }, []));
        var boss = Boss with { Empowered = true, Bounty = new() { Ingredients = own, SureIngredients = ["ingredient-imp-horn", "ingredient-stormfeather"] } };
        Assert.Equal(["ingredient-stormfeather"], LeftBy(boss, [0.5, 0.35]));
        Assert.Equal(["ingredient-imp-horn", "ingredient-stormfeather"], LeftBy(boss, [0.4999, 0.3499]));
    }

    [Fact]
    public void ADropTableIsDrawnInOrder()
    {
        FighterTraits With(params Drop[] drops) => Boss with { Bounty = new() { Drops = drops, Keeps = [Coin] } };
        // Each at its chance, then how many, a draw for one too.
        Assert.Equal([Potion, Potion, Potion, Sword], LeftBy(With(new Drop(Potion, 50, 2, 4), new Drop(Quill, 10), new Drop(Sword, 100)), [0.4999, 0.5, 0.1, 0.99, 0]));
        // What it keeps, what can't drop, what nobody knows, and an Exotic without Limitless: no draw at all.
        var key = Rules.Items.Forge.Tables.Masterworks.First(one => one.Value.Exotic).Key;
        var exotic = Rules.Items.Forge.MasterworkTemplateId(key)!;
        Assert.Empty(LeftBy(With(new Drop(Coin, 100), new Drop(Rune, 100), new Drop("no-such-item", 100), new Drop(exotic, 100)), []));
        // With Limitless on it is found, and Luck helps (GM16 has the rest).
        var limitless = new BattleRules(Rules.Items, Rules.Sheets with { Limitless = true });
        static Fighter Lucky() => One("hero", BattleSide.Party, 60, [], luck: 200);
        Assert.True(ItemRules.IsExoticEquipment(Rules.Items.Get(Assert.Single(LeftBy(With(new Drop(exotic, 10)), [0.1999, 0, .. Enumerable.Repeat(0.1, Draws(0.1, key))], hero: Lucky(), rules: limitless)))));
        Assert.Empty(LeftBy(With(new Drop(exotic, 10)), [0.2], hero: Lucky(), rules: limitless));
        // A masterwork artifact, which nobody leaves that only carries it, comes as of the hero's level.
        Assert.Equal([MasterworkArtifacts.IdAt(Seeker, 7)], LeftBy(With(new Drop(Seeker, 100)), [0.99, 0], hero: One("hero", BattleSide.Party, 60, [], level: 7)));
        // Never fewer than one, nor fewer than the least.
        Assert.Equal([Potion], LeftBy(With(new Drop(Potion, 100, 0, 0)), [0, 0]));
        Assert.Equal(5, LeftBy(With(new Drop(Potion, 100, 5, 1)), [0, 0.99]).Count);
        // Luck, the battle's too, makes a masterwork likelier, 0.05 % a point, and nothing else; bad luck doesn't take away.
        foreach (var (item, luck, bonus, draw, found) in new[]
        {
            (Seeker, 200, 0, 0.1999, true), (Seeker, 200, 0, 0.2, false), (Seeker, 100, 100, 0.1999, true), (Seeker, 100, 100, 0.2, false), (Seeker, 0, 0, 0.1, false), (Seeker, 50, -100, 0.0999, true), (Seeker, 500, -200, 0.0999, true), (Quill, 200, 0, 0.1, false),
        })
        {
            var hero = One("hero", BattleSide.Party, 60, [], luck: luck);
            if (bonus != 0)
                hero.Effects = [For(new BattleEffect.AttributePercent(AttributeKeys.Luck, bonus))];
            Assert.Equal((item, luck, bonus, draw, found ? 1 : 0), (item, luck, bonus, draw, LeftBy(With(new Drop(item, 10)), found ? [draw, 0] : [draw], hero: hero).Count));
        }
        // More than one of a masterwork: each is made by itself.
        var two = LeftBy(With(new Drop("masterwork-stunted-sword", 100, 2, 2)), [0, 0, .. Enumerable.Repeat(0.1, Draws(0.1)), .. Enumerable.Repeat(0.9, Draws(0.9))]);
        Assert.Equal(2, two.Distinct().Count());
        Assert.All(two, id => Assert.True(ItemRules.IsMasterworkEquipment(Rules.Items.Get(id)), $"{id} is a masterwork"));
    }

    // How many draws a masterwork is made with, if all of them are this.
    static int Draws(double draw, string key = "stunted-sword")
    {
        var draws = 0;
        Rules.Items.Forge.GenerateMasterwork(key, 40, () => { draws++; return draw; });
        return draws;
    }

    [Fact]
    public void AnyEnemyMayLeaveAnArtifact()
    {
        // At 1 %, its rarity by the enemy's level as a shop's goods, then one of that rarity; not from a boss nor from a thing.
        List<string> Of(string rarity) => [.. Rules.Items.Catalogue.Artifacts.Where(one => one.Value.Rarity == rarity).Select(one => one.Key)];
        Assert.Empty(LeftBy(new(), [0.01]));
        Assert.Equal([Of("uncommon")[0]], LeftBy(new(), [0.0099, 0, 0]));
        Assert.Equal([Of("legendary")[^1]], LeftBy(new(), [0, 0.9999, 0.9999]));
        // Level 40 is the rares' time: 18, 60, 4 and 1 of 83.
        Assert.Equal([Of("uncommon")[^1]], LeftBy(new(), [0, 18 / 83.0 - 1e-6, 0.9999]));
        Assert.Equal([Of("rare")[0]], LeftBy(new(), [0, 18 / 83.0 + 1e-6, 0]));
        Assert.Equal([Of("epic")[0]], LeftBy(new(), [0, 78 / 83.0 + 1e-6, 0]));
        Assert.Equal([Of("legendary")[0]], LeftBy(new(), [0, 82 / 83.0 + 1e-6, 0]));
        // By the enemy's level, not the hero's.
        Assert.Equal([Of("legendary")[0]], LeftBy(new(), [0, 0.5, 0], level: 95));
        Assert.Empty(LeftBy(new() { Boss = true }, []));
        Assert.Empty(LeftBy(new() { Inert = true }, []));

        // Another game's artifacts: a rarity that has none that drops isn't chosen, and one that never drops isn't found.
        using var folder = new ScratchFolder();
        Directory.CreateDirectory(folder["data/items/artifacts"]);
        BattleRules With(params (string Id, ItemArtifact Artifact)[] artifacts)
        {
            foreach (var (id, artifact) in artifacts)
                File.WriteAllText(folder[$"data/items/artifacts/{id}.json"], RecordSerializer.ToJson(typeof(ItemArtifact), artifact));
            using var data = new VirtualFileSystem([Mount.Folder(folder.Root)]);
            return new(new ItemRules(ItemCatalogue.Load(data), Rules.Items.Forge), Rules.Sheets);
        }
        var bound = With(("artifact-bound", new() { Name = "Bound", Rarity = "rare", Droppable = false }));
        Assert.Empty(LeftBy(new(), [0], ["artifact-bound"], rules: bound));
        var both = With(("artifact-crown", new() { Name = "Crown", Rarity = "legendary" }));
        Assert.Equal(["artifact-crown"], LeftBy(new(), [0, 0, 0.99], rules: both));
        Assert.Equal(["artifact-crown"], LeftBy(new(), [0, 0.99, 0], rules: both));
    }

    [Fact]
    public void ASparklingEnemyMayLeaveMasterworks()
    {
        // Two tries, 70 and 5 %, Luck in both; then what, any masterwork but the Exotics, two of them five times as likely.
        var sparkling = Boss with { Sparkling = true };
        Assert.Empty(LeftBy(sparkling, [0.7, 0.05]));
        var forge = Rules.Items.Forge;
        var artifacts = Rules.Items.Catalogue.Artifacts.Where(one => one.Value.Rarity == "masterwork").Select(one => one.Key).ToList();
        var pieces = forge.Tables.Masterworks.Count(one => !one.Value.Exotic);
        double all = pieces + artifacts.Count + 8;
        // The artifacts come last, and need no draws to be made.
        Assert.Equal([MasterworkArtifacts.IdAt(artifacts[^1], 40)], LeftBy(sparkling, [0.6999, 0.05, 0.9999]));
        Assert.Equal([MasterworkArtifacts.IdAt(Seeker, 40), MasterworkArtifacts.IdAt(artifacts[0], 40)],
            LeftBy(sparkling, [0.6999, 0.0499, (pieces + 4 + artifacts.IndexOf(Seeker) + 4.999) / all, (pieces + 4 + 1e-6) / all]));
        Assert.Equal(artifacts.Count - 1, artifacts.IndexOf(Seeker));
        const string moneyshot = "moneyshot";
        var before = forge.Tables.Masterworks.Where(one => !one.Value.Exotic).TakeWhile(one => one.Key != moneyshot).Count();
        foreach (var (within, found) in new[] { (0.001, true), (4.999, true), (5.001, false) })
        {
            var at = (before + within) / all;
            var key = found ? moneyshot : forge.Tables.Masterworks.Where(one => !one.Value.Exotic).ElementAt(before + 1).Key;
            var id = Assert.Single(LeftBy(sparkling, [0, 0.9, at, .. Enumerable.Repeat(0.1, Draws(0.1, key))]));
            Assert.Equal(found, id.Contains(moneyshot));
        }
        // 200 Luck add 10 %.
        var lucky = One("hero", BattleSide.Party, 60, [], luck: 200);
        Assert.Equal(2, LeftBy(sparkling, [0.7999, 0.1499, 0.9999, 0.9999], hero: lucky).Count);
        // One that is forged is made after both are chosen, as of the hero's level.
        List<double> draws = [0.6999, 0.0499, 0, 0.9999];
        var made = Draws(0.1, forge.Tables.Masterworks.First(one => !one.Value.Exotic).Key);
        Assert.True(made > 0, "it is made by chance");
        var left = LeftBy(sparkling, [.. draws, .. Enumerable.Repeat(0.1, made)]);
        Assert.Equal((2, true), (left.Count, ItemRules.IsMasterworkEquipment(Rules.Items.Get(left[0]))));
        Assert.Contains("-40-", left[0]);
        Assert.Equal(MasterworkArtifacts.IdAt(Seeker, 40), left[1]);
    }

    [Fact]
    public void EveryKindHasItsOwnDrops()
    {
        static string Of(string? race, bool vampire = false, bool unique = false, bool inert = false, params Drop[] own) =>
            string.Join(", ", new Bounty { Drops = own }.OfKind(race, vampire, unique, inert).Drops.Select(drop => $"{drop.Item} {drop.Chance}"));
        const string shadow = "key-item-shadow-crystal 0.05", sword = "masterwork-stunted-sword 5", noble = "masterwork-noble-hero 1", coat = "masterwork-hexbane-coat 1", blood = "key-item-blood-crystal 1";
        Assert.Equal(shadow, Of("human"));
        Assert.Equal(shadow, Of(null, unique: true));
        Assert.Equal("", Of("human", inert: true));
        Assert.Equal($"{sword}, {shadow}", Of("goblin", unique: true));
        Assert.Equal($"{noble}, {coat}, {shadow}", Of("demon"));
        Assert.Equal($"{noble}, {coat}, {shadow}", Of("devil"));
        Assert.Equal(shadow, Of("devil", unique: true));
        Assert.Equal(noble, Of("demon", inert: true));
        Assert.Equal($"{coat}, {shadow}", Of("undead"));
        Assert.Equal(shadow, Of("undead", unique: true));
        Assert.Equal($"{blood}, {shadow}", Of("human", vampire: true));
        // What the file names itself stays as it is, but for a goblin's sword; its own come first.
        Assert.Equal($"{Potion} 9, key-item-blood-crystal 30, {shadow}", Of("human", vampire: true, own: [new(Potion, 9), new("key-item-blood-crystal", 30)]));
        Assert.Equal($"{sword}, {Potion} 9, {shadow}", Of("goblin", own: [new("masterwork-stunted-sword", 50, 2, 3), new(Potion, 9)]));
        Assert.Equal("masterwork-stunted-sword 50, key-item-shadow-crystal 0.05", Of("human", own: new Drop("masterwork-stunted-sword", 50)));
    }
}
