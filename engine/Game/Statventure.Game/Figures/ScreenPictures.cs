using Statventure.Game.Screens.Catalogue;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Screens.Sheet;
using Statventure.Game.Screens.Shops;
using Statventure.Graphics;
using Statventure.Packs;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Game.Figures;

/// <summary>
/// The pictures of the items and of what a town works with, on the game's window (GM6 steps C3 to C6): one <see cref="ItemPictures"/> for
/// every screen, so that what a shop, the pack and the cauldron show of a thing is read and drawn once. The screens are given their views
/// here; without a window they keep the empty ones.
/// </summary>
sealed class ScreenPictures : IDisposable
{
    readonly ItemPictures _pictures;
    readonly ItemPictureViews _views;
    readonly LiveFixtureViews _fixtures;

    /// <param name="data">The game's data with its mods, the models among it.</param>
    /// <param name="fixturesMove">Whether the settings let the cauldron and the anvil move (none: they do).</param>
    public ScreenPictures(GpuDevice device, SurfaceViews surfaces, UiDocument document, Func<VirtualFileSystem?> data, IEnumerable<IGameScreen> screens, Func<bool>? fixturesMove = null)
    {
        _pictures = new ItemPictures(device, data);
        _views = new ItemPictureViews(_pictures, surfaces, document, data);
        _fixtures = new LiveFixtureViews(_pictures, surfaces, document, data, fixturesMove);
        var items = new LiveItemViews(_views, data);
        foreach (var screen in screens)
            switch (screen)
            {
                case InventoryScreen inventory:
                    inventory.Views = items;
                    break;
                case CatalogueScreen catalogue:
                    catalogue.Views = items;
                    break;
                case SheetScreen sheet:
                    sheet.ItemViews = items;
                    break;
                case ShopScreen shop:
                    (shop.Views, shop.Fixtures) = (items, _fixtures);
                    break;
                case ApothecaryScreen apothecary:
                    (apothecary.Views, apothecary.Fixtures) = (items, _fixtures);
                    break;
            }
    }

    /// <summary>The items' pictures, and the fixtures' (the tests' look at them).</summary>
    internal ItemPictureViews Items => _views;
    internal LiveFixtureViews Fixtures => _fixtures;

    public void Dispose()
    {
        _fixtures.Dispose();
        _views.Dispose();
        _pictures.Dispose();
    }
}
