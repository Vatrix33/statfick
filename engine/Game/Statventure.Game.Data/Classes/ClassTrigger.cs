using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Data.Classes;

/// <summary>
/// What a passive or a skill does when something happens (record <c>class.trigger</c>; GM5 step A8): the moment, a condition, and the effects
/// that are put on somebody then. The old game had a list for each moment of a skill (<c>onActivateEffects</c>,
/// <c>onHitEffects</c>, <c>afterAttackEffects</c>, <c>onExpireEffects</c>) and a kind for each of a passive's
/// (<c>poison-on-hit</c>, <c>kill-turn-advance</c>, <c>summon-death-resource-percent</c>, <c>low-health-random-summon</c>,
/// <c>combat-start-random-animal</c>).
/// </summary>
[Record("class.trigger", 1)]
[Help("What is done when something happens: the moment and the effects that are put on somebody then.")]
public sealed record ClassTrigger
{
    /// <summary>The skill is used.</summary>
    public const string Use = "use";
    /// <summary>A strike of its bearer's lands; a skill's only while it runs, with its weapon in the first hand. The struck one is the target.</summary>
    public const string Hit = "hit";
    /// <summary>As <see cref="Hit"/>, a critical one.</summary>
    public const string CriticalHit = "critical-hit";
    /// <summary>An attack the skill ran for is over, hit or miss.</summary>
    public const string AfterAttack = "after-attack";
    /// <summary>The skill's run is over: its turns, its attacks, or the damage it waited for.</summary>
    public const string End = "end";
    /// <summary>The battle begins.</summary>
    public const string BattleStart = "battle-start";
    /// <summary>An enemy, no summon, fell by its bearer or a summon of its bearer's. The fallen is the target.</summary>
    public const string Kill = "kill";
    /// <summary>An enemy, no summon, fell, whoever did it. The fallen is the target.</summary>
    public const string EnemyFalls = "enemy-falls";
    /// <summary>One its bearer summoned fell.</summary>
    public const string SummonFalls = "summon-falls";
    /// <summary>Damage left its bearer below a share of its HP (<see cref="ThresholdPercent"/>), once a day: it rests as a daily skill does (<see cref="ClassKit.Resting"/>).</summary>
    public const string LowHp = "low-hp";

    /// <summary>The moments with an enemy as their target that nobody picks: the one struck, the fallen.</summary>
    static readonly string[] WithTarget = [Hit, CriticalHit, Kill, EnemyFalls];

    /// <summary>The moments only a skill has.</summary>
    public static IReadOnlyList<string> OfSkills { get; } = [Use, AfterAttack, End];

    [Field(1)] [Help("When: the skill is used (use), a strike lands (hit, critical-hit), an attack is over (after-attack), the skill's run is over (end), the battle begins (battle-start), an enemy falls by it or its summons (kill) or by anybody (enemy-falls), one it summoned falls (summon-falls), or damage leaves it below a share of its HP (low-hp, once a day).")]
    [Choices(Use, Hit, CriticalHit, AfterAttack, End, BattleStart, Kill, EnemyFalls, SummonFalls, LowHp)]
    public string When { get; init; } = Use;
    [Field(2)] [Help("For low-hp: below this share of maximum HP.")] [Unit("%")] public double ThresholdPercent { get; init; }
    [Field(3)] [Help("Only if this holds (not set: always).")] public EffectCondition? While { get; init; }
    [Field(4)] [Help("Of those who would receive the effects only these races, by id (none: every race).")] public IReadOnlyList<string> Races { get; init; } = [];
    [Field(5)] [Help("What is put on whom. A chosen enemy or ally (target, friendly-target) is whom the user picks for the skill; of a hit the target is the one struck, of an enemy's fall (kill, enemy-falls) the fallen. At no other moment is there one.")] public IReadOnlyList<AppliedEffect> Effects { get; init; } = [];

    /// <summary>
    /// A share where it is asked for and only there, and an effect at least; each for somebody the moment has (what is for nobody a battle
    /// passes over), and no strike set off by a strike, which would set off the next.
    /// </summary>
    [Check]
    static void Fires(ClassTrigger trigger, CheckContext check)
    {
        if (trigger.When == LowHp != trigger.ThresholdPercent > 0)
            check.Report(RecordPath.Root.Field("thresholdPercent"), trigger.When == LowHp ? "low-hp needs a share of the HP above 0" : $"{trigger.When} doesn't look at the HP: its condition can");
        if (trigger.Effects.Count == 0)
            check.Report(RecordPath.Root.Field("effects"), "a trigger puts something on somebody");
        for (var i = 0; i < trigger.Effects.Count && trigger.When != Use; i++)
        {
            var (applied, at) = (trigger.Effects[i], RecordPath.Root.Field("effects").Index(i));
            if (applied.Recipient == AppliedEffect.FriendlyTarget || applied.Recipient == AppliedEffect.Target && !WithTarget.Contains(trigger.When))
                check.Report(at.Field("recipient"), $"{trigger.When} has no {applied.Recipient}: an ally is only picked as a skill is used, an enemy too, or it is struck or falls");
            if (applied.Effect is WeaponStrike && trigger.When is Hit or CriticalHit)
                check.Report(at.Field("effect"), $"{applied.Effect.Type} at a {trigger.When} would set itself off again and again: a hit's own echo is {Effect.TypeOf(typeof(EchoWeaponHit))}");
        }
    }
}
