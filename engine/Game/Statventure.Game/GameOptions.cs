using Statventure.Platform;

namespace Statventure.Game;

/// <summary>Which crash the game makes on purpose for the checks (<c>--crash</c>, <c>--crash-thread</c>).</summary>
public enum CrashOnPurpose
{
    /// <summary>None: the game runs.</summary>
    None,
    /// <summary><c>--crash</c>: thrown in the first update after <c>Load</c>, a crash on the main thread.</summary>
    MainThread,
    /// <summary><c>--crash-thread</c>: thrown on a thread of its own then, another thread's crash taken by the main loop.</summary>
    OtherThread,
}

/// <summary>
/// The game's command line (GM1-P12; Docs/Game/Foundation.md, "The program, the library and the repo"), for scripts and
/// checks only, not in a usage text (players start the game without arguments):
/// <c>--capture &lt;png&gt; [--frames N]</c> saves the window at the N-th frame after the splash (30 by default) and quits (a
/// run that crashes saves the crash window's first frame there instead); <c>--capture-splash &lt;png&gt;</c> saves the
/// splash's first frame; <c>--about</c> runs the command <c>about</c>; <c>--open &lt;screen&gt;</c> runs the command that opens
/// that screen (<see cref="OpenCommand"/>); <c>--run &lt;command&gt;[=&lt;argument&gt;]</c>, as often as wanted, runs a command
/// after those, as a click runs it (<see cref="Run"/>; GM1-P20); <c>--do click=&lt;selector&gt;</c>, <c>--do type=&lt;text&gt;</c>,
/// <c>--do key=&lt;keys&gt;</c>, as often as wanted, give the page input after those, as a mouse and a keyboard give it, one step
/// a frame in the order given (<see cref="Do"/>, <see cref="CheckInput"/>; GM2-P48), and with them <c>--capture</c>'s frame
/// is counted from the last step's; <c>--crash</c> and <c>--crash-thread</c> crash on purpose.
/// Nothing here stops a start: a wrong argument is a problem logged once the run's log is open, and the run goes on
/// without it (a wrong <c>--do</c> step without the <c>--do</c> steps after it too: each acts on the page the ones before it
/// left).
/// </summary>
public sealed record GameOptions
{
    /// <summary>The frame <c>--capture</c> saves when <c>--frames</c> doesn't say (the sandbox's and the editor's).</summary>
    public const int DefaultFrames = 30;

    /// <summary><c>--capture</c>: the PNG file (a full path), or null.</summary>
    public string? Capture { get; init; }
    /// <summary><c>--frames</c>: the frame of the loop (its own, counted after the splash) <see cref="Capture"/> saves.</summary>
    public int Frames { get; init; } = DefaultFrames;
    /// <summary><c>--capture-splash</c>: the PNG file the splash's first frame goes to (a full path), or null.</summary>
    public string? CaptureSplash { get; init; }
    /// <summary><c>--about</c>: the command <c>about</c> run at the start (the engine's credits view until step 9).</summary>
    public bool About { get; init; }
    /// <summary><c>--open</c>: the screen named, or null.</summary>
    public string? Open { get; init; }
    /// <summary><c>--crash</c>, <c>--crash-thread</c>.</summary>
    public CrashOnPurpose Crash { get; init; }
    /// <summary>
    /// <c>--run</c>: the commands run at the start after <c>start-screen</c>, <c>--open</c>'s and <c>--about</c>'s, in the
    /// order given, each with its argument (what follows the first <c>=</c>; null without one). Each runs as a click
    /// runs it: one not registered, or not possible then, is logged and does nothing (GM1-P20).
    /// </summary>
    public IReadOnlyList<CommandRun> Run { get; init; } = [];
    /// <summary>
    /// <c>--do</c> (GM2-P48): the steps of input given to the page after <c>--run</c>'s commands, in the order given, one a
    /// frame, each as a mouse or a keyboard gives it (<see cref="CheckInput"/>).
    /// </summary>
    public IReadOnlyList<InputStep> Do { get; init; } = [];
    /// <summary>What was wrong with the command line, each ignored (logged at the start).</summary>
    public IReadOnlyList<string> Problems { get; init; } = [];

    /// <summary>
    /// The command <c>--open &lt;screen&gt;</c> runs: <c>start</c> the start screen's <c>start-screen</c>, any other screen
    /// <c>open-&lt;screen&gt;</c> (<c>settings</c> <c>open-settings</c>, <c>slots</c> <c>open-slots</c>, <c>menu</c>
    /// <c>open-menu</c>: "The seams", the commands); null without <c>--open</c>.
    /// </summary>
    public string? OpenCommand => Open switch
    {
        null => null,
        "start" => "start-screen",
        var screen => "open-" + screen,
    };

    /// <summary>The options <paramref name="args"/> give; paths made full from the current folder.</summary>
    public static GameOptions Parse(IReadOnlyList<string> args)
    {
        var options = new GameOptions();
        var problems = new List<string>();
        var doRefused = false;
        string? Value(ref int i, string option)
        {
            if (i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                return args[++i];
            problems.Add($"{option} needs a value");
            return null;
        }
        for (var i = 0; i < args.Count; i++)
        {
            switch (args[i])
            {
                case "--capture":
                    if (Value(ref i, "--capture") is { } capture)
                        options = options with { Capture = Path.GetFullPath(capture) };
                    break;
                case "--frames":
                    if (Value(ref i, "--frames") is { } frames)
                    {
                        if (frames.Length is > 0 and < 10 && frames.All(char.IsAsciiDigit) && int.Parse(frames) >= 1)
                            options = options with { Frames = int.Parse(frames) };
                        else
                            problems.Add($"--frames needs a whole number from 1, not '{frames}'");
                    }
                    break;
                case "--capture-splash":
                    if (Value(ref i, "--capture-splash") is { } splash)
                        options = options with { CaptureSplash = Path.GetFullPath(splash) };
                    break;
                case "--about":
                    options = options with { About = true };
                    break;
                case "--open":
                    if (Value(ref i, "--open") is { } screen)
                        options = options with { Open = screen };
                    break;
                case "--run":
                    if (Value(ref i, "--run") is { } run)
                    {
                        var equals = run.IndexOf('=');
                        var command = equals < 0 ? run : run[..equals];
                        if (command.Length == 0)
                            problems.Add($"--run needs a command, not '{run}'");
                        else
                            options = options with { Run = [.. options.Run, new CommandRun(command, equals < 0 ? null : run[(equals + 1)..])] };
                    }
                    break;
                case "--do":
                    if (Value(ref i, "--do") is { } step)
                    {
                        if (doRefused)
                            problems.Add($"--do {step}: left out after a --do step that was");
                        else if (InputStep.Parse(step, out var problem) is { } parsed)
                            options = options with { Do = [.. options.Do, parsed] };
                        else
                        {
                            problems.Add($"{problem}; it and the --do steps after it are left out");
                            doRefused = true;
                        }
                    }
                    break;
                case "--crash":
                    options = options with { Crash = CrashOnPurpose.MainThread };
                    break;
                case "--crash-thread":
                    options = options with { Crash = CrashOnPurpose.OtherThread };
                    break;
                default:
                    problems.Add($"'{args[i]}' isn't an option");
                    break;
            }
        }
        return options with { Problems = problems };
    }
}

/// <summary>A command <c>--run</c> runs at the start, and its argument (null without one).</summary>
public sealed record CommandRun(string Command, string? Argument);

/// <summary>What a <c>--do</c> step gives the page (GM2-P48).</summary>
public enum InputKind
{
    /// <summary><c>click=&lt;selector&gt;</c>: the main button pressed and let go at the middle of the element the selector finds.</summary>
    Click,
    /// <summary><c>type=&lt;text&gt;</c>: the text typed, a character at a time, to whatever has the focus.</summary>
    Type,
    /// <summary><c>key=&lt;keys&gt;</c>: a key pressed and let go with the modifiers named before it ("Enter", "Control+a").</summary>
    Key,
}

/// <summary>
/// A <c>--do</c> step (GM2-P48; <see cref="CheckInput"/> gives it to the page): <see cref="Text"/> is the click's selector,
/// the text typed, or the key's DOM value (the name the engine's key events give it: "Enter", "ArrowLeft", "Backspace",
/// "a", "A"), pressed with <see cref="Modifiers"/>.
/// </summary>
public sealed record InputStep(InputKind Kind, string Text, KeyModifiers Modifiers = KeyModifiers.None)
{
    /// <summary>
    /// The named keys a key step takes, as the engine's window gives a key that types nothing (<c>UiHostInput</c>'s named
    /// keys, the modifiers' own keys and the keypad's aside); any other key is one character, its value as typed.
    /// </summary>
    public static IReadOnlyList<string> NamedKeys { get; } =
    [
        "Escape", "Enter", "Tab", "Backspace", "Insert", "Delete", "ArrowRight", "ArrowLeft", "ArrowDown", "ArrowUp",
        "PageUp", "PageDown", "Home", "End", "ContextMenu", .. Enumerable.Range(1, 25).Select(n => $"F{n}"),
    ];

    /// <summary>The modifiers' names before a key, joined by '+' ("Control+Shift+Tab"; "Ctrl" is Control).</summary>
    static readonly Dictionary<string, KeyModifiers> ModifierNames = new(StringComparer.Ordinal)
    {
        ["Control"] = KeyModifiers.Control, ["Ctrl"] = KeyModifiers.Control, ["Shift"] = KeyModifiers.Shift,
        ["Alt"] = KeyModifiers.Alt, ["Meta"] = KeyModifiers.Super,
    };

    /// <summary>
    /// A <c>--do</c> value: <c>click=&lt;selector&gt;</c> (a selector the page's <c>querySelector</c> takes), <c>type=&lt;text&gt;</c>
    /// (text: not empty), <c>key=&lt;keys&gt;</c> (modifiers then one key, joined by '+'; "+" itself is the last '+':
    /// "Shift++"); null and <paramref name="problem"/> for anything else.
    /// </summary>
    public static InputStep? Parse(string value, out string? problem)
    {
        problem = null;
        var equals = value.IndexOf('=');
        var (kind, text) = equals < 0 ? (value, "") : (value[..equals], value[(equals + 1)..]);
        switch (kind)
        {
            case "click" when equals > 0:
                if (Statventure.UI.Css.SelectorParser.ParseList(text) is null)
                    problem = $"--do click: '{text}' isn't a selector";
                return problem is null ? new InputStep(InputKind.Click, text) : null;
            case "type" when equals > 0:
                if (text.Length == 0)
                    problem = "--do type needs text";
                return problem is null ? new InputStep(InputKind.Type, text) : null;
            case "key" when equals > 0:
                return ParseKey(text, out problem);
            default:
                problem = $"--do needs click=<selector>, type=<text> or key=<keys>, not '{value}'";
                return null;
        }
    }

    static InputStep? ParseKey(string keys, out string? problem)
    {
        problem = null;
        // The key is what follows the last '+': '+' itself alone or after a '+' ("+", "Shift++").
        var at = keys == "+" ? 0 : keys.EndsWith("++", StringComparison.Ordinal) ? keys.Length - 1 : keys.LastIndexOf('+') + 1;
        var key = keys[at..];
        var modifiers = KeyModifiers.None;
        foreach (var name in at == 0 ? [] : keys[..(at - 1)].Split('+'))
        {
            if (!ModifierNames.TryGetValue(name, out var modifier))
            {
                problem = $"--do key: '{name}' in '{keys}' isn't Control, Shift, Alt or Meta";
                return null;
            }
            modifiers |= modifier;
        }
        var character = key.Length > 0 && System.Text.Rune.TryGetRuneAt(key, 0, out var rune) && rune.Utf16SequenceLength == key.Length;
        if (!character && !NamedKeys.Contains(key, StringComparer.Ordinal))
        {
            problem = $"--do key: '{key}' in '{keys}' is neither one character nor a key's name ({string.Join(", ", NamedKeys.Take(15))}, F1–F25)";
            return null;
        }
        return new InputStep(InputKind.Key, key, modifiers);
    }

    /// <summary>The step as the log says it: <c>click #maker-random</c>, <c>type "Ser Brannoc"</c>, <c>key Control+a</c>.</summary>
    public override string ToString() => Kind switch
    {
        InputKind.Click => $"click {Text}",
        InputKind.Type => $"type \"{Text.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"",
        _ => "key " + string.Concat(LoggedModifiers.Where(m => Modifiers.HasFlag(m.Value)).Select(m => m.Name + "+")) + Text,
    };

    static readonly (string Name, KeyModifiers Value)[] LoggedModifiers =
        [("Control", KeyModifiers.Control), ("Shift", KeyModifiers.Shift), ("Alt", KeyModifiers.Alt), ("Meta", KeyModifiers.Super)];
}
