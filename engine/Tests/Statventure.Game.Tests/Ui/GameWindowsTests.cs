using System.Numerics;
using Statventure.Game.Sounds;
using Statventure.Game.Ui;
using Statventure.Platform;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The window manager as the old <c>.modal-layer</c>s behave (Docs/Game/Foundation.md, "How it works", step 8; the old
/// <c>updateModalState</c>, the modules' open and close, <c>music.js</c>'s Escape and Tab): a window shown and hidden,
/// <c>body.modal-open</c>, the focus moved in, kept in and given back, Escape closing the topmost or opening the menu,
/// the sounds of opening and closing.
/// </summary>
[Collection("Game log")]
public class GameWindowsTests
{
    [Fact]
    public void OpeningShowsTheLayerSetsModalOpenSoundsAndFocusesItsCloseButton()
    {
        using var h = new GameUiHarness();
        var opener = h.Document.Body.Append("button", "opener", "Open");
        opener.SetAttribute("type", "button");
        h.Frame();
        opener.Focus();
        var layer = h.Layer("first");
        Assert.Null(layer.Parent);
        h.Ui.Windows.Open(layer);
        h.Frame();
        Assert.Same(h.Document.Body, layer.Parent);
        Assert.False(layer.Hidden);
        Assert.True(h.Document.Body.HasClass(GameWindows.ModalOpenClass));
        Assert.Same(layer, h.Ui.Windows.Top);
        Assert.Equal([layer], h.Ui.Windows.Layers);
        Assert.True(h.Ui.Windows.IsOpen(layer));
        Assert.Same(layer.Descendants().Single(e => e.HasClass("modal-close")), h.Document.FocusedElement);
        Assert.Equal([SoundNames.Open], h.Sounds);
        // Opened again: nothing (no second sound).
        h.Ui.Windows.Open(layer);
        h.Frame();
        Assert.Equal([SoundNames.Open], h.Sounds);
    }

    [Fact]
    public void TheFocusGoesWhereAskedElseToTheFirstControlNotTheBackdrop()
    {
        using var h = new GameUiHarness();
        var layer = h.Layer("asked");
        var two = layer.Descendants().Single(e => e.HasClass("two"));
        h.Ui.Windows.Open(layer, two);
        Assert.Same(two, h.Document.FocusedElement);
        var bare = h.Layer("bare", close: false);
        h.Ui.Windows.Open(bare);
        Assert.Same(bare.Descendants().Single(e => e.HasClass("one")), h.Document.FocusedElement);
        // The close button even when a control comes before it (as the old windows focus theirs).
        var later = h.Layer("later");
        var section = later.Descendants().Single(e => e.Tag == "section");
        var before = new UiElement("button") { ClassName = "before" };
        before.SetAttribute("type", "button");
        section.InsertBefore(before, section.ElementChildren.First());
        h.Ui.Windows.Open(later);
        Assert.Same(later.Descendants().Single(e => e.HasClass("modal-close")), h.Document.FocusedElement);
    }

    [Fact]
    public void ClosingHidesTheLayerTakesModalOpenAwayAtTheLastSoundsAndGivesTheFocusBack()
    {
        using var h = new GameUiHarness();
        var opener = h.Document.Body.Append("button", "opener", "Open");
        opener.SetAttribute("type", "button");
        // A window in the markup from the start (as the old ones) stays there, hidden; one Open put in goes again.
        var kept = h.Layer("kept");
        h.Document.Body.Append(kept);
        h.Frame();
        opener.Focus();
        h.Ui.Windows.Open(kept);
        h.Frame();
        var added = h.Layer("added");
        h.Ui.Windows.Open(added);
        h.Frame();
        h.Sounds.Clear();
        h.Ui.Windows.Close(added);
        h.Frame();
        Assert.Null(added.Parent);
        Assert.True(added.Hidden);
        Assert.True(h.Document.Body.HasClass(GameWindows.ModalOpenClass));
        Assert.Same(kept, h.Ui.Windows.Top);
        // The focus back where it was when the closed window opened: in the window under it.
        Assert.Same(kept.Descendants().Single(e => e.HasClass("modal-close")), h.Document.FocusedElement);
        Assert.Equal([SoundNames.Close], h.Sounds);
        Assert.True(h.Ui.Windows.CloseTop());
        h.Frame();
        Assert.Same(h.Document.Body, kept.Parent);
        Assert.True(kept.Hidden);
        Assert.False(h.Document.Body.HasClass(GameWindows.ModalOpenClass));
        Assert.Null(h.Ui.Windows.Top);
        Assert.Same(opener, h.Document.FocusedElement);
        Assert.Equal([SoundNames.Close, SoundNames.Close], h.Sounds);
        // Nothing open: nothing to close, no sound.
        Assert.False(h.Ui.Windows.CloseTop());
        h.Ui.Windows.Close(kept);
        h.Frame();
        Assert.Equal(2, h.Sounds.Count);
    }

    [Fact]
    public void AWindowUnderTheTopClosingLeavesTheFocusAndPassesItsOwnBack()
    {
        using var h = new GameUiHarness();
        var opener = h.Document.Body.Append("button", "opener", "Open");
        opener.SetAttribute("type", "button");
        h.Frame();
        opener.Focus();
        var under = h.Layer("under");
        h.Ui.Windows.Open(under);
        var top = h.Layer("top");
        h.Ui.Windows.Open(top);
        var focused = h.Document.FocusedElement;
        h.Ui.Windows.Close(under);
        h.Frame();
        Assert.Same(focused, h.Document.FocusedElement);
        Assert.Equal([top], h.Ui.Windows.Layers);
        // The top one, opened from inside the closed one, gives the focus back to where that one's came from.
        h.Ui.Windows.Close(top);
        h.Frame();
        Assert.Same(opener, h.Document.FocusedElement);
    }

    [Fact]
    public void EscapeClosesTheTopmostWindowThenOpensTheMenu()
    {
        using var h = new GameUiHarness();
        var ran = new List<string>();
        h.Commands(ran, GameUi.MenuCommand);
        var first = h.Layer("first");
        var second = h.Layer("second");
        h.Ui.Windows.Open(first);
        h.Ui.Windows.Open(second);
        h.Frame();
        Assert.False(h.Key("Escape", "Escape"));
        Assert.Equal([first], h.Ui.Windows.Layers);
        Assert.False(h.Key("Escape", "Escape"));
        Assert.Empty(h.Ui.Windows.Layers);
        Assert.Empty(ran);
        Assert.False(h.Key("Escape", "Escape"));
        Assert.Equal([GameUi.MenuCommand], ran);
    }

    [Fact]
    public void EscapeWithNoMenuYetIsLoggedAndAWindowMayAnswerItItself()
    {
        using var h = new GameUiHarness();
        var log = GameTesting.CaptureLog(() => h.Key("Escape", "Escape"));
        Assert.Contains("Info [Commands] open-menu: not registered yet, nothing done", log);
        var asked = 0;
        var layer = h.Layer("own");
        h.Ui.Windows.Open(layer, escape: () => asked++);
        h.Key("Escape", "Escape");
        Assert.Equal(1, asked);
        Assert.True(h.Ui.Windows.IsOpen(layer));
        // A key the page already handled isn't Escape's.
        layer.AddEventListener<UiKeyboardEvent>("keydown", e => e.PreventDefault());
        h.Key("Escape", "Escape");
        Assert.Equal(1, asked);
    }

    [Fact]
    public void TabStaysAmongTheTopWindowsControls()
    {
        using var h = new GameUiHarness();
        var outside = h.Document.Body.Append("button", "outside", "Outside");
        outside.SetAttribute("type", "button");
        var after = h.Document.Body.Append("button", "after", "After");
        after.SetAttribute("type", "button");
        var under = h.Layer("under");
        h.Ui.Windows.Open(under);
        var layer = h.Layer("trap");
        h.Ui.Windows.Open(layer);
        h.Frame();
        UiElement Control(string name) => layer.Descendants().Single(e => e.HasClass(name));
        var close = Control("modal-close");
        Assert.Same(close, h.Document.FocusedElement);
        // In the window's order, the disabled button and the backdrop left out; from the last to the first and back.
        h.Key("Tab", "Tab");
        Assert.Same(Control("one"), h.Document.FocusedElement);
        h.Key("Tab", "Tab");
        Assert.Same(Control("two"), h.Document.FocusedElement);
        h.Key("Tab", "Tab");
        Assert.Same(close, h.Document.FocusedElement);
        h.Key("Tab", "Tab", KeyModifiers.Shift);
        Assert.Same(Control("two"), h.Document.FocusedElement);
        // From outside the window, into it: Tab to its first control, Shift+Tab to its last.
        outside.Focus();
        h.Key("Tab", "Tab");
        Assert.Same(close, h.Document.FocusedElement);
        outside.Focus();
        h.Key("Tab", "Tab", KeyModifiers.Shift);
        Assert.Same(Control("two"), h.Document.FocusedElement);
        // With no window open, Tab is the page's own.
        h.Ui.Windows.Close(layer);
        h.Ui.Windows.Close(under);
        h.Frame();
        outside.Focus();
        h.Key("Tab", "Tab");
        Assert.Same(after, h.Document.FocusedElement);
    }

    /// <summary>What can have the focus and is no control of the trap's: the backdrop (pressed and let go elsewhere), the dialog, a list at its end. Tab stays in the window from there too.</summary>
    [Fact]
    public void TabStaysInTheWindowFromWhatIsNoControl()
    {
        using var h = new GameUiHarness();
        h.Document.Body.Append("button", "before", "Before").SetAttribute("type", "button");
        var layer = h.Layer("trap");
        h.Document.Body.Append("button", "after", "After").SetAttribute("type", "button");
        h.Ui.Windows.Open(layer);
        UiElement Control(string name) => layer.Descendants().Single(e => e.HasClass(name));
        var (first, last) = (Control("modal-close"), Control("two"));
        var dialog = first.Ancestors().First(e => e.GetAttribute("role") == "dialog");
        dialog.SetAttribute("tabindex", "-1");
        var list = dialog.Append("div", "list", "A list");
        list.SetAttribute("tabindex", "0");
        h.Frame();
        UiElement? From(UiElement from, KeyModifiers modifiers)
        {
            from.Focus();
            Assert.Same(from, h.Document.FocusedElement);
            h.Key("Tab", "Tab", modifiers);
            return h.Document.FocusedElement;
        }
        Assert.Same(last, From(Control("modal-backdrop"), KeyModifiers.Shift));
        Assert.Same(last, From(dialog, KeyModifiers.Shift));
        Assert.Same(first, From(list, KeyModifiers.None));
        // Where something of the window comes next, Tab goes there.
        Assert.Same(first, From(Control("modal-backdrop"), KeyModifiers.None));
        Assert.Same(last, From(list, KeyModifiers.Shift));
    }

    /// <summary>In a window that scrolls the trap shows where it leads, as Tab does elsewhere.</summary>
    [Fact]
    public void TabBringsTheControlItLeadsRoundToIntoView()
    {
        using var h = new GameUiHarness();
        var layer = h.Layer("tall");
        h.Ui.Windows.Open(layer);
        UiElement Control(string name) => layer.Descendants().Single(e => e.HasClass(name));
        var (first, last) = (Control("modal-close"), Control("two"));
        var dialog = first.Ancestors().First(e => e.GetAttribute("role") == "dialog");
        dialog.SetStyle("height", "120px");
        dialog.SetStyle("overflow", "auto");
        last.SetStyle("display", "block");
        last.SetStyle("margin-top", "900px");
        h.Frame();
        bool Seen(UiElement element) => element.GetBoundingClientRect().Intersect(dialog.GetBoundingClientRect()) == element.GetBoundingClientRect();
        Assert.True(Seen(first));
        Assert.False(Seen(last));
        h.Key("Tab", "Tab", KeyModifiers.Shift);
        Assert.Same(last, h.Document.FocusedElement);
        Assert.True(Seen(last));
        Assert.False(Seen(first));
        h.Key("Tab", "Tab");
        Assert.Same(first, h.Document.FocusedElement);
        Assert.True(Seen(first));
    }

    /// <summary>
    /// A double click whose first press closes or opens a window presses nothing in what lies there then, the same window once more too; one that stays where it began counts twice, and so does one with a
    /// key in between; a click of the program's own is none of the two (GM5-189).
    /// </summary>
    [Theory]
    [InlineData("closes")]
    [InlineData("opens again")]
    [InlineData("opens")]
    [InlineData("stays")]
    [InlineData("a key")]
    [InlineData("the program")]
    public void ADoubleClickCountsWhereItBegan(string what)
    {
        using var h = new GameUiHarness();
        var pressed = new List<string>();
        UiElement Button(UiElement into, string name, Action? then = null)
        {
            var button = into.Append("button", name, name);
            button.SetAttribute("type", "button");
            button.SetAttribute("style", "position: fixed; left: 100px; top: 100px; width: 80px; height: 40px; z-index: 9");
            button.AddEventListener("click", _ =>
            {
                pressed.Add(name);
                then?.Invoke();
            });
            return button;
        }
        var layer = h.Layer("over");
        Button(h.Document.Body.Append("main", "page", ""), "below", what == "opens" ? () => h.Ui.Windows.Open(layer) : null);
        Button(layer, "above", what is "closes" or "opens again" ? () => h.Ui.Windows.Close(layer) : null);
        if (what != "opens")
            h.Ui.Windows.Open(layer);
        h.Frame();
        h.Sounds.Clear();
        var at = new Vector2(120, 120);
        void Press()
        {
            h.Input.PointerMove(at);
            h.Input.PointerDown(at, MouseButton.Left);
            h.Input.PointerUp(at, MouseButton.Left);
            // As the next question of a battle, a frame after the answer to the last.
            if (what == "opens again")
                h.Ui.Windows.Open(layer);
            h.Frame();
        }
        Press();
        if (what is "a key" or "the program")
        {
            if (what == "a key")
            {
                h.Key("Escape", "Escape");
                Assert.Null(h.Ui.Windows.Top);
            }
            else
                h.Document.Body.Descendants().First(e => e.HasClass("below")).DispatchEvent(new UiEvent("click"));
            Press();
            Assert.Equal(what == "a key" ? ["above", "below"] : ["above", "below", "above"], pressed);
            return;
        }
        Press();
        var (first, other) = what == "opens" ? ("below", "above") : ("above", "below");
        Assert.Equal(what == "stays" ? [first, first] : [first], pressed);
        // A third in a row doesn't either, and one after a pause is a click of its own.
        Press();
        Assert.Equal(what == "stays" ? 3 : 1, pressed.Count);
        if (what != "opens again")
            Assert.Equal(what == "stays" ? 3 : 1, h.Sounds.Count);
        h.Wait(.6);
        Press();
        Assert.Equal(what is "stays" or "opens again" ? first : other, pressed[^1]);
        Assert.Equal(what == "stays" ? 4 : 2, pressed.Count);
    }

    /// <summary>Such a press does nothing at all in the window that opened under it: a slider stays, a file isn't chosen (they listen to other events than the click).</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADoubleClickThatOpensAWindowDoesNothingInIt(bool opens)
    {
        using var h = new GameUiHarness();
        const string Place = "position: fixed; left: 100px; top: 100px; width: 200px; height: 40px; margin: 0; z-index: 9";
        var layer = h.Layer("over");
        var slider = layer.Append("input", "slider");
        foreach (var (name, value) in new[] { ("type", "range"), ("min", "0"), ("max", "100"), ("value", "0"), ("style", Place) })
            slider.SetAttribute(name, value);
        var heard = new List<string>();
        foreach (var type in new[] { "mousedown", "click", "dblclick" })
            slider.AddEventListener(type, _ => heard.Add(type));
        var below = h.Document.Body.Append("main", "page", "").Append("button", "below", "below");
        below.SetAttribute("style", Place);
        if (opens)
            below.AddEventListener("click", _ => h.Ui.Windows.Open(layer));
        else
            h.Ui.Windows.Open(layer);
        h.Frame();
        h.Click(new Vector2(250, 120));
        h.Click(new Vector2(250, 120));
        Assert.Equal(opens, slider.Value == "0");
        Assert.Equal(opens ? [] : ["mousedown", "click", "mousedown", "click", "dblclick"], heard);
        // The next press of its own counts.
        h.Wait(.6);
        h.Click(new Vector2(250, 120));
        Assert.NotEqual("0", slider.Value);
    }

    /// <summary>
    /// Presses in a row begin where the first was, though it was on a greyed button, whose click never comes: whoever goes on pressing "Attack" through an enemy's turn isn't
    /// held to the window they closed before it.
    /// </summary>
    [Fact]
    public void PressesInARowBeginOnAGreyedButtonToo()
    {
        using var h = new GameUiHarness();
        var layer = h.Layer("over");
        var close = layer.Descendants().First(one => one.HasClass("two"));
        close.AddEventListener("click", _ => h.Ui.Windows.Close(layer));
        var pressed = 0;
        var attack = h.Document.Body.Append("main", "page", "").Append("button", "attack", "Attack");
        attack.SetAttribute("style", "position: fixed; left: 10px; bottom: 10px; width: 80px; height: 40px");
        attack.AddEventListener("click", _ => pressed++);
        h.Ui.Windows.Open(layer);
        h.Frame();
        h.Click(close);
        Assert.Null(h.Ui.Windows.Top);
        attack.SetAttribute("disabled", "");
        h.Frame();
        h.Click(attack);
        h.Click(attack);
        Assert.Equal(0, pressed);
        attack.RemoveAttribute("disabled");
        h.Frame();
        h.Sounds.Clear();
        h.Click(attack);
        h.Click(attack);
        Assert.Equal((2, 2), (pressed, h.Sounds.Count));
    }

    [Fact]
    public void TheEventsSayWhichWindowOpenedAndClosed()
    {
        using var h = new GameUiHarness();
        var said = new List<string>();
        h.Ui.Windows.Opened += l => said.Add("opened " + l.Id);
        h.Ui.Windows.Closed += l => said.Add("closed " + l.Id);
        var layer = h.Layer("told");
        h.Ui.Windows.Open(layer);
        h.Ui.Windows.Close(layer);
        Assert.Equal(["opened told", "closed told"], said);
    }
}
