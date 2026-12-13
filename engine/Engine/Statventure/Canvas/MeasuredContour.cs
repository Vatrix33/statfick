using System.Numerics;

namespace Statventure.Canvas;

/// <summary>
/// A contour of lines and conics measured as Skia's <c>SkContourMeasure</c> measures it (GM3 step 24), for dashes along a
/// rounded rect as Chromium draws a rounded dashed border: a line is one segment its length long; a conic is cut in half
/// (in t) while the point at the half lies more than half a pixel (in x or in y) off its chord's middle, and each piece
/// counts as its chord (so a curve measures shorter than its arc); a distance maps to t linearly within its piece. A
/// part cut from it lies on the true curve (Skia chops the conic), here sampled every quarter of a unit or finer.
/// </summary>
public sealed class MeasuredContour : DashContour
{
    /// <summary>Skia's CHEAP_DIST_LIMIT at a resolution scale of 1.</summary>
    const float Tolerance = 0.5f;

    /// <summary>Skia's kMaxTValue: t in fixed point.</summary>
    const int MaxT = 0x3FFFFFFF;

    readonly record struct Element(bool Conic, Vector2 P0, Vector2 P1, Vector2 P2, float W)
    {
        public Vector2 At(float t)
        {
            if (!Conic)
                return t >= 1 ? P1 : P0 + (P1 - P0) * t;
            // SkConic::evalAt: the rational quadratic.
            var u = 1 - t;
            var a = u * u;
            var b = 2 * W * t * u;
            var c = t * t;
            return (P0 * a + P1 * b + P2 * c) / (a + b + c);
        }
    }

    readonly List<Element> _elements = [];
    readonly List<(float Distance, int Element, float T)> _segments = [];
    Vector2 _start, _current;
    float _length;
    bool _closed;

    public override float Length => _length;

    public override bool Closed => _closed;

    public MeasuredContour(Vector2 start)
    {
        _start = _current = start;
    }

    public MeasuredContour LineTo(Vector2 p)
    {
        var d = Vector2.Distance(_current, p);
        if (_length + d > _length)
        {
            _elements.Add(new Element(false, _current, p, p, 0));
            _length += d;
            _segments.Add((_length, _elements.Count - 1, 1));
        }
        _current = p;
        return this;
    }

    /// <summary>A conic from the current point through the control point <paramref name="p1"/> to <paramref name="p2"/> (weight √2/2: a quarter ellipse).</summary>
    public MeasuredContour ConicTo(Vector2 p1, Vector2 p2, float w)
    {
        var element = new Element(true, _current, p1, p2, w);
        var before = _length;
        _elements.Add(element);
        _length = ConicSegments(element, _elements.Count - 1, _length, 0, _current, MaxT, p2, 0);
        if (!(_length > before))
            _elements.RemoveAt(_elements.Count - 1);
        _current = p2;
        return this;
    }

    /// <summary>Closes the contour (a line back to its start when it isn't there).</summary>
    public MeasuredContour Close()
    {
        LineTo(_start);
        _closed = true;
        return this;
    }

    /// <summary>compute_conic_segs.</summary>
    float ConicSegments(Element conic, int index, float distance, int minT, Vector2 minPoint, int maxT, Vector2 maxPoint, int depth)
    {
        var halfT = (minT + maxT) >> 1;
        var half = conic.At(T(halfT));
        var middle = (minPoint + maxPoint) * 0.5f;
        var off = half - middle;
        if (depth < 16 && ((maxT - minT) >> 10) != 0 && MathF.Max(MathF.Abs(off.X), MathF.Abs(off.Y)) > Tolerance)
        {
            distance = ConicSegments(conic, index, distance, minT, minPoint, halfT, half, depth + 1);
            return ConicSegments(conic, index, distance, halfT, half, maxT, maxPoint, depth + 1);
        }
        var before = distance;
        distance += Vector2.Distance(minPoint, maxPoint);
        if (distance > before)
            _segments.Add((distance, index, T(maxT)));
        return distance;
    }

    static float T(int t) => t * (1.0f / MaxT);

    /// <summary>SkContourMeasure::distanceToSegment: the segment a distance falls in and t on its element.</summary>
    (int Segment, float T) At(float distance)
    {
        int low = 0, high = _segments.Count - 1;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_segments[middle].Distance < distance)
                low = middle + 1;
            else
                high = middle;
        }
        var segment = _segments[low];
        float startT = 0, startD = 0;
        if (low > 0)
        {
            startD = _segments[low - 1].Distance;
            if (_segments[low - 1].Element == segment.Element)
                startT = _segments[low - 1].T;
        }
        return (low, startT + (segment.T - startT) * (distance - startD) / (segment.Distance - startD));
    }

    public override void Segment(float startD, float stopD, List<(List<Vector2> Points, bool Closed)> output, bool startWithMoveTo)
    {
        if (startD < 0)
            startD = 0;
        if (stopD > _length)
            stopD = _length;
        if (!(startD <= stopD) || _segments.Count == 0)
            return;
        var (first, startT) = At(startD);
        var (last, stopT) = At(stopD);
        var element = _segments[first].Element;
        var lastElement = _segments[last].Element;
        var polyline = Start(output, _elements[element].At(startT), startWithMoveTo);
        if (element == lastElement)
        {
            SegmentTo(polyline, element, startT, stopT);
            return;
        }
        SegmentTo(polyline, element, startT, 1);
        for (var i = element + 1; i < lastElement; i++)
            SegmentTo(polyline, i, 0, 1);
        SegmentTo(polyline, lastElement, 0, stopT);
    }

    /// <summary>SkContourMeasure_segTo: the element from <paramref name="t0"/> to <paramref name="t1"/> onto the polyline.</summary>
    void SegmentTo(List<Vector2> polyline, int index, float t0, float t1)
    {
        if (t0 == t1)
        {
            polyline.Add(polyline[^1]);
            return;
        }
        var e = _elements[index];
        if (!e.Conic)
        {
            polyline.Add(e.At(t1));
            return;
        }
        var reach = Vector2.Distance(e.P0, e.P1) + Vector2.Distance(e.P1, e.P2);
        var steps = Math.Clamp((int)MathF.Ceiling(reach * (t1 - t0) * 4), 1, 256);
        for (var i = 1; i <= steps; i++)
            polyline.Add(e.At(t0 + (t1 - t0) * i / steps));
    }
}
