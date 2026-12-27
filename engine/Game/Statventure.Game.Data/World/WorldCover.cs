using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// A kind of ground (record <c>world.cover</c>, the kind at <c>world/covers</c>; GM4 step B4): grass, dunes, lava. Every cell of
/// a region's ground names one (<see cref="WorldTerrain"/>), and what is strewn is strewn by them (<see cref="WorldScatter.Density"/>).
/// How it looks is the region's: its tones, and the numbers of the patterns named here. A mod adds one by adding a file.
/// </summary>
[Kind("Ground cover", WorldNames.CoversFolder)]
[Help("A kind of ground, as grass, dunes or lava: which patterns it carries and whether it glows. Its colours are each region's own.")]
[Record("world.cover", 1)]
public sealed record WorldCover
{
    [Field(1)] [Help("Its name.")] public required string Name { get; init; }

    /// <summary>
    /// The kinds of pattern drawn on it, where its region has that pattern (<see cref="WorldGround.Patterns"/>): one whose kind is
    /// followed by "." and this cover's id is its own there, else the plain kind.
    /// </summary>
    [Field(2)] [Help("The patterns drawn on it in a region that has them: crops, cracks, ripples …")] public IReadOnlyList<string> Patterns { get; init; } = [];
    [Field(3)] [Help("How strongly it glows by itself, from 0 to 1.")] [Limits(0, 1)] public double Glow { get; init; }
    [Field(4)] [Help("Whether it is water: the water's surface is drawn there.")] public bool Water { get; init; }

    [Check]
    static void Named(WorldCover cover, CheckContext check) => WorldNames.CheckName(cover.Name, check);

    [Check]
    static void PatternsAreNamed(WorldCover cover, CheckContext check)
    {
        for (var i = 0; i < cover.Patterns.Count; i++)
            if (!WorldNames.IsId(cover.Patterns[i]))
                check.Report(RecordPath.Root.Field(nameof(Patterns)).Index(i), $"\"{cover.Patterns[i]}\" isn't a pattern's kind (small letters a–z, digits and '-')");
    }
}
