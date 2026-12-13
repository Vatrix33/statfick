using System.Numerics;
using Statventure.Graphics;
using Statventure.Render3D;
using Statventure.UI.Dom;
using Statventure.UI.Layout;

namespace Statventure.UI;

/// <summary>
/// The 3D views and still pictures a document shows (Docs/Renderer-3D.md, "3D views in the UI", "Still pictures"): each in
/// a <c>surface</c> element, a replaced element the UI lays out, clips and layers like an image, the picture filling its
/// content box. Each frame, before painting, every shown picture whose element is laid out is brought up to its content
/// box's size in device pixels and the document's zoom (the ink lines' scale), and told whether any of that box is in view
/// (<see cref="InView"/>): a view renders if it changed, a still draws only in view (<see cref="StillPictures"/>). Picking
/// maps a point of the viewport through the element's transforms into a view's picture.
/// </summary>
public sealed class SurfaceViews(UiDocument document)
{
    readonly Dictionary<UiElement, ISurfacePicture> _views = new(ReferenceEqualityComparer.Instance);

    /// <summary>Shows <paramref name="view"/> in <paramref name="surface"/> (a <c>surface</c> element) in place of what it showed.</summary>
    public void Show(UiElement surface, View3D view) => _views[surface] = view;

    /// <summary>Shows <paramref name="picture"/> (a still, GM3 step 14) in <paramref name="surface"/> in place of what it showed.</summary>
    public void Show(UiElement surface, ISurfacePicture picture) => _views[surface] = picture;

    /// <summary>Stops showing anything in <paramref name="surface"/> (the view or the picture stays the caller's).</summary>
    public void Hide(UiElement surface) => _views.Remove(surface);

    /// <summary>The view shown in <paramref name="surface"/>, if any (null for a still).</summary>
    public View3D? ViewOf(UiElement surface) => _views.GetValueOrDefault(surface) as View3D;

    /// <summary>What <paramref name="surface"/> shows, a view or a still, if anything.</summary>
    public ISurfacePicture? PictureOf(UiElement surface) => _views.GetValueOrDefault(surface);

    /// <summary>The picture a surface element shows (for <see cref="Paint.UiPainter.SurfaceTexture"/>).</summary>
    public int? Texture(UiElement element) => _views.TryGetValue(element, out var view) ? view.Texture : null;

    /// <summary>Brings up the pictures whose elements are laid out (call after the document's update, before painting).</summary>
    public void Update(Frame frame)
    {
        var viewport = document.ViewportSize;
        foreach (var (element, view) in _views)
            if (element.Document == document && element.Box is { } box)
                view.Update(frame, (int)MathF.Round(box.ContentWidth), (int)MathF.Round(box.ContentHeight), document.Zoom,
                    view is View3D || InView(box, viewport));
    }

    /// <summary>
    /// Whether any of <paramref name="box"/>'s content box is in view: inside the overflow clip (the padding box less its
    /// scrollbars, scrolled) of every scroll container it is laid out in, and, mapped by its transforms, inside the viewport
    /// (<paramref name="viewport"/>, device pixels). The painter paints more than this (its cull rect grows a scroller's view
    /// by 4000 px, Docs/Compositing-Port.md, "What the painter paints"): a still drawn only in view spends the frame's budget
    /// on what can be seen. An empty box is never in view; a box under a <c>visibility: hidden</c> isn't either.
    /// </summary>
    public static bool InView(LayoutBox box, Vector2 viewport)
    {
        if (box.Style.Visibility != Statventure.UI.Style.Visibility.Visible || box.ContentWidth <= 0 || box.ContentHeight <= 0)
            return false;
        // The content box in its container's frame, carried up the containers as LayoutBox.ViewportPosition adds them,
        // clipped at each scroll container in that container's own (scrolled) frame.
        float left = box.X + box.RelativeOffset.X + box.StickyOffset.X + box.ContentLeft, top = box.Y + box.RelativeOffset.Y + box.StickyOffset.Y + box.ContentTop;
        float right = left + box.ContentWidth, bottom = top + box.ContentHeight;
        for (var container = box.Container; container is not null; container = container.Container)
        {
            if (container.IsScrollContainer && container.Element is { } scroller)
            {
                var scroll = scroller.LayoutScroll;
                (left, top, right, bottom) = (left - scroll.X, top - scroll.Y, right - scroll.X, bottom - scroll.Y);
                left = MathF.Max(left, container.Border.Left);
                top = MathF.Max(top, container.Border.Top);
                right = MathF.Min(right, container.Border.Left + container.OverflowClipWidth);
                bottom = MathF.Min(bottom, container.Border.Top + container.PaddingBoxHeight);
                if (right <= left || bottom <= top)
                    return false;
            }
            else if (container.IsViewport)
            {
                var scroll = container.DocumentScroll;
                (left, top, right, bottom) = (left - scroll.X, top - scroll.Y, right - scroll.X, bottom - scroll.Y);
            }
            var offset = new Vector2(container.X, container.Y) + container.RelativeOffset + container.StickyOffset;
            (left, top, right, bottom) = (left + offset.X, top + offset.Y, right + offset.X, bottom + offset.Y);
        }
        var transform = UiDocument.TransformOf(box);
        if (!transform.IsIdentity)
        {
            Span<Vector2> corners = [new(left, top), new(right, top), new(left, bottom), new(right, bottom)];
            (left, top, right, bottom) = (float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
            foreach (var corner in corners)
            {
                var p = Vector2.Transform(corner, transform);
                (left, top, right, bottom) = (MathF.Min(left, p.X), MathF.Min(top, p.Y), MathF.Max(right, p.X), MathF.Max(bottom, p.Y));
            }
        }
        return MathF.Min(right, viewport.X) > MathF.Max(left, 0) && MathF.Min(bottom, viewport.Y) > MathF.Max(top, 0);
    }

    /// <summary>
    /// What the view in <paramref name="surface"/> shows at <paramref name="point"/> (viewport device
    /// pixels, as <see cref="UiInput.PointerPosition"/>; a mouse event's client point times the
    /// document's zoom): null over its background, outside its content box, or without a view (a still has nothing to pick).
    /// </summary>
    public Pick3D? Pick(UiElement surface, Vector2 point)
    {
        if (!_views.TryGetValue(surface, out var picture) || picture is not View3D view || surface.Box is not { } box)
            return null;
        var local = Matrix3x2.Invert(UiDocument.TransformOf(box), out var inverse) ? Vector2.Transform(point, inverse) : point;
        var rect = box.ViewportRect;
        var origin = new Vector2(rect.X + box.ContentLeft, rect.Y + box.ContentTop);
        var size = new Vector2(box.ContentWidth, box.ContentHeight);
        var inside = local - origin;
        if (inside.X < 0 || inside.Y < 0 || inside.X >= size.X || inside.Y >= size.Y)
            return null;
        // The picture is the content box rounded to whole pixels, stretched over it.
        var pictureSize = new Vector2(MathF.Max(1, MathF.Round(size.X)), MathF.Max(1, MathF.Round(size.Y)));
        return view.Pick(inside * pictureSize / size);
    }
}
