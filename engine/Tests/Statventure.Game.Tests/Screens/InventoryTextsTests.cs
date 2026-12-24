using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Screens.Inventory;
using Statventure.Packs;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The inventory's texts against the old functions' (GM3 step 15, GM3-P35; Docs/Game/Arms.md, "How it works", step 15), as
/// the <c>inventory</c> oracle wrote them in the old page, each part's markup as a canonical text (<see cref="Canon"/>, the
/// oracle's <c>inventoryCanon</c>): the list (<c>renderOwnedItems</c>) through the screen itself on Ser Alrik's sheet with
/// each case's gear, filter, slot and Dev Mode; the details (<c>itemDetailMarkup</c>) of every family's ids on sheets
/// wearing gear; a favourite toggled through a row's ★/☆ (<c>toggleItemFavorite</c>: the status line, the favourites, the
/// focus, the list after); the potions' Use (GM6 step B5) and one drunk (<c>usePotionOutsideBattle</c>). The port's own boxes (a row's still, Q6; the key item's picture box, Q90) are left out of its
/// side; the old drawn art inside a <c>.forged-art</c> box out of both.
/// </summary>
public partial class InventoryTextsTests
{
    const string Module = "inventory";

    static IEnumerable<(JsonElement Input, JsonElement Output)> Part(string part) =>
        OldGameReference.Load(Module).Cases.Where(c => c.Input.GetProperty("part").GetString() == part);

    /// <summary>The settlements' names the details' shop offers name, as the old page read them (step 12's seam: the world is GM6's).</summary>
    static readonly Lazy<IReadOnlyDictionary<string, string>> Places = new(() =>
    {
        var places = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (_, output) in Part("details"))
            foreach (var place in output.GetProperty("places").EnumerateObject())
                if (place.Value.GetString() is { } name)
                    places[place.Name] = name;
        return places;
    });

    /// <summary>The item rules with the two names the old texts hold and the screen leaves for later (Q95): the classes' and the settlements'.</summary>
    static readonly Lazy<ItemRules> NamedRules = new(() =>
    {
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data"))]);
        var catalogue = ItemCatalogue.Load(data);
        _ = (catalogue.Artifacts, catalogue.KeyItems);
        return new ItemRules(catalogue, ForgeItemForms.Rules)
        {
            ClassNames = ArtifactOracle.Names.Classes,
            SettlementName = (region, settlement) => Places.Value.GetValueOrDefault(region + "/" + settlement),
        };
    });

    // JavaScript's white space (\s and String.prototype.trim): Unicode's Zs, the line terminators and the BOM.
    const string Space = "[\t\n\v\f\r \u00a0\u1680\u2000-\u200a\u2028\u2029\u202f\u205f\u3000\ufeff]";
    static readonly Regex Spaces = new(Space + "+", RegexOptions.CultureInvariant);
    static readonly Regex Blank = new("^" + Space + "*$", RegexOptions.CultureInvariant);

    /// <summary>
    /// The oracle's canonical text of <paramref name="nodes"/>: each element as its tag with its attributes (names in lower
    /// case, sorted as JavaScript sorts strings), its children, its end; each text that isn't blank with its white space runs
    /// made one space; a <c>.forged-art</c> box without its contents. With <paramref name="port"/> the port's own boxes are
    /// left out: the surfaces (the pictures, Q6) and the key item's box (Q90).
    /// </summary>
    internal static string Canon(IEnumerable<UiNode> nodes, bool port = true)
    {
        var output = new List<string>();
        Walk(nodes, port, output);
        return string.Join("\n", output);
    }

    static void Walk(IEnumerable<UiNode> nodes, bool port, List<string> output)
    {
        string? text = null;
        void Flush()
        {
            if (text is null)
                return;
            var collapsed = Spaces.Replace(text, " ");
            if (!Blank.IsMatch(collapsed))
                output.Add(Quote(collapsed));
            text = null;
        }
        foreach (var node in nodes)
        {
            if (node is UiText t)
            {
                // One text node in the DOM, as the old page's parser makes it.
                text = (text ?? "") + t.Text;
                continue;
            }
            Flush();
            if (node is not UiElement e || (port && (e.Tag == "surface" || e.HasClass("key-item-art"))))
                continue;
            var attributes = e.Attributes.Select(a => a.Key.ToLowerInvariant() + "=" + Quote(a.Value)).OrderBy(a => a, StringComparer.Ordinal).ToList();
            output.Add("<" + e.Tag + (attributes.Count > 0 ? " " + string.Join(" ", attributes) : "") + ">");
            if (!e.HasClass("forged-art"))
                Walk(e.Children, port, output);
            output.Add("</" + e.Tag + ">");
        }
        Flush();
    }

    /// <summary>The old rows' words with one said twice ("Ingredient · Ingredient", an artifact's, a key item's) said once, as the port's do (GM6-74); how many rows said one twice.</summary>
    static (string List, int Twice) SaidOnce(string old) => (TwiceInARow().Replace(old, "$1"), TwiceInARow().Count(old));

    [GeneratedRegex("(<span>\n\"(Ingredient|Artifact|Key Item)\"\n</span>\n)<span>\n\"· \\2\"\n</span>\n")]
    private static partial Regex TwiceInARow();

    static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    /// <summary>The first line where two canonical texts part, with a few lines around it (none: equal).</summary>
    static string? Difference(string old, string port)
    {
        if (old == port)
            return null;
        var a = old.Split('\n');
        var b = port.Split('\n');
        var at = 0;
        while (at < a.Length && at < b.Length && a[at] == b[at])
            at++;
        string Around(string[] lines) => string.Join("\n", lines.Skip(Math.Max(0, at - 3)).Take(7));
        return $"line {at + 1}:\n--- old\n{Around(a)}\n--- port\n{Around(b)}";
    }

    /// <summary>A case's sheet wearing its gear.</summary>
    static ActorSheet Hero(JsonElement input) => SheetCases.Sheet(input.GetProperty("sheet")) with { Gear = ItemRulesTests.Gear(input.GetProperty("gear")) };

    static string? Text(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>The screens with the inventory over Ser Alrik's sheet, which each case's sheet then replaces.</summary>
    sealed class Window : IDisposable
    {
        public Window()
        {
            S = new ScreensHarness(InventoryScreenFixtures.Width, InventoryScreenFixtures.Height);
            Inventory.Attach(S.Parts);
            S.H.Frame();
            SheetHeroes.OpenPlayed(S);
        }

        public ScreensHarness S { get; }
        public InventoryScreen Inventory { get; } = new();

        /// <summary>The window opened for a case: its sheet and Dev Mode, opened for its slot, its filter clicked (the old <c>openInventory</c> and the filter's button).</summary>
        public void Open(JsonElement input)
        {
            var hero = Hero(input);
            S.H.Settings.DevMode = SheetCases.DevMode(input);
            S.Session.Change(save => save with { Hero = hero, Look = SheetHeroes.Look(hero.Race!) });
            S.H.Ui.Commands.Run(InventoryScreen.OpenCommand, Text(input, "slot"));
            S.H.Frame();
            S.H.Click(S.Q($"#inventory-modal [data-item-filter=\"{Text(input, "filter") ?? "all"}\"]"));
            S.H.Frame();
        }

        public UiElement List => S.Q("#owned-items-list");

        public void Dispose() => S.Dispose();
    }

    [Fact]
    public void TheApprovalHeroIsSerAlrik()
    {
        // The oracle's approval cases stand on the fixtures' hero: the played human (SheetHeroes.Played).
        var (input, _) = Part("list").First();
        var old = SheetCases.Sheet(input.GetProperty("sheet"));
        using var window = new Window();
        var played = SheetHeroes.Played(SheetHeroes.Context(window.S.H), "human");
        static string Of(ActorSheet s) => string.Join(" ", s.Race, s.Level, s.Experience.ToString(CultureInfo.InvariantCulture), s.FreePoints, s.ClassPoints,
            s.Attributes, s.SpentPoints, s.Bonuses, s.Hp, s.Mana, s.Purse);
        Assert.Equal(Of(played), Of(old));
        var gear = ItemRulesTests.Gear(input.GetProperty("gear"));
        Assert.Equal(InventoryItems.Pack, gear.Items);
        Assert.Equal(InventoryItems.Favourites, gear.Favourites);
        Assert.Equal(InventoryItems.Worn, gear.Equipment);
    }

    [Fact]
    public void TheListIsTheOldOnes()
    {
        var cases = Part("list").ToList();
        Assert.Equal(35, cases.Count);
        using var window = new Window();
        var (problems, twice) = (new List<string>(), 0);
        foreach (var (input, output) in cases)
        {
            window.Open(input);
            var count = window.S.Q("#inventory-count").TextContent;
            if (count != output.GetProperty("count").GetString())
                problems.Add($"{input}: the count {count}, the old {output.GetProperty("count").GetString()}");
            var (old, said) = SaidOnce(output.GetProperty("list").GetString()!);
            twice += said;
            if (Difference(old, Canon(window.List.Children)) is { } difference)
                problems.Add($"{input}: {difference}");
        }
        Assert.Equal(34, twice);
        Assert.True(problems.Count == 0, $"{problems.Count} of {cases.Count} lists differ:\n" + string.Join("\n\n", problems.Take(5)));
    }

    [Fact]
    public void TheDetailsAreTheOldOnes()
    {
        var cases = Part("details").ToList();
        Assert.Equal(11, cases.Count);
        var rules = NamedRules.Value;
        var problems = new List<string>();
        var compared = 0;
        foreach (var (input, output) in cases)
        {
            var hero = Hero(input);
            var state = new InventoryState(rules, hero, rules.Context(SheetCases.Context(input)), SheetCases.DevMode(input));
            var ids = input.GetProperty("ids").EnumerateArray().Select(id => id.GetString()!).ToList();
            var details = output.GetProperty("details").EnumerateArray().Select(d => d.GetString()!).ToList();
            Assert.Equal(ids.Count, details.Count);
            for (var i = 0; i < ids.Count; i++, compared++)
                if (Difference(OldDetails(details[i]), Canon(Markup.Parse(InventoryMarkup.Details(rules.GetOrUnavailable(ids[i]), state)))) is { } difference)
                    problems.Add($"{ids[i]}: {difference}");
        }
        Assert.Equal(383, compared);
        Assert.True(problems.Count == 0, $"{problems.Count} of {compared} details differ:\n" + string.Join("\n\n", problems.Take(5)));
    }

    /// <summary>
    /// The old details with what the port says otherwise: Q11's words for an item nothing loaded knows (the user, 2026-12-05), and an
    /// artifact's badge once (GM6-32 in the shops, GM6-79 here).
    /// </summary>
    static string OldDetails(string old) => old.Replace("\"Load the item catalogue to reveal this item's details.\"", Quote(InventoryMarkup.UnavailableText)).Replace(Badge + Badge, Badge);

    const string Badge = "<span>\n\"Artifact\"\n</span>\n";

    [Fact]
    public void TheScreensDetailsLeaveTheTwoNamesForLater()
    {
        // Q95 (the user, 2026-12-12): the classes' and the settlements' names stay out until their milestones (step 12's
        // seams); the details the screen shows are the old ones without them: Bloody Mary's shop offer without the old
        // " · Ravenwatch blacksmith", its effect with the class's id for its name. No other line differs.
        var (input, output) = Part("details").First();
        var ids = input.GetProperty("ids").EnumerateArray().Select(id => id.GetString()!).ToList();
        var old = OldDetails(output.GetProperty("details")[ids.IndexOf(InventoryItems.Masterwork)].GetString()!);
        Assert.Contains("Ravenwatch blacksmith", old);
        using var window = new Window();
        window.Open(input);
        window.Inventory.ShowDetails(ItemRules.Load(window.S.Document.Files!).GetOrUnavailable(InventoryItems.Masterwork));
        var shown = Canon(window.S.Q("#item-detail-panel").Children);
        var a = old.Split('\n');
        var b = shown.Split('\n');
        Assert.Equal(a.Length, b.Length);
        Assert.Equal(
            [
                "\"5 × Blood Crystal · Ravenwatch blacksmith\" -> \"5 × Blood Crystal\"",
                "\"Against Monster or Undead enemies: crit chance +30 points, crit damage +25%\" -> \"Against monster or Undead enemies: crit chance +30 points, crit damage +25%\"",
            ],
            Enumerable.Range(0, a.Length).Where(i => a[i] != b[i]).Select(i => a[i] + " -> " + b[i]));
    }

    /// <summary>
    /// Texts are escaped as the old <c>escapeHtml</c> (2446–2448) escapes them: no item the game loads today has a quote in its
    /// name, but a mod's may, and a row writes the name into its buttons' attributes.
    /// </summary>
    [Fact]
    public void ANamesQuotesAreEscapedAsTheOldOnes()
    {
        Assert.Equal("&lt;b&gt; &amp; &quot;Old&quot; Tom's", InventoryMarkup.E("<b> & \"Old\" Tom's"));
        var button = Markup.Parse($"<button title=\"{InventoryMarkup.E("The \"Twins\"")}\">x</button>").OfType<UiElement>().Single();
        Assert.Equal("The \"Twins\"", button.GetAttribute("title"));
    }

    [Fact]
    public void AFavouriteIsToggledAsTheOldOne()
    {
        var cases = Part("favourite").ToList();
        Assert.Equal(6, cases.Count);
        using var window = new Window();
        foreach (var (input, output) in cases)
        {
            window.Open(input);
            window.Inventory.SetStatus("");
            var id = input.GetProperty("id").GetString()!;
            // The old oracle's click(): the button's own (it may be below the list's fold; a pointer's click is the engine's own test).
            window.List.Descendants().Single(b => b.GetAttribute("data-favorite-item") == id).Click();
            window.S.H.Frame();
            var status = window.S.Q("#inventory-status");
            Assert.Equal(output.GetProperty("status").GetString(), status.TextContent);
            Assert.Equal(output.GetProperty("statusClass").GetString(), status.GetAttribute("class"));
            Assert.Equal(output.GetProperty("favourites").EnumerateArray().Select(f => f.GetString()!), window.S.Session.Current!.Hero!.GearOrEmpty.Favourites);
            Assert.Equal(Text(output, "focused"), window.S.Document.FocusedElement?.GetAttribute("data-favorite-item"));
            Assert.Null(Difference(SaidOnce(output.GetProperty("list").GetString()!).List, Canon(window.List.Children)));
        }
    }

    /// <summary>
    /// The potions' Use, in packs of heroes who gain something from all, from none, from some, and one drunk (GM6 step B5). What the
    /// port says otherwise: no Use for the three cures (GM6-12), that nothing heals an undead (fault A 5), "Consumable · Potion"
    /// (GM6-65), a word once in a row (GM6-74), and a Use that would do nothing says why when it is pressed (GM6-62).
    /// </summary>
    [Fact]
    public void APotionIsUsedAsInTheOldPack()
    {
        var cases = Part("potions").ToList();
        Assert.Equal(12, cases.Count);
        using var window = new Window();
        var (cures, undead, kinds, off) = (0, 0, 0, 0);
        foreach (var (input, output) in cases)
        {
            window.Open(input);
            window.Inventory.SetStatus("");
            if (Text(input, "use") is { } id)
            {
                window.List.Descendants().Single(b => b.GetAttribute("data-use-item") == id).Click();
                window.S.H.Frame();
                var status = window.S.Q("#inventory-status");
                Assert.Equal(output.GetProperty("status").GetString(), status.TextContent);
                Assert.Equal(output.GetProperty("statusClass").GetString(), status.GetAttribute("class"));
                var hero = window.S.Session.Current!.Hero;
                Assert.Equal((output.GetProperty("hp").GetInt32(), output.GetProperty("mana").GetInt32()), (hero.Hp, hero.Mana));
                Assert.Equal(output.GetProperty("items").EnumerateArray().Select(f => f.GetString()!), hero.GearOrEmpty.Items);
                Assert.Equal(output.GetProperty("favourites").EnumerateArray().Select(f => f.GetString()!), hero.GearOrEmpty.Favourites);
            }
            var old = UseOfACure().Replace(output.GetProperty("list").GetString()!, _ =>
            {
                cures++;
                return "";
            });
            // A word is said once (GM6-74); a consumable's kind is what it is used as (GM6-65); a Use that would do nothing can be pressed (GM6-62).
            old = OldKind().Replace(SaidOnce(old).List, match =>
            {
                kinds++;
                return $"{match.Groups[1].Value}{ItemRules.ItemKindLabel(ItemRulesTests.Rules.GetOrUnavailable(match.Groups[2].Value))}\"";
            });
            old = UseTurnedOff().Replace(old, match =>
            {
                off++;
                return $"<button aria-disabled=\"true\" {match.Groups[1].Value} {match.Groups[2].Value}>";
            });
            if (window.S.Session.Current!.Hero.Race == "undead")
                old = HealthRefused().Replace(old, match =>
                {
                    undead++;
                    return match.Value.Replace("Already at full strength", "Potions can't heal you" + (match.Value.Contains("panacea") ? ", and your Mana is full" : ""));
                });
            Assert.Equal(output.GetProperty("count").GetString(), window.S.Q("#inventory-count").TextContent);
            Assert.True(Difference(old, Canon(window.List.Children)) is null, $"{input}: {Difference(old, Canon(window.List.Children))}");
        }
        // Three in each of the five packs with all of them; five Health Potions of each undead, and the Panacea of the one full of Mana.
        Assert.Equal((15, 11), (cures, undead));
        Assert.True(kinds >= 60 && off >= 30, $"{kinds} kinds, {off} buttons");
    }

    [GeneratedRegex("<button [^\n]*data-use-item=\"consumable-(antidote|clarity-draught|purging-elixir)\"[^\n]*>\n\"Use\"\n</button>\n")]
    private static partial Regex UseOfACure();

    [GeneratedRegex("(data-item-id=\"(consumable-[^\"]+)\"(?:(?!data-item-id=).)*?\"· )Consumable\"", RegexOptions.Singleline)]
    private static partial Regex OldKind();

    [GeneratedRegex("<button (class=\"spell-use-button item-use-button\" data-use-item=\"[^\n\"]*\") disabled=\"\" ([^\n]*)>")]
    private static partial Regex UseTurnedOff();

    [GeneratedRegex("<button [^\n]*data-use-item=\"consumable-(potion-of-(\\w+-)?health|panacea)\"[^\n]* title=\"Already at full strength\"")]
    private static partial Regex HealthRefused();
}
