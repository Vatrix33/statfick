using Statventure.Core;
using Statventure.Packs;
using Statventure.Storage;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The check option <c>--do</c> (GM2-P48; <see cref="CheckInput"/>): steps of input given to the page as a mouse and a
/// keyboard give it, one a frame, each logged; a click only on an element there, laid out, visible, enabled and not
/// covered, within its wait; text and keys to the focused element; a step that can't be done leaving the ones after it.
/// On the game's real screens (<see cref="HeroScreensHarness"/>, the document without a window) and once through a whole
/// run of the game. In the "Game log" collection (the log's sink is one for the process).
/// </summary>
[Collection("Game log")]
public class CheckInputTests
{
    static IReadOnlyList<InputStep> Steps(params string[] steps) => GameOptions.Parse([.. steps.SelectMany(s => new[] { "--do", s })]).Do;

    /// <summary>The steps given a frame at a time on <paramref name="h"/>'s document (the step first, then the page's update), from <paramref name="start"/> seconds, until they are over or <paramref name="frames"/> have passed; the log.</summary>
    static List<string> Give(GameUiHarness h, CheckInput input, int frames = 60, double start = 0, double step = 1 / 60.0)
    {
        var now = start;
        return GameTesting.CaptureLog(() =>
        {
            for (var frame = 1; frame <= frames && !input.Over; frame++)
            {
                input.Update(h.Document, now, frame);
                h.Frame();
                now += step;
            }
        });
    }

    static IEnumerable<string> Said(List<string> log) => log.Where(l => l.Contains("[Game] --do"));

    /// <summary>Each of <paramref name="texts"/> in a line of the log after the line of the one before it.</summary>
    static void InOrder(List<string> log, params string[] texts)
    {
        var at = -1;
        foreach (var text in texts)
        {
            var next = log.FindIndex(at + 1, l => l.Contains(text, StringComparison.Ordinal));
            Assert.True(next > at, $"\"{text}\" isn't in the log after line {at}: {string.Join(" | ", log.Skip(Math.Max(0, at)).Take(8))}");
            at = next;
        }
    }

    [Fact]
    public void TheStepsMakeAHeroOnTheRealScreensAsAPlayerDoes()
    {
        using var s = new HeroScreensHarness(sheet: true);
        s.Run(StatFickGame.StartCommand);
        var input = new CheckInput(Steps("click=#start-new", "click=.game-prompt-field", "key=Control+a", "key=Backspace", "key=Enter",
            "type=Ser Brannoc", "key=Enter", "key=ArrowRight", "key=ArrowLeft", "click=#races-choose", "click=#maker-random", "click=#maker-begin"));
        var log = Give(s.H, input, frames: 200);
        Assert.True(input.Over);
        Assert.Equal(12, input.Given);
        Assert.Equal(
        [
            "Info [Game] --do click #start-new", "Info [Game] --do click .game-prompt-field", "Info [Game] --do key Control+a", "Info [Game] --do key Backspace",
            "Info [Game] --do key Enter", "Info [Game] --do type \"Ser Brannoc\"", "Info [Game] --do key Enter", "Info [Game] --do key ArrowRight",
            "Info [Game] --do key ArrowLeft", "Info [Game] --do click #races-choose", "Info [Game] --do click #maker-random", "Info [Game] --do click #maker-begin",
        ], Said(log));
        // What each step set off, in the order the steps went: the empty name refused, the name taken, the carousel browsed
        // and back, the race chosen, the look rolled, the hero begun.
        InOrder(log,
            "--do key Enter", "\"Name your character\" refused \"\": Your character needs a name.", "--do type", "--do key Enter", "[Session] a new character in ser-brannoc",
            "[Races] the race carousel opened on human", "--do key ArrowRight", "--do key ArrowLeft", "--do click #races-choose", "[Races] human chosen: its look next",
            "[Maker] the maker opened for the human", "--do click #maker-random", "[Maker] a random look: ", "--do click #maker-begin", "[Hero] ser-brannoc: the hero is a human, ",
            "[Sheet] ser-brannoc shown: Ser Brannoc, human; ");
        Assert.True(s.Sheet!.Showing);
        Assert.Equal("Ser Brannoc", s.Session.Current!.Name);
        Assert.Equal(HeroTestData.Human, s.Session.Current.Hero.Race);
        Assert.NotNull(s.Session.Current.Look);
    }

    [Fact]
    public void OneStepAFrameAndTheLastOnesFrameIsKept()
    {
        using var s = new HeroScreensHarness(sheet: true);
        s.Run(StatFickGame.StartCommand);
        var input = new CheckInput(Steps("key=Tab", "key=Tab", "click=#start-about"));
        Assert.Null(input.OverAt);
        var frames = new List<int>();
        for (var frame = 1; !input.Over; frame++)
        {
            input.Update(s.H.Document, frame / 60.0, frame);
            s.H.Frame();
            frames.Add(input.Given);
        }
        Assert.Equal([1, 2, 3], frames);
        Assert.Equal(3, input.OverAt);
        // No steps: over from the start, at frame 0 (so --capture counts its frames as before).
        Assert.Equal((true, 0L), (new CheckInput([]).Over, new CheckInput([]).OverAt!.Value));
    }

    [Fact]
    public void AClickWaitsForItsElementAndGoesToItsMiddleAsAPointerDoes()
    {
        using var h = new GameUiHarness(800, 600);
        var clicked = new List<string>();
        var layer = h.Layer("late");
        h.Document.Body.Append(layer);
        foreach (var button in h.Document.QuerySelectorAll("#late button"))
            button.AddEventListener("click", e => clicked.Add($"{button.ClassName} {((UiMouseEvent)e).ClientX > 0}"));
        var input = new CheckInput(Steps("click=#late .two"));
        // Hidden (not laid out): waited for, nothing given; then shown as a window: clicked at its middle.
        Assert.Empty(Said(Give(h, input, frames: 30)));
        h.Ui.Windows.Open(layer);
        var log = Give(h, input, frames: 5, start: 1);
        Assert.Equal(["Info [Game] --do click #late .two"], Said(log));
        Assert.Equal(["two True"], clicked);
        // The pointer is where it clicked (a real pointer stays where it was let go): the button hovered.
        Assert.True(h.Q("#late .two").Matches(":hover"));
    }

    [Fact]
    public void AClickOnACoveredElementGoesToItsCoverAndIsNotGivenAndTheStepsAfterItAreLeft()
    {
        using var s = new HeroScreensHarness(sheet: true);
        s.Run(StatFickGame.StartCommand);
        var pressed = new List<string>();
        s.Q("#start-about").AddEventListener("click", _ => pressed.Add("about"));
        // A window over the start screen covers its buttons.
        var layer = s.H.Layer("cover");
        s.Document.Body.Append(layer);
        s.H.Ui.Windows.Open(layer);
        var input = new CheckInput(Steps("click=#start-about", "type=x", "key=Enter"));
        var log = Give(s.H, input, frames: 2000, step: 0.1);
        Assert.Empty(pressed);
        Assert.True(input.Over);
        Assert.Equal(0, input.Given);
        var said = Said(log).ToList();
        Assert.Equal(3, said.Count);
        Assert.Matches(@"^Info \[Game\] --do click #start-about: [a-z]+[#.][^ ]* is over its middle after 15 s, nothing done$", said[0]);
        Assert.Equal(["Info [Game] --do type \"x\": not done (a step before it wasn't)", "Info [Game] --do key Enter: not done (a step before it wasn't)"], said.Skip(1));
        // Within the wait it is still waited for: a cover gone in time, the click is given.
        var later = new CheckInput(Steps("click=#start-about"));
        Give(s.H, later, frames: 100, step: 0.1);
        Assert.False(later.Over);
        s.H.Ui.Windows.Close(layer);
        Assert.Equal(["Info [Game] --do click #start-about"], Said(Give(s.H, later, frames: 5, start: 14)));
        Assert.Equal(["about"], pressed);
    }

    [Fact]
    public void AClickIsAPointerMovedToTheMiddlePressedAndLetGoWhatIsInsideTheElementIsItsOwn()
    {
        // An element whose middle is a child of its own (as a strip's medallion is its picture): the child is the
        // element's, so it is clicked; the pointer moved there first, then pressed and let go at the middle.
        using var h = new GameUiHarness(800, 600);
        var parent = Markup.Element("<div id=\"parent\" style=\"position: absolute; left: 100px; top: 100px; width: 100px; height: 40px\"><span id=\"inner\" style=\"display: block; width: 100%; height: 100%\"></span></div>");
        h.Document.Body.Append(parent);
        h.Frame();
        var seen = new List<string>();
        foreach (var type in new[] { "pointermove", "pointerdown", "pointerup", "click" })
            parent.AddEventListener(type, e => seen.Add(e is UiMouseEvent m ? $"{type} {m.ClientX} {m.ClientY} {((UiElement)m.Target!).Id}" : type));
        Assert.Null(CheckInput.Target(h.Document, "#parent", out _));
        Assert.Equal(["Info [Game] --do click #parent"], Said(Give(h, new CheckInput(Steps("click=#parent")))));
        Assert.Equal(["pointermove 150 120 inner", "pointerdown 150 120 inner", "pointerup 150 120 inner", "click 150 120 inner"], seen);
    }

    [Fact]
    public void EachClicksWaitIsItsOwn()
    {
        // The first click's element comes after 10 s, the second's 11 s after that: each within its own 15 s.
        using var h = new GameUiHarness(800, 600);
        var input = new CheckInput(Steps("click=#first", "click=#second"));
        var pressed = new List<string>();
        var log = GameTesting.CaptureLog(() =>
        {
            for (var (now, frame) = (0.0, 1L); now < 40 && !input.Over; now += 0.5, frame++)
            {
                foreach (var (id, at) in new[] { ("first", 10.0), ("second", 21.0) })
                    if (now >= at && h.Document.QuerySelector($"#{id}") is null)
                    {
                        var button = Markup.Element($"<button id=\"{id}\" type=\"button\">{id}</button>");
                        button.AddEventListener("click", _ => pressed.Add(id));
                        h.Document.Body.Append(button);
                    }
                input.Update(h.Document, now, frame);
                h.Frame();
            }
        });
        Assert.Equal(["Info [Game] --do click #first", "Info [Game] --do click #second"], Said(log));
        Assert.Equal(["first", "second"], pressed);
    }

    [Theory]
    [InlineData(1f, 2)]
    [InlineData(1.65f, 0)]
    [InlineData(1.65f, 2)]
    public void AtADeviceScaleAndAPageZoomTheClickGoesToTheElementsMiddle(float scale, int zoomLevel)
    {
        // The page zoomed in (Ctrl+Plus) and the display's scale: the element's middle in CSS px times the zoom is where
        // the pointer goes (the window's units), and what is found there is found in the layout's (times the scale).
        using var h = new GameUiHarness(1000, 800, scale);
        h.Settings.ZoomLevel = zoomLevel;
        h.Frame();
        Assert.Equal(Math.Pow(1.2, zoomLevel), h.Document.PageZoom, 1e-5);
        var pressed = new List<string>();
        foreach (var (id, left) in new[] { ("near", 40), ("far", 260) })
        {
            var button = Markup.Element($"<button id=\"{id}\" type=\"button\" style=\"position: absolute; left: {left}px; top: 200px; width: 60px; height: 30px\">{id}</button>");
            button.AddEventListener("click", _ => pressed.Add(id));
            h.Document.Body.Append(button);
        }
        h.Frame();
        var log = Give(h, new CheckInput(Steps("click=#far", "click=#near")), frames: 200, step: 0.1);
        Assert.Equal(["Info [Game] --do click #far", "Info [Game] --do click #near"], Said(log));
        Assert.Equal(["far", "near"], pressed);
    }

    [Theory]
    [InlineData("#nothing-here", "", "nothing matches it")]
    [InlineData("#target", "hidden", "it isn't laid out")]
    [InlineData("#target", "style=\"visibility: hidden\"", "it isn't visible")]
    [InlineData("#target", "disabled", "it is disabled")]
    [InlineData("#target", "style=\"position: absolute; top: 2000px\"", "its middle is outside the window")]
    [InlineData("#target", "style=\"position: absolute; left: -500px\"", "its middle is outside the window")]
    public void AnElementNotThereHiddenDisabledOrOutsideTheWindowIsNotClicked(string selector, string attributes, string problem)
    {
        using var h = new GameUiHarness(800, 600);
        var pressed = 0;
        var target = Markup.Element($"<button id=\"target\" type=\"button\" {attributes}>Go</button>");
        target.AddEventListener("click", _ => pressed++);
        h.Document.Body.Append(target);
        h.Frame();
        var input = new CheckInput(Steps($"click={selector}"));
        var waiting = Give(h, input, frames: 20, step: 1);
        Assert.Equal(0, pressed);
        Assert.Equal([$"Info [Game] --do click {selector}: {problem} after 15 s, nothing done"], Said(waiting));
    }

    [Fact]
    public void TypingGivesTheFocusedFieldWhatAKeyboardGivesItAndItRefusesWhatItRefuses()
    {
        using var h = new GameUiHarness();
        var answer = h.Ui.Dialogs.Prompt("Name your character", "Character 1", "OK", maxLength: 6);
        h.Frame();
        // The field takes six characters (its maxlength), as typed keys; the rest are refused by the field.
        var input = new CheckInput(Steps("click=.game-prompt-field", "key=Control+a", "type=Ser Brannoc 😀", "key=Enter"));
        Give(h, input);
        Assert.True(input.Over);
        Assert.Equal("Ser Br", answer.IsCompletedSuccessfully ? answer.Result : null);
        // Typed with nothing focused: to the page, nothing in any field.
        var keys = new List<string>();
        h.Document.Root.AddEventListener<UiKeyboardEvent>("keydown", e => keys.Add($"{e.Key}|{e.Code}|{e.CtrlKey}{e.ShiftKey}{e.AltKey}{e.MetaKey}"));
        Give(h, new CheckInput(Steps("type=a😀")));
        Assert.Equal(["a||FalseFalseFalseFalse", "😀||FalseFalseFalseFalse"], keys);
    }

    [Fact]
    public void AKeyIsItsValueItsModifiersAndItsPlaceOnAUSKeyboard()
    {
        using var h = new GameUiHarness();
        var keys = new List<string>();
        h.Document.Root.AddEventListener<UiKeyboardEvent>("keydown", e => keys.Add($"{e.Key}|{e.Code}|{(e.CtrlKey ? "C" : "")}{(e.ShiftKey ? "S" : "")}{(e.AltKey ? "A" : "")}{(e.MetaKey ? "M" : "")}"));
        Give(h, new CheckInput(Steps("key=ArrowRight", "key=Control+Shift+Tab", "key=A", "key=Control+a", "key=Shift++", "key=Meta+Alt+F11", "key=?", "key=é")));
        Assert.Equal(["ArrowRight|ArrowRight|", "Tab|Tab|CS", "A|KeyA|", "a|KeyA|C", "+|Equal|S", "F11|F11|AM", "?|Slash|", "é||"], keys);
        Assert.Equal(["Digit1", "Digit0", "Space", "Quote", "Quote", "Comma", "Minus", "Period", "Semicolon", "BracketLeft", "Backslash", "BracketRight", "Backquote", "Backquote", "Enter", "", ""],
            new[] { "!", ")", " ", "'", "\"", "<", "_", ">", ":", "{", "|", "}", "`", "~", "Enter", "ab", "€" }.Select(CheckInput.CodeOf));
    }

    /// <summary>Notes how many steps were given when the screens are attached (at <c>Load</c>, when <c>--run</c>'s commands run).</summary>
    sealed class Recorder(List<string> record) : IGameScreen
    {
        public void Attach(GameParts parts) => record.Add($"steps {((StatFickGame)parts.Game).Steps.Given}");
    }

    [Fact]
    public void AWholeRunGivesItsStepsAfterItsCommandsAndCapturesAfterTheLast()
    {
        // The game's own start (Compose: the screens, then --run's commands) and its own updates frame by frame, on the
        // committed packs: a hidden window can't show the frames (a headless compositor stops a hidden window's presents
        // after two, engine/CLAUDE.md), so the page's part of each update runs as the loop runs it (UpdatePage) and the
        // capture's frame is asked of the game (CaptureDue). end-to-end.sh runs the packaged game's loop in a headless
        // window.
        using var scratch = new ScratchFolder();
        var options = GameOptions.Parse(["--run", "new-character", "--do", "click=.game-prompt-field", "--do", "key=Control+a", "--do", "key=Backspace",
            "--do", "key=Enter", "--do", "type=Ser Brannoc", "--do", "key=Enter", "--capture", scratch["page.png"], "--frames", "3"]);
        var record = new List<string>();
        using var game = GameTesting.Game(scratch["p"], options, [.. StatFickGame.NewScreens(), new Recorder(record)]);
        game.GameWindow = new FakeWindow();
        using var storage = new GameStorage(scratch["p"]);
        using var data = new VirtualFileSystem([.. new[] { "ui.pak", "audio.pak", "data.pak" }.Select(name => Mount.Pack(Path.Combine(TestPaths.Packs, name)))]);
        var captures = new List<long>();
        var log = GameTesting.CaptureLog(() =>
        {
            var parts = game.Compose(storage, data);
            parts.Ui.Document.SetViewport(1440, 950);
            for (long frame = 0; frame < 200 && captures.Count == 0; frame++)
            {
                game.UpdatePage(new GameTime(frame / 60.0, 1 / 60.0, frame));
                if (game.CaptureDue(frame))
                    captures.Add(frame);
            }
        });
        // At Load (the commands run) no step given yet; then all six, one a frame; the capture three frames after the last.
        Assert.Equal(["steps 0"], record);
        Assert.Equal(6, game.Steps.Given);
        Assert.Equal([game.Steps.OverAt!.Value + 3], captures);
        InOrder(log,
            "--do click .game-prompt-field", "--do key Control+a", "--do key Backspace", "--do key Enter",
            "\"Name your character\" refused \"\": Your character needs a name.", "--do type \"Ser Brannoc\"", "--do key Enter",
            "[Session] a new character in ser-brannoc", "[Game] the hero has no race: the new hero's flow asked for", "[Game] a new character, ser-brannoc");
        Assert.Equal("Ser Brannoc", game.Parts!.Session.Current!.Name);
    }
}
