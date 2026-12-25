using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.Game.Screens.Inventory;
using Statventure.Packs;
using Statventure.UI.Dom;

namespace Statventure.Game.Figures;

/// <summary>
/// The game's <see cref="IItemViews"/> (GM6 steps C4 to C6; GM6-80): an item's picture through <see cref="ItemPictureViews"/>, the way of
/// every item's, from its look (<see cref="ThingLooks"/>): the consumables, the ingredients, and the horse carriage, which the General
/// Store sells like one. What has no look keeps its box's ground with the rarity's glow: a mod's item without one, and until GM3's step 20
/// every weapon, armour piece, artifact, key item and rune (<see cref="PictureOf"/> is where that step adds them).
/// </summary>
public sealed class LiveItemViews(ItemPictureViews views, Func<VirtualFileSystem?> data) : IItemViews
{
    readonly Dictionary<string, ItemPicture?> _pictures = new(StringComparer.Ordinal);
    VirtualFileSystem? _of;

    public void ShowStill(UiElement surface, GameItem item)
    {
        if (PictureOf(item) is { } picture)
            views.ShowStill(surface, item.Id, picture);
        else
            views.Hide(surface);
    }

    public void ShowLarge(UiElement surface, GameItem item, LookHero? wearer)
    {
        if (PictureOf(item) is { } picture)
            views.ShowLarge(surface, item.Id, picture);
        else
            views.Hide(surface);
    }

    public void Hide(UiElement surface) => views.Hide(surface);

    /// <summary>What <paramref name="item"/>'s picture shows, read once from the data; null: nothing.</summary>
    ItemPicture? PictureOf(GameItem item)
    {
        if (item.Unavailable || item.IsForged || data() is not { } files)
            return null;
        if (_of != files)
        {
            _pictures.Clear();
            _of = files;
        }
        if (!_pictures.TryGetValue(item.Id, out var picture))
            _pictures[item.Id] = picture = ThingLooks.Of(files, item.Id) is { } look ? ThingLooks.PictureOf(look) : null;
        return picture;
    }
}
