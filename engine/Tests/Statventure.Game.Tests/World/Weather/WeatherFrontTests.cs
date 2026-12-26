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
        for (double minute = 0; minute < days * Day; minute += 60)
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
        var fronts = Living(rules, 200).Where(front => front.Kind.Id is not ("ash" or "cinders" or "haze")).ToList();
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
            if (front.Kind.Lasts is not null)
                continue;
            var form = front.Kind.Front!;
            Assert.InRange(Speed(front), form.SpeedLow!.Value - 1e-6, form.SpeedHigh!.Value + 1e-6);
            Assert.InRange(front.Radius / Unit, form.RadiusLow, form.RadiusHigh);
            Assert.InRange(front.Life / 60, form.LifeLow!.Value, form.LifeHigh!.Value);
        }
        // the ranges are used to their ends, both ways of the wind too
        Assert.Contains(fronts, front => front.VelocityY > 0.3 * front.VelocityX);
        Assert.Contains(fronts, front => front.VelocityY < -0.3 * front.VelocityX);
        Assert.Contains(fronts, front => front.Kind.Id == "wind" && front.Radius > 900);
        Assert.Contains(fronts, front => front.Kind.Id == "wind" && front.Radius < 600);
        Assert.Contains(fronts, front => front.Kind.Id == "sand" && Speed(front) > 42);
        Assert.Contains(fronts, front => front.Kind.Id == "sand" && Speed(front) < 33);
        Assert.Contains(fronts, front => front.Kind.Id == "sand" && front.Life > 16 * 60);
        Assert.Contains(fronts, front => front.Kind.Id == "sand" && front.Life < 10 * 60);
    }

    /// <summary>In km/h.</summary>
    static double Speed(WeatherFront front) => Math.Sqrt(front.VelocityX * front.VelocityX + front.VelocityY * front.VelocityY) * 60 / Unit;

    /// <summary>How many hours a front's heaviest step stays where its middle passes, while it is at its full strength.</summary>
    static double Stays(WeatherFront front) => 2 * (front with { Strength = 1 }).Reach(front.Steps) / Unit / Speed(front);

    [Fact]
    public void AFrontWhoseWeatherLastsStaysAsLongAsItsKindSays()
    {
        var kinds = Kinds.Where(kind => kind is { Front: not null, Lasts: not null } && kind.Id != "haze").ToList();
        Assert.Equal(7, kinds.Count);
        foreach (var kind in kinds)
        {
            var fronts = Living(Alone(new() { Fronts = Counts((kind.Id, 300)) }), 300);
            var (lasts, form) = (kind.Lasts!, kind.Front!);
            var stays = fronts.Select(Stays).Order().ToList();
            // mostly near the usual, seldom near the ends: half of them in the middle parts of the way to each end
            Assert.InRange(stays[0], lasts.Least, lasts.Least + (lasts.Usual - lasts.Least) * 0.1);
            Assert.Equal(lasts.Usual - (lasts.Usual - lasts.Least) * 0.2929, stays[stays.Count / 4], (lasts.Usual - lasts.Least) * 0.04);
            Assert.Equal(lasts.Usual, stays[stays.Count / 2], (lasts.Most - lasts.Least) * 0.02);
            Assert.Equal(lasts.Usual + (lasts.Most - lasts.Usual) * 0.1272, stays[stays.Count * 3 / 4], (lasts.Most - lasts.Usual) * 0.02);
            Assert.InRange(stays[^1], lasts.Usual + (lasts.Most - lasts.Usual) * 0.85, lasts.Most);
            foreach (var front in fronts)
            {
                Assert.True(Speed(front) <= form.SpeedHigh + 1e-9 && front.Radius / Unit <= form.RadiusHigh + 1e-9);
                // only one at its fastest is smaller than the form says
                Assert.True(front.Radius / Unit >= form.RadiusLow - 1e-9 || Speed(front) > form.SpeedHigh - 1e-9);
                // it lives a little longer than its whole width takes to pass
                Assert.InRange(front.Life / (2 * front.Radius / Unit / Speed(front) * 60), 1.2 - 1e-9, 1.9 + 1e-9);
            }
            // what stays long is mostly large, but not always
            var slower = fronts.Where(front => Speed(front) < form.SpeedHigh - 1e-9).OrderBy(Stays).ToList();
            double Size(IEnumerable<WeatherFront> some) => some.Average(front => front.Radius / Unit);
            Assert.InRange(Size(slower.TakeLast(slower.Count / 5)) - Size(slower.Take(slower.Count / 5)), (form.RadiusHigh - form.RadiusLow) * 0.15, (form.RadiusHigh - form.RadiusLow) * 0.6);
            var alike = slower.Skip(slower.Count * 9 / 20).Take(slower.Count / 10).Select(front => front.Radius / Unit).ToList();
            Assert.True(alike.Max() - alike.Min() > (form.RadiusHigh - form.RadiusLow) * 0.3, $"{kind.Id}: those that stay as long are {alike.Min()} to {alike.Max()} km large");
        }
    }

    [Fact]
    public void AFrontThatPassesSlowlyIsThereToItsEnd()
    {
        // every one stays the longest it can, and lives up to 1.9 times as long
        var rules = Alone(new() { Fronts = Counts(("cloud", 200)) }, kinds: [Blank, Kinds.Single(kind => kind.Id == "cloud") with { Lasts = new(30, 30, 30) }]);
        var fronts = Living(rules, 60);
        Assert.Contains(fronts, front => front.Life > 1.8 * 30 * 60);
        Assert.All(fronts, front => Assert.NotNull(At(rules, front, 0.999)));
    }

    [Fact]
    public void WhereItsMiddlePassesAFrontsHeaviestStepIsSeenForThatTime()
    {
        // one gathering and fading meanwhile has its heaviest step a little shorter than at its full strength
        foreach (var (kind, least) in new[] { ("cloud", 0.9), ("drizzle", 0.8), ("thunder", 0.6) })
        {
            var rules = Alone(new() { Fronts = new[] { "cloud", "drizzle", "shower", "downpour", "thunder" }.ToDictionary(id => id, id => id == kind ? 1.0 : 0) });
            var seen = 0;
            foreach (var front in Living(rules, 1500))
            {
                var late = At(rules, front, 0.35)!.Value;
                if (Together(rules, front.Born, front.Born + front.Life) != 1)
                    continue;
                var minutes = 0;
                for (var minute = front.Born; minute < front.Born + front.Life; minute++)
                    minutes += rules.WeatherAt(Seed, late.Middle, minute).Kind.Id == kind ? 1 : 0;
                Assert.InRange(minutes / 60.0, Stays(front) * least - 0.1, Stays(front) + 0.1);
                seen++;
            }
            Assert.True(seen > 15, $"{seen}");
        }

        static int Together(WeatherRules rules, double from, double until)
        {
            var now = new List<WeatherFront>();
            var all = new HashSet<double>();
            for (var minute = from; minute <= until; minute += 30)
            {
                rules.FrontsAt(Seed, minute, now);
                all.UnionWith(now.Select(front => front.Born));
            }
            return all.Count;
        }
    }

    [Fact]
    public void AWindBlowsFromWhereItSays()
    {
        for (var from = -90; from <= 720; from += 15)
        {
            var rules = Alone(new() { Fronts = Counts(("wind", 60)) }, wind: new(from, 0));
            var front = Living(rules, 1)[0];
            var speed = Speed(front) * Unit / 60;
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
        var none = new WeatherRules(Kinds, "blank", Same, region, null, Unit, new WeatherTestWorld(region));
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
            var place = From(early);
            Assert.Equal(8000, place.X, 1e-6);
            Assert.Equal(2900, place.Y, 1e-6);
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

    /// <summary>Where a front was at its birth: at a tenth of its life it has gone that far.</summary>
    static WeatherPoint From(WeatherFront early) => new(early.Middle.X - early.VelocityX * 0.1 * early.Life, early.Middle.Y - early.VelocityY * 0.1 * early.Life);

    static double Hour(double minute) => (minute / 60 % 24 + 24) % 24;

    [Fact]
    public void ASourceSendsEachCloudFromOneOfItsPlacesWithThatPlacesWind()
    {
        var rules = Rules();
        var banks = Living(rules, 600).Where(front => front.Kind.Id == "haze").ToList();
        var by = new Dictionary<WeatherPoint, int>();
        foreach (var front in banks)
        {
            Assert.Equal("marsh", front.Region.Id);
            var place = From(At(rules, front, 0.1)!.Value);
            place = new(Math.Round(place.X, 6), Math.Round(place.Y, 6));
            by[place] = by.GetValueOrDefault(place) + 1;
            // the first has the region's wind, which is the continent's
            var (from, spread) = place == new WeatherPoint(800, 2900) ? (270, 30) : place == new WeatherPoint(0, 2900) ? (270, 40) : (225, 20);
            var degrees = Math.Atan2(front.VelocityY, front.VelocityX) * 180 / Math.PI;
            Assert.InRange(degrees - (from - 270), -spread - 1e-4, spread + 1e-4);
            // a cloud that a source sends is gone sooner than one of the open country
            var full = At(rules, front, 0.3)!.Value.Radius;
            Assert.InRange(front.Life / (2 * full / Unit / Speed(front) * 60), 1 - 1e-9, 1.5 + 1e-9);
        }
        Assert.Equal(new HashSet<WeatherPoint> { new(800, 2900), new(0, 2900), new(0, 3300) }, by.Keys.ToHashSet());
        Assert.All(by.Values, count => Assert.InRange(count, banks.Count * 0.25, banks.Count * 0.42));
    }

    [Fact]
    public void ASourcesOwnWindGoesBeforeTheRegionsAndItsPlacesBeforeBoth()
    {
        WeatherOrigin source = new("haze", [new(new(500, 500))], 60);
        WeatherRules Blown(WeatherWind? region, WeatherWind? own, WeatherWind? place) =>
            Alone(new() { Fronts = Counts(("haze", 0)), Wind = region, Sources = [source with { Wind = own, Places = [new(new(500, 500), place)] }] }, wind: new(270, 0));
        foreach (var (rules, x, y) in new[]
            { (Blown(null, null, null), 1, 0), (Blown(new(0, 0), null, null), 0, 1), (Blown(new(0, 0), new(90, 0), null), -1, 0), (Blown(new(0, 0), new(90, 0), new(180, 0)), 0, -1), (Blown(null, null, new(180, 0)), 0, -1) })
            foreach (var front in Living(rules, 5))
            {
                Assert.Equal(x, front.VelocityX / Speed(front) * 60 / Unit, 1e-9);
                Assert.Equal(y, front.VelocityY / Speed(front) * 60 / Unit, 1e-9);
            }
    }

    [Fact]
    public void ASourceSendsItsCloudsBetweenItsHours()
    {
        foreach (var (from, until, length) in new[] { (18.0, 6.0, 12.0), (9, 10.5, 1.5), (22, 3, 5), (0, 6, 6), (5, 4, 23), (18.25, 19, 0.75) })
        {
            var rules = Alone(new() { Fronts = Counts(("haze", 0)), Sources = [new("haze", [new(new(800, 500))], 45) { From = from, Until = until }] });
            var hours = Living(rules, 401).Where(front => front.Born is >= 0 and < 400 * Day).Select(front => (Hour(front.Born) - from + 24) % 24).ToList();
            // as many in 30 days as it says, however few the hours, and as likely at any time of them
            Assert.InRange(hours.Count, 550, 650);
            Assert.InRange(hours.Min(), 0, length * 0.02);
            Assert.InRange(hours.Max(), length * 0.98, length);
            Assert.InRange(hours.Average(), length * 0.46, length * 0.54);
        }
        var any = Alone(new() { Fronts = Counts(("haze", 0)), Sources = [new("haze", [new(new(800, 500))], 45)] });
        Assert.Equal(24, Living(any, 401).Select(front => (int)Hour(front.Born)).Distinct().Count());
    }

    [Fact]
    public void AFrontBornLateInItsSourcesHoursIsThereToItsEnd()
    {
        // no kind lives longer than this one, and its hours run on for two stretches after the one they begin in
        WeatherKind[] kinds = [Blank, new("haze") { Front = new(50, 50, 0, 0, 24, 24) }];
        var rules = Alone(new() { Fronts = Counts(("haze", 0)), Sources = [new("haze", [new(new(800, 500))], 45) { From = 18, Until = 6 }] }, kinds: kinds);
        var now = new List<WeatherFront>();
        var late = 0;
        foreach (var front in Living(rules, 60))
        {
            rules.FrontsAt(Seed, front.Born + 0.999 * front.Life, now);
            Assert.Contains(now, other => other.Born == front.Born);
            Assert.Equal("haze", rules.WeatherAt(Seed, front.Middle, front.Born + 0.9 * front.Life).Kind.Id);
            late += Hour(front.Born) < 6 ? 1 : 0;
        }
        Assert.True(late > 20, $"{late}");
    }

    [Fact]
    public void AFrontIsRingedByItsLighterSteps()
    {
        var rules = Alone(new() { Fronts = Counts(("cloud", 0), ("drizzle", 0), ("shower", 0), ("downpour", 0), ("thunder", 6)) });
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
            // but for the very ends of its life
            if (front.Strength < 0.02)
                continue;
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
