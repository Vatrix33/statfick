using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// What a battle does with classes the records' checks refuse (GM5 step A8; <see cref="ClassRecordTests"/> has the checks): a mod's data may
/// come here unchecked, and its fault never stops the game (GM6-38). What can't be is passed over.
/// </summary>
public class BattleClassFaultsTests
{
    static ClassKit While(EffectCondition condition, params Effect[] effects) =>
        new() { Passives = [new() { Id = "test:passive", Name = "Passive", Effects = [.. effects.Select(effect => new StandingEffect { Effect = effect, While = condition })] }] };

    static string Choices(Battle battle, Fighter fighter) => string.Join(' ', battle.OpponentsOf(fighter).Select(other => other.Id));

    [Fact]
    public void WhoHidesOnlyFromAFewNeverHides()
    {
        var hides = While(new() { EnemiesAtMost = 5 }, new UntargetableWhileOwnSummonAlive());
        // On one side alone it could still be answered; on both each would ask the other for ever.
        var (hero, foe) = (Hero(hides), Foe());
        var table = Begun(hero, Friend(summonedBy: "hero"), foe);
        Assert.Equal("hero friend", Choices(table.Battle, foe));
        (hero, foe) = (Hero(hides), Foe(hides));
        table = Begun(hero, Friend(summonedBy: "hero"), foe, Foe(id: "thrall", summonedBy: "foe"));
        Assert.Equal(("foe thrall", "hero friend"), (Choices(table.Battle, hero), Choices(table.Battle, foe)));
        Assert.True(table.Blow(foe) > 0);
    }

    [Fact]
    public void ClawsThatAskForThemselvesNeverGrow()
    {
        const string claws = "beast-claws";
        Assert.NotNull(Rules.Items.NaturalWeapon(claws, 40));
        string Holds(ClassKit kit, ClassKit? foes = null)
        {
            var hero = Hero(kit, new());
            var table = Begun(hero, Friend(summonedBy: "hero"), Foe(foes ?? kit), Foe(id: "thrall", summonedBy: "foe"));
            return table.Battle.LoadoutOf(hero).Primary.Name;
        }
        var bare = Holds(ClassKit.None);
        Assert.NotEqual(bare, Holds(While(new() { EnemiesAtLeast = 1 }, new NaturalWeapon { Weapon = claws })));
        // How many it can fight is asked of who hides, and that of what they hold.
        Assert.Equal(bare, Holds(While(new() { EnemiesAtMost = 5 }, new NaturalWeapon { Weapon = claws }), ClassKit.None));
        var circle = new ClassKit
        {
            Passives = [.. While(new() { EnemiesAtMost = 5 }, new NaturalWeapon { Weapon = claws }).Passives, .. While(new() { WeaponType = "melee" }, new UntargetableWhileOwnSummonAlive()).Passives],
        };
        Assert.Equal(bare, Holds(circle));
        Assert.Equal(bare, Holds(While(new() { WeaponType = "melee" }, new NaturalWeapon { Weapon = claws })));
    }

    [Fact]
    public void WhatStandsForAGroupThereIsntReachesNobody()
    {
        var (hero, friend, foe) = (Hero(Aura("everybody", new OutgoingAttackDamagePercent { Amount = 100 })), Friend(worn: new() { PrimaryHand = Sword }), Foe(worn: new() { PrimaryHand = Sword }));
        var table = Begun(hero, friend, foe);
        Assert.Equal(Power(table.Battle, hero), table.Blow(foe));
        table.UntilTurnOf(foe);
        Assert.Equal(Power(table.Battle, foe), table.Blow(hero));
        table.UntilTurnOf(friend);
        Assert.Equal(Power(table.Battle, friend), table.Blow(foe));
    }

    // What happens in a battle that brings every moment to a hero with this passive (or, for a skill's moments, this skill).
    static List<BattleEvent> Everything(string moment, params AppliedEffect[] effects)
    {
        ClassTrigger trigger = new() { When = moment, ThresholdPercent = moment == ClassTrigger.LowHp ? 50 : 0, Effects = effects };
        var hero = Hero(ClassTrigger.OfSkills.Contains(moment) ? Skills(new ClassSkill { Id = "test:skill", Name = "Skill", Attacks = 1, Triggers = [trigger] })
            : new() { Passives = [new() { Id = "test:passive", Name = "Passive", Triggers = [trigger] }], Skills = [Does(Self(Stronger, 1))] });
        var (thrall, foe, other) = (Friend(id: "thrall", summonedBy: "hero"), Foe(), Foe(id: "other"));
        var table = new ClassTable(hero, thrall, foe, other);
        var happened = new List<BattleEvent>(table.Begin());
        void Do(Func<Battle, IReadOnlyList<BattleEvent>> action, params double[] draws) => happened.AddRange(table.Do(action, draws));
        Do(battle => battle.UseSkill("test:skill"));
        Do(battle => battle.Attack(other), 0, 0);
        Hurt(foe, 1);
        Do(battle => battle.Attack(foe), Lands);
        Hurt(hero, hero.MaxHp!.Value / 2);
        Hurt(thrall, 1);
        happened.AddRange(table.UntilTurnOf(other));
        Do(battle => battle.Attack(hero), Lands);
        Do(battle => battle.Attack(thrall), Lands);
        return happened;
    }

    static readonly Effect Stronger = new StatPercent { Target = "mind", Amount = 10 };

    [Theory, InlineData(ClassTrigger.Use), InlineData(ClassTrigger.Hit), InlineData(ClassTrigger.CriticalHit), InlineData(ClassTrigger.AfterAttack), InlineData(ClassTrigger.End)]
    [InlineData(ClassTrigger.BattleStart), InlineData(ClassTrigger.Kill), InlineData(ClassTrigger.EnemyFalls), InlineData(ClassTrigger.SummonFalls), InlineData(ClassTrigger.LowHp)]
    public void WhatIsForNobodyIsPassedOver(string moment)
    {
        static List<string> Given(List<BattleEvent> happened) =>
            [.. happened.OfType<EffectBegan>().Where(began => began.Effect.Effect is BattleEffect.AttributePercent { Attribute: "mind", Amount: 20 } or BattleEffect.Trap).Select(began => began.Fighter)];
        Effect more = new StatPercent { Target = "mind", Amount = 20 };
        // The moment does come, and what comes after the effect for nobody is still done.
        Assert.Equal(["hero"], Given(Everything(moment, To(AppliedEffect.FriendlyTarget, more, 9), To(AppliedEffect.FriendlyTarget, new TrapSentry()), Self(more, 9))).Distinct());
        var target = Given(Everything(moment, To(AppliedEffect.Target, more, 9))).Distinct();
        Assert.Equal(moment is ClassTrigger.Hit or ClassTrigger.CriticalHit ? ["other"] : [], target.Where(id => id != "foe"));
    }

    [Theory, InlineData(ClassTrigger.Hit), InlineData(ClassTrigger.CriticalHit)]
    public void AStrikeSetsOffNoStrike(string moment)
    {
        var strikes = Everything(moment, Target(new WeaponStrike()), Self(new GainBloodSupplies { Amount = 1 }));
        // The hero's two attacks and the other's two, each struck once; what else is done then is done.
        Assert.Equal(4, strikes.OfType<StrikeLanded>().Count());
        Assert.Equal(moment == ClassTrigger.Hit ? 2 : 1, strikes.OfType<BloodSuppliesChanged>().Count());
    }

    [Fact]
    public void WhatALowHpDoesToItsBearerDoesntCallItAgain()
    {
        var happened = Everything(ClassTrigger.LowHp, Self(new SkillDamage { Power = new() { Base = 1 } }));
        Assert.Single(happened.OfType<HpLost>(), lost => lost.Cause.Id == "test:passive");
    }

    [Fact]
    public void ASkillForARaceNobodyIsPickedOfCantBeUsed() =>
        Assert.Equal(Refusal.NoTarget, Begun(Hero(Skills(Does(Self(Stronger, 1)) with { TargetRaces = ["wolf"] })), Foe(race: "wolf")).Battle.WhyNotUseSkill("test:skill"));
}
