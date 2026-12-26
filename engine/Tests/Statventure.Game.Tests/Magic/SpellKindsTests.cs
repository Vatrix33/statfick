using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;
using static Statventure.Game.Tests.ClassScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// What the spells' records say and nothing does yet (GM7 step A3; Docs/Game/Magic.md, "Steps"): two lists, so that nothing is forgotten.
/// Every step that gives a kind its rule takes it off the first, and step B3, with the summoned creatures, empties the second.
/// </summary>
public class SpellKindsTests
{
    /// <summary>
    /// The kinds of <c>spell.part</c> that no rule knows, and the kinds of <c>effect</c> that a battle doesn't put on anybody for a while yet (those only spells
    /// have, and those that somebody only had by race, class or what is worn), by the step that brings the rule.
    /// </summary>
    internal static IReadOnlyDictionary<string, Type> NoRuleYet { get; } = new (string Step, Type[] Kinds)[]
    {
        ("A8", [typeof(SpellPart.Damage), typeof(SpellPart.Heal), typeof(SpellPart.PutStatus), typeof(SpellPart.Cure)]),
        ("A9", [typeof(SpellPart.Drain), typeof(SpellPart.ManaBurn), typeof(SpellPart.Mana), typeof(SpellPart.GiveMana), typeof(SpellPart.Barrier), typeof(SpellPart.ChangeStatus),
            typeof(SpellPart.SpendStatus), typeof(SpellPart.EndStatuses), typeof(SpellPart.Dispel), typeof(SpellPart.WeaponAttack),
            typeof(HealingManaPercent), typeof(HealingDisabled), typeof(DamageLifestealPercent), typeof(WeaponLifestealPercent), typeof(TurnStartMaxHpLossPercent)]),
        ("A10", [typeof(SpellPart.Trigger), typeof(SpellPart.Charge), typeof(SpellPart.NextSpell)]),
        ("A11", [typeof(SpellPart.SpellGuard), typeof(SpellPart.HitGuard), typeof(SpellPart.DebuffGuard), typeof(SpellPart.DeathGuard), typeof(SpellPart.Images), typeof(SpellPart.DrawSpells),
            typeof(SpellPart.Link), typeof(StatusImmune), typeof(SpeedLossImmune)]),
        ("A12", [typeof(SpellPart.RiseAgain), typeof(SpellPart.Revive), typeof(SpellPart.Defeat), typeof(DefeatChanceTimes), typeof(IncomingDefeatChanceTimes), typeof(DefeatImmune)]),
        ("A13", [typeof(SpellPart.SpellField), typeof(SpellPart.Hold), typeof(SpellPart.Dominate), typeof(SpellPart.Puppet), typeof(SpellPart.ShadowClone), typeof(SpellPart.Shape),
            typeof(DrainHealingPercent), typeof(DamageImmune), typeof(DebuffsWait)]),
        ("A14", [typeof(SpellPart.Summon), typeof(StatusFullAt), typeof(HealingGivenPercent), typeof(InterceptAllyAttackChance), typeof(LowHpFury)]),
        ("A21", [typeof(SpellPart.Weather)]),
        ("A24", [typeof(SpellPart.Lasting), typeof(SpellPart.ActionPoints), typeof(SpellPart.TurnMeter), typeof(FleeDisabled), typeof(IncomingElementDamagePercent), typeof(IncomingAttackMissChance),
            typeof(DamageDealtPercent), typeof(Untargetable), typeof(MaxHpPercent), typeof(SpellcastingDisabled), typeof(IncomingWeaponHitPercent)]),
        // A boss's own: Nygheir's wounds and the storm of Talos.
        ("GM13", [typeof(SpellPart.SealWound), typeof(SpellPart.StormSurge)]),
    }.SelectMany(step => step.Kinds.Select(kind => (Name: $"{step.Step}: {RecordShape.Of(kind).Name}", kind))).ToDictionary(entry => entry.Name, entry => entry.kind);

    /// <summary>The kinds that have a rule: none before step A8, so every kind is in the list. A step that brings one takes it off and names it here.</summary>
    static IReadOnlyList<Type> HaveARule { get; } = [];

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

    /// <summary>
    /// The creatures that spells call and the game doesn't have: 31 for the 34 summon spells (four of them call an Undead Thrall), and those of War
    /// Horn and Imp Retinue. By the old enemies' ids; three are new, and each gets an id like
    /// those with the spell that calls it (steps A5 and A6). Their files are GM9's (GM7-10), and from step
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
        "greater-fire-spirit-level-13", "mana-golem-level-18", "Storm Roc",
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
