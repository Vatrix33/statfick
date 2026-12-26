using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Screens.Shops;
using Statventure.Packs;
using Statventure.Render3D;
using Statventure.UI;
using Statventure.UI.Dom;

namespace Statventure.Game.Figures;

/// <summary>The game's <see cref="IFixtureViews"/>: a <see cref="PotView"/> or an <see cref="AnvilView"/> in each surface, of the item pictures' models.</summary>
/// <param name="moves">Whether the game's settings let them move (none: they do).</param>
public sealed class LiveFixtureViews(ItemPictures pictures, SurfaceViews surfaces, UiDocument document, Func<VirtualFileSystem?> data, Func<bool>? moves = null) : IFixtureViews, IDisposable
{
    readonly Dictionary<UiElement, FixtureView> _views = new(ReferenceEqualityComparer.Instance);

    /// <summary>Whether the game's settings let them move at this moment (the tests' look at it).</summary>
    internal bool Move => moves?.Invoke() != false;

    /// <summary>What <paramref name="surface"/> shows (the tests' look at it).</summary>
    internal FixtureView? In(UiElement surface) => _views.GetValueOrDefault(surface);

    public void ShowPot(UiElement surface, PotContents contents) => Pot(surface)?.Show(contents);

    public void Brew(UiElement surface, PotContents contents) => Pot(surface)?.Brew(contents);

    public void ShowAnvil(UiElement surface, GameItem? piece, ForgeTables tables, LookHero? hero) => Anvil(surface, table: false)?.Show(piece, tables, hero);

    public void ShowTable(UiElement surface) => Anvil(surface, table: true);

    public void Strike(UiElement surface) => (In(surface) as AnvilView)?.Strike();

    public void Hide(UiElement surface)
    {
        if (!_views.Remove(surface, out var view))
            return;
        surfaces.Hide(surface);
        view.Dispose();
    }

    PotView? Pot(UiElement surface) => In(surface) as PotView ?? Begin(surface, files => new PotView(pictures, files, document, moves));

    AnvilView? Anvil(UiElement surface, bool table) =>
        In(surface) is AnvilView shown && shown.Table == table ? shown : Begin(surface, files => new AnvilView(pictures, files, document, table, moves));

    TView? Begin<TView>(UiElement surface, Func<VirtualFileSystem, TView> make) where TView : FixtureView
    {
        Hide(surface);
        if (data() is not { } files)
            return null;
        var view = make(files);
        _views[surface] = view;
        surfaces.Show(surface, (ISurfacePicture)view);
        return view;
    }

    public void Dispose()
    {
        foreach (var surface in _views.Keys.ToList())
            Hide(surface);
    }
}
