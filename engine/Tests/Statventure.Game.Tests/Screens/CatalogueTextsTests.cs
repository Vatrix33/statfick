using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Random;
using Statventure.Game.Screens.Catalogue;
using Statventure.Game.Screens.Inventory;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>A test's randomness: the draws it is given, in turn (none left: a failure), counted.</summary>
sealed class DrawList : IGameRandom
{
    readonly Queue<double> _draws = new();

    /// <summary>How many draws were taken since the last <see cref="Set"/>.</summary>
    public int Used { get; private set; }

    public void Set(IEnumerable<double> draws)
    {
        _draws.Clear();
        foreach (var draw in draws)
            _draws.Enqueue(draw);
        Used = 0;
    }

    public double Next()
    {
        if (_draws.Count == 0)
            throw new InvalidOperationException("out of draws");
        Used++;
        return _draws.Dequeue();
    }

    public int Next(int n) => (int)Math.Floor(Next() * n);
}

/// <summary>
/// The catalogue's texts and actions against the old functions' (GM3 step 17; Docs/Game/Arms.md, "How it works", step 17),
/// as the <c>item-catalogue</c> oracle wrote them in the old page, the markup as a canonical text
/// (<see cref="InventoryTextsTests.Canon"/>): the list through the screen itself for each case's sheet, filter, slot and
/// search, against the old functions' words in the list Q5 asks for (the oracle's <c>q5</c>, made before the port had
/// consumables and ingredients: without them) and against the old renderAvailableItems' own rows (<c>old</c>), those of the
/// consumables and ingredients among them (GM6 step A2); each Forge with the case's draws (the piece, the status line,
/// the pack, the draws taken); Add's words. The rows' picture boxes (Q6) are left out of the port's side.
/// </summary>
public partial class CatalogueTextsTests
{
    const string Module = "item-catalogue";

    static IEnumerable<(JsonElement Input, JsonElement Output)> Part(string part) =>
        OldGameReference.Load(Module).Cases.Where(c => c.Input.GetProperty("part").GetString() == part);

    static string? Text(JsonElement parent, string name) =>
        parent.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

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

    /// <summary>A canonical list's rows, each its lines from its <c>&lt;article …&gt;</c> to its end (an empty state: none).</summary>
    static List<string> Rows(string canon)
    {
        var rows = new List<string>();
        var lines = canon.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            if (!lines[i].StartsWith("<article ", StringComparison.Ordinal))
                continue;
            var end = Array.IndexOf(lines, "</article>", i);
            rows.Add(string.Join("\n", lines[i..(end + 1)]));
            i = end;
        }
        return rows;
    }

    /// <summary>The inventory and the catalogue over a case's sheet, the run's randomness the test's.</summary>
    sealed class Window : IDisposable
    {
        public Window()
        {
            S = new ScreensHarness(CatalogueScreenFixtures.Width, CatalogueScreenFixtures.Height);
            S.H.Settings.DevMode = true;
            var parts = S.Parts with { Random = Draws };
            Inventory.Attach(parts);
            Catalogue.Attach(parts);
            S.H.Frame();
            SheetHeroes.OpenPlayed(S);
        }

        public ScreensHarness S { get; }
        public InventoryScreen Inventory { get; } = new();
        public CatalogueScreen Catalogue { get; } = new();
        public DrawList Draws { get; } = new();

        /// <summary>The case's sheet with its gear, the inventory opened for its slot, its "+" clicked, its filter's button and its search typed.</summary>
        public void Open(JsonElement input, string? filter = null)
        {
            // The last case's catalogue closed (it covers the inventory's "+").
            S.H.Ui.Windows.Close(Catalogue.Layer);
            var hero = SheetCases.Sheet(input.GetProperty("sheet")) with { Gear = ItemRulesTests.Gear(input.GetProperty("gear")) };
            S.Session.Change(save => save with { Hero = hero, Look = hero.Race is { } race ? SheetHeroes.Look(race) : null });
            S.H.Frame();
            S.H.Ui.Commands.Run(InventoryScreen.OpenCommand, Text(input, "slot"));
            S.H.Frame();
            S.H.Click(S.Q("#item-add-button"));
            Assert.True(Catalogue.IsOpen);
            S.H.Click(S.Q($"#item-picker [data-item-picker-filter=\"{filter ?? Text(input, "filter") ?? "all"}\"]"));
            var search = S.Q("#item-catalogue-search");
            search.Value = Text(input, "search") ?? "";
            search.DispatchEvent(new UiEvent("input", bubbles: true, cancelable: false));
            S.H.Frame();
            InventoryMarkup.SetStatus(S.Q("#inventory-status"), "");
        }

        public UiElement List => S.Q("#available-items-list");

        public void Dispose() => S.Dispose();
    }

    /// <summary>An old row, a consumable's with what it is used as in place of its category's name a second time (GM6-65).</summary>
    static string KindOfUse(string row) => OldKind().Replace(row, match =>
        $"{match.Groups[1].Value} · {ItemRules.ItemKindLabel(ItemRulesTests.Rules.GetOrUnavailable(ItemId().Match(row).Groups[1].Value))}");

    [GeneratedRegex("(\n\" Consumable) · Consumable\\b")]
    private static partial Regex OldKind();

    [GeneratedRegex("data-item-id=\"(consumable-[^\"]+)\"")]
    private static partial Regex ItemId();

    /// <summary>The old rows' words with one said twice ("Artifact · Artifact", a key item's, an ingredient's) said once, as the port's do (GM6-74).</summary>
    static string SaidOnce(string old) => TwiceInARow().Replace(old, "$1");

    [GeneratedRegex("(\n\" (Ingredient|Artifact|Key Item)) · \\2(?= · )")]
    private static partial Regex TwiceInARow();

    static bool IsConsumable(string row) => row.Contains("\n\" Consumable · ", StringComparison.Ordinal);
    static bool IsIngredient(string row) => row.Contains("\n\" Ingredient · ", StringComparison.Ordinal);
    static bool IsRune(string row) => row.Contains("\n\" Rune · ", StringComparison.Ordinal);

    /// <summary>A row of Q5's that the old list hadn't: an armour type's forge row, a masterwork's, a rune's.</summary>
    static bool IsAddedByQ5(string row) => row.Contains("data-forge-masterwork=", StringComparison.Ordinal) || IsRune(row)
        || ForgeItemForms.Rules.ArmorIds.Any(id => row.Contains($"data-forge-type=\"{id}\"", StringComparison.Ordinal));

    [Fact]
    public void TheListIsTheOldFunctionsInQ5sForm()
    {
        var cases = Part("list").ToList();
        Assert.Equal(69, cases.Count);
        using var window = new Window();
        var problems = new List<string>();
        var (consumables, ingredients, twice) = (0, 0, 0);
        foreach (var (input, output) in cases)
        {
            window.Open(input);
            var port = InventoryTextsTests.Canon(window.List.Children);
            var (rows, q5, old) = (Rows(port), SaidOnce(output.GetProperty("q5").GetString()!), Rows(output.GetProperty("old").GetString()!).Select(KindOfUse).Select(SaidOnce).ToList());
            twice += TwiceInARow().Count(output.GetProperty("old").GetString()!);
            var goods = rows.Where(row => IsConsumable(row) || IsIngredient(row)).ToList();
            consumables += goods.Count(IsConsumable);
            ingredients += goods.Count(IsIngredient);
            // Without the consumables and ingredients it is Q5's list; where only those are shown, Q5's was empty.
            var rest = string.Join("\n", rows.Except(goods));
            var difference = goods.Count == 0 ? Difference(q5, port)
                : port != string.Join("\n", rows) ? "there is more than rows"
                : rest.Length == 0 && Rows(q5).Count == 0 ? null
                : Difference(q5, rest);
            // Without what Q5 added it is the old list, the consumables and ingredients in their places; the runes come last.
            difference ??= Difference(string.Join("\n", old), string.Join("\n", rows.Where(row => !IsAddedByQ5(row))));
            if (difference is null && rows.SkipWhile(row => !IsRune(row)).Any(row => !IsRune(row)))
                difference = "a rune before another item";
            if (difference is not null)
                problems.Add($"{input.GetProperty("filter")} {input.GetProperty("slot")} \"{input.GetProperty("search")}\" level {input.GetProperty("sheet").GetProperty("level")}: {difference}");
        }
        Assert.Equal(1274, twice);
        Assert.True(consumables >= 71 && ingredients >= 56, $"only {consumables} consumables' and {ingredients} ingredients' rows compared");
        Assert.True(problems.Count == 0, $"{problems.Count} of {cases.Count} lists differ:\n" + string.Join("\n\n", problems.Take(5)));
    }

    /// <summary>
    /// GM6-74: the pack and the catalogue call each item the same, a word that is its category and its kind once; the dot stays before
    /// what follows it: a masterwork's level, else the price or that no shop sells it.
    /// </summary>
    [Fact]
    public void ThePackAndTheCatalogueSayTheSameWords()
    {
        var rules = ItemRulesTests.Rules;
        var state = new InventoryState(rules, new ActorSheet { Race = "human", Level = 40, Attributes = AttributeSet.All(50) }, rules.Context(SheetContext.Plain), DevMode: true);
        static List<string> Meta(UiElement element) => [.. element.ElementChildren.Where(e => !e.HasClass("rarity-tag") && !e.HasClass("needs-limitless-note")).Select(e => e.TextContent)];
        var (html, rows) = CatalogueMarkup.List(state, new CatalogueSamples(rules), "all", null, "");
        var shown = Markup.Parse(html).OfType<UiElement>().ToList();
        Assert.Equal(rows.Count, shown.Count);
        var said = new Dictionary<string, string>();
        foreach (var (row, element) in rows.Zip(shown).Where(row => row.First.Action is CatalogueAction.Add or CatalogueAction.ForgeMasterwork))
        {
            var item = row.Picture!;
            var pack = Meta(Markup.Element(InventoryMarkup.Row(item, 1, favourite: false, slotFilter: null, state)).Descendants().Single(e => e.HasClass("item-entry-meta")));
            var level = item.ForgedSpec is { } spec ? $" · Level {spec.Level}" : "";
            if (level.Length > 0)
            {
                Assert.Equal($"· Lv {item.ForgedSpec!.Level}", pack[^1]);
                pack.RemoveAt(pack.Count - 1);
            }
            var words = string.Join(" ", pack);
            var tail = level.Length > 0 ? level : " · " + (item.ShopAvailable ? rules.PurchasePriceLabel(item) : "Not sold by shops");
            var line = element.Descendants().Single(e => e.HasClass("rarity-tag")).Parent!;
            Assert.Equal($"{ItemRules.ItemRarityLabel(item.Rarity)} {words}{tail}", line.TextContent);
            said[item.Id] = words + tail;
        }
        Assert.Equal(("Artifact · 1 Platinum · 60 Gold", "Key Item · Not sold by shops", "Ingredient · Not sold by shops"),
            (said[InventoryItems.Artifact], said["key-item-blood-crystal"], said["ingredient-meadowmint"]));
        Assert.Equal(rules.Catalogue.Artifacts.Count + rules.Catalogue.KeyItems.Count + rules.Catalogue.Ingredients.Count, said.Values.Count(words => WordOnce().IsMatch(words)));
    }

    [GeneratedRegex("^(Artifact|Key Item|Ingredient) · (Not sold by shops|\\d)")]
    private static partial Regex WordOnce();

    [Fact]
    public void Q5sListKeepsTheOldRowsAsTheyAre()
    {
        // The old list's rows but the consumables' and ingredients' (the port had none when the oracle made its Q5 list) are
        // the Q5 list's rows but its additions (the armour types' forge rows, the masterworks', the runes'), in the same order
        // and words: the oracle's two lists, which the port's is held to above, agree.
        var compared = 0;
        foreach (var (_, output) in Part("list"))
        {
            var old = Rows(output.GetProperty("old").GetString()!).Where(row => !IsConsumable(row) && !IsIngredient(row)).ToList();
            var q5 = Rows(output.GetProperty("q5").GetString()!).Where(row => !IsAddedByQ5(row)).ToList();
            Assert.Equal(old, q5);
            compared += old.Count;
        }
        Assert.True(compared > 1000, $"only {compared} rows compared");
    }

    [Fact]
    public void AForgeIsTheOldOnesWithTheSameDraws()
    {
        var cases = Part("forge").ToList();
        Assert.Equal(80, cases.Count);
        using var window = new Window();
        var problems = new List<string>();
        foreach (var (input, output) in cases)
        {
            var kind = input.GetProperty("kind").GetString()!;
            var key = input.GetProperty("key").GetString()!;
            window.Open(input, kind == "masterwork" ? "all" : kind);
            window.Draws.Set(input.GetProperty("draws").EnumerateArray().Select(d => d.GetDouble()));
            var button = kind == "masterwork" ? $"[data-forge-masterwork=\"{key}\"]" : $"[data-forge-type=\"{key}\"]";
            // The button's own click (it may be below the list's fold; a pointer's click is the screen tests' own).
            window.S.Q($"#available-items-list {button}").Click();
            window.S.H.Frame();
            var status = window.S.Q("#inventory-status");
            var shown = $"{string.Join(",", window.S.Session.Current!.Hero.GearOrEmpty.Items)} | {status.TextContent} | {status.GetAttribute("class")} | {window.Draws.Used}";
            var old = $"{string.Join(",", output.GetProperty("pack").EnumerateArray().Select(i => i.GetString()))} | {output.GetProperty("status").GetString()} | " +
                $"{output.GetProperty("statusClass").GetString()} | {output.GetProperty("used").GetInt32()}";
            if (shown != old)
                problems.Add($"{kind} {key} at {input.GetProperty("sheet").GetProperty("level")}:\n  old  {old}\n  port {shown}");
        }
        Assert.True(problems.Count == 0, $"{problems.Count} of {cases.Count} forgings differ:\n" + string.Join("\n", problems.Take(5)));
    }

    [Fact]
    public void AnAddIsTheOldOnes()
    {
        var cases = Part("add").ToList();
        Assert.Equal(8, cases.Count);
        using var window = new Window();
        foreach (var (input, output) in cases)
        {
            window.Open(input);
            window.S.Q($"#available-items-list [data-item-id=\"{input.GetProperty("id").GetString()}\"]").Click();
            window.S.H.Frame();
            var status = window.S.Q("#inventory-status");
            Assert.Equal(output.GetProperty("status").GetString(), status.TextContent);
            Assert.Equal(output.GetProperty("statusClass").GetString(), status.GetAttribute("class"));
            Assert.Equal(output.GetProperty("pack").EnumerateArray().Select(i => i.GetString()!), window.S.Session.Current!.Hero.GearOrEmpty.Items);
        }
    }
}
