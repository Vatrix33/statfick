using System.Numerics;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The premise of the paper doll's fixtures (<see cref="DollScreenFixtures"/>), as <see cref="HeroScreenFixturesTests"/>
/// holds it for the hero screens': where the headless compositor's pointer rests on a page Chromium's references are
/// captured from (1200 device px down and right of its corner) nothing lights, so the fixture drawn with the engine's
/// pointer there is the fixture drawn without it, pixel for pixel (the open tooltip's too: it takes no pointer there).
/// GM2's fixtures of the empty doll (<see cref="SheetScreenFixtures"/>) are held to it as well, the step having
/// changed their slots.
/// </summary>
[Collection("GPU")]
public class DollScreenFixturesTests(GpuFixture gpu)
{
    const float CompositorPointer = 1200;

    public static TheoryData<string> Names
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var fixture in Fixtures)
                data.Add(fixture.Name);
            return data;
        }
    }

    /// <summary>The step's fixtures and GM2's three of the empty doll.</summary>
    static IEnumerable<GameScreenFixture> Fixtures =>
        new DollScreenFixtures().Fixtures.Concat(new SheetScreenFixtures().Fixtures.Where(f => f.Name.Contains("-doll-")));

    [Theory]
    [MemberData(nameof(Names))]
    public void TheCompositorsPointerLightsNothing(string name)
    {
        var fixture = Fixtures.Single(f => f.Name == name);
        foreach (var scale in GameScreenFixtures.Scales)
        {
            var at = new Vector2(CompositorPointer / scale);
            if (at.X >= fixture.Width || at.Y >= fixture.Height)
                continue;
            using var harness = GameScreenFixtures.Build(fixture, scale);
            var (width, height) = ((int)MathF.Round(fixture.Width * scale), (int)MathF.Round(fixture.Height * scale));
            harness.Wait(0.5);
            var without = GameScreenTests.Render(gpu.Device, harness, width, height);
            harness.Move(at);
            harness.Wait(0.5);
            var with = GameScreenTests.Render(gpu.Device, harness, width, height);
            var differing = 0;
            for (var i = 0; i < with.Pixels.Length; i += 4)
                if (with.Pixels[i] != without.Pixels[i] || with.Pixels[i + 1] != without.Pixels[i + 1] || with.Pixels[i + 2] != without.Pixels[i + 2])
                    differing++;
            Assert.True(differing == 0, $"{name} at {scale}: the compositor's pointer at {at} (CSS px) lights {differing} pixels");
        }
    }

    /// <summary>
    /// The user's Q111 mask (<see cref="DollScreenFixtures.EmptySlotBorders"/>, a <see cref="GameScreenFixtures.BorderOnly"/>
    /// selector): each empty slot's border alone, its four sides and its corners, never what the button holds.
    /// </summary>
    [Fact]
    public void TheEmptySlotsMaskIsTheirBordersAlone()
    {
        var fixture = new SheetScreenFixtures().Fixtures.Single(f => f.Name == "sheet-doll-dark");
        foreach (var scale in GameScreenFixtures.Scales)
        {
            using var harness = GameScreenFixtures.Build(fixture, scale);
            var boxes = GameScreenFixtures.MaskBoxes(harness.Document, [DollScreenFixtures.EmptySlotBorders]);
            bool Masked(float x, float y) => boxes.Any(b => b.Contains(new Vector2(x, y)));
            var buttons = harness.Document.QuerySelectorAll(".equipment-slot-empty-button").ToList();
            Assert.Equal(5, buttons.Count);
            foreach (var button in buttons)
            {
                var r = button.GetBoundingClientRect();
                var (left, top, right, bottom) = (r.Left * scale, r.Top * scale, r.Right * scale, r.Bottom * scale);
                var (x, y) = ((left + right) / 2, (top + bottom) / 2);
                // The sides (a 1 px border), and the corners as far as the 2 px radius reaches, past the sides' bands.
                Assert.True(Masked(x, top + 0.5f) && Masked(x, bottom - 0.5f) && Masked(left + 0.5f, y) && Masked(right - 0.5f, y)
                    && Masked(left + 2.3f * scale, top + 2.3f * scale) && Masked(right - 2.3f * scale, top + 2.3f * scale)
                    && Masked(right - 2.3f * scale, bottom - 2.3f * scale) && Masked(left + 2.3f * scale, bottom - 2.3f * scale), $"{scale}: a side or a corner of {r} unmasked");
                Assert.False(Masked(x, y) || Masked(left + 8 * scale, top + 8 * scale) || Masked(right - 8 * scale, bottom - 8 * scale), $"{scale}: inside {r} masked");
            }
        }
    }

    /// <summary>
    /// The user's Q120 mask (<see cref="DollScreenFixtures.PageBarStrip"/>): in the narrow doll's two fixtures and no other,
    /// the page's horizontal scrollbar's strip alone, the window's width along its bottom, the page above it compared.
    /// </summary>
    [Fact]
    public void ThePageBarsMaskIsItsStripAloneInTheNarrowDoll()
    {
        Assert.Equal(["doll-narrow-dark", "doll-narrow-light"],
            GameScreenFixtures.All.Where(f => f.Masks?.Contains(DollScreenFixtures.PageBarStrip) == true).Select(f => f.Name).Order(StringComparer.Ordinal));
        foreach (var fixture in new DollScreenFixtures().Fixtures.Where(f => f.Name.StartsWith("doll-narrow-", StringComparison.Ordinal)))
            foreach (var scale in GameScreenFixtures.Scales)
            {
                using var harness = GameScreenFixtures.Build(fixture, scale);
                var bar = Assert.Single(GameScreenFixtures.MaskBoxes(harness.Document, [DollScreenFixtures.PageBarStrip]));
                var (width, height) = (MathF.Round(fixture.Width * scale), MathF.Round(fixture.Height * scale));
                var thick = harness.Document.Layout.Viewport.HorizontalScrollbar;
                Assert.InRange(thick, 9 * scale, 11 * scale);
                Assert.Equal((0f, height - thick - 1, width, height), (bar.Left, bar.Top, bar.Right, bar.Bottom));
            }
    }
}
