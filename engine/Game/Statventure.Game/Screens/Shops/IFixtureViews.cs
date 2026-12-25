using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Looks;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Shops;

/// <summary>What the cauldron holds, as its picture shows it.</summary>
/// <param name="In">The ingredients in it, by id.</param>
/// <param name="Makes">What the hero knows they make, by id; none: nothing known.</param>
public sealed record PotContents(IReadOnlyList<string> In, string? Makes = null)
{
    public static PotContents Empty { get; } = new([]);
}

/// <summary>
/// The pictures of what a town works with (GM6 step C3; GM6-86 to GM6-91), in <c>surface</c> elements of the shops' windows: the
/// cauldron with what lies in it, the anvil with the piece on it, the Tailor's table. The windows say what is there and what happens;
/// nothing waits for a movement. On a document without a window (the tests' screens) <see cref="NoFixtureViews"/>.
/// </summary>
public interface IFixtureViews
{
    /// <summary>The cauldron holds <paramref name="contents"/>; while it brews, it shows them after.</summary>
    void ShowPot(UiElement surface, PotContents contents);

    /// <summary><paramref name="contents"/> are brewed: stirred until <see cref="PotContents.Makes"/> comes out of them.</summary>
    void Brew(UiElement surface, PotContents contents);

    /// <summary>
    /// The anvil with <paramref name="piece"/> on it (GM6-88; none: empty), a forged one of <paramref name="tables"/>; armour stands beside it
    /// (GM6-125), worn by a mannequin of the sex and build of <paramref name="hero"/>.
    /// </summary>
    void ShowAnvil(UiElement surface, GameItem? piece, ForgeTables tables, LookHero? hero);

    /// <summary>The Tailor's table (GM6-91): no piece is shown on it.</summary>
    void ShowTable(UiElement surface);

    /// <summary>The hammer strikes what lies on the anvil (GM6-90); the table has none.</summary>
    void Strike(UiElement surface);

    /// <summary>Nothing is shown in <paramref name="surface"/> any more.</summary>
    void Hide(UiElement surface);
}

/// <summary>No views: the surfaces show their ground.</summary>
public sealed class NoFixtureViews : IFixtureViews
{
    public static NoFixtureViews Instance { get; } = new();

    public void ShowPot(UiElement surface, PotContents contents)
    {
    }

    public void Brew(UiElement surface, PotContents contents)
    {
    }

    public void ShowAnvil(UiElement surface, GameItem? piece, ForgeTables tables, LookHero? hero)
    {
    }

    public void ShowTable(UiElement surface)
    {
    }

    public void Strike(UiElement surface)
    {
    }

    public void Hide(UiElement surface)
    {
    }
}
