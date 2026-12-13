using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Sheet;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The paper doll's slots against the old game's (GM3 step 16; Docs/Game/Arms.md, "How it works", step 16), as the
/// <c>equipment-slots</c> oracle took them from its page: the makers' marks as <c>forgedLogo</c> writes them, and what the
/// old <c>renderEquipmentSlots</c> writes into each slot for 112 gear states, made compact as the user's Q15 and Q96 say
/// (the picture's box, the name without the mark, three numbers, every number in the tooltip); an id the data doesn't know
/// shown unavailable (Q97); the tooltip placed as the old <c>placeForgedTooltip</c> places it; the narrow doll's numbers
/// whole (Q99).
/// </summary>
public class DollSlotsTests
{
    static IEnumerable<(JsonElement Input, JsonElement Output)> Part(string part) =>
        OldGameReference.Load("equipment-slots").Cases.Where(c => c.Input.GetProperty("part").GetString() == part);

    /// <summary>The sheet the oracle's slots were measured on: a human at Level 40 with 50 in each attribute.</summary>
    static ActorSheet Wearer => new() { Race = "human", Level = 40, ClassPoints = 0, Attributes = AttributeSet.All(50), Hp = 100, Mana = 100 };

    /// <summary>The makers' eleven marks (and none for a maker without one) in both classes, string for string.</summary>
    [Fact]
    public void TheMakersMarksAreTheOldGames()
    {
        var forge = ItemRulesTests.Rules.Forge;
        var marks = new List<string>();
        foreach (var (_, output) in Part("logos"))
            foreach (var maker in output.EnumerateArray())
                foreach (var logo in maker.GetProperty("logos").EnumerateObject())
                {
                    var id = maker.GetProperty("maker").GetString()!;
                    Assert.Equal(logo.Value.GetString(), InventoryMarkup.Logo(forge, id, logo.Name));
                    marks.Add(id);
                }
        Assert.Equal(24, marks.Count);
        Assert.Equal(11, MakerMarks.Drawings.Count);
        Assert.Equal("", InventoryMarkup.Logo(forge, "no-such-maker", "forged-slot-logo"));
    }

    /// <summary>The numbers a compact slot keeps, by the item's category (Q15): the first row of each label.</summary>
    static readonly Dictionary<string, string[]> KeyLabels = new()
    {
        ["weapon"] = ["Power", "Melee power", "Accuracy", "Crit chance"],
        ["armor"] = ["Armor", "Evasion", "Level"],
        ["artifact"] = ["Description"],
    };

    static readonly Regex StatSpan = new("<span class=\"equipment-slot-stat\"><small[^>]*>([^<]*)</small><strong[^>]*>.*?</strong></span>", RegexOptions.Compiled);

    static string Picture(string key) => $"<surface class=\"equipment-slot-picture\" id=\"equipment-picture-{key}\" aria-hidden=\"true\"></surface>";

    /// <summary>
    /// The old filled slot made compact (Q15, Q96): <c>is-compact</c> after the control's class, the picture's box first, the
    /// name without the maker's mark, the stats cut to the key numbers, and in a forged piece's tooltip every stat the old
    /// slot showed, after its description.
    /// </summary>
    static string Compact(string old, string key)
    {
        const string stats = "<span class=\"equipment-slot-stats\">", tip = "<span class=\"forged-tooltip\"", text = "<span class=\"forged-tooltip-text\">", end = "</button>";
        var open = old.IndexOf('>') + 1;
        var head = old[..open].Replace("class=\"equipment-slot-control ", "class=\"equipment-slot-control is-compact ", StringComparison.Ordinal);
        var category = Regex.Match(head, "data-item-category=\"([^\"]*)\"").Groups[1].Value;
        Assert.EndsWith(end, old, StringComparison.Ordinal);
        var body = Regex.Replace(old[open..^end.Length], "^(<span class=\"equipment-slot-item-name\">)<svg class=\"forged-logo forged-slot-logo\".*?</svg>", "$1");
        var from = body.IndexOf(stats, StringComparison.Ordinal);
        var to = body.IndexOf(tip, StringComparison.Ordinal) is >= 0 and var at ? at : body.Length;
        var all = body[from..to];
        var spans = StatSpan.Matches(all);
        Assert.Equal(Regex.Count(all, "<span class=\"equipment-slot-stat\">"), spans.Count);
        var seen = new HashSet<string>();
        var kept = KeyLabels.TryGetValue(category, out var labels)
            ? spans.Where(m => labels.Contains(m.Groups[1].Value) && seen.Add(m.Groups[1].Value))
            : spans.Take(3);
        var tooltip = body[to..];
        if (tooltip.Length > 0)
        {
            var close = tooltip.IndexOf("</span>", tooltip.IndexOf(text, StringComparison.Ordinal), StringComparison.Ordinal) + "</span>".Length;
            tooltip = tooltip[..close] + all + tooltip[close..];
        }
        return head + Picture(key) + body[..from] + stats + string.Concat(kept.Select(m => m.Value)) + "</span>" + tooltip + end;
    }

    /// <summary>
    /// Each slot of each gear state is the old slot: empty, blocked under a two-handed weapon and filled (made compact, every
    /// number, title, part and rune of it the old game's); an id the data doesn't know is unavailable (Q97: the old game
    /// showed it empty).
    /// </summary>
    [Fact]
    public void EachSlotIsTheOldSlotMadeCompact()
    {
        var rules = ItemRulesTests.Rules;
        var context = rules.Context(SheetContext.Plain.WithRaces(SheetCases.ShippedRaces));
        var wrong = new List<string>();
        var (states, filled, forged, blocked, empty, unavailable, limitless) = (0, 0, 0, 0, 0, 0, 0);
        foreach (var (input, output) in Part("slots"))
        {
            states++;
            var sheet = Wearer with { Gear = ItemRulesTests.Gear(input.GetProperty("gear")) };
            foreach (var slotCase in output.EnumerateArray())
            {
                var key = slotCase.GetProperty("slot").GetString()!;
                var slot = EquipmentSlots.OfKey(key)!.Value;
                var old = slotCase.GetProperty("markup").GetString()!;
                var (markup, isBlocked, _) = DollSlots.Content(slot, sheet, rules, context);
                var id = sheet.Gear!.Equipment[slot];
                string expected;
                if (slotCase.GetProperty("blocked").GetBoolean())
                {
                    blocked++;
                    expected = old;
                }
                else if (id is not null && rules.Get(id) is null)
                {
                    unavailable++;
                    if (old != DollSlots.Empty)
                        wrong.Add($"{key} {id}: the old game no longer shows it empty: {old}");
                    var item = ItemRules.Unavailable(id);
                    expected = $"<div class=\"equipment-slot-control is-compact is-unavailable item-rarity-common\" data-item-category=\"{item.Category}\">{Picture(key)}"
                        + $"<span class=\"equipment-slot-item-name\">{item.Name}</span><span class=\"equipment-slot-item-meta\">Unavailable</span>"
                        + "<span class=\"equipment-slot-unavailable\">This item's data isn't loaded: a mod that adds it may be switched off.</span></div>";
                }
                else if (old.StartsWith("<button class=\"equipment-slot-control ", StringComparison.Ordinal))
                {
                    filled++;
                    forged += old.Contains("is-forged", StringComparison.Ordinal) ? 1 : 0;
                    limitless += old.Contains("needs-limitless", StringComparison.Ordinal) ? 1 : 0;
                    expected = Compact(old, key);
                }
                else
                {
                    empty++;
                    expected = old;
                }
                if (isBlocked != slotCase.GetProperty("blocked").GetBoolean())
                    wrong.Add($"state {states} {key}: blocked {isBlocked}, the old {!isBlocked}");
                if (markup != expected)
                {
                    var at = Enumerable.Range(0, Math.Min(markup.Length, expected.Length)).FirstOrDefault(i => markup[i] != expected[i], Math.Min(markup.Length, expected.Length));
                    wrong.Add($"state {states} {key} ({id}) differs at {at}:\n  port {markup[Math.Max(0, at - 80)..Math.Min(markup.Length, at + 160)]}\n  old  {expected[Math.Max(0, at - 80)..Math.Min(expected.Length, at + 160)]}");
                }
            }
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} slots differ:\n{string.Join("\n", wrong.Take(8))}");
        // Every kind of slot met: the oracle's 112 states.
        Assert.Equal(112, states);
        Assert.Equal((237, 100, 11, 293, 25, 5), (filled, forged, limitless, empty, blocked, unavailable));
    }

    /// <summary>An item of another category in a slot (only a save written by hand puts one there) keeps its first three rows.</summary>
    [Fact]
    public void AnythingElseInASlotKeepsItsFirstThreeRows()
    {
        var rows = new ItemStatRow[] { new("One", "1"), new("Two", "2"), new("Three", "3"), new("Four", "4") };
        var key = ItemRulesTests.Rules.Get("key-item-blood-crystal")!;
        Assert.Equal("key-item", key.Category);
        Assert.Equal(["One", "Two", "Three"], DollSlots.KeyRows(key, rows).Select(r => r.Label));
        // A weapon keeps the first of each of its labels, in the rows' order.
        var sword = ItemRulesTests.Rules.Get(DollScreenFixtures.Longsword)!;
        Assert.Equal(["Crit chance", "Power"], DollSlots.KeyRows(sword, [new("Crit chance", "1%"), new("Base power", "2"), new("Power", "3"), new("Power", "4")]).Select(r => r.Label));
    }

    /// <summary>
    /// The old <c>placeForgedTooltip</c>: the pointer entering a forged piece's slot places its tooltip to the slot's right
    /// when it fits in the window (12 px from its edge, 10 px from the slot), else to its left, else leaves it below (the
    /// stylesheet's place); its top the slot's, shifted to stay 12 px inside the window; unseen again until shown.
    /// </summary>
    [Fact]
    public void TheTooltipStandsBesideItsSlotInsideTheWindow()
    {
        using var s = new ScreensHarness(1440, 960);
        DollScreenFixtures.OpenWearing(s, DollScreenFixtures.Full);
        s.Document.Root.ScrollTo(0, 1000, ScrollMode.Instant);
        s.H.Frame();
        UiElement Control(string key) => s.Q($"[data-unequip-slot=\"{key}\"]");
        UiElement Tip(string key) => s.Q($"#forged-tip-{key}");
        // The slot as the pointer finds it (before its hover lifts it 1 px: the old stylesheet's translateY(-1px)), then
        // shown, the lift done; the tooltip is placed when the pointer enters, inside the slot (its offset parent).
        RectF slot = default, tip = default, lifted = default;
        void Shown(string key)
        {
            s.H.Move(new System.Numerics.Vector2(2, 2));
            s.H.Wait(0.3);
            slot = Control(key).GetBoundingClientRect();
            s.H.Move(s.H.Middle(Control(key)));
            s.H.Wait(0.3);
            Assert.NotEqual("none", Tip(key).Style!.Display.ToString().ToLowerInvariant());
            Assert.Same(Control(key), Tip(key).OffsetParent);
            (lifted, tip) = (Control(key).GetBoundingClientRect(), Tip(key).GetBoundingClientRect());
        }
        // Where the tooltip lands for a place in the window (the old Math.round of its offset from the slot's padding box),
        // moved with the slot's lift.
        double Left(string key, double x) => lifted.Left + Control(key).ClientLeft + Math.Floor(x - slot.Left - Control(key).ClientLeft + 0.5);
        double Top(string key, double y) => lifted.Top + Control(key).ClientTop + Math.Floor(y - slot.Top - Control(key).ClientTop + 0.5);
        // The primary hand's slot, left of the portrait: to its right, its top the slot's.
        Shown("primaryHand");
        Assert.Equal(Left("primaryHand", slot.Right + 10), tip.Left, 0.01);
        Assert.Equal(Top("primaryHand", slot.Top), tip.Top, 0.01);
        // Unseen once the pointer leaves, its place kept.
        s.H.Move(new System.Numerics.Vector2(2, 2));
        Assert.Equal("none", Tip("primaryHand").Style!.Display.ToString().ToLowerInvariant());
        // The off hand's, at the window's right: no room there, so to its left.
        Shown("offHand");
        Assert.True(slot.Right + 10 + tip.Width > 1440 - 12);
        Assert.Equal(Left("offHand", slot.Left - 10 - tip.Width), tip.Left, 0.01);
        // The armour's, low in the window: shifted up to end 12 px above the window's bottom.
        Shown("armor");
        Assert.True(slot.Top + tip.Height > 960 - 12 && 960 - 12 - tip.Height > 12, $"the armour's slot at {slot.Top}, its tooltip {tip.Height} tall");
        Assert.Equal(Top("armor", 960 - 12 - tip.Height), tip.Top, 0.01);
        // Scrolled past the slot's top: 12 px from the window's top.
        s.Document.Root.ScrollTo(0, 1000 + slot.Top + 20, ScrollMode.Instant);
        s.H.Frame();
        Shown("armor");
        Assert.True(slot.Top < 12, $"the armour's slot at {slot.Top}");
        Assert.Equal(Top("armor", 12), tip.Top, 0.01);
        // A window too narrow for either side: the stylesheet's place, below the slot.
        s.Document.SetViewport(440, 700);
        s.H.Frame();
        Control("primaryHand").ScrollIntoView();
        s.H.Frame();
        Shown("primaryHand");
        Assert.True(slot.Right + 10 + tip.Width > 440 - 12 && slot.Left - 10 - tip.Width < 12);
        Assert.Equal((null, null), (Tip("primaryHand").GetStyle("left"), Tip("primaryHand").GetStyle("top")));
        // (8 px below the slot's padding box, inside its 1 px border.)
        Assert.Equal(lifted.Bottom - 1 + 8, tip.Top, 0.01);
    }

    /// <summary>
    /// The old helpers' branches no item of the data reaches: every character the old <c>escapeHtml</c> escapes (2446–2448;
    /// no name or text has one), <c>itemRarityTag</c> for an item with no rarity (3772–3775) and <c>forgedPartClass</c> for a
    /// part with neither rarity nor element (4366–4368).
    /// </summary>
    [Fact]
    public void TheOldHelpersBranchesNoItemReachesAreKept()
    {
        Assert.Equal("Tom &amp; Jerry's &lt;&quot;blade&quot;&gt;", InventoryMarkup.E("Tom & Jerry's <\"blade\">"));
        Assert.Equal("<span class=\"rarity-tag rarity-common\">Common</span>", InventoryMarkup.RarityTag(null));
        Assert.Equal("<span class=\"rarity-tag rarity-common\">Common</span>", InventoryMarkup.RarityTag(""));
        ForgePartText Part(string? rarity, string? element) => new("Blade", "Roundtable", "roundtable", true, "Iron", rarity, element, "");
        Assert.Equal("spell-element-basic forged-part-elemental", InventoryMarkup.PartClass(Part(null, null)));
        Assert.Equal("spell-element-basic forged-part-elemental", InventoryMarkup.PartClass(Part("", "")));
        Assert.Equal("spell-element-fire forged-part-elemental", InventoryMarkup.PartClass(Part(null, "fire")));
        Assert.Equal("rarity-epic", InventoryMarkup.PartClass(Part("epic", "fire")));
    }

    /// <summary>A staff, whose key numbers have the widest labels (MELEE POWER, ACCURACY, CRIT CHANCE).</summary>
    const string Staff = "weapon-forged-staff-37-abhem2-elegw-ctblk";

    /// <summary>A masterwork armour, whose rarity tag (MASTERWORK, 119.8 px) is the widest word of a name or a meta line.</summary>
    const string Masterwork = "armor-masterwork-avalanche-50-rtmyt-hmwoo-elwol-s1";

    /// <summary>An uncommon artifact whose name has the longest word (Thunderstone, 99.8 px; its tag 109.6 px).</summary>
    const string Earring = "artifact-thunderstone-earring-artifact";

    /// <summary>
    /// The narrow doll (Q99, Q110, Q119, Q121, Q129): a slot too narrow for three columns of numbers has a 48 px picture
    /// and two columns, and one too narrow for two has one, by the slot's own width, with the Field tools rail taking room
    /// or not; at every even window width from 820 to 1920 px, and at 841 and 879 px, three columns (and the 64 px
    /// picture) only from where they're whole (1012 px without the rail, 1272 px with it), one only with the rail from 841
    /// to 1000 px, every label and value whole; an artifact's description one column, the numbers' whole width, clamped
    /// as the old slot clamps it. The picture beside the name and the meta line, but with the rail from 841 to 1058 px
    /// above them, which then take the slot's whole width (Q121), the numbers right under them; the slot's padding 4 px
    /// where it is narrower than a rarity tag, with the rail from 841 to 879 px, else 12 (Q129); no name, meta line or
    /// rarity tag sticking out of its box at any of those widths.
    /// </summary>
    [Fact]
    public void ASlotTooNarrowForThreeColumnsOfNumbersHasTwoAndForTwoOne()
    {
        using var s = new ScreensHarness(1440, 960);
        DollScreenFixtures.OpenWearing(s, DollScreenFixtures.Gear(new ActorEquipment
        {
            PrimaryHand = Staff, OffHand = DollScreenFixtures.KiteShield, Armor = Masterwork, Artifact1 = Earring, Artifact2 = DollScreenFixtures.Plume,
        }));
        var wrong = new List<string>();
        var checkedSlots = 0;
        foreach (var rail in new[] { true, false })
        {
            if (rail)
                s.Document.Body.AddClass("has-field-tools");
            else
                s.Document.Body.RemoveClass("has-field-tools");
            foreach (var width in Enumerable.Range(410, 551).Select(i => i * 2).Concat([841, 879]))
            {
                s.Document.SetViewport(width, 960);
                s.H.Frame();
                var three = width >= (rail ? 1272 : 1012);
                var one = rail && width is >= 841 and <= 1000;
                var above = rail && width is >= 841 and <= 1058;
                var padding = rail && width is >= 841 and <= 879 ? 4f : 12f;
                foreach (var control in s.Document.QuerySelectorAll(".equipment-slot-control.is-compact"))
                {
                    checkedSlots++;
                    var at = $"{(rail ? "with" : "without")} the rail at {width} px, {control.GetAttribute("data-unequip-slot")}";
                    var frame = control.GetBoundingClientRect();
                    var style = control.Style!;
                    var paddings = new[] { style.PaddingTop, style.PaddingRight, style.PaddingBottom, style.PaddingLeft }.Select(p => p.ResolveOr(frame.Width, -1)).ToList();
                    if (paddings.Any(p => p != padding))
                        wrong.Add($"{at}: the padding {string.Join(" ", paddings)}, not {padding}");
                    var picture = control.Descendants().First(e => e.HasClass("equipment-slot-picture")).GetBoundingClientRect();
                    if ((picture.Width, picture.Height) != (three ? (64f, 64f) : (48f, 48f)))
                        wrong.Add($"{at}: a {picture.Width} px picture");
                    // The picture beside the name and the meta line, over both their rows (the meta line starting within its
                    // height, or the name at its top where they are taller), or above them, which then take the slot's
                    // whole width.
                    var stats = control.ElementChildren.First(e => e.HasClass("equipment-slot-stats"));
                    var whole = stats.GetBoundingClientRect();
                    var name = control.ElementChildren.First(e => e.HasClass("equipment-slot-item-name"));
                    var meta = control.ElementChildren.First(e => e.HasClass("equipment-slot-item-meta"));
                    var (n, m) = (name.GetBoundingClientRect(), meta.GetBoundingClientRect());
                    var placed = above
                        ? picture.Bottom <= n.Top && n.Bottom <= m.Top && new[] { n, m }.All(r => Math.Abs(r.Left - whole.Left) < 0.5 && Math.Abs(r.Width - whole.Width) < 0.5)
                        : picture.Right + 12 <= n.Left + 0.5 && picture.Right + 12 <= m.Left + 0.5 && picture.Top <= n.Top + 0.5
                            && (m.Top <= picture.Bottom + 0.5 || Math.Abs(n.Top - picture.Top) < 0.5);
                    if (!placed)
                        wrong.Add($"{at}: the picture {picture}, the name {n}, the meta line {m} ({(above ? "not above" : "not beside")})");
                    // The numbers right under them (the row's 4 px and their own 6 px), whatever room the slot has to spare.
                    var under = whole.Top - (above ? m.Bottom : Math.Max(picture.Bottom, m.Bottom));
                    if (Math.Abs(under - 10) > 0.5)
                        wrong.Add($"{at}: the numbers {under} px under the meta line and the picture");
                    // Nothing sticks out of its box: the name, the meta line, a rarity tag in it.
                    var tags = meta.Descendants().Where(e => e.HasClass("rarity-tag")).Select(e => e.GetBoundingClientRect()).ToList();
                    if (name.ScrollWidth > name.ClientWidth || meta.ScrollWidth > meta.ClientWidth || tags.Any(t => t.Right > m.Right + 0.01f))
                        wrong.Add($"{at}: \"{name.TextContent}\" ({name.ScrollWidth} of {name.ClientWidth} px), \"{meta.TextContent}\" ({meta.ScrollWidth} of {meta.ClientWidth} px, its tags to {string.Join(", ", tags.Select(t => t.Right))} of {m.Right}) sticking out");
                    var cells = stats.ElementChildren.ToList();
                    var artifact = control.GetAttribute("data-item-category") == "artifact";
                    var tops = cells.Select(c => c.GetBoundingClientRect().Top).ToList();
                    var columns = tops.Count(top => Math.Abs(top - tops[0]) < 0.5);
                    if (columns != (artifact || one ? 1 : three ? 3 : 2))
                        wrong.Add($"{at}: {columns} columns");
                    if (artifact)
                    {
                        // One column, the numbers' whole width (the description clamped in it as the old slot clamps it).
                        var (cell, all) = (cells[0].GetBoundingClientRect().Width, stats.GetBoundingClientRect().Width);
                        if (Math.Abs(cell - all) > 0.5)
                            wrong.Add($"{at}: the description {cell} px wide of {all}");
                        continue;
                    }
                    var cut = cells.SelectMany(c => c.ElementChildren).Where(text => text.ScrollWidth > text.ClientWidth).Select(text => text.TextContent).ToList();
                    if (cut.Count > 0)
                        wrong.Add($"{at}: {string.Join(", ", cut)} cut");
                }
            }
        }
        Assert.Empty(wrong);
        Assert.Equal(2 * 553 * 5, checkedSlots);
    }
}
