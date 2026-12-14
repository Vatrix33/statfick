using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;
using Statventure.Core;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The game's tests' log captures side by side (<see cref="GameTesting.CaptureLog"/>, <see cref="LogCapture"/>): each
/// gets the lines of its own flow (its thread, the tasks and threads it starts) written while it runs, never another's,
/// and loses none; a capture made inside another gives the outer its lines too; the lines that pass Info. Not in a
/// collection: these captures run beside the other tests' as well.
/// </summary>
public class LogCaptureTests
{
    const string Category = "Log capture test";
    static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    static string Line(string level, string message) => $"{level} [{Category}] {message}";

    /// <summary>Waits for the other side at <paramref name="barrier"/>.</summary>
    static void Meet(Barrier barrier) => Assert.True(barrier.SignalAndWait(Patience), "the other side didn't come");

    /// <summary>Runs <paramref name="body"/> on a thread of its own, its exception kept in <paramref name="failures"/>.</summary>
    static Thread Start(Action body, ConcurrentQueue<Exception> failures)
    {
        var thread = new Thread(() =>
        {
            try
            {
                body();
            }
            catch (Exception exception)
            {
                failures.Enqueue(exception);
            }
        })
        {
            IsBackground = true,
        };
        thread.Start();
        return thread;
    }

    static void End(ConcurrentQueue<Exception> failures, params Thread[] threads)
    {
        foreach (var thread in threads)
            Assert.True(thread.Join(Patience * 3), "a side didn't end");
        if (failures.TryDequeue(out var failure))
            ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>A capture's own lines: on its thread, in a task it runs and on a thread it starts.</summary>
    static void Write(string who)
    {
        Log.Info(Category, $"{who}: on its thread");
        Task.Run(() => Log.Info(Category, $"{who}: in a task")).Wait();
        var thread = new Thread(() => Log.Warning(Category, $"{who}: on a thread it started"));
        thread.Start();
        thread.Join();
    }

    static List<string> Written(string who) =>
        [Line("Info", $"{who}: on its thread"), Line("Info", $"{who}: in a task"), Line("Warning", $"{who}: on a thread it started")];

    [Fact]
    public void TwoCapturesSideBySideGetTheirOwnLinesEachAndLoseNone()
    {
        // Both open before either writes; the first ends while the second still writes (a capture that swapped the
        // process's sink and put it back lost the second's line then, or gave each the other's lines).
        using var barrier = new Barrier(2);
        using var firstEnded = new ManualResetEventSlim();
        var failures = new ConcurrentQueue<Exception>();
        List<string>? first = null, second = null;
        var a = Start(() =>
        {
            first = GameTesting.CaptureLog(() =>
            {
                Meet(barrier);
                Write("first");
                Meet(barrier);
            });
            firstEnded.Set();
        }, failures);
        var b = Start(() =>
        {
            second = GameTesting.CaptureLog(() =>
            {
                Meet(barrier);
                Write("second");
                Meet(barrier);
                Assert.True(firstEnded.Wait(Patience), "the first capture didn't end");
                Log.Error(Category, "second: after the first ended");
            });
        }, failures);
        End(failures, a, b);
        Assert.Equal(Written("first"), first);
        Assert.Equal([.. Written("second"), Line("Error", "second: after the first ended")], second);
    }

    [Fact]
    public void ManyThreadsOfOneCaptureLoseNoLine()
    {
        const int Threads = 8, Lines = 2000;
        var failures = new ConcurrentQueue<Exception>();
        var log = GameTesting.CaptureLog(() =>
        {
            using var together = new Barrier(Threads);
            var threads = Enumerable.Range(0, Threads).Select(t => Start(() =>
            {
                Meet(together);
                for (var i = 0; i < Lines; i++)
                    Log.Info(Category, $"{t} {i}");
            }, failures)).ToArray();
            End(failures, threads);
        });
        Assert.Equal(Threads * Lines, log.Count);
        Assert.Equal(
            Enumerable.Range(0, Threads).SelectMany(t => Enumerable.Range(0, Lines).Select(i => Line("Info", $"{t} {i}"))).Order(StringComparer.Ordinal),
            log.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void AnotherFlowsLineIsInNoCaptureAndAnInnerCapturesLinesAreTheOutersToo()
    {
        // A thread started before the capture, outside it, writing while it runs; one the capture starts, writing after
        // the capture has ended (neither is the capture's line).
        using var go = new ManualResetEventSlim();
        using var written = new ManualResetEventSlim();
        using var ended = new ManualResetEventSlim();
        var failures = new ConcurrentQueue<Exception>();
        var other = Start(() =>
        {
            Assert.True(go.Wait(Patience), "the capture didn't start");
            Log.Info(Category, "another flow");
            written.Set();
        }, failures);
        Thread? late = null;
        List<string>? inner = null;
        var outer = GameTesting.CaptureLog(() =>
        {
            Log.Info(Category, "outer: before");
            go.Set();
            Assert.True(written.Wait(Patience), "the other flow didn't write");
            inner = GameTesting.CaptureLog(() => Log.Warning(Category, "inner"));
            Log.Debug(Category, "outer: below Info");
            Log.Error(Category, "outer: after");
            late = Start(() =>
            {
                Assert.True(ended.Wait(Patience), "the capture didn't end");
                Log.Info(Category, "a thread it started, after its end");
            }, failures);
        });
        ended.Set();
        End(failures, other, late!);
        Assert.Equal([Line("Warning", "inner")], inner);
        Assert.Equal([Line("Info", "outer: before"), Line("Warning", "inner"), Line("Error", "outer: after")], outer);
    }
}

/// <summary>
/// The captures' level beside the GPU tests: their fixture, made before the collection's first test, leaves the log at
/// Info in the game's tests (<c>STATVENTURE_GAME_TESTS</c>), where it lowered it to Warning for every capture after it.
/// </summary>
[Collection("GPU")]
public class LogCaptureGpuTests(GpuFixture gpu)
{
    [Fact]
    public void TheGpuFixtureLeavesTheCapturesTheirLevel()
    {
        Assert.NotNull(gpu.Device);
        Assert.Equal(["Info [Log capture test] beside the GPU tests"], GameTesting.CaptureLog(() => Log.Info("Log capture test", "beside the GPU tests")));
    }
}
