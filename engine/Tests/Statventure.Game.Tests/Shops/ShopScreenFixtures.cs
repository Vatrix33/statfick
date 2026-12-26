using System.Numerics;
using Statventure.Game.Settings;
using Statventure.Imaging;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The shops' windows over a painted room, compared with Chromium (GM6 step C2; <c>shop-rooms.css</c>): the first window's size and a wide low
/// one, the small window, and one so narrow (a large UI scale) that it scrolls over its room, a message at its lower edge; a tab of each shop,
/// the anvil and the cauldron, both themes. The room is the tests' own picture (<c>Data/Images/room.jpg</c>): the painted ones lie in
/// <c>rooms.pak</c>. The things' pictures are masked (GM2-P12), and the sheet's seal under the window (Q50).
/// </summary>
sealed class ShopScreenFixtures : IGameScreenFixtures
{
    public IEnumerable<GameScreenFixture> Fixtures { get; } =
    [
        One("smith-buy", 1440, 960, GameTheme.Dark, w => w.Open("blacksmith")),
        One("general-sell", 1280, 720, GameTheme.Light, w => w.Open("general", "sell")),
        One("anvil-small", 820, 600, GameTheme.Dark, w =>
        {
            w.Open("blacksmith", "reforge").Lay(ShopWindow.Bow);
            w.Press(ShopWindow.Part(1));
        }),
        One("brewing-small", 820, 600, GameTheme.Light, w => w.OpenApothecary("brewing")),
        One("tailor-scrolled", 660, 480, GameTheme.Light, w =>
        {
            w.Open("tailor");
            w.Q("#shop-modal .shop-hall").ScrollTop = 60;
            w.Screen.Frame.Say("Sold 3 items for 2 Gold · 25 Silver.", "success");
        }),
    ];

    static GameScreenFixture One(string name, int width, int height, GameTheme theme, Action<ShopWindow> open) =>
        new($"shop-{name}-{theme.ToString().ToLowerInvariant()}", width, height, theme, Masks: [SheetScreenFixtures.SealMask], Setup: h =>
        {
            var room = ImageFile.Load(Path.Combine(Path.GetDirectoryName(Golden.GoldenPath("x"))!, "..", "Data", "Images", "room.jpg"));
            h.LoadImage = url => url.StartsWith("ui/images/rooms/", StringComparison.Ordinal) ? room : null;
            var w = new ShopWindow(new ScreensHarness(h), ShopWindow.Hero([.. ShopWindow.Arms, .. ShopWindow.Some(4, "consumable-ingredient-meadowmint-ingredient"), .. ShopWindow.Wares]));
            open(w);
            // The harness's data has no rooms, so the window shows none by itself: as RoomScene writes it.
            Markup.SetInnerHtml(w.Q($"#{w.Prefix}-scene"), "<div class=\"shop-room\" style=\"background-image: url('ui/images/rooms/smithy-oak-day.jpg')\"></div>");
            h.Document.FocusedElement?.Blur();
            h.Move(new Vector2(2, 2));
            // Until the pressed tab has its colours.
            h.Wait(0.5);
        });
}
