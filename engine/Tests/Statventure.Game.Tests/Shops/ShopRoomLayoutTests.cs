using System.Globalization;
using System.Numerics;
using Statventure.Core;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The shops' windows over their rooms (GM6 step C2; <c>Assets/UI/styles/shop.css</c>, GM6-45, GM6-58, GM6-113, GM6-114): how much of the room
/// shows, that nothing lies over anything else in any tab at any size of the window and of the UI, and that the room stands still behind it all.
/// </summary>
[Collection("GPU")]
public class ShopRoomLayoutTests(GpuFixture gpu)
{
    static readonly string[] Pack = [.. ShopWindow.Arms, .. ShopWindow.Some(4, "consumable-ingredient-meadowmint-ingredient"), .. ShopWindow.Wares];

    /// <summary>The window in every tab of every shop, each with something in it.</summary>
    static IEnumerable<string> EveryTab(ShopWindow w)
    {
        foreach (var tab in (string[])["buy", "sell"])
            foreach (var shop in (string[])["general", "tailor", "blacksmith"])
            {
                w.Open(shop, tab);
                yield return $"{shop} {tab}";
            }
        w.Click("#shop-reforge-mode");
        yield return "blacksmith reforge, empty";
        w.Lay(ShopWindow.Bow);
        w.Press(ShopWindow.Part(1));
        yield return "blacksmith reforge";
        w.Screen.Frame.Close();
        w.OpenApothecary();
        yield return "apothecary potions";
        foreach (var tab in (string[])["ingredients", "brewing", "recipes", "sell"])
        {
            w.Click($"#apothecary-{tab}-mode");
            yield return $"apothecary {tab}";
        }
    }

    static UiElement Hall(ShopWindow w) => w.Q($"#{w.Prefix}-modal .shop-hall");
    static UiElement? In(ShopWindow w, string selector) => Hall(w).Descendants().FirstOrDefault(e => e.Matches(selector) && Box(e) is { Width: > 0, Height: > 0 });
    static RectF Box(UiElement e) => e.GetBoundingClientRect();
    static string F(RectF r) => string.Create(CultureInfo.InvariantCulture, $"{r.Left:0.#},{r.Top:0.#} to {r.Right:0.#},{r.Bottom:0.#}");

    [Theory]
    [InlineData(1440, 950, 1f)]
    [InlineData(2560, 1440, 1f)]
    [InlineData(3440, 1440, 1.5f)]
    [InlineData(1280, 720, 1f)]
    [InlineData(1280, 720, 1.25f)]
    [InlineData(1280, 720, 1.5f)]
    [InlineData(1000, 1300, 1f)]
    [InlineData(820, 600, 1f)]
    [InlineData(820, 600, 1.25f)]
    [InlineData(820, 600, 1.35f)]
    [InlineData(820, 600, 1.5f)]
    public void NothingLiesOverAnythingElse(int width, int height, float scale)
    {
        using var w = new ShopWindow(width / scale, height / scale, scale, hero: ShopWindow.Hero(Pack), place: ShopWindow.Alderkeep);
        var beside = width / scale >= 600;
        foreach (var tab in EveryTab(w))
        {
            var hall = Hall(w);
            var inside = Box(hall);
            void Check(bool holds, string what) => Assert.True(holds, $"{tab} at {width} x {height}, {scale}: {what}");
            RectF Of(string selector) => Box(In(w, selector) ?? throw new InvalidOperationException($"{tab}: no {selector}"));

            // From the top: the title, the tabs with their line, the panels, the message's line.
            var (header, toolbar, workspace, status) = (Of(".shop-header"), Of(".shop-toolbar"), Of(".shop-workspace"), Of(".shop-status"));
            Check(header.Bottom <= toolbar.Top + 0.5 && toolbar.Bottom <= workspace.Top + 0.5 && workspace.Bottom <= status.Top + 1.5, $"title {F(header)}, tabs {F(toolbar)}, panels {F(workspace)}, message {F(status)}");
            foreach (var part in (RectF[])[header, toolbar, workspace, status])
                Check(part.Left >= inside.Left && part.Right <= inside.Right, $"{F(part)} sticks out of {F(inside)}");
            // The purse, its words and the ×.
            var (purse, close, title) = (Of(".shop-purse"), Of(".modal-close"), Of("h2"));
            Check(title.Right <= purse.Left && purse.Right <= close.Left, $"title {F(title)}, purse {F(purse)}, × {F(close)}");
            // The tabs, the line about the goods and "sell all" beside or below each other.
            var strip = Hall(w).Descendants().Where(e => (e.Tag == "button" || e.HasClass("shop-meta")) && toolbar.Contains(new((Box(e).Left + Box(e).Right) / 2, (Box(e).Top + Box(e).Bottom) / 2))).Select(Box).ToList();
            Check(strip.Count >= 3 && strip.TrueForAll(a => strip.TrueForAll(b => a == b || !Meet(a, b))), "the tabs' line: " + string.Join("; ", strip.Select(F)));

            // The two panels: side by side, or one under the other where the window is too narrow.
            var panels = Hall(w).Descendants().Where(e => (e.HasClass("shop-list-panel") || e.HasClass("shop-detail-panel") || e.HasClass("cauldron-panel")) && Box(e).Height > 0).ToList();
            Check(panels.Count == 2, $"{panels.Count} panels");
            var (one, other) = (Box(panels[0]), Box(panels[1]));
            Check(!Meet(one, other) && (beside ? Math.Abs(one.Top - other.Top) < 1 : Math.Abs(one.Left - other.Left) < 1), $"panels {F(one)} and {F(other)}");
            // In Buy the list stands on the right, in a small window as in a large one.
            if (beside && In(w, ".shop-workspace")!.GetAttribute("data-mode") == "buy")
                Check(Box(panels.Single(panel => panel.HasClass("shop-list-panel"))).Left > Math.Min(one.Left, other.Left), "the list on the left");
            foreach (var panel in panels)
            {
                Check(Box(panel).Height >= (beside ? 280 : 100), $"a panel only {Box(panel).Height} high");
                Check(Box(panel).Top >= workspace.Top - 1 && Box(panel).Bottom <= workspace.Bottom + 1, $"panel {F(Box(panel))} sticks out of {F(workspace)}");
            }
            // A list with more than it shows reaches down to its panel's edge.
            if (beside && In(w, ".shop-stock-list") is { } list && list.ScrollHeight > list.ClientHeight + 1)
                Check(Math.Abs(Box(list.ParentElement!).Bottom - Box(list).Bottom) < 2, $"the list {F(Box(list))} in its panel {F(Box(list.ParentElement!))}");
            // Every row's words and buttons lie in the row, the name with room to be read.
            foreach (var row in w.Rows)
            {
                var all = Box(row);
                var name = Box(row.Descendants().First(e => e.Tag == "strong"));
                Check(name.Width >= 60, $"\"{ShopWindow.Name(row)}\" has {name.Width} px");
                foreach (var button in row.Descendants().Where(e => e.Tag == "button").Select(Box))
                    Check(button.Left >= all.Left && button.Right <= all.Right && button.Bottom <= all.Bottom && !Meet(button, name), $"a button {F(button)} in the row {F(all)}, its name {F(name)}");
            }
            // The window needs to scroll only where the panels would be too low otherwise.
            Check(hall.ScrollHeight <= hall.ClientHeight || workspace.Height < 291 || !beside, $"it scrolls: {hall.ScrollHeight} in {hall.ClientHeight}");
        }
    }

    /// <summary>
    /// GM6-156: in a window of up to 1240 px a ware's name has the row's whole width beside its picture; price and buttons stand under it, the
    /// price at the left and the buttons at the right, on two lines only where they don't fit on one. In a wider one, and without a price, all is one line.
    /// </summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1240, 720)]
    [InlineData(1000, 700)]
    [InlineData(820, 600)]
    [InlineData(560, 700)]
    public void ANarrowWindowsRowsKeepTheirNames(int width, int height)
    {
        using var w = new ShopWindow(width, height, hero: ShopWindow.Hero(Pack), place: ShopWindow.Alderkeep);
        var (together, apart, alone) = (0, 0, 0);
        foreach (var tab in EveryTab(w))
            foreach (var row in w.Rows.Where(row => !row.HasClass("reforge-option")))
            {
                RectF Of(string selector) => Box(row.Descendants().First(e => e.Matches(selector)));
                // The row's inside: its edges, 4 px of them for the rarity, and its padding.
                var (all, art, words) = (Box(row), Of(".shop-row-art"), Of(".shop-row-main"));
                var (left, right) = (all.Left + 14, all.Right - 11);
                var actions = Of(".shop-row-actions");
                var price = row.Descendants().FirstOrDefault(e => e.HasClass("shop-row-price")) is { } said ? Box(said) : (RectF?)null;
                if (width > 1240)
                {
                    Assert.True(words.Right < (price ?? actions).Right && art.Width == 66, $"{tab}: words {F(words)}, row {F(all)}");
                    continue;
                }
                Assert.Equal((left, 48f), (art.Left, art.Width));
                Assert.Equal(left + 58, words.Left, 0.1);
                Assert.Equal(right, actions.Right, 0.1);
                // A recipe the hero knows, a piece for the anvil: no price, so the button has room beside the words.
                if (price is not { } it)
                {
                    Assert.True(words.Right <= actions.Left && Meet(words with { X = actions.Left }, actions), $"{tab}: buttons {F(actions)}, words {F(words)}");
                    alone++;
                    continue;
                }
                Assert.Equal(right, words.Right, 0.1);
                Assert.True(actions.Top >= words.Bottom && it.Top >= words.Bottom, $"{tab}: price {F(it)}, buttons {F(actions)}, words {F(words)}");
                Assert.Equal(words.Left, it.Left, 0.1);
                var fits = 58 + it.Width + 10 + actions.Width <= right - left;
                Assert.True(fits ? Meet(it with { X = actions.Left }, actions) : actions.Top >= it.Bottom, $"{tab}: price {F(it)}, buttons {F(actions)}, room for both: {fits}");
                (together, apart) = fits ? (together + 1, apart) : (together, apart + 1);
            }
        Assert.True(width > 1240 || together > 0 && alone > 0);
        // The smallest window has rows of both kinds.
        Assert.True(width != 820 || apart > 0);
    }

    static bool Meet(RectF a, RectF b) => a.Left < b.Right - 0.5 && b.Left < a.Right - 0.5 && a.Top < b.Bottom - 0.5 && b.Top < a.Bottom - 0.5;

    /// <summary>GM6-113: the panels over the lower half, at least 400 px where the old 58 % gave as much, and never too low for two rows.</summary>
    [Theory]
    [InlineData(1440, 950, 0.50)]
    [InlineData(2560, 1440, 0.50)]
    [InlineData(1280, 800, 0.522)]
    [InlineData(1280, 720, 0.58)]
    [InlineData(1000, 1300, 0.50)]
    [InlineData(820, 600, 0.54)]
    public void TheRoomShowsAboveThePanels(int width, int height, double part)
    {
        using var w = new ShopWindow(width, height, hero: ShopWindow.Hero(Pack));
        foreach (var tab in EveryTab(w))
        {
            var (hall, workspace) = (Hall(w), Box(In(w, ".shop-workspace")!));
            // A third line about the goods in the small window takes a little of that, as long as two rows are left.
            var squeezed = height == 600 && Box(In(w, ".shop-toolbar")!).Height > 90;
            Assert.InRange(workspace.Height / hall.ClientHeight, squeezed ? 290.0 / hall.ClientHeight - 0.001 : part - 0.005, part + 0.005);
            // They stand at the bottom: only the message's line is below them.
            Assert.InRange(Box(hall).Bottom - workspace.Bottom, 20, 60);
        }
    }

    /// <summary>The room fills the window's inside and stays there when a low window scrolls.</summary>
    [Theory]
    [InlineData(1440, 950, 1f, false)]
    [InlineData(2560, 1440, 1f, false)]
    [InlineData(1280, 720, 1.5f, true)]
    [InlineData(820, 600, 1f, false)]
    [InlineData(820, 600, 1.25f, true)]
    [InlineData(820, 600, 1.5f, true)]
    public void TheRoomStaysWhereItIs(int width, int height, float scale, bool scrolls)
    {
        using var w = new ShopWindow(width / scale, height / scale, scale, hero: ShopWindow.Hero(Pack), place: ShopWindow.Millhaven, extra: TownRoomsTests.Painted);
        w.Towns.Minutes = 600;
        w.Rooms.Come("smithy-oak-day");
        w.Open("blacksmith", "sell");
        var hall = Hall(w);
        Assert.Equal(scrolls, hall.ScrollHeight > hall.ClientHeight);
        foreach (var to in (float[])[0, 40, 10000])
        {
            hall.ScrollTop = to;
            w.H.Frame();
            // Within the hall's edge, whose thickness is whole device pixels.
            var (outside, room) = (Box(hall), Box(w.Q("#shop-scene .shop-room")));
            Assert.True(Math.Abs(room.Left - outside.Left) <= 1.5 && Math.Abs(room.Top - outside.Top) <= 1.5 && Math.Abs(room.Bottom - outside.Bottom) <= 1.5, $"scrolled to {hall.ScrollTop}: the room {F(room)} in {F(outside)}");
            Assert.InRange(outside.Right - room.Right, 0, scrolls ? 20 : 1.5);
        }
        Assert.Equal(scrolls, hall.ScrollTop > 0);
        // By the wheel too, over the title.
        hall.ScrollTop = 0;
        w.H.Frame();
        w.Document.Input.Wheel(w.H.Middle(In(w, "h2")!), new Vector2(0, 120));
        w.H.Wait(0.5);
        Assert.Equal(scrolls, hall.ScrollTop > 0);
    }

    /// <summary>The words over the room stand on dark strips, so that they can be read over a white one (the test's day) too.</summary>
    [Theory]
    [InlineData(1440, 950)]
    [InlineData(820, 600)]
    public void TheWordsCanBeReadOverABrightRoom(int width, int height)
    {
        using var w = new ShopWindow(width, height, hero: ShopWindow.Hero(Pack), place: ShopWindow.Millhaven, extra: TownRoomsTests.Painted);
        w.Towns.Minutes = 600;
        w.Rooms.Come("smithy-oak-day");
        w.Open("blacksmith", "sell");
        var render = GameScreenTests.Render(gpu.Device, w.H, width, height);
        // The room is there: in the middle of the picture's upper part it is brighter than any of the window's own grounds.
        double Light(double x, double y)
        {
            var at = ((int)y * width + (int)x) * 4;
            return (render.Pixels[at] + render.Pixels[at + 1] + render.Pixels[at + 2]) / 3.0;
        }
        var toolbar = Box(In(w, ".shop-toolbar")!);
        Assert.True(Light(toolbar.Right - 30, toolbar.Top + 20) > 110, $"no room to see: {Light(toolbar.Right - 30, toolbar.Top + 20)}");
        foreach (var strip in (string[])[".shop-meta", ".shop-purse"])
        {
            var box = Box(In(w, strip)!);
            Assert.InRange(Light(box.Left + 4, (box.Top + box.Bottom) / 2), 0, 75);
            Assert.InRange(Light(box.Right - 4, box.Top + 4), 0, 75);
        }
        // The line's strip is as long as its words, not as the window.
        Assert.True(Box(In(w, ".shop-meta")!).Width < width * 0.75f);
    }
}
