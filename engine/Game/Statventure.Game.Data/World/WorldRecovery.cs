using Statventure.Game.Data.Actors;

namespace Statventure.Game.Data.World;

/// <summary>What passing time gives the hero back (GM4 step C1; the old <c>advanceWorldTime</c>).</summary>
public static class WorldRecovery
{
    /// <summary>
    /// The hero after so many full hours: for each a twentieth of their most HP and Mana, floored and at least 1, up to that. No HP for a race
    /// that can't be healed. The same sheet when no hour was struck.
    /// </summary>
    public static ActorSheet After(ActorSheet hero, SheetContext context, double hours)
    {
        if (!(hours > 0))
            return hero;
        int Given(double now, double most) => JsNumbers.ToInt(now + Math.Max(1, Math.Floor(most * 0.05)) * hours);
        return ActorRules.Settle(hero with
        {
            Hp = ActorRules.RaceTotalsOf(hero, context).HealingDisabled ? hero.Hp : Given(hero.Hp, ActorRules.MaxHp(hero, context)),
            Mana = Given(hero.Mana, ActorRules.MaxMana(hero, context)),
        }, context);
    }
}
