using System.Numerics;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// Something drawn for the battle's stage in a few pictures, as hand-drawn effects are (record <c>battle.stage-drawing</c>; GM5
/// step D1): a stroke of a blade, a flame, a burst. Each picture is flat shapes, each an outline written as an SVG path, in a
/// square 100 across whose middle is 0, 0 (X to the side the blow comes from, Y down). Later shapes lie over earlier ones.
/// The names of their colours are given real ones where the drawing is used (<see cref="StagePart.Drawn.Colours"/>). A
/// status's icon is the first picture of its drawing.
/// </summary>
[Kind("Stage drawing", Folder)]
[Record("battle.stage-drawing", 1)]
[Help("Something drawn for the battle's stage in a few pictures: a blade's stroke, a flame, a burst.")]
public sealed record StageDrawing
{
    /// <summary>Where the drawings lie in the data.</summary>
    public const string Folder = "data/battle/stage-drawings";

    [Field(1)] [Help("Its pictures in their order.")] public IReadOnlyList<StagePicture> Pictures { get; init; } = [];

    /// <summary>Why no drawing can have this name ("" where there is none); null: one can.</summary>
    internal static string? NameProblem(string name) => name.Length == 0 ? "" : PackPath.Problem($"{Folder}/{name}") is { } problem ? $" (\"{name}\": {problem})" : null;

    [Check]
    static void Rules(StageDrawing drawing, CheckContext check)
    {
        if (drawing.Pictures.Count == 0)
            check.Report(RecordPath.Root.Field("pictures"), "it has no picture");
        for (var i = 0; i < drawing.Pictures.Count; i++)
            for (var k = 0; k < drawing.Pictures[i].Shapes.Count; k++)
                if (Problem(drawing.Pictures[i].Shapes[k]) is { } problem)
                    check.Report(RecordPath.Root.Field("pictures").Index(i).Field("shapes").Index(k), problem);
    }

    static string? Problem(StageShape shape)
    {
        if (shape.Colour.Length == 0)
            return "its colour has no name";
        try
        {
            return shape.Outlines().Any(outline => outline.Count >= 3) ? null : "its outline encloses nothing";
        }
        catch (FormatException problem)
        {
            return $"its outline can't be read: {problem.Message}";
        }
    }
}

/// <summary>One picture of a <see cref="StageDrawing"/> (record <c>battle.stage-picture</c>); without shapes, nothing is seen.</summary>
[Record("battle.stage-picture", 1)]
[Help("One picture of a drawing: flat shapes, later ones over earlier ones.")]
public sealed record StagePicture([property: Field(1), Help("The shapes; none: an empty moment.")] IReadOnlyList<StageShape> Shapes);

/// <summary>A flat shape of a <see cref="StagePicture"/> (record <c>battle.stage-shape</c>).</summary>
[Record("battle.stage-shape", 1)]
[Help("A flat shape in one colour.")]
public sealed record StageShape(
    [property: Field(1), Help("The name of its colour.")] string Colour,
    [property: Field(2), Help("Its outline, an SVG path in a square 100 across around 0, 0, Y down. Each closed piece is filled by itself.")] string Outline)
{
    /// <summary>How far a curve may be from its corners, in hundredths of the drawing's side.</summary>
    const float Fine = .25f;

    /// <summary>Its closed pieces as corners.</summary>
    public IReadOnlyList<List<Vector2>> Outlines() => [.. Canvas.Path.ParseSvg(Outline).Flatten(Matrix3x2.Identity, Fine).Select(piece => piece.Points)];
}
