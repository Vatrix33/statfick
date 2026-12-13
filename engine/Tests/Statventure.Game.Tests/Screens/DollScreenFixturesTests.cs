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
}
