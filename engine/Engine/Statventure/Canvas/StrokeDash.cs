using System.Numerics;

namespace Statventure.Canvas;

/// <summary>
/// A stroke's dash pattern, as Skia's dash path effect cuts a path before it is stroked (GM3 step 24; Skia's
/// <c>SkDashPath::InternalFilter</c>, which Chromium's SVG strokes take through Blink's <c>StrokeData::SetLineDash</c>):
/// the intervals, on and off in turn in the path's own units, and the phase (the dash offset). Each contour starts the
/// pattern again at the phase; a closed contour leaves out its first dash and draws it after its last one, joined to it
/// when the last one runs to the end, so the pattern runs on round the start point.
/// </summary>
public sealed class StrokeDash : IEquatable<StrokeDash>
{
    /// <summary>Skia's kMaxDashCount: a path that would make more dashes isn't dashed (drawn solid).</summary>
    const double MaxDashCount = 1000000;

    readonly float[] _intervals;
    readonly float _initialDashLength;
    readonly int _initialDashIndex;
    readonly float _intervalLength;

    /// <summary>The on and off lengths in turn (an even count).</summary>
    public IReadOnlyList<float> Intervals => _intervals;

    /// <summary>The phase as given (the dash offset).</summary>
    public float Phase { get; }

    StrokeDash(float[] intervals, float phase)
    {
        _intervals = intervals;
        Phase = phase;
        (_initialDashLength, _initialDashIndex, _intervalLength) = CalcDashParameters(phase, intervals);
    }

    /// <summary>
    /// The pattern Blink gives a stroke for an SVG dash array and offset (<c>StrokeData::SetLineDash</c>: none for no
    /// values; an odd count repeated to an even one), or null where Skia makes no effect and the stroke is solid
    /// (<c>SkDashPathEffect::Make</c>'s <c>ValidDashPath</c>: a negative interval, a sum that isn't positive, a phase or sum
    /// that isn't finite).
    /// </summary>
    public static StrokeDash? Of(IReadOnlyList<float>? dashes, float offset)
    {
        if (dashes is not { Count: > 0 })
            return null;
        var count = dashes.Count % 2 == 0 ? dashes.Count : dashes.Count * 2;
        var intervals = new float[count];
        for (var i = 0; i < count; i++)
            intervals[i] = dashes[i % dashes.Count];
        var length = 0f;
        foreach (var interval in intervals)
        {
            if (interval < 0)
                return null;
            length += interval;
        }
        return length > 0 && float.IsFinite(length) && float.IsFinite(offset) ? new StrokeDash(intervals, offset) : null;
    }

    /// <summary>SkDashPath::CalcDashParameters: the phase brought into the pattern, the first interval and what is left of it.</summary>
    static (float InitialLength, int InitialIndex, float IntervalLength) CalcDashParameters(float phase, float[] intervals)
    {
        var length = 0f;
        foreach (var interval in intervals)
            length += interval;
        // A negative phase counts back from the pattern's end.
        if (phase < 0)
        {
            phase = -phase;
            if (phase > length)
                phase %= length;
            phase = length - phase;
            if (phase == length)
                phase = 0;
        }
        else if (phase >= length)
            phase %= length;
        // find_first_interval.
        for (var i = 0; i < intervals.Length; i++)
        {
            var gap = intervals[i];
            if (phase > gap || (phase == gap && gap != 0))
                phase -= gap;
            else
                return (gap - phase, i, length);
        }
        // Rounding made the phase look longer than the pattern.
        return (intervals[0], 0, length);
    }

    /// <summary>
    /// The dashes of flattened contours (in the pattern's units), as open polylines to stroke (see <see cref="Dash"/>);
    /// the contours themselves when the dashes would be too many.
    /// </summary>
    public List<(List<Vector2> Points, bool Closed)> Apply(List<(List<Vector2> Points, bool Closed)> contours) =>
        Dash(contours.Select(c => (DashContour)new PolylineContour(c.Points, c.Closed))) ?? contours;

    /// <summary>
    /// The dashes of measured contours, as open polylines to stroke: Skia's loop over each contour's measure, its
    /// segments (<c>SkContourMeasure::getSegment</c>) cut where the dashes start and end, a zero-length dash a zero-length
    /// line (which round caps draw as a dot). Null when the dashes would be too many (Skia then draws nothing dashed).
    /// </summary>
    public List<(List<Vector2> Points, bool Closed)>? Dash(IEnumerable<DashContour> contours)
    {
        var result = new List<(List<Vector2>, bool)>();
        double dashCount = 0;
        var half = _intervals.Length / 2;
        foreach (var measure in contours)
        {
            if (measure.Length <= 0)
                continue;
            dashCount += measure.Length * half / _intervalLength;
            if (dashCount > MaxDashCount)
                return null;
            var closed = measure.Closed;
            var skipFirstSegment = closed;
            var addedSegment = false;
            var index = _initialDashIndex;
            double distance = 0;
            double dashLength = _initialDashLength;
            while (distance < measure.Length)
            {
                addedSegment = false;
                if (index % 2 == 0 && !skipFirstSegment)
                {
                    addedSegment = true;
                    measure.Segment((float)distance, (float)(distance + dashLength), result, startWithMoveTo: true);
                }
                distance += dashLength;
                skipFirstSegment = false;
                index++;
                if (index == _intervals.Length)
                    index = 0;
                dashLength = _intervals[index];
            }
            // A closed contour's first dash, after its last one (joined to it when that ran to the end).
            if (closed && _initialDashIndex % 2 == 0 && _initialDashLength >= 0)
                measure.Segment(0, _initialDashLength, result, startWithMoveTo: !addedSegment);
        }
        return result;
    }

    /// <summary>A polyline's segments with their lengths (SkContourMeasure over a polyline: zero-length segments left out).</summary>
    sealed class PolylineContour : DashContour
    {
        readonly List<(Vector2 A, Vector2 B, float Start, float End)> _segments = [];
        readonly float _length;
        readonly bool _closed;

        public PolylineContour(List<Vector2> points, bool closed)
        {
            _closed = closed;
            var count = closed ? points.Count : points.Count - 1;
            for (var i = 0; i < count; i++)
            {
                var a = points[i];
                var b = points[(i + 1) % points.Count];
                var d = Vector2.Distance(a, b);
                if (!(d > 0))
                    continue;
                _segments.Add((a, b, _length, _length + d));
                _length += d;
            }
        }

        public override float Length => _length;

        public override bool Closed => _closed;

        /// <summary>The point at a distance, on the segment at <paramref name="index"/>.</summary>
        Vector2 At(int index, float distance)
        {
            var (a, b, start, end) = _segments[index];
            if (distance >= end)
                return b;
            var t = (distance - start) / (end - start);
            return a + (b - a) * t;
        }

        /// <summary>The segment the distance falls in (the first one whose end reaches it).</summary>
        int SegmentAt(float distance)
        {
            int low = 0, high = _segments.Count - 1;
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (_segments[middle].End < distance)
                    low = middle + 1;
                else
                    high = middle;
            }
            return low;
        }

        public override void Segment(float startD, float stopD, List<(List<Vector2> Points, bool Closed)> output, bool startWithMoveTo)
        {
            if (startD < 0)
                startD = 0;
            if (stopD > _length)
                stopD = _length;
            if (!(startD <= stopD) || _segments.Count == 0)
                return;
            var first = SegmentAt(startD);
            var last = SegmentAt(stopD);
            var polyline = Start(output, At(first, startD), startWithMoveTo);
            if (startD == stopD)
            {
                // A zero-length dash: a zero-length line (caps draw it).
                polyline.Add(polyline[^1]);
                return;
            }
            for (var i = first; i < last; i++)
                polyline.Add(_segments[i].B);
            polyline.Add(At(last, stopD));
        }
    }

    public bool Equals(StrokeDash? other) =>
        other is not null && Phase.Equals(other.Phase) && _intervals.AsSpan().SequenceEqual(other._intervals);

    public override bool Equals(object? obj) => obj is StrokeDash other && Equals(other);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Phase);
        foreach (var interval in _intervals)
            hash.Add(interval);
        return hash.ToHashCode();
    }
}

/// <summary>
/// A contour measured as Skia's SkContourMeasure measures it (its length, open or closed), cut into pieces at distances
/// along it for <see cref="StrokeDash.Dash"/>.
/// </summary>
public abstract class DashContour
{
    public abstract float Length { get; }

    public abstract bool Closed { get; }

    /// <summary>
    /// SkContourMeasure::getSegment: the part from <paramref name="startD"/> to <paramref name="stopD"/> (clamped to the
    /// contour) as a new polyline, or on the last one (<paramref name="startWithMoveTo"/> false).
    /// </summary>
    public abstract void Segment(float startD, float stopD, List<(List<Vector2> Points, bool Closed)> output, bool startWithMoveTo);

    /// <summary>The polyline a segment goes on: a new one at <paramref name="point"/>, or the last one.</summary>
    protected static List<Vector2> Start(List<(List<Vector2> Points, bool Closed)> output, Vector2 point, bool startWithMoveTo)
    {
        if (startWithMoveTo || output.Count == 0)
        {
            var polyline = new List<Vector2> { point };
            output.Add((polyline, false));
            return polyline;
        }
        return output[^1].Points;
    }
}
