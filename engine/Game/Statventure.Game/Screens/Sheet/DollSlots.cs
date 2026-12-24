using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Screens.Inventory;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Sheet;

/// <summary>
/// The paper doll's five slots (GM3 step 16; Docs/Game/Arms.md, "The gear, the equip rules and the paper doll"): the old
/// <c>renderEquipmentSlots</c> (<c>app.js</c> 4135–4167) with the user's compact slots (Q15). A filled slot is the old
/// control (its classes, <c>data-unequip-slot</c>, a click takes the item off) with the item's small picture (Q6: a
/// <c>surface</c> the sheet's <see cref="IItemViews"/> draw the item in, step 15's), the name, the old meta line (the
/// rarity tag and "Remove") and three key numbers in the old stat markup (a weapon's Power, Accuracy and Crit chance, a
/// staff's or wand's Melee power for the Power; armour's Armor, Evasion and Level; an artifact's description); a forged
/// piece's old tooltip (<see cref="Tooltip"/>) holds the rest: the maker's mark, every stat in the old two
/// columns, the parts and the runes, placed beside the slot as the old <c>placeForgedTooltip</c> places it (4407–4421)
/// when the pointer enters the slot or it takes the focus. An empty slot is the old "Empty · Choose item", which opens the
/// inventory filtered to it (<c>open-inventory=&lt;slot&gt;</c>, step 15's); the off hand under a two-handed weapon the
/// old "Occupied by two-handed weapon". A slot whose id names no item the data has (a mod switched off, Q11) shows it
/// unavailable, with Q11's words, and stays put (Q72). The old item helpers are the inventory's (step 15's
/// <see cref="InventoryMarkup"/> and <see cref="MakerMarks"/>).
/// </summary>
static class DollSlots
{
    /// <summary>The slots' content elements (the old <c>equipmentSlotDefinitions</c>' <c>elementId</c>s).</summary>
    public static string ContentId(EquipmentSlot slot) => slot switch
    {
        EquipmentSlot.PrimaryHand => "equipment-primary-hand",
        EquipmentSlot.OffHand => "equipment-off-hand",
        EquipmentSlot.Armor => "equipment-armor",
        EquipmentSlot.Artifact1 => "equipment-artifact-1",
        _ => "equipment-artifact-2",
    };

    /// <summary>The old empty slot's button.</summary>
    public const string Empty = "<button class=\"equipment-slot-empty-button\" type=\"button\" data-open-inventory>Empty · Choose item</button>";

    /// <summary>The old off hand under a two-handed weapon.</summary>
    public const string Blocked = "<div class=\"equipment-slot-empty-button\" aria-disabled=\"true\">Occupied by two-handed weapon</div>";

    /// <summary>
    /// What a slot shows for <paramref name="sheet"/> (its gear's id there, the rules' numbers with
    /// <paramref name="context"/>, the items' seams filled): its content's markup, whether it is blocked (the off hand
    /// under a two-handed weapon) and the item its picture shows (an unavailable one as <see cref="ItemRules.Unavailable"/>
    /// makes it), if any. <paramref name="locked"/>: a battle is fought, nothing comes off (GM5-11), and a filled slot says
    /// "Locked" where it says "Remove".
    /// </summary>
    public static (string Markup, bool Blocked, GameItem? Item) Content(EquipmentSlot slot, ActorSheet sheet, ItemRules items, SheetContext context, bool locked = false)
    {
        var equipment = sheet.GearOrEmpty.Equipment;
        if (slot == EquipmentSlot.OffHand && items.IsTwoHandedEquipped(equipment))
            return (Blocked, true, null);
        if (equipment[slot] is not { } id)
            return (Empty, false, null);
        return items.Get(id) is { } item ? (Filled(slot, item, sheet, items, context, locked), false, item) : (Unavailable(slot, ItemRules.Unavailable(id)), false, ItemRules.Unavailable(id));
    }

    /// <summary>The numbers a compact slot shows of an item's rows (Q15), in the rows' order; the rows it has of them.</summary>
    public static IReadOnlyList<ItemStatRow> KeyRows(GameItem item, IReadOnlyList<ItemStatRow> rows)
    {
        string[] labels = item.Category switch
        {
            "weapon" => ["Power", "Melee power", "Accuracy", "Crit chance"],
            "armor" => ["Armor", "Evasion", "Level"],
            "artifact" => ["Description"],
            _ => [],
        };
        if (labels.Length == 0)
            return [.. rows.Take(3)];
        // The first row of each label (a forged piece's effects come after its own numbers, under labels of their own).
        return [.. rows.Where((row, index) => labels.Contains(row.Label) && rows.Take(index).All(before => before.Label != row.Label))];
    }

    /// <summary>The slot's own key (<c>primaryHand</c> …), as the old markup writes it.</summary>
    static string Key(EquipmentSlot slot) => EquipmentSlots.Key(slot);

    /// <summary>A filled slot (Q15's compact one; the old control's classes and attributes).</summary>
    static string Filled(EquipmentSlot slot, GameItem item, ActorSheet sheet, ItemRules items, SheetContext context, bool locked)
    {
        var key = Key(slot);
        var forged = ForgedOf(item);
        var rows = items.EquipmentItemStats(item, sheet, context);
        var tooltip = forged is { } f
            ? Tooltip(items.Forge, item, f, Stats(item, rows)).Replace("class=\"forged-tooltip\"", $"class=\"forged-tooltip\" id=\"forged-tip-{key}\"")
            : "";
        return $"<button class=\"equipment-slot-control is-compact {InventoryMarkup.RarityClass(item, context.Limitless)}{(forged is null ? "" : " is-forged")}\" type=\"button\" "
            + $"data-item-category=\"{item.Category}\" data-unequip-slot=\"{key}\"{(locked ? " aria-disabled=\"true\"" : "")}{(forged is null ? "" : $" aria-describedby=\"forged-tip-{key}\"")}>"
            + Picture(slot)
            + $"<span class=\"equipment-slot-item-name\">{InventoryMarkup.E(item.Name)}</span>"
            + $"<span class=\"equipment-slot-item-meta\">{InventoryMarkup.RarityTag(item.Rarity)}{InventoryMarkup.E(locked ? " · Locked" : " · Remove")}</span>"
            + Stats(item, KeyRows(item, rows))
            + tooltip
            + "</button>";
    }

    /// <summary>An id the data doesn't know (Q11): its name as the id gives it, "Unavailable" and why; nothing to click (Q72: it stays).</summary>
    static string Unavailable(EquipmentSlot slot, GameItem item) =>
        $"<div class=\"equipment-slot-control is-compact is-unavailable item-rarity-common\" data-item-category=\"{item.Category}\">"
        + Picture(slot)
        + $"<span class=\"equipment-slot-item-name\">{InventoryMarkup.E(item.Name)}</span>"
        + "<span class=\"equipment-slot-item-meta\">Unavailable</span>"
        + $"<span class=\"equipment-slot-unavailable\">{InventoryMarkup.E(InventoryMarkup.UnavailableText)}</span>"
        + "</div>";

    /// <summary>The item's small picture's box (Q6): a surface the item views draw in.</summary>
    static string Picture(EquipmentSlot slot) => $"<surface class=\"equipment-slot-picture\" id=\"equipment-picture-{Key(slot)}\" aria-hidden=\"true\"></surface>";

    /// <summary>A forged piece's details as the old <c>item.forged</c> has them: its spec, its main maker, whether it is a staff or wand, whether it is armour.</summary>
    public readonly record struct Forged(ForgeSpec Spec, string Maker, bool Caster, bool Armour);

    /// <summary>The forged details of <paramref name="item"/> (none for anything but a forged piece).</summary>
    public static Forged? ForgedOf(GameItem item) => item.Forge switch
    {
        ForgeWeaponItem { Forged: { } forged } => new Forged(forged.Spec, forged.Maker, forged.Caster is not null, false),
        ForgeArmorItem { Forged: { } forged } => new Forged(forged.Spec, forged.Maker, false, true),
        _ => null,
    };

    /// <summary>
    /// The old <c>forgedTooltipMarkup</c> (4423–4428): the maker's mark, the name, "&lt;maker&gt; · Level N", the
    /// description, the parts and (not for a staff or wand) the runes, in the inventory's old markup
    /// (<see cref="InventoryMarkup.Parts"/>, <see cref="InventoryMarkup.Runes"/>). <paramref name="stats"/> goes after the
    /// description (the compact slots' tooltip, Q15: every stat the old slot showed).
    /// </summary>
    public static string Tooltip(ForgeRules forge, GameItem item, Forged forged, string stats) =>
        "<span class=\"forged-tooltip\" role=\"tooltip\"><span class=\"forged-tooltip-head\">" + InventoryMarkup.Logo(forge, forged.Maker, "forged-part-logo")
        + "<span><strong>" + InventoryMarkup.E(item.Name) + "</strong><small>" + InventoryMarkup.E(forge.Tables.Makers[forged.Maker].Name) + " · Level " + forged.Spec.Level + "</small></span></span>"
        + "<span class=\"forged-tooltip-text\">" + InventoryMarkup.E(item.Description) + "</span>"
        + stats
        + "<span class=\"forged-section-title\">Parts</span>" + InventoryMarkup.Parts(forged.Spec, forged.Maker, forge)
        + (forged.Caster ? "" : "<span class=\"forged-section-title\">Runes</span>" + InventoryMarkup.Runes(forged.Spec, forged.Armour, forge)) + "</span>";

    /// <summary>
    /// The old slot's stats (<c>renderEquipmentSlots</c>, 4156): each row's label (its title, if any) and value, an
    /// artifact's description titled with itself.
    /// </summary>
    public static string Stats(GameItem item, IEnumerable<ItemStatRow> rows) =>
        "<span class=\"equipment-slot-stats\">" + string.Concat(rows.Select(stat =>
            "<span class=\"equipment-slot-stat\"><small" + (stat.Title is { Length: > 0 } title ? " title=\"" + InventoryMarkup.E(title) + "\"" : "") + ">" + InventoryMarkup.E(stat.Label) + "</small><strong"
            + (item.Category == "artifact" && stat.Label == "Description" ? " title=\"" + InventoryMarkup.E(stat.Value) + "\"" : "") + ">" + InventoryMarkup.E(stat.Value) + "</strong></span>")) + "</span>";

    /// <summary>
    /// The old <c>placeForgedTooltip</c> (4407–4421): <paramref name="control"/>'s tooltip beside it, to the right when it
    /// fits in the window (12 px from its edge, 10 px from the slot), else to the left, else where the stylesheet puts it
    /// (below); its top the slot's, shifted up to stay in the window. Measured with the tooltip laid out unseen.
    /// </summary>
    public static void PlaceTooltip(UiElement control)
    {
        if (control.Descendants().FirstOrDefault(e => e.HasClass("forged-tooltip")) is not { } tip || control.Document is not { } document)
            return;
        const float margin = 12, gap = 10;
        tip.SetStyle("left", null);
        tip.SetStyle("right", null);
        tip.SetStyle("top", null);
        tip.SetStyle("display", "grid");
        tip.SetStyle("visibility", "hidden");
        document.UpdateLayout();
        var slot = control.GetBoundingClientRect();
        float width = tip.OffsetWidth, height = tip.OffsetHeight;
        var parent = tip.OffsetParent ?? document.Body;
        var origin = parent.GetBoundingClientRect();
        var innerWidth = document.ViewportSize.X / document.Zoom;
        var innerHeight = document.ViewportSize.Y / document.Zoom;
        bool fitsRight = slot.Right + gap + width <= innerWidth - margin, fitsLeft = slot.Left - gap - width >= margin;
        tip.SetStyle("display", null);
        tip.SetStyle("visibility", null);
        if (!fitsRight && !fitsLeft)
            return;
        var left = fitsRight ? slot.Right + gap : slot.Left - gap - width;
        var top = MathF.Max(margin, MathF.Min(slot.Top, innerHeight - margin - height));
        tip.SetStyle("left", $"{JsRound(left - origin.Left - parent.ClientLeft)}px");
        tip.SetStyle("top", $"{JsRound(top - origin.Top - parent.ClientTop)}px");
    }

    /// <summary>JavaScript's <c>Math.round</c> (halves up).</summary>
    static int JsRound(float value) => (int)Math.Floor(value + 0.5);
}
