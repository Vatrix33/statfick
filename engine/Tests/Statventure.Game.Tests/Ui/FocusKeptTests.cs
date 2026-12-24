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

    /// <summary>Rows of a list, "id: buttons" each, a button that is off by a "-" before its name; what has no buttons is a heading.</summary>
    static string Rows(params string[] rows) => string.Concat(rows.Select(row => row.Split(": ") is { Length: 2 } parts
        ? $"<div data-id=\"{parts[0]}\"><p>{parts[0]}</p>{string.Concat(parts[1].Split(' ').Select(name => $"<button id=\"{parts[0]}-{name.TrimStart('-')}\"{(name[0] == '-' ? " disabled" : "")}>{name}</button>"))}</div>" : $"<h4><button>{row}</button></h4>"));

    [Theory]
    // The same control of the same row, wherever the row is now.
    [InlineData("b-use", "a: see use|b: see use|c: see use", "b-use")]
    [InlineData("b-use", "b: see use|a: see use", "b-use")]
    [InlineData("b-use", "x: see use|a: see use|b: see use", "b-use")]
    // It can't have the focus any more, or isn't there: the row's first that can.
    [InlineData("b-use", "a: see use|b: see -use|c: see use", "b-see")]
    [InlineData("b-use", "a: see use|b: see", "b-see")]
    [InlineData("b-use", "b: see -use|a: see use|c: see use", "b-see")]
    [InlineData("b-use", "a: see use|b: -see -use other", "b-other")]
    // The row is gone: the first one of the row now in its place, or of the last.
    [InlineData("b-use", "a: see use|c: see use|d: see use", "c-see")]
    [InlineData("b-use", "a: see use", "a-see")]
    [InlineData("a-use", "b: see use|c: see use", "b-see")]
    // (A heading isn't a row.)
    [InlineData("b-use", "heading|a: see use|c: see use", "c-see")]
    // No row, or none with anything to focus.
    [InlineData("b-use", "", "other")]
    [InlineData("b-use", "b: -see -use", "other")]
    public void InAListTheFocusStaysWithItsRow(string focused, string after, string expected)
    {
        var (h, part, other) = Page();
        using var _ = h;
        Markup.SetInnerHtml(part, Rows("a: see use", "b: see use", "c: see use"));
        h.Frame();
        h.Q("#" + focused).Focus();
        FocusKept.OverRows(part, "data-id", () => Markup.SetInnerHtml(part, after.Length > 0 ? Rows(after.Split('|')) : "<p>none</p>"), other);
        Assert.Same(expected == "other" ? other : h.Q("#" + expected), h.Document.FocusedElement);
    }

    [Fact]
    public void AFocusOutsideTheRowsIsLeftAlone()
    {
        var (h, part, other) = Page();
        using var _ = h;
        other.Focus();
        FocusKept.OverRows(part, "data-id", () => Markup.SetInnerHtml(part, Rows("a: see use")), h.Document.Body);
        Assert.Same(other, h.Document.FocusedElement);
        other.Blur();
        FocusKept.OverRows(part, "data-id", () => Markup.SetInnerHtml(part, Rows("b: see use")), other);
        Assert.Null(h.Document.FocusedElement);
        Assert.NotNull(h.Q("#b-use"));
    }
}
