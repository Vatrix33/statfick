using System.Globalization;
using System.Numerics;
using Statventure.Core;
using Statventure.Game.Settings;
using Statventure.Imaging;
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

    /// <summary>The window over a room of one colour, white by day and black by night, scrolled to its top.</summary>
    static ShopWindow Over(int width, int height, float scale, string hour, GameTheme theme = GameTheme.Dark, string shop = "blacksmith", string tab = "sell", bool castle = false)
    {
        var w = new ShopWindow(width / scale, height / scale, scale, theme, ShopWindow.Hero(Pack), castle ? ShopWindow.Alderkeep : ShopWindow.Millhaven, TownRoomsTests.Painted);
        w.Rooms.AtOnce = true;
        w.Towns.Minutes = hour switch { "day" => 10, "dusk" => 19, _ => 23 } * 60;
        w.Towns.Rooms.Pictures = null;
        w.Towns.Rooms.Pictures = w.Rooms;
        if (shop == "apothecary")
            w.OpenApothecary(tab);
        else
            w.Open(shop, tab);
        w.H.Move(new(2, 2));
        w.H.Wait(0.3);
        return w;
    }

    static double Luminance(RgbaImage picture, double x, double y)
    {
        var at = ((int)y * picture.Width + (int)x) * 4;
        static double Linear(double c) => (c /= 255) <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        return 0.2126 * Linear(picture.Pixels[at]) + 0.7152 * Linear(picture.Pixels[at + 1]) + 0.0722 * Linear(picture.Pixels[at + 2]);
    }

    /// <summary>
    /// GM6-161: the keyboard's ring round a tab, "sell all" and the × is 3 : 1 against what is beside it on both its sides, whatever room is behind
    /// it: over the brightest there can be, the darkest and one between, in both themes; with the pointer on the button too.
    /// </summary>
    [Theory]
    [InlineData("day", GameTheme.Dark)]
    [InlineData("day", GameTheme.Light)]
    [InlineData("dusk", GameTheme.Light)]
    [InlineData("night", GameTheme.Dark)]
    [InlineData("night", GameTheme.Light)]
    public void TheKeyboardsRingCanBeSeenOverEveryRoom(string hour, GameTheme theme)
    {
        const int scale = 2;
        using var w = Over(1000 * scale, 700 * scale, scale, hour, theme);
        var over = Hall(w).ElementChildren.Where(part => part.HasClass("shop-header") || part.HasClass("shop-toolbar")).SelectMany(part => part.Descendants())
            .Where(e => e.Tag == "button" && Box(e).Width > 0).ToList();
        Assert.Equal(["", "shop-buy-mode", "shop-sell-mode", "shop-reforge-mode", "shop-sell-unfavorited"], over.Select(e => e.Id ?? ""));
        foreach (var focused in over)
        {
            Keyboard(w, focused);
            foreach (var pointed in (bool[])[false, true])
            {
                w.H.Move(pointed ? w.H.Middle(focused) : new(2, 2));
                w.H.Wait(0.4);
                var picture = GameScreenTests.Render(gpu.Device, w.H, 1000 * scale, 700 * scale);
                var box = Box(focused);
                var middle = new Vector2((box.Left + box.Right) / 2, (box.Top + box.Bottom) / 2);
                // The ring is 3 px wide, 3 px from the button.
                foreach (var (from, way) in ((Vector2, Vector2)[])[(new(box.Left, middle.Y), new(-1, 0)), (new(box.Right, middle.Y), new(1, 0)), (new(middle.X, box.Top), new(0, -1)), (new(middle.X, box.Bottom), new(0, 1))])
                {
                    double At(float distance) => Luminance(picture, (from.X + way.X * distance) * scale, (from.Y + way.Y * distance) * scale);
                    foreach (var beside in (float[])[1.5f, 7])
                    {
                        var (light, dark) = (Math.Max(At(4.5f), At(beside)), Math.Min(At(4.5f), At(beside)));
                        Assert.True((light + 0.05) / (dark + 0.05) >= 3, $"{focused.Id} {(pointed ? "pointed at " : "")}{way}, {beside} px from it: {(light + 0.05) / (dark + 0.05):0.00}");
                    }
                }
            }
        }
    }

    /// <summary>Gives an element the focus as the keyboard does: the last key pressed says whether a ring shows.</summary>
    static void Keyboard(ShopWindow w, UiElement e)
    {
        w.H.Key("Shift", "ShiftLeft");
        e.Focus();
        w.H.Frame();
        Assert.True(e.Matches(":focus-visible"));
    }

    /// <summary>What stands on a panel, and every other window, keeps the ring it had.</summary>
    [Fact]
    public void OnlyWhatStandsOverTheRoomHasItsRing()
    {
        using var w = Over(1440, 950, 1, "day");
        static (Color?, float) Ring(UiElement e) => (e.Style!.OutlineColor, e.Style.OutlineOffset);
        var tab = w.Q("#shop-buy-mode");
        Keyboard(w, tab);
        var cream = Ring(tab);
        var row = w.Rows[0].Descendants().First(e => e.Tag == "button");
        Keyboard(w, row);
        Assert.NotEqual(cream.Item1, Ring(row).Item1);
        w.Screen.Frame.Close();
        var other = w.H.Layer("other");
        w.Document.Body.Append(other);
        w.H.Ui.Windows.Open(other);
        w.H.Frame();
        var close = other.Descendants().First(e => e.HasClass("modal-close"));
        Keyboard(w, close);
        Assert.NotEqual(cream.Item1, Ring(close).Item1);
        Assert.Equal(2, Ring(close).Item2);
    }
}
