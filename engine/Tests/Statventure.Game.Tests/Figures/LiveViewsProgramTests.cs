using System.Runtime.ExceptionServices;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Catalogue;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Maker;
using Statventure.Game.Screens.Races;
using Statventure.Game.Screens.Sheet;
using Statventure.Game.Screens.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// The program's screens take the game's live views on its window (GM2 step 11: <see cref="LiveHeroViews.For"/>), each
/// screen its own, those with items' pictures one set together (<see cref="ScreenPictures"/>), and a document without a window (the
/// tests' screens) none. The game run for real as
/// <see cref="GameRunTests"/> runs it (a hidden window, no log, no sound, a scratch per-user folder); needs a display (the
/// suite runs in a headless compositor).
/// </summary>
[Collection("Game log")]
public class LiveViewsProgramTests
{
    /// <summary>Looks once at what the program put together while it runs, and ends it.</summary>
    sealed class Quit(Action<GameParts> look) : IGameScreen
    {
        public void Attach(GameParts parts) => parts.Ui.Document.SetTimeout(() =>
        {
            look(parts);
            parts.Game.Quit();
        });
    }

    [Fact]
    public void TheProgramsScreensTakeLiveViewsAndAWindowlessDocumentNone()
    {
        using var scratch = new ScratchFolder();
        var screens = StatFickGame.NewScreens();
        List<bool> move = [];
        var game = GameTesting.Game(scratch["p"], new GameOptions(), [.. screens, new Quit(parts =>
        {
            // The cauldron and the anvil move as the settings say (GM6-165).
            foreach (var on in new[] { true, false })
            {
                parts.Settings.ShopAnimations = on;
                move.Add(Assert.IsType<LiveFixtureViews>(screens.OfType<ShopScreen>().Single().Fixtures).Move);
            }
        })]);
        Exception? failed = null;
        var run = new Thread(() =>
        {
            try
            {
                GameTesting.CaptureLog(game.Run);
            }
            catch (Exception exception)
            {
                failed = exception;
            }
        })
        {
            Name = "Stat Fick live views test run",
            IsBackground = true,
        };
        run.Start();
        Assert.True(run.Join(TimeSpan.FromSeconds(60)), "the run didn't end within 60 s");
        using var ended = game;
        if (failed is not null)
            ExceptionDispatchInfo.Capture(failed).Throw();
        IHeroViews[] views = [screens.OfType<SheetScreen>().Single().Views, screens.OfType<RacesScreen>().Single().Views, screens.OfType<MakerScreen>().Single().Views];
        Assert.All(views, v => Assert.IsType<LiveHeroViews>(v));
        Assert.Equal(3, views.Distinct().Count());
        // The five screens with items' pictures share one set of them, whose program and cache there is once; the cauldron's and the
        // anvil's are the shops'.
        var (inventory, shop, apothecary) = (screens.OfType<InventoryScreen>().Single(), screens.OfType<ShopScreen>().Single(), screens.OfType<ApothecaryScreen>().Single());
        var items = Assert.IsType<LiveItemViews>(inventory.Views);
        Assert.All(new[] { screens.OfType<CatalogueScreen>().Single().Views, screens.OfType<SheetScreen>().Single().ItemViews, shop.Views, apothecary.Views }, v => Assert.Same(items, v));
        Assert.Same(Assert.IsType<LiveFixtureViews>(shop.Fixtures), apothecary.Fixtures);
        Assert.Equal([true, false], move);
        // No view is left alive when the run has ended.
        Assert.All(views, v => Assert.Empty(((LiveHeroViews)v).Live));

        // A document without a window: none.
        using var harness = new ScreensHarness();
        Assert.IsType<NoHeroViews>(harness.Sheet.Views);
        using var hero = new HeroScreensHarness();
        Assert.IsType<NoHeroViews>(hero.Races.Views);
        Assert.IsType<NoHeroViews>(hero.Maker.Views);
        Assert.IsType<NoItemViews>(new InventoryScreen().Views);
    }
}
