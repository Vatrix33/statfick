using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Inventory;

/// <summary>
/// The item pictures of the screens (GM3-P36; Q6, Q7, Q8; Docs/Game/Arms.md, "The screens"): a still picture in a row's or
/// a slot's small <c>surface</c> (a fixed three-quarter view, Q7), the large one in the details turning slowly (an armour
/// piece on the plain mannequin of the wearer's sex and build, Q8). The screens say what each surface shows and when it
/// stops showing; the views themselves (the item's model on step 14's renderer) are step 20's. Until then, and on a
/// document without a window (the tests' screens), <see cref="NoItemViews"/>: every surface shows its dark ground.
/// </summary>
public interface IItemViews
{
    /// <summary>A still picture of <paramref name="item"/> in <paramref name="surface"/> (a row's or a slot's), in place of what it showed.</summary>
    void ShowStill(UiElement surface, GameItem item);

    /// <summary>
    /// The details' picture of <paramref name="item"/> in <paramref name="surface"/>, turning slowly; an armour piece worn by
    /// the plain mannequin of <paramref name="wearer"/>'s sex and build (null: the hero has no look).
    /// </summary>
    void ShowLarge(UiElement surface, GameItem item, LookHero? wearer);

    /// <summary>Nothing shown in <paramref name="surface"/> any more (its row or its details went away): the view released.</summary>
    void Hide(UiElement surface);
}

/// <summary>No views (GM3-P36, as <see cref="Races.NoHeroViews"/>): every picture's box shows its dark ground.</summary>
public sealed class NoItemViews : IItemViews
{
    public static NoItemViews Instance { get; } = new();

    public void ShowStill(UiElement surface, GameItem item)
    {
    }

    public void ShowLarge(UiElement surface, GameItem item, LookHero? wearer)
    {
    }

    public void Hide(UiElement surface)
    {
    }
}
