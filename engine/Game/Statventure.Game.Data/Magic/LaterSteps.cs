using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// What the spells' records can say and no rule does yet, each with the step of Docs/Game/Magic.md that brings it (GM7 step A8): the one place that
/// says so. A cast passes such a part over, and <see cref="Battle.WhyNotCast"/> refuses a spell that has one, so that nobody casts half a
/// spell for the whole; the tests alone may (<see cref="BattleRules.PlaysUnfinishedSpells"/>). A step that brings a rule takes its lines off. Once none is left this
/// file goes, with the refusal and the tests' switch.
/// </summary>
static class LaterSteps
{
    /// <summary>The kinds of parts.</summary>
    public static IReadOnlyDictionary<Type, string> Kinds { get; } = By(
        ("A11", [typeof(SpellPart.SpellGuard), typeof(SpellPart.HitGuard), typeof(SpellPart.DebuffGuard), typeof(SpellPart.DeathGuard), typeof(SpellPart.Images), typeof(SpellPart.DrawSpells),
            typeof(SpellPart.Link)]),
        ("A12", [typeof(SpellPart.RiseAgain), typeof(SpellPart.Revive), typeof(SpellPart.Defeat)]),
        ("A13", [typeof(SpellPart.SpellField), typeof(SpellPart.Hold), typeof(SpellPart.Dominate), typeof(SpellPart.Puppet), typeof(SpellPart.ShadowClone), typeof(SpellPart.Shape)]),
        ("A21", [typeof(SpellPart.Weather)]),
        // A boss's own: Nygheir's wounds and the storm of Talos.
        ("GM13", [typeof(SpellPart.SealWound), typeof(SpellPart.StormSurge)]));

    /// <summary>The effects a <see cref="SpellPart.Lasting"/> can hold that the battle puts on nobody for a while: those only spells have, and those that until now somebody only had by race, class or what is worn.</summary>
    public static IReadOnlyDictionary<Type, string> Effects { get; } = By(
        ("A11", [typeof(StatusImmune), typeof(SpeedLossImmune)]),
        ("A12", [typeof(DefeatChanceTimes), typeof(IncomingDefeatChanceTimes), typeof(DefeatImmune)]),
        ("A13", [typeof(DrainHealingPercent), typeof(DamageImmune), typeof(DebuffsWait)]));

    static Dictionary<Type, string> By(params (string Step, Type[] Kinds)[] steps) =>
        steps.SelectMany(step => step.Kinds.Select(kind => (kind, step.Step))).ToDictionary(one => one.kind, one => one.Step);

    /// <summary>The step a part waits for; none: it is played. By its kind first, then by what else it says.</summary>
    public static string? Of(SpellPart part) => Kinds.GetValueOrDefault(part.GetType()) ?? part switch
    {
        SpellPart.Barrier { While.Count: > 0 } => "A11",
        // What one who was called does as it falls is played.
        SpellPart.Trigger { At: SpellPart.Trigger.EnemyFalls } or SpellPart.Trigger { At: SpellPart.Trigger.Falls, To: not SpellPart.Summoned } => "A12",
        SpellPart.Summon { FromFallen: true } => "A12",
        // What waits for a step of its own is named by that alone.
        SpellPart.Summon { While: { } held } when held.Any(one => Of(one) is null && !Battle.CanHold(one)) => "GM9",
        SpellPart.PutStatus { While.Count: > 0 } or SpellPart.PutStatus { BossResistsPercent: not null } => "A13",
        SpellPart.Lasting lasting => Effects.GetValueOrDefault(lasting.Effect.GetType()),
        _ => null,
    } ?? Asked(part).Select(Of).OfType<string>().FirstOrDefault() ?? (SpellRules.MoreOf(part).Any(more => more.Per == SpellMore.EnemiesDefeated) ? "A12" : null);

    // The conditions it asks itself.
    static IEnumerable<SpellCondition> Asked(SpellPart part) => SpellRules.MoreOf(part).Select(more => more.When).Prepend(part.When).OfType<SpellCondition>();

    static string? Of(SpellCondition condition) => condition switch
    {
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
