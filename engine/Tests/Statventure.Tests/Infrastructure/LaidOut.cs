using Statventure.Core;
using Statventure.UI.Dom;
using Statventure.UI.Layout;

namespace Statventure.Tests.Infrastructure;

/// <summary>Where a document's elements and texts lie, as a browser's script measures them (the engine's and the game's reference tests).</summary>
static class LaidOut
{
    /// <summary>An element's border box in the viewport as getBoundingClientRect gives it (inline boxes: the union of their fragments).</summary>
    public static RectF ElementRect(UiElement element)
    {
        var box = element.Box;
        if (box is null)
            return new RectF(0, 0, 0, 0);
        if (box.Type is BoxType.Inline or BoxType.LineBreak)
        {
            if (box.Fragments is not { Count: > 0 } fragments || box.InlineRoot is not { } root)
                return new RectF(0, 0, 0, 0);
            var origin = root.ViewportPosition + box.RelativeOffset;
            var union = fragments[0].Rect;
            foreach (var fragment in fragments.Skip(1))
                union = RectF.FromEdges(MathF.Min(union.Left, fragment.Rect.Left), MathF.Min(union.Top, fragment.Rect.Top), MathF.Max(union.Right, fragment.Rect.Right), MathF.Max(union.Bottom, fragment.Rect.Bottom));
            return new RectF(origin.X + union.X, origin.Y + union.Y, union.Width, union.Height);
        }
        return box.ViewportRect;
    }

    /// <summary>Each text node's line fragments in the viewport (one rectangle per line, as a Range's client rects).</summary>
    public static Dictionary<UiText, List<RectF>> TextFragments(UiDocument document)
    {
        var result = new Dictionary<UiText, List<RectF>>();
        void Visit(LayoutBox box)
        {
            if (box.Inline is { } inline)
            {
                var origin = box.ViewportPosition;
                foreach (var line in inline.Lines)
                {
                    var lastSeparate = false;
                    foreach (var item in line.Items)
                    {
                        if (item.Kind != LineItemKind.Text || item.Box?.TextNode is not { } node)
                            continue;
                        var rect = new RectF(origin.X + item.X, origin.Y + item.Baseline - item.Ascent, item.Width, item.Ascent + item.Descent);
                        if (!result.TryGetValue(node, out var list))
                            result[node] = list = [];
                        // Pieces of one node on one line (font fallback runs) join into one rectangle.
                        // (Chromium keeps hanging spaces and preserved newlines as fragments of their own.)
                        if (list.Count > 0 && !item.Hanging && item.Width > 0 && !lastSeparate && MathF.Abs(list[^1].Y - rect.Y) < 0.01f && MathF.Abs(list[^1].Right - rect.X) < 0.01f && list[^1].Height == rect.Height)
                            list[^1] = RectF.FromEdges(list[^1].Left, list[^1].Top, rect.Right, list[^1].Bottom);
                        else
                            list.Add(rect);
                        lastSeparate = item.Hanging || item.Width == 0;
                    }
                }
            }
            foreach (var child in box.Children)
                Visit(child);
            if (box.Marker is { } marker)
                Visit(marker);
        }
        Visit(document.Layout.Viewport);
        return result;
    }
}
