using System.Numerics;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Packs;
using Statventure.Tests.Records;
using Statventure.UI;

namespace Statventure.Tests.Ui;

/// <summary>The record of what moves in a painted picture (GM6-115; <see cref="PictureMoves"/>): its fixtures, and what its check refuses.</summary>
public class PictureMovesTests
{
    /// <summary>Every kind of layer, every field set.</summary>
    internal static PictureMoves Full() => new()
    {
        Size = new(1920, 1350),
        Layers =
        [
            new PictureLayer.Still(new(379, 327, 660, 483), new(570, 0)),
            new PictureLayer.Flame(new(380, 359, 659, 475), new(277, 227), 472, 107.5f, 0.9f),
            new PictureLayer.Steam(new(786.4f, 472.6f), 15, 111, "#cec5b8", 0.42f),
            new PictureLayer.Rising(new(513.3f, 422.6f), 78, 93, 19, "#ff8a2c"),
            new PictureLayer.Struck(new(993.5f, 493.1f), 111),
        ],
        Lights = [new(0.16f, 1), new(0.09f, 0.6f)],
        Map = new(320, 225),
    };

    [Fact]
    public void TheFixturesAreRecorded()
    {
        RecordFixtures.Ensure("every-layer", Full());
        RecordFixtures.Ensure("nothing", new PictureMoves { Size = new(32, 22) });
    }

    [Fact]
    public void ASoundOneHasNoProblems()
    {
        Assert.Empty(RecordChecks.Check(Full()));
        Assert.Empty(RecordChecks.Check(new PictureMoves { Size = new(32, 22) }));
    }

    /// <summary>What can't be drawn is refused at the field it is in.</summary>
    [Fact]
    public void WhatCantBeDrawnIsRefused()
    {
        static PictureMoves With(PictureLayer layer) => Full() with { Layers = [layer] };
        var (place, on) = (new Vector4(1, 2, 3, 4), new Vector2(5, 6));
        Refused("size", Full() with { Size = new(0, 9) });
        Refused("size", Full() with { Size = new(9, float.NaN) });
        Refused("map", Full() with { Map = new(320, 0) });
        Refused("lights", Full() with { Lights = [.. Enumerable.Repeat(new PictureLight(0.1f, 1), 4)] });
        Refused("lights[0].strength", Full() with { Lights = [new(1.1f, 1)] });
        Refused("lights[0].quick", Full() with { Lights = [new(0.1f, -1)] });
        Refused("layers", Full() with { Layers = [.. Enumerable.Repeat(new PictureLayer.Struck(on, 1), PictureMoves.MostLayers + 1)] });
        Refused("layers[0].place", With(new PictureLayer.Still(new(3, 2, 1, 4), on)));
        Refused("layers[0].place", With(new PictureLayer.Flame(new(1, 4, 3, 4), on, 4, 2, 1)));
        Refused("layers[0].place", With(new PictureLayer.Still(new(1, 2, float.PositiveInfinity, 4), on)));
        Refused("layers[0].sheet", With(new PictureLayer.Still(place, new(-1, 0))));
        Refused("layers[0].foot", With(new PictureLayer.Flame(place, on, float.NaN, 2, 1)));
        Refused("layers[0].high", With(new PictureLayer.Flame(place, on, 4, 0, 1)));
        Refused("layers[0].strength", With(new PictureLayer.Flame(place, on, 4, 2, 2.5f)));
        Refused("layers[0].at", With(new PictureLayer.Steam(new(float.NaN, 1), 1, 1, "#ffffff", 0.5f)));
        Refused("layers[0].wide", With(new PictureLayer.Steam(on, 0, 1, "#ffffff", 0.5f)));
        Refused("layers[0].high", With(new PictureLayer.Steam(on, 1, -1, "#ffffff", 0.5f)));
        Refused("layers[0].colour", With(new PictureLayer.Steam(on, 1, 1, "white", 0.5f)));
        Refused("layers[0].much", With(new PictureLayer.Steam(on, 1, 1, "#ffffff", 1.5f)));
        Refused("layers[0].at", With(new PictureLayer.Rising(new(1, float.NaN), 1, 1, 1, "#ffffff")));
        Refused("layers[0].wide", With(new PictureLayer.Rising(on, 0, 1, 1, "#ffffff")));
        Refused("layers[0].high", With(new PictureLayer.Rising(on, 1, 0, 1, "#ffffff")));
        Refused("layers[0].count", With(new PictureLayer.Rising(on, 1, 1, PictureMoves.MostSparks + 1, "#ffffff")));
        Refused("layers[0].colour", With(new PictureLayer.Rising(on, 1, 1, 1, "#fffff")));
        Refused("layers[0].at", With(new PictureLayer.Struck(new(float.NaN, 1), 1)));
        Refused("layers[0].reach", With(new PictureLayer.Struck(on, 0)));
    }

    static void Refused(string field, PictureMoves moves)
    {
        // A limit's words may come after the record's own, about the same field.
        var problems = RecordChecks.Check(moves);
        Assert.NotEmpty(problems);
        Assert.All(problems, problem => Assert.Equal("$." + field, problem.Path.ToString()));
        Assert.False(problems[0].Message.StartsWith("must be ", StringComparison.Ordinal), $"{field}: only its limit says so");
    }

    /// <summary>A mod's damaged one is said in the mod check, as any record is.</summary>
    [Fact]
    public void TheModCheckReportsADamagedOne()
    {
        using var folder = new TempFolder();
        var writer = new PackWriter();
        writer.AddRecord(ModInfo.Path, ModCheckTesting.Info);
        writer.AddRecord("ui/images/rooms/smithy-oak-dusk-moves", Full() with { Layers = [new PictureLayer.Struck(new(1, 1), -3)] });
        writer.Write(folder["fires.pak"]);
        var report = ModCheck.Check(folder["fires.pak"], [], RecordTypes.Engine);
        var problem = Assert.Single(report.Problems);
        Assert.Equal("ui/images/rooms/smithy-oak-dusk-moves", problem.Entry);
        Assert.Contains("layers[0].reach", problem.Problem);
    }
}
