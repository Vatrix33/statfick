using System.Runtime.CompilerServices;
using Statventure.Core;
using Statventure.Game.Mods;
using Statventure.Game.Settings;
using Statventure.Platform;

namespace Statventure.Game.Tests;

/// <summary>A folder of the test's own under the system's temporary folder, deleted afterwards (never the player's).</summary>
sealed class ScratchFolder : IDisposable
{
    public ScratchFolder() => Root = Directory.CreateTempSubdirectory("statventure-game-").FullName;

    public string Root { get; }

    public string this[string relative] => Path.Combine(Root, relative);

    public void Dispose()
    {
        try
        {
            Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}

/// <summary>
/// Tests that open a window run alone: GLFW is one for the process. (Those that read the log came here while a capture
/// swapped the process's <see cref="Log.Sink"/>; <see cref="LogCapture"/> no longer needs it.)
/// </summary>
[CollectionDefinition("Game log", DisableParallelization = true)]
public sealed class GameLogCollection;

/// <summary>The program's test helpers (GM1 step 2).</summary>
static class GameTesting
{
    /// <summary>
    /// A game as the program makes it (<see cref="StatFickGame.OptionsFor"/>, the mods' options), for a test: its per-user
    /// folder <paramref name="folder"/>, no log (so no splash), no sound, its window hidden.
    /// </summary>
    public static StatFickGame Game(string folder, GameOptions? options = null, IReadOnlyList<IGameScreen>? screens = null, Action<GameSettings>? settingsLoaded = null)
    {
        var snapshot = GameSettings.Peek(folder);
        var engine = StatFickGame.OptionsFor(snapshot, folder);
        engine = engine with { LogName = null, Audio = false, Window = engine.Window with { Visible = false } };
        var mods = new GameMods();
        return new StatFickGame(mods.ApplyTo(engine, snapshot), options ?? new GameOptions(), snapshot, mods, screens)
        {
            SettingsLoaded = settingsLoaded,
        };
    }

    /// <summary>
    /// The log lines written while <paramref name="action"/> runs, as "Level [Category] message": those written on its
    /// own flow (its thread, and the tasks and threads it starts), never another test's, so captures run side by side
    /// (<see cref="LogCapture"/>).
    /// </summary>
    public static List<string> CaptureLog(Action action) => LogCapture.Run(action);
}

/// <summary>
/// The game's tests' log captures (<see cref="GameTesting.CaptureLog"/>), safe side by side. <see cref="Log.Sink"/> and
/// <see cref="Log.Level"/> are one for the process: a capture that swapped them and put them back could take the sink of a
/// capture beside it, whose lines were lost (the catalogue's "forged" line, once in a full run, 2026-12-14). So one sink is
/// put there once, before any test (chained to the one before), and each capture is the <see cref="AsyncLocal{T}"/> value
/// of the flow running it, which the tasks and threads it starts take along: a line goes to the flow's capture and those
/// it was made inside. The level is set once, to the Info the captures need (the linked GPU fixture leaves it here:
/// <c>STATVENTURE_GAME_TESTS</c>).
/// </summary>
static class LogCapture
{
    /// <summary>A capture's lines, and the capture it was made inside.</summary>
    sealed class Capture(Capture? outer)
    {
        public Capture? Outer { get; } = outer;
        public List<string> Lines { get; } = [];
    }

    static readonly AsyncLocal<Capture?> Current = new();

    [ModuleInitializer]
    internal static void Install()
    {
        var before = Log.Sink;
        Log.Sink = (level, category, message) =>
        {
            before?.Invoke(level, category, message);
            for (var capture = Current.Value; capture is not null; capture = capture.Outer)
                lock (capture.Lines)
                    capture.Lines.Add($"{level} [{category}] {message}");
        };
        Log.Level = LogLevel.Info;
    }

    public static List<string> Run(Action action)
    {
        var outer = Current.Value;
        var capture = new Capture(outer);
        Current.Value = capture;
        try
        {
            action();
        }
        finally
        {
            Current.Value = outer;
        }
        lock (capture.Lines)
            return [.. capture.Lines];
    }
}

/// <summary>A window of the test's own: its state set by the test, what the game did to it recorded.</summary>
sealed class FakeWindow : IGameWindow
{
    public int Width { get; set; } = StatFickGame.FirstWidth;
    public int Height { get; set; } = StatFickGame.FirstHeight;
    public bool Maximized { get; set; }
    public bool Minimized { get; set; }
    public bool Fullscreen { get; set; }
    public List<string> Done { get; } = [];

    public void Maximize()
    {
        Maximized = true;
        Done.Add("maximize");
    }

    public void Restore()
    {
        Maximized = false;
        Done.Add("restore");
    }

    public string BringForward()
    {
        Done.Add("forward");
        return "brought forward (the test's window)";
    }
}

/// <summary>The volumes the game gave, each time.</summary>
sealed class FakeVolumes : IGameVolumes
{
    public List<(double Master, double Music, double Effects)> Applied { get; } = [];

    public void Apply(double master, double music, double effects) => Applied.Add((master, music, effects));
}

/// <summary>A screen of the test's own: records its attaching (and the parts it got), may register commands that record their runs.</summary>
sealed class RecordingScreen(string name, List<string> record, params string[] commands) : IGameScreen
{
    public GameParts? Parts { get; private set; }

    public void Attach(GameParts parts)
    {
        Parts = parts;
        record.Add($"attach {name}");
        foreach (var command in commands)
            parts.Ui.Commands.Register(command, argument => record.Add($"run {command}{(argument is null ? "" : " " + argument)}"));
    }
}
