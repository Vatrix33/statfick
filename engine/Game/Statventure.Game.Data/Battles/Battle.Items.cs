using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

// Items used in a battle: potions, poisons, traps (GM5 step A5; the old useItem and throwPoison, combat.js 4414–4464;
// Docs/Game/Survey/combat-rules-b.md, 1). What their effects do is in Battle.Applied.cs. An ingredient is only eaten by an
// Assimilator, whose class is GM8's: until then it is no item for a battle.
public sealed partial class Battle
{
    /// <summary>The Action Points an item costs.</summary>
    public const double ItemCost = 1;

    /// <summary>How many traps the fighter may have laid at once, itself and its whole side: 1, and what its artifacts, race and classes add.</summary>
    public int TrapLimitOf(Fighter fighter)
    {
        var context = ContextOf(fighter);
        return JsNumbers.ToInt(Math.Max(0, 1 + Math.Floor(context.Artifacts(fighter.Sheet).TrapLimitFlat + ActorRules.RaceTotalsOf(fighter.Sheet, context).TrapLimitFlat
            + context.Classes(fighter.Sheet).TrapLimitFlat)));
    }

    /// <summary>How many traps wait around the living of a side.</summary>
    public int TrapsOf(BattleSide side) =>
        _fighters.Where(fighter => fighter.Alive && fighter.Side == side).Sum(fighter => fighter.Effects.Count(timed => timed.Effect is BattleEffect.Trap));

    /// <summary>
    /// Why the one whose turn it is can't use an item it carries, by the item's id, on <paramref name="target"/>; none: it can.
    /// A poison for one enemy needs a living one, a potion or a trap for one of the user's side a living one of it (the user
    /// too); nothing else looks at the target.
    /// </summary>
    public Refusal? WhyNotUse(string item, Fighter? target = null)
    {
        if (WhyNotAct(0, ActionRestriction.Item) is { } why)
            return why;
        var user = Current!;
        if (!user.Sheet.GearOrEmpty.Items.Contains(item))
            return Refusal.NotCarried;
        if (Rules.Items.Get(item)?.Consumable is not { Effects: { Count: > 0 } effects })
            return Refusal.NotForBattle;
        bool Needs(string recipient) => effects.Any(applied => applied.Recipient == recipient);
        if (Needs(AppliedEffect.Target) && (target is null || !OpponentsOf(user).Contains(target))
            || Needs(AppliedEffect.FriendlyTarget) && (target is null || !AlliesOf(user).Contains(target)))
            return Refusal.NoTarget;
        if (effects.Count(applied => TrapIn(applied.Effect) is not null) is > 0 and var laid && TrapsOf(user.Side) + laid > TrapLimitOf(user))
            return Refusal.TooManyTraps;
        return WhyNotAct(ItemCost, ActionRestriction.Item);
    }

    /// <summary>
    /// The one whose turn it is drinks, hands over, throws or lays an item, which is used up. It may do nothing (GM5-10: a
    /// healing potion at full HP). One that can't be used (<see cref="WhyNotUse"/>) throws, and nothing was drawn or paid.
    /// </summary>
    public IReadOnlyList<BattleEvent> Use(string item, Fighter? target = null) => Happened(() =>
    {
        var user = Pay(ItemCost, WhyNotUse(item, target), $"using {item}");
        var used = Rules.Items.Get(item)!;
        var effects = Strengthened(user, used);
        Acted(user, ActionRestriction.Item);
        // Whether it is used up: some classes keep one now and then, a trap or anything; the others draw all the same (GM5-P4).
        if (!Roll(RetentionOf(user, effects)))
            TakeOut(user, item);
        var chosen = effects.Any(applied => applied.Recipient is AppliedEffect.Target or AppliedEffect.FriendlyTarget);
        Tell(new ItemUsed(user.Id, chosen ? target!.Id : null, Of(used), ActionPoints));
        if (used.Consumable.Use == ItemConsumable.Poison)
            Throw(user, target, used, effects);
        else
            foreach (var applied in effects)
                Apply(user, target, applied, SourceOf(used));
    });

    // The chance in percent that an item isn't used up: a trap's, or that of everything else.
    double RetentionOf(Fighter user, IReadOnlyList<AppliedEffect> effects) => effects.Any(applied => TrapIn(applied.Effect) is not null)
        ? ClassTotal<TrapRetentionChance>(user, effect => effect.Amount) : ClassTotal<ConsumableRetentionChance>(user, effect => effect.Amount);

    // What an item does in this one's hand: what heals or restores Mana does more by the classes of its side.
    IReadOnlyList<AppliedEffect> Strengthened(Fighter user, GameItem item)
    {
        var effects = item.Consumable!.Effects;
        if (ClassTotal<ConsumablePowerPercent>(user, effect => effect.Amount) is not (not 0 and var percent))
            return effects;
        var factor = 1 + percent / 100;
        return [.. effects.Select(applied => applied.Effect switch
        {
            Heal heal => applied with { Effect = heal with { Amount = heal.Amount * factor, MaxPercent = heal.MaxPercent * factor } },
            RestoreMana mana => applied with { Effect = mana with { Amount = mana.Amount * factor, MaxPercent = mana.MaxPercent * factor } },
            _ => applied,
        })];
    }

    // One copy leaves the pack, the first, and with the last one its star.
    static void TakeOut(Fighter fighter, string item) =>
        fighter.Sheet = fighter.Sheet with { Gear = fighter.Sheet.GearOrEmpty.Without(item) };

    // A poison strikes one enemy, or everyone who can act if any part of it is for all; whoever it strikes gets all of it, a
    // boss at half strength, but for the Action Points it takes (GM5-194), which is said as of the whole of it.
    void Throw(Fighter user, Fighter? target, GameItem poison, IReadOnlyList<AppliedEffect> effects)
    {
        var struck = effects.Any(applied => applied.Recipient == AppliedEffect.AllEnemies) ? [.. WithinReachOf(user).Where(foe => !foe.Traits.Inert)] : new List<Fighter> { target! };
        foreach (var foe in struck)
            foreach (var applied in effects)
                Apply(user, foe, applied with { Recipient = AppliedEffect.Target }, SourceOf(poison, halved: foe.Traits.Boss && applied.Effect is not RootAp));
    }

    static Source SourceOf(GameItem item, bool halved = false) =>
        halved ? new($"item:{item.Id}:half", Of(item) with { Name = $"{item.Name} (half strength)" }, true) : new($"item:{item.Id}", Of(item), false);
}
