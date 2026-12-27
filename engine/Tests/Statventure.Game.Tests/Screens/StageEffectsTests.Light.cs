using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.Imaging;
using Statventure.Render3D;
using Statventure.Scene;

namespace Statventure.Game.Tests;

/// <summary>The light a strong spell throws on sky and ground (GM7 step D2, the user's GM7-56).</summary>
public partial class StageEffectsTests
{
    static readonly StagePart.Light Warm = new() { At = .1, Lasts = 1, Colour = "#c04020", Horizon = "#ffc060", Share = .6f, Comes = .3, Goes = .4 };

    static Statventure.UI.Dom.UiElement? Sky(StagedBattle b) => b.H.Document.QuerySelector("#battle-scenery > div");

    /// <summary>How far the sky turns now.</summary>
    static float Lit(StagedBattle b) => Sky(b) is { } sky ? float.Parse(sky.GetStyle("opacity")!, CultureInfo.InvariantCulture) : 0;

    static (Vector4 Colour, float Share) Ground(StagedBattle b) => b.Figures.Scene!.Root.Child("ground")!.Attachments.OfType<ModelInstance>().Single().Tint;

    static readonly StagePart.Light Cool = Warm with { Colour = "#2040c0", Horizon = null, At = 0 };

    // The sky's two colours in each of some frames, high above and where it meets the ground: each goes over by itself, and never by a leap.
    static void GoesOver(List<string> seen, string from, string to)
    {
        Assert.Equal(($"linear-gradient({from} 47%)", $"linear-gradient({to} 47%)"), (seen[0], seen[^1]));
        Assert.All([0, 1], end =>
        {
            var colours = seen.Select(both => Colors.FromHex(Hex().Matches(both)[end].Value)).ToList();
            Assert.True(colours.Distinct().Count() > 10);
            Assert.All(colours.Zip(colours.Skip(1)), pair => Assert.InRange(Vector4.Distance(pair.First, pair.Second), 0, .12f));
        });
    }

    [GeneratedRegex("#[0-9a-f]{6}")]
    private static partial Regex Hex();

    // How far the sky turns in each frame while something is to be seen, and never by a leap.
    static List<float> Shares(StagedBattle b, int frames, Action<int>? each = null)
    {
        List<float> shares = [Lit(b)];
        for (var i = 0; i < frames; i++)
        {
            each?.Invoke(i);
            b.H.Frame();
            shares.Add(Lit(b));
            // The ground goes with it, a little less far.
            Assert.InRange(Ground(b).Share - shares[^1] * .8f, -.001f, .001f);
        }
        // (The quickest there may be: the whole way in a fifth of a second, soft at both ends.)
        Assert.All(shares.Zip(shares.Skip(1)), pair => Assert.InRange(MathF.Abs(pair.Second - pair.First), 0, .13f));
        return shares;
    }

    [Fact]
    public void ALightTurnsSkyAndGroundAndNothingElseAndIsGoneAgain()
    {
        using var data = Data(("hit", Once(Seen(every: .5), Warm)));
        using var b = Fought(data);
        Report(b, Struck("player", "enemy-1"));
        Until(b, () => b.Figures.Effects.Count > 0);
        var shares = Shares(b, 75);
        // It begins at its time, comes in three tenths of a second, softly, stays, and has gone at its end.
        Assert.All(shares.Take(6), share => Assert.Equal(0, share));
        Assert.InRange(shares[9], .01f, .08f);
        Assert.InRange(shares[15], .25f, .35f);
        Assert.All(shares.Skip(25).Take(17), share => Assert.Equal(.6f, share, 3));
        Assert.InRange(shares[54], .2f, .4f);
        Assert.All(shares.Skip(67), share => Assert.Equal(0, share));
        Assert.Null(Sky(b));
        Assert.Equal(default, Ground(b));
        Rest(b);
        // In the middle of it: under the figures' picture, in its own two colours. No figure leans.
        Report(b, Struck("player", "enemy-1"));
        Until(b, () => Lit(b) > .59f);
        var scenery = b.H.Document.QuerySelector("#battle-scenery")!;
        Assert.Equal(["div", "surface", "surface"], scenery.ElementChildren.Select(child => child.Tag));
        Assert.Equal("linear-gradient(#c04020, #ffc060 47%)", Sky(b)!.GetStyle("background"));
        Assert.True(Vector4.Distance(Colors.LinearFromHex("#c04020"), Ground(b).Colour) < 1e-4f);
        Assert.All(b.Figures.All, figure => Assert.Equal(0, figure.Actor.Tint.Share));
        // Skipped, it isn't seen; one that is seen as the battle is sped up goes on to its end.
        b.Stage.Pace.Fast = true;
        Report(b, Struck("player", "enemy-1"));
        Assert.Equal(0, Shares(b, 90)[^1]);
        Report(b, Struck("player", "enemy-1"));
        Assert.All(Shares(b, 40), share => Assert.Equal(0, share));
    }

    [Fact]
    public void AsItIsPaintedTheFiguresThePlatesAndTheDrawingsKeepTheirColours()
    {
        using var data = Data(("hit", Once(Seen(every: 3) with { Size = 3, Place = new(0, 1.2f, .5f) })));
        using var b = Fought(data);
        Report(b, Struck("player", "enemy-1"));
        Until(b, () => b.Figures.Effects.Count > 0);
        b.H.Document.UpdateLayout();
        var stage = b.H.Document.QuerySelector("#battle-stage")!.GetBoundingClientRect();
        var (left, top) = ((int)stage.X, (int)stage.Y);
        RgbaImage Painted(StageLight.Seen light, float daylight = 1)
        {
            b.Figures.Light.Daylight = daylight;
            b.Figures.Shine(light);
            b.Figures.Scene!.Refresh();
            b.H.Document.UpdateLayout();
            return b.Paint(1440, 950);
        }
        static (int R, int G, int B) At(RgbaImage image, int x, int y) => (image.Pixels[(y * image.Width + x) * 4], image.Pixels[(y * image.Width + x) * 4 + 1], image.Pixels[(y * image.Width + x) * 4 + 2]);
        static int Apart((int R, int G, int B) a, (int R, int G, int B) b) => Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B)));
        var blue = new Vector4(0, 0, 1, 1);
        var plain = Painted(default);
        var lit = Painted(new(blue, blue, .5f));
        // Half way from the old sky, high above (between whatever is written there), and from the grass before everybody's feet by four tenths.
        var (sky, grass) = ((left + (int)stage.Width / 2, top + 60), (left + (int)stage.Width / 2, top + (int)stage.Height - 12));
        var (was, now) = (At(plain, sky.Item1, sky.Item2), At(lit, sky.Item1, sky.Item2));
        Assert.InRange(Apart(now, (was.R / 2, was.G / 2, (was.B + 255) / 2)), 0, 3);
        (was, now) = (At(plain, grass.Item1, grass.Item2), At(lit, grass.Item1, grass.Item2));
        Assert.InRange(Apart(now, ((int)(was.R * .6), (int)(was.G * .6), (int)(was.B * .6 + 102))), 0, 3);
        // What is neither: the plates' bars, the drawing before a figure.
        var kept = new List<(int X, int Y)>();
        foreach (var id in new[] { "player", "enemy-2" })
        {
            var bar = b.Stage.Actors[id].Part("hp").GetBoundingClientRect();
            kept.Add(((int)(bar.X + 3), (int)(bar.Y + bar.Height / 2)));
        }
        var foe = b.Figures.FeetOf("enemy-1", true)!.Value;
        kept.Add((left + (int)foe.X - 6, top + (int)(foe.Y - 1.1f * BattleView.Metre * b.Figures.Of("enemy-1")!.Place.Scale)));
        Assert.All(kept, at => Assert.InRange(Apart(At(plain, at.X, at.Y), At(lit, at.X, at.Y)), 0, 1));
        Assert.True(At(plain, kept[^1].X, kept[^1].Y) is (> 200, < 40, < 40));
        // And the figures: whatever is before the sky and isn't there without them, but for their edges. (Before the ground there are their shadows too, which lean with it.)
        void Stand(bool so)
        {
            foreach (var figure in b.Figures.All)
                figure.Hidden = !so;
        }
        Stand(false);
        var bare = Painted(default);
        Stand(true);
        var (bodies, changed) = (0, 0);
        for (var y = top + 60; y < top + (int)stage.Height - 60; y++)
            for (var x = left + 40; x < left + (int)stage.Width - 40; x++)
            {
                bool Body(int across, int down) => At(bare, x + across, y + down) is var behind && behind.B >= behind.G && Apart(At(plain, x + across, y + down), behind) > 24;
                if (!Body(0, 0) || !Body(-3, 0) || !Body(3, 0) || !Body(0, -3) || !Body(0, 3))
                    continue;
                bodies++;
                if (Apart(At(plain, x, y), At(lit, x, y)) > 1)
                    changed++;
            }
        // (Where a blade crosses a shield there is an edge within a body, half of it sky: a dozen points.)
        Assert.True(bodies > 1500 && changed < bodies / 100, $"{changed} of {bodies} points of the figures changed");
        // Where the stage is dark by itself, the light is as much darker.
        var night = Painted(new(blue, blue, 1), .25f);
        Assert.InRange(Apart(At(night, sky.Item1, sky.Item2), (0, 0, 64)), 0, 2);
        // And without it all is as it was.
        Assert.Equal(plain.Pixels, Painted(default).Pixels);
    }

    [Fact]
    public void TwoLightsAreNoStrongerThanOneAndTheNextGoesOnWhereTheLastOneGoes()
    {
        using var data = Data(("hit", Once(Warm with { At = 0 })), ("miss", Once(Cool)), ("critical", Once(Cool with { Share = .2f })));
        using var b = Fought(data);
        void Now(string whom, string name) => PlayNow(b, whom, name);
        // At two at once, a moment apart: as strong as one, never more.
        Now("enemy-1", "hit");
        var one = Shares(b, 75);
        Now("enemy-1", "hit");
        var shares = Shares(b, 80, i =>
        {
            if (i == 5)
                Now("enemy-2", "hit");
        });
        Assert.Equal(.6f, shares.Max(), 3);
        // It goes with the second one, just as that one would by itself.
        Assert.All(shares.Skip(45).Zip(one.Skip(40)), pair => Assert.Equal(pair.Second, pair.First, 2));
        Assert.Equal(0, shares[^1]);
        // The next one begins as the last one begins to go: it neither sinks between them nor grows.
        Now("enemy-1", "hit");
        shares = Shares(b, 110, i =>
        {
            if (i == 37)
                Now("enemy-1", "hit");
        });
        Assert.All(shares.Skip(20).Take(50), share => Assert.InRange(share, .585f, .601f));
        Assert.Equal(0, shares[^1]);
        // Of another colour: it goes over from the one to the other. The one has no colour of its own where the sky meets the ground.
        Now("enemy-1", "hit");
        List<string> seen = [];
        Shares(b, 66, i =>
        {
            if (i == 37)
                Now("enemy-1", "miss");
            seen.Add(Sky(b)?.GetStyle("background") ?? "");
        });
        GoesOver(seen[36..], "#c04020, #ffc060", "#2040c0, #2040c0");
        // A weak one beside a strong one: between the two.
        Until(b, () => Lit(b) == 0 && b.Figures.Effects.Count == 0);
        Now("enemy-1", "hit");
        Now("enemy-2", "critical");
        Assert.InRange(Shares(b, 40)[30], .3f, .5f);
    }

    /// <summary>What strikes eight throws eight lights: they come and go as one does, begun together or one after another.</summary>
    [Fact]
    public void EightLightsComeAndGoNoQuickerThanOne()
    {
        using var data = Data(("hit", Once(Warm with { At = 0 })));
        using var b = Fought(data);
        List<float> Course(int count, int apart) => Shares(b, 100, i =>
        {
            for (var k = 0; k < count; k++)
                if (i == 5 + k * apart)
                    PlayNow(b, $"enemy-{1 + k % 2}", "hit");
            Assert.InRange(b.Figures.Effects.Count, i is > 40 and < 60 ? count : 0, count);
        });
        static (float Up, float Down) Quickest(List<float> shares) => shares.Zip(shares.Skip(1), (a, b) => b - a) is var steps ? (steps.Max(), -steps.Min()) : default;
        var one = Course(1, 0);
        var (up, down) = Quickest(one);
        Assert.Equal((.6f, 0), (MathF.Round(one.Max(), 3), one[^1]));
        // In the same moment: the very same light.
        Assert.All(Course(8, 0).Zip(one), pair => Assert.Equal(pair.Second, pair.First, 3));
        // A moment apart, as a spell strikes one after another: it stays longer, and is as gentle.
        var eight = Course(8, 3);
        Assert.Equal((.6f, 0), (MathF.Round(eight.Max(), 3), eight[^1]));
        Assert.Equal(one.Count(share => share > .59f) + 21, eight.Count(share => share > .59f));
        var (upAll, downAll) = Quickest(eight);
        Assert.InRange(upAll, 0, up + .002f);
        Assert.InRange(downAll, 0, down + .002f);
    }

    // One of the test's entries on a fighter, now.
    static void PlayNow(StagedBattle b, string whom, string name) => BattleLooksFilms.PlayEffect(b.Figures.Effects, [name], whom, "player", false, false, false, null, false);

    [Fact]
    public void ALightThatIsCutOffGoesSoftlyAndOneThatRepeatsStays()
    {
        using var data = Data(("status-burning", Again(2, Warm with { At = 0, Lasts = 2 })), ("status-soaked", Again(.5, Warm with { At = 0, Lasts = 5 })), ("hit", Once(Warm with { At = 0, Lasts = 3 })), ("miss", Once(Cool with { Lasts = 2 })));
        using var b = Fought(data);
        void Bears(params string[] statuses)
        {
            b.S.Battle.Find("enemy-1")!.Effects = [.. statuses.Select(status => Status(status))];
            b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        }
        // Its colour goes over to the next one's as softly.
        Bears("burning");
        Shares(b, 30);
        Bears();
        PlayNow(b, "enemy-1", "miss");
        List<string> seen = [];
        Shares(b, 40, _ => seen.Add(Sky(b)!.GetStyle("background")!));
        GoesOver(seen, "#c04020, #ffc060", "#2040c0, #2040c0");
        Rest(b);
        Until(b, () => Lit(b) == 0 && b.Figures.Effects.Count == 0);
        // Whatever ends it: a status that ends, whoever bears it gone.
        foreach (var gone in new[] { false, true })
        {
            Bears("burning");
            Assert.Equal(.6f, Shares(b, 30)[^1], 3);
            if (gone)
                b.Figures.Remove("enemy-1");
            else
                Bears();
            Assert.Empty(On(b, "enemy-1"));
            var shares = Shares(b, 40);
            Assert.True(shares[3] > .5f);
            Assert.InRange(shares[12], .2f, .4f);
            Assert.All(shares.Skip(25), share => Assert.Equal(0, share));
            Assert.Null(Sky(b));
        }
        // One that is longer than what repeats begins anew each time and is seen to stay.
        b.S.Battle.Find("enemy-2")!.Effects = [Status("soaked")];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        Assert.All(Shares(b, 150).Skip(20), share => Assert.InRange(share, .585f, .601f));
    }

    [Fact]
    public void WithoutMovementOrWithThePageLeftThereIsNoLight()
    {
        using var data = Data(("hit", Once(Seen(every: 1), Warm with { At = 0, Lasts = 3 })), ("miss", Once(Cool with { Lasts = 3 })), ("status-burning", Again(4, Warm with { At = 0, Lasts = 4, Goes = 2 })));
        using var b = Fought(data);
        void Moves(bool so) => b.H.Document.Styles.SetEnvironment(b.H.Document.Styles.Environment with { ReducedMotion = !so });
        Moves(false);
        Report(b, Struck("player", "enemy-1"));
        Until(b, () => b.Figures.Effects.Count > 0);
        for (var i = 0; i < 20; i++, b.H.Frame())
            Assert.Null(Sky(b));
        Moves(true);
        // Switched off, left, and the battle over, in the middle of one, or while one goes that was cut off: it is gone at once, and doesn't come back.
        foreach (var goes in new[] { true, false })
        {
            Ends(b, goes, () => Moves(false));
            Ends(b, goes, b.Stage.Close);
            using var over = Fought(data);
            Ends(over, goes, over.Figures.Clear);
        }
    }

    static void Ends(StagedBattle b, bool goes, Action end)
    {
        Rest(b);
        Until(b, () => b.Figures.Effects.Count == 0);
        if (goes)
            Burns(b, true);
        else
            Report(b, Struck("player", "enemy-1"));
        Until(b, () => Lit(b) > .5f);
        if (goes)
        {
            Burns(b, false);
            b.H.Frame();
            Assert.True(Lit(b) > .5f && b.Figures.Effects.Count == 0);
        }
        end();
        if (b.Stage.Unmoved)
            b.H.Frame();
        Assert.Null(Sky(b));
        if (b.Figures.Scene is not null)
            Assert.Equal(default, Ground(b));
        b.H.Document.Styles.SetEnvironment(b.H.Document.Styles.Environment with { ReducedMotion = false });
        b.Stage.Open();
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
        for (var i = 0; i < 20; i++, b.H.Frame())
            Assert.Null(Sky(b));
        // The next one comes out of the dark, as ever, and in its own colour. (With the figures gone there is no stage any more.)
        if (b.Figures.Scene is null)
            return;
        PlayNow(b, "enemy-1", "miss");
        Assert.InRange(Shares(b, 5)[^1], .01f, .3f);
        Assert.Equal("linear-gradient(#2040c0, #2040c0 47%)", Sky(b)!.GetStyle("background"));
        b.Figures.Effects.Clear();
    }

    static void Burns(StagedBattle b, bool so)
    {
        b.S.Battle.Find("enemy-2")!.Effects = so ? [Status("burning")] : [];
        b.Stage.Render(b.S.Battle, null, b.S.Battle.Current);
    }
}
