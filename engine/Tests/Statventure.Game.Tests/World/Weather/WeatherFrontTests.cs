using Statventure.Game.Data.World.Weather;
using static Statventure.Game.Tests.World.Weather.WeatherTestWorld;

namespace Statventure.Game.Tests.World.Weather;

/// <summary>The fronts (<see cref="WeatherRules.FrontsAt"/>): where they are born, how they move, gather and fade, and what one makes of the places under it.</summary>
public class WeatherFrontTests
{
    const ulong Seed = 20261222;
    const double Day = 1440;

    /// <summary>Every front that lives in a span of days, once each.</summary>
    static List<WeatherFront> Living(WeatherRules rules, double days, ulong seed = Seed)
    {
        var known = new Dictionary<(string, string, double), WeatherFront>();
        var now = new List<WeatherFront>();
        for (double minute = 0; minute < days * Day; minute += 180)
        {
            rules.FrontsAt(seed, minute, now);
            foreach (var front in now)
                known.TryAdd((front.Region.Id, front.Kind.Id, front.Born), front);
        }
        return [.. known.Values];
    }

    static WeatherFront? At(WeatherRules rules, WeatherFront front, double part)
    {
        var now = new List<WeatherFront>();
        rules.FrontsAt(Seed, front.Born + part * front.Life, now);
        return now.Cast<WeatherFront?>().SingleOrDefault(other => other!.Value.Born == front.Born && other.Value.Kind == front.Kind && other.Value.Region == front.Region);
    }

    [Fact]
    public void AFrontGathersHoldsAndFadesByItsAgeAlone()
    {
        var rules = Rules();
        foreach (var front in Living(rules, 20))
        {
            foreach (var (part, strength) in new[] { (0.05, 0.15625), (0.1, 0.5), (0.2, 1), (0.3, 1), (0.4, 1), (0.55, 0.84375), (0.7, 0.5), (0.85, 0.15625) })
                Assert.Equal(strength, At(rules, front, part)!.Value.Strength, 1e-9);
            Assert.Null(At(rules, front, -0.001));
            Assert.Null(At(rules, front, 1.001));
            Assert.NotNull(At(rules, front, 0.999));
        }
    }

    [Fact]
    public void AFrontDriftsWithTheWindThroughItsRegion()
    {
        var rules = Rules();
        var fronts = Living(rules, 200).Where(front => front.Region.Id != "far").ToList();
        Assert.True(fronts.Count > 100);
        foreach (var front in fronts)
        {
            WeatherFront early = At(rules, front, 0.1)!.Value, late = At(rules, front, 0.9)!.Value, mid = At(rules, front, 0.35)!.Value;
            Assert.Equal(early.Middle.X + front.VelocityX * 0.8 * front.Life, late.Middle.X, 1e-6);
            Assert.Equal(early.Middle.Y + front.VelocityY * 0.8 * front.Life, late.Middle.Y, 1e-6);
            // born upwind, so that it is over its region while it is strong
            Assert.InRange(mid.Middle.X, front.Region.X0 - 1e-6, front.Region.X1 + 1e-6);
            Assert.InRange(mid.Middle.Y, front.Region.Y0 - 1e-6, front.Region.Y1 + 1e-6);
            // the wind from the west, up to 30 degrees either way
            Assert.InRange(Math.Atan2(front.VelocityY, front.VelocityX) * 180 / Math.PI, -30.0001, 30.0001);
            var form = front.Kind.Front!;
            Assert.InRange(Math.Sqrt(front.VelocityX * front.VelocityX + front.VelocityY * front.VelocityY) * 60 / Unit, form.SpeedLow - 1e-6, form.SpeedHigh + 1e-6);
            Assert.InRange(front.Radius / Unit, form.RadiusLow, form.RadiusHigh);
            Assert.InRange(front.Life / 60, form.LifeLow, form.LifeHigh);
        }
        // the ranges are used to their ends, both ways of the wind too
        Assert.Contains(fronts, front => front.VelocityY > 0.3 * front.VelocityX);
        Assert.Contains(fronts, front => front.VelocityY < -0.3 * front.VelocityX);
        Assert.Contains(fronts, front => front.Kind.Id == "snow" && front.Radius > 1000);
        Assert.Contains(fronts, front => front.Kind.Id == "snow" && front.Radius < 700);
    }

    [Fact]
    public void AWindBlowsFromWhereItSays()
    {
        for (var from = -90; from <= 720; from += 15)
        {
            var rules = Alone(new() { Fronts = Counts(("cloud", 60)) }, wind: new(from, 0));
            var front = Living(rules, 1)[0];
            var speed = Math.Sqrt(front.VelocityX * front.VelocityX + front.VelocityY * front.VelocityY);
            Assert.Equal(-Math.Sin(from * Math.PI / 180), front.VelocityX / speed, 1e-12);
            Assert.Equal(Math.Cos(from * Math.PI / 180), front.VelocityY / speed, 1e-12);
        }
    }

    [Fact]
    public void AClimatesOwnWindGoesBeforeTheContinentsAndWithoutAnyTheFrontsStay()
    {
        var own = Alone(new() { Fronts = Counts(("cloud", 60)), Wind = new(0, 0) });
        Assert.All(Living(own, 5), front => Assert.True(Math.Abs(front.VelocityX) < 1e-12 && front.VelocityY > 0));
        WeatherRegion[] region = [Region("plain", 0, 0, new() { Fronts = Counts(("cloud", 60)) })];
        var none = new WeatherRules(Kinds, "blank", region, null, Unit, new WeatherTestWorld(region));
        Assert.All(Living(none, 5), front => Assert.True(front.VelocityX == 0 && front.VelocityY == 0));
    }

    [Fact]
    public void ARegionSendsOutAsManyFrontsAsItsClimateSays()
    {
        const double days = 3000;
        var rules = Alone(new() { Fronts = Counts(("cloud", 6), ("wind", 1.5), ("sand", 0), ("thunder", 200)) });
        var born = Living(rules, days).Where(front => front.Born is >= 0 and < days * Day).GroupBy(front => front.Kind.Id).ToDictionary(kind => kind.Key, kind => kind.Count());
        Assert.InRange(born["cloud"], 540, 660);
        Assert.InRange(born["wind"], 115, 185);
        Assert.InRange(born["thunder"], 19500, 20500);
        Assert.False(born.ContainsKey("sand"));
    }

    [Fact]
    public void ASourceSendsItsCloudsFromWhereItStands()
    {
        var rules = Rules();
        var sent = Living(rules, 600).Where(front => front.Kind.Id is "ash" or "cinders").ToList();
        foreach (var front in sent)
        {
            Assert.Equal("far", front.Region.Id);
            var early = At(rules, front, 0.1)!.Value;
            Assert.Equal(8000, early.Middle.X - early.VelocityX * 0.1 * front.Life, 1e-6);
            Assert.Equal(2900, early.Middle.Y - early.VelocityY * 0.1 * front.Life, 1e-6);
            // it spreads as it gathers
            var full = At(rules, front, 0.25)!.Value.Radius;
            Assert.Equal(full / 2, early.Radius, 1e-6);
            Assert.Equal(full, At(rules, front, 0.9)!.Value.Radius, 1e-6);
        }
        Assert.All(sent.Where(front => front.Kind.Id == "cinders"), front => Assert.True(front.VelocityX == 0 && front.VelocityY == 0));
        // two sources of one kind at one place, each with its own wind and count: 5 and 2 in 30 days
        var (east, west) = (sent.Count(front => front.VelocityX > 0), sent.Count(front => front.VelocityX < 0));
        Assert.InRange(east, 75, 125);
        Assert.InRange(west, 25, 55);
        Assert.InRange(sent.Count(front => front.Kind.Id == "cinders"), 10, 32);
    }

    [Fact]
    public void AFrontIsRingedByItsLighterSteps()
    {
        var rules = Alone(new() { Fronts = Counts(("cloud", 0), ("drizzle", 0), ("shower", 0), ("downpour", 0), ("thunder", 1.5)) });
        string[] chain = ["blank", "cloud", "drizzle", "shower", "downpour", "thunder"];
        Assert.Equal(chain[1..], rules.Chain(Kinds.Single(kind => kind.Id == "thunder")).Select(kind => kind.Id));
        var now = new List<WeatherFront>();
        var rings = new int[6];
        for (double minute = 0; minute < 400 * Day; minute += 240)
        {
            rules.FrontsAt(Seed, minute, now);
            if (now.Count != 1)
                continue;
            var front = now[0];
            Assert.Equal(5, front.Steps);
            Assert.Equal(front.Radius, front.Reach(1));
            for (var step = 1; step <= 5; step++)
            {
                var reach = front.Reach(step);
                if (reach < 1)
                    continue;
                rings[step]++;
                Assert.Equal(chain[step], Kind(front.Middle.X + (reach - 0.01) * 0.6, front.Middle.Y - (reach - 0.01) * 0.8).Id);
                Assert.Equal(chain[step - 1], Kind(front.Middle.X - (reach + 0.01), front.Middle.Y).Id);
            }

            WeatherKind Kind(double x, double y) => rules.WeatherAt(Seed, new(x, y), minute).Kind;
        }
        Assert.All(rings[1..], count => Assert.True(count > 20));
        // at its full strength a front of five steps holds the heaviest to 0.6 of its radius, one of two steps to 0.77
        Assert.Equal(0.6, new WeatherFront(Kinds[5], Regions[0], default, 1, 1, 5, 0, 0, 0, 1).Reach(5), 1e-12);
        Assert.Equal(Math.Sqrt(0.6), new WeatherFront(Kinds[2], Regions[0], default, 1, 1, 2, 0, 0, 0, 1).Reach(2), 1e-12);
    }

    [Fact]
    public void TheListIsEmptiedFirstAndMakesNoGarbage()
    {
        var rules = Rules();
        var now = new List<WeatherFront>(200);
        rules.FrontsAt(Seed, 50 * Day, now);
        var count = now.Count;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 50; i++)
            rules.FrontsAt(Seed, 50 * Day, now);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.Equal(count, now.Count);
        Assert.True(count > 0);
    }
}
