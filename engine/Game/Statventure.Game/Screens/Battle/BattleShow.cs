using Statventure.Animation;
using Statventure.Game.Data.Battles;

namespace Statventure.Game.Screens.Battle;

/// <summary>
/// The show (GM5 step C4): the beats of what the rules reported, played one after another on a clock of its own
/// (<see cref="BeatTimes"/>, <see cref="StagePace"/>). It only tells what is to be seen now (<see cref="Cued"/>): the battle has
/// gone on long since, so what is left may at any moment be shown at once (<see cref="Skip"/>) or not at all
/// (<see cref="Clear"/>), also while a cue is told. Whoever waits for it hears <see cref="Rested"/> each time nothing is left.
/// </summary>
sealed class BattleShow(StagePace pace)
{
    readonly Queue<BattleBeat> _waiting = new();
    readonly List<Cue> _cues = [];
    BattleBeat? _beat;
    double _at, _over;
    int _next;

    /// <summary>Seconds: next to nothing, as the clips' ends are told by (<see cref="AnimationStrip.Epsilon"/>).</summary>
    const double Blink = AnimationStrip.Epsilon;

    /// <summary>When everything in a beat happens (the figures' clips say it, once they are read).</summary>
    public BeatTimes Times { get; set; } = new();

    /// <summary>How far from its foe a beat's fighter stands, px (a shot's flight).</summary>
    public Func<BattleBeat, double>? Distance { get; set; }

    /// <summary>How long a fighter that is raised takes to stand, seconds from when it is seen to be raised, were it raised now; none: it stands at once.</summary>
    public Func<string, double>? Rising { get; set; }

    /// <summary>
    /// How long a beat that is next must wait before it begins, seconds from now (GM5-195, GM5-197); none: it begins at once. Asked anew
    /// each time the show goes on, so whoever acts in it can make ready meanwhile: everything after the beat waits with it.
    /// </summary>
    public Func<BattleBeat, double>? Waits { get; set; }

    /// <summary>
    /// A moment of a beat has come; the last: whether it is skipped, so that only what stays is shown (the numbers, who fell)
    /// and nothing moves. The place for the effects (D1–D4) and the sounds (D5).
    /// </summary>
    public event Action<BattleBeat, Cue, bool>? Cued;

    /// <summary>Everything was shown, skipped or dropped.</summary>
    public event Action? Rested;

    /// <summary>Whether beats are left.</summary>
    public bool Busy { get; private set; }

    /// <summary>The beat that is played.</summary>
    public BattleBeat? Beat => _beat;

    public void Add(IEnumerable<BattleBeat> beats)
    {
        foreach (var beat in beats)
        {
            _waiting.Enqueue(beat);
            Busy = true;
        }
    }

    /// <summary>Whether <paramref name="fighter"/> joins the battle in a beat that hasn't begun.</summary>
    public bool Brings(string fighter) => _waiting.Any(beat => beat.Parts.Any(part => part.Events.Any(e => e is Summoned came && came.Fighter == fighter)));

    /// <summary>Goes on by <paramref name="seconds"/>: what is over in them hands the rest to the next.</summary>
    public void Advance(double seconds)
    {
        var whole = seconds * pace.Rate;
        var left = whole;
        while (true)
        {
            // Within this frame, then at that moment of it.
            if (_beat is null && _waiting.TryPeek(out var next) && Waits?.Invoke(next) is { } wait and > 0)
            {
                if (wait > whole + Blink)
                    return;
                left = Math.Min(left, Math.Max(0, whole - wait));
            }
            if (!Begun())
                break;
            var due = _next < _cues.Count ? _cues[_next].At : _over;
            if (_at + left < due)
            {
                _at += left;
                return;
            }
            left -= due - _at;
            _at = due;
            Step(skipped: false);
        }
        Rest();
    }

    /// <summary>Shows all that is left at once.</summary>
    public void Skip()
    {
        while (Begun())
            Step(skipped: true);
        Rest();
    }

    /// <summary>Drops all that is left: the page is hidden or the battle was left.</summary>
    public void Clear()
    {
        _waiting.Clear();
        _beat = null;
        Rest();
    }

    // The beat that is played, else the next one, from its beginning; nothing is left: false.
    bool Begun()
    {
        if (_beat is not null)
            return true;
        if (!_waiting.TryDequeue(out _beat))
            return false;
        (_at, _next) = (0, 0);
        _over = Times.Of(_beat, Distance?.Invoke(_beat) ?? 0, _cues);
        // What comes next waits for whoever gets up in this one.
        foreach (var cue in _cues.Where(cue => cue.Kind == CueKind.Shows))
            foreach (var rose in _beat.Parts[cue.Part].Events.OfType<RoseAgain>())
                _over = Math.Max(_over, cue.At + (Rising?.Invoke(rose.Fighter) ?? 0));
        return true;
    }

    // The next moment of the beat, or its end. (Told last: whoever hears it may skip or clear.)
    void Step(bool skipped)
    {
        if (_next < _cues.Count)
        {
            var cue = _cues[_next++];
            Cued?.Invoke(_beat!, cue, skipped);
        }
        else
            _beat = null;
    }

    void Rest()
    {
        if (!Busy)
            return;
        Busy = false;
        Rested?.Invoke();
    }
}
