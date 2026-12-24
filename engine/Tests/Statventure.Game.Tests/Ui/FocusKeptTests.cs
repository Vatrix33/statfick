using Statventure.Game.Ui;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>A part of the page written anew under the player's focus (<see cref="FocusKept"/>; GM5-53).</summary>
public class FocusKeptTests
{
    const string List = "<p>one</p><div><button id=\"a\">A</button><button id=\"b\">B</button></div>";

    static (GameUiHarness H, UiElement Part, UiElement Other) Page()
    {
        var h = new GameUiHarness();
        var part = h.Document.Body.Append("section");
        Markup.SetInnerHtml(part, List);
        var other = h.Document.Body.Append("button", null, "other");
        h.Frame();
        return (h, part, other);
    }

    [Theory]
    [InlineData("<p>two</p><div><button id=\"a\">A</button><button id=\"new\">B</button></div>", "new")]
    [InlineData("<p>two</p><div><button id=\"a\">A</button><button id=\"new\" disabled>B</button></div>", "other")]
    [InlineData("<p>two</p><div><button id=\"a\">A</button><input id=\"new\"></div>", "other")]
    [InlineData("<p>two</p><div><button id=\"a\">A</button></div>", "other")]
    [InlineData("", "other")]
    public void WhatStandsInTheSamePlaceHasTheFocusOrElseTheOther(string html, string expected)
    {
        var (h, part, other) = Page();
        using var _ = h;
        h.Q("#b").Focus();
        FocusKept.Over(part, () => Markup.SetInnerHtml(part, html), other);
        Assert.Same(expected == "other" ? other : h.Q("#" + expected), h.Document.FocusedElement);
    }

    [Fact]
    public void AFocusElsewhereOrOnWhatStayedIsLeftAlone()
    {
        var (h, part, other) = Page();
        using var _ = h;
        other.Focus();
        FocusKept.Over(part, () => Markup.SetInnerHtml(part, List));
        Assert.Same(other, h.Document.FocusedElement);
        h.Frame();
        var button = h.Q("#b");
        button.Focus();
        var focused = 0;
        button.AddEventListener("focus", _ => focused++);
        FocusKept.Over(part, () => { }, other);
        Assert.Same(button, h.Document.FocusedElement);
        Assert.Equal(0, focused);
        // Without another place for it the focus is nobody's.
        FocusKept.Over(part, () => Markup.SetInnerHtml(part, ""));
        h.Frame();
        Assert.Null(h.Document.FocusedElement);
        // Nobody's before, nobody's after.
        FocusKept.Over(part, () => Markup.SetInnerHtml(part, List), other);
        Assert.Null(h.Document.FocusedElement);
    }
}
