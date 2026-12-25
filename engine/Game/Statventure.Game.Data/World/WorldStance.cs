using Statventure.Records;

namespace Statventure.Game.Data.World;

/// <summary>
/// How a thing stands on the map (record <c>world.stance</c>; GM4 step D4), wherever a region strews it or sets it down: the room it
/// takes, which way it may turn, on how even ground, in which seasons, and from how near the map shows it. It is the thing's and
/// not a region's rule, so a grave turns no farther than its light allows in a mod's region too.
/// </summary>
[Record("world.stance", 1)]
[Help("How a thing stands on the map: the room it takes, which way it may turn, in which seasons it is there and from how near it is seen.")]
public sealed record WorldStance
{
    /// <summary>What holds for a thing that says nothing.</summary>
    public static WorldStance Plain { get; } = new();

    /// <summary>Two things stand no nearer than both rooms together (<see cref="ThingPlacer"/>); a tree's is its trunk's and not its crown's, so that woods can close.</summary>
    [Field(1)] [Help("How far round its middle nothing else is strewn, at its own size, in the region's units.")] [Limits(0, 1000)] public double Room { get; init; }

    /// <summary>With <see cref="TurnEast"/> the turns the thing looks right at (C7's list): turned farther its face lies in shadow, or its shadow falls on the wrong side.</summary>
    [Field(2)] [Help("How far it may be turned clockwise, its face to the west.")] [Unit("°")] [Limits(0, 180)] public double TurnWest { get; init; } = 180;
    [Field(3)] [Help("How far it may be turned the other way, its face to the east.")] [Unit("°")] [Limits(0, 180)] public double TurnEast { get; init; } = 180;

    [Field(4)] [Help("How many metres the ground may rise or fall within its room, for a flat thing (not set: any slope).")] [Unit("m")] [Limits(0, double.PositiveInfinity)] public double? Even { get; init; }
    [Field(5)] [Help("The seasons it is there in (none: all year).")] [References(typeof(WorldSeason))] public IReadOnlyList<string> Seasons { get; init; } = [];

    /// <summary>Nearer than this none is seen; from <see cref="AllFrom"/> on all are, and between the two as many as keep their number in the window the same.</summary>
    [Field(6)] [Help("How near the map has to be for the first of those strewn to be seen, in pixels for one of the continent's units (0: always). A single thing a region sets down is seen from here on.")] [Limits(0, 100)] public double SeenFrom { get; init; }
    [Field(7)] [Help("How near it has to be for all of them to be seen, in pixels for one of the continent's units.")] [Limits(0, 100)] public double AllFrom { get; init; }
    [Field(8)] [Help("Whether it casts a shadow.")] public bool Shadow { get; init; } = true;

    /// <summary>For the flat things, whose floors lie a few hundredths of a unit over the ground: drawn upright on a slope half of them would be under it.</summary>
    [Field(9)] [Help("Whether it lies on the ground: then it goes with the ground's rise and fall under it, as a road does, and doesn't stand upright on a slope.")] public bool Lies { get; init; }

    /// <summary>The map looks from the south and above (GM4-32), so a thing covers what lies behind it, to the north: <see cref="ThingPlacer"/> lets none cover a road or a settlement.</summary>
    [Field(10)] [Help("How high it is at its own size, in the region's units: what of a road or a settlement behind it it would hide (0: nothing).")] [Limits(0, 1000)] public double Tall { get; init; }

    /// <summary>With <see cref="Before"/> for the settlements and sites, which stand on an oval and hide the ground behind them.</summary>
    [Field(11)] [Help("Only for a settlement or a site: the room it takes behind it, to the north (not set: as much as round it).")] [Limits(0, 1000)] public double? Behind { get; init; }
    [Field(12)] [Help("Only for a settlement or a site: the room it takes before it, to the south (not set: as much as round it).")] [Limits(0, 1000)] public double? Before { get; init; }

    /// <summary>For a closed wood's crowns: as they thin out toward the far view, those left would stand apart as dots (<see cref="SizeAt"/>).</summary>
    [Field(13)] [Help("Whether those that are still seen from farther off are drawn larger, so that together they cover as much ground: a closed wood stays closed.")] public bool Covers { get; init; }

    /// <summary>Whether a turn, clockwise in degrees, is one it may have.</summary>
    public bool Allows(double turn)
    {
        var round = turn - 360 * Math.Floor((turn + 180) / 360);
        // (Turned right round is both 180 and -180.)
        return TurnWest + TurnEast >= 360 || round <= TurnWest && round >= -TurnEast || round == -180 && TurnWest == 180;
    }

    /// <summary>
    /// How many of those strewn are seen, 0 to 1, at a zoom in pixels for one of the continent's units: a placement is there while
    /// its rank is below <see cref="RanksAt"/>.
    /// </summary>
    public double ShareAt(double zoom) => zoom < SeenFrom ? 0 : zoom >= AllFrom ? 1 : zoom / AllFrom * (zoom / AllFrom);

    /// <summary>Of those that cover the ground the last ones seen are still growing: over so much of the share, less as nearly all are seen.</summary>
    static double GrowingAt(double share) => Math.Min(0.3, 1.5 * (1 / share - 1));

    /// <summary>Those of a rank (<see cref="Placement.Rank"/>) below this are seen at a zoom.</summary>
    public int RanksAt(double zoom)
    {
        var share = ShareAt(zoom);
        return Math.Min(256, (int)Math.Ceiling(256 * (Covers && share > 0 ? share * (1 + GrowingAt(share) * 2 / 3) : share)));
    }

    /// <summary>
    /// How large one of a rank is drawn at a zoom, against its own size: 0 for one that isn't seen. Those that cover the ground (<see cref="Covers"/>) grow as they get fewer, so that all
    /// together stay as large; and one that comes in as the map draws nearer grows out of nothing, so that none jumps up.
    /// </summary>
    public double SizeAt(double zoom, int rank)
    {
        if (rank >= RanksAt(zoom))
            return 0;
        if (!Covers)
            return 1;
        var share = ShareAt(zoom);
        // (Full up to a third of that way before the share and down to nothing two thirds past it: their squares, the ground they cover, then come to the share.)
        var growing = GrowingAt(share);
        return (growing > 0 ? Math.Min(1, (1 + growing * 2 / 3 - rank / 256.0 / share) / growing) : 1) / Math.Sqrt(share);
    }

    [Check]
    static void SeenBeforeAll(WorldStance stance, CheckContext check)
    {
        if (stance.AllFrom < stance.SeenFrom)
            check.Report(RecordPath.Root.Field(nameof(AllFrom)), $"all of them can't be seen from farther off ({stance.AllFrom}) than the first ({stance.SeenFrom})");
    }
}
