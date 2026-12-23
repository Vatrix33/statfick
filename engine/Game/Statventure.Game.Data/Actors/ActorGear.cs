using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Data.Actors;

/// <summary>
/// An actor's gear (<c>actor.gear</c>, GM3-P30; Docs/Game/Arms.md, "The gear, the equip rules and the paper doll"): the
/// pack (the old <c>inventory</c>: item ids in the order they came, an id once for each copy), what is worn (the old
/// <c>equipment</c>'s five slots) and the favourites (the old <c>favoriteItems</c>: one star marks every copy of an id).
/// Items are named by the old id strings (GM3-P27): a forged piece by its forged id, an artifact by its entry's id (a
/// masterwork artifact found at a level by <c>&lt;id&gt;-lv&lt;level&gt;</c>), a key item by its entry's id. An id whose data
/// isn't loaded stays where it is (Q11). A field of the actor record (<see cref="ActorSheet"/> version 2), the hero's now,
/// a companion's (GM11) and an enemy's (GM9) later; never an entry of its own.
/// </summary>
[NotAPackKind]
[Help("What a character carries, wears and has starred.")]
[Record("actor.gear", 1)]
public sealed record ActorGear
{
    public static ActorGear Empty { get; } = new();

    /// <summary>The pack: item ids in order, an id repeated for each copy (an equipped item stays in the pack).</summary>
    [Field(1)] [Help("The items carried, each id once for each copy (the old inventory); a worn item stays here.")]
    public IReadOnlyList<string> Items { get; init; } = [];

    [Field(2)] [Help("What is worn in the five slots (the old equipment).")]
    public ActorEquipment Equipment { get; init; } = new();

    /// <summary>The starred ids (each once): every copy of an id is a favourite.</summary>
    [Field(3)] [Help("The starred items' ids, each once: every copy of a starred id is kept from \"Sell all non-favorites\" (the old favoriteItems).")]
    public IReadOnlyList<string> Favourites { get; init; } = [];

    public bool Equals(ActorGear? other) =>
        other is not null && Items.SequenceEqual(other.Items, StringComparer.Ordinal) && Equipment == other.Equipment
            && Favourites.SequenceEqual(other.Favourites, StringComparer.Ordinal);

    public override int GetHashCode() => HashCode.Combine(Items.Count, Equipment, Favourites.Count);

    /// <summary>How many copies of <paramref name="id"/> the pack holds.</summary>
    public int Count(string id) => Items.Count(item => item == id);

    /// <summary>The gear with one more at the pack's end.</summary>
    public ActorGear With(string id) => this with { Items = [.. Items, id] };

    /// <summary>
    /// The gear with so many copies fewer, however they went (sold, paid, brewed, drunk): the first in the pack go, and with the
    /// last one its star (GM6's faults T 12 and A 18). Whether one of them is worn is the caller's to know.
    /// </summary>
    public ActorGear Without(string id, int copies = 1)
    {
        var left = Items.Where(item => item != id || copies-- <= 0).ToList();
        return this with { Items = left, Favourites = left.Contains(id) ? Favourites : [.. Favourites.Where(starred => starred != id)] };
    }

    /// <summary>
    /// The favourites as the old <c>normalizeCharacter</c> kept them (app.js 1442–1444; GM3-P31's corrections): empty ids
    /// left out, each id once, in the order first starred.
    /// </summary>
    public ActorGear Corrected()
    {
        var favourites = Favourites.Where(id => id.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        return favourites.SequenceEqual(Favourites, StringComparer.Ordinal) ? this : this with { Favourites = favourites };
    }

    /// <summary>
    /// What the game can't make (GM3-P31; Docs/Game/Arms.md, "The gear, the equip rules and the paper doll"): an id worn in
    /// more slots than the pack holds copies of it (the old <c>requiredEquipmentCounts</c>: a two-handed weapon in both
    /// hands is one copy; checked alone, with no data to say which weapon is two-handed, the same id in both hands counts
    /// once). Unknown ids stay (Q11): they are counted as any other.
    /// </summary>
    [Check]
    static void WornCopiesCarried(ActorGear gear, CheckContext check)
    {
        var rules = check.Data is { } data ? ItemRules.Read(data) : null;
        var counts = rules?.RequiredCounts(gear.Equipment) ?? SlotCounts(gear.Equipment);
        foreach (var (id, worn) in counts)
        {
            var carried = gear.Count(id);
            if (carried < worn)
                check.Report(RecordPath.Root.Field("equipment").Field(EquipmentSlots.Key(EquipmentSlots.All.First(slot => gear.Equipment[slot] == id))),
                    $"{id} is worn in {worn} {(worn == 1 ? "slot" : "slots")} but {(carried == 0 ? "not carried" : carried == 1 ? "carried once" : $"carried {carried} times")}");
        }
    }

    /// <summary>
    /// The other of GM3-P31's checks: an off hand holding a two-handed weapon the primary hand doesn't hold (the game puts a
    /// two-handed weapon in both hands, and only there). Needs the data to know the weapon; an unknown id passes (Q11).
    /// </summary>
    [Check]
    static void TwoHandedOnlyWithThePrimaryHand(ActorGear gear, CheckContext check)
    {
        var offHand = gear.Equipment.OffHand;
        if (string.IsNullOrEmpty(offHand) || offHand == gear.Equipment.PrimaryHand)
            return;
        if (check.Data is { } data && ItemRules.Read(data)?.Get(offHand) is { TwoHanded: true })
            check.Report(RecordPath.Root.Field("equipment").Field("offHand"), $"the off hand holds the two-handed {offHand}, which the primary hand doesn't");
    }

    static IReadOnlyList<(string Id, int Count)> SlotCounts(ActorEquipment equipment)
    {
        var counts = new List<(string Id, int Count)>();
        foreach (var slot in EquipmentSlots.All)
        {
            var id = equipment[slot];
            if (string.IsNullOrEmpty(id) || slot == EquipmentSlot.OffHand && id == equipment.PrimaryHand)
                continue;
            var index = counts.FindIndex(c => c.Id == id);
            if (index >= 0)
                counts[index] = (id, counts[index].Count + 1);
            else
                counts.Add((id, 1));
        }
        return counts;
    }
}

/// <summary>
/// The five slots of the paper doll (<c>actor.equipment</c>; the old <c>equipmentSlotDefinitions</c>, app.js 304–310), each
/// an item id or none. A two-handed weapon's id is in both hands.
/// </summary>
[NotAPackKind]
[Help("The five equipment slots, each an item's id or none.")]
[Record("actor.equipment", 1)]
public sealed record ActorEquipment
{
    [Field(1)] [Help("The primary hand: a weapon (the old primaryHand).")] public string? PrimaryHand { get; init; }
    [Field(2)] [Help("The off hand: a one-handed weapon or a shield, or a two-handed weapon's id again (the old offHand).")] public string? OffHand { get; init; }
    [Field(3)] [Help("The armour slot: body armour (the old armor).")] public string? Armor { get; init; }
    [Field(4)] [Help("The first artifact slot (the old artifact1).")] public string? Artifact1 { get; init; }
    [Field(5)] [Help("The second artifact slot (the old artifact2).")] public string? Artifact2 { get; init; }

    /// <summary>The item in <paramref name="slot"/>.</summary>
    public string? this[EquipmentSlot slot] => slot switch
    {
        EquipmentSlot.PrimaryHand => PrimaryHand,
        EquipmentSlot.OffHand => OffHand,
        EquipmentSlot.Armor => Armor,
        EquipmentSlot.Artifact1 => Artifact1,
        EquipmentSlot.Artifact2 => Artifact2,
        _ => throw new ArgumentOutOfRangeException(nameof(slot)),
    };

    /// <summary>These slots with <paramref name="slot"/> holding <paramref name="id"/>.</summary>
    public ActorEquipment With(EquipmentSlot slot, string? id) => slot switch
    {
        EquipmentSlot.PrimaryHand => this with { PrimaryHand = id },
        EquipmentSlot.OffHand => this with { OffHand = id },
        EquipmentSlot.Armor => this with { Armor = id },
        EquipmentSlot.Artifact1 => this with { Artifact1 = id },
        EquipmentSlot.Artifact2 => this with { Artifact2 = id },
        _ => throw new ArgumentOutOfRangeException(nameof(slot)),
    };
}

/// <summary>The five slots in the old order (<c>equipmentSlotDefinitions</c>), by their old keys (<see cref="EquipmentSlots.Key"/>).</summary>
public enum EquipmentSlot
{
    PrimaryHand,
    OffHand,
    Armor,
    Artifact1,
    Artifact2,
}

/// <summary>The slots' old keys and labels (app.js 304–310).</summary>
public static class EquipmentSlots
{
    /// <summary>The five in the old order.</summary>
    public static IReadOnlyList<EquipmentSlot> All { get; } = [EquipmentSlot.PrimaryHand, EquipmentSlot.OffHand, EquipmentSlot.Armor, EquipmentSlot.Artifact1, EquipmentSlot.Artifact2];

    /// <summary>The old key: <c>primaryHand</c>, <c>offHand</c>, <c>armor</c>, <c>artifact1</c>, <c>artifact2</c>.</summary>
    public static string Key(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.PrimaryHand => "primaryHand",
        EquipmentSlot.OffHand => "offHand",
        EquipmentSlot.Armor => "armor",
        EquipmentSlot.Artifact1 => "artifact1",
        EquipmentSlot.Artifact2 => "artifact2",
        _ => throw new ArgumentOutOfRangeException(nameof(slot)),
    };

    /// <summary>The slot of an old key, or null.</summary>
    public static EquipmentSlot? OfKey(string? key) => key switch
    {
        "primaryHand" => EquipmentSlot.PrimaryHand,
        "offHand" => EquipmentSlot.OffHand,
        "armor" => EquipmentSlot.Armor,
        "artifact1" => EquipmentSlot.Artifact1,
        "artifact2" => EquipmentSlot.Artifact2,
        _ => null,
    };

    /// <summary>The old label (<c>equipmentSlotLabel</c>): "Primary hand", "Off-hand", "Armor", "Artifact I", "Artifact II".</summary>
    public static string Label(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.PrimaryHand => "Primary hand",
        EquipmentSlot.OffHand => "Off-hand",
        EquipmentSlot.Armor => "Armor",
        EquipmentSlot.Artifact1 => "Artifact I",
        EquipmentSlot.Artifact2 => "Artifact II",
        _ => throw new ArgumentOutOfRangeException(nameof(slot)),
    };
}
