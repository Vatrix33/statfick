using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Figures;

/// <summary>
/// What the hero's figure wears of its gear (GM3 step 16; Q1, Q2; Docs/Game/Arms.md, "The gear, the equip rules and the
/// paper doll"): the weapons and the shield in the hands, nothing else (armour isn't worn on the figure until the bodies'
/// rework, Q1; artifacts aren't worn visibly). Until the art (steps 11 and 18) every weapon is the humanoid family's
/// stand-in sword and every shield its stand-in shield: the primary hand's weapon on <c>socket.hand.R</c>, a one-handed
/// weapon in the off hand on <c>socket.hand.L</c>, a shield on <c>socket.shield.L</c>; a two-handed weapon is held in the
/// primary hand's socket (its second hand's grip is step 22's). An id the data doesn't know (Q11) wears nothing.
/// </summary>
public static class WornGear
{
    /// <summary>The stand-in weapon (GM2's test gear, <c>models.pak</c>).</summary>
    public const string Sword = "models/humanoid/gear/sword";

    /// <summary>The stand-in shield.</summary>
    public const string Shield = "models/humanoid/gear/shield";

    /// <summary>Nothing worn.</summary>
    public static FigureGear None { get; } = new();

    /// <summary>The figure's gear for <paramref name="gear"/> (none: nothing worn).</summary>
    public static FigureGear Of(ItemRules items, ActorGear? gear)
    {
        if (gear is null)
            return None;
        var equipment = gear.Equipment;
        var worn = new List<FigureItem>();
        if (items.Get(equipment.PrimaryHand) is { Category: "weapon" })
            worn.Add(new FigureItem(Sword, "socket.hand.R"));
        if (!items.IsTwoHandedEquipped(equipment))
        {
            var off = items.Get(equipment.OffHand);
            if (off is { Category: "weapon" })
                worn.Add(new FigureItem(Sword, "socket.hand.L"));
            else if (off is { Category: "armor", Type: "shield" })
                worn.Add(new FigureItem(Shield, "socket.shield.L"));
        }
        return worn.Count == 0 ? None : new FigureGear { Items = worn };
    }

    /// <summary>Whether two gears wear the same: the same garments, items and colours (their lists' contents, not the lists).</summary>
    public static bool Same(FigureGear? a, FigureGear? b)
    {
        a ??= None;
        b ??= None;
        return a.Garments.SequenceEqual(b.Garments) && a.Items.SequenceEqual(b.Items)
            && a.Colours.Count == b.Colours.Count && a.Colours.All(c => b.Colours.TryGetValue(c.Key, out var colour) && colour == c.Value);
    }

    /// <summary>The gear as the log says it ("" with nothing worn; else "; wearing models/humanoid/gear/sword on socket.hand.R, …").</summary>
    public static string Said(FigureGear? gear) =>
        gear is null || gear.Items.Count + gear.Garments.Count == 0 ? ""
            : "; wearing " + string.Join(", ", gear.Garments.Concat(gear.Items.Select(i => $"{i.Model} on {i.Socket}")));
}
