using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.World;
using Statventure.Game.Screens;
using Statventure.Game.Screens.Map;
using Statventure.Game.Session;
using Statventure.Platform;
using Statventure.Tests.Infrastructure;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The real clock (<see cref="WorldClock"/>) behind the map's window: that it fits there as it is, and what the window shows while the hero travels. Time passes
/// only by <see cref="Pass"/>. What the game itself puts behind the window is GM4 steps D1 and D2.
/// </summary>
sealed class ClockTravel(GameSession session, SheetContext context) : IMapTravel
{
    readonly WorldClock _clock = new(session.Continent!, () => false);

    // One planner for all the tests: it takes a while to make.
    static readonly Lazy<WorldRoutes> Planner = new(() => WorldRoutesOracleTests.Routes);

    /// <summary>What was asked for, in order.</summary>
    public List<string> Asked { get; } = [];

    SaveGame? Save => session.Current;
    public WorldState? World => Save is { } save ? _clock.Now(save) : null;
    public double ShownMinute => Save is { } save ? _clock.ShownMinute(save) : 0;
    public bool Travelling => _clock.Travel is not null;
    public WorldTrip? Trip => _clock.Trip;
    public double Shown => _clock.Shown;
    public bool Stands { get; set; }

    /// <summary>The ids of the hero's classes; null: none.</summary>
    public IReadOnlySet<string>? Classes { get; set; }
    public bool Works => true;
    public WorldTraveller Traveller => new(new TravelBonus(Carriage: World?.Carriage is { On: true }), Classes, World?.Entered.ToHashSet());
    public WorldRoutes Routes => Planner.Value;
    public event Action? Changed;
    public event Action<string>? Said;

    public void Tell(string text) => Said?.Invoke(text);
    public void Pass(double seconds) => Take(_clock.Pass(Save!, TimeSpan.FromSeconds(seconds)));

    void Take(WorldStep? step)
    {
        if (step is { SaveDue: true })
            session.Change(save => step.Into(save, context));
        Changed?.Invoke();
    }

    public void SetOut(WorldPoint to)
    {
        Asked.Add($"set out {to.X:0} {to.Y:0}");
        if (Routes.Plan(World!.Standing(), to, Traveller) is { } way)
            Take(_clock.SetOut(Save!, way));
        else
            Tell(MapTexts.NoWay(Traveller.Bonus.Carriage));
    }

    public void GoOn()
    {
        Asked.Add("go on");
        if (World is { Destination: not null } world && Routes.Along(world.Standing(), world.Route, Traveller) is { } way)
            Take(_clock.SetOut(Save!, way));
    }

    public void Stop()
    {
        Asked.Add("stop");
        Take(_clock.Stop(Save!));
    }

    public void Clear()
    {
        Asked.Add("clear");
        Take(_clock.Stop(Save!));
        session.Change(save => save with { World = save.World! with { Destination = null, Route = [] } });
    }

    public void ChangeSpeed(double speed)
    {
        Asked.Add($"speed {speed}");
        Take(_clock.ChangeSpeed(Save!, speed));
    }

    public void SwitchCarriage()
    {
        Asked.Add("carriage");
        session.Change(save => save with { World = save.World! with { Carriage = new() { On = !save.World!.Carriage!.On } } });
    }

    public void Board(WorldTrip trip)
    {
        Asked.Add($"board {trip.Kind} {trip.Place.Id}");
        _clock.Board(Save!, trip);
        Changed?.Invoke();
    }
}

/// <summary>A camera that records what it is asked.</summary>
sealed class TestCamera : IMapCamera
{
    public List<string> Asked { get; } = [];
    public double Scale { get; set; } = 1.065;
    public bool Following { get; set; } = true;
    public bool CanZoomIn { get; set; } = true;
    public bool CanZoomOut { get; set; } = true;
    public bool Moves { get; set; } = true;
    public event Action? Changed;

    public void Move(Action how)
    {
        how();
        Changed?.Invoke();
    }

    public void ZoomIn() => Move(() => Asked.Add("in"));
    public void ZoomOut() => Move(() => Asked.Add("out"));
    public void WholeMap() => Move(() => { Asked.Add("whole"); Following = false; });
    public void Follow() => Move(() => { Asked.Add("follow"); Following = true; });
    public void Pan(double x, double y) => Move(() => { Asked.Add($"pan {x} {y}"); Following = false; });
}

/// <summary>A view of the land that records what it is told.</summary>
sealed class TestView : IMapView
{
    public List<string> Told { get; } = [];
    public MapSight? Sight { get; private set; }
    public void Open(UiElement surface) => Told.Add($"open {surface.Tag}#{surface.Id}");
    public void Show(MapSight sight) => Told.Add($"show {(Sight = sight).Value.Minute}");
    public void Point(WorldCaravanTrip? trip) => Told.Add($"point {trip?.To}");
    public void Close() => Told.Add("close");
}

/// <summary>The map's window over the sheet of an open character, on a document of its own (or a fixture's), with the real clock behind it or, <c>still</c>, as the game has it now.</summary>
sealed class MapStage : IDisposable
{
    public static string WorldPack => Path.Combine(TestPaths.Packs, "world.pak");

    readonly bool _owned;
    readonly ActorSheet _hero;

    public MapStage(int width = 1440, int height = 960, bool still = false) : this(new GameUiHarness(width, height, extra: WorldPack), still) => _owned = true;

    public MapStage(GameUiHarness harness, bool still = false)
    {
        H = harness;
        S = new ScreensHarness(harness, data: true);
        Map = still ? new() : new() { Camera = Camera, View = View };
        if (!still)
            Map.Travel = Clock = new ClockTravel(S.Session, SheetHeroes.Context(harness));
        Map.Attach(S.Parts);
        SheetHeroes.OpenPlayed(S);
        _hero = S.Session.Current!.Hero;
    }

    /// <summary>As it was made, for the next test: the map closed, the hero as they were in Alderkeep at 08:00, nothing asked and nothing told.</summary>
    public MapStage Fresh()
    {
        if (Map.IsOpen)
            Map.Close();
        (Clock.Stands, Clock.Classes) = (false, null);
        Map.Weather = (_, _) => null;
        (Camera.Scale, Camera.Following, Camera.CanZoomIn, Camera.CanZoomOut, Camera.Moves) = (1.065, true, true, true, true);
        Hero(_ => _hero).At("alder-vale", "alderkeep", more: world => world with { TimeSpeed = 1, Carriage = null });
        Clock.Tell(MapTexts.Roads);
        H.Move(new(-5, -5));
        Clock.Asked.Clear();
        Camera.Asked.Clear();
        View.Told.Clear();
        H.Sounds.Clear();
        return this;
    }

    public GameUiHarness H { get; }
    public ScreensHarness S { get; }
    public MapScreen Map { get; }
    public TestCamera Camera { get; } = new();
    public TestView View { get; } = new();
    readonly ClockTravel? _clock;
    public ClockTravel Clock { get => _clock!; private init => _clock = value; }
    public Continent World => S.Session.Continent!;
    public WorldState Now => S.Session.Current!.World!;

    /// <summary>The hero put into a settlement, or at a point of a region, at a minute, with whatever else is different in their world.</summary>
    public MapStage At(string region, string? place = null, double x = 0, double y = 0, double minute = 480, Func<WorldState, WorldState>? more = null)
    {
        var there = World.Region(region);
        var local = place is null ? new WorldPoint(x, y) : there.Record.Places.Concat<object>(there.Record.Sites).Select(p => p is WorldPlace at ? (at.Id, at.At) : (((WorldSite)p).Id, ((WorldSite)p).At)).First(p => p.Id == place).At;
        S.Session.Change(save =>
        {
            var world = (save.World! with { Minute = minute, Destination = null, Route = [], Caravans = [], Entered = [] }).At(World, there.ToContinent(local));
            return save with { World = more?.Invoke(world) ?? world };
        });
        return this;
    }

    public MapStage Hero(Func<ActorSheet, ActorSheet> change)
    {
        S.Session.Change(save => save with { Hero = change(save.Hero) });
        return this;
    }

    /// <summary>Opens the window as the game does.</summary>
    public MapStage Open()
    {
        H.Ui.Commands.Run(MapScreen.OpenCommand);
        H.Frame();
        return this;
    }

    public UiElement Q(string selector) => H.Q(selector);
    public string Says(string id) => Q("#" + id).TextContent;
    public MapStage Press(string id)
    {
        H.Click(Q("#" + id));
        return this;
    }

    /// <summary>The middle of an element of the window.</summary>
    public Vector2 Middle(string selector) => H.Middle(Q(selector));

    /// <summary>A key pressed and released; whether the window took it.</summary>
    public bool Key(string key, string code, KeyModifiers modifiers = KeyModifiers.None) => !H.Key(key, code, modifiers);

    public void Dispose()
    {
        if (_owned)
            H.Dispose();
    }
}

/// <summary>One stage for a class of tests: making the world takes a second or two.</summary>
public sealed class MapStageOfAClass : IDisposable
{
    internal MapStage Stage { get; } = new();
    public void Dispose() => Stage.Dispose();
}
