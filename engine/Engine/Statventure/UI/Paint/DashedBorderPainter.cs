using System.Numerics;
using Statventure.Canvas;
using Statventure.Core;
using CanvasPath = Statventure.Canvas.Path;

namespace Statventure.UI.Paint;

/// <summary>
/// A border whose visible sides are all dashed, as Blink's BoxBorderPainter draws it (GM3 step 24; Chromium 152,
/// box_border_painter.cc, styled_stroke_data.cc): side by side, each by its own width. In device pixels, relative to the
/// box's snapped border box at the origin; the result is the draws in order (a colour and its shapes, which
/// <see cref="Canvas.Canvas.FillMasked"/> draws as one mask).
/// <list type="bullet">
/// <item>Paint: a rounded box clips to its outer rrect and cuts away its inner one (antialiased); the sides are painted
/// by opacity, then top, bottom, right, left (ComplexBorderInfo). Under a clip layer (a rounded box with a background,
/// BoxFragmentPainter's kBackgroundBleedClipLayer) the outer rrect is the layer's, clipping all the sides once
/// (the draw's own clips): where two sides overlap at a corner its edge isn't covered twice.</item>
/// <item>A side of a rounded box whose inner corners arc (PaintSide's is_curved) is the whole border's centreline (the
/// border box inset by half each width, truncated: PixelSnappedContouredBorderWithOutsets of CenterOutsets) stroked
/// 2.2 times the widest of it and its neighbours (DrawCurvedDashedDottedBoxSide), dashed by its own width over the
/// path's whole length in pixels, closed (StyledStrokeData: dashes three times the width and gaps twice under 3 px,
/// else two and one, the gap fitted, SelectBestDashGap), under the side's clip (ClipBorderSidePolygon: its quad from
/// the outer corners to the inner ones, by pixel centres where the neighbour's colour is the same, antialiased where
/// it differs).</item>
/// <item>Any other side is a line down its middle across the box (DrawDashedOrDottedBoxSide, DrawLineWithStyle),
/// dashed by its length, open; clipped to its quad (ClipBorderSidePolygon) when a neighbour's colour differs.</item>
/// </list>
/// The shapes of a colour are one mask: sides of one colour cover as opaque draws one over another (a translucent
/// colour's sides go into one layer in Blink, the same); sides of different translucent colours that overlap are drawn
/// one over another rather than in Blink's nested layers.
/// </summary>
static class DashedBorderPainter
{
    /// <summary>A side: its width in device pixels (whole), its colour and whether it renders (BorderEdge::ShouldRender).</summary>
    internal readonly record struct Edge(float Width, Color Color, bool Visible);

    /// <summary>The input of a border (a cache key).</summary>
    internal readonly record struct Input(Vector2 Size, CornerRadii Radii, Edge Top, Edge Right, Edge Bottom, Edge Left, bool ClipLayer);

    enum Miter { None, Soft, Hard }

    const int Top = 0, Right = 1, Bottom = 2, Left = 3;

    static readonly Dictionary<Input, IReadOnlyList<MaskedDraw>> Cache = [];

    /// <summary>The draws of a border (kept per input: the same paths from frame to frame).</summary>
    internal static IReadOnlyList<MaskedDraw> Draws(Input input)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(input, out var kept))
                return kept;
            if (Cache.Count > 512)
                Cache.Clear();
            return Cache[input] = new Border(input).Paint();
        }
    }

    sealed class Border
    {
        readonly Edge[] _edges;
        readonly RectF _outer, _inner;
        readonly CornerRadii _outerRadii, _innerRadii;
        readonly bool _rounded, _innerRenderable, _clipLayer;
        readonly int _visibleSet;

        public Border(Input input)
        {
            _edges = [input.Top, input.Right, input.Bottom, input.Left];
            _outer = new RectF(0, 0, input.Size.X, input.Size.Y);
            _outerRadii = input.Radii;
            _inner = RectF.FromEdges(_edges[Left].Width, _edges[Top].Width,
                MathF.Max(_edges[Left].Width, input.Size.X - _edges[Right].Width), MathF.Max(_edges[Top].Width, input.Size.Y - _edges[Bottom].Width));
            _innerRadii = Outset(_outerRadii, -_edges[Top].Width, -_edges[Right].Width, -_edges[Bottom].Width, -_edges[Left].Width);
            _rounded = !_outerRadii.IsZero;
            _clipLayer = input.ClipLayer;
            _innerRenderable = Renderable(_inner, _innerRadii);
            for (var i = 0; i < 4; i++)
                if (_edges[i].Visible)
                    _visibleSet |= 1 << i;
        }

        public IReadOnlyList<MaskedDraw> Paint()
        {
            var result = new List<MaskedDraw>();
            if (_visibleSet == 0 || _outer.IsEmpty)
                return result;
            // The rounded box's clips (BoxBorderPainter::Paint): the outer one the clip layer's when there is one (applied
            // once to every side's coverage), else each side's.
            var baseClips = new List<PathClip>();
            IReadOnlyList<PathClip> layerClips = [];
            if (_rounded)
            {
                var outer = new PathClip(RoundedRect(_outer, _outerRadii), false, true);
                if (_clipLayer)
                    layerClips = [outer];
                else
                    baseClips.Add(outer);
                if (_innerRenderable && !_inner.IsEmpty)
                    baseClips.Add(new PathClip(RoundedRect(_inner, _innerRadii), true, true));
            }
            // ComplexBorderInfo: by opacity, then top, bottom, right, left.
            int[] priority = [0, 2, 1, 3];
            var sides = Enumerable.Range(0, 4).Where(i => (_visibleSet & (1 << i)) != 0)
                .OrderBy(i => _edges[i].Color.A).ThenBy(i => priority[i]).ToList();
            // Missing and transparent sides count as completed (PaintOpacityGroup).
            var completed = ~_visibleSet & 15;
            foreach (var side in sides)
            {
                var shape = PaintSide(side, baseClips, completed);
                completed |= 1 << side;
                if (shape is null)
                    continue;
                var color = _edges[side].Color;
                if (result.Count > 0 && result[^1].Color == color)
                    result[^1] = result[^1] with { Shapes = [.. result[^1].Shapes, shape] };
                else
                    result.Add(new MaskedDraw(color, [shape], layerClips));
            }
            return result;
        }

        static (int First, int Second) Adjacent(int side) => side is Top or Bottom ? (Left, Right) : (Top, Bottom);

        /// <summary>PaintSide and PaintOneBorderSide.</summary>
        MaskedShape? PaintSide(int side, List<PathClip> baseClips, int completed)
        {
            var edge = _edges[side];
            var (adjacent1, adjacent2) = Adjacent(side);
            var (corner1, corner2) = side switch
            {
                Top => (_innerRadii.TopLeft, _innerRadii.TopRight),
                Bottom => (_innerRadii.BottomLeft, _innerRadii.BottomRight),
                Left => (_innerRadii.BottomLeft, _innerRadii.TopLeft),
                _ => (_innerRadii.BottomRight, _innerRadii.TopRight),
            };
            var curved = _rounded && (corner1 != Vector2.Zero || corner2 != Vector2.Zero);
            var clips = new List<PathClip>(baseClips);
            if (curved)
            {
                var miter1 = ColorsMatchAtCorner(side, adjacent1) ? Miter.Hard : Miter.Soft;
                var miter2 = ColorsMatchAtCorner(side, adjacent2) ? Miter.Hard : Miter.Soft;
                ClipBorderSidePolygon(side, miter1, miter2, clips);
                if (!_innerRenderable && !_inner.IsEmpty)
                    clips.Add(new PathClip(RoundedRect(_inner, _innerRadii), true, true));
                var strokeThickness = MathF.Max(MathF.Max(edge.Width, _edges[adjacent1].Width), _edges[adjacent2].Width);
                return CurvedSide(edge.Width, strokeThickness, clips);
            }
            var m1 = ComputeMiter(side, adjacent1, completed);
            var m2 = ComputeMiter(side, adjacent2, completed);
            // MitersRequireClipping: a dashed side clips for any miter.
            if (m1 == Miter.Hard || m2 == Miter.Hard || m1 != Miter.None || m2 != Miter.None)
                ClipBorderSidePolygon(side, m1, m2, clips);
            var rect = SideRect(side);
            return StraightSide(side, rect, clips);
        }

        RectF SideRect(int side)
        {
            var r = _outer;
            var w = _edges[side].Width;
            return side switch
            {
                Top => new RectF(r.X, r.Y, r.Width, w),
                Bottom => new RectF(r.X, r.Bottom - w, r.Width, w),
                Left => new RectF(r.X, r.Y, w, r.Height),
                _ => new RectF(r.Right - w, r.Y, w, r.Height),
            };
        }

        bool ColorsMatchAtCorner(int side, int adjacent) => _edges[adjacent].Visible && _edges[side].Color == _edges[adjacent].Color;

        /// <summary>ComputeMiter for a dashed side (its neighbours dashed too: no style forces a miter).</summary>
        Miter ComputeMiter(int side, int adjacent, int completed)
        {
            if (_edges[adjacent].Width <= 0)
                return Miter.None;
            // A dashed neighbour doesn't fill its area, so it never overdraws the corner (WillOverdraw).
            return ColorsMatchAtCorner(side, adjacent) ? Miter.None : Miter.Soft;
        }

        /// <summary>DrawCurvedDashedDottedBoxSide.</summary>
        MaskedShape? CurvedSide(float borderThickness, float strokeThickness, List<PathClip> clips)
        {
            // The centreline: the border box inset by half of each width (PhysicalBoxStrut::FromInts truncates).
            float Half(int side) => (int)(_edges[side].Width * 0.5f);
            var center = RectF.FromEdges(_outer.Left + Half(Left), _outer.Top + Half(Top), _outer.Right - Half(Right), _outer.Bottom - Half(Bottom));
            if (center.Width < 0 || center.Height < 0)
                return null;
            var radii = Outset(_outerRadii, -Half(Top), -Half(Right), -Half(Bottom), -Half(Left));
            var contour = RRectContour(center, radii);
            var (dash, gap) = DashOf(borderThickness, (int)contour.Length, closed: true);
            var width = strokeThickness * 2 * 1.1f;
            List<(List<Vector2> Points, bool Closed)> pieces;
            if (dash is { } length && StrokeDash.Of([length, gap], 0) is { } pattern && pattern.Dash([contour]) is { } dashed)
                pieces = dashed;
            else
            {
                // No dashes: the whole closed centreline.
                pieces = [];
                contour.Segment(0, contour.Length, pieces, true);
                pieces = [(pieces.SelectMany(p => p.Points).ToList(), true)];
            }
            var path = new CanvasPath();
            foreach (var (points, closed) in pieces)
            {
                if (points.Count < 2)
                    continue;
                path.MoveTo(points[0]);
                for (var i = 1; i < points.Count; i++)
                    path.LineTo(points[i]);
                if (closed)
                    path.Close();
            }
            return path.IsEmpty ? null : new MaskedShape(path, new StrokeStyle(width, LineJoin.Miter, LineCap.Butt), clips);
        }

        /// <summary>DrawDashedOrDottedBoxSide and DrawLineWithStyle: the side's dashes along its middle, butt-ended rects.</summary>
        MaskedShape? StraightSide(int side, RectF rect, List<PathClip> clips)
        {
            var horizontal = side is Top or Bottom;
            var thickness = (int)MathF.Round(horizontal ? rect.Height : rect.Width);
            var length = (int)MathF.Round(horizontal ? rect.Width : rect.Height);
            if (length <= 0 || thickness <= 0)
                return null;
            // The middle in whole pixels, half a pixel on for an odd width.
            var middle = (horizontal ? rect.Y : rect.X) + thickness / 2 + (thickness % 2 == 1 ? 0.5f : 0);
            var start = horizontal ? rect.X : rect.Y;
            var (dash, gap) = DashOf(thickness, length, closed: false);
            var half = thickness / 2f;
            var path = new CanvasPath();
            void Piece(float d0, float d1)
            {
                d1 = MathF.Min(d1, length);
                if (d1 <= d0)
                    return;
                var a = start + d0;
                var b = start + d1;
                if (horizontal)
                    path.MoveTo(new Vector2(a, middle - half)).LineTo(new Vector2(b, middle - half)).LineTo(new Vector2(b, middle + half)).LineTo(new Vector2(a, middle + half)).Close();
                else
                    path.MoveTo(new Vector2(middle - half, a)).LineTo(new Vector2(middle + half, a)).LineTo(new Vector2(middle + half, b)).LineTo(new Vector2(middle - half, b)).Close();
            }
            if (dash is not { } on)
                Piece(0, length);
            else
            {
                // Skia's dash loop on an open line (its special line: a rect per dash).
                double distance = 0;
                var index = 0;
                double interval = on;
                while (distance < length)
                {
                    if (index % 2 == 0)
                        Piece((float)distance, (float)(distance + interval));
                    distance += interval;
                    index ^= 1;
                    interval = index == 0 ? on : gap;
                }
            }
            return path.IsEmpty ? null : new MaskedShape(path, null, clips);
        }

        /// <summary>
        /// StyledStrokeData's dashes for a dashed stroke of this width along a path this long (DashEffectFromStrokeStyle):
        /// none (null: drawn whole) when two dashes don't fit, two proportioned when two and their gaps just fit, else the
        /// dash with its gap fitted (SelectBestDashGap).
        /// </summary>
        static (float? Dash, float Gap) DashOf(float width, int pathLength, bool closed)
        {
            var dash = width * (width >= 3 ? 2f : 3f);
            var gap = width * (width >= 3 ? 1f : 2f);
            if (pathLength <= dash * 2)
                return (null, 0);
            var twoDashesWithGap = 2 * dash + gap + (closed ? gap : 0);
            if (pathLength <= twoDashesWithGap)
            {
                var multiplier = pathLength / twoDashesWithGap;
                return (dash * multiplier, gap * multiplier);
            }
            return (dash, SelectBestDashGap(pathLength, dash, gap, closed));
        }

        static float SelectBestDashGap(float strokeLength, float dashLength, float gapLength, bool closed)
        {
            var available = closed ? strokeLength : strokeLength + gapLength;
            var minDashes = MathF.Floor(available / (dashLength + gapLength));
            var maxDashes = minDashes + 1;
            var minGaps = closed ? minDashes : minDashes - 1;
            var maxGaps = closed ? maxDashes : maxDashes - 1;
            var minGap = (strokeLength - minDashes * dashLength) / minGaps;
            var maxGap = (strokeLength - maxDashes * dashLength) / maxGaps;
            return maxGap <= 0 || MathF.Abs(minGap - gapLength) < MathF.Abs(maxGap - gapLength) ? minGap : maxGap;
        }

        // ---------- The side's clip ----------

        /// <summary>
        /// ClipBorderSidePolygon for round corners: the side's quad from the outer corners to the inner ones, each inner
        /// corner that arcs moved out to where the miter meets the arc's chord (pinned to the inner rect), a pentagon when
        /// the inner rrect can't be drawn; antialiased at a soft miter, by pixel centres at a hard one, a clip per miter
        /// when they differ.
        /// </summary>
        void ClipBorderSidePolygon(int side, Miter first, Miter second, List<PathClip> clips)
        {
            Vector2[] innerPoints = [new(_inner.Left, _inner.Top), new(_inner.Right, _inner.Top), new(_inner.Right, _inner.Bottom), new(_inner.Left, _inner.Bottom)];
            Vector2[] outerPoints = [new(_outer.Left, _outer.Top), new(_outer.Right, _outer.Top), new(_outer.Right, _outer.Bottom), new(_outer.Left, _outer.Bottom)];
            const float extension = 0.1f;
            var r = _innerRadii;
            var quad = new Vector2[4];
            Vector2[]? pentagon = null;
            Vector2 bound1, bound2, offset;
            void Find(Vector2 p1, Vector2 p2, Vector2 d1, Vector2 d2, ref Vector2 point)
            {
                if (Intersection(p1, p2, d1, d2) is { } crossing)
                    point = crossing;
            }
            switch (side)
            {
                case Top:
                    quad = [outerPoints[0], innerPoints[0], innerPoints[1], outerPoints[1]];
                    bound1 = new Vector2(quad[0].X, quad[1].Y);
                    bound2 = new Vector2(quad[3].X, quad[2].Y);
                    offset = new Vector2(-extension, 0);
                    if (r.TopLeft != Vector2.Zero)
                    {
                        Find(quad[0], quad[1], new(quad[1].X + r.TopLeft.X, quad[1].Y), new(quad[1].X, quad[1].Y + r.TopLeft.Y), ref quad[1]);
                        bound1.Y = bound2.Y = quad[1].Y;
                        if (quad[1].Y > innerPoints[2].Y)
                            Find(quad[0], quad[1], innerPoints[3], innerPoints[2], ref quad[1]);
                        if (quad[1].X > innerPoints[2].X)
                            Find(quad[0], quad[1], innerPoints[1], innerPoints[2], ref quad[1]);
                        if (quad[2].Y < quad[1].Y && quad[2].X > quad[1].X)
                            pentagon = [quad[0], quad[1], new(quad[2].X, quad[1].Y), quad[2], quad[3]];
                    }
                    if (r.TopRight != Vector2.Zero)
                    {
                        Find(quad[3], quad[2], new(quad[2].X - r.TopRight.X, quad[2].Y), new(quad[2].X, quad[2].Y + r.TopRight.Y), ref quad[2]);
                        if (bound1.Y < quad[2].Y)
                            bound1.Y = bound2.Y = quad[2].Y;
                        if (quad[2].Y > innerPoints[3].Y)
                            Find(quad[3], quad[2], innerPoints[3], innerPoints[2], ref quad[2]);
                        if (quad[2].X < innerPoints[3].X)
                            Find(quad[3], quad[2], innerPoints[0], innerPoints[3], ref quad[2]);
                        if (quad[2].Y > quad[1].Y && quad[2].X > quad[1].X)
                            pentagon = [quad[0], quad[1], new(quad[1].X, quad[2].Y), quad[2], quad[3]];
                    }
                    break;
                case Left:
                    (first, second) = (second, first);
                    quad = [outerPoints[3], innerPoints[3], innerPoints[0], outerPoints[0]];
                    bound1 = new Vector2(quad[1].X, quad[0].Y);
                    bound2 = new Vector2(quad[2].X, quad[3].Y);
                    offset = new Vector2(0, extension);
                    if (r.TopLeft != Vector2.Zero)
                    {
                        Find(quad[3], quad[2], new(quad[2].X + r.TopLeft.X, quad[2].Y), new(quad[2].X, quad[2].Y + r.TopLeft.Y), ref quad[2]);
                        bound1.X = bound2.X = quad[2].X;
                        if (quad[2].Y > innerPoints[2].Y)
                            Find(quad[3], quad[2], innerPoints[3], innerPoints[2], ref quad[2]);
                        if (quad[2].X > innerPoints[2].X)
                            Find(quad[3], quad[2], innerPoints[1], innerPoints[2], ref quad[2]);
                        if (quad[2].Y < quad[1].Y && quad[2].X > quad[1].X)
                            pentagon = [quad[0], quad[1], new(quad[2].X, quad[1].Y), quad[2], quad[3]];
                    }
                    if (r.BottomLeft != Vector2.Zero)
                    {
                        Find(quad[0], quad[1], new(quad[1].X + r.BottomLeft.X, quad[1].Y), new(quad[1].X, quad[1].Y - r.BottomLeft.Y), ref quad[1]);
                        if (bound1.X < quad[1].X)
                            bound1.X = bound2.X = quad[1].X;
                        if (quad[1].Y < innerPoints[1].Y)
                            Find(quad[0], quad[1], innerPoints[0], innerPoints[1], ref quad[1]);
                        if (quad[1].X > innerPoints[1].X)
                            Find(quad[0], quad[1], innerPoints[1], innerPoints[2], ref quad[1]);
                        if (quad[2].Y < quad[1].Y && quad[2].X < quad[1].X)
                            pentagon = [quad[0], quad[1], new(quad[1].X, quad[2].Y), quad[2], quad[3]];
                    }
                    break;
                case Bottom:
                    (first, second) = (second, first);
                    quad = [outerPoints[2], innerPoints[2], innerPoints[3], outerPoints[3]];
                    bound1 = new Vector2(quad[0].X, quad[1].Y);
                    bound2 = new Vector2(quad[3].X, quad[2].Y);
                    offset = new Vector2(extension, 0);
                    if (r.BottomLeft != Vector2.Zero)
                    {
                        Find(quad[3], quad[2], new(quad[2].X + r.BottomLeft.X, quad[2].Y), new(quad[2].X, quad[2].Y - r.BottomLeft.Y), ref quad[2]);
                        bound1.Y = bound2.Y = quad[2].Y;
                        if (quad[2].Y < innerPoints[1].Y)
                            Find(quad[3], quad[2], innerPoints[0], innerPoints[1], ref quad[2]);
                        if (quad[2].X > innerPoints[1].X)
                            Find(quad[3], quad[2], innerPoints[1], innerPoints[2], ref quad[2]);
                        if (quad[2].Y < quad[1].Y && quad[2].X < quad[1].X)
                            pentagon = [quad[0], quad[1], new(quad[1].X, quad[2].Y), quad[2], quad[3]];
                    }
                    if (r.BottomRight != Vector2.Zero)
                    {
                        Find(quad[0], quad[1], new(quad[1].X - r.BottomRight.X, quad[1].Y), new(quad[1].X, quad[1].Y - r.BottomRight.Y), ref quad[1]);
                        if (bound1.Y > quad[1].Y)
                            bound1.Y = bound2.Y = quad[1].Y;
                        if (quad[1].Y < innerPoints[0].Y)
                            Find(quad[0], quad[1], innerPoints[0], innerPoints[1], ref quad[1]);
                        if (quad[1].X < innerPoints[0].X)
                            Find(quad[0], quad[1], innerPoints[0], innerPoints[3], ref quad[1]);
                        if (quad[2].X < quad[1].X && quad[2].Y > quad[1].Y)
                            pentagon = [quad[0], quad[1], new(quad[2].X, quad[1].Y), quad[2], quad[3]];
                    }
                    break;
                default:
                    quad = [outerPoints[1], innerPoints[1], innerPoints[2], outerPoints[2]];
                    bound1 = new Vector2(quad[1].X, quad[0].Y);
                    bound2 = new Vector2(quad[2].X, quad[3].Y);
                    offset = new Vector2(0, -extension);
                    if (r.TopRight != Vector2.Zero)
                    {
                        Find(quad[0], quad[1], new(quad[1].X - r.TopRight.X, quad[1].Y), new(quad[1].X, quad[1].Y + r.TopRight.Y), ref quad[1]);
                        bound1.X = bound2.X = quad[1].X;
                        if (quad[1].Y > innerPoints[3].Y)
                            Find(quad[0], quad[1], innerPoints[3], innerPoints[2], ref quad[1]);
                        if (quad[1].X < innerPoints[3].X)
                            Find(quad[0], quad[1], innerPoints[0], innerPoints[3], ref quad[1]);
                        if (quad[2].Y > quad[1].Y && quad[2].X > quad[1].X)
                            pentagon = [quad[0], quad[1], new(quad[1].X, quad[2].Y), quad[2], quad[3]];
                    }
                    if (r.BottomRight != Vector2.Zero)
                    {
                        Find(quad[3], quad[2], new(quad[2].X - r.BottomRight.X, quad[2].Y), new(quad[2].X, quad[2].Y - r.BottomRight.Y), ref quad[2]);
                        if (bound1.X > quad[2].X)
                            bound1.X = bound2.X = quad[2].X;
                        if (quad[2].Y < innerPoints[0].Y)
                            Find(quad[3], quad[2], innerPoints[0], innerPoints[1], ref quad[2]);
                        if (quad[2].X < innerPoints[0].X)
                            Find(quad[3], quad[2], innerPoints[0], innerPoints[3], ref quad[2]);
                        if (quad[2].X < quad[1].X && quad[2].Y > quad[1].Y)
                            pentagon = [quad[0], quad[1], new(quad[2].X, quad[1].Y), quad[2], quad[3]];
                    }
                    break;
            }
            if (first == second)
            {
                clips.Add(new PathClip(Polygon(pentagon is not null && !_innerRenderable ? pentagon : quad), false, first == Miter.Soft));
                return;
            }
            // Different antialiasing at the two miters: a clip for each, three sides of the quad's bounds and the miter.
            if (first != Miter.None)
            {
                var corner = quad[1];
                Find(quad[0], quad[1], bound1, bound2, ref corner);
                clips.Add(new PathClip(Polygon([quad[0] + offset, corner + offset, bound2, quad[3]]), false, first == Miter.Soft));
            }
            if (second != Miter.None)
            {
                var corner = quad[2];
                Find(quad[2], quad[3], bound1, bound2, ref corner);
                clips.Add(new PathClip(Polygon([quad[0], bound1, corner - offset, quad[3] - offset]), false, second == Miter.Soft));
            }
        }

        // ---------- Geometry helpers ----------

        static void ConicTo(CanvasPath path, Vector2 p0, Vector2 p1, Vector2 p2)
        {
            const float k = 0.5522847f;
            path.CubicTo(p0 + (p1 - p0) * k, p2 + (p1 - p2) * k, p2);
        }

        /// <summary>A rounded rect's path (SkPath::addRRect from the top left corner's end, clockwise).</summary>
        static CanvasPath RoundedRect(RectF r, CornerRadii radii)
        {
            radii = Normalized(r, radii);
            var path = new CanvasPath().MoveTo(new Vector2(r.Left + radii.TopLeft.X, r.Top)).LineTo(new Vector2(r.Right - radii.TopRight.X, r.Top));
            ConicTo(path, new Vector2(r.Right - radii.TopRight.X, r.Top), new Vector2(r.Right, r.Top), new Vector2(r.Right, r.Top + radii.TopRight.Y));
            path.LineTo(new Vector2(r.Right, r.Bottom - radii.BottomRight.Y));
            ConicTo(path, new Vector2(r.Right, r.Bottom - radii.BottomRight.Y), new Vector2(r.Right, r.Bottom), new Vector2(r.Right - radii.BottomRight.X, r.Bottom));
            path.LineTo(new Vector2(r.Left + radii.BottomLeft.X, r.Bottom));
            ConicTo(path, new Vector2(r.Left + radii.BottomLeft.X, r.Bottom), new Vector2(r.Left, r.Bottom), new Vector2(r.Left, r.Bottom - radii.BottomLeft.Y));
            path.LineTo(new Vector2(r.Left, r.Top + radii.TopLeft.Y));
            ConicTo(path, new Vector2(r.Left, r.Top + radii.TopLeft.Y), new Vector2(r.Left, r.Top), new Vector2(r.Left + radii.TopLeft.X, r.Top));
            return path.Close();
        }

        /// <summary>The same rounded rect as a measured contour (SkPathMeasure over SkPath::addRRect's conics, start index 0).</summary>
        static MeasuredContour RRectContour(RectF r, CornerRadii radii)
        {
            radii = Normalized(r, radii);
            const float w = 0.70710677f;
            return new MeasuredContour(new Vector2(r.Left + radii.TopLeft.X, r.Top))
                .LineTo(new Vector2(r.Right - radii.TopRight.X, r.Top))
                .ConicTo(new Vector2(r.Right, r.Top), new Vector2(r.Right, r.Top + radii.TopRight.Y), w)
                .LineTo(new Vector2(r.Right, r.Bottom - radii.BottomRight.Y))
                .ConicTo(new Vector2(r.Right, r.Bottom), new Vector2(r.Right - radii.BottomRight.X, r.Bottom), w)
                .LineTo(new Vector2(r.Left + radii.BottomLeft.X, r.Bottom))
                .ConicTo(new Vector2(r.Left, r.Bottom), new Vector2(r.Left, r.Bottom - radii.BottomLeft.Y), w)
                .LineTo(new Vector2(r.Left, r.Top + radii.TopLeft.Y))
                .ConicTo(new Vector2(r.Left, r.Top), new Vector2(r.Left + radii.TopLeft.X, r.Top), w)
                .Close();
        }

        /// <summary>SkRRect::setRectRadii: a corner with a zero side is square; radii too large for the rect scaled down together.</summary>
        static CornerRadii Normalized(RectF r, CornerRadii radii)
        {
            static Vector2 Square(Vector2 v) => v.X <= 0 || v.Y <= 0 ? Vector2.Zero : v;
            radii = new CornerRadii(Square(radii.TopLeft), Square(radii.TopRight), Square(radii.BottomRight), Square(radii.BottomLeft));
            return radii.Fit(r.Size);
        }

        /// <summary>FloatRoundedRect::Radii::Outset: each non-zero radius grown by the side's outset (at least zero).</summary>
        static CornerRadii Outset(CornerRadii radii, float top, float right, float bottom, float left)
        {
            static float Grow(float r, float by) => r > 0 ? MathF.Max(0, r + by) : r;
            return new CornerRadii(
                new Vector2(Grow(radii.TopLeft.X, left), Grow(radii.TopLeft.Y, top)),
                new Vector2(Grow(radii.TopRight.X, right), Grow(radii.TopRight.Y, top)),
                new Vector2(Grow(radii.BottomRight.X, right), Grow(radii.BottomRight.Y, bottom)),
                new Vector2(Grow(radii.BottomLeft.X, left), Grow(radii.BottomLeft.Y, bottom)));
        }

        /// <summary>FloatRoundedRect::IsRenderable: adjacent radii fit along each side.</summary>
        static bool Renderable(RectF r, CornerRadii radii) =>
            radii.TopLeft.X + radii.TopRight.X <= r.Width && radii.BottomLeft.X + radii.BottomRight.X <= r.Width
            && radii.TopLeft.Y + radii.BottomLeft.Y <= r.Height && radii.TopRight.Y + radii.BottomRight.Y <= r.Height;

        static CanvasPath Polygon(Vector2[] points)
        {
            var path = new CanvasPath().MoveTo(points[0]);
            for (var i = 1; i < points.Length; i++)
                path.LineTo(points[i]);
            return path.Close();
        }

        static Vector2 Normalize(Vector2 v) => v.Length() is var length and > 0 ? v / length : Vector2.Zero;

        /// <summary>gfx::LineF::IntersectionWith: where the two lines (extended) cross; null when parallel.</summary>
        static Vector2? Intersection(Vector2 a1, Vector2 a2, Vector2 b1, Vector2 b2)
        {
            var d1 = a2 - a1;
            var d2 = b2 - b1;
            var denominator = d1.X * d2.Y - d1.Y * d2.X;
            if (denominator == 0)
                return null;
            var e = b1 - a1;
            var t = (e.X * d2.Y - e.Y * d2.X) / denominator;
            return a1 + d1 * t;
        }
    }
}
