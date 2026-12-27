using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// What the spells' records can say and no rule does yet, each with the step of Docs/Game/Magic.md that brings it (GM7 step A8): the one place that
/// says so. A cast passes such a part over, and <see cref="Battles.Battle.WhyNotCast"/> refuses a spell that has one, so that nobody casts half a
/// spell for the whole; the tests alone may (<see cref="Battles.BattleRules.PlaysUnfinishedSpells"/>). A step that brings a rule takes its lines off. Once none is left this
/// file goes, with the refusal and the tests' switch.
/// </summary>
static class LaterSteps
{
    /// <summary>The kinds of parts.</summary>
    public static IReadOnlyDictionary<Type, string> Kinds { get; } = By(
        ("A9", [typeof(SpellPart.Drain), typeof(SpellPart.ManaBurn), typeof(SpellPart.Mana), typeof(SpellPart.GiveMana), typeof(SpellPart.ChangeStatus), typeof(SpellPart.SpendStatus),
            typeof(SpellPart.Dispel), typeof(SpellPart.WeaponAttack)]),
        ("A10", [typeof(SpellPart.Trigger), typeof(SpellPart.Charge), typeof(SpellPart.NextSpell)]),
        ("A11", [typeof(SpellPart.SpellGuard), typeof(SpellPart.HitGuard), typeof(SpellPart.DebuffGuard), typeof(SpellPart.DeathGuard), typeof(SpellPart.Images), typeof(SpellPart.DrawSpells),
            typeof(SpellPart.Link)]),
        ("A12", [typeof(SpellPart.RiseAgain), typeof(SpellPart.Revive), typeof(SpellPart.Defeat)]),
        ("A13", [typeof(SpellPart.SpellField), typeof(SpellPart.Hold), typeof(SpellPart.Dominate), typeof(SpellPart.Puppet), typeof(SpellPart.ShadowClone), typeof(SpellPart.Shape)]),
        ("A14", [typeof(SpellPart.Summon)]),
        ("A21", [typeof(SpellPart.Weather)]),
        ("A24", [typeof(SpellPart.ActionPoints), typeof(SpellPart.TurnMeter)]),
        // A boss's own: Nygheir's wounds and the storm of Talos.
        ("GM13", [typeof(SpellPart.SealWound), typeof(SpellPart.StormSurge)]));

    /// <summary>The effects a <see cref="SpellPart.Lasting"/> can hold that the battle puts on nobody for a while: those only spells have, and those that until now somebody only had by race, class or what is worn.</summary>
    public static IReadOnlyDictionary<Type, string> Effects { get; } = By(
        ("A9", [typeof(HealingManaPercent), typeof(HealingDisabled), typeof(DamageLifestealPercent), typeof(WeaponLifestealPercent), typeof(TurnStartMaxHpLossPercent)]),
        ("A11", [typeof(StatusImmune), typeof(SpeedLossImmune)]),
        ("A12", [typeof(DefeatChanceTimes), typeof(IncomingDefeatChanceTimes), typeof(DefeatImmune)]),
        ("A13", [typeof(DrainHealingPercent), typeof(DamageImmune), typeof(DebuffsWait)]),
        ("A14", [typeof(StatusFullAt), typeof(HealingGivenPercent), typeof(InterceptAllyAttackChance), typeof(LowHpFury)]),
        ("A24", [typeof(FleeDisabled), typeof(IncomingElementDamagePercent), typeof(IncomingAttackMissChance), typeof(DamageDealtPercent), typeof(Untargetable), typeof(MaxHpPercent),
            typeof(SpellcastingDisabled), typeof(IncomingWeaponHitPercent)]));

    static Dictionary<Type, string> By(params (string Step, Type[] Kinds)[] steps) =>
        steps.SelectMany(step => step.Kinds.Select(kind => (kind, step.Step))).ToDictionary(one => one.kind, one => one.Step);

    /// <summary>The step a part waits for; none: it is played. By its kind first, then by what else it says.</summary>
    public static string? Of(SpellPart part) => Kinds.GetValueOrDefault(part.GetType()) ?? part switch
    {
        SpellPart.Damage { DamagePercent: not null } or SpellPart.Damage { Ignores.Count: > 0 } or SpellPart.Damage { Element: SpellPart.Damage.LeastResisted } => "A9",
        SpellPart.Heal { DamagePercent: not null } or SpellPart.Heal { PaidPercent: not null } or SpellPart.Heal { SurplusPercent: not null } or SpellPart.Heal { Shared: true } => "A9",
        SpellPart.Barrier { DamagePercent: not null } or SpellPart.Barrier { PaidPercent: not null } or SpellPart.Barrier { SurplusPercent: not null } => "A9",
        SpellPart.Barrier { While.Count: > 0 } => "A11",
        SpellPart.PutStatus { OfElement: true } => "A9",
        SpellPart.PutStatus { While.Count: > 0 } or SpellPart.PutStatus { BossResistsPercent: not null } => "A13",
        SpellPart.Lasting lasting => Effects.GetValueOrDefault(lasting.Effect.GetType()),
        _ => null,
    } ?? Asked(part).Select(Of).OfType<string>().FirstOrDefault() ?? (SpellRules.MoreOf(part).Any(more => more.Per == SpellMore.EnemiesDefeated) ? "A12" : null);

    // The conditions it asks itself.
    static IEnumerable<SpellCondition> Asked(SpellPart part) => SpellRules.MoreOf(part).Select(more => more.When).Prepend(part.When).OfType<SpellCondition>();

    static string? Of(SpellCondition condition) => condition switch
    {
        { NoBuff: true } => "A9",
        { AttackKinds.Count: > 0 } => "A10",
        { Resisted: true } => "A13",
        _ => null,
    };

    /// <summary>The steps a cast waits for: what the spell costs beside AP, Mana and HP, and each of the <paramref name="parts"/> it would play, with those inside.</summary>
    public static IReadOnlyList<string> Of(Spell spell, IReadOnlyList<SpellPart> parts)
    {
        static IEnumerable<string?> In(SpellPart part) => part.Parts.SelectMany(In).Prepend(Of(part));
        return [.. parts.SelectMany(In).Prepend(spell.UsesFallen is null ? null : "A12").OfType<string>().Distinct()];
    }
}
