using Statventure.Records;

namespace Statventure.Game.Data.Effects;

/// <summary>
/// An effect as something applies it (record <c>effect.applied</c>, a part of a consumable's; GM6 step A2, GM6-P6): the effect
/// itself, who receives it (the old <c>recipient</c>), for how many turns (the old <c>durationTurns</c>, counted in the
/// receiver's own turns, GM5-16) and what follows as it ends (the old <c>aftermath</c>). The permanent effects of races and
/// items are the bare <see cref="Effects.Effect"/>. The checks are what the old game refused to use (<c>effectsUsable</c>,
/// combat.js 2855–2879), and that a duration stands where the kind lasts and only there.
/// </summary>
[Record("effect.applied", 1)]
[Help("An effect that is put on somebody: what it does, who receives it and for how many turns.")]
public sealed record AppliedEffect
{
    /// <summary>Whoever uses the item.</summary>
    public const string Self = "self";
    /// <summary>The user or an ally, whom the user picks.</summary>
    public const string FriendlyTarget = "friendly-target";
    /// <summary>The enemy the user picks.</summary>
    public const string Target = "target";
    /// <summary>The user's whole side.</summary>
    public const string AllAllies = "all-allies";
    /// <summary>Every enemy.</summary>
    public const string AllEnemies = "all-enemies";
    /// <summary>Whoever was summoned to the user's side, by whomever.</summary>
    public const string Summons = "summons";

    [Field(1)] [Help("What it does.")] public required Effect Effect { get; init; }
    [Field(2)] [Help("recipient: who receives it: the user (self), the user or a chosen ally (friendly-target), a chosen enemy (target), the whole party (all-allies), every enemy (all-enemies) or whoever was summoned to the user's side (summons).")]
    [Choices(Self, FriendlyTarget, Target, AllAllies, AllEnemies, Summons)]
    public string Recipient { get; init; } = Self;
    [Field(3)] [Help("durationTurns: how many of its own turns the receiver has it (not set for what acts at once: healing, restoring, curing, a loss of Action Points, a trap; and for what only hits end).")] [Unit("turns")]
    public int? DurationTurns { get; init; }
    [Field(4)] [Help("aftermath: what follows as it ends (nothing keeps it off).")] public IReadOnlyList<EffectAftermath> Aftermath { get; init; } = [];

    /// <summary>
    /// The kinds that can be applied: the old battle's <c>supportedEffects</c> (combat.js 2792–2804) as far as the union has them,
    /// each true when it lasts for turns and false when it acts at once (a trap is laid at once and waits, no turn ends it).
    /// </summary>
    public static IReadOnlyDictionary<Type, bool> Kinds { get; } = new Dictionary<Type, bool>
    {
        [typeof(Heal)] = false, [typeof(RestoreMana)] = false, [typeof(Cure)] = false, [typeof(RootAp)] = false,
        [typeof(TrapSpring)] = false, [typeof(TrapSpellRune)] = false, [typeof(TrapSentry)] = false, [typeof(TrapTripwire)] = false,
        [typeof(TrapSmoke)] = false, [typeof(TrapFrostGlyph)] = false, [typeof(TrapWeightedNet)] = false, [typeof(TrapGravityWell)] = false,
        [typeof(PoisonDot)] = true, [typeof(StunChance)] = true, [typeof(StatPercent)] = true, [typeof(AllStatsPercent)] = true,
        [typeof(StatPermanentPercent)] = true, [typeof(DefensePercent)] = true, [typeof(DefensePermanentPercent)] = true,
        [typeof(SpellPowerPercent)] = true, [typeof(SpellCostPercent)] = true, [typeof(WeaponHitPercent)] = true,
        [typeof(CritChancePercent)] = true, [typeof(CritDamagePercent)] = true, [typeof(ArmorPiercePercent)] = true,
        [typeof(OutgoingAttackDamagePercent)] = true, [typeof(EliteDamagePercent)] = true, [typeof(IncomingWeaponDamagePercent)] = true,
        [typeof(IncomingSpellDamagePercent)] = true, [typeof(IncomingSpellMissChance)] = true, [typeof(IncomingRaceDamagePercent)] = true,
        [typeof(ElementResistancePercent)] = true, [typeof(HealingReceivedPercent)] = true, [typeof(TurnStartRestorePercent)] = true,
        [typeof(TurnStartAp)] = true, [typeof(ControlImmune)] = true, [typeof(DebuffImmune)] = true, [typeof(BarrierPercent)] = true,
        [typeof(RiseAgainPercent)] = true, [typeof(Undying)] = true,
        // The classes' (GM5 step A8).
        [typeof(StunFor)] = true, [typeof(ClassPoison)] = true, [typeof(DuelLock)] = true, [typeof(GuardAlly)] = true, [typeof(AllStatsPercentPerBloodSupply)] = true,
        [typeof(IncomingAttackDamagePercent)] = true, [typeof(IncomingWeaponHitAlways)] = true, [typeof(TauntChance)] = true,
        [typeof(SkillDamage)] = false, [typeof(SkillHeal)] = false, [typeof(SkillMana)] = false, [typeof(DamageMaxManaPercent)] = false, [typeof(WeaponStrike)] = false,
        [typeof(ShiftTurnMeter)] = false, [typeof(Dispel)] = false, [typeof(StealWeapon)] = false, [typeof(GainBloodSupplies)] = false, [typeof(SetResources)] = false,
        [typeof(RefreshSkills)] = false, [typeof(SpreadAffliction)] = false, [typeof(MarkTarget)] = false, [typeof(PredictAction)] = false, [typeof(RaiseStandard)] = false,
        [typeof(SummonCreature)] = false, [typeof(SummonAnimals)] = false,
        // The two that have to do with how others choose (GM5 step A10).
        [typeof(TargetPriorityFlat)] = true, [typeof(ReadIntent)] = false,
    };

    /// <summary>A kind that can be applied, its values as the old battle took them, a duration where it lasts and only there, a Sentry Trap laid around whom the user picks (combat.js 2872), an aftermath only of what lasts.</summary>
    [Check]
    static void Usable(AppliedEffect applied, CheckContext check)
    {
        var at = RecordPath.Root.Field("effect");
        if (Values(applied.Effect, at, check) is not { } lasts)
            return;
        var turns = RecordPath.Root.Field("durationTurns");
        if (lasts && applied.DurationTurns is not >= 1 && !(applied is { DurationTurns: null, Effect: IncomingAttackDamagePercent { Hits: > 0 } }))
            check.Report(turns, $"{applied.Effect.Type} lasts: give it 1 turn or more");
        if (!lasts && applied.DurationTurns is not null)
            check.Report(turns, $"{applied.Effect.Type} acts at once: it has no turns");
        if (!lasts && applied.Aftermath.Count > 0)
            check.Report(RecordPath.Root.Field("aftermath"), $"{applied.Effect.Type} acts at once: nothing follows as it ends");
        if (applied.Effect is TrapSentry && applied.Recipient != FriendlyTarget)
            check.Report(RecordPath.Root.Field("recipient"), $"a Sentry Trap is laid around whom the user picks: {FriendlyTarget}");
    }

    /// <summary>Reports each number of <paramref name="effect"/> that isn't one.</summary>
    internal static void Finite(Effect effect, RecordPath at, CheckContext check)
    {
        foreach (var field in RecordShape.Of(effect.GetType()).Fields)
            if (field.Get(effect) is double number && !double.IsFinite(number))
                check.Report(at.Field(field.JsonName), $"the {field.JsonName} is a number");
    }

    /// <summary>
    /// Reports what the old battle refused of an effect that is applied (combat.js 2855–2879): a kind it can't apply, a number that
    /// isn't one, a share or a cap below 0, a target that isn't an attribute's or a defence's. Whether the kind lasts, or null
    /// for a kind that can't be applied.
    /// </summary>
    internal static bool? Values(Effect effect, RecordPath at, CheckContext check)
    {
        if (!Kinds.TryGetValue(effect.GetType(), out var lasts))
        {
            check.Report(at, $"{effect.Type} is an effect of a race or of what is worn: it can't be put on somebody for a while");
            return null;
        }
        Finite(effect, at, check);
        void NotBelowZero(double number, string field)
        {
            if (number < 0)
                check.Report(at.Field(field), $"the {field} is 0 or more, not {JsValues.ToJsString(number)}");
        }
        void OneOf(string target, IReadOnlyList<string> known, string kind)
        {
            if (!known.Contains(target, StringComparer.Ordinal))
                check.Report(at.Field("target"), $"\"{target}\" isn't {kind}: {string.Join(", ", known)}");
        }
        switch (effect)
        {
            case Heal e:
                NotBelowZero(e.MaxPercent, "maxPercent");
                break;
            case RestoreMana e:
                NotBelowZero(e.MaxPercent, "maxPercent");
                break;
            case TrapSpring e:
                NotBelowZero(e.Cap, "cap");
                break;
            case TrapSentry e:
                NotBelowZero(e.Cap, "cap");
                break;
            case TrapFrostGlyph e when !(e.DurationTurns >= 1 && e.DurationTurns == Math.Floor(e.DurationTurns)):
                check.Report(at.Field("durationTurns"), "the enemy is slowed for a whole number of turns, 1 or more");
                break;
            case StatPercent e:
                OneOf(e.Target, AttributeKeys.All, "an attribute");
                break;
            case StatPermanentPercent e:
                OneOf(e.Target, AttributeKeys.All, "an attribute");
                break;
            case ElementResistancePercent { Element.Length: > 0 }:
                check.Report(at.Field("element"), "the elements of an effect put on somebody are its elements list (none: every element); this field is an artifact's");
                break;
            case DefensePermanentPercent e:
                OneOf(e.Target, DefenseKeys.All, "a defence");
                break;
        }
        return lasts;
    }
}

/// <summary>
/// What an effect leaves behind as it ends (record <c>effect.aftermath</c>, a part of <see cref="AppliedEffect"/>; the old
/// <c>aftermath</c>, Elixir of Ascendance's toll), on the one who had it; neither an immunity nor a cure helps.
/// </summary>
[Record("effect.aftermath", 1)]
[Help("What follows as an effect ends, on the one who had it.")]
public sealed record EffectAftermath
{
    [Field(1)] [Help("What it does.")] public required Effect Effect { get; init; }
    [Field(2)] [Help("durationTurns: how many of its own turns it lasts.")] [Unit("turns")] public int DurationTurns { get; init; } = 1;

    /// <summary>A kind that lasts, with its values as the old battle took them, for 1 turn or more.</summary>
    [Check]
    static void Usable(EffectAftermath aftermath, CheckContext check)
    {
        var at = RecordPath.Root.Field("effect");
        if (AppliedEffect.Values(aftermath.Effect, at, check) is false)
            check.Report(at, $"{aftermath.Effect.Type} acts at once: what follows an effect lasts for turns");
        if (aftermath.DurationTurns < 1)
            check.Report(RecordPath.Root.Field("durationTurns"), "it lasts 1 turn or more");
    }
}
