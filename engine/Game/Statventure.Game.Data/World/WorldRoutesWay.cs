using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>Who travels: what helps them along, their classes (some settlements let in only one) and the regions they have entered (null: every one), by their ids.</summary>
public readonly record struct WorldTraveller(TravelBonus Bonus = default, IReadOnlySet<string>? Classes = null, IReadOnlySet<string>? Entered = null);

/// <summary>Where a traveller is on a way (<see cref="WorldRoute.At"/>).</summary>
/// <param name="Point">The point, in the continent's units.</param>
/// <param name="Next">The number of the way's point they are walking to; how many points there are once they have arrived.</param>
/// <param name="Km">How far they have come.</param>
/// <param name="Minutes">How long they have walked, bad weather apart.</param>
public readonly record struct WorldRouteSpot(WorldPoint Point, int Next, double Km, double Minutes);

/// <summary>A short straight piece of a way with one ground (<see cref="WorldRoute.PieceAt"/>): what the weather's slowdown is asked for.</summary>
/// <param name="Middle">Its middle, which its ground was taken at.</param>
/// <param name="OnRoad">Whether that is a road.</param>
/// <param name="From">The minute of the way it begins at.</param>
/// <param name="Until">The minute it ends at.</param>
public readonly record struct WorldRoutePiece(WorldPoint Middle, bool OnRoad, double From, double Until);

/// <summary>
/// A way over the continent (GM4 step B2): from its start in straight lines from point to point, with how long and how far it is
/// at every place, for one traveller. The ground is taken every 5 units of a line, in the middle of each piece, as the
/// old game walked. It never changes, and asking it takes no memory.
/// </summary>
public sealed class WorldRoute
{
    /// <summary>How long a piece is whose ground is taken as one, in the continent's units.</summary>
    internal const double Piece = 5;

    // Of each line: its first piece's number, the units and minutes before it. One more than the lines, for the end.
    readonly int[] _first;
    readonly double[] _units, _minutes;

    // Of each piece: the minute it ends at, and whether it is on a road.
    readonly double[] _until;
    readonly bool[] _road;
    readonly double _unitsPerKm;
    readonly WorldPoint[] _points;

    WorldRoute(WorldPoint start, WorldPoint[] points, int[] first, double[] units, double[] minutes, double[] until, bool[] road, double unitsPerKm) =>
        (Start, _points, _first, _units, _minutes, _until, _road, _unitsPerKm) = (start, points, first, units, minutes, until, road, unitsPerKm);

    /// <summary>Where it begins.</summary>
    public WorldPoint Start { get; }

    /// <summary>The points it goes to one after the other, the last its end; the start isn't one.</summary>
    public IReadOnlyList<WorldPoint> Points => _points;

    /// <summary>How long it is.</summary>
    public double Km => _units[^1] / _unitsPerKm;

    /// <summary>How long it takes, bad weather apart.</summary>
    public double Minutes => _minutes[^1];

    /// <summary>The way from <paramref name="start"/> over <paramref name="points"/>; null where a line goes over ground the traveller can't pass.</summary>
    internal static WorldRoute? Along(Continent continent, WorldPoint start, IReadOnlyList<WorldPoint> points, WorldTraveller traveller)
    {
        var perKm = continent.Record.UnitsPerKm;
        var first = new int[points.Count + 1];
        double[] units = new double[points.Count + 1], minutes = new double[points.Count + 1];
        List<double> until = [];
        List<bool> road = [];
        var from = start;
        for (var line = 0; line < points.Count; line++)
        {
            var pieces = new Pieces(from, points[line]);
            var taken = 0.0;
            while (pieces.Next(out var middle, out var length))
            {
                var ground = continent.GroundAt(middle, traveller.Bonus, traveller.Classes);
                if (!Passes(ground, traveller.Bonus))
                    return null;
                taken += MinutesOf(length, perKm, ground.Speed);
                until.Add(minutes[line] + taken);
                road.Add(ground.Terrain == ContinentTerrain.Road);
            }
            (first[line + 1], units[line + 1], minutes[line + 1]) = (until.Count, units[line] + pieces.Length, minutes[line] + taken);
            from = points[line];
        }
        return new(start, [.. points], first, units, minutes, [.. until], [.. road], perKm);
    }

    /// <summary>Whether a traveller can go over a ground.</summary>
    internal static bool Passes(in ContinentGround ground, TravelBonus bonus) => ground.Passable && !(bonus.Carriage && ground.CarriageRefusal != null);

    /// <summary>The minutes a piece takes, in the old game's order of operations.</summary>
    internal static double MinutesOf(double units, double unitsPerKm, double speed) => units / unitsPerKm / speed * 60;

    /// <summary>Where the traveller is after so many minutes of walking: at the start before the first, at the end after the last.</summary>
    public WorldRouteSpot At(double minutes)
    {
        if (!(minutes > 0) || _points.Length == 0)
            return new(Start, 0, 0, 0);
        if (minutes >= Minutes)
            return new(_points[^1], _points.Length, Km, Minutes);
        var piece = PieceOf(minutes);
        var line = LineOf(piece);
        WorldPoint a = line == 0 ? Start : _points[line - 1], b = _points[line];
        double length = _units[line + 1] - _units[line], before = (piece - _first[line]) * Piece, from = piece == _first[line] ? _minutes[line] : _until[piece - 1];
        var along = Math.Min(length, before + Math.Min(Piece, length - before) * ((minutes - from) / (_until[piece] - from)));
        return new(new(a.X + (b.X - a.X) * (along / length), a.Y + (b.Y - a.Y) * (along / length)), line, (_units[line] + along) / _unitsPerKm, minutes);
    }

    /// <summary>
    /// The piece the traveller is on at a minute of the way (the last from its end on); null for a way of no length. Bad weather is a slower
    /// walk over the same pieces: where it leaves a share of the speed, a piece takes its minutes divided by that share.
    /// </summary>
    public WorldRoutePiece? PieceAt(double minutes)
    {
        if (_until.Length == 0)
            return null;
        var piece = PieceOf(minutes);
        var line = LineOf(piece);
        WorldPoint a = line == 0 ? Start : _points[line - 1], b = _points[line];
        double length = _units[line + 1] - _units[line], before = (piece - _first[line]) * Piece, along = (before + Math.Min(Piece, length - before) / 2) / length;
        return new(new(a.X + (b.X - a.X) * along, a.Y + (b.Y - a.Y) * along), _road[piece], piece == _first[line] ? _minutes[line] : _until[piece - 1], _until[piece]);
    }

    // The first piece that ends after a minute of the way; the last from its end on.
    int PieceOf(double minutes)
    {
        int low = 0, high = _until.Length - 1;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_until[middle] > minutes) high = middle; else low = middle + 1;
        }
        return low;
    }

    // The line a piece belongs to.
    int LineOf(int piece)
    {
        int low = 0, high = _points.Length - 1;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_first[middle + 1] > piece) high = middle; else low = middle + 1;
        }
        return low;
    }

    /// <summary>The pieces of a straight line, 5 units each and the last what is left (the old <c>continentTravelMinutes</c>' steps).</summary>
    internal struct Pieces
    {
        readonly double _x, _y, _dx, _dy;
        double _travelled;

        public Pieces(WorldPoint a, WorldPoint b)
        {
            Length = JsMath.Hypot(b.X - a.X, b.Y - a.Y);
            (_x, _y, _dx, _dy) = (a.X, a.Y, (b.X - a.X) / Length, (b.Y - a.Y) / Length);
        }

        /// <summary>The line's length.</summary>
        public double Length { get; }

        /// <summary>The next piece's middle and length; false after the last.</summary>
        public bool Next(out WorldPoint middle, out double length)
        {
            length = 0;
            middle = default;
            if (!(_travelled < Length - 1e-8))
                return false;
            length = Math.Min(Piece, Length - _travelled);
            middle = new(_x + _dx * (_travelled + length / 2), _y + _dy * (_travelled + length / 2));
            _travelled += length;
            return true;
        }
    }
}
