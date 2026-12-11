using System.Numerics;
using Statventure.Core;

namespace Statventure.UI.Paint;

/// <summary>
/// The area worth painting (Blink's <c>CullRect</c>, platform/graphics/paint/cull_rect.cc in Chromium 152): whole device
/// pixels, or infinite. What lies wholly outside it can't be seen, so it isn't painted (GM3 step 10; Docs/Compositing-Port.md,
/// "What the painter paints"). The rect is kept, and everything is tested against it, in device pixels: the painter's units
/// (layout's, already zoomed as Blink's are under zoom for the device scale) times a scale (the canvas's, 1 in practice).
/// </summary>
internal readonly record struct CullRect
{
    /// <summary>Far enough for anything painted (Blink clamps a mapped cull rect to LayoutUnit's range, kReasonablePixelLimit).</summary>
    const float Limit = 33554431;

    public readonly int X, Y, Width, Height;
    public readonly bool IsInfinite;

    CullRect(int x, int y, int width, int height, bool infinite) => (X, Y, Width, Height, IsInfinite) = (x, y, width, height, infinite);

    public static CullRect Infinite => new(0, 0, 0, 0, true);

    public static CullRect Empty => new(0, 0, 0, 0, false);

    public static CullRect FromEdges(int left, int top, int right, int bottom) => new(left, top, Math.Max(0, right - left), Math.Max(0, bottom - top), false);

    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool IsEmpty => !IsInfinite && (Width <= 0 || Height <= 0);

    static int Floor(float v) => (int)MathF.Floor(Math.Clamp(v, -Limit, Limit));
    static int Ceiling(float v) => (int)MathF.Ceiling(Math.Clamp(v, -Limit, Limit));

    /// <summary>gfx::ToEnclosingRect of a rect in the painter's units at a scale to device pixels: the device pixels it touches.</summary>
    public static CullRect Enclosing(RectF rect, float zoom) =>
        FromEdges(Floor(rect.Left * zoom), Floor(rect.Top * zoom), Ceiling(rect.Right * zoom), Ceiling(rect.Bottom * zoom));

    /// <summary>
    /// CullRect::Intersects (with PaintInfo::IntersectsCullRect's ToEnclosingRect): whether a rect in the painter's units touches
    /// the cull rect. An empty rect (after enclosing) never does; an infinite cull rect meets every other.
    /// </summary>
    public bool Intersects(RectF units, float zoom)
    {
        var rect = Enclosing(units, zoom);
        if (rect.IsEmpty)
            return false;
        if (IsInfinite)
            return true;
        return !IsEmpty && rect.X < Right && X < rect.Right && rect.Y < Bottom && Y < rect.Bottom;
    }

    /// <summary>CullRect::IntersectsVerticalRange: a range of y in the painter's units, not enclosed (a line's ink in Blink's line culling).</summary>
    public bool IntersectsVerticalRange(float top, float bottom, float zoom) =>
        IsInfinite || !(top * zoom >= Bottom || bottom * zoom <= Y);

    /// <summary>gfx::Rect::Intersect (an infinite cull rect takes the other whole).</summary>
    public CullRect Intersect(CullRect other)
    {
        if (other.IsInfinite)
            return this;
        if (IsInfinite)
            return other;
        var left = Math.Max(X, other.X);
        var top = Math.Max(Y, other.Y);
        var right = Math.Min(Right, other.Right);
        var bottom = Math.Min(Bottom, other.Bottom);
        return right <= left || bottom <= top ? FromEdges(0, 0, 0, 0) : FromEdges(left, top, right, bottom);
    }

    /// <summary>
    /// CullRect::ApplyTransform: the cull rect in the space a transform maps from (its local space), the enclosing rect of
    /// its corners mapped back through the transform (in the painter's units; <paramref name="transform"/> maps local units to
    /// the space the cull rect is in). A transform that can't be inverted leaves nothing to cull by: infinite.
    /// </summary>
    public CullRect ToLocal(Matrix3x2 transform, float zoom)
    {
        if (IsInfinite || IsEmpty)
            return this;
        if (!Matrix3x2.Invert(transform, out var inverse))
            return Infinite;
        var units = RectF.FromEdges(X / zoom, Y / zoom, Right / zoom, Bottom / zoom);
        return Enclosing(units.Transform(inverse), zoom);
    }

    // ---------- Expansion (cull_rect.cc's, with features.cc's values for the desktop) ----------

    /// <summary>kCullRectPixelDistanceToExpand: how far the cull rect of a scroller's contents reaches past its view.</summary>
    public const int PixelDistanceToExpand = 4000;

    /// <summary>kCullRectChangedEnoughDistance (and kSmallScrollerChangedEnoughDistance, the same).</summary>
    const int ChangedEnoughDistance = 512;

    /// <summary>kSmallScrollerArea: a scroller whose view is no larger (device pixels squared, over the ratio squared) expands by the minimum only.</summary>
    const int SmallScrollerArea = 100000;

    /// <summary>
    /// ExpansionRatio: 1 + (device pixel ratio − 1) × kCullRectExpansionDPRCoef (1): the document's device pixel ratio
    /// (its zoom: the device scale times the page zoom, as Blink's <c>Document::DevicePixelRatio</c>).
    /// </summary>
    public static float ExpansionRatio(float zoom) => 1 + (zoom - 1);

    /// <summary>
    /// LocalPixelDistanceToExpand: the expansion (device pixels) and its minimum; <paramref name="scale"/> the approximate
    /// minimum scale from the root's space to the local one (1 without transforms).
    /// </summary>
    public static (int Distance, int Minimum) LocalPixelDistanceToExpand(float ratio, float scale, bool smallScroller)
    {
        var minimum = 2 * (int)(ChangedEnoughDistance * ratio);
        if (smallScroller)
            return (minimum, minimum);
        var local = (int)(PixelDistanceToExpand * ratio);
        if (local == 0)
            return (minimum, minimum);
        if (scale > int.MaxValue / 64f / local)
            return (local, minimum);
        return (Math.Max((int)(scale * local), minimum), minimum);
    }

    /// <summary>IsSmallScroller: a scroller (not the root's) whose view's area is at most kSmallScrollerArea × ratio².</summary>
    public static bool IsSmallScroller(CullRect container, float ratio) => (long)container.Width * container.Height <= SmallScrollerArea * ratio * ratio;

    /// <summary>
    /// CullRect::CanExpandForScroll: a scroller is expanded for unless it prefers not to be composited (a select), the
    /// user can't scroll it, or its contents fit in its view.
    /// </summary>
    public static bool CanExpandForScroll(bool userScrollable, bool prefersNonComposited, CullRect container, CullRect contents) =>
        !prefersNonComposited && userScrollable && !(contents.Width <= container.Width && contents.Height <= container.Height);

    /// <summary>
    /// CullRect::ApplyScrollTranslation, in the space the scroller's contents are painted in (the engine's coordinates are
    /// already scrolled: <paramref name="container"/> is the scroller's view, <paramref name="contents"/> its scrolled
    /// contents' rect, both in device pixels). Not expanded: the cull rect cut to the view. Expanded
    /// (<paramref name="expansionRatio"/> not 0 and <see cref="CanExpandForScroll"/>): the whole view if the cull rect
    /// meets it (ancestors' clips are ignored), grown by <see cref="LocalPixelDistanceToExpand"/> along each axis that
    /// scrolls (half each when both do, what one can't use given to the other, at most the scroll range), cut to the
    /// contents.
    /// </summary>
    public CullRect ApplyScroll(CullRect container, CullRect contents, bool canExpand, float expansionRatio, float scale, bool smallScroller)
    {
        canExpand = canExpand && expansionRatio != 0;
        CullRect rect;
        if (canExpand)
        {
            if (!IsInfinite && !(!IsEmpty && !container.IsEmpty && container.X < Right && X < container.Right && container.Y < Bottom && Y < container.Bottom))
                return FromEdges(0, 0, 0, 0);
            rect = container;
        }
        else
        {
            rect = Intersect(container);
            if (rect.IsEmpty)
                return FromEdges(0, 0, 0, 0);
            return rect;
        }
        var (outsetX, minimum) = LocalPixelDistanceToExpand(expansionRatio, scale, smallScroller);
        var outsetY = outsetX;
        var rangeX = contents.Width - container.Width;
        var rangeY = contents.Height - container.Height;
        if (rangeX <= 0)
            outsetX = 0;
        if (rangeY <= 0)
            outsetY = 0;
        if (outsetX > 0 && outsetY > 0)
        {
            outsetX /= 2;
            outsetY /= 2;
            if (outsetX > rangeX)
                outsetY += outsetX - rangeX;
            if (outsetY > rangeY)
                outsetX += outsetY - rangeY;
        }
        outsetX = Math.Min(Math.Max(outsetX, minimum), rangeX);
        outsetY = Math.Min(Math.Max(outsetY, minimum), rangeY);
        rect = FromEdges(rect.X - outsetX, rect.Y - outsetY, rect.Right + outsetX, rect.Bottom + outsetY);
        return rect.Intersect(contents);
    }

    /// <summary>
    /// ApplyPaintProperties' expansion for a transform that may move fast (will-change, a sticky box): each axis shorter
    /// than <paramref name="distance"/> grown by it on both sides.
    /// </summary>
    public CullRect ExpandForTransform(int distance)
    {
        if (IsInfinite)
            return this;
        var (x, y, right, bottom) = (X, Y, Right, Bottom);
        if (Width < distance)
            (x, right) = (x - distance, right + distance);
        if (Height < distance)
            (y, bottom) = (y - distance, bottom + distance);
        return FromEdges(x, y, right, bottom);
    }

    public override string ToString() => IsInfinite ? "infinite" : $"{X},{Y} {Width}x{Height}";
}
