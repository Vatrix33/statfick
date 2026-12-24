using Statventure.Records;

namespace Statventure.Game.Data.Effects;

// The two effect kinds of the classes that have to do with how fighters nobody leads choose (GM5 step A10; Docs/Game/Combat.md,
// "How it works", step A10), tags 243–244. Their battle side is Battles/Mind/Battle.Minds.cs.
[Subtype(243, typeof(TargetPriorityFlat))]
[Subtype(244, typeof(ReadIntent))]
public abstract partial record Effect;

/// <summary>
/// <c>target-priority-flat</c>: enemies who choose for themselves turn against its bearer more or less gladly, as long as somebody
/// else of its side stands (Low Profile and Vanish, combat.js 5123–5124). It hides nobody: they can still choose it.
/// </summary>
[Record("effect.target-priority-flat", 1)]
[Kind("Draws less attention")]
[Help("Enemies rather turn against others of its side, as long as one of them (no summon) stands. They can still choose it.")]
public sealed record TargetPriorityFlat : Effect
{
    [Field(1)]
    [Help("Added to what striking it is worth to an enemy (below 0: less). Beside that: 2 for each HP an attack of 2 Action Points takes, 36 for a certain fall.")]
    public double Amount { get; init; }
}

/// <summary><c>read-intent</c>: the user learns what the target would do next as things stand (Read Intent, combat.js 4636–4638).</summary>
[Record("effect.read-intent", 1)]
[Kind("Reads an intent")]
[Help("Tells what the target would do first in its next turn as things stand. It may still do something else once they change.")]
public sealed record ReadIntent : Effect;
