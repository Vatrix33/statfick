using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// A skill that ends before its time, by hand: stopped by its user (GM5-62), and what it has put on others as its user falls (GM5-61, the
/// kind World Saver needs). How one runs out is <see cref="BattleSkillsTests"/>'.
/// </summary>
public class BattleSkillEndsTests
{
    static readonly Effect Stronger = new StatPercent { Target = "strength", Amount = 10 }, Shield = new IncomingAttackDamagePercent { Amount = -35 };
    static readonly Cause Skill = new(CauseKind.Class, "test:skill", "Skill");

    static bool Running(Fighter fighter, string skill = "test:skill") => fighter.Classes.Of(skill).Running;

    // ---------- Stopped by hand ----------

    [Fact]
    public void ARunningSkillIsStoppedForNothing()
    {
        var hero = Hero(Skills(Runs(0, 5, new OutgoingAttackDamagePercent { Amount = 50 }) with { ActionPoints = 2, ManaPercent = 10, HpPercent = 10 }, Runs(0, 5, Stronger) with { Id = "test:other" }));
        var foe = Foe();
        var table = Begun(hero, foe);
        table.Do(battle => battle.UseSkill("test:other"));
        var power = Power(table.Battle, hero);
        table.Use();
        Assert.Equal(Math.Floor(power * 1.5), table.Blow(foe));
        while (table.Battle.WhyNotAttack(foe) is null)
            table.Blow(foe);
        // Too little is left of the turn for a blow, and nothing is taken.
        Assert.Equal(Refusal.TooFewActionPoints, table.Battle.WhyNotAttack(foe));
        var before = (table.Battle.ActionPoints, hero.Sheet, table.Battle.Current, hero.Turns);
        Assert.Null(table.Battle.WhyNotStopSkill("test:skill"));
        Assert.Equal([new SkillStopped("hero", Skill), new SkillEnded("hero", Skill)], table.Do(battle => battle.StopSkill("test:skill")));
        Assert.Equal(before, (table.Battle.ActionPoints, hero.Sheet, table.Battle.Current, hero.Turns));
        Assert.Equal((false, true), (Running(hero), Running(hero, "test:other")));
        // It is over at once, and it doesn't end a second time.
        Assert.DoesNotContain(table.UntilTurnOf(hero), happened => happened is SkillEnded { Skill.Id: "test:skill" });
        Assert.Equal(power, table.Blow(foe));
    }

    [Fact]
    public void WhyOneCantBeStopped()
    {
        void Refused(ClassTable table, Refusal why, string skill = "test:skill")
        {
            var before = table.Battle.Fighters.Select(fighter => (fighter.Sheet, fighter.Classes, fighter.Effects)).ToList();
            Assert.Equal(why, table.Battle.WhyNotStopSkill(skill));
            Assert.Throws<InvalidOperationException>(() => table.Battle.StopSkill(skill));
            Assert.Equal(before, table.Battle.Fighters.Select(fighter => (fighter.Sheet, fighter.Classes, fighter.Effects)));
        }
        var hero = Hero(Skills(Runs(0, 2, Stronger)), new() { PrimaryHand = "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred" });
        var foe = Foe(worn: new() { PrimaryHand = Sword });
        var table = new ClassTable(hero, foe);
        // Nobody's turn yet.
        Refused(table, Refusal.NotItsTurn);
        table.Begin();
        Refused(table, Refusal.SkillRunsNot);
        Refused(table, Refusal.NotItsSkill, "test:other");
        table.Use();
        Assert.Null(table.Battle.WhyNotStopSkill("test:skill"));
        // Only its user's own turn is the time for it.
        table.UntilTurnOf(foe);
        Assert.True(Running(hero));
        Refused(table, Refusal.NotItsSkill);
        table.Do(battle => battle.Attack(hero), Lands);
        Assert.NotNull(table.Battle.Waiting);
        Refused(table, Refusal.AnswerFirst);
        table.Do(battle => battle.Answer(false));
        table.UntilTurnOf(hero);
        table.UntilTurnOf(hero);
        // It has run out.
        Refused(table, Refusal.SkillRunsNot);
    }

    [Fact]
    public void OneThatForbidsEverythingCanBeStopped()
    {
        var hero = Hero(Skills(Runs(0, 5, new ActionRestriction())));
        var table = Begun(hero, Foe());
        table.Use();
        Assert.Equal((Refusal.Forbidden, null), (table.Battle.WhyNotGuard, table.Battle.WhyNotStopSkill("test:skill")));
        table.Do(battle => battle.StopSkill("test:skill"));
        Assert.Null(table.Battle.WhyNotGuard);
    }

    [Fact]
    public void WhatComesAsItEndsComesThen()
    {
        ClassTrigger Ends(EffectCondition? when = null) => new() { When = ClassTrigger.End, While = when, Effects = [Self(new SetResources { Hp = 7, Mana = 5 }), Self(Stronger, 5)] };
        foreach (var (skill, comes) in new[]
        {
            (Runs(0, 5, Stronger) with { Triggers = [Ends()] }, true),
            (Runs(5, 0, Stronger) with { Triggers = [Ends()] }, true),
            (Runs(0, 5, Stronger) with { Triggers = [Ends(new() { WeaponType = "ranged" })] }, false),
            // One that would hold for the whole battle, and one that waits for damage but not for ever.
            (Runs(0, 0, Stronger) with { Triggers = [Ends()] }, true),
            (Runs(0, 3, new NextDamageUnreducible()) with { Triggers = [Ends()] }, true),
            (Runs(3, 0, new NextDamageUnreducible()) with { Triggers = [Ends()] }, true),
        })
        {
            var hero = Hero(Skills(skill));
            var table = Begun(hero, Foe());
            table.Use();
            var happened = table.Do(battle => battle.StopSkill("test:skill"));
            Assert.Equal([typeof(SkillStopped), typeof(SkillEnded)], happened.Take(2).Select(one => one.GetType()));
            Assert.Equal((comes, comes ? 1 : 0), (hero.Sheet is { Hp: 7, Mana: 5 }, hero.Effects.Count));
        }
    }

    /// <summary>World Saver's shield is what the blow it waited for brings: stopping it by hand doesn't.</summary>
    [Fact]
    public void WhatOnlyABlowBringsDoesntComeByHand()
    {
        foreach (var waits in new Effect[] { new NextDamageUnreducible(), new NextDamageOverload { Amount = 100 } })
            foreach (var stopped in new[] { true, false })
            {
                var hero = Hero(Skills(Runs(0, 0, waits) with { Triggers = [new() { When = ClassTrigger.End, Effects = [To(AppliedEffect.AllAllies, Shield, 4)] }] }));
                var (friend, foe) = (Friend(), Foe());
                var table = Begun(hero, friend, foe);
                table.Use();
                if (stopped)
                    table.Do(battle => battle.StopSkill("test:skill"));
                table.Blow(foe);
                table.UntilTurnOf(foe);
                table.Blow(hero);
                // Either blow may be the one: whichever, it is over, and the shield is there if nobody stopped it.
                Assert.False(Running(hero));
                Assert.Equal(stopped ? (0, 0) : (1, 1), (hero.Effects.Count, friend.Effects.Count));
            }
    }

    [Fact]
    public void AStoppedOneWasUsed()
    {
        Refusal? Again(ClassSkill skill, bool next = false)
        {
            var hero = Hero(Skills(skill));
            var table = Begun(hero, Foe());
            table.Use();
            table.Do(battle => battle.StopSkill("test:skill"));
            if (next)
                table.UntilTurnOf(hero);
            return table.Battle.WhyNotUseSkill("test:skill");
        }
        var skill = Runs(0, 5, Stronger);
        Assert.Null(Again(skill));
        Assert.Equal((Refusal.SkillUsedUp, null), (Again(skill with { OncePerTurn = true }), Again(skill with { OncePerTurn = true }, next: true)));
        Assert.Equal((Refusal.SkillUsedUp, null), (Again(skill with { UsesPerBattle = 1 }, next: true), Again(skill with { UsesPerBattle = 2 })));
        Assert.Equal(Refusal.SkillUsedUp, Again(skill with { RestDays = 1 }, next: true));
    }

    [Fact]
    public void WhatItPutOnSomebodyStaysItsTime()
    {
        var hero = Hero(Skills(Runs(0, 5, Stronger) with { EndsWithUser = true, Triggers = [new() { When = ClassTrigger.Use, Effects = [To(AppliedEffect.AllAllies, Shield, 2)] }] }));
        var friend = Friend();
        var table = Begun(hero, friend, Foe());
        table.Use();
        table.Do(battle => battle.StopSkill("test:skill"));
        Assert.Equal((1, 1), (hero.Effects.Count, friend.Effects.Count));
        table.UntilTurnOf(hero);
        table.UntilTurnOf(hero);
        Assert.Empty(hero.Effects);
    }

    [Fact]
    public void StoppingIsNothingToForetell()
    {
        var foe = Foe(Skills(Does(Target(new PredictAction { DefensePercent = 50, Turns = 2, WrongDefensePercent = 10 }))), speed: 70);
        var hero = Hero(Skills(Runs(0, 5, Stronger)));
        var table = Begun(foe, hero);
        table.UntilTurnOf(hero);
        table.Use();
        table.UntilTurnOf(foe);
        table.Do(battle => battle.UseSkill("test:skill", hero, Battle.Defend));
        table.UntilTurnOf(hero);
        Assert.DoesNotContain(table.Do(battle => battle.StopSkill("test:skill")), happened => happened is ForetellingTold);
        Assert.True(Assert.Single(table.Do(battle => battle.Guard()).OfType<ForetellingTold>()).Right);
    }

    // ---------- Its user falls ----------

    // A shield, a boon for the others and a poison, which has a key of its own beside the skill's.
    static ClassSkill Shielding(bool ends) =>
        Does(To(AppliedEffect.AllAllies, Shield, 9), To(AppliedEffect.AllEnemies, Stronger, 9), To(AppliedEffect.AllEnemies, new ClassPoison { Amount = 1 }, 9)) with { EndsWithUser = ends };

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatItPutOnOthersEndsAsItsUserFalls(bool ends)
    {
        var hero = Hero(Skills(Shielding(ends), Shielding(!ends) with { Id = "test:skill-2" }));
        var (friend, foe, second) = (Friend(), Foe(), Foe(id: "second", speed: 35));
        var table = Begun(hero, friend, foe, second);
        table.Use();
        table.Do(battle => battle.UseSkill("test:skill-2"));
        table.UntilTurnOf(foe);
        Assert.Equal([2, 4, 4], new[] { friend, foe, second }.Select(fighter => fighter.Effects.Count));
        Hurt(hero, 1);
        var happened = table.Do(battle => battle.Attack(hero), Lands).ToList();
        // One skill's, whose id begins like the other's; told of those who stand, after the fall.
        var (gone, stays) = ends ? ("test:skill", "test:skill-2") : ("test:skill-2", "test:skill");
        Assert.Equal([stays], friend.Effects.Select(timed => timed.Key));
        Assert.All(new[] { foe, second }, fighter => Assert.Equal([stays, $"{stays}:poison"], fighter.Effects.Select(timed => timed.Key)));
        Assert.Equal([("friend", gone), ("foe", gone), ("foe", $"{gone}:poison"), ("second", gone), ("second", $"{gone}:poison")], happened.OfType<EffectEnded>().Select(ended => (ended.Fighter, ended.Effect.Key)));
        Assert.True(happened.FindIndex(one => one is Fell) < happened.FindIndex(one => one is EffectEnded));
    }

    [Fact]
    public void OnlyWhatTheFallenPutOnThemEnds()
    {
        var hero = Hero(Skills(Does(To(AppliedEffect.FriendlyTarget, Shield, 9)) with { EndsWithUser = true }));
        var friend = Friend(Skills(Does(To(AppliedEffect.FriendlyTarget, Shield, 9)) with { EndsWithUser = true }), speed: 50);
        var (third, foe) = (Friend(id: "third"), Foe());
        var table = Begun(hero, friend, third, foe);
        table.Use(friend);
        table.UntilTurnOf(friend);
        table.Use(third);
        table.UntilTurnOf(foe);
        Hurt(hero, 1);
        table.Do(battle => battle.Attack(hero), Lands);
        Assert.Equal((0, 1), (friend.Effects.Count, third.Effects.Count));
    }

    /// <summary>A skill whose last turn is over as its user falls ends without a word, as an effect does (GM5-7), and nothing comes of it.</summary>
    [Fact]
    public void WhatRunsOutAsItsUserFallsIsNotToldOf()
    {
        var hero = Hero(Skills(Runs(0, 1, Stronger) with { Triggers = [new() { When = ClassTrigger.End, Effects = [Self(Stronger, 5)] }] }));
        var table = Begun(hero, Friend(), Foe());
        table.Use();
        hero.Effects = [For(9, new BattleEffect.Poison(1e6))];
        var happened = new List<BattleEvent>();
        while (hero.Alive)
            happened.AddRange(table.Do(battle => battle.EndTurn()));
        Assert.Equal((2, false, 1), (hero.Turns, Running(hero), hero.Effects.Count));
        Assert.Contains(happened, one => one is Fell);
        Assert.DoesNotContain(happened, one => one is SkillEnded);
    }

    [Fact]
    public void WhoGoesHomeTakesItAlong()
    {
        foreach (var ends in new[] { true, false })
        {
            var hero = Hero();
            var guest = One("guest", BattleSide.Party, 50, Skills(Shielding(ends)), summonedBy: "hero", traits: new() { StaysTurns = 1 });
            var foe = Foe();
            var table = Begun(hero, guest, foe);
            table.UntilTurnOf(guest);
            table.Use();
            Assert.Equal((1, 2), (hero.Effects.Count, foe.Effects.Count));
            var happened = new List<BattleEvent>();
            while (guest.Alive)
                happened.AddRange(table.Do(battle => battle.EndTurn()));
            Assert.Contains(new WentHome("guest"), happened);
            Assert.Equal(ends ? (0, 0) : (1, 2), (hero.Effects.Count, foe.Effects.Count));
        }
    }
}
