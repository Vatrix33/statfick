using Statventure.Platform;

namespace Statventure.Game.Tests;

/// <summary>The game's command line (GM1-P12): the checks' options, no usage text, nothing that stops a start.</summary>
public class GameOptionsTests
{
    [Fact]
    public void NoArgumentsIsAPlayersStart()
    {
        var options = GameOptions.Parse([]);
        Assert.Equal((null, 30, null, false, null, CrashOnPurpose.None), (options.Capture, options.Frames, options.CaptureSplash, options.About, options.Open, options.Crash));
        Assert.Empty(options.Problems);
        Assert.Null(options.OpenCommand);
        Assert.Empty(options.Run);
    }

    [Fact]
    public void EachOptionIsRead()
    {
        var options = GameOptions.Parse(["--capture", "shot.png", "--frames", "12", "--capture-splash", "splash.png", "--about", "--open", "settings", "--crash-thread"]);
        Assert.Equal(Path.GetFullPath("shot.png"), options.Capture);
        Assert.Equal(12, options.Frames);
        Assert.Equal(Path.GetFullPath("splash.png"), options.CaptureSplash);
        Assert.True(options.About);
        Assert.Equal("settings", options.Open);
        Assert.Equal(CrashOnPurpose.OtherThread, options.Crash);
        Assert.Empty(options.Problems);
        Assert.Equal(CrashOnPurpose.MainThread, GameOptions.Parse(["--crash"]).Crash);
        // A full path stays as it is.
        Assert.Equal("/tmp/a.png", GameOptions.Parse(["--capture", "/tmp/a.png"]).Capture);
    }

    [Theory]
    [InlineData("start", "start-screen")]
    [InlineData("settings", "open-settings")]
    [InlineData("slots", "open-slots")]
    [InlineData("menu", "open-menu")]
    public void OpenRunsTheCommandThatOpensTheScreen(string screen, string command) =>
        Assert.Equal(command, GameOptions.Parse(["--open", screen]).OpenCommand);

    [Fact]
    public void RunNamesCommandsInTheOrderGivenEachWithWhatFollowsItsFirstEqualsSign()
    {
        // GM1-P20: --run <command>[=<argument>], as often as wanted.
        var options = GameOptions.Parse(["--run", "continue", "--about", "--run", "load-character=/tmp/a=b.json", "--run", "open-slot=", "--run", "continue"]);
        Assert.Equal(
            [new CommandRun("continue", null), new CommandRun("load-character", "/tmp/a=b.json"), new CommandRun("open-slot", ""), new CommandRun("continue", null)],
            options.Run);
        Assert.True(options.About);
        Assert.Empty(options.Problems);
        // The argument as given (not made a full path: a command's argument needn't be a path).
        Assert.Equal(new CommandRun("load-character", "a.json"), GameOptions.Parse(["--run", "load-character=a.json"]).Run.Single());
    }

    [Fact]
    public void DoNamesStepsOfInputInTheOrderGiven()
    {
        // GM2-P48: --do click=<selector>, type=<text>, key=<keys>, as often as wanted, beside --run.
        var options = GameOptions.Parse(["--do", "click=#maker-preset[data-preset=\"human-male-3\"]", "--run", "continue", "--do", "type=Ser = Brannoc",
            "--do", "key=Enter", "--do", "key=Control+Shift+Tab", "--do", "key=Ctrl+a", "--do", "key=+", "--do", "key=Shift++", "--do", "key=é", "--do", "key=F11",
            "--do", "key=Meta+Alt+ArrowLeft", "--do", "type=--x", "--do", "key=😀"]);
        Assert.Empty(options.Problems);
        Assert.Equal([new CommandRun("continue", null)], options.Run);
        Assert.Equal(
        [
            new InputStep(InputKind.Click, "#maker-preset[data-preset=\"human-male-3\"]"),
            new InputStep(InputKind.Type, "Ser = Brannoc"),
            new InputStep(InputKind.Key, "Enter"),
            new InputStep(InputKind.Key, "Tab", KeyModifiers.Control | KeyModifiers.Shift),
            new InputStep(InputKind.Key, "a", KeyModifiers.Control),
            new InputStep(InputKind.Key, "+"),
            new InputStep(InputKind.Key, "+", KeyModifiers.Shift),
            new InputStep(InputKind.Key, "é"),
            new InputStep(InputKind.Key, "F11"),
            new InputStep(InputKind.Key, "ArrowLeft", KeyModifiers.Super | KeyModifiers.Alt),
            new InputStep(InputKind.Type, "--x"),
            new InputStep(InputKind.Key, "😀"),
        ], options.Do);
        // As the log says each.
        Assert.Equal(
            ["click #maker-preset[data-preset=\"human-male-3\"]", "type \"Ser = Brannoc\"", "key Enter", "key Control+Shift+Tab", "key Control+a", "key +",
             "key Shift++", "key é", "key F11", "key Alt+Meta+ArrowLeft", "type \"--x\"", "key 😀"],
            options.Do.Select(step => step.ToString()));
        Assert.Equal("type \"say \\\"hi\\\" \\\\\"", new InputStep(InputKind.Type, "say \"hi\" \\").ToString());
        Assert.Empty(GameOptions.Parse([]).Do);
    }

    [Theory]
    [InlineData("tap=#x", "--do needs click=<selector>, type=<text> or key=<keys>, not 'tap=#x'")]
    [InlineData("click", "--do needs click=<selector>, type=<text> or key=<keys>, not 'click'")]
    [InlineData("=x", "--do needs click=<selector>, type=<text> or key=<keys>, not '=x'")]
    [InlineData("click=", "--do click: '' isn't a selector")]
    [InlineData("click=[[x", "--do click: '[[x' isn't a selector")]
    [InlineData("type=", "--do type needs text")]
    [InlineData("key=", "--do key: '' in '' is neither one character nor a key's name")]
    [InlineData("key=Return", "--do key: 'Return' in 'Return' is neither one character nor a key's name")]
    [InlineData("key=ab", "--do key: 'ab' in 'ab' is neither one character nor a key's name")]
    [InlineData("key=Control+", "--do key: '' in 'Control+' is neither one character nor a key's name")]
    [InlineData("key=Hyper+a", "--do key: 'Hyper' in 'Hyper+a' isn't Control, Shift, Alt or Meta")]
    [InlineData("key=control+a", "--do key: 'control' in 'control+a' isn't Control, Shift, Alt or Meta")]
    [InlineData("key=Shift", "--do key: 'Shift' in 'Shift' is neither one character nor a key's name")]
    public void AWrongDoStepIsSaidAndItAndTheDoStepsAfterItAreLeftOut(string step, string problem)
    {
        var options = GameOptions.Parse(["--do", "key=Enter", "--do", step, "--run", "continue", "--do", "key=Escape", "--do"]);
        Assert.Equal([new InputStep(InputKind.Key, "Enter")], options.Do);
        Assert.Equal([new CommandRun("continue", null)], options.Run);
        Assert.Equal(3, options.Problems.Count);
        Assert.StartsWith(problem, options.Problems[0], StringComparison.Ordinal);
        Assert.EndsWith("; it and the --do steps after it are left out", options.Problems[0], StringComparison.Ordinal);
        Assert.Equal(["--do key=Escape: left out after a --do step that was", "--do needs a value"], options.Problems.Skip(1));
    }

    [Fact]
    public void AWrongCommandLineIsSaidAndIgnored()
    {
        var run = GameOptions.Parse(["--run", "=x.json", "--run", "continue", "--run"]);
        Assert.Equal(["--run needs a command, not '=x.json'", "--run needs a value"], run.Problems);
        Assert.Equal([new CommandRun("continue", null)], run.Run);
        var options = GameOptions.Parse(["--frames", "0", "--frames", "x2", "--frames", "1234567890", "--nope", "stray", "--open", "--about", "--capture"]);
        Assert.Equal(
            [
                "--frames needs a whole number from 1, not '0'",
                "--frames needs a whole number from 1, not 'x2'",
                "--frames needs a whole number from 1, not '1234567890'",
                "'--nope' isn't an option",
                "'stray' isn't an option",
                "--open needs a value",
                "--capture needs a value",
            ],
            options.Problems);
        // What was right is kept: --about after the --open that had no value.
        Assert.Equal((30, null, true, null), (options.Frames, options.Open, options.About, options.Capture));
    }
}
