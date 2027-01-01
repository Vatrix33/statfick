using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Saves;
using Statventure.Game.Data.World;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The running clock's rules (GM4 step C1; Docs/Game/World.md, "How it works", C1), driven by hand: what real time makes of the world while the
/// hero stands, travels and is on a trip, what stops it, what it tells and when it saves.
/// </summary>
public class WorldClockTests
{
    static Continent World => ContinentOracleTests.World;
    static WorldRoutes Routes => WorldRoutesOracleTests.Routes;
    static readonly Lazy<IReadOnlyDictionary<string, WorldPoint>> Places = new(() => WorldRoutesOracleTests.Places(World));
    static TimeSpan Ms(double milliseconds) => TimeSpan.FromMilliseconds(milliseconds);

    /// <summary>The open character with their clock, as the game holds them: each step that is due saved, and only then told.</summary>
    sealed class Game
    {
        public SaveGame Save;
        public bool Stands;
        public readonly WorldClock Clock;
        public readonly List<string> Told = [];
        public int Saves;

        public Game(string place = "alderkeep", double minute = 480, double speed = 1, int hp = 5, int gold = 5, double window = WorldTime.StockWindow)
        {
            Save = new() { Name = "Hal", Hero = new() { Hp = hp, Mana = 3, Purse = new() { Gold = gold } }, World = new WorldState { Minute = minute, TimeSpeed = speed }.At(World, Places.Value[place]) };
            Clock = new(World, () => Stands, window);
        }

        public WorldState Now => Clock.Now(Save);

        public WorldStep Take(WorldStep? step)
        {
            Assert.NotNull(step);
            Assert.True(step.SaveDue || step.Events.Count == 0, "told without a save");
            if (!step.SaveDue)
                return step;
            Save = step.Into(Save, SheetContext.Plain);
            Assert.Empty(RecordChecks.Check(Save));
            Saves++;
            Told.AddRange(step.Events.Select(e => e.Region ?? $"{e.Kind} {e.Count}"));
            return step;
        }

        public WorldStep Pass(double milliseconds) => Take(Clock.Pass(Save, Ms(milliseconds)));
        public void Pass(int times, double milliseconds)
        {
            for (var i = 0; i < times; i++)
                Pass(milliseconds);
        }

        /// <summary>On to the journey's end, in steps of so many milliseconds.</summary>
        public void Arrive(double milliseconds, Action<WorldStep>? each = null)
        {
            for (var steps = 0; Clock.Travel != null; steps++)
            {
                Assert.True(steps < 100_000, "the journey never ends");
                var step = Pass(milliseconds);
                each?.Invoke(step);
            }
        }

        public WorldStep GoTo(string place) => Take(Clock.SetOut(Save, Routes.Plan(Now.Standing(), Places.Value[place])!));
        public bool Sail() => Clock.Board(Save, WorldTrip.ByBoat(World, Save.World!)!);
    }

    // ---------------- Standing ----------------

    /// <summary>A minute in two seconds at the regular speed, in whole minutes, each saved; the same however the time is cut.</summary>
    [Theory]
    [InlineData(0.5, 4000)]
    [InlineData(1, 2000)]
    [InlineData(1.5, 4000 / 3.0)]
    [InlineData(2, 1000)]
    public void StandingAMinutePassesInTwoSeconds(double speed, double each)
    {
        foreach (var part in new[] { 7, 16.7, 250, 400 })
        {
            var game = new Game(speed: speed);
            var (passed, saves) = (0.0, 0);
            while (passed < 20_000)
            {
                var step = game.Pass(part);
                passed += part;
                var minutes = Math.Floor(passed / each + 1e-9);
                Assert.Equal((passed, 480 + minutes), (passed, game.Now.Minute));
                Assert.Equal(game.Saves > saves, step.SaveDue);
                Assert.Same(game.Save.World, game.Now);
                saves = game.Saves;
            }
            Assert.Equal(game.Now.Minute - 480, saves);
        }
        // After a long hitch of the game all of it counts, in one save.
        var late = new Game(speed: speed);
        late.Pass(each * 90.5);
        Assert.Equal((570.0, 1), (late.Now.Minute, late.Saves));
        Assert.Equal(["HourPassed 1"], late.Told);
        late.Pass(each * 0.5 + 0.001);
        Assert.Equal(571, late.Now.Minute);
    }

    /// <summary>In a battle and in a hidden window nothing passes, and the part of a minute there was is gone, as in the old game.</summary>
    [Fact]
    public void NothingPassesWhileTheClockStands()
    {
        var game = new Game();
        game.Pass(1900);
        game.Stands = true;
        game.Pass(500, 5000);
        Assert.Equal((480.0, 0), (game.Now.Minute, game.Saves));
        game.Stands = false;
        game.Pass(1900);
        Assert.Equal(480, game.Now.Minute);
        game.Pass(100);
        Assert.Equal((481.0, 1), (game.Now.Minute, game.Saves));
        // Time that runs backwards is none.
        game.Pass(-5000);
        game.Pass(1999);
        Assert.Equal(481, game.Now.Minute);
        game.Pass(1);
        Assert.Equal(482, game.Now.Minute);
    }

    /// <summary>Another speed keeps the part of a minute that has passed; none there isn't, not the same one, none in a battle.</summary>
    [Fact]
    public void AnotherSpeedGainsAndLosesNothing()
    {
        var game = new Game();
        game.Pass(1500);
        // Three quarters of a minute have passed: the last quarter takes a quarter of a second at twice the speed.
        Assert.Equal((2.0, 480.0), (game.Take(game.Clock.ChangeSpeed(game.Save, 2)).World.TimeSpeed, game.Now.Minute));
        Assert.Equal((2.0, 1), (game.Save.World!.TimeSpeed, game.Saves));
        game.Pass(249);
        Assert.Equal(480, game.Now.Minute);
        game.Pass(1);
        Assert.Equal(481, game.Now.Minute);
        game.Pass(500);
        game.Take(game.Clock.ChangeSpeed(game.Save, 0.5));
        game.Pass(1999);
        Assert.Equal(481, game.Now.Minute);
        game.Pass(1);
        Assert.Equal(482, game.Now.Minute);

        foreach (var speed in new[] { 0.5, 0, 3, -1, double.NaN })
            Assert.Null(game.Clock.ChangeSpeed(game.Save, speed));
        game.Stands = true;
        Assert.Null(game.Clock.ChangeSpeed(game.Save, 1));
        Assert.Equal(0.5, game.Now.TimeSpeed);
    }

    // ---------------- On the way ----------------

    /// <summary>36 minutes in a second at the regular speed, to the minute the way takes; a step counts at most a fifth of a second.</summary>
    [Theory]
    [InlineData(0.5)]
    [InlineData(1)]
    [InlineData(1.5)]
    [InlineData(2)]
    public void OnTheWayAnHourPassesInLessThanTwoSeconds(double speed)
    {
        var game = new Game(speed: speed);
        Assert.True(game.GoTo("greenwatch") is { Arrived: false, SaveDue: true });
        Assert.Equal((480.0, 1), (game.Save.World!.Minute, game.Saves));
        Assert.True(game.Clock.Busy);
        game.Pass(25, 20);
        Assert.Equal(480 + 18 * speed, game.Now.Minute);
        // A hitch of three seconds takes the hero as far as a fifth of one.
        game.Pass(3000);
        Assert.Equal(480 + 25.2 * speed, game.Now.Minute, 1e-9);
        var way = game.Clock.Travel!.Way;
        game.Arrive(16);
        Assert.Equal((480 + way.Minutes, "verdant-reach", null, 0), (game.Save.World.Minute, game.Save.World.Region, game.Save.World.Destination, game.Save.World.Route.Count));
        Assert.False(game.Clock.Busy);
        // What was left of the last step is no idle time.
        game.Pass(1999 / speed);
        Assert.Equal(480 + way.Minutes, game.Now.Minute);
    }

    /// <summary>
    /// The same time on the way in pictures of any length, the speed changed in the middle: the same world, the same hero and the same events, to the last bit.
    /// </summary>
    [Fact]
    public void PicturesOfAnyLengthLeadToTheSame()
    {
        (SaveGame, string)? first = null;
        foreach (var pictures in new[] { [200.0], [7], [16, 17, 17], [100, 3, 41, 0.1, 155.9, 100], new[] { 0.7, 49.3 } })
        {
            var game = new Game("alderkeep", minute: 1300.25, speed: 1.5);
            game.GoTo("greenwatch");
            void For(double milliseconds)
            {
                for (var (i, left) = (0, milliseconds); left > 1e-9; i++)
                {
                    var one = Math.Min(left, pictures[i % pictures.Length]);
                    game.Pass(one);
                    left = Math.Round(left - one, 4);
                }
            }
            For(4200);
            game.Take(game.Clock.ChangeSpeed(game.Save, 0.5));
            For(9400);
            game.Take(game.Clock.ChangeSpeed(game.Save, 2));
            For(3800);
            var paused = game.Take(game.Clock.Stop(game.Save));
            Assert.Equal(1300.25 + 4.2 * 54 + 9.4 * 18 + 3.8 * 72, paused.World.Minute, 1e-9);
            // HourPassed is told in as many parts as there were pictures; how many hours, days and regions is the same.
            var told = string.Join(", ", game.Told.GroupBy(t => t).Select(t => $"{t.Count()} x {t.Key}"));
            first ??= (game.Save, told);
            Assert.Equal(first, (game.Save, told));
        }
        Assert.Contains("verdant-reach", first!.Value.Item2);
    }

    /// <summary>On the way it is saved every 0.7 seconds, and at once when an hour is struck, a region entered and on arrival; the hours give HP and Mana.</summary>
    [Fact]
    public void AJourneyIsSavedAsItGoes()
    {
        var game = new Game(minute: 481);
        game.GoTo("greenwatch");
        List<double> saved = [];
        var time = 0;
        game.Arrive(20, step =>
        {
            time += 20;
            if (step.SaveDue)
                saved.Add(time);
            Assert.Equal(step.SaveDue, step.World == game.Save.World);
            Assert.InRange(game.Now.Minute - game.Save.World!.Minute, 0, 0.7 * 36);
        });
        // 59 minutes to the first hour: 1.64 seconds. Then the pace begins anew with every save.
        Assert.Equal([700, 1400, 1640, 2340, 3040, 3320], saved.Take(6).Select(s => (int)s));
        Assert.Equal(time, saved[^1]);
        var hours = WorldTime.HoursBetween(481, game.Now.Minute);
        Assert.Equal((hours, 1), (game.Told.Count(t => t == "HourPassed 1"), game.Told.Count(t => t == "verdant-reach")));
        Assert.Equal((Math.Min(31, 5 + (int)hours), Math.Min(20, 3 + (int)hours)), (game.Save.Hero.Hp, game.Save.Hero.Mana));
        Assert.Equal(Math.Floor((game.Now.Minute - 481 + 481 % 720) / 720), game.Told.Count(t => t == "StockWindow 1"));
    }

    /// <summary>A battle, a hidden window and HP at 0 stop a journey where it is; it can be taken up again.</summary>
    [Fact]
    public void AJourneyStopsForABattleAndAHiddenWindow()
    {
        var game = new Game();
        game.GoTo("greenwatch");
        game.Pass(5, 100);
        var (saves, there) = (game.Saves, game.Now);
        Assert.NotEqual(there, game.Save.World);
        game.Stands = true;
        var step = game.Pass(100);
        Assert.Equal((there, true, false), (step.World, step.SaveDue, step.Arrived));
        Assert.Equal((null, there, saves + 1), (game.Clock.Travel, game.Save.World, game.Saves));
        Assert.Null(game.Clock.SetOut(game.Save, Routes.Along(there.Standing(), there.Route)!));
        game.Pass(60, 1000);
        Assert.Equal((there, saves + 1), (game.Save.World, game.Saves));

        // Taken up again it goes to the same end. The first moments don't count what had passed standing.
        game.Stands = false;
        game.Pass(1900);
        game.Take(game.Clock.SetOut(game.Save, Routes.Along(there.Standing(), there.Route)!));
        game.Pass(100);
        Assert.Equal(there.Minute + 3.6, game.Now.Minute, 1e-9);
        game.Take(game.Clock.Stop(game.Save));
        Assert.NotNull(game.Save.World!.Destination);
        game.Pass(1900);
        Assert.Equal(there.Minute + 3.6, game.Now.Minute, 1e-9);

        // Without HP the hero goes nowhere; standing they get better.
        game.Take(game.Clock.SetOut(game.Save, Routes.Along(game.Now.Standing(), game.Now.Route)!));
        game.Save = game.Save with { Hero = game.Save.Hero with { Hp = 0 } };
        var fallen = game.Now;
        game.Pass(100);
        Assert.Equal((null, fallen), (game.Clock.Travel, game.Save.World));
        Assert.Null(game.Clock.SetOut(game.Save, Routes.Along(fallen.Standing(), fallen.Route)!));
        game.Pass(2 * 60 * 1000);
        Assert.Equal(1, game.Save.Hero.Hp);
    }

    /// <summary>Another way from the middle of one begins where the hero is; a way to where they stand is over at once.</summary>
    [Fact]
    public void AnotherWayBeginsWhereTheHeroIs()
    {
        var game = new Game();
        game.GoTo("greenwatch");
        game.Pass(6, 100);
        var there = game.Now;
        var back = Routes.Plan(there.Standing(), Places.Value["alderkeep"])!;
        var step = game.Take(game.Clock.SetOut(game.Save, back));
        Assert.Equal(there with { Destination = back.Points[^1], Route = back.Points }, step.World);
        Assert.Equal(step.World, game.Save.World);

        // Steered with the held mouse the ways aren't each saved: the pace of the journey is kept.
        var saves = game.Saves;
        for (var i = 0; i < 6; i++)
        {
            game.Pass(100);
            var steered = game.Clock.SetOut(game.Save, Routes.Plan(game.Now.Standing(), Places.Value["millhaven"])!, steered: true)!;
            Assert.Equal((false, 0, game.Now), (steered.SaveDue, steered.Events.Count, steered.World));
        }
        Assert.Equal(saves, game.Saves);
        game.Pass(100);
        Assert.Equal((saves + 1, game.Now), (game.Saves, game.Save.World));

        var here = game.Now;
        var none = game.Take(game.Clock.SetOut(game.Save, Routes.Along(here.Standing(), [here.Standing()])!, steered: true));
        Assert.Equal((true, true, null, null), (none.Arrived, none.SaveDue, game.Clock.Travel, game.Save.World!.Destination));
    }

    // ---------------- On a trip ----------------

    /// <summary>While the picture is shown only it goes on; at its end the hours, the fare and the place come together.</summary>
    [Fact]
    public void ATripHappensAtItsPicturesEnd()
    {
        var game = new Game("seabridge", minute: 600);
        game.Take(game.Clock.SetOut(game.Save, Routes.Plan(game.Now.Standing(), Places.Value["westport"])!));
        // On the way there is no boat.
        Assert.False(game.Sail());
        game.Take(game.Clock.Stop(game.Save));
        game.Pass(1900);
        var before = game.Save;
        var saves = game.Saves;
        Assert.True(game.Sail());
        Assert.Equal((true, 0.0, 600.0), (game.Clock.Busy, game.Clock.Shown, game.Clock.ShownMinute(game.Save)));

        // Nothing else can be begun or changed meanwhile.
        var way = Routes.Along(game.Now.Standing(), game.Now.Route)!;
        Assert.Null(game.Clock.SetOut(game.Save, way));
        Assert.Null(game.Clock.ChangeSpeed(game.Save, 2));
        Assert.False(game.Sail());
        for (var i = 1; i < 50; i++)
        {
            var step = game.Pass(100);
            Assert.Equal((false, before.World), (step.SaveDue, step.World));
            Assert.Equal((i / 50.0, 600 + 756 * i / 50.0), (game.Clock.Shown, game.Clock.ShownMinute(game.Save)), new Near(1e-9));
        }
        Assert.Equal((before, saves), (game.Save, game.Saves));
        Assert.True(game.Pass(100) is { Arrived: true, SaveDue: true });
        Assert.Equal((null, false, 0.0, saves + 1), (game.Clock.Trip, game.Clock.Busy, game.Clock.Shown, game.Saves));
        Assert.Equal((1356.0, "cinder-isle", null, 0, 1), (game.Save.World!.Minute, game.Save.World.Region, game.Save.World.Destination, game.Save.World.Route.Count, game.Save.World.BoatTrips));
        Assert.Equal((5 + 12, before.Hero.Purse), (game.Save.Hero.Hp, game.Save.Hero.Purse));
        Assert.Equal(["HourPassed 12", "StockWindow 1", "cinder-isle"], game.Told);
        // The part of a minute there was before is gone.
        game.Pass(1999);
        Assert.Equal(1356, game.Now.Minute);
        // The way back has its whole picture too.
        Assert.True(game.Sail());
        Assert.Equal((0.0, 1356.0), (game.Clock.Shown, game.Clock.ShownMinute(game.Save)));
        Assert.True(game.Pass(4999).World == game.Save.World && game.Clock.Busy);
    }

    sealed class Near(double within) : IEqualityComparer<(double, double)>
    {
        public bool Equals((double, double) a, (double, double) b) => Math.Abs(a.Item1 - b.Item1) <= within && Math.Abs(a.Item2 - b.Item2) <= within;
        public int GetHashCode((double, double) value) => 0;
    }

    /// <summary>Skipped, or the map closed, the character left, the game ended in the middle: the trip is made, paid for once and saved (GM4-28).</summary>
    [Fact]
    public void ATripThatIsLeftIsMade()
    {
        foreach (var shown in new[] { 0, 1700 })
        {
            var game = new Game(gold: 9);
            game.Save = game.Save with { World = game.Save.World! with { Caravans = ["alderkeep", "greenwatch"] } };
            var trip = WorldTrip.ByCaravan(World, Routes, game.Save.World!, "greenwatch")!;
            Assert.True(game.Clock.Board(game.Save, trip));
            game.Pass(shown);
            Assert.Equal(new Purse { Gold = 9 }, game.Save.Hero.Purse);
            var step = game.Take(game.Clock.Stop(game.Save));
            Assert.Equal((true, 240.0), (step.Arrived, step.Fare));
            Assert.Equal((new Purse { Gold = 6, Silver = 60 }, 822.0, "verdant-reach", 1), (game.Save.Hero.Purse, game.Save.World!.Minute, game.Save.World.Region, game.Save.World.CaravanTrips));
            // Once: there is nothing left to end.
            var after = game.Save;
            Assert.False(game.Clock.Stop(game.Save).SaveDue);
            Assert.Same(after.World, game.Clock.Stop(game.Save).World);
        }
    }

    /// <summary>A city that lets in only one class is reached as one of that class: its caravan is open from then on.</summary>
    [Fact]
    public void ATripIsMadeAsWhoBoarded()
    {
        IReadOnlySet<string> vampire = new HashSet<string> { "vampire" };
        foreach (var classes in new[] { vampire, null })
        {
            var game = new Game(gold: 99);
            var trip = WorldTrip.ByCaravan(World, Routes, game.Save.World! with { Caravans = ["alderkeep", "nocturne-keep"] }, "nocturne-keep", vampire)!;
            Assert.True(game.Clock.Board(game.Save, trip, classes));
            game.Take(game.Clock.Stop(game.Save));
            Assert.Equal(classes == null ? ["alderkeep"] : ["alderkeep", "nocturne-keep"], game.Save.World!.Caravans);
        }
    }

    [Fact]
    public void ATripNeedsItsFareAndAHeroOnTheirFeet()
    {
        var game = new Game(gold: 2);
        game.Save = game.Save with { World = game.Save.World! with { Caravans = ["alderkeep", "greenwatch"] } };
        var trip = WorldTrip.ByCaravan(World, Routes, game.Save.World!, "greenwatch")!;
        Assert.False(game.Clock.Board(game.Save, trip));
        var rich = game.Save with { Hero = game.Save.Hero with { Purse = new() { Gold = 2, Silver = 40 } } };
        Assert.False(game.Clock.Board(rich with { Hero = rich.Hero with { Hp = 0 } }, trip));
        game.Stands = true;
        Assert.False(game.Clock.Board(rich, trip));
        game.Stands = false;
        Assert.True(game.Clock.Board(rich, trip));
        // The money gone meanwhile (nothing of the game does that): no trip, nothing changed.
        var step = game.Clock.Stop(game.Save);
        Assert.Equal((false, false, false, 0), (step.SaveDue, step.Arrived, game.Clock.Busy, step.Events.Count));
        Assert.Same(game.Save.World, step.World);
        Assert.True(game.Clock.Board(rich, trip));
        Assert.Throws<InvalidOperationException>(() => game.Clock.Stop(rich).Into(game.Save, SheetContext.Plain));
    }

    /// <summary>A trip over a midnight, over the hours new goods come and into another season tells each once, with how many.</summary>
    [Fact]
    public void ATripOverMidnightTellsEachOnce()
    {
        const double lastEvening = 30 * 1440 - 60;
        var time = new WorldTime(WorldDataTests.Committed.Seasons);
        var game = new Game("seabridge", minute: lastEvening);
        Assert.Equal("Spring 30 · 23:00", time.Text(game.Now.Minute));
        Assert.True(game.Sail());
        game.Take(game.Clock.Stop(game.Save));
        Assert.Equal("Summer 1 · 11:36", time.Text(game.Now.Minute));
        Assert.Equal(["DayChanged 1", "HourPassed 12", "StockWindow 1", "cinder-isle"], game.Told);

        // By a minute later noon is crossed as well; as long as the data lets goods last.
        foreach (var (minute, window, windows) in new[] { (lastEvening + 24, 720, 2), (lastEvening, 100, 7), (lastEvening, 5000, 0) })
        {
            game = new Game("seabridge", minute: minute, window: window);
            Assert.True(game.Sail());
            game.Take(game.Clock.Stop(game.Save));
            Assert.Equal(windows == 0 ? [] : [$"StockWindow {windows}"], game.Told.Where(t => t.StartsWith("Stock", StringComparison.Ordinal)));
        }
        // Three days by caravan.
        game = new Game("westport", minute: 1000, gold: 99);
        game.Save = game.Save with { World = game.Save.World! with { Caravans = ["westport", "ravenwatch"] } };
        Assert.True(game.Clock.Board(game.Save, WorldTrip.ByCaravan(World, Routes, game.Save.World!, "ravenwatch")!));
        game.Take(game.Clock.Stop(game.Save));
        Assert.Equal(["DayChanged 3", "HourPassed 74", "StockWindow 6", "duskpine-forest"], game.Told);
        Assert.Equal((31, 20), (game.Save.Hero.Hp, game.Save.Hero.Mana));
    }

    /// <summary>
    /// A border crossed while the map is closed: closing it pauses a journey and makes a trip, and the region is told by the clock, not by the map. An hour, a day
    /// and new goods come while the hero stands, too.
    /// </summary>
    [Fact]
    public void WhatHappensIsToldWithoutTheMap()
    {
        var game = new Game("seabridge");
        Assert.True(game.Sail());
        game.Pass(300);
        // The map is closed: the hero is on the island, and it is told there and then.
        game.Take(game.Clock.Stop(game.Save));
        Assert.Equal(("cinder-isle", "cinder-isle"), (game.Save.World!.Region, game.Told[^1]));

        // A journey just before the border, the map closed and opened again: the border is told when it is crossed, once.
        game = new Game();
        game.GoTo("greenwatch");
        var whole = new WorldTravel(World, game.Save.World!, game.Clock.Travel!.Way);
        var border = Enumerable.Range(1, 100_000).Select(i => i * 0.36).First(minutes => whole.GoTo(minutes).Count > 0);
        game.Pass((int)(border / 0.36) - 2, 10);
        Assert.Equal("alder-vale", game.Now.Region);
        game.Take(game.Clock.Stop(game.Save));
        game.Pass(10, 100);
        Assert.DoesNotContain("verdant-reach", game.Told);
        game.Take(game.Clock.SetOut(game.Save, Routes.Along(game.Now.Standing(), game.Now.Route)!));
        game.Pass(30, 10);
        Assert.Equal(["verdant-reach"], game.Told.Where(t => !t.Contains(' ')));
        Assert.Equal("verdant-reach", game.Save.World!.Region);

        game = new Game(minute: 1438);
        game.Pass(8, 500);
        Assert.Equal((1440.0, "DayChanged 1, HourPassed 1, StockWindow 1"), (game.Save.World!.Minute, string.Join(", ", game.Told)));
        Assert.Equal((6, 4), (game.Save.Hero.Hp, game.Save.Hero.Mana));
    }

    /// <summary>The hours give back what lies between the save and the step, however often it is put in: nothing twice.</summary>
    [Fact]
    public void TheHoursAreGivenOnce()
    {
        var game = new Game(minute: 539);
        var step = game.Clock.Pass(game.Save, Ms(2000));
        var once = step.Into(game.Save, SheetContext.Plain);
        Assert.Equal((540.0, 6, 4), (once.World!.Minute, once.Hero.Hp, once.Hero.Mana));
        Assert.Equal(once, step.Into(once, SheetContext.Plain));
        // Only the world, and of the hero the HP and Mana: what else has changed in the save stays.
        var renamed = game.Save with { Name = "Ser Alrik", Hero = game.Save.Hero with { Experience = 7 } };
        Assert.Equal(renamed with { World = once.World, Hero = renamed.Hero with { Hp = 6, Mana = 4 } }, step.Into(renamed, SheetContext.Plain));
        // Without a fare the coins stay as they are, not changed into larger ones.
        var small = game.Save with { Hero = game.Save.Hero with { Purse = new() { Silver = 250 } } };
        Assert.Equal(new Purse { Silver = 250 }, step.Into(small, SheetContext.Plain).Hero.Purse);
    }

    /// <summary>At the end of all time the clock stands at the last minute, and the save stays sound.</summary>
    [Fact]
    public void TheClockEndsAtTheLastMinute()
    {
        var game = new Game("seabridge", minute: WorldState.LastMinute - 1);
        game.Pass(9000);
        Assert.Equal(WorldState.LastMinute, game.Now.Minute);
        Assert.True(game.Sail());
        game.Take(game.Clock.Stop(game.Save));
        Assert.Equal((WorldState.LastMinute, "cinder-isle"), (game.Save.World!.Minute, game.Save.World.Region));
    }
}
