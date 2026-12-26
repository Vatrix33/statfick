using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.World;

namespace Statventure.Game.Tests;

/// <summary>
/// What follows from the hero's minute (GM4 step C1), held to the old game's clock (<c>world-clock</c>) and to its hourly recovery
/// (<c>world-hero-clock</c>); the date, which the old game didn't have, to the user's answers (GM4-55, GM4-57, GM4-63).
/// </summary>
public class WorldTimeTests
{
    static readonly Lazy<WorldTime> Made = new(() => new WorldTime(WorldDataTests.Committed.Seasons));
    static WorldTime Time => Made.Value;

    static double Number(JsonElement value) => value.ValueKind == JsonValueKind.Number || value.ValueKind == JsonValueKind.String && value.GetString()!.Contains('N') ? OldGameReference.Number(value) : double.NaN;

    // Only the sine of dusk may differ, in its last digit, from one platform to the other.
    static void SameLight((string Label, double Darkness, double Warmth) old, double minute)
    {
        var light = WorldTime.LightOf(minute);
        Assert.Equal((minute, old.Label, old.Darkness), (minute, light.Time.ToString(), light.Darkness));
        Assert.Equal(old.Warmth, light.Warmth, light.Time == WorldDayTime.Dusk ? 1e-15 : 0);
    }

    /// <summary>Every minute of a day: its text and its light.</summary>
    [Fact]
    public void TheClockIsTheOldOneOverADay()
    {
        var hours = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-clock", "hour"))
        {
            var hour = input.GetProperty("hour").GetInt32();
            Assert.Equal((output.GetProperty("first").GetString(), output.GetProperty("last").GetString()), (WorldTime.ClockOf(hour * 60), WorldTime.ClockOf(hour * 60 + 59)));
            JsonElement label = output.GetProperty("label"), darkness = output.GetProperty("darkness"), warmth = output.GetProperty("warmth");
            static JsonElement At(JsonElement all, int minute) => all.ValueKind == JsonValueKind.Array ? all[minute] : all;
            for (var minute = 0; minute < 60; minute++)
            {
                Assert.Equal((1, $"{hour:00}:{minute:00}"), (WorldTime.DayOf(hour * 60 + minute), WorldTime.ClockOf(hour * 60 + minute)));
                SameLight((At(label, minute).GetString()!, At(darkness, minute).GetDouble(), At(warmth, minute).GetDouble()), hour * 60 + minute);
            }
            hours++;
        }
        Assert.Equal(24, hours);
    }

    /// <summary>Between two minutes, days later, and out of range; what is no number counts as 0.</summary>
    [Fact]
    public void TheClockIsTheOldOneAtAnyMoment()
    {
        var count = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-clock", "at"))
        {
            var minute = Number(input.GetProperty("minutes"));
            var light = output.GetProperty("light");
            Assert.Equal((minute, output.GetProperty("day").GetDouble(), output.GetProperty("time").GetString()), (minute, WorldTime.DayOf(minute), WorldTime.ClockOf(minute)));
            SameLight((light.GetProperty("label").GetString()!, light.GetProperty("darkness").GetDouble(), light.GetProperty("warmth").GetDouble()), minute);
            count++;
        }
        Assert.Equal(42, count);
    }

    /// <summary>The four speeds, travelling and not; another speed counts as 1.</summary>
    [Fact]
    public void RealTimeMakesTheOldMinutes()
    {
        var count = 0;
        foreach (var (input, output) in WorldOracle.Cases("world-clock", "real"))
        {
            Assert.Equal((input.ToString(), output.GetDouble()),
                (input.ToString(), WorldTime.MinutesIn(Number(input.GetProperty("seconds")), Number(input.GetProperty("speed")), input.GetProperty("travelling").GetBoolean())));
            count++;
        }
        foreach (var (input, output) in WorldOracle.Cases("world-clock", "speed"))
        {
            Assert.Equal((input.ToString(), output.GetDouble()), (input.ToString(), WorldTime.MinutesIn(2, Number(input.GetProperty("value")), false)));
            count++;
        }
        Assert.Equal(77, count);
    }

    [Fact]
    public void TheDateIsTheDayOfTheSeason()
    {
        const double day = 1440;
        foreach (var (minute, text) in new (double, string)[]
        {
            (0, "Spring 1 · 00:00"), (480, "Spring 1 · 08:00"), (1439.999, "Spring 1 · 23:59"), (1440, "Spring 2 · 00:00"), (30 * day - 0.5, "Spring 30 · 23:59"), (30 * day, "Summer 1 · 00:00"),
            (41 * day + 480, "Summer 12 · 08:00"), (60 * day, "Autumn 1 · 00:00"), (90 * day, "Winter 1 · 00:00"), (120 * day - 1, "Winter 30 · 23:59"), (120 * day, "Spring 1, Year 2 · 00:00"),
            (161 * day + 480, "Summer 12, Year 2 · 08:00"), (240 * day, "Spring 1, Year 3 · 00:00"), (double.NaN, "Spring 1 · 00:00"), (WorldState.LastMinute, "Spring 5, Year 5788 · 10:40"),
        })
            Assert.Equal((minute, text), (minute, Time.Text(minute)));
        var date = Time.DateOf(161 * day);
        Assert.Equal((2, "summer", "Summer", 12), (date.Year, date.SeasonId, date.Season.Name, date.Day));

        // As long as the records say: a fifth season of ten days, and a year of one.
        WorldSeason Of(string name, int days) => new() { Name = name, Days = days };
        var longer = new WorldTime([.. WorldDataTests.Committed.Seasons, new("mud", Of("Mud Season", 10))]);
        Assert.Equal(["Winter 30", "Mud Season 1", "Mud Season 10", "Spring 1, Year 2"], new[] { 119, 120, 129, 130 }.Select(d => longer.DateOf(d * day).ToString()));
        var first = new WorldTime([new("mud", Of("Mud Season", 10)), .. WorldDataTests.Committed.Seasons]);
        Assert.Equal(["Mud Season 10", "Spring 1", "Winter 30", "Mud Season 1, Year 2"], new[] { 9, 10, 129, 130 }.Select(d => first.DateOf(d * day).ToString()));
        Assert.Equal("Day 1, Year 4", new WorldTime([new("day", Of("Day", 1))]).DateOf(3 * day).ToString());
        Assert.Throws<ArgumentException>(() => new WorldTime([]));
    }

    /// <summary>Hours, days and the shops' goods are counted once, at the minute they come; however a stretch is cut.</summary>
    [Fact]
    public void WhatLiesBetweenTwoMinutesIsCountedOnce()
    {
        foreach (var (from, until, hours, days, windows) in new (double, double, double, double, double)[]
        {
            (480, 480, 0, 0, 0), (480, 539.999, 0, 0, 0), (480, 540, 1, 0, 0), (540, 540.5, 0, 0, 0), (719.5, 720, 1, 0, 1), (720, 1439, 11, 0, 0), (1439.9, 1440, 1, 1, 1), (480, 1236, 12, 0, 1),
            (1439, 1441 + 2 * 1440, 49, 3, 5), (600, 500, 0, 0, 0),
        })
            Assert.Equal((from, until, hours, days, windows),
                (from, until, WorldTime.HoursBetween(from, until), WorldTime.DaysBetween(from, until), WorldTime.StockWindowsBetween(from, until)));
        Assert.Equal((3, 0), (WorldTime.StockWindowsBetween(480, 1500, 360), WorldTime.StockWindowsBetween(480, 1500, 10_000)));

        var random = new System.Random(5);
        double[] cuts = [.. Enumerable.Range(0, 300).Select(_ => random.NextDouble() * 9000).Order()];
        foreach (var length in new[] { 60, 720, 1440 })
            Assert.Equal(WorldTime.StockWindowsBetween(cuts[0], cuts[^1], length), cuts.Zip(cuts.Skip(1), (a, b) => WorldTime.StockWindowsBetween(a, b, length)).Sum());
    }

    /// <summary>What the hours give back, for the oracle's heroes: a twentieth of the maximum each, at least 1; no HP to a race that can't be healed.</summary>
    [Fact]
    public void EveryFullHourGivesHpAndMana()
    {
        var (count, healed, unhealed) = (0, 0, 0);
        foreach (var (input, output) in WorldOracle.Cases("world-hero-clock", "advance"))
        {
            var sheet = input.GetProperty("sheet");
            // The port's HP is whole: the one hero with half of one isn't among its.
            if (sheet.GetProperty("hp").GetDouble() % 1 != 0)
                continue;
            var hero = SheetCases.Sheet(sheet);
            var context = SheetCases.Context(input);
            double clock = input.GetProperty("clock").GetDouble(), pass = Number(input.GetProperty("pass"));
            Assert.Equal((output.GetProperty("maxHp").GetDouble(), output.GetProperty("maxMana").GetDouble()), (ActorRules.MaxHp(hero, context), ActorRules.MaxMana(hero, context)));
            // Refused there, not asked for here: in a battle, and no minutes or none that are a number (the clock's tests).
            if (output.GetProperty("advanced").GetBoolean())
            {
                Assert.Equal(output.GetProperty("clock").GetDouble(), clock + pass);
                Assert.Equal(output.GetProperty("newDay").GetBoolean(), WorldTime.DaysBetween(clock, clock + pass) > 0);
                var hours = WorldTime.HoursBetween(clock, clock + pass);
                var after = WorldRecovery.After(hero, context, hours);
                Assert.Equal((input.ToString(), output.GetProperty("hp").GetDouble(), output.GetProperty("mana").GetDouble()), (input.ToString(), after.Hp, after.Mana));
                if (hours == 0)
                    Assert.Same(hero, after);
                Assert.Equal(hero with { Hp = after.Hp, Mana = after.Mana }, after);
                healed += after.Hp > hero.Hp ? 1 : 0;
                unhealed += ActorRules.RaceTotalsOf(hero, context).HealingDisabled && after.Mana > hero.Mana ? 1 : 0;
            }
            count++;
        }
        Assert.Equal(108, count);

        // Below 20 a twentieth is less than 1; and with none at all there is nothing to give.
        var small = new ActorSheet { Attributes = AttributeSet.All(4), Hp = 1, Mana = 1 };
        Assert.Equal((12.0, 8.0), (ActorRules.MaxHp(small, SheetContext.Plain), ActorRules.MaxMana(small, SheetContext.Plain)));
        foreach (var (hours, hp, mana) in new[] { (1, 2, 2), (3, 4, 4), (9, 10, 8), (1_000_000_000, 12, 8) })
            Assert.Equal((hours, hp, mana), (hours, WorldRecovery.After(small, SheetContext.Plain, hours).Hp, WorldRecovery.After(small, SheetContext.Plain, hours).Mana));
        var none = small with { Attributes = AttributeSet.All(0), Hp = 0, Mana = 0 };
        Assert.Equal((0, 0), (WorldRecovery.After(none, SheetContext.Plain, 5).Hp, WorldRecovery.After(none, SheetContext.Plain, 5).Mana));
        Assert.True(healed > 40 && unhealed > 5, $"{healed} healed, {unhealed} given Mana only");
    }
}
