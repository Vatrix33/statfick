using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Saves;

namespace Statventure.Game.Data.World;

/// <summary>What the clock tells the rest of the game, in the order it is told.</summary>
public enum WorldEventKind : byte
{
    /// <summary>One or more days have begun.</summary>
    DayChanged,

    /// <summary>One or more full hours were struck.</summary>
    HourPassed,

    /// <summary>New goods have come to the shops, once or more often.</summary>
    StockWindow,

    /// <summary>The hero is in another region.</summary>
    RegionEntered,
}

/// <summary>Something passing time brought (<see cref="WorldStep.Events"/>).</summary>
/// <param name="Kind">What.</param>
/// <param name="Count">How many days, hours or windows: a trip takes many at once.</param>
/// <param name="Region">The id of the region entered; null for the others.</param>
public readonly record struct WorldEvent(WorldEventKind Kind, double Count = 1, string? Region = null);

/// <summary>What the clock made of the world (<see cref="WorldClock"/>).</summary>
/// <param name="World">The world as it is now: what the map shows. While the hero travels it is ahead of the save.</param>
/// <param name="SaveDue">Whether it is to be saved now, by <see cref="Into"/> in one change; the events are told after that.</param>
/// <param name="Events">What has happened since the save; there are none without a save due.</param>
/// <param name="Arrived">Whether a journey or a trip has just ended at its destination.</param>
/// <param name="Fare">What is paid with it, in silver.</param>
public sealed record WorldStep(WorldState World, bool SaveDue, IReadOnlyList<WorldEvent> Events, bool Arrived = false, double Fare = 0)
{
    /// <summary>The save with the step in it: the world, the fare paid, and what the hours since the save gave the hero back.</summary>
    /// <param name="save">The save the clock was asked with.</param>
    /// <param name="context">What the hero's sheet is reckoned with.</param>
    /// <exception cref="InvalidOperationException">It is another save, whose hero can't pay the fare.</exception>
    public SaveGame Into(SaveGame save, SheetContext context)
    {
        var purse = ShopRules.Spend(save.Hero.Purse, Fare) ?? throw new InvalidOperationException("the hero can't pay the fare");
        return save with { World = World, Hero = WorldRecovery.After(Fare > 0 ? save.Hero with { Purse = purse } : save.Hero, context, WorldTime.HoursBetween(save.World!.Minute, World.Minute)) };
    }
}

/// <summary>
/// The rules of the running clock (GM4 step C1; the old <c>tick</c>, <c>advanceAmbientTime</c>, <c>voyageStep</c> and <c>finishVoyage</c>): what real
/// time makes of the open character's world. It holds the journey or the trip under way and nothing else; the save is given to it each time, and
/// it changes nothing itself. It is driven by hand and never looks at a real clock.
/// <para>Time is given to it up to now (<see cref="Pass"/>) before anything is asked of it, so no time counts at a wrong rate.</para>
/// </summary>
/// <param name="continent">The continent.</param>
/// <param name="stands">Whether time stands still now: in a battle, and while the game's window is hidden.</param>
/// <param name="stockWindow">How long the shops' goods last, in minutes.</param>
public sealed class WorldClock(Continent continent, Func<bool> stands, double stockWindow = WorldTime.StockWindow)
{
    /// <summary>The most real time one step of a journey counts: a longer hitch of the game takes the hero no farther.</summary>
    public static readonly TimeSpan LongestStep = TimeSpan.FromSeconds(0.2);

    /// <summary>How often a journey is saved, in real time.</summary>
    public static readonly TimeSpan SaveEvery = TimeSpan.FromSeconds(0.7);

    WorldTravel? _travel;
    IReadOnlySet<string>? _passenger;
    Real _idle = new(false), _going = new(true);
    TimeSpan _shown, _unsaved;

    /// <summary>The journey under way; null while the hero stands still, one they have paused included.</summary>
    public WorldTravel? Travel => _travel;

    /// <summary>The trip whose picture is being shown; null: none. Meanwhile it can only be skipped, by <see cref="Stop"/> (GM4-28).</summary>
    public WorldTrip? Trip { get; private set; }

    /// <summary>How much of the trip's picture has been shown, from 0 to 1.</summary>
    public double Shown => Trip is { } trip ? Math.Min(1, _shown.TotalSeconds / trip.Seconds) : 0;

    /// <summary>Whether the hero is on the way or on a trip, and so can't trade, rest or be changed.</summary>
    public bool Busy => _travel != null || Trip != null;

    /// <summary>The world as it is now, ahead of the save while the hero travels.</summary>
    public WorldState Now(SaveGame save) => _travel?.World ?? save.World!;

    /// <summary>The minute the map's clock shows: during a trip it runs on with the picture, though the world's stands still until its end.</summary>
    public double ShownMinute(SaveGame save) => Now(save).Minute + (Trip?.Minutes ?? 0) * Shown;

    /// <summary>
    /// Lets real time pass. On a journey the hero goes on, at most <see cref="LongestStep"/> at once, and it is saved every <see cref="SaveEvery"/>, when
    /// something happens and on arrival; on a trip the picture goes on, up to its end; else whole minutes pass, each saved. In a battle, in a hidden
    /// window and with no HP left a journey stops.
    /// </summary>
    /// <param name="save">The open character's save.</param>
    /// <param name="real">The real time since the last call.</param>
    public WorldStep Pass(SaveGame save, TimeSpan real)
    {
        real = real > TimeSpan.Zero ? real : TimeSpan.Zero;
        if (Trip is { } trip)
        {
            _shown += real;
            return _shown.TotalSeconds >= trip.Seconds ? Stop(save) : Still(save);
        }
        if (_travel != null && (stands() || save.Hero.Hp <= 0))
            return Stop(save);
        if (_travel is { } travel)
        {
            _going.Add(real < LongestStep ? real : LongestStep);
            _unsaved += real;
            var entered = travel.GoTo(_going.Minutes(travel.World.TimeSpeed));
            if (travel.Arrived)
                _travel = null;
            return Step(save, travel.World, entered, due: travel.Arrived || _unsaved >= SaveEvery, travel.Arrived);
        }
        if (stands())
            _idle = new(false);
        else
            _idle.Add(real);
        var minutes = _idle.Take(save.World!.TimeSpeed);
        return minutes > 0 ? Step(save, save.World with { Minute = Math.Min(WorldState.LastMinute, save.World.Minute + minutes) }, [], due: true) : Still(save);
    }

    /// <summary>
    /// The hero sets out, goes on with a paused journey, or takes another way from where they are; null where they can't: during a trip, in a battle, with no
    /// HP left.
    /// </summary>
    /// <param name="save">The open character's save.</param>
    /// <param name="way">The way, from where they stand <see cref="Now"/>.</param>
    /// <param name="classes">The ids of the hero's classes; null: none.</param>
    /// <param name="slowdown">The weather's slowdown; null: none.</param>
    /// <param name="steered">The hero follows the held mouse: the many ways it takes aren't each saved, only the journey as any.</param>
    public WorldStep? SetOut(SaveGame save, WorldRoute way, IReadOnlySet<string>? classes = null, WorldSlowdown? slowdown = null, bool steered = false)
    {
        if (Trip != null || stands() || save.Hero.Hp <= 0)
            return null;
        var travel = new WorldTravel(continent, Now(save), way, classes, slowdown);
        (_travel, _going, _idle) = (travel.Arrived ? null : travel, new(true), new(false));
        return Step(save, travel.World, [], due: !steered || travel.Arrived, travel.Arrived);
    }

    /// <summary>
    /// The hero takes a boat or a caravan; false where they can't: on the way, during a trip, in a battle, with no HP left or without the fare. Nothing
    /// changes yet: that is <see cref="Stop"/>'s, at the picture's end.
    /// </summary>
    public bool Board(SaveGame save, WorldTrip trip, IReadOnlySet<string>? classes = null)
    {
        if (Busy || stands() || save.Hero.Hp <= 0 || ShopRules.Spend(save.Hero.Purse, trip.Fare) == null)
            return false;
        (Trip, _passenger, _shown, _idle) = (trip, classes, default, new(false));
        return true;
    }

    /// <summary>
    /// Ends what is under way, at once: a trip is made (skipped, or the picture is over), a journey pauses where the hero is and can be taken up
    /// again. Asked too before the map is closed, the character left or the game ended (GM4-28: a trip is then made and paid for).
    /// </summary>
    public WorldStep Stop(SaveGame save)
    {
        if (Trip is { } trip)
        {
            Trip = null;
            if (ShopRules.Spend(save.Hero.Purse, trip.Fare) == null)
                return Still(save);
            var made = trip.Made(continent, save.World!, _passenger);
            return Step(save, made, made.Region == save.World!.Region ? [] : [made.Region], due: true, arrived: true, trip.Fare);
        }
        if (_travel is not { } travel)
            return Still(save);
        _travel = null;
        return Step(save, travel.World, [], due: true);
    }

    /// <summary>
    /// Changes how fast time runs; null where it can't: a speed there isn't, the same one, during a trip and in a battle. The part of a minute that has
    /// passed is kept, so changing it gains and loses nothing.
    /// </summary>
    public WorldStep? ChangeSpeed(SaveGame save, double speed)
    {
        var now = Now(save);
        if (!WorldState.TimeSpeeds.Contains(speed) || now.TimeSpeed == speed || Trip != null || stands())
            return null;
        _idle.Turn(now.TimeSpeed);
        _going.Turn(now.TimeSpeed);
        _travel?.Run(speed);
        return Step(save, now with { TimeSpeed = speed }, [], due: true);
    }

    static WorldStep Still(SaveGame save) => new(save.World!, false, []);

    WorldStep Step(SaveGame save, WorldState world, IReadOnlyList<string> entered, bool due, bool arrived = false, double fare = 0)
    {
        List<WorldEvent> events = [];
        void Tell(WorldEventKind kind, double count)
        {
            if (count > 0)
                events.Add(new(kind, count));
        }
        double from = save.World!.Minute, until = world.Minute;
        Tell(WorldEventKind.DayChanged, WorldTime.DaysBetween(from, until));
        Tell(WorldEventKind.HourPassed, WorldTime.HoursBetween(from, until));
        Tell(WorldEventKind.StockWindow, WorldTime.StockWindowsBetween(from, until, stockWindow));
        events.AddRange(entered.Select(region => new WorldEvent(WorldEventKind.RegionEntered, Region: region)));
        due |= events.Count > 0;
        if (due)
            _unsaved = default;
        return new(world, due, events, arrived, fare);
    }

    // The game's minutes made of real time: worked out from all of it since the speed last changed, never added up step by step, so that steps
    // of any size give the same to the last bit.
    struct Real(bool travelling)
    {
        TimeSpan _real;
        double _before;

        public void Add(TimeSpan real) => _real += real;
        public readonly double Minutes(double speed) => _before + WorldTime.MinutesIn(_real.TotalSeconds, speed, travelling);
        public void Turn(double speed) => (_before, _real) = (Minutes(speed), default);

        // The whole minutes there are, taken out.
        public double Take(double speed)
        {
            var whole = Math.Floor(Minutes(speed));
            _before -= whole;
            return whole;
        }
    }
}
