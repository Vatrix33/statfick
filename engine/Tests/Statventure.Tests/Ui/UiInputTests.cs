using System.Numerics;
using Statventure.Platform;
using Statventure.Tests.Canvas;
using Statventure.UI.Dom;

namespace Statventure.Tests.Ui;

/// <summary>
/// Pointer, focus and keyboard input behave as in Chromium: event order and phases, boundary
/// events, clicks and double clicks, focus moves and :focus-visible, Tab order, keyboard
/// activation, pointer capture, :hover and :active.
/// </summary>
public class UiInputTests
{
    const string Css = """
        body { margin: 0; font: 16px Lato; }
        .box { width: 200px; height: 100px; background: #ddd; }
        .inner { width: 100px; height: 50px; margin: 10px; background: #bbb; }
        .box:hover { background: rgb(1, 2, 3); }
        .inner:active { background: rgb(4, 5, 6); }
        button { width: 80px; height: 30px; cursor: pointer; }
        """;

    static UiDocument Make(string html)
    {
        var document = new UiDocument(TestFonts.Library);
        document.SetViewport(800, 600);
        document.AddStylesheet(Css);
        Markup.SetInnerHtml(document.Body, html);
        document.Update(0);
        return document;
    }

    static void Click(UiDocument document, Vector2 at)
    {
        document.Input.PointerMove(at);
        document.Input.PointerDown(at, MouseButton.Left);
        document.Input.PointerUp(at, MouseButton.Left);
        document.Update();
    }

    [Fact]
    public void AClickSendsTheEventsInChromiumsOrder()
    {
        var document = Make("""<div id="outer" class="box"><div id="inner" class="inner"></div></div>""");
        var log = new List<string>();
        var inner = document.GetElementById("inner")!;
        foreach (var type in new[] { "pointerdown", "mousedown", "pointerup", "mouseup", "click" })
            inner.AddEventListener(type, e => log.Add(e.Type));
        Click(document, new Vector2(20, 20));
        Assert.Equal(["pointerdown", "mousedown", "pointerup", "mouseup", "click"], log);
    }

    [Fact]
    public void EventsCaptureDownAndBubbleUp()
    {
        var document = Make("""<div id="outer" class="box"><div id="inner" class="inner"></div></div>""");
        var log = new List<string>();
        var outer = document.GetElementById("outer")!;
        var inner = document.GetElementById("inner")!;
        document.AddEventListener("click", e => log.Add("document capture"), capture: true);
        outer.AddEventListener("click", e => log.Add("outer capture"), capture: true);
        inner.AddEventListener("click", e => log.Add("inner " + e.Phase));
        outer.AddEventListener("click", e => log.Add("outer bubble"));
        document.AddEventListener("click", e => log.Add("document bubble"));
        Click(document, new Vector2(20, 20));
        Assert.Equal(["document capture", "outer capture", "inner AtTarget", "outer bubble", "document bubble"], log);
    }

    [Fact]
    public void StopPropagationAndPreventDefault()
    {
        var document = Make("""<div id="outer" class="box"><div id="inner" class="inner"></div></div>""");
        var outer = document.GetElementById("outer")!;
        var inner = document.GetElementById("inner")!;
        var reached = false;
        inner.AddEventListener("click", e => e.StopPropagation());
        outer.AddEventListener("click", e => reached = true);
        Click(document, new Vector2(20, 20));
        Assert.False(reached);

        var second = false;
        inner.AddEventListener("mousedown", e => e.StopImmediatePropagation());
        inner.AddEventListener("mousedown", e => second = true);
        Click(document, new Vector2(20, 20));
        Assert.False(second);

        var custom = new UiEvent("custom");
        outer.AddEventListener("custom", e => e.PreventDefault());
        Assert.False(inner.DispatchEvent(custom));
        Assert.True(custom.DefaultPrevented);
    }

    [Fact]
    public void BoundaryEventsFollowThePointer()
    {
        var document = Make("""<div id="outer" class="box"><div id="inner" class="inner"></div></div><div id="other" class="box"></div>""");
        var log = new List<string>();
        foreach (var element in document.AllElements().Where(e => e.Id is not null))
            foreach (var type in new[] { "pointerover", "pointerout", "pointerenter", "pointerleave", "mouseover", "mouseout", "mouseenter", "mouseleave" })
                element.AddEventListener(type, e => log.Add($"{e.Type} {((UiElement)e.CurrentTarget!).Id}"));
        document.Input.PointerMove(new Vector2(150, 80)); // outer only
        Assert.Equal(["pointerover outer", "pointerenter outer", "mouseover outer", "mouseenter outer"], log);
        log.Clear();
        document.Input.PointerMove(new Vector2(20, 20)); // into inner
        Assert.Equal(["pointerout outer", "pointerover inner", "pointerover outer", "pointerenter inner", "mouseout outer", "mouseover inner", "mouseover outer", "mouseenter inner"], log);
        log.Clear();
        document.Input.PointerMove(new Vector2(20, 150)); // to other
        Assert.Equal(["pointerout inner", "pointerout outer", "pointerleave inner", "pointerleave outer", "pointerover other", "pointerenter other",
            "mouseout inner", "mouseout outer", "mouseleave inner", "mouseleave outer", "mouseover other", "mouseenter other"], log);
    }

    [Fact]
    public void HoverAndActiveStatesStyleTheElements()
    {
        var document = Make("""<div id="outer" class="box"><div id="inner" class="inner"></div></div>""");
        var outer = document.GetElementById("outer")!;
        var inner = document.GetElementById("inner")!;
        document.Input.PointerMove(new Vector2(20, 20));
        document.Update();
        Assert.True(outer.IsHovered && inner.IsHovered && document.Body.IsHovered);
        Assert.Equal(new Statventure.Core.Color(1 / 255f, 2 / 255f, 3 / 255f), outer.Style!.BackgroundColor);
        document.Input.PointerDown(new Vector2(20, 20), MouseButton.Left);
        document.Update();
        Assert.Equal(new Statventure.Core.Color(4 / 255f, 5 / 255f, 6 / 255f), inner.Style!.BackgroundColor);
        document.Input.PointerUp(new Vector2(20, 20), MouseButton.Left);
        document.Update();
        Assert.False(inner.IsActive);
        document.Input.PointerLeave();
        document.Update();
        Assert.False(outer.IsHovered);
    }

    [Fact]
    public void ADoubleClickCountsAndSendsDblclick()
    {
        var document = Make("""<div id="outer" class="box"></div>""");
        var outer = document.GetElementById("outer")!;
        var details = new List<int>();
        var doubles = 0;
        outer.AddEventListener<UiMouseEvent>("click", e => details.Add(e.Detail));
        outer.AddEventListener("dblclick", e => doubles++);
        Click(document, new Vector2(50, 50));
        Click(document, new Vector2(51, 50));
        Assert.Equal([1, 2], details);
        Assert.Equal(1, doubles);
        // Too far apart in time: a new first click.
        document.Update(1.0);
        Click(document, new Vector2(51, 50));
        Assert.Equal([1, 2, 1], details);
    }

    [Fact]
    public void TheClickGoesToTheCommonAncestorOfPressAndRelease()
    {
        var document = Make("""<div id="outer" class="box"><div id="inner" class="inner"></div></div>""");
        var targets = new List<string>();
        document.AddEventListener("click", e => targets.Add(e.Target!.Id!));
        document.Input.PointerDown(new Vector2(20, 20), MouseButton.Left);
        document.Input.PointerUp(new Vector2(150, 80), MouseButton.Left);
        Assert.Equal(["outer"], targets);
    }

    [Fact]
    public void ClickingFocusesAndClickingElsewhereBlurs()
    {
        var document = Make("""<div id="outer" class="box"><button id="button">Go</button></div><input id="field">""");
        var button = document.GetElementById("button")!;
        var field = document.GetElementById("field")!;
        var log = new List<string>();
        foreach (var element in new[] { button, field })
            foreach (var type in new[] { "focus", "blur", "focusin", "focusout" })
                element.AddEventListener(type, e => log.Add($"{e.Type} {((UiElement)e.CurrentTarget!).Id}"));
        Click(document, button.Box!.ViewportRect.Center);
        Assert.Equal(button, document.FocusedElement);
        Assert.False(button.FocusVisible); // a click doesn't show focus on a button
        Click(document, field.Box!.ViewportRect.Center);
        Assert.Equal(["focus button", "focusin button", "blur button", "focusout button", "focus field", "focusin field"], log);
        Assert.True(field.FocusVisible); // text fields show it
        Click(document, new Vector2(700, 500));
        Assert.Null(document.FocusedElement);
    }

    [Fact]
    public void PreventingMousedownKeepsFocus()
    {
        var document = Make("""<button id="a">A</button><button id="b">B</button>""");
        var a = document.GetElementById("a")!;
        var b = document.GetElementById("b")!;
        a.Focus();
        b.AddEventListener("mousedown", e => e.PreventDefault());
        Click(document, b.Box!.ViewportRect.Center);
        Assert.Equal(a, document.FocusedElement);
    }

    [Fact]
    public void TabFollowsTabindexThenTreeOrder()
    {
        var document = Make("""
            <button id="one">1</button><input id="two"><div id="plain">no</div>
            <div id="three" tabindex="0">3</div><button id="first" tabindex="2">f</button><button id="skip" tabindex="-1">s</button>
            <button id="earlier" tabindex="1">e</button><button id="off" disabled>d</button>
            """);
        var order = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            document.Input.KeyDown("Tab", "Tab");
            order.Add(document.FocusedElement!.Id!);
        }
        Assert.Equal(["earlier", "first", "one", "two", "three", "earlier"], order);
        Assert.True(document.FocusedElement!.FocusVisible);
        document.Input.KeyDown("Tab", "Tab", KeyModifiers.Shift);
        Assert.Equal("three", document.FocusedElement!.Id);
    }

    /// <summary>
    /// What Tab reaches is shown (Element::UpdateSelectionOnFocus; the numbers are Chromium's): in the middle when it was out of sight, only
    /// as far as needed when a part of it showed, and then not sideways. A script's focus leaves the page where it is.
    /// </summary>
    [Fact]
    public void TabBringsWhatItReachesIntoView()
    {
        var document = Make("""<button id="top">1</button><div style="height: 900px"></div><button id="below">2</button><div style="height: 900px"></div>""");
        var (top, below) = (document.GetElementById("top")!, document.GetElementById("below")!);
        below.Focus();
        document.Update();
        Assert.Equal(0, document.ScrollOffsetOf(document.Root).Y);
        top.Focus();
        document.Input.KeyDown("Tab", "Tab");
        document.Update();
        Assert.Same(below, document.FocusedElement);
        var shown = below.GetBoundingClientRect();
        Assert.Equal(document.ViewportSize.Y / 2, (shown.Top + shown.Bottom) / 2, 1f);
        document.Input.KeyDown("Tab", "Tab", KeyModifiers.Shift);
        document.Update();
        Assert.Same(top, document.FocusedElement);
        Assert.Equal(0, document.ScrollOffsetOf(document.Root).Y);
    }

    /// <summary>
    /// A text field that gets the focus, by Tab or from a script, in such a box (HTMLInputElement's and HTMLTextAreaElement's UpdateSelectionOnFocus):
    /// an input is shown whole and then its caret, of a textarea only the caret, and neither goes to a selected range (Tab selects an input's text).
    /// How far the box went, and the text in the field, are Chromium's numbers.
    /// </summary>
    [Theory]
    [InlineData("input", 0, 0, 40, 40, true, 0, 0, 0)]
    [InlineData("input", 80, 80, 40, 40, true, 40, 20, 0)]
    [InlineData("input", 300, 300, 40, 40, true, 280, 270, 0)]
    [InlineData("textarea", 0, 0, 80, 80, true, 0, 0, 199)]
    [InlineData("textarea", 80, 80, 80, 80, true, 0, 9, 199)]
    [InlineData("textarea", 300, 300, 80, 80, true, 258, 270, 199)]
    [InlineData("input", 0, 0, 0, 0, false, 0, 0, 0)]
    [InlineData("input", 0, 0, 30, 30, false, 0, 0, 174)]
    [InlineData("input", 0, 0, 40, 40, false, 0, 0, 243)]
    [InlineData("input", 0, 0, 3, 30, false, 0, 0, 0)]
    [InlineData("input", 80, 80, 0, 0, false, 40, 20, 0)]
    [InlineData("input", 80, 80, 30, 30, false, 40, 20, 174)]
    [InlineData("input", 80, 80, 40, 40, false, 40, 20, 243)]
    [InlineData("input", 80, 80, 3, 30, false, 40, 20, 0)]
    [InlineData("input", 300, 300, 0, 0, false, 280, 270, 0)]
    [InlineData("input", 300, 300, 30, 30, false, 280, 270, 174)]
    [InlineData("input", 300, 300, 40, 40, false, 280, 270, 243)]
    [InlineData("input", 300, 300, 3, 30, false, 280, 270, 0)]
    [InlineData("textarea", 0, 0, 0, 0, false, 0, 0, 0)]
    [InlineData("textarea", 0, 0, 60, 60, false, 0, 0, 142)]
    [InlineData("textarea", 0, 0, 149, 149, false, 0, 0, 340)]
    [InlineData("textarea", 0, 0, 20, 80, false, 0, 0, 0)]
    [InlineData("textarea", 80, 80, 0, 0, false, 0, 0, 0)]
    [InlineData("textarea", 80, 80, 60, 60, false, 55, 9, 142)]
    [InlineData("textarea", 80, 80, 149, 149, false, 78, 61, 340)]
    [InlineData("textarea", 80, 80, 20, 80, false, 0, 0, 0)]
    [InlineData("textarea", 300, 300, 0, 0, false, 251, 260, 0)]
    [InlineData("textarea", 300, 300, 60, 60, false, 275, 270, 142)]
    [InlineData("textarea", 300, 300, 149, 149, false, 298, 281, 340)]
    [InlineData("textarea", 300, 300, 20, 80, false, 0, 0, 0)]
    public void ATextFieldThatGetsTheFocusShows(string tag, float left, float top, int start, int end, bool tab, float boxX, float boxY, float inner)
    {
        var document = Make($"""
            <button id="before">1</button>
            <div id="box" style="position: relative; width: 100px; height: 100px; overflow: hidden">
            <div style="width: 900px; height: 900px"></div>
            <{tag} id="there" style="position: absolute; margin: 0; padding: 0; border: 0; width: 60px; height: 40px; font: 16px Lato; resize: none; scrollbar-width: none; left: {left}px; top: {top}px"></{tag}></div>
            """);
        var there = document.GetElementById("there")!;
        there.Value = tag == "input" ? "one two three four five six seven eight nine ten" : string.Join('\n', Enumerable.Range(0, 20).Select(line => $"line {line}"));
        there.SetSelectionRange(start, end);
        document.GetElementById("before")!.Focus();
        document.Update();
        if (tab)
            document.Input.KeyDown("Tab", "Tab");
        else
            there.Focus();
        document.Update();
        Assert.Same(there, document.FocusedElement);
        var box = document.ScrollOffsetOf(document.GetElementById("box")!);
        Assert.Equal((boxX, boxY, inner), (box.X, box.Y, tag == "input" ? there.EditorScrollLeft : document.ScrollOffsetOf(there).Y));
    }

    /// <summary>In a box of 100 × 100 that scrolls: where Tab leads to, and how far the box went for it.</summary>
    [Theory]
    [InlineData("left: 0; top: 60px", 0, 0)] // in sight
    [InlineData("left: 0; top: 80px", 0, 20)] // cut off below: to the edge
    [InlineData("left: 80px; top: 0", 0, 0)] // cut off at the side: stays
    [InlineData("left: 80px; top: 80px", 0, 20)]
    [InlineData("left: 0; top: 300px", 0, 270)] // out of sight: in the middle
    [InlineData("left: 300px; top: 0", 270, 0)]
    [InlineData("left: 0; top: 80px; scroll-margin-bottom: 30px", 0, 50)]
    [InlineData("left: 0; top: 110px; scroll-margin-top: 30px", 0, 65)] // only its margin showed: that is out of sight
    [InlineData("left: 0; top: 80px; height: 200px", 0, 80)] // taller than the box: its beginning
    public void TabShowsWhatItReachesInItsBox(string place, float left, float top)
    {
        var document = Make($"""
            <button id="before">1</button>
            <div id="box" style="position: relative; width: 100px; height: 100px; overflow: hidden">
            <div style="width: 900px; height: 900px"></div>
            <button id="there" style="position: absolute; margin: 0; padding: 0; border: 0; width: 40px; height: 40px; {place}">2</button></div>
            """);
        document.GetElementById("before")!.Focus();
        document.Input.KeyDown("Tab", "Tab");
        document.Update();
        Assert.Equal("there", document.FocusedElement!.Id);
        Assert.Equal((left, top), (document.ScrollOffsetOf(document.GetElementById("box")!).X, document.ScrollOffsetOf(document.GetElementById("box")!).Y));
    }

    [Fact]
    public void EnterAndSpaceActivateButtons()
    {
        var document = Make("""<button id="button">Go</button>""");
        var button = document.GetElementById("button")!;
        var clicks = 0;
        button.AddEventListener("click", e => clicks++);
        button.Focus();
        document.Input.KeyDown("Enter", "Enter");
        Assert.Equal(1, clicks);
        document.Input.KeyDown(" ", "Space");
        Assert.Equal(1, clicks);
        Assert.True(button.IsActive);
        document.Input.KeyUp(" ", "Space");
        Assert.Equal(2, clicks);
        // Keys go to the focused element; a prevented keydown has no default action.
        var keys = new List<string>();
        button.AddEventListener<UiKeyboardEvent>("keydown", e =>
        {
            keys.Add(e.Key);
            e.PreventDefault();
        });
        document.Input.KeyDown("Enter", "Enter");
        Assert.Equal(["Enter"], keys);
        Assert.Equal(2, clicks);
    }

    [Fact]
    public void PointerCaptureKeepsThePointerEvents()
    {
        var document = Make("""<div id="outer" class="box"></div><div id="other" class="box"></div>""");
        var outer = document.GetElementById("outer")!;
        var moves = new List<string>();
        document.AddEventListener("pointermove", e => moves.Add(e.Target!.Id!));
        document.Input.PointerMove(new Vector2(10, 10));
        document.Input.PointerDown(new Vector2(10, 10), MouseButton.Left);
        document.Input.SetPointerCapture(outer);
        document.Input.PointerMove(new Vector2(10, 150));
        document.Input.PointerUp(new Vector2(10, 150), MouseButton.Left);
        document.Input.PointerMove(new Vector2(10, 160));
        Assert.Equal(["outer", "outer", "other"], moves);
        Assert.False(document.Input.HasPointerCapture(outer));
    }

    [Fact]
    public void TheCursorFollowsCss()
    {
        var document = Make("""<button id="button">Go</button><p id="text">Some text to point at</p>""");
        document.Input.PointerMove(document.GetElementById("button")!.Box!.ViewportRect.Center);
        Assert.Equal("pointer", document.Input.Cursor);
        var text = document.GetElementById("text")!.Box!.ViewportRect;
        document.Input.PointerMove(new Vector2(text.X + 20, text.Y + 8));
        Assert.Equal("text", document.Input.Cursor);
        document.Input.PointerMove(new Vector2(700, 500));
        Assert.Equal("default", document.Input.Cursor);
    }

    /// <summary>
    /// A forced layout (a script asking for geometry) that changes what is under a still pointer dispatches nothing: the
    /// new hover waits for the frame, as Blink's does (the hover state marked dirty after layout, updated at the next
    /// frame). So a mouseenter handler that hides and shows part of its element to measure it isn't left and entered
    /// again while it runs (it was, and entered itself without end: GM3 step 16's tooltip under the pointer).
    /// </summary>
    [Fact]
    public void AForcedLayoutLeavesTheHoverToTheFrame()
    {
        var document = Make("""<div id="under" class="box"></div><div id="parent" style="position: absolute; left: 0; top: 0; width: 200px"><div id="tip" class="box"></div></div>""");
        var under = document.GetElementById("under")!;
        var parent = document.GetElementById("parent")!;
        var tip = document.GetElementById("tip")!;
        var log = new List<string>();
        var (depth, reentered) = (0, false);
        foreach (var element in new[] { under, parent })
        {
            element.AddEventListener("mouseenter", _ => log.Add("enter " + element.Id));
            element.AddEventListener("mouseleave", _ => log.Add("leave " + element.Id));
        }
        parent.AddEventListener("mouseenter", _ =>
        {
            if (depth > 0)
            {
                reentered = true;
                return;
            }
            depth++;
            tip.SetStyle("display", "none");
            log.Add($"hidden: {parent.GetBoundingClientRect().Height}");
            tip.SetStyle("display", null);
            log.Add($"shown: {parent.GetBoundingClientRect().Height}");
            depth--;
        });
        document.Input.PointerMove(new Vector2(20, 20));
        document.Update();
        Assert.False(reentered);
        Assert.Equal(["enter parent", "hidden: 0", "shown: 100"], log);
        Assert.True(tip.IsHovered);
        // A forced layout that leaves the pointer over another element: the hover moves at the frame.
        log.Clear();
        tip.SetStyle("display", "none");
        Assert.Equal(0, parent.GetBoundingClientRect().Height);
        Assert.Empty(log);
        document.Update();
        Assert.Equal(["leave parent", "enter under"], log);
        Assert.True(under.IsHovered);
    }

    [Fact]
    public void HoverFollowsContentThatChangesUnderAStillPointer()
    {
        var document = Make("""<div id="outer" class="box"><div id="inner" class="inner"></div></div>""");
        var outer = document.GetElementById("outer")!;
        var inner = document.GetElementById("inner")!;
        document.Input.PointerMove(new Vector2(20, 20));
        document.Update();
        Assert.True(inner.IsHovered);
        var entered = new List<string>();
        outer.AddEventListener("mouseover", e => entered.Add(e.Target!.Id!));
        inner.Remove();
        document.Update();
        Assert.False(inner.IsHovered);
        Assert.Equal(outer, document.Input.Hovered);
        Assert.Equal(["outer"], entered);
    }

    /// <summary>
    /// A click whose handler writes the page anew where it was pressed (a list's button that takes its row out): what was pressed isn't
    /// entered once more when the button is let go, as in Blink; what lies there now is, at the frame (GM6 step B5: the pack showed the
    /// details of a potion that was drunk up).
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatAClickTakesOutIsntEnteredAgain(bool another)
    {
        var document = Make("""<div id="list" class="box"></div>""");
        var list = document.GetElementById("list")!;
        var log = new List<string>();
        void Write(string id)
        {
            Markup.SetInnerHtml(list, $"<div id=\"{id}\" class=\"box\"><button>{id}</button></div>");
            foreach (var type in new[] { "pointerenter", "mouseenter", "mouseleave" })
                list.ElementChildren.Single().AddEventListener(type, _ => log.Add($"{type} {id}"));
        }
        Write("first");
        list.AddEventListener("click", _ =>
        {
            log.Add("click");
            if (another)
                Write("second");
            else
                list.ClearChildren();
            // (As a handler that gives the focus back does.)
            document.UpdateLayout();
        });
        document.Update();
        var at = new Vector2(20, 15);
        document.Input.PointerMove(at);
        document.Input.PointerDown(at, MouseButton.Left);
        Assert.Equal(["pointerenter first", "mouseenter first"], log);
        document.Input.PointerUp(at, MouseButton.Left);
        Assert.Equal(["pointerenter first", "mouseenter first", "click"], log);
        document.Update();
        Assert.Equal(another ? ["pointerenter second", "mouseenter second"] : [], log.Skip(3));
        Assert.True(list.IsHovered);
        Assert.Equal(another ? "second" : "list", document.Input.Hovered!.Tag == "button" ? document.Input.Hovered.Parent!.Id : document.Input.Hovered.Id);
    }
}
