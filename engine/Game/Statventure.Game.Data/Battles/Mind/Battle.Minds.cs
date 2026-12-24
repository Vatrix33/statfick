using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Battles;

// What classes do with the way fighters nobody leads choose (GM5 step A10; the kinds are Effects/MindEffects.cs').
public sealed partial class Battle
{
    /// <summary>
    /// What a fighter's own effects add to how gladly an enemy turns against it (<see cref="TargetPriorityFlat"/>): nothing unless
    /// somebody else of its side stands who is no summon.
    /// </summary>
    internal double AttentionOn(Fighter fighter) =>
        AlliesOf(fighter).Any(ally => ally != fighter && ally.SummonedBy is null) ? ClassTotal<TargetPriorityFlat>(fighter, effect => effect.Amount) : 0;

    /// <summary>Whether weapons do more to a fighter for a while, or can't miss it.</summary>
    internal bool IsExposed(Fighter fighter) =>
        fighter.Effects.Any(timed => timed.Effect.Of<BattleEffect.WeaponPowerTakenPercent>().Any(open => open.Amount > 0)) || ClassEffects<IncomingWeaponHitAlways>(fighter).Any();

    /// <summary>
    /// What a fighter would do first in its next turn if nothing changed until then; none: it would end it, or loses it. Of
    /// a hero it is what one who chose for itself would do.
    /// </summary>
    internal Choice? IntentOf(Fighter fighter)
    {
        var ahead = Ahead();
        var copy = ahead.Find(fighter.Id)!;
        return ahead.NextTurnOf(copy) is { } points ? Mind.Choices(ahead.InTurnOf(copy, points)).FirstOrDefault() : null;
    }

    // Nobody looks on where an action is only tried, and one who weighed reading a mind would have to read its own in it.
    void ReadMind(Fighter user, Fighter fighter, Cause cause)
    {
        if (_copied)
            return;
        var intent = IntentOf(fighter);
        Tell(new IntentRead(user.Id, fighter.Id, intent?.Kind, intent?.Name, intent?.Target, cause));
    }
}
