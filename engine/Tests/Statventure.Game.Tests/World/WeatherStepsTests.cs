using Statventure.Game.Data.World.Weather;

namespace Statventure.Game.Tests;

/// <summary>
/// The tree of the weather's steps (GM4 step A3; Docs/Game/World.md, "How it works", A3) by itself: where each step lies, and
/// the three ways weathers meet: fronts together, a layer over another, the mean over a border. The numbers are worked out by
/// hand from a small tree; the mean is also held against the least sum of squares found by trying every point.
/// </summary>
public class WeatherStepsTests
{
    // clear ─ a (1) ┬ b (2)
    //       │       └ c (1)
    //       └ d (0.4) ─ e (1)
    static readonly WeatherKind[] Kinds =
    [
        new() { Id = "b", Name = "B", EasesTo = "a", Ring = 2 },
        new() { Id = "clear", Name = "Clear" },
        new() { Id = "a", Name = "A", EasesTo = "clear" },
        new() { Id = "c", Name = "C", EasesTo = "a" },
        new() { Id = "d", Name = "D", EasesTo = "clear", Ring = 0.4 },
        new() { Id = "e", Name = "E", EasesTo = "d" },
    ];

    const int B = 0, Clear = 1, A = 2, C = 3, D = 4, E = 5;

    static readonly WeatherSteps Steps = new(Kinds, Kinds.Index().ToDictionary(kind => kind.Item.Id, kind => kind.Index));

    static WeatherPoint At(int kind, double level) => new(kind, level);

    /// <summary>The level at which the ways to two kinds part, by the tree's drawing above.</summary>
    static double Parting(int a, int b)
    {
        if (a == b)
            return a switch { A => 1, B => 2.5, C => 2, D => 0.7, E => 1.4, _ => 0 };
        if (a is A or B or C && b is A or B or C)
            return 1;
        return a is D or E && b is D or E ? 0.7 : 0;
    }

    /// <summary>The way between two points of the tree.</summary>
    static double Between(WeatherPoint a, WeatherPoint b)
        => a.Kind == b.Kind ? Math.Abs(a.Level - b.Level) : a.Level + b.Level - 2 * Math.Min(Math.Min(a.Level, b.Level), Parting(a.Kind, b.Kind));

    static void Same(WeatherPoint expected, WeatherPoint actual) => Assert.True(Between(expected, actual) < 1e-12, $"expected {expected}, got {actual}");

    /// <summary>Any point of the tree, by a number of the test's own.</summary>
    static WeatherPoint Any(System.Random random)
    {
        var kind = random.Next(Kinds.Length);
        return At(kind, random.NextDouble() * Steps.Full(kind));
    }

    /// <summary>The point moved by at most <paramref name="step"/> along its way.</summary>
    static WeatherPoint Moved(System.Random random, WeatherPoint point, double step)
        => point with { Level = Math.Max(0, Math.Min(Steps.Full(point.Kind), point.Level + (random.NextDouble() * 2 - 1) * step)) };

    [Theory]
    [InlineData(Clear, 0, 0.5, 0)]
    [InlineData(A, 0.5, 1.5, 1)]
    [InlineData(B, 1.5, 3.5, 2.5)]
    [InlineData(C, 1.5, 2.5, 2)]
    [InlineData(D, 0.5, 0.9, 0.7)]
    [InlineData(E, 0.9, 1.9, 1.4)]
    public void AStepLiesAfterTheOnesItEasesToAndIsFullInItsMiddle(int kind, double start, double end, double full)
    {
        Assert.Equal(start, Steps.Start(kind), 1e-12);
        Assert.Equal(end, Steps.End(kind), 1e-12);
        Assert.Equal(full, Steps.Full(kind), 1e-12);
    }

    [Fact]
    public void TheWaysRunFromTheClearSkyUp()
    {
        Assert.Equal(Clear, Steps.Root);
        Assert.Equal([A, B], Steps.Chain(B).ToArray());
        Assert.Equal([D, E], Steps.Chain(E).ToArray());
        Assert.Empty(Steps.Chain(Clear).ToArray());
        Assert.Equal([A, -1, Clear, A, Clear, D], Enumerable.Range(0, Kinds.Length).Select(Steps.Parent));
    }

    [Theory]
    [InlineData(0, Clear, 0)]
    [InlineData(0.4999, Clear, 0)]
    [InlineData(0.5, A, 0)]
    [InlineData(0.75, A, 0.5)]
    [InlineData(1, A, 1)]
    [InlineData(1.4999, A, 1)]
    [InlineData(1.5, B, 0)]
    [InlineData(2, B, 0.5)]
    [InlineData(2.5, B, 1)]
    public void APointShowsTheStepItIsInAndHowFarUpItItIs(double level, int shown, double intensity)
    {
        Assert.Equal(shown, Steps.Shown(At(B, level)));
        Assert.Equal(intensity, Steps.Intensity(At(B, level)), 1e-12);
    }

    [Fact]
    public void NoFrontIsNothing()
    {
        Assert.Equal(Steps.Nothing, Steps.Together([], [], out var winner));
        Assert.Equal(-1, winner);
        Assert.Equal(Steps.Nothing, Steps.Together([At(B, 0), At(D, 0)], [0.1, 0.2], out winner));
        Assert.Equal(-1, winner);
    }

    [Fact]
    public void OfSeveralFrontsOnOneWayTheFurthestShowsAndTheFirstOfEquals()
    {
        // However strong the lighter one is: it doesn't make heavy rain light.
        Same(At(B, 2.2), Steps.Together([At(A, 1.4), At(B, 2.2), At(B, 1.7)], [1, 0.3, 0.2], out var winner));
        Assert.Equal(1, winner);
        Same(At(B, 1.8), Steps.Together([At(B, 1.8), At(B, 1.8)], [0.5, 0.5], out winner));
        Assert.Equal(0, winner);
    }

    [Fact]
    public void AFrontShowsNoFurtherThanTheMiddleOfItsStep()
    {
        Same(At(B, 2.5), Steps.Together([At(B, 3.4)], [1], out _));
        // A's middle is 1, so the one that has just begun its own step is the further one.
        Same(At(B, 1.6), Steps.Together([At(A, 1.5), At(B, 1.6)], [1, 0.5], out var winner));
        Assert.Equal(1, winner);
    }

    [Theory]
    // Of another way: whole against one with seven tenths of its strength, half with 0.85, nothing left as strong as itself.
    [InlineData(B, 2, 0.8, E, 1.4, 0.4, 2)]
    [InlineData(B, 2, 0.8, E, 1.4, 0.56, 2)]
    [InlineData(B, 2, 0.8, E, 1.4, 0.68, 1)]
    [InlineData(B, 3.4, 0.8, E, 1.4, 0.68, 1.25)]
    // The stronger one, not the heavier one.
    [InlineData(D, 0.6, 0.6, B, 2.4, 0.3, 0.6)]
    // B and C share A, whose middle is 1: they bring each other down to it and no further.
    [InlineData(B, 2, 0.8, C, 2, 0.68, 1.5)]
    [InlineData(C, 2, 0.8, B, 2.5, 0.68, 1.5)]
    public void AFrontOfAnotherWayNearlyAsStrongBringsTheStrongestDownToTheirCommonStep(int top, double level, double strength, int other, double otherLevel, double otherStrength, double expected)
    {
        Same(At(top, expected), Steps.Together([At(top, level), At(other, otherLevel)], [strength, otherStrength], out var winner));
        Assert.Equal(0, winner);
        Same(At(top, expected), Steps.Together([At(other, otherLevel), At(top, level)], [otherStrength, strength], out winner));
        Assert.Equal(1, winner);
    }

    [Fact]
    public void TwoAsStrongAsEachOtherMeetAtTheirCommonStep()
    {
        Same(At(A, 1), Steps.Together([At(B, 2), At(C, 2)], [0.8, 0.8], out _));
        Same(Steps.Nothing, Steps.Together([At(B, 2), At(E, 1.4)], [0.8, 0.8], out var winner));
        Assert.Equal(-1, winner);
        // Two of one way against a third: it holds the nearer one down more, and the further of what is left shows.
        Same(At(B, 1), Steps.Together([At(B, 2), At(A, 0.9), At(E, 1.4)], [0.8, 0.8, 0.68], out _));
    }

    [Theory]
    // Past the clear sky's half unit the upper one alone shows.
    [InlineData(E, 0.5, B, 2.5, E, 0.5)]
    [InlineData(E, 1.4, B, 2.5, E, 1.4)]
    // Under a quarter the lower one gives way evenly, from a quarter on the upper one comes in at twice the pace.
    [InlineData(E, 0, B, 2, B, 2)]
    [InlineData(E, 0.125, B, 2, B, 1)]
    [InlineData(E, 0.25, B, 2, B, 0)]
    [InlineData(E, 0.375, B, 2, E, 0.25)]
    // Over nothing it is itself, and over next to nothing nearly: there is no more to give way than there is.
    [InlineData(E, 0.125, Clear, 0, E, 0.125)]
    [InlineData(E, 0.375, Clear, 0, E, 0.375)]
    [InlineData(E, 0.05, B, 0.1, B, 0.05)]
    [InlineData(E, 0.15, B, 0.1, E, 0.1)]
    [InlineData(E, 0.2, B, 0.1, E, 0.2)]
    // B over C: A's middle (1) is common to both, its end is 1.5.
    [InlineData(B, 0.8, C, 2, C, 2)]
    [InlineData(B, 0.8, C, 0.7, B, 0.8)]
    [InlineData(B, 1, C, 2, C, 2)]
    [InlineData(B, 1.125, C, 2, C, 1.5)]
    [InlineData(B, 1.25, C, 2, A, 1)]
    [InlineData(B, 1.375, C, 2, B, 1.25)]
    [InlineData(B, 1.5, C, 2, B, 1.5)]
    [InlineData(B, 1.125, C, 0.6, B, 1.125)]
    [InlineData(B, 1.05, C, 1.1, C, 1.05)]
    [InlineData(B, 1.15, C, 1.1, B, 1.1)]
    // On one way the further one counts.
    [InlineData(A, 0.7, B, 2, B, 2)]
    [InlineData(A, 0.7, A, 0.6, A, 0.7)]
    public void OneLayerOverAnotherShowsAloneAndEasesInOverIt(int upper, double upperLevel, int lower, double lowerLevel, int expected, double level)
        => Same(At(expected, level), Steps.Over(At(upper, upperLevel), At(lower, lowerLevel)));

    [Theory]
    [InlineData(B, 2.5, B, 1.5, 0.25, B, 1.75)]
    [InlineData(B, 2, A, 0.8, 0.5, B, 1.4)]
    // B at 2 and C at 2 part at 1: alike they meet there; three quarters of B stay half of its way past it.
    [InlineData(B, 2, C, 2, 0.5, A, 1)]
    [InlineData(B, 2, C, 2, 0.75, B, 1.5)]
    [InlineData(B, 2, C, 2, 0.25, C, 1.5)]
    // Of two ways that part at the clear sky.
    [InlineData(B, 2, E, 1, 0.5, B, 0.5)]
    [InlineData(B, 2, E, 1, 0.2, E, 0.4)]
    [InlineData(B, 2, Clear, 0, 0.3, B, 0.6)]
    [InlineData(B, 2, E, 1, 1, B, 2)]
    public void TheMeanOfTwoLiesOnTheWayBetweenThem(int a, double levelA, int b, double levelB, double weight, int expected, double level)
        => Same(At(expected, level), Steps.Mean([At(a, levelA), At(b, levelB)], [weight, 1 - weight]));

    [Fact]
    public void TheMeanIsThePointWithTheLeastSumOfSquares()
    {
        var random = new System.Random(1);
        // Every point of the tree, 0.01 apart.
        var all = Enumerable.Range(0, Kinds.Length).SelectMany(kind => Enumerable.Range(0, (int)(Steps.Full(kind) * 100) + 1).Select(level => At(kind, level / 100.0))).ToArray();
        for (var i = 0; i < 300; i++)
        {
            var points = Enumerable.Range(0, 1 + random.Next(4)).Select(_ => Any(random)).ToArray();
            var weights = points.Select(_ => random.NextDouble()).ToArray();
            weights = [.. weights.Select(weight => weight / weights.Sum())];
            double Sum(WeatherPoint at) => points.Zip(weights).Sum(point => point.Second * Between(point.First, at) * Between(point.First, at));
            var mean = Steps.Mean(points, weights);
            Assert.True(Sum(mean) <= all.Min(Sum) + 1e-12, $"{mean} for {string.Join(", ", points)} by {string.Join(", ", weights)}");
        }
    }

    [Fact]
    public void APointIsTheSameByEveryKindItLiesOnTheWayTo()
    {
        // B at 0.8 is C at 0.8 is A at 0.8; what is made of it must not hang on the name.
        var random = new System.Random(3);
        for (var i = 0; i < 20_000; i++)
        {
            var (any, other, third, named) = (Any(random), Any(random), Any(random), random.Next(Kinds.Length));
            var point = any with { Level = Math.Min(any.Level, Parting(any.Kind, named)) };
            var same = At(named, point.Level);
            Assert.Equal((Steps.Shown(point), Steps.Intensity(point)), (Steps.Shown(same), Steps.Intensity(same)));
            Same(Steps.Over(point, other), Steps.Over(same, other));
            Same(Steps.Over(other, point), Steps.Over(other, same));
            Same(Steps.Mean([point, other, third], [0.4, 0.35, 0.25]), Steps.Mean([same, other, third], [0.4, 0.35, 0.25]));
        }
    }

    [Fact]
    public void ASmallChangeMakesASmallChangeEverywhere()
    {
        // The property the whole weather stands on (WX8): however the weathers meet, nothing jumps on the tree.
        var random = new System.Random(2);
        const double step = 1e-4;
        for (var i = 0; i < 20_000; i++)
        {
            WeatherPoint[] was = [Any(random), Any(random), Any(random)];
            WeatherPoint[] now = [.. was.Select(point => Moved(random, point, step))];

            // Fronts, each as far up its way as it is strong.
            var strong = was.Select(_ => 0.01 + random.NextDouble() * 0.99).ToArray();
            var stronger = strong.Select(strength => Math.Max(0.01, Math.Min(1, strength + (random.NextDouble() * 2 - 1) * step))).ToArray();
            WeatherPoint[] Fronts(double[] strengths) => [.. was.Zip(strengths, (point, strength) => point with { Level = Steps.End(point.Kind) * strength })];
            Small(40, Steps.Together(Fronts(strong), strong, out _), Steps.Together(Fronts(stronger), stronger, out _));
            Small(12, Steps.Over(was[0], was[1]), Steps.Over(now[0], now[1]));
            var weights = was.Select(_ => random.NextDouble()).ToArray();
            weights = [.. weights.Select(weight => weight / weights.Sum())];
            Small(1, Steps.Mean(was, weights), Steps.Mean(now, weights));
            double[] shifted = [weights[0] + step * weights[1], weights[1] - step * weights[1], weights[2]];
            Small(6, Steps.Mean(was, weights), Steps.Mean(was, shifted));

            void Small(double times, WeatherPoint before, WeatherPoint after)
                => Assert.True(Between(before, after) <= times * step + 1e-12, $"{before} became {after} from {string.Join(", ", was)} to {string.Join(", ", now)}");
        }
    }
}
