using System.Numerics;
using Statventure.Game.Data.Battles;
using Statventure.Game.Screens.Battle;
using Statventure.Render3D;

namespace Statventure.Game.Tests;

/// <summary>The stage's drawings made into flat models (GM5 step D1).</summary>
public class StageDrawingsTests
{
    static float AreaOf(IReadOnlyList<Vector2> outline, List<int> triangles)
    {
        var area = 0f;
        for (var i = 0; i < triangles.Count; i += 3)
        {
            var (a, b, c) = (outline[triangles[i]], outline[triangles[i + 1]], outline[triangles[i + 2]]);
            area += MathF.Abs((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X)) / 2;
        }
        return area;
    }

    static float AreaOf(IReadOnlyList<Vector2> outline)
    {
        var area = 0f;
        for (var i = 0; i < outline.Count; i++)
            area += outline[i].X * outline[(i + 1) % outline.Count].Y - outline[(i + 1) % outline.Count].X * outline[i].Y;
        return MathF.Abs(area) / 2;
    }

    [Fact]
    public void AnOutlineIsFilledOnceAndNoFurtherThanItGoes()
    {
        Vector2[] arrow = [new(0, 0), new(10, 10), new(0, 20), new(4, 10)];
        // Either way round; a corner in one line with its neighbours is one like any other.
        foreach (var outline in new[] { arrow, [.. arrow.Reverse()], [new(0, 0), new(5, 5), new(10, 10), new(0, 20), new(4, 10)] })
        {
            var triangles = StageDrawings.Triangles(outline);
            Assert.Equal((outline.Length - 2) * 3, triangles.Count);
            Assert.Equal(60, AreaOf(outline, triangles), 3);
        }
        Assert.Empty(StageDrawings.Triangles([new(0, 0), new(5, 0)]));
        // Every shape of the game's own drawings, and of the spells' samples that are to join them: its triangles cover just what it
        // encloses (the thin tips cross themselves by a tenth of a hundredth, the numbers' last digit).
        foreach (var (name, drawing) in StageEffectRecordTests.Read<StageDrawing>("stage-drawings").Concat(SpellSampleRecordTests.Read<StageDrawing>(BattleLooksFilms.SpellSamples, StageDrawing.Folder)))
            foreach (var outline in drawing.Pictures.SelectMany(picture => picture.Shapes).SelectMany(shape => shape.Outlines()))
            {
                var corners = StageDrawings.Simple(outline);
                var (filled, enclosed) = (AreaOf(corners, StageDrawings.Triangles(corners)), AreaOf(corners));
                Assert.True(MathF.Abs(filled - enclosed) <= enclosed * .03f + .5f, $"{name}: {filled} of {enclosed}");
            }
    }

    [Fact]
    public void APictureIsAMetreAcrossUprightAndItsLaterShapesLieBeforeTheEarlier()
    {
        StagePicture picture = new([new("back", "M-50 -50 L50 -50 L50 50 L-50 50 Z"), new("empty", "M0 0 L1 1"), new("front", "M0 -50 L10 0 L-10 0 Z M20 20 L30 20 L20 30 Z")]);
        var colours = new Dictionary<string, string> { ["back"] = "#ff0000" };
        var data = StageDrawings.Flat(picture, colours, ink: true, glows: false)!;
        var primitives = Assert.Single(data.Meshes).Primitives;
        Assert.Equal(2, primitives.Count);
        Assert.Equal((new(-.5f, -.5f, 0), new(.5f, .5f, 0)), (primitives[0].Positions.Aggregate(Vector3.Min), primitives[0].Positions.Aggregate(Vector3.Max)));
        // The front's tip is up, its second piece below and to the side; a hair before the back.
        Assert.Contains(primitives[1].Positions, at => at.X == 0 && at.Y == .5f && at.Z > 0 && at.Z < .01f);
        Assert.Contains(primitives[1].Positions, at => at.X == .2f && at.Y == -.3f);
        Assert.Equal((6, 6), (primitives[0].Indices.Length, primitives[1].Indices.Length));
        Assert.All(primitives.SelectMany(primitive => primitive.Normals), normal => Assert.Equal(Vector3.UnitZ, normal));
        // In its own even colour, or the ink's black; unlit, seen from both sides, with the ink's line or without.
        Assert.Equal([new(1, 0, 0, 1), new(0, 0, 0, 1)], data.Materials.Select(material => material.BaseColor));
        Assert.All(data.Materials, material => Assert.True(material.Unlit && material.DoubleSided && !material.Hatch && !material.EmissionOnly));
        Assert.True(Assert.Single(data.Nodes).Ink);
        Assert.False(Assert.Single(StageDrawings.Flat(picture, colours, ink: false, glows: false)!.Nodes).Ink);
        // What glows is its light alone.
        var glowing = StageDrawings.Flat(picture, colours, ink: false, glows: true)!.Materials[0];
        Assert.True(glowing.EmissionOnly && !glowing.Unlit);
        Assert.Equal(new Vector3(1, 0, 0), glowing.Emission);
        Assert.Null(StageDrawings.Flat(new([]), colours, true, false));
    }
}
