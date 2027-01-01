using System.Globalization;
using System.IO.Compression;
using System.Text.Json;
using Statventure.Game.Ui;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The battle's screen beside the old one (GM5 step C2): the same states as step C1 captured in Chromium
/// (<c>Golden/battle-ui.json.gz</c>), each element where the old page had it. The names and numbers are the captures' where
/// they set a width; what the port shows otherwise on purpose is named here (<see cref="Gone"/>, <see cref="Other"/>, each state's list).
/// </summary>
public class BattleOldScreenTests
{
    internal static readonly Lazy<JsonElement> Captures = new(() =>
    {
        using var stream = new GZipStream(File.OpenRead(Golden.GoldenPath("battle-ui").Replace(".png", ".json.gz", StringComparison.Ordinal)), CompressionMode.Decompress);
        return JsonDocument.Parse(stream).RootElement;
    });

    /// <summary>Each element's name within <paramref name="top"/>: its id, or its place in its parent's by class, with the box given.</summary>
    internal static Dictionary<string, UiElement> Named(UiElement top)
    {
        var named = new Dictionary<string, UiElement>();
        void Walk(UiElement element, string name)
        {
            named[name] = element;
            var counts = new Dictionary<string, int>();
            foreach (var child in element.ElementChildren)
            {
                var kind = child.Tag == "li" ? "li" : child.Id is { Length: > 0 } id ? "#" + id : child.GetAttribute("data-combat-target") is { } target ? $"[{target}]" : child.ClassName.Trim().Split(' ')[0] is { Length: > 0 } c ? "." + c : child.Tag;
                var count = counts[kind] = counts.GetValueOrDefault(kind) + 1;
                Walk(child, kind[0] == '#' ? kind : $"{name} {kind}{(count > 1 ? $":{count}" : "")}");
            }
        }
        Walk(top, "#" + top.Id);
        return named;
    }

    /// <summary>What the port's page doesn't have, or has instead, in every state: the stage's 3D part, the effects (D1), the log (C3), a portrait's drawing (the figure's picture or its initials here).</summary>
    static readonly string[] Gone = ["#battle-scenery .", "#battle-figures", ".battle-season-fx", ".sprite-svg", ".battle-initials", "#battle-fx .", "#battle-log", "#battle-announcer"];

    /// <summary>
    /// What differs in every state: the enemies' places (the old stage sorted them by their figures' size: C4), the weapon's
    /// name (another item's), the folded rules (the engine lays nothing out in a closed <c>details</c>), the banner that isn't
    /// shown (the old one kept its last text; <see cref="BattleOldStageTests"/> has it shown).
    /// </summary>
    static readonly string[] Other = ["[enemy-", "#combat-equipped-weapon", ".combat-rules p", "#battle-banner"];

    [Theory]
    [InlineData("turn", 130)]
    [InlineData("small-window", 130)]
    // "Speed up" is on (C5).
    [InlineData("fast", 130)]
    // Here the old one has companions along: who fights is left out.
    [InlineData("items-empty", 50, "#battle-field ", "#combat-player ", "#battle-turn-list ")]
    [InlineData("spells-empty", 50, "#battle-field ", "#combat-player ", "#battle-turn-list ")]
    // The heading ends where the result's sentence begins, which has other numbers, or no town (GM4).
    [InlineData("defeat", 40, "h1", "#combat-outcome", "#battle-field ", "#combat-player ", "#battle-turn-list ")]
    [InlineData("escaped", 40, "h1", "#combat-outcome", "#battle-field ", "#combat-player ", "#battle-turn-list ")]
    // With no enemy left the old page chose the hero as the target, the port nobody. One button, "Continue" (GM5-21); the experience in a line for each hero (GM5-27), the note without the choice.
    [InlineData("victory-empty", 80, "#battle-field [player] .battle-actor-status", "#battle-field [player] .battle-actor-marker", "h1", "#combat-outcome", "#combat-loot-discard", "#combat-loot-keep", "#combat-loot-exp strong", "#combat-loot-note", ".picker-intro")]
    // Other enemies to choose from (GM9).
    [InlineData("setup", 10, "option")]
    [InlineData("setup-fallen", 10, "option")]
    public void EveryElementStandsWhereTheOldPageHadIt(string name, int atLeast, params string[] others)
    {
        var state = Captures.Value.GetProperty("states").EnumerateArray().Single(s => s.GetProperty("name").GetString() == name);
        using var h = new GameUiHarness(state.GetProperty("width").GetInt32(), state.GetProperty("height").GetInt32());
        new BattleScreenFixtures().Fixtures.Concat(BattleScreenFixtures.WithoutPicture).First(f => f.Name == $"battle-{name}-light" || f.Name == $"battle-{name}-dark").Setup(h);
        // The window over these two is the port's own (GM5-49): behind it the page has no scroll bar, which the old one had.
        if (name is "defeat" or "escaped")
            h.Document.Body.RemoveClass(GameWindows.ModalOpenClass);
        // The choice of a weather is the port's own (GM5 step A7).
        if (name is "setup" or "setup-fallen")
            h.Q("#combat-weather-select").Parent!.Remove();
        // The capture measured without transforms.
        h.Document.AddStylesheet(Captures.Value.GetProperty("freeze").GetString()! + " * { transform: none !important; translate: none !important; }", "freeze");
        h.Frame();

        // The old page's tree, for its elements' names; their boxes are the capture's, in the tree's order.
        var (old, boxes) = OldPage(h.Document, state);
        bool Counts(string key) => !Gone.Concat(Other).Concat(others).Any(part => key.Contains(part, StringComparison.Ordinal));
        var (problems, compared) = (new List<string>(), 0);
        foreach (var top in old.Body.ElementChildren.Where(e => e.Id == "combat-view" || e.HasClass("modal-layer")))
        {
            var (there, here) = (Named(top), Named(h.Q("#" + top.Id)));
            problems.AddRange(there.Keys.Except(here.Keys).Where(Counts).Select(key => $"{key}: not there"));
            problems.AddRange(here.Keys.Except(there.Keys).Where(Counts).Select(key => $"{key}: the old page has none"));
            foreach (var key in there.Keys.Intersect(here.Keys).Where(Counts))
            {
                if (Box(boxes[there[key]]) is not { } want)
                    continue;
                compared++;
                var box = here[key].GetBoundingClientRect();
                double[] got = [box.X, box.Y, box.Width, box.Height];
                if (want.Zip(got).Any(pair => Math.Abs(pair.First - pair.Second) > 0.05))
                    problems.Add($"{key}: {Words(got)}, the old page {Words(want)}");
            }
        }
        Assert.True(problems.Count == 0, $"{name}: {problems.Count} differences\n" + string.Join("\n", problems.Take(40)));
        Assert.True(compared >= atLeast, $"only {compared} elements compared");
    }

    /// <summary>The old page of a state, its text measured by nobody, and each element's row in the capture.</summary>
    internal static (UiDocument Old, Dictionary<UiElement, JsonElement> Boxes) OldPage(UiDocument beside, JsonElement state)
    {
        var old = new UiDocument(beside.Fonts);
        Markup.SetInnerHtml(old.Body, state.GetProperty("markup").GetString()!);
        var all = old.Body.Descendants().Prepend(old.Body).Prepend(old.Root).ToList();
        var rows = state.GetProperty("elements");
        Assert.Equal(rows.GetArrayLength(), all.Count);
        return (old, all.Zip(rows.EnumerateArray()).ToDictionary(pair => pair.First, pair => pair.Second));
    }

    /// <summary>An element's box in the capture (left, top, width, height); none: it was not laid out.</summary>
    internal static double[]? Box(JsonElement row) =>
        row.ValueKind == JsonValueKind.Array ? [.. row.EnumerateArray().Skip(1).Take(4).Select(number => number.GetDouble())] : null;

    internal static string Words(double[] box) => string.Join(" ", box.Select(v => v.ToString("0.##", CultureInfo.InvariantCulture)));
}
