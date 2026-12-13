using System.Collections.Concurrent;
using System.Numerics;
using Statventure.Core;
using Statventure.Text;
using Statventure.UI.Layout;
using Statventure.UI.Paint.Compositing;
using Statventure.UI.Style;

namespace Statventure.UI.Paint;

/// <summary>
/// What is worth painting (GM3 step 10, the user's Q12; Docs/Compositing-Port.md, "What the painter paints"), as Blink 152
/// decides it: the cull rect (<see cref="CullRect"/>) starts as the root scroller's contents cull rect, and each scroll
/// container's contents are culled to the cull rect around it cut to that scroller's overflow clip, or, for a scroller
/// the user scrolls whose contents overflow, to its whole view grown by 4000 px along the axes it scrolls (CullRectUpdater's
/// contents cull rect, <c>CullRect::ApplyScrollTranslation</c>: Blink paints that far ahead so that scrolling needs no
/// repaint for a while, and its layers' bounds take in what is painted there, so the engine's layers are Chromium's); a
/// layer whose transform may move fast (will-change, sticky) grows its cull rect the same way; a transform maps it into
/// its local space (<c>CullRect::ApplyTransform</c>); under a filter that moves pixels or an animated transform nothing
/// is culled (<c>ShouldUseInfiniteCullRect</c>). Then a stacked or positioned box is left out when its visual rect misses
/// the cull rect (<c>PaintLayerPainter::Paint</c>), a box in flow when its ink overflow does
/// (<c>BoxFragmentPainter::ShouldPaint</c>), a line when its ink's vertical range does (<c>PaintLineBoxChildItems</c>),
/// a text or inline box item when its ink does. The engine paints every frame anew, so a cull rect isn't kept from one
/// frame to the next (Blink's <c>ChangedEnough</c> has nothing to do). What is culled lies wholly outside every clip
/// around it, so no pixel changes. The engine has no ink overflow from layout: it is found here, each paint, by bounds
/// that hold everything the painter draws for a box (<see cref="InkFlow"/>, <see cref="LayerInk"/>).
/// </summary>
public sealed partial class UiPainter
{
    /// <summary>Whether the painter culls (tests paint with it off to show that culling changes no pixel).</summary>
    internal bool Culls { get; set; } = true;

    /// <summary>Whether scrollers' and fast-moving layers' cull rects are expanded as Blink's for display (off: as Blink's <c>disable_expansion</c>; for tests).</summary>
    internal bool ExpandsCullRects { get; set; } = true;

    /// <summary>Boxes in flow, lines and items tested against the cull rect in the last traversal and left out (for tests).</summary>
    internal int CulledCount { get; private set; }

    /// <summary>The hit regions the last traversal recorded (what it painted; for tests).</summary>
    internal IReadOnlyList<HitRegion> HitRegions => _canvas.Regions;

    /// <summary>The cull rect where the painter is (in device pixels of the space the canvas transforms).</summary>
    CullRect _cull = CullRect.Infinite;
    readonly Stack<CullRect> _culls = [];
    readonly Dictionary<LayoutBox, RectF> _inkFlow = [];
    readonly Dictionary<LayoutBox, RectF> _layerInk = [];

    /// <summary>Ink that can't be bounded (never culled).</summary>
    static readonly RectF Unbounded = new(-1e7f, -1e7f, 2e7f, 2e7f);

    /// <summary>
    /// Device pixels per unit of the painter's coordinates: the canvas's scale (layout's units are already zoomed, the
    /// device scale and the page zoom applied in style as Blink's zoom for the device scale; 1 without a canvas).
    /// </summary>
    float CullZoom => _canvas.Scale;

    /// <summary>
    /// Starts a traversal: the root's contents cull rect (the layout view's cull rect is infinite; its contents are the
    /// root scroller's, culled to the viewport grown as a scroller's: <see cref="ScrollCull"/>).
    /// </summary>
    /// <param name="keepInk">The draw pass after the analysis pass of one paint: nothing changed between them, so the inks found stand.</param>
    void BeginCulling(LayoutBox viewport, bool keepInk)
    {
        _culls.Clear();
        if (!keepInk)
        {
            _inkFlow.Clear();
            _layerInk.Clear();
        }
        CulledCount = 0;
        _cull = CullRect.Infinite;
        if (!Culls)
            return;
        // The root scroller (PropertyTreeBuilder.Build's scroll node): never a small scroller; the user scrolls it unless
        // the viewport's overflow is hidden.
        var container = new RectF(0, 0, viewport.PaddingBoxWidth, viewport.PaddingBoxHeight);
        var contents = new RectF(-viewport.DocumentScroll.X, -viewport.DocumentScroll.Y,
            Round(MathF.Max(viewport.ScrollWidth, container.Width)), Round(MathF.Max(viewport.ScrollHeight, container.Height)));
        var (overflowX, overflowY) = _document.Layout.ViewportOverflowValues;
        var userScrollable = overflowX is not (Overflow.Hidden or Overflow.Clip) || overflowY is not (Overflow.Hidden or Overflow.Clip);
        _cull = ScrollCull(container, contents, userScrollable, prefersNonComposited: false, root: true);
    }

    static float Round(float v) => MathF.Round(v, MidpointRounding.AwayFromZero);

    /// <summary>A scroller's contents cull rect from the cull rect where the painter is (<see cref="CullRect.ApplyScroll"/>).</summary>
    CullRect ScrollCull(RectF container, RectF contents, bool userScrollable, bool prefersNonComposited, bool root)
    {
        var zoom = CullZoom;
        var (view, all) = (CullRect.Enclosing(container, zoom), CullRect.Enclosing(contents, zoom));
        var ratio = ExpansionRatio;
        var canExpand = CullRect.CanExpandForScroll(userScrollable, prefersNonComposited, view, all);
        return _cull.ApplyScroll(view, all, canExpand, ratio, RootToLocalScale(), !root && CullRect.IsSmallScroller(view, ratio));
    }

    /// <summary>The painter's expansion ratio: 0 when it doesn't expand (<see cref="ExpandsCullRects"/> off).</summary>
    float ExpansionRatio => ExpandsCullRects ? CullRect.ExpansionRatio(_document.Zoom) : 0;

    /// <summary>
    /// GeometryMapper::SourceToDestinationApproximateMinimumScale from the root's space to where the painter is: the
    /// inverse of the canvas transform's largest axis scale.
    /// </summary>
    float RootToLocalScale()
    {
        var m = _canvas.Transform;
        var scale = MathF.Max(MathF.Sqrt(m.M11 * m.M11 + m.M12 * m.M12), MathF.Sqrt(m.M21 * m.M21 + m.M22 * m.M22));
        return scale > 0 ? 1 / scale : 1;
    }

    /// <summary>Culling is on where the painter is: not off, not in a text mask (Blink paints a mask with the mask's own rect).</summary>
    bool Culling => Culls && !_textClip && !_cull.IsInfinite;

    /// <summary>
    /// A scroll container's contents cull rect (with <see cref="PushOwnClip"/>, <paramref name="clip"/> the rect the canvas
    /// clips to, along the axes it clips): the cull rect cut to it, or for a scroller with a scroll node the user can
    /// scroll, its view grown past it (<see cref="CullRect.ApplyScroll"/>). Only a clip makes an infinite cull rect finite.
    /// </summary>
    void PushCull(LayoutBox box, RectF clip)
    {
        _culls.Push(_cull);
        if (!Culls)
            return;
        if (!PropertyTreeBuilder.NeedsScrollTranslation(box))
        {
            _cull = _cull.ApplyScroll(CullRect.Enclosing(clip, CullZoom), CullRect.Infinite, canExpand: false, 0, 1, false);
            return;
        }
        // The scroll node's rects (PropertyTreeBuilder.Visit's): the snapped padding box, the contents from its scrolled
        // origin, their size the scrolling size snapped.
        var s = box.Style;
        var scroll = box.Element?.LayoutScroll ?? Vector2.Zero;
        var contents = new RectF(clip.X - scroll.X, clip.Y - scroll.Y,
            Round(MathF.Max(box.ScrollWidth, box.OverflowClipWidth)), Round(MathF.Max(box.ScrollHeight, box.PaddingBoxHeight)));
        var userScrollable = s.OverflowX is Overflow.Auto or Overflow.Scroll || s.OverflowY is Overflow.Auto or Overflow.Scroll;
        _cull = ScrollCull(clip, contents, userScrollable, prefersNonComposited: box.Element?.Tag == "select", root: false);
    }

    /// <summary>
    /// A layer whose transform may move fast (Blink's <c>RequiresCullRectExpansion</c>: will-change of a transform
    /// property, a sticky box that scrolls): its cull rect grown by the expansion distance along each axis shorter than it.
    /// </summary>
    bool PushLayerExpansion(LayoutBox box)
    {
        var s = box.Style;
        if (!Culls || _cull.IsInfinite || ExpansionRatio == 0 || box.Type is BoxType.Text or BoxType.LineBreak or BoxType.Inline)
            return false;
        var fast = s.WillChangeProperty("transform") || s.WillChangeProperty("translate") || s.WillChangeProperty("rotate") || s.WillChangeProperty("scale")
            || s.Position == PositionKind.Sticky && PropertyTreeBuilder.StickyScrolls(box);
        if (!fast)
            return false;
        _culls.Push(_cull);
        _cull = _cull.ExpandForTransform(CullRect.LocalPixelDistanceToExpand(ExpansionRatio, RootToLocalScale(), smallScroller: false).Distance);
        return true;
    }

    /// <summary>The cull rect in a transformed box's space (<paramref name="transform"/> maps it out); infinite under an animated transform.</summary>
    void PushCullTransform(LayoutBox box, Matrix3x2 transform)
    {
        _culls.Push(_cull);
        if (TransformAnimates(box))
            _cull = CullRect.Infinite;
        else
            _cull = _cull.ToLocal(transform, CullZoom);
    }

    /// <summary>No culling inside (a filter that moves pixels: what is outside can be drawn inside).</summary>
    void PushInfiniteCull()
    {
        _culls.Push(_cull);
        _cull = CullRect.Infinite;
    }

    void PopCull() => _cull = _culls.Pop();

    bool TransformAnimates(LayoutBox box) =>
        box.Element is { } element && (_document.Animations.HasCurrentAnimation(element, PseudoName(box), "transform")
            || _document.Animations.HasCurrentAnimation(element, PseudoName(box), "rotate") || _document.Animations.HasCurrentAnimation(element, PseudoName(box), "scale")
            || _document.Animations.HasCurrentAnimation(element, PseudoName(box), "translate"));

    /// <summary>Filters that move pixels (blur, drop-shadow): FilterOperations::HasFilterThatMovesPixels.</summary>
    static bool MovesPixels(ComputedStyle s) => s.Filters.Any(f => f.Kind is FilterFunctionKind.Blur or FilterFunctionKind.DropShadow);

    /// <summary>Whether a rect where the painter is (its units, painted place) meets the cull rect.</summary>
    bool InCull(RectF rect)
    {
        if (_cull.Intersects(rect, CullZoom))
            return true;
        CulledCount++;
        return false;
    }

    /// <summary>BoxFragmentPainter::ShouldPaint: a box in flow is painted when its ink overflow meets the cull rect.</summary>
    bool ShouldPaint(LayoutBox box) => !Culling || InCull(Shifted(InkFlow(box)));

    /// <summary>
    /// Ink at layout's place moved to where it is painted (the rounded offsets' shift under a transform), grown by a pixel
    /// where there is a shift (edges rounded there may round the other way).
    /// </summary>
    RectF Shifted(RectF ink) => _shift == Vector2.Zero ? ink : ink.Offset(_shift).Inflate(1);

    /// <summary>PaintLayerPainter::Paint: a stacked or positioned box is painted when its visual rect meets the cull rect.</summary>
    bool ShouldPaintLayer(LayoutBox box) => !Culling || InCull(Shifted(LayerInk(box)));

    // ---------- Ink overflow ----------

    /// <summary>
    /// What a box and its content in flow can paint, at layout's place (viewport space before transforms; the painter
    /// adds its rounded offsets' shift): its own ink (shadows, outline, a focus ring around what it shows), its marker,
    /// its lines or its children in flow (atomic ones included, layers not: they are culled on their own), cut to its
    /// overflow clip, a range input's thumb; an svg whose overflow is visible can't be bounded.
    /// </summary>
    internal RectF InkFlow(LayoutBox box)
    {
        if (_inkFlow.TryGetValue(box, out var known))
            return known;
        var ink = ComputeInkFlow(box);
        _inkFlow[box] = ink;
        return ink;
    }

    RectF ComputeInkFlow(LayoutBox box)
    {
        var s = box.Style;
        var rect = box.ViewportRect;
        if (box.Type == BoxType.Replaced && box.Element?.Tag == "svg" && (s.OverflowX == Overflow.Visible || s.OverflowY == Overflow.Visible))
            return Unbounded;
        // An anchor's focus ring takes in its out-of-flow descendants too.
        if (s.OutlineStyle == BorderLineStyle.Auto && IsAnchor(box))
            return Unbounded;
        var ink = InkOverflowRect(s, rect);
        if (box.Element is { Tag: "input", InputType: "range" } range)
            ink = ink.Union(RangeThumb(box, range).Inflate(2));
        if (box.Pseudo == PseudoKind.Marker && box.Inline is null && s.ListStyleType is "disclosure-open" or "disclosure-closed")
        {
            var size = s.FontSize * 0.66f;
            ink = ink.Union(new RectF(rect.X - 1, rect.Bottom - size - 2, size + 2, size + 4));
        }
        var clips = box.IsScrollContainer && !(s.OverflowX == Overflow.Visible && s.OverflowY == Overflow.Visible);
        // The overflow clip, along the axes it clips: PushOwnClip's, its edges rounded (painted with a shift under a
        // transform, rounded there; ShouldPaint allows for that).
        var padding = RectF.FromEdges(Round(rect.X + box.Border.Left), Round(rect.Y + box.Border.Top),
            Round(rect.X + box.Border.Left + box.OverflowClipWidth), Round(rect.Y + box.Border.Top + box.PaddingBoxHeight));
        var oneAxis = s.OverflowX == Overflow.Clip && s.OverflowY == Overflow.Visible || s.OverflowY == Overflow.Clip && s.OverflowX == Overflow.Visible;
        var contents = RectF.Empty;
        if (clips && !oneAxis)
            // Clipped both ways: what it holds paints within its padding box, however much it holds (a scroller's rows,
            // a clipping row's text), so none of it is looked at.
            contents = box.Marker is not null || box.Inline is not null || box.Children.Count > 0 ? padding : RectF.Empty;
        else
        {
            if (box.Marker is { } marker)
                contents = contents.Union(InkFlow(marker));
            if (box.Inline is { } inline)
                contents = contents.Union(LinesInk(box, box.ViewportPosition, inline));
            else
                foreach (var child in box.Children)
                    if (InNormalFlow(child) && child.Type is not (BoxType.Text or BoxType.Inline or BoxType.LineBreak))
                        contents = contents.Union(InkFlow(child));
            if (clips && !contents.IsEmpty)
                contents = contents.Intersect(s.OverflowX == Overflow.Clip
                    ? new RectF(padding.X, Unbounded.Y, padding.Width, Unbounded.Height)
                    : new RectF(Unbounded.X, padding.Y, Unbounded.Width, padding.Height));
        }
        // A focus ring goes around the border box and, unless the box clips, what it shows.
        if (s.OutlineStyle == BorderLineStyle.Auto)
            ink = ink.Union((clips ? rect : rect.Union(contents)).Inflate(MathF.Max(0, s.OutlineOffset) + FocusRingStrokeWidth(s) + 2));
        return ink.Union(contents);
    }

    /// <summary>
    /// What a stacked or positioned box can paint where its layer is painted: a stacking context's own ink in flow and its
    /// layers' (through its transform, grown by its filters' reach); another positioned box's ink in flow (its layered
    /// descendants belong to its stacking context).
    /// </summary>
    internal RectF LayerInk(LayoutBox box)
    {
        if (_layerInk.TryGetValue(box, out var known))
            return known;
        var ink = InkFlow(box);
        if (CreatesStackingContext(box))
        {
            ink = ink.Union(ContextLayersInk(box));
            var s = box.Style;
            foreach (var filter in s.Filters)
                if (filter.Kind == FilterFunctionKind.Blur)
                    ink = ink.Inflate(filter.Amount * 3 + 2);
                else if (filter.Kind == FilterFunctionKind.DropShadow)
                    ink = ink.Union(ink.Offset(filter.OffsetX, filter.OffsetY).Inflate(filter.Amount * 3 + 2));
            if (s.HasTransform && ink != Unbounded)
                // (The painter's transform is from the rounded paint offset, under a pixel from layout's place.)
                ink = ink.Transform(TransformFor(box, box.ViewportRect)).Inflate(1);
        }
        _layerInk[box] = ink;
        return ink;
    }

    /// <summary>The ink of the layers a stacking context paints (<see cref="Collect"/>'s): stacking contexts and positioned boxes.</summary>
    RectF ContextLayersInk(LayoutBox parent)
    {
        var ink = RectF.Empty;
        foreach (var child in ChildrenOf(parent))
        {
            if (child.Type is BoxType.Text or BoxType.LineBreak)
                continue;
            if (CreatesStackingContext(child))
            {
                ink = ink.Union(LayerInk(child));
                continue;
            }
            if (IsPositioned(child))
                ink = ink.Union(LayerInk(child));
            ink = ink.Union(ContextLayersInk(child));
        }
        return ink;
    }

    /// <summary>
    /// An IFC's lines' ink (<paramref name="origin"/>: its root's place), grown by its inline boxes' outlines (painted in
    /// the outline phase around their fragments and what they hold).
    /// </summary>
    RectF LinesInk(LayoutBox root, Vector2 origin, InlineContent inline)
    {
        var ink = RectF.Empty;
        var outline = 0f;
        for (var lineIndex = 0; lineIndex < inline.Lines.Count; lineIndex++)
        {
            var line = inline.Lines[lineIndex];
            if (line.Hidden)
                continue;
            ink = ink.Union(LineRect(root, origin, line));
            foreach (var item in line.Items)
            {
                ink = ink.Union(ItemInk(root, origin, item, line, lineIndex));
                if (item.Kind == LineItemKind.InlineBox && item.Box is { } inlineBox && inlineBox.Style.OutlineStyle != BorderLineStyle.None)
                    outline = MathF.Max(outline, OutlineReach(inlineBox.Style));
            }
        }
        return outline > 0 ? ink.Inflate(outline) : ink;
    }

    /// <summary>How far an outline reaches out of the rects it goes around: a focus ring's strokes and offset, or the outline's width and offset.</summary>
    static float OutlineReach(ComputedStyle s) => s.OutlineStyle == BorderLineStyle.Auto
        ? MathF.Max(0, s.OutlineOffset) + FocusRingStrokeWidth(s) + 2
        : MathF.Max(0, s.OutlineWidth + s.OutlineOffset) + 1;

    /// <summary>A line box where it is (its text's selection and a preserved newline's highlight paint within it and their text's height).</summary>
    static RectF LineRect(LayoutBox root, Vector2 origin, LineBox line) => new(origin.X + line.Left, origin.Y + line.Top, line.Width, line.Height);

    /// <summary>A line item's ink at layout's place (<paramref name="origin"/>: its IFC root's): text, an inline box's fragment, an atomic inline's ink in flow.</summary>
    RectF ItemInk(LayoutBox root, Vector2 origin, LineItem item, LineBox line, int lineIndex) => item.Kind switch
    {
        LineItemKind.Text or LineItemKind.Generated => TextItemInk(root, origin, item, line, lineIndex),
        LineItemKind.InlineBox when item.Box is { } inlineBox => InkOverflowRect(inlineBox.Style, item.Fragment.Rect.Offset(origin + InlineOffset(inlineBox, root))),
        LineItemKind.Atomic when item.Box is { } atomic && InNormalFlow(atomic) => InkFlow(atomic),
        _ => RectF.Empty,
    };

    /// <summary>
    /// A text item's ink (Blink's InkOverflow::ComputeTextInkOverflow, bounded rather than measured): its box (the font's
    /// ascent to descent, to its line's top and bottom, a space and its letter spacing past its end, where a selection's
    /// highlight paints), its glyphs within their faces' bounding boxes (<see cref="GlyphInk"/>), its decorations, and all
    /// of that again where each text shadow is, grown by the shadow's blur.
    /// </summary>
    RectF TextItemInk(LayoutBox root, Vector2 origin, LineItem item, LineBox line, int lineIndex)
    {
        var style = item.Style;
        var offset = item.Box is { } textBox ? InlineOffset(textBox, root) : Vector2.Zero;
        var at = origin + offset + new Vector2(item.X, item.Baseline);
        var lineTop = origin.Y + offset.Y + line.Top;
        var ink = RectF.FromEdges(at.X, MathF.Min(lineTop, at.Y - item.Ascent),
            at.X + item.Width + style.FontSize + MathF.Abs(style.LetterSpacing), MathF.Max(lineTop + line.Height, at.Y + item.Descent));
        if (item.Run is { Glyphs.Count: > 0 } run)
        {
            ink = ink.Union(GlyphInk(run, at));
            if (style.AppliedDecorations.Length > 0 && DecorationsOf(root, item, line, lineIndex, origin, at) is { } decorations)
                ink = ink.Union(DecorationInk(decorations));
        }
        // (The glyphs' baseline is rounded with their parent's top: under a pixel.)
        ink = ink.Inflate(1);
        var shadowed = ink;
        foreach (var shadow in style.TextShadows)
            shadowed = shadowed.Union(ink.Offset(shadow.OffsetX, shadow.OffsetY).Inflate(shadow.Blur * 2 + 1));
        return shadowed;
    }

    /// <summary>
    /// Where a run's glyphs can paint: each glyph's place grown by its face's bounding box (every glyph of the face lies in
    /// it: the head table's for a font file, the icons' own for an icon face), with room for synthetic bold and oblique,
    /// hinting and antialiasing.
    /// </summary>
    static RectF GlyphInk(GlyphRun run, Vector2 at)
    {
        var face = run.Font.Face;
        var size = run.Style.Size;
        var unit = size / face.UnitsPerEm;
        var bounds = FaceBounds(face);
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        foreach (var glyph in run.Glyphs)
        {
            minX = MathF.Min(minX, glyph.X);
            maxX = MathF.Max(maxX, glyph.X);
            minY = MathF.Min(minY, glyph.Y);
            maxY = MathF.Max(maxY, glyph.Y);
        }
        var top = bounds.YMax * unit;
        var bottom = bounds.YMin * unit;
        var slant = run.Font.SyntheticOblique ? 0.3f * MathF.Max(MathF.Abs(top), MathF.Abs(bottom)) : 0;
        var slack = size / 16 + 2;
        return RectF.FromEdges(at.X + minX + bounds.XMin * unit - slant - slack, at.Y + minY - top - slack,
            at.X + maxX + bounds.XMax * unit + slant + slack, at.Y + maxY - bottom + slack);
    }

    readonly record struct FaceBox(float XMin, float YMin, float XMax, float YMax);

    static readonly ConcurrentDictionary<int, FaceBox> FaceBoxes = new();

    /// <summary>A face's glyphs' bounding box in font units, y up (FreeType's face bbox, the head table's; an icon face's icons' extents).</summary>
    static unsafe FaceBox FaceBounds(FontFace face) => FaceBoxes.GetOrAdd(face.Id, _ =>
    {
        var em = face.UnitsPerEm;
        FaceBox box;
        if (face.Icons is { } icons)
        {
            float xMin = 0, yMin = 0, xMax = 0, yMax = 0;
            foreach (var e in icons.Group.Extents)
            {
                xMin = MathF.Min(xMin, e.XBearing);
                xMax = MathF.Max(xMax, e.XBearing + e.Width);
                yMax = MathF.Max(yMax, e.YBearing);
                yMin = MathF.Min(yMin, e.YBearing + e.Height);
            }
            box = new FaceBox(xMin, yMin, xMax, yMax);
        }
        else if (face.FtFace is not null)
        {
            var b = face.FtFace->BBox;
            box = new FaceBox(b.XMin.Value, b.YMin.Value, b.XMax.Value, b.YMax.Value);
        }
        else
            box = default;
        // A face without a box of its own: two ems every way.
        return box.XMax > box.XMin && box.YMax > box.YMin ? box : new FaceBox(-2 * em, -2 * em, 2 * em, 2 * em);
    });
}
