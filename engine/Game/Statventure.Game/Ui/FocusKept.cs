using Statventure.UI.Dom;

namespace Statventure.Game.Ui;

/// <summary>
/// Writing a part of a page anew while the player may be in it (GM5-53: a battle goes on behind the sheet and its windows, and
/// what it changes there mustn't take the focus away).
/// </summary>
static class FocusKept
{
    /// <summary>
    /// Does <paramref name="write"/>, which writes <paramref name="part"/>'s inside anew. If the focus was in it, the element now in
    /// the same place has it, when it is of the same kind and can take it; else <paramref name="otherwise"/>.
    /// </summary>
    public static void Over(UiElement part, Action write, UiElement? otherwise = null)
    {
        var document = part.Document;
        if (document?.FocusedElement is not { } focused || !focused.IsDescendantOf(part))
        {
            write();
            return;
        }
        var path = new Stack<int>();
        for (var element = focused; element != part; element = element.Parent!)
            path.Push(element.Parent!.ElementChildren.TakeWhile(child => child != element).Count());
        write();
        if (focused.IsDescendantOf(part))
            return;
        var same = part;
        while (same is not null && path.TryPop(out var index))
            same = same.ElementChildren.ElementAtOrDefault(index);
        // Only what is laid out can take the focus.
        document.UpdateLayout();
        (same is { IsFocusable: true } && same.Tag == focused.Tag ? same : otherwise)?.Focus();
    }
}
