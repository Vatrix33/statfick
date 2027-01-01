using Statventure.Game.Data.Magic;

namespace Statventure.Game.Data.Battles;

// A fighter as the caster of its spells (GM7 step A7; the old timedSpellPercent and what cast and forecastSpell* worked out beside it, combat.js
// 430–452 and 4283–4293). Casting is Battle.Casting.cs' (A8).
public sealed partial class Battle
{
    /// <summary>
    /// The fighter as a caster now: as outside a battle, but with the attributes the battle shows (GM5-5: its allies' and its own auras count,
    /// R 11), with what lasts on it and the weather, and with a skill that makes all it does stronger.
    /// </summary>
    public SpellCaster CasterOf(Fighter fighter) =>
        SpellCaster.Of(fighter.Sheet, ContextOf(fighter), Rules.Items, AttributesOf(fighter)) with
        {
            BattlePower = [.. Lasting<BattleEffect.SpellPowerPercent>(fighter).Select(more => new SpellPercent(more.Amount, more.Spells)), .. OfTheNext(fighter, next => next.PowerPercent)],
            BattleCost = [.. Lasting<BattleEffect.SpellCostPercent>(fighter).Select(less => new SpellPercent(less.Amount, less.Spells)), .. OfTheNext(fighter, next => -next.ManaPercent)],
            BattleFactor = FocusOf(fighter),
            Statuses = Rules.Elements.Statuses,
        };
}
