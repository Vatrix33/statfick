using Statventure.Audio;

namespace Statventure.Game.Data.World;

/// <summary>
/// The land as one walks on it (the old <c>makeShape</c> and <c>landAt</c>, continent-engine.js): the lands' pictures with the
/// ground of the roads, settlements, sites, roads' ends and starting points kept on them (<see cref="WorldKeep"/>), in single
/// precision as the old game had it. The continent's land is the first; a region's own (a mod's, past the continent's
/// picture) lies beside it, and where two reach, the higher value holds. Kept ground carries on between the pictures, so
/// a road over the open sea to a new region is one.
/// </summary>
sealed class ContinentLand
{
    readonly Picture[] _pictures;

    // The kept ground that isn't whole on one picture: from a to b, the radius round it.
    readonly List<(WorldPoint A, WorldPoint B, double Radius)> _between = [];

    /// <param name="lands">The continent's land, then the regions' own, each once.</param>
    public ContinentLand(IEnumerable<WorldLand> lands) => _pictures = [.. lands.Select(l => new Picture(l))];

    /// <summary>The pictures' edges.</summary>
    public IEnumerable<(double X0, double Y0, double X1, double Y1)> Boxes => _pictures.Select(p => p.Box);

    /// <summary>Keeps the ground within <paramref name="radius"/> of the line from <paramref name="a"/> to <paramref name="b"/>, in the continent's units.</summary>
    public void Keep(WorldPoint a, WorldPoint b, double radius)
    {
        var whole = false;
        foreach (var picture in _pictures)
        {
            picture.Keep(a, b, radius);
            whole |= picture.Covers(Math.Min(a.X, b.X) - radius, Math.Min(a.Y, b.Y) - radius) && picture.Covers(Math.Max(a.X, b.X) + radius, Math.Max(a.Y, b.Y) + radius);
        }
        if (!whole)
            _between.Add((a, b, radius));
    }

    /// <summary>
    /// The land at a point of the continent: above 0 on land, about the distance to the shore. Past every picture is water, as deep
    /// as the continent's picture is at its nearest edge, but for the ground that is kept there.
    /// </summary>
    public double At(double x, double y)
    {
        var value = double.NegativeInfinity;
        foreach (var picture in _pictures)
            if (picture.Covers(x, y))
                value = Math.Max(value, picture.At(x, y));
        if (value > double.NegativeInfinity)
            return value;
        value = -Math.Abs(_pictures[0].At(x, y));
        foreach (var (a, b, radius) in _between)
            value = Math.Max(value, radius - Distance(x, y, a, b));
        return value;
    }

    // From a point to the line between two, as the old game reckoned it.
    static double Distance(double x, double y, WorldPoint a, WorldPoint b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, length = dx * dx + dy * dy;
        var t = length > 0 ? Math.Max(0, Math.Min(1, ((x - a.X) * dx + (y - a.Y) * dy) / length)) : 0;
        return JsMath.Hypot(x - (a.X + dx * t), y - (a.Y + dy * t));
    }

    sealed class Picture
    {
        readonly double _x0, _y0, _step;
        readonly int _columns, _rows;
        readonly float[] _values;

        public Picture(WorldLand land)
        {
            (_x0, _y0, _step, _columns, _rows) = (land.X0, land.Y0, land.Step, land.Columns, land.Rows);
            _values = new float[_columns * _rows];
            for (var i = 0; i < _values.Length; i++)
                _values[i] = (float)((land.Cells[i] - WorldLand.Shore) * land.Unit);
        }

        public (double, double, double, double) Box => (_x0, _y0, _x0 + (_columns - 1) * _step, _y0 + (_rows - 1) * _step);

        public bool Covers(double x, double y) => x >= _x0 && y >= _y0 && x <= _x0 + (_columns - 1) * _step && y <= _y0 + (_rows - 1) * _step;

        public void Keep(WorldPoint a, WorldPoint b, double radius)
        {
            int firstRow = Math.Max(0, Index(Math.Floor((Math.Min(a.Y, b.Y) - radius - _y0) / _step))), lastRow = Math.Min(_rows - 1, Index(Math.Ceiling((Math.Max(a.Y, b.Y) + radius - _y0) / _step)));
            int first = Math.Max(0, Index(Math.Floor((Math.Min(a.X, b.X) - radius - _x0) / _step))), last = Math.Min(_columns - 1, Index(Math.Ceiling((Math.Max(a.X, b.X) + radius - _x0) / _step)));
            for (var row = firstRow; row <= lastRow; row++)
                for (var column = first; column <= last; column++)
                {
                    var value = radius - Distance(_x0 + column * _step, _y0 + row * _step, a, b);
                    ref var cell = ref _values[row * _columns + column];
                    if (value > cell)
                        cell = (float)value;
                }
        }

        // A place far off the picture is before its first row or past its last, whatever the number.
        static int Index(double at) => (int)Math.Clamp(at, -1, int.MaxValue - 1);

        /// <summary>The value between the four points round a place, the nearest edge's past the picture (the old <c>landAt</c>).</summary>
        public double At(double x, double y)
        {
            double gx = Math.Max(0, Math.Min(_columns - 1.001, (x - _x0) / _step)), gy = Math.Max(0, Math.Min(_rows - 1.001, (y - _y0) / _step));
            int column = (int)gx, row = (int)gy;
            double fx = gx - column, fy = gy - row;
            var i = row * _columns + column;
            var l = _values;
            return (l[i] * (1 - fx) + l[i + 1] * fx) * (1 - fy) + (l[i + _columns] * (1 - fx) + l[i + _columns + 1] * fx) * fy;
        }
    }
}
