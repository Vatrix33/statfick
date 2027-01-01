using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// What the spells' records say and nothing does yet (GM7 step A3; Docs/Game/Magic.md, "Steps"): two lists, so that nothing is forgotten.
/// Every step that gives a kind its rule takes it off the first, the game's own, and step B3, with the summoned creatures, empties the second.
/// </summary>
public class SpellKindsTests
{
    /// <summary>
    /// The kinds of <c>spell.part</c> that no rule knows, and the kinds of <c>effect</c> that a battle doesn't put on anybody for a while yet, by the step that
    /// brings the rule: the game's own list (<see cref="LaterSteps"/>).
    /// </summary>
    internal static IReadOnlyDictionary<string, Type> NoRuleYet { get; } = LaterSteps.Kinds.Concat(LaterSteps.Effects).ToDictionary(kind => $"{kind.Value}: {RecordShape.Of(kind.Key).Name}", kind => kind.Key);

    /// <summary>The parts that have a rule. A step that brings one takes it off the game's list and names it here.</summary>
    static IReadOnlyList<Type> HaveARule { get; } =
    [
        typeof(SpellPart.Damage), typeof(SpellPart.Heal), typeof(SpellPart.PutStatus), typeof(SpellPart.Cure), typeof(SpellPart.EndStatuses), typeof(SpellPart.Barrier), typeof(SpellPart.Lasting),
        typeof(SpellPart.Drain), typeof(SpellPart.ManaBurn), typeof(SpellPart.Mana), typeof(SpellPart.GiveMana), typeof(SpellPart.ChangeStatus), typeof(SpellPart.SpendStatus), typeof(SpellPart.Dispel),
        typeof(SpellPart.WeaponAttack), typeof(SpellPart.ActionPoints), typeof(SpellPart.TurnMeter),
        typeof(SpellPart.Trigger), typeof(SpellPart.Charge), typeof(SpellPart.NextSpell),
        typeof(HealingManaPercent), typeof(HealingDisabled), typeof(DamageLifestealPercent), typeof(WeaponLifestealPercent), typeof(TurnStartMaxHpLossPercent),
        typeof(FleeDisabled), typeof(IncomingElementDamagePercent), typeof(IncomingAttackMissChance), typeof(DamageDealtPercent), typeof(Untargetable), typeof(MaxHpPercent), typeof(SpellcastingDisabled),
        typeof(IncomingWeaponHitPercent),
        typeof(SpellPart.Summon), typeof(StatusFullAt), typeof(HealingGivenPercent), typeof(InterceptAllyAttackChance), typeof(LowHpFury),
        typeof(SpellPart.SpellGuard), typeof(SpellPart.HitGuard), typeof(SpellPart.DebuffGuard), typeof(SpellPart.DeathGuard), typeof(SpellPart.Images), typeof(SpellPart.DrawSpells), typeof(SpellPart.Link),
        typeof(StatusImmune), typeof(SpeedLossImmune),
        typeof(SpellPart.SpellField), typeof(SpellPart.Hold), typeof(DrainHealingPercent), typeof(DamageImmune), typeof(DebuffsWait),
    ];

    [Fact]
    public void EveryKindHasItsRuleOrTheStepThatBringsIt()
    {
        var all = RecordShape.Of(typeof(SpellPart)).Subtypes.Select(kind => kind.Type).Concat(SpellPart.Lasting.OfSpells).ToList();
        Assert.Equal((40, 25), (RecordShape.Of(typeof(SpellPart)).Subtypes.Count, all.Count - 40));
        Assert.Equal(all.OrderBy(kind => kind.Name, StringComparer.Ordinal), NoRuleYet.Values.Concat(HaveARule).OrderBy(kind => kind.Name, StringComparer.Ordinal));
        // An effect only spells have can only be a spell's: nothing an item, a race or a class puts on somebody.
        Assert.Equal(15, Effect.Types.Count - 244);
        Assert.All(Effect.Types.Values.Skip(244), kind => Assert.True(SpellPart.Lasting.OfSpells.Contains(kind) && !AppliedEffect.Kinds.ContainsKey(kind) && !StandingEffect.Kinds.Contains(kind), kind.Name));
    }

    /// <summary>The list says what the battle does: of the effects a spell can put on somebody, those with a rule are on the bearer afterwards, and those without one aren't.</summary>
    [Fact]
    public void AnEffectWithoutARuleIsPutOnNobody()
    {
        foreach (var kind in SpellPart.Lasting.OfSpells.Concat(AppliedEffect.Kinds.Where(kind => kind.Value).Select(kind => kind.Key)))
        {
            var effect = (Effect)Activator.CreateInstance(kind)!;
            if (kind.GetProperty("Amount") is { } amount)
                amount.SetValue(effect, 20.0);
            var (hero, foe) = (Hero(Skills(Does(Target(effect, 2))) with { BloodSupplies = 3 }), Foe());
            // A stun's chance is drawn.
            Begun(hero, foe).Use(foe, kind == typeof(StunChance) ? [0] : []);
            Assert.True(NoRuleYet.Values.Contains(kind) == (foe.Effects.Count == 0), $"{Effect.TypeOf(kind)}: {foe.Effects.Count}");
        }
    }

    /// <summary>Of a part that is played, what it says beside its kind may wait too: a field, what it or its "more if" asks, a count, a part inside; and what the spell uses up.</summary>
    [Fact]
    public void WhatAPlayedPartSaysMayWaitToo()
    {
        var (hit, heal, barrier, status) = (CastScenes.Strikes(SpellPart.Target), CastScenes.Heals(SpellPart.Ally), new SpellPart.Barrier { To = SpellPart.Ally, Percent = 50 }, CastScenes.Puts(SpellPart.Target, "soaked"));
        SpellPart[] inside = [hit];
        SpellMore[] More(SpellCondition when) => [CastScenes.More(10, when)];
        (string? Step, SpellPart Part)[] parts =
        [
            (null, hit with { Strikes = 3, Penetration = 20, Element = "fire", ReactionStrength = 2, Chance = 50, When = new() { Status = "soaked", Without = "burning", HpBelowPercent = 50, Races = ["elf"], Defeated = true } }),
            (null, hit with { DamagePercent = 50, Ignores = [SpellPart.Barriers, SpellPart.Resistance] }), (null, hit with { Element = SpellPart.Damage.LeastResisted }),
            (null, heal with { MaxHpPercent = 10, Amount = 5, DamagePercent = 50, PaidPercent = 50, SurplusPercent = 50, Shared = true }),
            (null, barrier with { Turns = 2, DamagePercent = 50, PaidPercent = 50, SurplusPercent = 50 }), (null, barrier with { While = inside }), (null, barrier with { While = [new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = inside }] }),
            (null, new SpellPart.Mana { To = SpellPart.Self, Percent = 50, MaxManaPercent = 5, CostPercent = 50 }), (null, new SpellPart.Mana { To = SpellPart.AllAllies, BearerMaxHpPercent = 5 }),
            (null, status with { SharePercent = 15, Percent = 10, MaxHpPercent = 1, Stacks = 2, Strength = 2, Ignores = [SpellPart.Immunity, SpellPart.Cures] }),
            (null, status with { Status = null, OfElement = true }), (null, status with { While = inside }), (null, status with { BossResistsPercent = 50 }),
            (null, hit with { When = new() { NoBuff = true } }), (null, hit with { When = new() { AttackKinds = ["melee"] } }), (null, hit with { When = new() { Resisted = true } }), (null, hit with { When = new() { Resting = true } }),
            (null, hit with { More = More(new() { NoBuff = true }) }), (null, heal with { More = More(new() { AttackKinds = ["melee"] }) }), (null, status with { More = More(new() { Resisted = true }) }),
            (null, hit with { More = [CastScenes.More(10, per: SpellMore.CastsInARow)] }), ("A12", hit with { More = [CastScenes.More(10, per: SpellMore.EnemiesDefeated)] }),
            (null, new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Struck, Turns = 2, Then = inside }), ("A12", new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Falls, Turns = 2, Then = inside }),
            ("A12", new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.EnemyFalls, Turns = 2, Then = inside }), (null, new SpellPart.Trigger { To = SpellPart.Summoned, At = SpellPart.Trigger.Falls, Then = inside }),
            ("A12", new SpellPart.Summon { FromFallen = true }), (null, new SpellPart.Summon { MaxHpOfPower = 200, HitsOfPower = 25, Count = 3, MostActive = 4 }),
            (null, new SpellPart.Charge { To = SpellPart.Self, Attacks = 1, Then = inside }), (null, new SpellPart.NextSpell { To = SpellPart.Self, Turns = 1, RepeatPercent = 60, Elements = ["fire"] }),
            (null, CastScenes.Slows(SpellPart.Target)), (null, CastScenes.Lasts(SpellPart.Target, new HealingGivenPercent { Amount = 20 })), (null, CastScenes.Lasts(SpellPart.Target, new DrainHealingPercent { Amount = 20 })), ("A12", CastScenes.Lasts(SpellPart.Target, new DefeatChanceTimes { Times = 2 })),
            (null, new SpellPart.Hold { To = SpellPart.Target, Turns = 1, BossResistsPercent = 50, RestTurns = 3, EndsWhenHit = true, While = inside }),
        ];
        Assert.All(parts, one => Assert.Equal((one.Step, one.Part), (LaterSteps.Of(one.Part), one.Part)));
        // Each step once, whatever the part it is inside waits for itself.
        var spell = CastScenes.Casts(Spell.Enemy);
        static string Steps(Spell spell, params SpellPart[] parts) => string.Join(" ", LaterSteps.Of(spell, parts));
        Assert.Equal("", Steps(spell, hit, status));
        SpellPart later = new SpellPart.Weather { To = SpellPart.Self, Turns = 2 };
        SpellPart last = new SpellPart.SealWound { To = SpellPart.Self };
        Assert.Equal("GM13 A21", Steps(spell, hit, last, later, barrier with { While = [last] }));
        Assert.Equal("A12 GM13 A21", Steps(spell, new SpellPart.Trigger { To = SpellPart.Self, At = SpellPart.Trigger.Falls, Turns = 2, Then = [last, later] }));
        Assert.Equal("A12", Steps(spell with { UsesFallen = 1 }, hit));
        // What happens as a barrier or a status ends is played.
        var atTheEnd = new SpellPart.Trigger { To = SpellPart.Bearer, At = SpellPart.Trigger.Ends, Then = inside };
        Assert.Equal(("", ""), (Steps(spell, barrier with { While = [atTheEnd] }), Steps(spell, status with { While = [atTheEnd] })));
    }

    /// <summary>
    /// The creatures that spells call and the game doesn't have: 31 for the 34 summon spells (four of them call an Undead Thrall), and those of War
    /// Horn and Imp Retinue. By the old enemies' ids; three are new, with ids like
    /// those (step A5). Their files are GM9's (GM7-10), and from step
    /// B3 on a spell whose creature isn't there is refused: B3 empties the list.
    /// </summary>
    internal static IReadOnlyList<string> MissingCreatures { get; } =
    [
        // The 28 that spells of the old game call.
        "adult-bear-beast-level-8", "black-dragon-level-60", "earth-elemental-level-25", "elder-treant-level-20", "fire-elemental-level-25", "fire-spirit-mage-level-8",
        "golden-dragon-level-60", "greater-earth-spirit-level-18", "greater-water-spirit-level-13", "hemoghost-level-11", "high-griffon-level-52", "hill-troll-level-14",
        "ice-elemental-level-25", "juvenile-bear-beast-level-3", "juvenile-wolf-beast-level-2", "lesser-imp-monster-level-1", "lightning-elemental-level-25", "pale-monarch-level-80",
        "radiant-sentinel-level-18", "stone-giant-level-48", "storm-elemental-level-50", "undead-hulk-level-23", "undead-thrall-monster-level-10", "void-imp-monster-level-12",
        "void-stalker-impid-level-16", "water-elemental-level-25", "water-spirit-mage-level-3", "wind-elemental-level-25",
        // Two old enemies that no spell called before, for the Dryad and the Wraith.
        "dryad-matriarch-level-18", "duskpine-wraith-level-69",
        // New ones.
        "greater-fire-spirit-level-13", "mana-golem-level-18", "storm-roc-level-50",
    ];

    [Fact]
    public void ThirtyThreeCreaturesAreMissing()
    {
        Assert.Equal(33, MissingCreatures.Distinct().Count());
        Assert.Equal(OldSpells.All.Values.SelectMany(spell => spell.GetProperty("effects").EnumerateArray()).Where(effect => effect.GetProperty("type").GetString() == "summon-friendly")
            .Select(effect => effect.GetProperty("enemyId").GetString()).Distinct().Order(StringComparer.Ordinal), MissingCreatures.Take(28).Order(StringComparer.Ordinal));
        // What the game's spells call is in the list, and nothing in it is there.
        using var data = BattleElementsRecordTests.Shipped();
        var called = SpellDataTests.Committed().Spells.Values.SelectMany(spell => SpellRecordTests.PartsOf(spell)).OfType<SpellPart.Summon>().Select(summon => summon.Creature).Distinct().ToList();
        Assert.Subset(MissingCreatures.ToHashSet(), called.ToHashSet());
        Assert.Contains("void-imp-monster-level-12", called);
        Assert.Empty(data.List("data/creatures"));
    }
}
