using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Items;

/// <summary>
/// What an equip, unequip or favourite action gives (the old functions' result): the sheet after it (the same sheet when
/// nothing changed), the message the inventory's status line shows (none when the old function returned without one) and
/// whether it is a success's (the old <c>"success"</c> state) or an error's.
/// </summary>
public sealed record GearAction(ActorSheet Sheet, string? Message, bool Success);

// The equip rules (app.js 3019–3036, 4036–4133, 4233–4245; limitless-engine.js 102–105): the slots an item goes in, the
// race's restrictions, Limitless's level rule (off until GM15, GM3-P32), two-handed weapons, the copies counted, the five
// messages, unequipping, the favourites, and the race's restrictions enforced on a loaded hero (GM3-P31).
public sealed partial class ItemRules
{
    /// <summary>The highest item level worn while Limitless is off (<c>LimitlessRules.BASE_CAP</c>).</summary>
    public const int BaseCap = Levelling.BaseCap;

    /// <summary>
    /// <c>LimitlessRules.itemLevel</c> (limitless-engine.js 102–103): a forged piece's level, a masterwork artifact copy's;
    /// 0 when it has none (a template, a rune, a catalogue artifact, an unavailable item).
    /// </summary>
    public static double ItemLevel(GameItem? item) =>
        Math.Max(0, Math.Floor(JsNumbers.OrZero(item?.ForgedSpec?.Level ?? (item?.ArtifactBaseId is not null ? item.ArtifactLevel ?? double.NaN : 0))));

    /// <summary><c>LimitlessRules.wearable</c> (105): with Limitless on, anything; off, nothing above Level 100 (L10; Exotics at 100 or below keep working, L25).</summary>
    public static bool Wearable(GameItem? item, bool limitless) => limitless || ItemLevel(item) <= BaseCap;

    /// <summary>The old <c>needsLimitless</c> (3765): an item that can't be worn while Limitless is off.</summary>
    public static bool NeedsLimitless(GameItem? item, bool limitless) => item is not null && !Wearable(item, limitless);

    /// <summary>The old <c>raceDisallowsItem</c> (3019–3025): one of the race's <c>equipment-restriction</c>s names its category (or none) and its type (or none).</summary>
    public static bool RaceDisallows(GameItem? item, ActorSheet sheet, SheetContext context) =>
        item is not null && ActorRules.RaceTotalsOf(sheet, context).EquipmentRestrictions.Any(restriction =>
            (restriction.Category.Length == 0 || restriction.Category == item.Category) && (restriction.Type.Length == 0 || restriction.Type == item.Type));

    /// <summary>
    /// The old <c>itemEquipSlots</c> (4036–4044): none for an unavailable item, one that isn't a weapon, armour or artifact,
    /// one the race can't wear or a weapon needing more Strength; a two-handed weapon the primary hand, a one-handed one either
    /// hand, an artifact either artifact slot, a shield the off hand, other armour the armour slot.
    /// </summary>
    public static IReadOnlyList<EquipmentSlot> EquipSlots(GameItem? item, ActorSheet sheet, SheetContext context)
    {
        if (item is null || item.Unavailable)
            return [];
        if (item.Category is not ("weapon" or "armor" or "artifact"))
            return [];
        if (RaceDisallows(item, sheet, context))
            return [];
        if (item.Category == "weapon" && ActorRules.CurrentAttributes(sheet, context).Strength < OrZero(item.MinimumStrength))
            return [];
        if (item.Category == "weapon")
            return item.Handed == 2 ? [EquipmentSlot.PrimaryHand] : [EquipmentSlot.PrimaryHand, EquipmentSlot.OffHand];
        if (item.Category == "artifact")
            return [EquipmentSlot.Artifact1, EquipmentSlot.Artifact2];
        return item.Type == "shield" ? [EquipmentSlot.OffHand] : [EquipmentSlot.Armor];
    }

    static double OrZero(double value) => JsNumbers.OrZero(value);

    /// <summary>The old <c>isTwoHandedEquipped</c> (4050–4053): the primary hand holds a two-handed weapon whose id the off hand holds too.</summary>
    public bool IsTwoHandedEquipped(ActorEquipment equipment)
    {
        var primary = Get(equipment.PrimaryHand);
        return primary is { Category: "weapon", Handed: 2 } && equipment.OffHand == primary.Id;
    }

    /// <summary>
    /// The old <c>candidateEquipment</c> (4055–4068): the slots after <paramref name="item"/> goes in <paramref name="slot"/>, or
    /// none when it can't go there or the off hand is under a two-handed weapon. A two-handed weapon in the primary hand fills
    /// the off hand too; anything in the primary hand frees an off hand held by the two-handed weapon it replaces.
    /// </summary>
    public ActorEquipment? Candidate(GameItem? item, EquipmentSlot slot, ActorSheet sheet, SheetContext context)
    {
        if (item is null || !EquipSlots(item, sheet, context).Contains(slot))
            return null;
        var equipment = sheet.GearOrEmpty.Equipment;
        if (slot == EquipmentSlot.OffHand && IsTwoHandedEquipped(equipment))
            return null;
        var candidate = equipment;
        var previousPrimary = Get(candidate.PrimaryHand);
        if (slot == EquipmentSlot.PrimaryHand && previousPrimary?.Handed == 2 && candidate.OffHand == previousPrimary.Id)
            candidate = candidate with { OffHand = null };
        if (slot == EquipmentSlot.PrimaryHand)
        {
            candidate = candidate with { PrimaryHand = item.Id };
            if (item.Category == "weapon" && item.Handed == 2)
                candidate = candidate with { OffHand = item.Id };
        }
        else
            candidate = candidate.With(slot, item.Id);
        return candidate;
    }

    /// <summary>
    /// The old <c>requiredEquipmentCounts</c> (4070–4080): how many copies of each id the slots hold, in the slots' order, the
    /// off hand not counted when it is the primary hand's two-handed weapon.
    /// </summary>
    public IReadOnlyList<(string Id, int Count)> RequiredCounts(ActorEquipment equipment)
    {
        var counts = new List<(string Id, int Count)>();
        var primary = Get(equipment.PrimaryHand);
        foreach (var slot in EquipmentSlots.All)
        {
            var id = equipment[slot];
            if (string.IsNullOrEmpty(id))
                continue;
            if (slot == EquipmentSlot.OffHand && primary is { Category: "weapon", Handed: 2 } && equipment.OffHand == primary.Id)
                continue;
            var index = counts.FindIndex(c => c.Id == id);
            if (index >= 0)
                counts[index] = (id, counts[index].Count + 1);
            else
                counts.Add((id, 1));
        }
        return counts;
    }

    /// <summary>
    /// The old <c>canEquipItem</c> (4082–4090): Strength enough, wearable at its level (<see cref="Wearable"/>; Limitless from
    /// <paramref name="context"/>), a candidate (<see cref="Candidate"/>), and the pack holding every id the slots would
    /// hold as many times as they hold it.
    /// </summary>
    public bool CanEquip(GameItem? item, EquipmentSlot slot, ActorSheet sheet, SheetContext context)
    {
        if (item?.Category == "weapon" && ActorRules.CurrentAttributes(sheet, context).Strength < OrZero(item.MinimumStrength))
            return false;
        if (!Wearable(item, context.Limitless))
            return false;
        if (Candidate(item, slot, sheet, context) is not { } candidate)
            return false;
        var gear = sheet.GearOrEmpty;
        return RequiredCounts(candidate).All(required => gear.Count(required.Id) >= required.Count);
    }

    /// <summary>
    /// The old <c>equipItem</c> (4092–4114): the item in the slot and "&lt;name&gt; equipped in &lt;slot&gt;"; or the sheet as it
    /// was and why not, in the old order: "Requires N Strength to equip X", "X is Level N: it can only be worn while
    /// Limitless is on", "&lt;race&gt; cannot equip X" ("This race" with none), "Off-hand is occupied by a two-handed weapon",
    /// "You do not own another copy of that item".
    /// </summary>
    public GearAction Equip(GameItem item, EquipmentSlot slot, ActorSheet sheet, SheetContext context)
    {
        if (!CanEquip(item, slot, sheet, context))
        {
            var message = item.Category == "weapon" && ActorRules.CurrentAttributes(sheet, context).Strength < OrZero(item.MinimumStrength)
                ? $"Requires {JsValues.ToJsString(item.MinimumStrength)} Strength to equip {item.Name}"
                : !Wearable(item, context.Limitless)
                    ? $"{item.Name} is Level {JsValues.ToJsString(ItemLevel(item))}: it can only be worn while Limitless is on"
                    : RaceDisallows(item, sheet, context)
                        ? $"{RaceName(sheet, context) ?? "This race"} cannot equip {item.Name}"
                        : slot == EquipmentSlot.OffHand && IsTwoHandedEquipped(sheet.GearOrEmpty.Equipment)
                            ? "Off-hand is occupied by a two-handed weapon"
                            : "You do not own another copy of that item";
            return new GearAction(sheet, message, false);
        }
        var equipped = WithEquipment(sheet, Candidate(item, slot, sheet, context)!);
        return new GearAction(equipped, $"{item.Name} equipped in {EquipmentSlots.Label(slot)}", true);
    }

    /// <summary>The selected race's name (the old <c>getSelectedRace()?.name</c>; an empty name counts as none).</summary>
    static string? RaceName(ActorSheet sheet, SheetContext context) =>
        ActorRules.RaceOf(sheet, context)?.Name is { Length: > 0 } name ? name : null;

    /// <summary>
    /// The old <c>unequipItem</c> (4116–4133): nothing (no message) for the off hand under a two-handed weapon or a slot whose
    /// id names no item; a two-handed weapon taken from the primary hand frees both hands; "&lt;name&gt; unequipped".
    /// </summary>
    public GearAction Unequip(EquipmentSlot slot, ActorSheet sheet)
    {
        var equipment = sheet.GearOrEmpty.Equipment;
        if (slot == EquipmentSlot.OffHand && IsTwoHandedEquipped(equipment))
            return new GearAction(sheet, null, false);
        if (Get(equipment[slot]) is not { } equipped)
            return new GearAction(sheet, null, false);
        var after = slot == EquipmentSlot.PrimaryHand && equipped is { Category: "weapon", Handed: 2 }
            ? equipment with { PrimaryHand = null, OffHand = null }
            : equipment.With(slot, null);
        return new GearAction(WithEquipment(sheet, after), $"{equipped.Name} unequipped", true);
    }

    /// <summary>
    /// The old <c>toggleItemFavorite</c> (4237–4245): for an id the pack holds, starred (added last) or unstarred, with
    /// "X favorited. All copies are protected from Sell all non-favorites." or "X removed from favorites."; nothing otherwise.
    /// </summary>
    public GearAction ToggleFavourite(string id, ActorSheet sheet)
    {
        var gear = sheet.GearOrEmpty;
        if (!gear.Items.Contains(id))
            return new GearAction(sheet, null, false);
        var starred = gear.Favourites.Contains(id);
        var favourites = starred ? [.. gear.Favourites.Where(f => f != id)] : (IReadOnlyList<string>)[.. gear.Favourites, id];
        var name = GetOrUnavailable(id).Name;
        return new GearAction(sheet with { Gear = gear with { Favourites = favourites } },
            name + (starred ? " removed from favorites." : " favorited. All copies are protected from Sell all non-favorites."), true);
    }

    /// <summary>
    /// The old <c>enforceRaceEquipmentRestrictions</c> (3027–3036; GM3-P31): each slot holding an item the race can't wear
    /// emptied, silently (both hands' ids of a two-handed weapon, each its own slot). The sheet itself when nothing changed.
    /// </summary>
    public ActorSheet EnforceRaceRestrictions(ActorSheet sheet, SheetContext context)
    {
        var equipment = sheet.GearOrEmpty.Equipment;
        var after = equipment;
        foreach (var slot in EquipmentSlots.All)
            if (Get(after[slot]) is { } item && RaceDisallows(item, sheet, context))
                after = after.With(slot, null);
        return after == equipment ? sheet : WithEquipment(sheet, after);
    }

    /// <summary>The old equip buttons' words (<c>ownedItemActions</c>, 4227): "Primary", "Off hand", "Armor", "Artifact I", "Artifact II".</summary>
    public static string EquipButtonLabel(EquipmentSlot slot) =>
        slot == EquipmentSlot.Armor ? "Armor" : ReplaceFirst(ReplaceFirst(EquipmentSlots.Label(slot), " hand", ""), "-", " ");

    static string ReplaceFirst(string text, string from, string to)
    {
        var index = text.IndexOf(from, StringComparison.Ordinal);
        return index < 0 ? text : text[..index] + to + text[(index + from.Length)..];
    }

    static ActorSheet WithEquipment(ActorSheet sheet, ActorEquipment equipment) =>
        sheet with { Gear = sheet.GearOrEmpty with { Equipment = equipment } };
}
