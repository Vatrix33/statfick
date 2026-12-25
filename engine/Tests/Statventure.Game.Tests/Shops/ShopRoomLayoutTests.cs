using System.Globalization;
using System.Numerics;
using Statventure.Core;
using Statventure.Game.Settings;
using Statventure.Imaging;
using Statventure.Platform;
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
            // The window needs to scroll only where the panels would be too low otherwise: not at the usual scale, however small it is.
            Check(hall.ScrollHeight <= hall.ClientHeight || scale > 1 && (workspace.Height < 289 || !beside), $"it scrolls: {hall.ScrollHeight} in {hall.ClientHeight}");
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
            Assert.InRange(workspace.Height / hall.ClientHeight, squeezed ? 288.0 / hall.ClientHeight - 0.001 : part - 0.005, part + 0.005);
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

    static UiElement Status(ShopWindow w) => w.Q($"#{w.Prefix}-status");
    static void Say(ShopWindow w, string message)
    {
        (w.Prefix == "shop" ? w.Screen.Frame : w.Apothecary.Frame).Say(message, message.Length > 0 ? "success" : "");
        w.H.Frame();
    }

    const string Sold = "Sold 3 items for 2 Gold · 25 Silver.";

    /// <summary>GM6-162: where the window scrolls, a message is at its lower edge however far it is scrolled, over the panels, on a dark strip; without words there is none.</summary>
    [Theory]
    [InlineData(1920, 1080, 2f)]
    [InlineData(1366, 768, 1.5f)]
    [InlineData(1280, 720, 1.5f)]
    [InlineData(820, 600, 1.25f)]
    [InlineData(820, 600, 1.5f)]
    public void AMessageStaysInSightWhereTheWindowScrolls(int width, int height, float scale)
    {
        foreach (var (shop, tab) in (ReadOnlySpan<(string, string)>)[("general", "sell"), ("apothecary", "brewing")])
        {
            using var w = Over(width, height, scale, "day", GameTheme.Light, shop, tab);
            var (hall, status) = (Hall(w), Status(w));
            Assert.True(hall.ScrollHeight > hall.ClientHeight + 1, "it doesn't scroll");
            var (panels, last) = (Box(In(w, ".shop-workspace")!), Box(status));
            Assert.True(last.Top + 18 > Box(hall).Bottom, "the line is in sight by itself");
            Say(w, Sold);
            foreach (var to in (float[])[0, 15, 10000])
            {
                hall.ScrollTop = to;
                w.H.Frame();
                var strip = Box(status);
                Assert.InRange(Box(hall).Bottom - strip.Bottom, 0, 2);
                // As high as the line was, and what is pressed on it is it, not a button under it.
                Assert.Equal(last.Height, strip.Height, 0.1);
                Assert.Same(status, w.Document.HitTest(new Vector2((strip.Left + strip.Right) / 2, strip.Top + 6) * w.Document.Zoom)?.Element);
            }
            hall.ScrollTop = 0;
            w.H.Frame();
            Assert.Equal(panels, Box(In(w, ".shop-workspace")!));
            var picture = GameScreenTests.Render(gpu.Device, w.H, width, height);
            foreach (var x in (float[])[Box(status).Left + 8, panels.Left + panels.Width * 0.75f, Box(status).Right - 8])
                Assert.InRange(Luminance(picture, x * scale, (Box(status).Bottom - 4) * scale), 0, 0.05);
            Assert.Equal(status.Style!.PaddingTop, status.Style.PaddingBottom);
            Say(w, "");
            Assert.Equal(last, Box(status));
        }
    }

    /// <summary>Where the window doesn't scroll, the line is what it was: no strip, and not a pixel of difference from the rule taken away.</summary>
    [Theory]
    [InlineData(1440, 950, 1f, "general")]
    [InlineData(1280, 720, 1f, "general")]
    // This one's parts are a pixel higher than it, by their rounding.
    [InlineData(820, 600, 1f, "blacksmith")]
    public void AMessageIsAsItWasWhereNothingScrolls(int width, int height, float scale, string shop)
    {
        using var w = Over(width, height, scale, "day", GameTheme.Light, shop, castle: shop == "blacksmith");
        Assert.Equal(shop == "blacksmith" ? 1 : 0, Hall(w).ScrollHeight - Hall(w).ClientHeight);
        Say(w, Sold);
        Assert.False(Hall(w).HasClass("is-scrolling"));
        var with = GameScreenTests.Render(gpu.Device, w.H, width, height);
        w.Document.AddStylesheet(":root .shop-hall > .shop-status:not(:empty) { position: relative !important; background: none !important; padding: 4px 24px 12px !important; }", "without");
        w.H.Frame();
        Assert.Equal(GameScreenTests.Render(gpu.Device, w.H, width, height).Pixels, with.Pixels);
    }

    static UiElement? At(ShopWindow w, Vector2 point) => w.Document.HitTest(point * w.Document.DeviceScale)?.Element;

    /// <summary>
    /// A button of the list at the window's lower edge, where the message will be: whole in sight, its lower edge within 25 px of the window's.
    /// The window and the list are scrolled until there is one.
    /// </summary>
    static UiElement AtTheEdge(ShopWindow w)
    {
        var (hall, list) = (Hall(w), w.Q($"#{w.Prefix}-stock-list"));
        for (var to = 0; to < hall.ScrollHeight - hall.ClientHeight; to += 20)
            for (var row = 0; row < 100; row += 10)
            {
                (hall.ScrollTop, list.ScrollTop) = (to, row);
                w.H.Frame();
                if (w.Rows.SelectMany(r => r.Descendants()).FirstOrDefault(e => e.Tag == "button" && !e.IsDisabled && Box(e).Bottom > Box(hall).Bottom - 25 && Box(e).Bottom < Box(hall).Bottom
                    && At(w, w.H.Middle(e)) is { } hit && (hit == e || hit.IsDescendantOf(e))) is { } button)
                    return button;
            }
        throw new InvalidOperationException("no button comes to the window's edge");
    }

    /// <summary>A button pressed at the window's lower edge isn't under the message that answers it, and a second press there meets no other button.</summary>
    [Theory]
    [InlineData(1280, 720, 1.5f, "general", "sell")]
    [InlineData(1366, 768, 1.5f, "general", "sell")]
    [InlineData(1280, 720, 1.5f, "apothecary", "ingredients")]
    [InlineData(820, 600, 1.5f, "general", "sell")]
    public void AMessageDoesntCoverTheButtonItAnswers(int width, int height, float scale, string shop, string tab)
    {
        using var w = Over(width, height, scale, "day", shop: shop, tab: tab);
        var hall = Hall(w);
        var button = AtTheEdge(w);
        var (had, at) = (w.Now.Gear.Items.Count, w.H.Middle(button));
        w.H.Click(button);
        w.H.Frame();
        Assert.NotEqual(had, w.Now.Gear.Items.Count);
        Assert.NotEqual("", Status(w).TextContent);
        var focused = w.Document.FocusedElement!;
        Assert.Equal("button", focused.Tag);
        Assert.True(Box(focused).Bottom + 6 <= Box(Status(w)).Top, $"{F(Box(focused))} under {F(Box(Status(w)))}");
        var under = At(w, at);
        Assert.True(under is null || under == focused || under.IsDescendantOf(focused) || !under.Ancestors().Prepend(under).Any(e => e.Tag == "button"), $"now under the pointer: {under?.TextContent}");
        // A second message moves nothing more.
        var top = hall.ScrollTop;
        Say(w, Sold);
        Assert.Equal(top, hall.ScrollTop);
    }

    /// <summary>Nor is what the keyboard goes to, forwards and backwards, nor what has the focus when the window becomes lower.</summary>
    [Theory]
    [InlineData("general", "sell")]
    [InlineData("apothecary", "ingredients")]
    public void AMessageDoesntCoverTheFocus(string shop, string tab)
    {
        using var w = Over(1280, 720, 1.5f, "day", shop: shop, tab: tab);
        Say(w, Sold);
        var (reached, low) = (0, 0);
        foreach (var back in (bool[])[false, true])
            for (var i = 0; i < 24; i++)
            {
                w.H.Key("Tab", "Tab", back ? KeyModifiers.Shift : KeyModifiers.None);
                w.H.Frame();
                if (w.Document.FocusedElement is not { } focused || !focused.IsDescendantOf(Hall(w)))
                    continue;
                reached++;
                low += Hall(w).ScrollTop > 0 ? 1 : 0;
                Assert.True(Box(focused).Bottom + 6 <= Box(Status(w)).Top, $"{(back ? "backwards" : "forwards")}, {focused.Id} {focused.TextContent}: {F(Box(focused))} under {F(Box(Status(w)))}");
            }
        Assert.True(reached > 30 && low > 0, $"{reached} reached, {low} of them scrolled down");
    }

    /// <summary>A window that becomes lower than its parts has the strip, clear of the focus; one that has room again has none.</summary>
    [Fact]
    public void TheMessagesStripComesAndGoesWithTheWindowsHeight()
    {
        using var w = Over(1280, 950, 1.5f, "day", shop: "general");
        var (hall, status) = (Hall(w), Status(w));
        var none = hall.Style!.ScrollPaddingBottom;
        Say(w, Sold);
        var line = Box(status);
        Assert.False(hall.HasClass("is-scrolling"));
        void Height(float height)
        {
            w.Document.SetViewport(1280 / 1.5f, height / 1.5f);
            for (var i = 0; i < 3; i++)
                w.H.Frame();
        }
        Height(720);
        Assert.True(hall.HasClass("is-scrolling"));
        Assert.InRange(Box(hall).Bottom - Box(status).Bottom, 0, 2);
        Assert.NotEqual(none, hall.Style!.ScrollPaddingBottom);
        // Without words nothing is kept clear.
        Say(w, "");
        Assert.Equal(none, hall.Style!.ScrollPaddingBottom);
        var button = AtTheEdge(w);
        button.Focus();
        var top = hall.ScrollTop;
        Height(950);
        Assert.False(hall.HasClass("is-scrolling"));
        Say(w, Sold);
        Assert.Equal(line, Box(status));
        hall.ScrollTop = top;
        Height(720);
        Assert.True(hall.HasClass("is-scrolling"));
        Assert.True(Box(button).Bottom + 6 <= Box(status).Top, $"{F(Box(button))} under {F(Box(status))}");
    }

    /// <summary>The window doesn't run away from the pointer: details that grow under it scroll nothing.</summary>
    [Fact]
    public void DetailsThatGrowScrollNothing()
    {
        using var w = Over(820, 600, 1.5f, "day", shop: "general");
        var hall = Hall(w);
        var button = AtTheEdge(w);
        button.Focus();
        var at = hall.ScrollTop;
        Say(w, "");
        Assert.Equal(at, hall.ScrollTop);
        Say(w, Sold);
        Assert.NotEqual(at, hall.ScrollTop);
        // The user scrolls back: the button is half under the strip.
        hall.ScrollTop = at;
        w.H.Frame();
        var details = In(w, ".shop-detail-panel")!;
        details.SetStyle("min-height", "900px");
        for (var i = 0; i < 3; i++)
            w.H.Frame();
        Assert.True(Box(details).Height >= 900);
        Assert.Equal(at, hall.ScrollTop);
        // Nor does a message bring back what was scrolled out of sight.
        hall.ScrollTop = 0;
        w.H.Frame();
        Assert.True(Box(button).Top > Box(hall).Bottom);
        Say(w, "New goods.");
        Assert.Equal(0, hall.ScrollTop);
    }

    /// <summary>
    /// GM6-163: beside the title's last line the room is as dark in a window whose title has two lines as in one whose title has one; there the
    /// shadow is the old one, and under the tabs it ends.
    /// </summary>
    [Theory]
    [InlineData(1440, 950, 1f, 1)]
    [InlineData(1280, 720, 1.5f, 1)]
    [InlineData(820, 600, 1f, 1)]
    [InlineData(820, 600, 1.25f, 2)]
    [InlineData(820, 600, 1.5f, 2)]
    [InlineData(820, 1400, 1.5f, 2)]
    public void TheShadowReachesAsLowAsTheTitle(int width, int height, float scale, int lines)
    {
        using var w = Over(width, height, scale, "day", shop: "tailor", tab: "buy");
        var (hall, title) = (Box(Hall(w)), Box(In(w, "h2")!));
        Assert.Equal(lines, (int)Math.Round(title.Height / 32));
        // Only the room and the heading: the panels have shadows of their own.
        w.Document.AddStylesheet(".shop-hall > :is(.shop-toolbar, .shop-workspace, .shop-status) { visibility: hidden; }", "alone");
        w.H.Frame();
        var picture = GameScreenTests.Render(gpu.Device, w.H, width, height);
        // The room is white here: how much of the shadow's near black lies over it, at the window's left edge, where nothing else is.
        double Shadow(double y) => (255 - picture.Pixels[((int)((hall.Top + 1 + y) * scale) * width + (int)((hall.Left + 6) * scale)) * 4]) / 242.0;
        var last = title.Bottom - hall.Top - title.Height / lines / 2;
        Assert.InRange(Shadow(last), 0.47, 0.60);
        Assert.InRange(Shadow(title.Bottom - hall.Top - 1), 0.40, 0.46);
        // The words are over it, as light as they are.
        var letters = 0;
        for (var y = (int)(title.Top * scale); y < (int)(title.Bottom * scale); y++)
            for (var x = (int)(title.Left * scale); x < (int)((title.Left + 60) * scale); x++)
                letters += picture.Pixels[(y * width + x) * 4 + 1] is > 218 and < 235 ? 1 : 0;
        Assert.True(letters > 40, $"{letters} pixels of the title's cream");
        // The room's other shadow, at its foot, begins at 55 % of its height.
        var foot = 0.55 * Box(In(w, ".shop-scene")!).Height;
        Assert.InRange(Shadow(foot / 0.55 * 0.9), 0.47, 0.51);
        if (lines == 1)
            foreach (var (y, shadow) in ((double, double)[])[(5, 0.79), (60, 0.533), (100, 0.345), (120, 0.251), (170, 0.125), (215, 0.0125)])
                Assert.InRange(Shadow(y), shadow - 0.02, shadow + 0.02);
        var end = lines == 1 ? 222 : 268;
        Assert.InRange(Shadow(end), 0, 0.01 + Math.Max(0, end - foot) / foot * 0.55 / 0.45 * 0.628);
    }
}
