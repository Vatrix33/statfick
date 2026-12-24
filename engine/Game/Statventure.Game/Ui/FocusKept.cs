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
        var path = PathOf(focused, part);
        write();
        // Only what is laid out can take the focus.
        document.UpdateLayout();
        (SameIn(part, path, focused) ?? otherwise)?.Focus();
    }

    /// <summary>
    /// The same for a list whose rows can go, each known by its attribute <paramref name="key"/>: the focus stays on the same control
    /// of the same row, wherever that row is now. If the control can't have it any more, the row itself has it, or its first control
    /// where the row can't; if the row is gone, the row now in its place the same way (never its same button: a second press of the key
    /// would do it to something else); if no row is left, <paramref name="otherwise"/>. A child without the attribute is a row only if
    /// it can have the focus itself (the General Store's carriage), and there may be one of these.
    /// </summary>
    public static void OverRows(UiElement list, string key, Action write, UiElement otherwise)
    {
        List<UiElement> Rows() => [.. list.ElementChildren.Where(child => child.HasAttribute(key) || child.IsFocusable)];
        var document = list.Document;
        var rows = Rows();
        if (document?.FocusedElement is not { } focused || rows.FindIndex(row => row == focused || focused.IsDescendantOf(row)) is var index && index < 0)
        {
            write();
            return;
        }
        var (id, path) = (rows[index].GetAttribute(key), PathOf(focused, rows[index]));
        write();
        document.UpdateLayout();
        rows = Rows();
        var same = rows.Find(row => row.GetAttribute(key) == id);
        var target = same is not null && SameIn(same, path, focused) is { } control ? control
            : (same ?? rows.ElementAtOrDefault(Math.Min(index, rows.Count - 1))) is not { } row ? null
            : row.IsFocusable ? row : row.Descendants().FirstOrDefault(element => element.IsFocusable);
        (target ?? otherwise).Focus();
    }

    /// <summary>The way down from <paramref name="part"/> to an element in it: each step the child's number.</summary>
    static List<int> PathOf(UiElement element, UiElement part)
    {
        var path = new List<int>();
        for (; element != part; element = element.Parent!)
            path.Insert(0, element.Parent!.ElementChildren.TakeWhile(child => child != element).Count());
        return path;
    }

    /// <summary>What <paramref name="path"/> leads to now, if it is of <paramref name="before"/>'s kind and can take the focus.</summary>
    static UiElement? SameIn(UiElement part, List<int> path, UiElement before)
    {
        UiElement? same = part;
        foreach (var index in path)
            same = same?.ElementChildren.ElementAtOrDefault(index);
        return same is { IsFocusable: true } && same.Tag == before.Tag ? same : null;
    }
}
