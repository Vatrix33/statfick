using Statventure.Game.Data.Battles;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>
/// The stage's log (GM5 step C3; Docs/Game/Combat.md, "How it works"; the old one in <c>battle-stage.js</c> 278–321 and 419–429):
/// new lines over the stage, which fade; and all of the battle's, which open under the pointer or the focus and stay open by the pin. The
/// sentences are <see cref="BattleStory"/>'s, the looks <c>game.css</c>'s.
/// <para>It follows what is shown, not the rules, which are ahead: <see cref="Take"/> gets what the rules reported and
/// makes its lines, while the battle is as they left it; a line comes once its event is shown (<see cref="Show"/>, <see cref="ShowAll"/>).
/// While the page is hidden nothing is shown, so the lines go to the history at once, without a toast (GM5-51).</para>
/// </summary>
sealed class BattleLog
{
    /// <summary>The most lines the history holds, and the most toasts at a time, as the old log.</summary>
    internal const int MostLines = BattlePage.MostLines, MostToasts = 4;

    /// <summary>When a toast goes that didn't fade (no animations), milliseconds.</summary>
    internal const double ToastTime = 9000;

    /// <summary>The history stays at its end while it is at most this far from it, pixels.</summary>
    const float NearEnd = 24;

    // The old page's (index.html 579–587): between the fighters and the turn list, and what is read out at the stage's end.
    const string Panel = """
        <section class="battle-log" id="battle-log" aria-label="Battle log">
          <button class="battle-log-pin" id="battle-log-pin" type="button" aria-expanded="false" aria-controls="battle-log-history" title="Show the battle log"><span aria-hidden="true">☰</span><span class="sr-only">Battle log</span></button>
          <ol class="battle-log-toasts" id="battle-log-toasts" aria-hidden="true"></ol>
          <ol class="battle-log-history" id="battle-log-history" tabindex="0" aria-label="Battle log history"></ol>
        </section>
        """;
    const string Announcer = """<p class="sr-only" id="battle-announcer" role="status" aria-live="polite"></p>""";

    readonly UiDocument _document;
    readonly Func<bool> _showing;
    readonly UiElement _log, _pin, _toasts, _history, _announcer;
    // What the rules reported and nobody has been shown yet, with its line if it has one.
    readonly Queue<(BattleEvent Event, StoryLine? Line)> _waiting = [];
    // The history's lines.
    readonly List<LogLine> _lines = [];
    bool _historyShows;

    /// <param name="stage">The battle's stage, whose log it is.</param>
    /// <param name="showing">Whether the battle's page shows.</param>
    public BattleLog(UiDocument document, UiElement stage, Func<bool> showing)
    {
        (_document, _showing) = (document, showing);
        stage.InsertBefore(_log = Markup.Element(Panel), stage.ElementChildren.First(element => element.HasClass("battle-turns")));
        stage.Append(_announcer = Markup.Element(Announcer));
        UiElement Part(string id) => _log.Descendants().First(element => element.Id == id);
        (_pin, _toasts, _history) = (Part("battle-log-pin"), Part("battle-log-toasts"), Part("battle-log-history"));

        _pin.AddEventListener("click", _ =>
        {
            _log.ToggleClass("is-pinned");
            Open(Pinned);
        });
        _log.AddEventListener("pointerenter", _ => Open(true));
        // A click leaves the focus on the pin too; only the keyboard's holds the log open.
        _log.AddEventListener("pointerleave", _ => Open(Pinned || _document.FocusedElement is { FocusVisible: true } focused && (focused == _pin || focused == _history)));
        _log.AddEventListener("focusin", _ => Open(true));
        // (From the pin to the lines it is opened again by their focus.)
        _log.AddEventListener("focusout", _ => Open(Pinned));
        // Opened, or back with the page while it is pinned: at its end.
        new UiResizeObserver(document, _ =>
        {
            var shows = _history.ClientHeight > 0;
            if (shows && !_historyShows)
                ToEnd();
            _historyShows = shows;
        }).Observe(_history);
    }

    bool Pinned => _log.HasClass("is-pinned");

    void Open(bool open)
    {
        _log.ToggleClass("is-open", open);
        _pin.SetAttribute("aria-expanded", open ? "true" : "false");
    }

    void ToEnd()
    {
        // The end with the lines that just came.
        _document.UpdateLayout();
        _document.ScrollTo(_history, _document.MaxScroll(_history), ScrollMode.Instant);
    }

    /// <summary>All that was told of the battle, what still waits to be shown too: the last lines, for a save.</summary>
    public IReadOnlyList<LogLine> Lines => [.. _lines.Concat(_waiting.Select(waiting => waiting.Line).OfType<StoryLine>().Select(line => new LogLine(line.Kind, line.Text))).TakeLast(BattlePage.MostSavedLines)];

    /// <summary>What was told before the battle was opened again: in the history, without a toast.</summary>
    public void Fill(IReadOnlyList<LogLine> lines)
    {
        foreach (var line in lines)
            Append(line);
    }

    /// <summary>What the rules reported of <paramref name="battle"/>: its lines wait until their events are shown.</summary>
    public void Take(Battle battle, IReadOnlyList<BattleEvent> events)
    {
        var lines = new Queue<StoryLine>(BattleStory.Tell(battle, events));
        foreach (var one in events)
            _waiting.Enqueue((one, lines.TryPeek(out var next) && ReferenceEquals(next.With, one) ? lines.Dequeue() : null));
        if (!_showing())
            ShowAll();
    }

    /// <summary>These events are shown now: their lines come, and those of everything that was reported before them.</summary>
    public void Show(IReadOnlyList<BattleEvent> events)
    {
        // Two events may be equal and still be two.
        var last = events.LastOrDefault(one => _waiting.Any(waiting => ReferenceEquals(waiting.Event, one)));
        var lines = new List<StoryLine>();
        while (last is not null)
        {
            var (shown, line) = _waiting.Dequeue();
            if (line is { } told)
                lines.Add(told);
            if (ReferenceEquals(shown, last))
                break;
        }
        Add(lines);
    }

    /// <summary>Whatever was reported is shown, or will never be: every line that waits comes.</summary>
    public void ShowAll()
    {
        var lines = _waiting.Select(waiting => waiting.Line).OfType<StoryLine>().ToList();
        _waiting.Clear();
        Add(lines);
    }

    /// <summary>The page is hidden: the toasts go with it, and what waited is in the history when it comes back.</summary>
    public void Hide()
    {
        ShowAll();
        ClearToasts();
        _announcer.TextContent = "";
    }

    /// <summary>Another battle, or none: nothing of the last one stays. A pinned log stays open.</summary>
    public void Clear()
    {
        _waiting.Clear();
        _lines.Clear();
        foreach (var line in _history.ElementChildren.ToList())
            line.Remove();
        ClearToasts();
        _announcer.TextContent = "";
    }

    void ClearToasts()
    {
        foreach (var toast in _toasts.ElementChildren.ToList())
            toast.Remove();
    }

    void Append(LogLine line)
    {
        _lines.Add(line);
        _history.Append(Line("li", line));
    }

    void Add(List<StoryLine> told)
    {
        if (told.Count == 0)
            return;
        var atEnd = AtEnd;
        List<LogLine> lines = [.. told.Select(line => new LogLine(line.Kind, line.Text))];
        foreach (var line in lines)
            Append(line);
        // The oldest go; whoever reads further up keeps their place.
        if (_history.ElementChildren.Count() - MostLines is > 0 and var over)
        {
            var (newest, top) = (_history.ElementChildren.Last(), _history.ScrollTop);
            float Place() => newest.GetBoundingClientRect().Y + _history.ScrollTop;
            var before = atEnd ? 0 : Place();
            _lines.RemoveRange(0, over);
            foreach (var old in _history.ElementChildren.Take(over).ToList())
                old.Remove();
            if (!atEnd)
                _document.ScrollTo(_history, new(0, top - (before - Place())), ScrollMode.Instant);
        }
        if (_historyShows && atEnd)
            ToEnd();
        if (!_showing())
            return;
        foreach (var line in lines.TakeLast(MostToasts))
            Toast(line);
        while (_toasts.ElementChildren.Count() > MostToasts)
            _toasts.ElementChildren.First().Remove();
        // All at once: each alone would take the last one's place before it is read out.
        _announcer.TextContent = string.Join(" ", lines.Select(line => line.Text));
    }

    // Closed, it opens at its end anyway.
    bool AtEnd => !_historyShows || _document.MaxScroll(_history).Y - _history.ScrollTop < NearEnd;

    void Toast(LogLine line)
    {
        var toast = Line("li", line);
        toast.AddClass("battle-toast");
        // Faded.
        toast.AddEventListener("animationend", _ => toast.Remove());
        _document.SetTimeout(toast.Remove, ToastTime);
        _toasts.Append(toast);
    }

    static UiElement Line(string tag, LogLine line)
    {
        var element = new UiElement(tag) { TextContent = line.Text };
        element.AddClass("log-" + line.Kind.ToString().ToLowerInvariant());
        return element;
    }
}
