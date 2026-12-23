using System.Numerics;
using Statventure.Canvas;
using Statventure.Core;
using Statventure.Graphics;
using Statventure.UI.Dom;
using Statventure.UI.Layout;
using Statventure.UI.Paint.Compositing;
using Statventure.UI.Style;
using CanvasRenderer = Statventure.Canvas.Canvas;
using CanvasBorderStyle = Statventure.Canvas.BorderStyle;

namespace Statventure.UI.Paint;

/// <summary>
/// Paints a laid-out document on the canvas in CSS order (CSS 2 Appendix E): stacking contexts
/// with negative, zero and positive z-index, block backgrounds, inline content, positioned boxes;
/// overflow clips, transforms, opacity, filters, blend modes and backdrop filters; backgrounds
/// (colours, gradients, images), borders with per-side colours, box shadows, outlines, text with
/// decorations and shadows, images, form controls and scrollbars.
/// </summary>
public sealed partial class UiPainter : IDisposable
{
    readonly UiDocument _document;
    readonly PaintTarget _canvas = new();
    LayoutBox? _backgroundSource;
    readonly PropertyTreeBuilder _properties;
    /// <summary>The analysis pass's paint chunks, with their verdicts (LCD text or not).</summary>
    List<PaintChunk>? _analysis;
    /// <summary>The layers Chromium would make of the last paint (Blink's pending layers).</summary>
    internal List<PendingLayer>? Layers { get; private set; }
    /// <summary>Effects with LCD text in them (their canvas layers start from the backdrop).</summary>
    readonly HashSet<EffectNode> _lcdEffects = [];
    /// <summary>
    /// How far Blink's rounded paint offsets move what is painted now from where layout put it (in
    /// the space the canvas transforms; zero outside transformed boxes): see <see cref="PushTransformOf"/>.
    /// Every position read from layout goes through <see cref="Placed"/> or <see cref="PlacedAt"/>, so
    /// the snapping that follows is measured from the rounded origin.
    /// </summary>
    Vector2 _shift;

    /// <summary>A box's border box where it is painted (layout's place, moved by the rounded paint offsets around it).</summary>
    RectF Placed(LayoutBox box) => box.ViewportRect.Offset(_shift);

    /// <summary>A box's position where it is painted (see <see cref="Placed"/>).</summary>
    Vector2 PlacedAt(LayoutBox box) => box.ViewportPosition + _shift;

    /// <summary>
    /// Painting a background's text mask (Blink's kTextClip phase, <see cref="PaintTextClip"/>): only text is drawn,
    /// in black, without shadows or selection; decorations in black.
    /// </summary>
    bool _textClip;

    /// <summary>
    /// The colour glyphs are filled with (TextPainter::TextPaintingStyle): -webkit-text-fill-color, which is
    /// currentcolor unless set; black in a text mask.
    /// </summary>
    Color FillOf(ComputedStyle s) => _textClip ? Color.Black : s.TextFillColor ?? s.Color;

    /// <summary>A raster image by url (null while it isn't loaded), drawn as Chromium draws a decoded image (<see cref="CanvasImage"/>).</summary>
    public Func<string, CanvasImage?>? ImageTexture { get; set; }

    public UiPainter(UiDocument document)
    {
        _document = document;
        _properties = new PropertyTreeBuilder(document);
    }

    public void Dispose()
    {
        foreach (var image in _filterImages.Values)
            image?.Dispose();
        _filterImages.Clear();
        foreach (var image in _controlImages.Values)
            image?.Dispose();
        _controlImages.Clear();
    }

    readonly Dictionary<(bool Pressed, bool Dark), GpuImage?> _controlImages = [];

    /// <summary>The search cancel image in a rect (as a texture made on first use), the dark scheme's when <paramref name="dark"/>.</summary>
    void DrawSearchCancel(RectF rect, bool pressed, bool dark)
    {
        if (!_canvas.HasCanvas)
        {
            _canvas.FillRect(rect, Color.Transparent);
            return;
        }
        if (!_controlImages.TryGetValue((pressed, dark), out var image))
        {
            var rgba = ControlImages.SearchCancel(pressed, dark);
            image = _canvas.CreateTexture(rgba.Width, rgba.Height, rgba.Pixels);
            _controlImages[(pressed, dark)] = image;
        }
        if (image is not null)
            _canvas.DrawImage(image, rect);
    }

    sealed class Context
    {
        public required LayoutBox Root;
        public readonly List<LayoutBox> Negative = [];
        public readonly List<LayoutBox> Layered = [];
        public readonly List<LayoutBox> Positive = [];
    }

    /// <summary>Paints the whole document (call after <see cref="UiDocument.Update"/>). The document's hit testing uses what was painted.</summary>
    public void Paint(CanvasRenderer canvas)
    {
        // Glyphs as Chromium rasterizes them on this screen (unhinted at subpixel positions on Linux above 1×).
        canvas.FontSettings = Text.FontRenderSettings.System.AtScale(_document.DeviceScale);
        // First the paint chunks and Chromium's layerization of them, which decide where text keeps
        // LCD antialiasing; then the drawing, in the same chunks.
        _contentful = false;
        Traverse(canvas, analyze: true);
        Traverse(canvas, analyze: false, keepInk: true);
        // PaintTiming's first contentful paint: a frame with text, an image, SVG or a surface.
        if (_contentful)
            _document.PaintedContent();
    }

    bool _contentful;

    /// <summary>Goes through the paint order without drawing, for the hit regions alone.</summary>
    internal void RecordHitRegions() => Traverse(null, analyze: false);

    /// <summary>Paints for the layerization alone (no canvas): fills <see cref="Layers"/>.</summary>
    internal void Analyze() => Traverse(null, analyze: true);

    /// <summary>The engine's layers as Chromium's cc layers would be (for comparing with traces).</summary>
    internal List<PendingLayer> AnalyzeLayers()
    {
        Analyze();
        return Layers!;
    }

    void Traverse(CanvasRenderer? canvas, bool analyze, bool keepInk = false)
    {
        var version = _document.VisualVersion;
        var viewport = _document.Layout.Viewport;
        _canvas.Begin(canvas, new Vector2(viewport.Width, viewport.Height), recordOnly: analyze);
        _canvas.DevicePixelRatio = _document.Zoom;
        _fixedBackgroundObjects = -1;
        if (analyze)
        {
            _properties.Build(viewport);
            _canvas.BeginChunks();
        }
        else if (canvas is not null && _analysis is not null)
            _canvas.BeginChunks(_analysis);
        BeginCulling(viewport, keepInk);
        if (viewport.Children.FirstOrDefault() is { } root)
        {
            PaintCanvasBackground(viewport, root);
            // The view's overflow clip (LayoutView's OverflowClipRect, the property trees' viewport clip): the view less
            // its scrollbars, around everything but the document's background and the page's scrollbars, so a
            // scrollbar's transparent track shows the background, as Chromium's does (GM3 step 24). A filter's input
            // isn't clipped by it (the canvas's clip expander), its output is.
            _canvas.PushClip(new RectF(0, 0, viewport.PaddingBoxWidth, viewport.PaddingBoxHeight));
            // The root element makes the root stacking context.
            PaintNormalFlow(root);
            _canvas.PopClip();
            PaintViewportScrollbars(viewport, root);
        }
        if (analyze)
        {
            _analysis = _canvas.Chunks!;
            Layers = new Layerizer(_analysis, LcdPreference, _document.Zoom, _properties.RootEffect).Layerize();
            _lcdEffects.Clear();
            foreach (var chunk in _analysis)
                if (chunk.LcdText)
                    for (var effect = chunk.State.Effect; effect is not null && _lcdEffects.Add(effect); effect = effect.Parent)
                    {
                    }
        }
        _document.SetHitRegions(_canvas.Regions, version);
    }

    BoxProperties? PropertiesOf(LayoutBox box) => _properties.For(box);

    /// <summary>WidgetBase::ComputeLCDTextPreference: LCD text is strongly preferred below a device scale of 1.5 when the system draws it.</summary>
    LcdTextPreference LcdPreference => Text.FontRenderSettings.System.IsSubpixel && _document.DeviceScale < 1.5f ? LcdTextPreference.StronglyPreferred : LcdTextPreference.Ignored;

    /// <summary>The box takes pointer input where it is painted (pointer-events: none boxes don't, though Blink still records their hit test data).</summary>
    void Hit(LayoutBox box, RectF rect, CornerRadii radii, bool text = false, LineItem? item = null, RectF? borderBox = null) =>
        _canvas.Hit(box, rect, radii, text, item, borderBox, takesInput: box.Style.UsedPointerEvents != PointerEvents.None);

    // ---------- Stacking contexts ----------


    static bool CreatesStackingContext(LayoutBox box)
    {
        if (box.Type is BoxType.Text or BoxType.LineBreak or BoxType.Inline)
            return false;
        var s = box.Style;
        if (s.CreatesStackingContext)
            return true;
        // Flex and grid items with a z-index stack even when static.
        return s.ZIndex is not null && box.Parent is { Type: BoxType.Flex or BoxType.Grid } && !box.IsOutOfFlow;
    }

    static bool IsPositioned(LayoutBox box) => box.Style.Position != PositionKind.Static && box.Type is not (BoxType.Text or BoxType.LineBreak or BoxType.Inline);

    static int ZOf(LayoutBox box) => box.Style.ZIndex ?? 0;

    static IEnumerable<LayoutBox> ChildrenOf(LayoutBox box)
    {
        if (box.Marker is { } marker)
            yield return marker;
        foreach (var child in PaintOrderChildren(box))
            yield return child;
    }

    /// <summary>
    /// Gathers a context's layers: child stacking contexts by z-index and positioned boxes in tree order, a flex or grid container's
    /// items by their <c>order</c> (Blink's PaintLayerStackingNode::CollectLayers, which looks no further up than a layer's
    /// grandparent for it; here it counts however deep in the item the layer is, as CSS Display 4 says).
    /// </summary>
    static void Collect(LayoutBox parent, Context context)
    {
        foreach (var child in ChildrenOf(parent))
        {
            if (child.Type is BoxType.Text or BoxType.LineBreak)
                continue;
            if (CreatesStackingContext(child))
            {
                var z = ZOf(child);
                (z < 0 ? context.Negative : z > 0 ? context.Positive : context.Layered).Add(child);
                continue;
            }
            if (IsPositioned(child))
                context.Layered.Add(child);
            Collect(child, context);
        }
    }

    void PaintContext(Context context)
    {
        var root = context.Root;
        // Stable sorts: by z-index, then tree order.
        var negative = context.Negative.Select((b, i) => (b, i)).OrderBy(t => ZOf(t.b)).ThenBy(t => t.i).Select(t => t.b).ToList();
        var positive = context.Positive.Select((b, i) => (b, i)).OrderBy(t => ZOf(t.b)).ThenBy(t => t.i).Select(t => t.b).ToList();
        PaintDecorations(root);
        // Scrollbars paint with the box's background (Blink's non-overlay overflow controls), outside
        // the padding box its content is clipped to.
        PaintScrollbars(root);
        var clips = PushOwnClip(root);
        foreach (var box in negative)
            PaintLayer(box, root);
        PaintBlockBackgrounds(root, includeSelf: false);
        PaintForeground(root);
        PaintOutlines(root, includeSelf: false);
        PopClips(clips);
        // Its own outline isn't clipped by its own overflow, and comes before its layered children.
        PaintOutline(root);
        clips = PushOwnClip(root);
        foreach (var box in context.Layered)
            PaintLayer(box, root);
        foreach (var box in positive)
            PaintLayer(box, root);
        PopClips(clips);
    }

    /// <summary>The root element's stacking context.</summary>
    void PaintNormalFlow(LayoutBox rootBox)
    {
        var context = new Context { Root = rootBox };
        Collect(rootBox, context);
        PaintContext(context);
    }

    /// <summary>A child stacking context or a positioned box painted in its parent context's layer order.</summary>
    void PaintLayer(LayoutBox box, LayoutBox contextRoot)
    {
        var clips = PushClipChain(box, contextRoot);
        var expanded = PushLayerExpansion(box);
        if (!ShouldPaintLayer(box))
        {
            if (expanded)
                PopCull();
            PopClips(clips);
            return;
        }
        // Blink paints a stacked layer as a subsequence, which may start and end its own chunks.
        var subsequence = _canvas.BeginLayer(PropertiesOf(box)?.BorderBox, InkOverflowRect(box.Style, Placed(box)),
            box.Style.UsedPointerEvents == PointerEvents.None || box.Style.Visibility != Visibility.Visible, HasTwoDescendantLayers(box));
        if (CreatesStackingContext(box))
            PaintStackingContext(box);
        else
            PaintPseudoContext(box);
        _canvas.EndLayer(subsequence);
        if (expanded)
            PopCull();
        PopClips(clips);
    }

    /// <summary>
    /// Whether a box has a PaintLayer in Blink (LayoutBox::LayerTypeRequired): stacked, or a
    /// non-replaced box that clips its overflow.
    /// </summary>
    static bool HasPaintLayer(LayoutBox box) =>
        CreatesStackingContext(box) || IsPositioned(box)
        || (box.IsScrollContainer && box.Type != BoxType.Replaced && (box.Style.OverflowX != Overflow.Visible || box.Style.OverflowY != Overflow.Visible));

    /// <summary>Whether two or more PaintLayers are below a box's.</summary>
    static bool HasTwoDescendantLayers(LayoutBox box)
    {
        var count = 0;
        bool Visit(LayoutBox b)
        {
            foreach (var child in b.Children)
            {
                if (HasPaintLayer(child) && ++count >= 2)
                    return true;
                if (Visit(child))
                    return true;
            }
            return false;
        }
        return Visit(box);
    }

    void PaintStackingContext(LayoutBox box)
    {
        var s = box.Style;
        if (s.Visibility == Visibility.Collapse && box.Type != BoxType.Block)
            return;
        // Fully transparent: nothing is drawn, but it still takes input.
        var muted = s.Opacity <= 0;
        if (muted)
            _canvas.Mute();
        var shift = _shift;
        var transformed = s.HasTransform && PushTransformOf(box);
        // Nothing is culled under a filter that moves pixels (ShouldUseInfiniteCullRect).
        var unculled = !muted && MovesPixels(s);
        if (unculled)
            PushInfiniteCull();
        var rect = Placed(box);
        var clipped = 0;
        if (s.ClipPath is { } clipPath)
        {
            var inset = RectF.FromEdges(
                rect.X + clipPath.Left.ResolveOr(rect.Width, 0), rect.Y + clipPath.Top.ResolveOr(rect.Height, 0),
                rect.Right - clipPath.Right.ResolveOr(rect.Width, 0), rect.Bottom - clipPath.Bottom.ResolveOr(rect.Height, 0));
            var radii = clipPath.Radii.Length == 4 ? ResolveRadii(clipPath.Radii[0], clipPath.Radii[1], clipPath.Radii[2], clipPath.Radii[3], inset.Size).Fit(inset.Size) : CornerRadii.Zero;
            _canvas.PushClip(inset, radii);
            clipped++;
        }
        if (s.ClipRect is { } clipRect && box.IsOutOfFlow)
        {
            _canvas.PushClip(ClipRectOf(clipRect, rect));
            clipped++;
        }
        // Backdrop filters see what's behind, before the box paints.
        foreach (var filter in muted ? [] : s.BackdropFilters)
            if (filter.Kind == FilterFunctionKind.Blur && filter.Amount > 0)
                _canvas.DrawBackdropBlur(rect, BorderRadii(box, rect.Size), filter.Amount);
        var layered = !muted && (s.Opacity < 1 || s.Filters.Length > 0 || s.MixBlendMode != CssBlendMode.Normal);
        if (layered)
        {
            _canvas.PushLayer(new LayerOptions
            {
                // LCD text in it (by the layerization's verdicts) needs the backdrop under it.
                StartsFromBackdrop = PropertiesOf(box)?.BorderBox.Effect is { } effect && OwnEffectHasLcdText(effect, box),
                Opacity = s.Opacity,
                Filters = s.Filters.Select(ToCanvasFilter).ToArray(),
                Blend = s.MixBlendMode switch
                {
                    CssBlendMode.Multiply => BlendMode.Multiply,
                    CssBlendMode.Screen => BlendMode.Screen,
                    CssBlendMode.PlusLighter => BlendMode.Additive,
                    _ => BlendMode.Premultiplied,
                },
            });
        }
        var context = new Context { Root = box };
        Collect(box, context);
        PaintContext(context);
        if (layered)
            _canvas.PopLayer();
        for (var i = 0; i < clipped; i++)
            _canvas.PopClip();
        if (unculled)
            PopCull();
        if (transformed)
        {
            _canvas.PopTransform();
            PopCull();
        }
        _shift = shift;
        if (muted)
            _canvas.Unmute();
    }

    /// <summary>
    /// A transformed box's paint offset as Blink makes it (PaintPropertyTreeBuilder::
    /// UpdateForPaintOffsetTranslation): its offset in the space around it is rounded to a whole
    /// device pixel (LayoutUnit::Round, half up) for the paint offset translation, and the fraction
    /// left over (the subpixel accumulation) is kept only along the axes it can propagate along
    /// (<see cref="SubpixelAxes"/>); along the others the box and everything in it move to the rounded
    /// place, and are snapped from there. The transform's origin is measured from that place. Pushes
    /// the box's transform and moves <see cref="_shift"/>; returns true (the caller pops it).
    /// </summary>
    bool PushTransformOf(LayoutBox box)
    {
        var (transform, move) = RoundedTransform(box);
        _shift += move;
        _canvas.PushTransform(transform);
        PushCullTransform(box, transform);
        return true;
    }

    /// <summary>
    /// A transformed box's transform about its origin measured from its rounded paint offset, and
    /// how far that offset moves the box and its contents (see <see cref="PushTransformOf"/>).
    /// </summary>
    (Matrix3x2 Transform, Vector2 Move) RoundedTransform(LayoutBox box)
    {
        var rect = Placed(box);
        var scale = _canvas.Scale;
        var (keepX, keepY) = SubpixelAxes(box, rect);
        static float Round(float v, float scale) => MathF.Floor(v * scale + 0.5f) / scale;
        var move = new Vector2(keepX ? 0 : Round(rect.X, scale) - rect.X, keepY ? 0 : Round(rect.Y, scale) - rect.Y);
        return (TransformFor(box, rect.Offset(move)), move);
    }

    /// <summary>
    /// Along which axes a transformed box keeps the fraction of its paint offset (Blink's
    /// CanPropagateSubpixelAccumulation): none under will-change of transform, scale or rotate; under
    /// a current animation of transform, rotate or scale all of it if every keyframe is an identity or
    /// a translation, else none; otherwise all of it for no transform or a translation, the axes the
    /// transform doesn't scale for a scale and translation, and none for anything else (rotations,
    /// skews).
    /// </summary>
    (bool X, bool Y) SubpixelAxes(LayoutBox box, RectF rect)
    {
        var s = box.Style;
        if (s.WillChangeProperty("transform") || s.WillChangeProperty("scale") || s.WillChangeProperty("rotate"))
            return (false, false);
        if (box.Element is { } element)
        {
            var pseudo = PseudoName(box);
            if (_document.Animations.HasCurrentAnimation(element, pseudo, "transform") || _document.Animations.HasCurrentAnimation(element, pseudo, "rotate")
                || _document.Animations.HasCurrentAnimation(element, pseudo, "scale"))
            {
                var translations = _document.Animations.TransformAnimationsAre(element, pseudo, style => IsTranslation(CssTransform(style, rect)));
                return (translations, translations);
            }
        }
        var m = TransformFor(box, rect);
        if (IsTranslation(m))
            return (true, true);
        if (m.M12 == 0 && m.M21 == 0)
            return (m.M11 == 1, m.M22 == 1);
        return (false, false);
    }

    static bool IsTranslation(Matrix3x2 m) => m.M11 == 1 && m.M22 == 1 && m.M12 == 0 && m.M21 == 0;

    static string PseudoName(LayoutBox box) => box.Pseudo switch
    {
        PseudoKind.Before => "before",
        PseudoKind.After => "after",
        PseudoKind.Marker => "marker",
        _ => "",
    };

    /// <summary>Whether a box's own effects (filter, then opacity) have LCD text in them.</summary>
    bool OwnEffectHasLcdText(EffectNode effect, LayoutBox box)
    {
        for (var e = effect; e is not null && e.Owner == box; e = e.Parent)
            if (_lcdEffects.Contains(e))
                return true;
        return false;
    }

    /// <summary>A positioned box with z-index auto, or an atomic inline: painted as if it made a stacking context, except that its positioned descendants belong to the real one.</summary>
    void PaintPseudoContext(LayoutBox box)
    {
        if (box.Style.ClipRect is { } clipRect && box.IsOutOfFlow)
            _canvas.PushClip(ClipRectOf(clipRect, Placed(box)));
        PaintDecorations(box);
        PaintScrollbars(box);
        var clips = PushOwnClip(box);
        PaintBlockBackgrounds(box, includeSelf: false);
        PaintForeground(box);
        PaintOutlines(box, includeSelf: false);
        PopClips(clips);
        PaintOutline(box);
        if (box.Style.ClipRect is not null && box.IsOutOfFlow)
            _canvas.PopClip();
    }

    static RectF ClipRectOf(float?[] edges, RectF rect) => RectF.FromEdges(
        rect.X + (edges[3] ?? 0), rect.Y + (edges[0] ?? 0),
        rect.X + (edges[1] ?? rect.Width), rect.Y + (edges[2] ?? rect.Height));

    /// <summary>Is this box painted with the normal flow of its parent (not a layer of its own)?</summary>
    static bool InNormalFlow(LayoutBox box) => !CreatesStackingContext(box) && !IsPositioned(box);

    /// <summary>
    /// Flex and grid items paint like inline blocks (CSS Flexbox §5.4, Grid §9; Blink's
    /// IsPaintedAtomically): all their phases at once, in their container's foreground phase.
    /// </summary>
    static bool PaintsAtomically(LayoutBox box) =>
        box.Parent is { Type: BoxType.Flex or BoxType.Grid } && !box.IsOutOfFlow && box.Type is not (BoxType.Text or BoxType.Inline or BoxType.LineBreak);

    /// <summary>A box's children in paint order: a flex or grid container's in order-modified document order, out of flow ones as if their order was 0 (OrderLessThan).</summary>
    static IEnumerable<LayoutBox> PaintOrderChildren(LayoutBox box) =>
        box.Type is BoxType.Flex or BoxType.Grid && box.Children.Any(c => c.Style.Order != 0) ? box.Children.OrderBy(c => c.IsOutOfFlow ? 0 : c.Style.Order) : box.Children;

    // ---------- Clips ----------

    /// <summary>Clips to a scroll container's padding box (with its inner radii) for its descendants.</summary>
    int PushOwnClip(LayoutBox box)
    {
        if (!box.IsScrollContainer || box.Style.OverflowX == Overflow.Visible && box.Style.OverflowY == Overflow.Visible)
            return 0;
        var exact = Placed(box);
        var rect = Snap(exact);
        var exactPadding = new RectF(exact.X + box.Border.Left, exact.Y + box.Border.Top, box.OverflowClipWidth, box.PaddingBoxHeight);
        // Blink clips to the overflow clip rect pixel-snapped (its edges rounded).
        static float Round(float v) => MathF.Round(v, MidpointRounding.AwayFromZero);
        var padding = RectF.FromEdges(Round(exactPadding.Left), Round(exactPadding.Top), Round(exactPadding.Right), Round(exactPadding.Bottom));
        var radii = BorderRadii(box, rect.Size).Shrink(box.Border.Top, box.Border.Right, box.Border.Bottom, box.Border.Left);
        // overflow-x: visible with overflow-y: hidden still clips both (they compute to auto); clip clips one axis only.
        if (box.Style.OverflowX == Overflow.Clip && box.Style.OverflowY == Overflow.Visible)
        {
            padding = new RectF(padding.X, -1e6f, padding.Width, 2e6f);
            exactPadding = new RectF(exactPadding.X, -1e6f, exactPadding.Width, 2e6f);
        }
        else if (box.Style.OverflowY == Overflow.Clip && box.Style.OverflowX == Overflow.Visible)
        {
            padding = new RectF(-1e6f, padding.Y, 2e6f, padding.Height);
            exactPadding = new RectF(-1e6f, exactPadding.Y, 2e6f, exactPadding.Height);
        }
        _canvas.PushClip(padding, radii, exactPadding);
        PushCull(box, padding);
        return 1;
    }

    /// <summary>The clips of the scroll containers between a layer and its stacking context (inclusive), outermost first.</summary>
    int PushClipChain(LayoutBox box, LayoutBox contextRoot)
    {
        var chain = new List<LayoutBox>();
        for (var container = box.Container; container is not null; container = container.Container)
        {
            if (container.IsScrollContainer)
                chain.Add(container);
            if (container == contextRoot)
                break;
        }
        // The context root's own clip is already pushed by its context.
        chain.Remove(contextRoot);
        var count = 0;
        for (var i = chain.Count - 1; i >= 0; i--)
            count += PushOwnClip(chain[i]);
        return count;
    }

    void PopClips(int count)
    {
        for (var i = 0; i < count; i++)
        {
            _canvas.PopClip();
            PopCull();
        }
    }

    // ---------- Phases ----------

    /// <summary>Backgrounds and borders of in-flow block-level descendants, in tree order (Appendix E step 4).</summary>
    void PaintBlockBackgrounds(LayoutBox box, bool includeSelf)
    {
        if (includeSelf)
            PaintDecorations(box);
        if (box.ChildrenInline)
            return;
        foreach (var child in PaintOrderChildren(box))
        {
            if (!InNormalFlow(child) || child.Type is BoxType.Text or BoxType.Inline or BoxType.LineBreak || PaintsAtomically(child) || !ShouldPaint(child))
                continue;
            PaintDecorations(child);
            var clips = PushOwnClip(child);
            PaintBlockBackgrounds(child, includeSelf: false);
            PopClips(clips);
        }
    }

    /// <summary>Inline content, replaced content and atomic inlines of in-flow descendants (Appendix E step 7).</summary>
    void PaintForeground(LayoutBox box)
    {
        if (box.Type == BoxType.Replaced)
            PaintReplaced(box);
        if (box.Pseudo == PseudoKind.Marker && box.Inline is null && box.Style.ListStyleType is "disclosure-open" or "disclosure-closed" && box.Style.Visibility == Visibility.Visible)
            PaintDisclosure(box, box.Style.ListStyleType == "disclosure-open");
        if (box.Marker is { } marker)
            PaintMarker(marker);
        if (box.Inline is { } inline)
        {
            PaintLines(box, inline);
            return;
        }
        foreach (var child in PaintOrderChildren(box))
        {
            if (!InNormalFlow(child) || child.Type is BoxType.Text or BoxType.Inline or BoxType.LineBreak || !ShouldPaint(child))
                continue;
            if (PaintsAtomically(child))
            {
                PaintPseudoContext(child);
                continue;
            }
            var clips = PushOwnClip(child);
            PaintForeground(child);
            PopClips(clips);
            PaintScrollbars(child);
        }
    }

    void PaintOutlines(LayoutBox box, bool includeSelf)
    {
        if (includeSelf)
            PaintOutline(box);
        if (box.Inline is { } inline)
        {
            foreach (var line in inline.Lines)
                foreach (var item in line.Items)
                    if (item.Kind == LineItemKind.InlineBox && item.Box is { } inlineBox && inlineBox.Fragments?.FirstOrDefault() == item.Fragment)
                        PaintInlineOutline(box, inlineBox);
            return;
        }
        foreach (var child in PaintOrderChildren(box))
        {
            if (!InNormalFlow(child) || child.Type is BoxType.Text or BoxType.Inline or BoxType.LineBreak || PaintsAtomically(child) || !ShouldPaint(child))
                continue;
            // A box's own outline isn't clipped by its own overflow; its descendants' are.
            PaintOutline(child);
            var clips = PushOwnClip(child);
            PaintOutlines(child, includeSelf: false);
            PopClips(clips);
        }
    }

    // ---------- Backgrounds and borders ----------

    /// <summary>Whether a box's padding box (its overflow clip) has rounded corners.</summary>
    internal static bool HasInnerRadius(LayoutBox box)
    {
        var s = box.Style;
        var size = new Vector2(box.Width, box.Height);
        var radii = ResolveRadii(s.RadiusTopLeft, s.RadiusTopRight, s.RadiusBottomRight, s.RadiusBottomLeft, size).Fit(size).Shrink(box.Border.Top, box.Border.Right, box.Border.Bottom, box.Border.Left);
        return !radii.IsZero;
    }

    CornerRadii BorderRadii(LayoutBox box, Vector2 size) => BorderRadiiUnconstrained(box, size).Fit(size);

    /// <summary>
    /// The radii as Blink's CalcRadiiFor resolves them against the box's (unsnapped) size, before a rounded rect constrains
    /// them: a box's decorations are painted on its snapped border box, which ContouredBorderGeometry's
    /// PixelSnappedContouredBorder constrains them to (FloatRoundedRect::ConstrainRadii; the canvas's Fit). Constrained to
    /// the unsnapped size first, a radius as large as the box (a pill, 50 %) came out a fraction of a pixel short wherever
    /// snapping grew the box.
    /// </summary>
    CornerRadii BorderRadiiUnconstrained(LayoutBox box, Vector2 size)
    {
        var s = box.Style;
        return ResolveRadii(s.RadiusTopLeft, s.RadiusTopRight, s.RadiusBottomRight, s.RadiusBottomLeft, size);
    }

    static CornerRadii ResolveRadii(Corner tl, Corner tr, Corner br, Corner bl, Vector2 size)
    {
        Vector2 R(Corner c) => new(MathF.Max(0, c.X.ResolveOr(size.X, 0)), MathF.Max(0, c.Y.ResolveOr(size.Y, 0)));
        return new CornerRadii(R(tl), R(tr), R(br), R(bl));
    }

    static CanvasBorderStyle ToCanvas(BorderLineStyle style) => style switch
    {
        BorderLineStyle.None or BorderLineStyle.Hidden => CanvasBorderStyle.None,
        BorderLineStyle.Dashed or BorderLineStyle.Dotted => CanvasBorderStyle.Dashed,
        _ => CanvasBorderStyle.Solid,
    };

    static BorderSides SidesOf(ComputedStyle s, bool left = true, bool right = true) => new(
        new BorderSide(s.BorderTop, s.BorderTopColor ?? s.Color, ToCanvas(s.BorderTopStyle)),
        new BorderSide(right ? s.BorderRight : 0, s.BorderRightColor ?? s.Color, ToCanvas(s.BorderRightStyle)),
        new BorderSide(s.BorderBottom, s.BorderBottomColor ?? s.Color, ToCanvas(s.BorderBottomStyle)),
        new BorderSide(left ? s.BorderLeft : 0, s.BorderLeftColor ?? s.Color, ToCanvas(s.BorderLeftStyle)));

    /// <summary>A box's own decorations: outer shadows, background, inset shadows, border.</summary>
    void PaintDecorations(LayoutBox box)
    {
        if (box.Type is BoxType.Text or BoxType.LineBreak or BoxType.Inline)
            return;
        var s = box.Style;
        if (s.Visibility != Visibility.Visible)
            return;
        var rect = Placed(box);
        if (rect.Width <= 0 && rect.Height <= 0)
            return;
        var properties = PropertiesOf(box);
        if (properties is not null)
            _canvas.UseState(properties.BorderBox, box);
        var radii = BorderRadii(box, rect.Size);
        // (The decorations constrain theirs to the snapped border box.)
        var paintRadii = BorderRadiiUnconstrained(box, rect.Size);
        // The root's (or the propagating body's) background is the canvas's.
        var isRoot = box.Element is { Parent: null } && box.Pseudo == PseudoKind.None;
        // A scroller whose background goes into its scrolling contents doesn't paint it opaque here.
        _canvas.NotOpaque = properties is { ScrollTranslation: not null } && (properties.BackgroundLocation & BackgroundPaintLocation.BorderBox) == 0;
        _canvas.BeginItem(boxDecoration: true, InkOverflowRect(s, rect));
        PaintBoxDecorations(box, s, rect, paintRadii, SidesOf(s), box == _backgroundSource || isRoot);
        _canvas.EndItem();
        _canvas.NotOpaque = false;
        // An inline SVG's shapes decide where it takes input (HitSvg), which measures from layout's
        // place: its region is recorded there, the shift in its transform (Blink hit tests through the
        // paint property trees, rounded paint offsets and all). One whose shapes overflow takes input
        // where they are.
        if (box.Type == BoxType.Replaced && box.Element?.Tag == "svg")
        {
            _canvas.PushTransform(Matrix3x2.CreateTranslation(_shift));
            var layoutRect = rect.Offset(-_shift);
            if (s.OverflowX == Overflow.Visible)
                Hit(box, SvgOverflow(box), CornerRadii.Zero, borderBox: layoutRect);
            else
                Hit(box, layoutRect, radii);
            _canvas.PopTransform();
        }
        else
            Hit(box, rect, radii);
        if (properties is not null && box.IsScrollContainer)
            RecordScrolling(box, properties);
    }

    /// <summary>
    /// A box's self ink overflow (PhysicalBoxFragment::ComputeSelfInkOverflow), its display items'
    /// visual rect: the border box with its outer box shadows' reach (3 standard deviations of the
    /// blur, which is half the blur radius, plus the spread) and its outline, enclosed in whole pixels.
    /// </summary>
    internal static RectF InkOverflowRect(ComputedStyle s, RectF borderBox)
    {
        float left = 0, top = 0, right = 0, bottom = 0;
        foreach (var shadow in s.BoxShadows)
        {
            if (shadow.Inset)
                continue;
            var reach = shadow.Blur * 0.5f * 3 + shadow.Spread;
            left = MathF.Max(left, reach - shadow.OffsetX);
            top = MathF.Max(top, reach - shadow.OffsetY);
            right = MathF.Max(right, reach + shadow.OffsetX);
            bottom = MathF.Max(bottom, reach + shadow.OffsetY);
        }
        // PhysicalBoxStrut::Enclosing: whole layout units outward.
        var rect = RectF.FromEdges(borderBox.Left - MathF.Ceiling(left), borderBox.Top - MathF.Ceiling(top), borderBox.Right + MathF.Ceiling(right), borderBox.Bottom + MathF.Ceiling(bottom));
        if (s.OutlineStyle != BorderLineStyle.None && s.OutlineWidth > 0)
        {
            var extent = MathF.Max(0, s.OutlineWidth + s.OutlineOffset);
            rect = Gfx.Union(rect, borderBox.Inflate(extent));
        }
        return rect;
    }

    /// <summary>
    /// What Blink paints for a scroller in its background phase after its decorations: the scroll
    /// hit test, the scrollbars (where the engine draws them later), and the background again in the
    /// scrolling contents when it goes there.
    /// </summary>
    void RecordScrolling(LayoutBox box, BoxProperties properties)
    {
        var s = box.Style;
        var scrollTranslation = properties.ScrollTranslation;
        if (scrollTranslation is not null)
            _canvas.RecordScrollHitTest(properties.BorderBox, scrollTranslation, box, scrollTranslation.Scroll!.ContainerRect);
        // Classic (non-overlay) scrollbars paint in the background phase, before the scrolling background.
        if (box.Element is { } element && (box.HasVerticalScrollbar || box.HorizontalScrollbar > 0))
        {
            var (vertical, horizontal) = ScrollbarGeometry.For(box, Snap(Placed(box)), element.LayoutScroll.X, element.LayoutScroll.Y, _document.DeviceScale);
            if (vertical is { } v)
                _canvas.RecordScrollbar(properties.BorderBox, scrollTranslation, box, v.Bar, false);
            if (horizontal is { } h)
                _canvas.RecordScrollbar(properties.BorderBox, scrollTranslation, box, h.Bar, false);
        }
        // The scrolling contents' hit test data (an auto or scroll box), with the background when it goes there.
        var inContents = (properties.BackgroundLocation & BackgroundPaintLocation.Contents) != 0;
        if (s.OverflowX is Overflow.Auto or Overflow.Scroll || s.OverflowY is Overflow.Auto or Overflow.Scroll || inContents)
        {
            var border = box.Border;
            var rect = Placed(box);
            var contents = scrollTranslation?.Scroll!.ContentsRect.Offset(_shift) ?? new RectF(rect.X + border.Left, rect.Y + border.Top, box.PaddingBoxWidth, box.PaddingBoxHeight);
            var fill = inContents && s.BackgroundColor.A > 0 ? new Brush { Color = s.BackgroundColor } : null;
            _canvas.RecordScrollingBackground(properties.Contents, box, Snap(contents.Inflate(border.Left, border.Top, border.Right, border.Bottom)), fill);
        }
    }

    /// <summary>
    /// Chromium paints box decorations on whole device pixels: each edge rounds to the nearest pixel
    /// (its pixel-snapped rect), so 1 px borders stay crisp at fractional layout positions.
    /// </summary>
    RectF Snap(RectF rect) => SnapRect(rect, _canvas.Scale);

    /// <summary>A rect with each edge on the nearest device pixel.</summary>
    internal static RectF SnapRect(RectF rect, float scale)
    {
        float S(float v) => MathF.Round(v * scale, MidpointRounding.AwayFromZero) / scale;
        return RectF.FromEdges(S(rect.Left), S(rect.Top), S(rect.Right), S(rect.Bottom));
    }

    void PaintBoxDecorations(LayoutBox box, ComputedStyle s, RectF rect, CornerRadii radii, BorderSides sides, bool skipBackground)
    {
        var unsnapped = rect;
        rect = Snap(rect);
        PaintOuterShadows(s, rect, radii, skipBackground);
        // A control with its native look: the theme paints instead of the CSS background and border.
        var look = box.Pseudo == PseudoKind.None && box.Element is { } control ? ControlAppearance.Effective(control, s) : ControlLook.None;
        if (look is not (ControlLook.None or ControlLook.MenulistButton or ControlLook.Listbox or ControlLook.Meter))
        {
            PaintTheme(box, box.Element!, look, rect);
            PaintInsetShadows(s, rect, radii);
            return;
        }
        PaintStyledFill(s, unsnapped, rect, radii, sides, skipBackground, box, appearance: look != ControlLook.None);
        // A styled select keeps the theme's arrow.
        if (look == ControlLook.MenulistButton)
            PaintMenuListArrow(box, s, rect);
    }

    /// <summary>A box with a style that belongs to no layout box (a control's part): shadows, background and border.</summary>
    void PaintStyledBox(ComputedStyle s, RectF rect, CornerRadii radii, BorderSides sides)
    {
        var unsnapped = rect;
        rect = Snap(rect);
        PaintOuterShadows(s, rect, radii, skipBackground: false);
        PaintStyledFill(s, unsnapped, rect, radii, sides, false);
    }

    /// <summary>
    /// A box's outer shadows (BoxPainterBase::PaintNormalBoxShadow), the first one listed on top, each cut out where the
    /// box is (ClipToBorderEdge): under a background that paints an opaque colour the cut starts one device pixel inside
    /// the box, so the shadow reaches under its antialiased edge and no seam shows there.
    /// </summary>
    void PaintOuterShadows(ComputedStyle s, RectF rect, CornerRadii radii, bool skipBackground)
    {
        var opaqueBackground = !skipBackground && s.BackgroundColor.A >= 1;
        var clipInset = opaqueBackground ? 1 / _canvas.Scale : 0;
        for (var i = s.BoxShadows.Length - 1; i >= 0; i--)
        {
            var shadow = s.BoxShadows[i];
            if (!shadow.Inset)
                _canvas.DrawBoxShadow(rect, radii, new BoxShadow(new Vector2(shadow.OffsetX, shadow.OffsetY), shadow.Blur, shadow.Spread, shadow.Color), clipInset);
        }
    }

    /// <summary>The background (colour and layers), inset shadows and border, for a border box at <paramref name="unsnapped"/> snapped to <paramref name="rect"/>.</summary>
    /// <param name="box">The layout box it is (none for a control's part).</param>
    /// <param name="appearance">It has an effective appearance (a theme look kept with its CSS background).</param>
    void PaintStyledFill(ComputedStyle s, RectF unsnapped, RectF rect, CornerRadii radii, BorderSides sides, bool skipBackground, LayoutBox? box = null, bool appearance = false)
    {
        var hasInset = s.BoxShadows.Any(sh => sh.Inset);
        var background = skipBackground ? Color.Transparent : s.BackgroundColor;
        var layers = skipBackground ? [] : s.Backgrounds;
        // A colour clipped to the box's text goes through the background layers' painting (PaintFillLayerTextFillBox).
        var colorThroughText = box is not null && background.A > 0 && s.BackgroundColorClip == BackgroundClip.Text;
        // Bleed avoidance (ComputeBleedAvoidance, for a box that paints a background): under a rounded border that hides
        // the background's edge, the background shrinks by half the border; under one that doesn't, the background and the
        // border are clipped as a layer, where the border is a fill of everything outside its inner edge (the band here).
        var bleed = background.A > 0 || layers.Length > 0 ? BleedAvoidanceOf(s, radii, sides, background, layers) : BleedAvoidance.None;
        var ring = bleed == BleedAvoidance.ClipLayer ? null : BorderRing(s, rect, radii, sides);
        var shrinks = bleed == BleedAvoidance.ShrinkBackground && background.A > 0;
        if (bleed == BleedAvoidance.ClipLayer)
            _canvas.RecordClipLayer();
        if (layers.Length == 0 && !hasInset && !colorThroughText && ring is null && !shrinks)
        {
            // The common case: one primitive for background and border.
            if (background.A > 0 || sides.IsVisible)
                DrawBoxAndBorder(s, rect, background.A > 0 ? Brush.Solid(background) : null, radii, sides, bleed == BleedAvoidance.ClipLayer);
            return;
        }
        if (layers.Length > 0 || colorThroughText || shrinks)
            PaintBoxBackground(s, unsnapped, rect, radii, sides, background, layers, box, appearance);
        else if (background.A > 0)
            _canvas.DrawBox(rect, Brush.Solid(background), radii, Border.None);
        if (hasInset)
            PaintInsetShadows(s, rect, radii);
        if (ring is { } stroke)
            _canvas.StrokeRoundRect(rect, radii, stroke.Width, stroke.Color);
        else if (sides.IsVisible)
            DrawBoxAndBorder(s, rect, null, radii, sides, bleed == BleedAvoidance.ClipLayer);
    }

    /// <summary>
    /// A box's background and border in one draw: a border whose visible sides are all dashed as Blink's BoxBorderPainter
    /// draws it, side by side (GM3 step 24, <see cref="DashedBorderPainter"/>; <paramref name="clipLayer"/>: under Blink's
    /// clip layer, the box's outer edge clipping its sides once), any other in the box's primitive.
    /// </summary>
    void DrawBoxAndBorder(ComputedStyle s, RectF rect, Brush? background, CornerRadii radii, BorderSides sides, bool clipLayer)
    {
        if (DashedBorder(s, rect, radii, sides, clipLayer) is { } border)
            _canvas.DrawBox(rect, background, radii, sides, border, Matrix3x2.CreateScale(1 / _canvas.Scale) * Matrix3x2.CreateTranslation(rect.X, rect.Y));
        else
            _canvas.DrawBox(rect, background, radii, sides);
    }

    /// <summary>The draws of a border whose visible sides are all dashed (in device pixels from the box's corner), else null.</summary>
    IReadOnlyList<MaskedDraw>? DashedBorder(ComputedStyle s, RectF rect, CornerRadii radii, BorderSides sides, bool clipLayer)
    {
        if (!sides.IsVisible)
            return null;
        BorderLineStyle[] styles = [s.BorderTopStyle, s.BorderRightStyle, s.BorderBottomStyle, s.BorderLeftStyle];
        BorderSide[] all = [sides.Top, sides.Right, sides.Bottom, sides.Left];
        for (var i = 0; i < 4; i++)
            if (all[i].IsVisible && styles[i] != BorderLineStyle.Dashed)
                return null;
        var k = _canvas.Scale;
        DashedBorderPainter.Edge Edge(BorderSide side) =>
            new(side.Style == CanvasBorderStyle.None ? 0 : MathF.Round(side.Width * k), side.Color, side.IsVisible);
        var size = new Vector2(MathF.Round(rect.Width * k), MathF.Round(rect.Height * k));
        var fitted = radii.Fit(rect.Size).Scale(k);
        return DashedBorderPainter.Draws(new DashedBorderPainter.Input(size, fitted, Edge(sides.Top), Edge(sides.Right), Edge(sides.Bottom), Edge(sides.Left), clipLayer));
    }

    /// <summary>
    /// A border Blink draws as one ring (BoxBorderPainter::PaintBorderFastPath, then FillDRRect's simple case,
    /// IsSimpleDRRect): every side visible in one colour, solid (BorderEdge's effective style: a double under 3 px, a ridge
    /// or groove of 1 px is solid), on a rounded box, of one width in device pixels, its inner edge renderable, and at each
    /// corner a circle's radius whose inner radius is the outer one less the width (or both square). Such a border is one
    /// stroked rrect, a hairline at one device pixel (<see cref="PaintTarget.StrokeRoundRect"/>). Null otherwise: a square
    /// box's frame, elliptical or tight corners (a fill of the ring's path), other styles and the general path keep the
    /// band.
    /// </summary>
    (float Width, Color Color)? BorderRing(ComputedStyle s, RectF rect, CornerRadii radii, BorderSides sides)
    {
        if (radii.IsZero || !(sides.Top.IsVisible && sides.Right.IsVisible && sides.Bottom.IsVisible && sides.Left.IsVisible))
            return null;
        var color = sides.Top.Color;
        if (sides.Right.Color != color || sides.Bottom.Color != color || sides.Left.Color != color)
            return null;
        var k = _canvas.Scale;
        // Every width in whole device pixels (ComputedStyle's), one of them.
        var device = MathF.Round(sides.Top.Width * k * 1024) / 1024;
        foreach (var side in new[] { sides.Right, sides.Bottom, sides.Left })
            if (MathF.Round(side.Width * k * 1024) / 1024 != device)
                return null;
        if (!EffectivelySolid(s.BorderTopStyle, device) || !EffectivelySolid(s.BorderRightStyle, device)
            || !EffectivelySolid(s.BorderBottomStyle, device) || !EffectivelySolid(s.BorderLeftStyle, device))
            return null;
        return IsSimpleRing(rect, radii, sides.Top.Width) ? (sides.Top.Width, color) : null;
    }

    /// <summary>BorderEdge's effective style is solid: solid, a double under 3 device px, a ridge or groove of 1.</summary>
    static bool EffectivelySolid(BorderLineStyle style, float deviceWidth) =>
        style == BorderLineStyle.Solid || style == BorderLineStyle.Double && deviceWidth < 3 || style is BorderLineStyle.Ridge or BorderLineStyle.Groove && deviceWidth <= 1;

    /// <summary>
    /// The ring of <paramref name="width"/> inside a rounded rect is a simple DRRect (IsSimpleDRRect): its outer radii as
    /// FloatRoundedRect constrains them to the snapped rect, the inner ones the outer less the width (clamped at zero, as
    /// gfx::SizeF keeps them), the inner rect holding its radii (BoxBorderPainter's inner_.IsRenderable()), and at each
    /// corner a circle's radius whose inner radius is the outer one less the width, or both square. Compared in device
    /// pixels on Blink's grid (the canvas's float noise off; WebCoreFloatNearlyEqual).
    /// </summary>
    bool IsSimpleRing(RectF rect, CornerRadii radii, float width)
    {
        var k = _canvas.Scale;
        var outer = radii.Fit(rect.Size);
        var inner = outer.Shrink(width, width, width, width);
        var innerSize = new System.Numerics.Vector2(rect.Width - 2 * width, rect.Height - 2 * width);
        const float renderable = 1.0001f;
        if (inner.TopLeft.X + inner.TopRight.X > innerSize.X * renderable || inner.BottomLeft.X + inner.BottomRight.X > innerSize.X * renderable
            || inner.TopLeft.Y + inner.BottomLeft.Y > innerSize.Y * renderable || inner.TopRight.Y + inner.BottomRight.Y > innerSize.Y * renderable)
            return false;
        float D(float v) => MathF.Round(v * k * 1024) / 1024;
        static bool Near(float a, float b) => MathF.Abs(a - b) <= 1f / 512;
        var device = D(width);
        bool Simple(System.Numerics.Vector2 o, System.Numerics.Vector2 i) =>
            o == System.Numerics.Vector2.Zero && i == System.Numerics.Vector2.Zero
            || Near(D(o.X), D(o.Y)) && Near(D(i.X), D(i.Y)) && Near(D(o.X), D(i.X) + device);
        return Simple(outer.TopLeft, inner.TopLeft) && Simple(outer.TopRight, inner.TopRight)
            && Simple(outer.BottomRight, inner.BottomRight) && Simple(outer.BottomLeft, inner.BottomLeft);
    }

    void PaintInsetShadows(ComputedStyle s, RectF rect, CornerRadii radii)
    {
        if (!s.BoxShadows.Any(sh => sh.Inset))
            return;
        var padding = new RectF(rect.X + s.BorderLeft, rect.Y + s.BorderTop, rect.Width - s.BorderLeft - s.BorderRight, rect.Height - s.BorderTop - s.BorderBottom);
        var innerRadii = radii.Shrink(s.BorderTop, s.BorderRight, s.BorderBottom, s.BorderLeft);
        for (var i = s.BoxShadows.Length - 1; i >= 0; i--)
        {
            var shadow = s.BoxShadows[i];
            if (shadow.Inset)
                _canvas.DrawBoxShadow(padding, innerRadii, new BoxShadow(new Vector2(shadow.OffsetX, shadow.OffsetY), shadow.Blur, shadow.Spread, shadow.Color, Inset: true));
        }
    }

    /// <summary>A CSS gradient for a tile of this size, as a canvas brush (geometry in the tile's own box).</summary>
    static Brush? GradientBrush(ImageValue image, Vector2 size)
    {
        if (image.Stops.Length == 0)
            return null;
        float length;
        Brush brush;
        if (image.Kind == ImageKind.LinearGradient)
        {
            var angle = image.UsesCorner ? Brush.CssCornerAngle(size, image.CornerRight, image.CornerBottom) : image.Angle;
            var radians = angle * MathF.PI / 180f;
            length = MathF.Abs(size.X * MathF.Sin(radians)) + MathF.Abs(size.Y * MathF.Cos(radians));
            brush = Brush.CssLinear(size, angle, ResolveStops(image.Stops, length));
        }
        else
        {
            var center = new Vector2(image.CenterX.ResolveOr(size.X, size.X / 2), image.CenterY.ResolveOr(size.Y, size.Y / 2));
            var radii = RadialRadii(image, size, center);
            length = radii.X;
            brush = Brush.Radial(center, radii, ResolveStops(image.Stops, MathF.Max(radii.X, 1e-3f)));
        }
        return brush with { Repeat = image.Repeating };
    }

    /// <summary>The ending shape's radii (CSS Images 3 §3.2.2).</summary>
    static Vector2 RadialRadii(ImageValue image, Vector2 size, Vector2 c)
    {
        if (image.SizeKeyword.Length == 0)
        {
            var rx = image.RadiusX.ResolveOr(size.X, 0);
            var ry = image.Circle ? rx : image.RadiusY.ResolveOr(size.Y, 0);
            return new Vector2(MathF.Max(rx, 0), MathF.Max(ry, 0));
        }
        var left = c.X;
        var right = size.X - c.X;
        var top = c.Y;
        var bottom = size.Y - c.Y;
        var closestX = MathF.Min(MathF.Abs(left), MathF.Abs(right));
        var closestY = MathF.Min(MathF.Abs(top), MathF.Abs(bottom));
        var farthestX = MathF.Max(MathF.Abs(left), MathF.Abs(right));
        var farthestY = MathF.Max(MathF.Abs(top), MathF.Abs(bottom));
        switch (image.SizeKeyword)
        {
            case "closest-side":
                return image.Circle ? new Vector2(MathF.Min(closestX, closestY)) : new Vector2(closestX, closestY);
            case "farthest-side":
                return image.Circle ? new Vector2(MathF.Max(farthestX, farthestY)) : new Vector2(farthestX, farthestY);
            case "closest-corner":
            {
                if (image.Circle)
                    return new Vector2(MathF.Sqrt(closestX * closestX + closestY * closestY));
                // An ellipse through the corner with the closest sides' ratio.
                var r = closestY > 0 ? closestX / closestY : 1;
                var ry = MathF.Sqrt(closestY * closestY + closestX * closestX / (r * r));
                return new Vector2(ry * r, ry);
            }
            default:
            {
                if (image.Circle)
                    return new Vector2(MathF.Sqrt(farthestX * farthestX + farthestY * farthestY));
                var r = farthestY > 0 ? farthestX / farthestY : 1;
                // The farthest corner, with the farthest sides' aspect ratio (√2 for the default ellipse).
                var ry = MathF.Sqrt(farthestY * farthestY + farthestX * farthestX / (r * r));
                return new Vector2(ry * r, ry);
            }
        }
    }

    /// <summary>Colour stops with positions along a gradient line of this length (CSS Images 3 §3.4.3: auto positions spread evenly, never going backwards).</summary>
    static GradientStop[] ResolveStops(ColorStop[] stops, float length)
    {
        var count = stops.Length;
        var offsets = new float[count];
        var known = new bool[count];
        for (var i = 0; i < count; i++)
        {
            if (stops[i].Position is { } p)
            {
                offsets[i] = length > 0 ? p.ResolveOr(length, 0) / length : 0;
                known[i] = true;
            }
        }
        if (!known[0])
        {
            offsets[0] = 0;
            known[0] = true;
        }
        if (!known[count - 1])
        {
            offsets[count - 1] = MathF.Max(1, offsets[..(count - 1)].Where((_, i) => known[i]).DefaultIfEmpty(0).Max());
            known[count - 1] = true;
        }
        for (var i = 1; i < count; i++)
            if (known[i] && offsets[i] < offsets[i - 1])
                offsets[i] = offsets[i - 1];
        for (var i = 1; i < count; i++)
        {
            if (known[i])
                continue;
            var j = i;
            while (!known[j])
                j++;
            var start = offsets[i - 1];
            var step = (offsets[j] - start) / (j - i + 1);
            for (var k = i; k < j; k++)
            {
                offsets[k] = start + step * (k - i + 1);
                known[k] = true;
            }
        }
        return stops.Select((s, i) => new GradientStop(offsets[i], s.Color)).ToArray();
    }

    // ---------- Root background ----------

    /// <summary>The root's background paints the whole canvas; the body's does when the root has none (CSS Backgrounds 3 §2.11.2).</summary>
    void PaintCanvasBackground(LayoutBox viewport, LayoutBox root)
    {
        // The root scroller's hit test, then the document background in its scrolling contents.
        PropertyState? group = null;
        if (PropertiesOf(viewport) is { ScrollTranslation: { } rootScroll } view)
        {
            _canvas.UseState(view.BorderBox, viewport);
            _canvas.RecordScrollHitTest(view.BorderBox, rootScroll, viewport, rootScroll.Scroll!.ContainerRect);
            _canvas.UseState(view.Contents, viewport);
            group = RootElementGroup(view.Contents, root);
        }
        if (group is { } state)
        {
            // ViewPainter::PaintRootGroup: the base background alone, the Root Group's backdrop, in the view's contents
            // state; then the root's background in the Root Element Group, without the base.
            if (_document.UsedBaseBackground.A > 0)
            {
                _canvas.BeginItem(boxDecoration: true);
                _canvas.FillRect(CanvasRect(viewport), _document.UsedBaseBackground);
                _canvas.EndItem();
            }
            _canvas.UseState(state, viewport);
            _canvas.BeginItem(boxDecoration: true);
            PaintCanvasBackgroundItem(viewport, root, baseBackground: false);
            _canvas.EndItem();
            return;
        }
        _canvas.BeginItem(boxDecoration: true);
        PaintCanvasBackgroundItem(viewport, root);
        _canvas.EndItem();
    }

    /// <summary>
    /// ViewPainter's Root Element Group (the compositing spec's "pagebackdrop"): the root element's own border box state
    /// with its pre-transform (its own transform not applied) when it differs from the view's contents state, an effect
    /// (opacity, a filter, a blend mode, the isolation group around blending descendants, GM1 step 9) or a clip of its
    /// own: the document background is painted there. Null when the two are the same (the usual case).
    /// </summary>
    PropertyState? RootElementGroup(PropertyState contents, LayoutBox root)
    {
        if (PropertiesOf(root)?.BorderBox is not { } border)
            return null;
        var transform = border.Transform;
        if (transform.Owner == root && transform.Kind == "transform" && transform.Parent is { } pre)
            transform = pre;
        var state = new PropertyState(transform, border.Clip, border.Effect);
        return state == contents ? null : state;
    }

    /// <summary>The document's background rect: its scrolling contents, the viewport at least.</summary>
    RectF CanvasRect(LayoutBox viewport)
    {
        var scroll = _document.Layout.ViewportScroll;
        return Snap(new RectF(0, 0, MathF.Max(viewport.Width, viewport.ScrollWidth), MathF.Max(viewport.Height, viewport.ScrollHeight)).Offset(-scroll));
    }

    void PaintCanvasBackgroundItem(LayoutBox viewport, LayoutBox root, bool baseBackground = true)
    {
        _backgroundSource = null;
        var source = root;
        if (root.Style.BackgroundColor.A <= 0 && root.Style.Backgrounds.Length == 0
            && root.Children.FirstOrDefault(c => c.Element?.Tag == "body") is { } body)
            source = body;
        var s = source.Style;
        var canvasRect = CanvasRect(viewport);
        // Under everything, the page's base colour (a browser's white), unless an opaque background covers it (ViewPainter)
        // or the Root Group painted it apart.
        if (baseBackground && _document.UsedBaseBackground.A > 0 && s.BackgroundColor.A < 1)
            _canvas.FillRect(canvasRect, _document.UsedBaseBackground);
        if (s.BackgroundColor.A <= 0 && s.Backgrounds.Length == 0)
            return;
        _backgroundSource = source;
        if (s.BackgroundColor.A > 0)
            _canvas.FillRect(canvasRect, s.BackgroundColor);
        if (s.Backgrounds.Length > 0)
        {
            // Positioned against the root element's box.
            var rootRect = Placed(root);
            PaintCanvasBackgroundLayers(s, canvasRect, new RectF(rootRect.X, rootRect.Y, rootRect.Width, MathF.Max(rootRect.Height, viewport.Height)));
        }
    }

    // ---------- Transforms and filters ----------

    /// <summary>
    /// A box's transform about its transform-origin, in the space <paramref name="rect"/> (its border
    /// box) is in. The reference box is the border box, or the content box for transform-box:
    /// content-box and fill-box (Blink's UsedTransformBox for boxes with a CSS layout box).
    /// </summary>
    internal static Matrix3x2 TransformFor(LayoutBox box, RectF rect)
    {
        var s = box.Style;
        if (s.TransformBox is TransformBox.ContentBox or TransformBox.FillBox)
            rect = new RectF(rect.X + box.ContentLeft, rect.Y + box.ContentTop, box.ContentWidth, box.ContentHeight);
        return CssTransform(s, rect);
    }

    /// <summary>The CSS transform of a style with the reference box <paramref name="rect"/> (ComputedStyle::ApplyTransform).</summary>
    internal static Matrix3x2 CssTransform(ComputedStyle s, RectF rect)
    {
        var origin = new Vector2(rect.X + s.TransformOriginX.ResolveOr(rect.Width, rect.Width / 2), rect.Y + s.TransformOriginY.ResolveOr(rect.Height, rect.Height / 2));
        // translate, rotate and scale apply before transform (CSS Transforms 2 §7).
        var m = Matrix3x2.Identity;
        foreach (var function in s.Transform.Reverse())
            m *= function.ToMatrix(rect.Size);
        if (s.ScaleX != 1 || s.ScaleY != 1)
            m *= Matrix3x2.CreateScale(s.ScaleX, s.ScaleY);
        if (s.Rotate != 0)
            m *= Matrix3x2.CreateRotation(s.Rotate * MathF.PI / 180f);
        if (!s.TranslateX.IsZero || !s.TranslateY.IsZero)
            m *= Matrix3x2.CreateTranslation(s.TranslateX.ResolveOr(rect.Width, 0), s.TranslateY.ResolveOr(rect.Height, 0));
        return Matrix3x2.CreateTranslation(-origin) * m * Matrix3x2.CreateTranslation(origin);
    }

    static Filter ToCanvasFilter(FilterFunction f) => f.Kind switch
    {
        FilterFunctionKind.Blur => Filter.Blur(f.Amount),
        FilterFunctionKind.DropShadow => Filter.DropShadow(new Vector2(f.OffsetX, f.OffsetY), f.Amount, f.Color),
        FilterFunctionKind.Brightness => Filter.Brightness(f.Amount),
        FilterFunctionKind.Contrast => Filter.Contrast(f.Amount),
        FilterFunctionKind.Saturate => Filter.Saturate(f.Amount),
        FilterFunctionKind.Grayscale => Filter.Grayscale(f.Amount),
        FilterFunctionKind.Sepia => Filter.Sepia(f.Amount),
        FilterFunctionKind.HueRotate => Filter.HueRotate(f.Amount),
        FilterFunctionKind.Invert => Filter.Invert(f.Amount),
        _ => Filter.Opacity(f.Amount),
    };
}
