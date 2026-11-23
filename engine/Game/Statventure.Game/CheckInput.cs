using System.Numerics;
using System.Text;
using Statventure.Core;
using Statventure.Platform;
using Statventure.UI.Dom;

namespace Statventure.Game;

/// <summary>
/// The check option <c>--do</c> (the manager's GM2-P48, 2026-11-23; <see cref="GameOptions.Do"/>): steps of input given to
/// the game's page as a mouse and a keyboard give it, through the document's own input (<see cref="UiInput"/>'s pointer and
/// key events, the path the window's input takes), so a check can make a hero in the packaged game as a player does (GM2
/// step 13's flow in <c>end-to-end.sh</c>). The steps run in the order given, after <c>--run</c>'s commands, at most one a
/// frame (<see cref="Update"/>, before the page's own update, which then runs what the step set off), each logged as it is
/// given (<c>[Game] --do click #maker-random</c>).
/// <list type="bullet">
/// <item><b>click</b>: the main button pressed and let go at the middle of the first element the selector finds, as a real
/// pointer clicks (moved there first), once the element is there, laid out, visible, enabled, its middle in the window
/// and the element (or something inside it) what the pointer finds there: a covered element isn't clicked through its
/// cover. It waits for that up to <see cref="Wait"/> seconds of the game's clock.</item>
/// <item><b>type</b>: each character of the text a key of its own, to whatever has the focus, as the window gives text
/// that came without a key (an input method's): what the field refuses, it refuses.</item>
/// <item><b>key</b>: the key pressed and let go with its modifiers, its value the step's and its code its place on a US
/// keyboard, as the window gives a key.</item>
/// </list>
/// A step that can't be done (a click whose element isn't ready when the wait runs out) is logged as a refused
/// <c>--run</c> command is (Info, "nothing done") and doesn't change the run's exit code; unlike <c>--run</c>'s commands,
/// which don't depend on each other, the steps after it aren't given (each logged "not done"): every step acts on the page
/// the ones before it left, so a click or text given to a page that didn't do what it should would land elsewhere. When
/// the steps are over (<see cref="Over"/>), <c>--capture</c> counts its frames from then.
/// </summary>
public sealed class CheckInput(IReadOnlyList<InputStep> steps)
{
    /// <summary>How long a click waits for its element to be ready, in seconds of the game's clock.</summary>
    public const double Wait = 15;

    readonly IReadOnlyList<InputStep> _steps = steps;
    int _next;
    double? _since;

    /// <summary>Whether every step is given or left (none: from the start).</summary>
    public bool Over => _next >= _steps.Count;

    /// <summary>The frame the last step was given or left at (null while steps remain; 0 with none).</summary>
    public long? OverAt { get; private set; } = steps.Count == 0 ? 0 : null;

    /// <summary>The steps given so far.</summary>
    public int Given { get; private set; }

    /// <summary>One frame of the steps: the next one given if it can be now, at <paramref name="now"/> (seconds) and <paramref name="frame"/>.</summary>
    public void Update(UiDocument document, double now, long frame)
    {
        if (Over)
            return;
        var step = _steps[_next];
        if (step.Kind == InputKind.Click)
        {
            _since ??= now;
            var problem = Target(document, step.Text, out var point);
            if (problem is not null)
            {
                if (now - _since < Wait)
                    return;
                Log.Info("Game", $"--do {step}: {problem} after {Wait:0} s, nothing done");
                for (var i = _next + 1; i < _steps.Count; i++)
                    Log.Info("Game", $"--do {_steps[i]}: not done (a step before it wasn't)");
                _next = _steps.Count;
                OverAt = frame;
                return;
            }
            Log.Info("Game", $"--do {step}");
            document.Input.PointerMove(point);
            document.Input.PointerDown(point, MouseButton.Left);
            document.Input.PointerUp(point, MouseButton.Left);
        }
        else if (step.Kind == InputKind.Type)
        {
            Log.Info("Game", $"--do {step}");
            foreach (var rune in step.Text.EnumerateRunes())
            {
                var character = rune.ToString();
                document.Input.KeyDown(character, "");
                document.Input.KeyUp(character, "");
            }
        }
        else
        {
            Log.Info("Game", $"--do {step}");
            var code = CodeOf(step.Text);
            document.Input.KeyDown(step.Text, code, step.Modifiers);
            document.Input.KeyUp(step.Text, code, step.Modifiers);
        }
        Given++;
        _since = null;
        if (++_next == _steps.Count)
            OverAt = frame;
    }

    /// <summary>
    /// Why the element <paramref name="selector"/> finds can't be clicked now (null when it can), and where its middle is
    /// in the window's units: it must be there, laid out, visible, enabled, its middle in the window, and the element (or
    /// something inside it) what the page finds at its middle.
    /// </summary>
    internal static string? Target(UiDocument document, string selector, out Vector2 point)
    {
        point = default;
        document.UpdateLayout();
        if (document.QuerySelector(selector) is not { } element)
            return "nothing matches it";
        var box = element.GetBoundingClientRect();
        if (box.Width <= 0 || box.Height <= 0)
            return "it isn't laid out";
        if (element.GetComputedStyle()?.Visibility != Statventure.UI.Style.Visibility.Visible)
            return "it isn't visible";
        if (element.IsDisabled)
            return "it is disabled";
        // The middle in CSS px; the pointer's place in the window's units (CSS px times the page's zoom, as UiInput takes
        // it); the page found there as the pointer finds it (the layout's units: the window's times the device scale).
        var middle = new Vector2(box.X + box.Width / 2, box.Y + box.Height / 2);
        var at = middle * document.PageZoom;
        if (document.HitTest(at * document.DeviceScale) is not { } hit)
            return "its middle is outside the window";
        if (hit.Element != element && !hit.Element.IsDescendantOf(element))
            return $"{Name(hit.Element)} is over its middle";
        point = at;
        return null;
    }

    /// <summary>An element as the log names it: its tag, its id and its classes ("div#races-screen.races-screen").</summary>
    static string Name(UiElement element) =>
        element.Tag + (element.Id is { Length: > 0 } id ? "#" + id : "") + string.Concat(element.ClassName.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(c => "." + c));

    /// <summary>
    /// A key's DOM code, its place on a US keyboard, as the window gives it (<c>UiHostInput</c>): a named key's own name, a
    /// letter "KeyA", a digit "Digit1", the space "Space", the punctuation keys' names (a shifted character its key's);
    /// "" for a character no US key types.
    /// </summary>
    public static string CodeOf(string key)
    {
        if (InputStep.NamedKeys.Contains(key, StringComparer.Ordinal))
            return key;
        if (key.Length != 1)
            return "";
        var c = key[0];
        if (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z')
            return "Key" + char.ToUpperInvariant(c);
        if (c is >= '0' and <= '9')
            return "Digit" + c;
        return c switch
        {
            ' ' => "Space",
            '!' => "Digit1", '@' => "Digit2", '#' => "Digit3", '$' => "Digit4", '%' => "Digit5",
            '^' => "Digit6", '&' => "Digit7", '*' => "Digit8", '(' => "Digit9", ')' => "Digit0",
            '\'' or '"' => "Quote", ',' or '<' => "Comma", '-' or '_' => "Minus", '.' or '>' => "Period", '/' or '?' => "Slash",
            ';' or ':' => "Semicolon", '=' or '+' => "Equal", '[' or '{' => "BracketLeft", '\\' or '|' => "Backslash",
            ']' or '}' => "BracketRight", '`' or '~' => "Backquote",
            _ => "",
        };
    }
}
