using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>Whom a fighter can choose and who steps in between, by hand (GM5 step A8): a summoner behind its summon, a duel, a taunt, a sworn guard and one by chance.</summary>
public class BattleGuardsTests
{
    static readonly Effect Unseen = new UntargetableWhileOwnSummonAlive();
    static string Choices(Battle battle, Fighter fighter) => string.Join(' ', battle.OpponentsOf(fighter).Select(other => other.Id));

    // Who is struck as the hero attacks the first foe.
    static string Struck(double[] draws, params Fighter[] foes)
    {
        var hero = Hero();
        var table = Begun([hero, .. foes]);
        return Struck(table, foes[0], draws);
    }

    static string Struck(ClassTable table, Fighter target, params double[] draws) => table.Do(battle => battle.Attack(target), draws).OfType<StrikeLanded>().Single().Target;

    [Fact]
    public void ASummonerCantBeChosenWhileOneOfItsOwnStands()
    {
        var (hero, foe, thrall, other) = (Hero(), Foe(Kit(Unseen)), Foe(id: "thrall", summonedBy: "foe"), Foe(Kit(Unseen), "other"));
        var table = Begun(hero, foe, thrall, other);
        Assert.Equal(("thrall other", Refusal.NoTarget, null), (Choices(table.Battle, hero), table.Battle.WhyNotAttack(foe), table.Battle.WhyNotAttack(thrall)));
        Hurt(thrall, 0);
        Assert.Equal("foe other", Choices(table.Battle, hero));
    }

    [Fact]
    public void ADuelIsForTwo()
    {
        var hero = Hero(Skills(Does(Target(new DuelLock(), 2))));
        var (friend, foe, other) = (Friend(speed: 59), Foe(speed: 58), Foe(id: "other", speed: 57));
        var table = Begun(hero, friend, foe, other);
        table.Use(foe);
        string All() => string.Join(", ", new[] { hero, friend, foe, other }.Select(one => Choices(table.Battle, one)));
        Assert.Equal("foe, other, hero, friend", All());
        Assert.Equal((new BattleEffect.Duel("foe"), new BattleEffect.Duel("hero")), (Assert.Single(hero.Effects).Effect, Assert.Single(foe.Effects).Effect));
        // Two whole turns of each.
        table.UntilTurnOf(hero);
        Assert.Equal("foe, other, hero, friend", All());
        table.UntilTurnOf(hero);
        table.UntilTurnOf(hero);
        Assert.Equal("foe other, foe other, hero friend, hero friend", All());
        // Whoever fell frees the other.
        table.Use(foe);
        Hurt(foe, 0);
        Assert.Equal("other", Choices(table.Battle, hero));
    }

    [Fact]
    public void ANewDuelEndsTheOldOne()
    {
        var hero = Hero(Skills(Does(Target(new DuelLock(), 9))));
        var (foe, other) = (Foe(), Foe(id: "other"));
        var table = Begun(hero, foe, other);
        table.Use(foe);
        // As if it could choose somebody else.
        foe.Effects = [];
        Assert.Equal("foe other", Choices(table.Battle, hero));
        table.Use(other);
        Assert.Equal((new BattleEffect.Duel("other"), "other"), (Assert.Single(hero.Effects).Effect, Choices(table.Battle, hero)));
    }

    [Fact]
    public void ATauntDrawsBlowsAndSkills()
    {
        var taunt = Kit(new TauntChance { Amount = 40 }, new TauntChance { Amount = 75 });
        // One draw, by the best chance; whoever is meant doesn't draw for itself.
        Assert.Equal(("taunter", "foe"), (Struck([0.74, .. Lands], Foe(), Foe(taunt, "taunter")), Struck([0.76, .. Lands], Foe(), Foe(taunt, "taunter"))));
        Assert.Equal("taunter", Struck(Lands, Foe(taunt, "taunter"), Foe()));
        // Of several the best armoured one's.
        var armoured = new ClassKit { Passives = [.. taunt.Passives, .. Kit(new ArmorFlat { Amount = 50 }).Passives] };
        Assert.Equal("wall", Struck([0, .. Lands], Foe(), Foe(taunt, "taunter"), Foe(armoured, "wall")));
        // A skill's pick is drawn too, one for its race only if the taunter is of it.
        foreach (var (race, struck) in new[] { ("wolf", "taunter"), ("bear", "foe") })
        {
            var hero = Hero(Skills(Does(Target(new StatPercent { Target = "mind", Amount = -10 }, 2)) with { TargetRaces = ["wolf"] }));
            var (foe, taunter) = (Foe(race: "wolf"), Foe(taunt, "taunter", race));
            var happened = Begun(hero, foe, taunter).Use(foe, 0);
            Assert.Equal(struck, happened.OfType<SkillUsed>().Single().Target);
            Assert.Equal(struck, new[] { foe, taunter }.Single(one => one.Effects.Count > 0).Id);
        }
    }

    [Fact]
    public void AHelperIsNobodysToTaunt()
    {
        // What one does for its own side nobody draws.
        var hero = Hero(Skills(Does(To(AppliedEffect.FriendlyTarget, new StatPercent { Target = "mind", Amount = 10 }, 2))));
        var friend = Friend();
        Begun(hero, friend, Friend(Kit(new TauntChance { Amount = 100 }), "taunter"), Foe(Kit(new TauntChance { Amount = 100 }))).Use(friend);
        Assert.Single(friend.Effects);
    }

    [Fact]
    public void WhoIsSwornTakesTheBlowsMeantForAnother()
    {
        var guard = Hero(Skills(Does(To(AppliedEffect.FriendlyTarget, new GuardAlly(), 2))));
        var (friend, second, foe) = (Friend(), Friend(Skills(Does(To(AppliedEffect.FriendlyTarget, new GuardAlly(), 9))), "second", speed: 59), Foe(speed: 58));
        var table = Begun(guard, friend, second, foe);
        Assert.Equal(Refusal.NoTarget, table.Battle.WhyNotUseSkill("test:skill", guard));
        table.Use(friend);
        table.UntilTurnOf(foe);
        var happened = table.Do(battle => battle.Attack(friend), Lands);
        Assert.Equal(new SteppedIn("hero", "friend", "foe", new(CauseKind.Effect, "test:skill:ward", "Skill")), happened.OfType<SteppedIn>().Single());
        Assert.Equal("hero", happened.OfType<StrikeLanded>().Single().Target);
        // A blow at the guard itself is its own, and one at a third the third's.
        Assert.Equal(("hero", "second"), (Struck(table, guard, Lands), Struck(table, second, Lands)));
        // Another takes over; a guard who has fallen guards nobody.
        table.UntilTurnOf(second);
        table.Use(friend);
        table.UntilTurnOf(foe);
        Assert.Equal((1, "second"), (friend.Effects.Count, Struck(table, friend, Lands)));
        Hurt(second, 0);
        Assert.Equal("friend", Struck(table, friend, Lands));
        // Nor one the attacker can't choose.
        friend.Effects = [new("test:skill:ward", "Skill", new BattleEffect.Guarded()) { By = "hero", Ends = 99 }];
        table.UntilTurnOf(foe);
        foe.Effects = [For(99, new BattleEffect.Duel("friend"))];
        friend.Effects = [.. friend.Effects, For(99, new BattleEffect.Duel("foe"))];
        Assert.Equal("friend", Struck(table, friend, Lands));
    }

    [Fact]
    public void SomebodyStepsInByChance()
    {
        static ClassKit Guards(double chance, double armor = 0) => Kit(new InterceptAllyAttackChance { Amount = chance }, new ArmorFlat { Amount = armor });
        Assert.Equal(("guard", "foe"), (Struck([0.29, .. Lands], Foe(), Foe(Guards(30), "guard")), Struck([0.31, .. Lands], Foe(), Foe(Guards(30), "guard"))));
        // The best chance has the only draw; of equals the best armoured.
        Assert.Equal("better", Struck([0.49, .. Lands], Foe(), Foe(Guards(30, 90), "guard"), Foe(Guards(50), "better")));
        Assert.Equal("wall", Struck([0.29, .. Lands], Foe(), Foe(Guards(30), "guard"), Foe(Guards(30, 90), "wall")));
        // Nobody for itself, and no draw for a chance of nothing.
        Assert.Equal("guard", Struck(Lands, Foe(Guards(30), "guard"), Foe()));
        Assert.Equal("foe", Struck(Lands, Foe(), Foe(Guards(0), "guard")));
        // A skill's pick no guard takes.
        var hero = Hero(Skills(Does(Target(new StatPercent { Target = "mind", Amount = -10 }, 2))));
        var foe = Foe();
        Begun(hero, foe, Foe(Guards(100), "guard")).Use(foe);
        Assert.Single(foe.Effects);
    }

    /// <summary>One who only guards whoever called it, and against some attacks alone (the Greater Earth Spirit).</summary>
    [Fact]
    public void SomebodyStepsInForItsSummonerAlone()
    {
        static ClassKit Guards(bool summoner, params string[] kinds) => Kit(new InterceptAllyAttackChance { Amount = 100, AttackKinds = kinds, OnlySummoner = summoner });
        // Whoever called it, nobody else, nor one that nobody called. Nothing is drawn where nobody could.
        double[] steps = [0, .. Lands];
        Assert.Equal("spirit", Struck(steps, Foe(), Foe(Guards(true), "spirit", summonedBy: "foe")));
        Assert.Equal("foe", Struck(Lands, Foe(), Foe(id: "other"), Foe(Guards(true), "spirit", summonedBy: "other")));
        Assert.Equal("foe", Struck(Lands, Foe(), Foe(Guards(true), "spirit")));
        Assert.Equal("spirit", Struck(steps, Foe(), Foe(id: "other"), Foe(Guards(false), "spirit", summonedBy: "other")));
        // Against the kinds it says: a sword's blow is melee, a bow's shot ranged, and so is a skill's sweep.
        foreach (var (kinds, melee, ranged) in new[] { (new[] { "melee", "ranged" }, true, true), (["melee"], true, false), (["ranged"], false, true), (["spell"], false, false) })
        {
            foreach (var (weapon, guards) in new[] { (Sword, melee), (Bow, ranged) })
            {
                Fighter Armed(ClassKit? kit = null) => Hero(kit, new() { PrimaryHand = weapon });
                var (foe, draws, struck) = (Foe(), guards ? steps : Lands, guards ? "guard" : "foe");
                Assert.Equal(struck, Struck(Begun(Armed(), foe, Foe(Guards(false, kinds), "guard")), foe, draws));
                var swept = Begun(Armed(Skills(Does(To(AppliedEffect.AllEnemies, new WeaponStrike())))), Foe(), Foe(Guards(false, kinds), "guard")).Use(null, [.. draws, .. Lands]);
                Assert.Equal([struck, "guard"], swept.OfType<StrikeLanded>().Select(landed => landed.Target));
            }
        }
    }

    [Fact]
    public void WhoCantBeChosenSplashesNobody()
    {
        // In a duel all enemies are the one.
        var hero = Hero(Skills(Does(To(AppliedEffect.AllEnemies, new StatPercent { Target = "mind", Amount = -10 }, 2))));
        var (foe, other) = (Foe(), Foe(id: "other"));
        var table = Begun(hero, foe, other);
        hero.Effects = [For(9, new BattleEffect.Duel("foe"))];
        foe.Effects = [For(9, new BattleEffect.Duel("hero"))];
        table.Use();
        Assert.Equal((2, 0), (foe.Effects.Count, other.Effects.Count));
        // Nor does what is thrown reach the others.
        const string vial = "consumable-toxic-vial", bomb = "consumable-plague-bomb";
        var thrower = Carrying(Hero(), vial, bomb);
        (foe, other) = (Foe(), Foe(id: "other"));
        table = Begun(thrower, foe, other);
        thrower.Effects = [For(9, new BattleEffect.Duel("foe"))];
        foe.Effects = [For(9, new BattleEffect.Duel("hero"))];
        Assert.Equal((null, Refusal.NoTarget), (table.Battle.WhyNotUse(vial, foe), table.Battle.WhyNotUse(vial, other)));
        table.Do(battle => battle.Use(bomb), 0);
        Assert.Equal((3, 0), (foe.Effects.Count, other.Effects.Count));
    }
}
