using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The kinds of effect the classes are made of (the <c>effect</c> union's version 4) and what holds them, as records (GM5 step A8;
/// Docs/Game/Combat.md, "How it works", step A8): the fixtures for the layout guard, version 3's values read as version 4, what can
/// stand and what can be put on somebody, and what the checks refuse. What they do is <see cref="BattleClassValuesTests"/>' and the other hand tests', and <see cref="OldClassesTests"/>'.
/// </summary>
public class ClassRecordTests
{
    /// <summary>The 89 kinds the union got with version 4, in its order, each field set.</summary>
    static IReadOnlyList<Effect> Version4Kinds { get; } =
    [
        new AllStatsPermanentPercent { Amount = 10 }, new AllStatsPermanentPercentPerClassLevel { Amount = 2, MinimumLevel = 5 }, new StatPermanentPercentPerEnemy { Target = "strength", Amount = 5 },
        new CombatAllStatsPercentPerGold { Amount = 1, GoldPerStep = 1000, Maximum = 20 }, new CombatAllStatsPercentPerTurn { Amount = 5, MaximumTurns = 5 }, new ShareArtifactStatsPercent { Amount = 50 },
        new ArtifactStatPowerPercent { Amount = 25 }, new StanceBonusPercent { Amount = 15 }, new TurnMeterGainPercent { Amount = 10 }, new EquipmentArmorPercent { Amount = 20, ArmorType = "heavy" },
        new HeavyArmorEvasionPenaltyReduction { Amount = 50 }, new SummonBaseStatsPercent { Amount = 25 }, new NaturalWeapon { Weapon = "beast-claws" },
        new WeaponPowerMultiplier { Amount = 1.5 }, new WeaponScaling { Amount = 0.75, Stat = "dexterity", WeaponType = "melee" },
        new WeaponHitPercentPerEnemy { Amount = 30, ReductionPerEnemy = 10, Minimum = 5, WeaponType = "bow" }, new WeaponHitAlways { WeaponType = "melee" }, new WeaponCritAlways { WeaponType = "one-handed-or-bow" },
        new WeaponCritDisabled(), new WeaponArmorPiercePercent { Amount = 40, WeaponType = "ranged" }, new WeaponPowerPercentVsRace { Amount = 25, RaceIds = ["undead", "vampire"] },
        new WeaponPowerPercentVsClass { Amount = 25, ClassIds = ["demon"] }, new WeaponPowerPercentByUntouched { Amount = 30, CutoffPercent = 50 }, new FirstAttackDamagePercent { Amount = 50 },
        new WeaponDamageBeforeFirstTurnPercent { Amount = 40 }, new RepeatTargetDamagePercent { Amount = 20 }, new MeleeRandomBonusDamage { Chance = 30, Minimum = 5, Maximum = 25 },
        new EchoWeaponHit { Amount = 30, EveryHit = true }, new Riposte { Amount = 60 }, new GambitMissRefundAp { Amount = 1 },
        new OutgoingDamagePercentPerEnemy { Amount = 5, MaximumEnemies = 4 }, new DamagePercentVsClass { Amount = 25, ClassIds = ["demon", "lich"] }, new DamagePercentByUntouched { Amount = 30, CutoffPercent = 75 },
        new DamagePercentVsStunned { Amount = 35 }, new RandomDamagePercent { ChancePerLuck = 0.5, MinimumPerLuck = 0.25, MaximumPerLuck = 1 }, new OffensePowerPercent { Amount = 50 },
        new SkillPowerPercent { Amount = 20, ClassId = "monk" }, new NextDamageUnreducible(), new NextDamageOverload { Amount = 100, ArmorPiercePercent = 50, ManaBurnPercent = 25 },
        new IncomingAttackDamagePercent { Amount = -30, AttackKinds = ["melee", "ranged"], Hits = 3 }, new IncomingDamagePercentVsClass { Amount = -20, ClassIds = ["demon"] },
        new IncomingSpellDamagePercentVsRace { Amount = -20, RaceIds = ["fairy"] }, new IncomingSpellExtraReductionChance { Chance = 25, Amount = 50 }, new IncomingWeaponHitPercent { Amount = -15, WeaponType = "ranged" },
        new IncomingWeaponHitAlways(), new ArmorPercentOnWeaponHit { Amount = 5, Maximum = 25 }, new LichManaBarrier(), new ReflectSpellDamagePercent { Amount = 20 },
        new ManaFromElementalSpellDamage { Amount = 25 }, new StunImmunity(), new UntargetableWhileOwnSummonAlive(), new InterceptAllyAttackChance { Amount = 30 }, new TauntChance { Amount = 75 },
        new OverhealBarrierPercent { Amount = 20 }, new LowHpHealingPercent { Amount = 35, ThresholdPercent = 40 }, new PoisonHealingReductionPercent { Amount = 50 }, new BloodSupplyTurnRestore { Hp = 5, Mana = 5 },
        new KiPoolPercentLevel { Amount = 50 }, new KiRegenTurns { Turns = 3, Amount = 2 }, new TurnStartMaxHpLossPercent { Amount = 10 },
        new TrapDamagePercent { Amount = 50 }, new TrapArmorPiercePercent { Amount = 30 }, new TrapAdditionalTriggers { Amount = 1 }, new TrapRetentionChance { Amount = 25 }, new ConsumableRetentionChance { Amount = 20 },
        new ConsumablePowerPercent { Amount = 50 }, new ActionRestriction { AllowedActions = ["attack", "run"] },
        new StunFor(), new ClassPoison { Amount = 12, PercentMaxHp = 1.5 }, new DuelLock(), new GuardAlly(), new AllStatsPercentPerBloodSupply { Amount = 10 },
        new SkillDamage { Power = new() { Base = 20, Primary = "wisdom", PrimaryRatio = 1.5, Secondary = "speed", SecondaryRatio = 0.5 }, Elements = ["holy", "fire"] },
        new SkillHeal { Power = new() { Base = 15, Primary = "mind", PrimaryRatio = 2 } }, new SkillMana { Power = new() { Primary = "mind", PrimaryRatio = 0.5 }, MaxPercent = 15 },
        new DamageMaxManaPercent { Amount = 20, Elements = ["holy"] }, new WeaponStrike { PowerPercent = 60, HitPercent = -10, ThresholdPercent = 35, ThresholdPowerPercent = 100, RefundAp = 2, MissEndsTurn = true },
        new ShiftTurnMeter { Amount = -250 }, new Dispel { Amount = 2 }, new StealWeapon(), new GainBloodSupplies { Amount = 1 }, new SetResources { Hp = 1, Mana = 0 }, new RefreshSkills(), new SpreadAffliction(),
        new MarkTarget { DamagePercent = 25, HitPercent = 10, Shared = true, TurnAdvance = 50 }, new PredictAction { DefensePercent = 90, DamageTakenPercent = -20, Turns = 3, WrongDefensePercent = 15 },
        new RaiseStandard { HpPercent = 20, DamagePercent = 10 }, new SummonCreature { Creature = "zombie", Count = 2, MostActive = 3, StatsPercent = 10 },
        new SummonAnimals { RaceIds = ["wolf"], ClassId = "beast", LevelFactor = 0.8, MinimumLevel = 2, MaximumLevel = 60, Count = 2 },
        new TargetPriorityFlat { Amount = -10 }, new ReadIntent(),
    ];

    /// <summary>The kinds the union had that can stand as well.</summary>
    static IReadOnlyList<Effect> Earlier { get; } =
    [
        new StatPermanentPercent { Target = "speed", Amount = 10 }, new StatPercent { Target = "luck", Amount = -10 }, new AllStatsPercent { Amount = 5 }, new DefensePermanentPercent { Target = "armor", Amount = 5 },
        new DefensePercent { Target = "evasion", Amount = 15 }, new ArmorFlat { Amount = 10 }, new EvasionFlat { Amount = 5 }, new DefenseCap { Target = "evasion", Amount = 100 }, new MaxHpPercent { Amount = 10 }, new MaxManaPercent { Amount = 20 },
        new TurnStartAp { Amount = 1 }, new WeaponPowerFlat { Amount = 5, WeaponType = "unarmed" }, new WeaponPowerPercent { Amount = 10 }, new WeaponHitFlat { Amount = 5 }, new WeaponHitPercent { Amount = 10 },
        new WeaponCritFlat { Amount = 5 }, new CritDamagePercent { Amount = 25 }, new WeaponLifestealPercent { Amount = 10 }, new OutgoingAttackDamagePercent { Amount = 10, AttackKinds = ["spell"] },
        new DamagePercentVsRace { Amount = 20, RaceIds = ["undead"] }, new DamagePercentVsLowHp { Amount = 30, ThresholdPercent = 35 }, new IncomingRaceDamagePercent { Amount = -10, RaceIds = ["wolf"] },
        new IncomingSpellDamagePercent { Amount = -10 }, new ElementResistancePercent { Amount = 15, Elements = ["fire"] }, new TurnStartRestorePercent { Hp = 5, Mana = 5 }, new TrapLimitFlat { Amount = 1 },
    ];

    /// <summary>A passive with one of each kind that can stand, every recipient, everything a condition asks, and every moment a passive has.</summary>
    static ClassPassive EveryStanding()
    {
        string[] recipients = [StandingEffect.Self, StandingEffect.AllAllies, StandingEffect.OtherAllies, StandingEffect.AllEnemies, StandingEffect.WeakerEnemies, StandingEffect.Summons];
        string[] moments = [ClassTrigger.Hit, ClassTrigger.CriticalHit, ClassTrigger.BattleStart, ClassTrigger.Kill, ClassTrigger.EnemyFalls, ClassTrigger.SummonFalls, ClassTrigger.LowHp];
        var standing = Version4Kinds.Concat(Earlier).Where(effect => StandingEffect.Kinds.Contains(effect.GetType())).ToList();
        return new()
        {
            Id = "test:everything", Name = "Everything that stands",
            Effects = [.. standing.Select((effect, i) => new StandingEffect
            {
                Effect = effect, Recipient = recipients[i % recipients.Length], Races = i % 7 == 1 ? ["wolf", "bear"] : [],
                While = i == 0 ? new()
                {
                    ArmorTypes = ["heavy", "shield"], NotArmorTypes = ["clothing"], WeaponType = "one-handed", Fencer = true, EnemyRaces = ["dragonborn"], EnemiesAtLeast = 2, EnemiesAtMost = 5, Alone = true,
                    HpBelowPercent = 50, Stance = EffectCondition.AnyStance, ArtifactsAtLeast = 1, World = EffectCondition.River,
                } : null,
            })],
            Triggers = [.. moments.Select(moment => new ClassTrigger
            {
                When = moment, ThresholdPercent = moment == ClassTrigger.LowHp ? 10 : 0, While = moment == ClassTrigger.Kill ? new() { World = EffectCondition.Night } : null, Races = moment == ClassTrigger.Hit ? ["human"] : [],
                Effects = [new() { Effect = new ShiftTurnMeter { Amount = 100 } }],
            })],
        };
    }

    /// <summary>A skill with every field of version 1 set, one of each of the classes' kinds that can be put on somebody, and every moment a skill has.</summary>
    static ClassSkill EveryApplied() => new()
    {
        Id = "test:everything", Name = "Everything it does", ClassId = "test", Target = ClassSkill.Enemy, TargetRaces = ["human"], While = new() { Alone = true },
        ActionPoints = 2, ManaPercent = 25, HpPercent = 10, Ki = 1, Silver = 250, Item = "key-item-shadow-crystal", BloodSupplies = 1, UsesPerBattle = 2, RestDays = 1, OncePerTurn = true, DieSides = 6,
        Turns = 2, TurnsAttribute = "mind", PointsPerTurn = 50, Attacks = 1, WeaponType = "melee", Effects = [new() { Effect = new WeaponCritAlways() }],
        Triggers =
        [
            new()
            {
                When = ClassTrigger.Use,
                Effects = [.. Version4Kinds.Where(effect => AppliedEffect.Kinds.ContainsKey(effect.GetType())).Select((effect, i) => new AppliedEffect
                {
                    Effect = effect, Recipient = i % 3 == 0 ? AppliedEffect.Summons : i % 3 == 1 ? AppliedEffect.Target : AppliedEffect.Self, DurationTurns = AppliedEffect.Kinds[effect.GetType()] ? i % 4 + 1 : null,
                })],
            },
            .. new[] { ClassTrigger.Hit, ClassTrigger.AfterAttack, ClassTrigger.End }.Select(moment => new ClassTrigger { When = moment, Effects = [new() { Effect = new StunFor(), DurationTurns = 1 }] }),
        ],
    };

    [Fact]
    public void TheClassesFixturesExist()
    {
        Assert.Equal(Version4Kinds.Select(effect => effect.GetType()), Effect.Types.Values.Skip(153).Take(91));
        var (passive, skill) = (EveryStanding(), EveryApplied());
        Assert.Equal(StandingEffect.Kinds.OrderBy(kind => kind.Name), passive.Effects.Select(standing => standing.Effect.GetType()).OrderBy(kind => kind.Name));
        // Whatever the classes brought can stand, be put on somebody, or both.
        Assert.All(Version4Kinds, effect => Assert.True(StandingEffect.Kinds.Contains(effect.GetType()) || AppliedEffect.Kinds.ContainsKey(effect.GetType()), effect.Type));
        Assert.Equal(27, skill.Triggers[0].Effects.Count);
        Assert.Empty(RecordChecks.Check(passive));
        Assert.Empty(RecordChecks.Check(skill));
        LibraryRecords.Ensure("every-standing-effect", passive);
        LibraryRecords.Ensure("every-class-effect-applied", skill);
        Assert.Contains(("effect", 4), LibraryRecords.Table("class.passive", "every-standing-effect", ".rec"));
        Assert.Equal(LibraryRecords.Json(typeof(ClassPassive), passive), LibraryRecords.Json(typeof(ClassPassive), LibraryRecords.Load("class.passive", "every-standing-effect", ".rec")));
        Assert.Equal(LibraryRecords.Json(typeof(ClassSkill), skill), LibraryRecords.Json(typeof(ClassSkill), LibraryRecords.Load("class.skill", "every-class-effect-applied", ".json")));
    }

    /// <summary>A skill's version 2 says whether what it put on others ends with its user (GM5-61); version 1's lasts its time.</summary>
    [Fact]
    public void TheVersion1SkillReadsAsVersion2()
    {
        const string Label = "ends-with-its-user";
        var skill = EveryApplied() with { EndsWithUser = true };
        LibraryRecords.Ensure(Label, skill);
        foreach (var form in new[] { ".json", ".rec" })
        {
            Assert.Contains(("class.skill", 1), LibraryRecords.Table("class.skill", "every-class-effect-applied", form));
            Assert.False(((ClassSkill)LibraryRecords.Load("class.skill", "every-class-effect-applied", form)).EndsWithUser);
            Assert.Contains(("class.skill", 2), LibraryRecords.Table("class.skill", Label, form));
            Assert.Equal(LibraryRecords.Json(typeof(ClassSkill), skill), LibraryRecords.Json(typeof(ClassSkill), LibraryRecords.Load("class.skill", Label, form)));
        }
    }

    /// <summary>The union's version 3 (the consumables' fixture) read as today's: the same. Version 4's kinds are none of version 3's.</summary>
    [Fact]
    public void TheVersion3EffectsReadAsTodays()
    {
        foreach (var form in new[] { ".json", ".rec" })
        {
            Assert.Contains(("effect", 3), LibraryRecords.Table("item.consumable", "every-applied-effect", form));
            var read = (ItemConsumable)LibraryRecords.Load("item.consumable", "every-applied-effect", form);
            Assert.Equal(LibraryRecords.Json(typeof(ItemConsumable), ConsumableRecordTests.EveryApplied()), LibraryRecords.Json(typeof(ItemConsumable), read));
            Assert.Contains("\"effect\": 5", RecordSerializer.ToJson(typeof(ItemConsumable), read));
        }
        var stun = RecordSerializer.ToJson(typeof(AppliedEffect), new AppliedEffect { Effect = new StunFor(), DurationTurns = 1 });
        Assert.IsType<StunFor>(((AppliedEffect)RecordSerializer.FromJson(typeof(AppliedEffect), System.Text.Encoding.UTF8.GetBytes(stun))).Effect);
        Assert.Throws<RecordFormatException>(() => RecordSerializer.FromJson(typeof(AppliedEffect), System.Text.Encoding.UTF8.GetBytes(stun.Replace("\"effect\": 5", "\"effect\": 3"))));
    }

    /// <summary>What a designer can pick, and that no part of a class is an entry of the packs by itself: whose file they are in is GM8's.</summary>
    [Fact]
    public void ThePartsOfAClassHaveTheirChoices()
    {
        Assert.All(new[] { typeof(ClassPassive), typeof(ClassSkill), typeof(ClassTrigger), typeof(StandingEffect), typeof(EffectCondition), typeof(SkillPower) },
            type => Assert.Null(RecordShape.Of(type).Folder));
        Assert.Equal(["self", "all-allies", "other-allies", "all-enemies", "weaker-enemies", "summons"], RecordShape.Of(typeof(StandingEffect)).Field("recipient")!.Choices);
        Assert.Equal(["use", "hit", "critical-hit", "after-attack", "end", "battle-start", "kill", "enemy-falls", "summon-falls", "low-hp"], RecordShape.Of(typeof(ClassTrigger)).Field("when")!.Choices);
        Assert.Equal(["", "enemy", "ally"], RecordShape.Of(typeof(ClassSkill)).Field("target")!.Choices);
        Assert.Equal(["", "guard", "evade", "any"], RecordShape.Of(typeof(EffectCondition)).Field("stance")!.Choices);
        Assert.Equal(["", "river", "forest", "travel-quest", "journey", "day", "night"], RecordShape.Of(typeof(EffectCondition)).Field("world")!.Choices);
        Assert.Equal(["attack", "spell", "skill", "item", "guard", "evade", "meditate", "run"], RecordShape.Of(typeof(ActionRestriction)).Field("allowedActions")!.Choices);
    }

    static List<string> Problems<T>(T value) where T : notnull => [.. RecordChecks.Check(value).Select(problem => problem.ToString()!)];

    [Fact]
    public void TheChecksRefuseWhatCouldNeverHappen()
    {
        static ClassTrigger On(string moment, string recipient = AppliedEffect.Self, double threshold = 0) =>
            new() { When = moment, ThresholdPercent = threshold, Effects = [new() { Effect = new ShiftTurnMeter { Amount = 1 }, Recipient = recipient }] };
        void Refused<T>(T value, string says) where T : notnull => Assert.Contains(says, Assert.Single(Problems(value)));

        Refused(new StandingEffect { Effect = new Heal() }, "does nothing by standing there");
        Refused(new StandingEffect { Effect = new NaturalWeapon { Weapon = "claws" }, While = new() { WeaponType = "melee" } }, "can't depend on the weapon");
        Refused(new StandingEffect { Effect = new NaturalWeapon { Weapon = "claws" }, While = new() { Fencer = true } }, "can't depend on the weapon");
        Assert.Empty(Problems(new StandingEffect { Effect = new NaturalWeapon { Weapon = "claws" }, While = new() { Alone = true } }));
        // Whom one can fight is asked of who hides, and that may ask what is held.
        Refused(new StandingEffect { Effect = new NaturalWeapon { Weapon = "claws" }, While = new() { EnemiesAtMost = 1 } }, "how many enemies can be fought");
        Refused(new StandingEffect { Effect = new UntargetableWhileOwnSummonAlive(), While = new() { EnemiesAtMost = 1 } }, "how many can be fought");
        Assert.Empty(Problems(new StandingEffect { Effect = new UntargetableWhileOwnSummonAlive(), While = new() { EnemiesAtLeast = 1, WeaponType = "melee" } }));
        Assert.Empty(Problems(new StandingEffect { Effect = new ArmorFlat { Amount = 1 }, While = new() { EnemiesAtMost = 1, WeaponType = "melee" } }));

        Refused(On(ClassTrigger.LowHp), "low-hp needs a share");
        Refused(On(ClassTrigger.Hit, threshold: 5), "doesn't look at the HP");
        Refused(new ClassTrigger { When = ClassTrigger.Hit }, "puts something on somebody");
        Assert.Empty(Problems(On(ClassTrigger.LowHp, threshold: 5)));

        foreach (var moment in new[] { ClassTrigger.Use, ClassTrigger.AfterAttack, ClassTrigger.End })
            Refused(new ClassPassive { Triggers = [On(moment)] }, "is a skill's");
        Refused(new ClassSkill { Triggers = [On(ClassTrigger.BattleStart)] }, "it is a passive's");
        Refused(new ClassSkill { Turns = 1, Triggers = [On(ClassTrigger.AfterAttack)] }, "it runs for no attacks");
        Assert.Empty(Problems(new ClassSkill { Attacks = 1, Triggers = [On(ClassTrigger.AfterAttack)] }));
        Refused(new ClassSkill { Triggers = [On(ClassTrigger.Use, AppliedEffect.Target)] }, "nobody of that side is picked");
        Refused(new ClassSkill { Target = ClassSkill.Enemy, Triggers = [On(ClassTrigger.Use, AppliedEffect.FriendlyTarget)] }, "nobody of that side is picked");
        Assert.Empty(Problems(new ClassSkill { Target = ClassSkill.Ally, Triggers = [On(ClassTrigger.Use, AppliedEffect.FriendlyTarget)] }));
        // The one struck is there, whoever was picked.
        Assert.Empty(Problems(new ClassSkill { Attacks = 1, Triggers = [On(ClassTrigger.Hit, AppliedEffect.Target)] }));
        Refused(new ClassSkill { TargetRaces = ["wolf"] }, "nobody is picked");
        // Whom each moment has.
        foreach (var moment in RecordShape.Of(typeof(ClassTrigger)).Field("when")!.Choices!.Where(moment => moment != ClassTrigger.Use))
        {
            var threshold = moment == ClassTrigger.LowHp ? 5 : 0;
            Refused(On(moment, AppliedEffect.FriendlyTarget, threshold), $"{moment} has no friendly-target");
            if (moment is ClassTrigger.Hit or ClassTrigger.CriticalHit or ClassTrigger.Kill or ClassTrigger.EnemyFalls)
                Assert.Empty(Problems(On(moment, AppliedEffect.Target, threshold)));
            else
                Refused(On(moment, AppliedEffect.Target, threshold), $"{moment} has no target");
            foreach (var recipient in new[] { AppliedEffect.Self, AppliedEffect.AllAllies, AppliedEffect.AllEnemies, AppliedEffect.Summons })
                Assert.Empty(Problems(On(moment, recipient, threshold)));
        }
        // A strike set off by a strike sets off the next.
        static ClassTrigger Strikes(string moment) => new() { When = moment, Effects = [new() { Effect = new WeaponStrike(), Recipient = AppliedEffect.AllEnemies }] };
        Refused(Strikes(ClassTrigger.Hit), "would set itself off");
        Refused(Strikes(ClassTrigger.CriticalHit), "would set itself off");
        Assert.Empty(Problems(Strikes(ClassTrigger.Kill)));
        Assert.Contains("can't be put on somebody", Assert.Single(Problems(new AppliedEffect { Effect = new Riposte() })));
    }
}
