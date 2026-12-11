using System.Numerics;
using Statventure.Core;
using Statventure.UI.Paint;

namespace Statventure.Tests.Ui;

/// <summary>
/// The cull rect's rules (GM3 step 10; <see cref="CullRect"/>), Blink's own cases from Chromium 152's
/// platform/graphics/paint/cull_rect_test.cc: what intersects, and a scroller's contents cull rect
/// (<c>ApplyScrollTranslation</c>) with and without expansion, along one axis and two, a small scroller's minimum
/// expansion, a ratio of 3, no intersection. Blink states its results in the scrolled contents' space; the engine's
/// coordinates are already scrolled, so each is the same rect moved by the scroll offset.
/// </summary>
public class CullRectTests
{
    static CullRect Rect(int x, int y, int width, int height) => CullRect.FromEdges(x, y, x + width, y + height);

    /// <summary>
    /// cull_rect_test.cc's CreateCompositedScrollTranslationState: a scroller whose view is <paramref name="container"/>
    /// and whose contents of <paramref name="contentsWidth"/> × <paramref name="contentsHeight"/> start at the view's
    /// corner, scrolled by (<paramref name="scrollX"/>, <paramref name="scrollY"/>) (Blink's translation, negative).
    /// </summary>
    static CullRect Apply(CullRect cull, int scrollX, int scrollY, CullRect container, int contentsWidth, int contentsHeight, float ratio = 1)
    {
        var contents = Rect(container.X + scrollX, container.Y + scrollY, contentsWidth, contentsHeight);
        var canExpand = CullRect.CanExpandForScroll(userScrollable: true, prefersNonComposited: false, container, contents);
        return cull.ApplyScroll(container, contents, canExpand, ratio, 1, CullRect.IsSmallScroller(container, ratio));
    }

    /// <summary>A rect Blink gives in the contents' space, in the engine's (moved by the scroll).</summary>
    static CullRect Scrolled(int x, int y, int width, int height, int scrollX, int scrollY) => Rect(x + scrollX, y + scrollY, width, height);

    [Fact]
    public void IntersectsRect()
    {
        var cull = Rect(0, 0, 50, 50);
        Assert.True(cull.Intersects(new RectF(0, 0, 1, 1), 1));
        Assert.False(cull.Intersects(new RectF(51, 51, 1, 1), 1));
        Assert.False(cull.Intersects(new RectF(1, 1, 1, 0), 1));
        Assert.True(CullRect.Infinite.Intersects(new RectF(0, 0, 1, 1), 1));
        Assert.False(CullRect.Infinite.Intersects(new RectF(1, 1, 1, 0), 1));
        Assert.False(CullRect.Empty.Intersects(RectF.Empty, 1));
        // Edges only touching don't intersect.
        Assert.False(cull.Intersects(new RectF(50, 0, 10, 10), 1));
        Assert.False(cull.Intersects(new RectF(0, -10, 10, 10), 1));
    }

    /// <summary>A rect in CSS pixels is enclosed in device pixels first (PaintInfo::IntersectsCullRect's ToEnclosingRect).</summary>
    [Fact]
    public void ARectIsEnclosedInDevicePixels()
    {
        var cull = Rect(0, 0, 33, 33);
        // 20 CSS px at 1.65 is 33 device px: a rect from 20.1 CSS px starts in pixel 33.
        Assert.False(cull.Intersects(new RectF(20.1f, 0, 5, 5), 1.65f));
        // From 19.95 CSS px (32.9 device px) it starts in pixel 32.
        Assert.True(cull.Intersects(new RectF(19.95f, 0, 5, 5), 1.65f));
        Assert.Equal(Rect(32, 0, 10, 9), CullRect.Enclosing(new RectF(19.95f, 0, 5, 5), 1.65f));
    }

    [Fact]
    public void IntersectsVerticalRange()
    {
        var cull = Rect(0, 10, 50, 40);
        Assert.True(cull.IntersectsVerticalRange(0, 11, 1));
        Assert.False(cull.IntersectsVerticalRange(0, 10, 1));
        Assert.True(cull.IntersectsVerticalRange(49, 60, 1));
        Assert.False(cull.IntersectsVerticalRange(50, 60, 1));
        Assert.True(CullRect.Infinite.IntersectsVerticalRange(-1e6f, -1e6f + 1, 1));
    }

    [Fact]
    public void ApplyTransform()
    {
        var cull = Rect(1, 1, 50, 50);
        // Blink's ApplyTransform: the rect in the space a translation of (1, 1) maps from.
        Assert.Equal(Rect(0, 0, 50, 50), cull.ToLocal(Matrix3x2.CreateTranslation(1, 1), 1));
        Assert.True(CullRect.Infinite.ToLocal(Matrix3x2.CreateTranslation(1, 1), 1).IsInfinite);
        // A transform that can't be inverted leaves nothing to cull by.
        Assert.True(cull.ToLocal(Matrix3x2.CreateScale(0, 1), 1).IsInfinite);
        // Scaled by 2: half the rect, enclosed.
        Assert.Equal(Rect(0, 0, 26, 26), cull.ToLocal(Matrix3x2.CreateScale(2), 1));
    }

    [Fact]
    public void ApplyScrollTranslationSmallContainerPartialScrollingContents1()
    {
        var container = Rect(20, 10, 40, 50);
        var expected = Scrolled(20, 3986, 40, 2098, 0, -5000);
        Assert.Equal(expected, Apply(Rect(0, 0, 50, 100), 0, -5000, container, 40, 8000));
        Assert.Equal(expected, Apply(CullRect.Infinite, 0, -5000, container, 40, 8000));
        // No expansion in the direction that doesn't scroll.
        Assert.Equal(expected, Apply(Rect(30, 10, 20, 30), 0, -5000, container, 40, 8000));
    }

    [Fact]
    public void ApplyScrollTranslationSmallContainerPartialScrollingContents2()
    {
        var container = Rect(20, 10, 40, 50);
        var expected = Scrolled(1996, 3986, 2088, 2098, -3000, -5000);
        Assert.Equal(expected, Apply(Rect(0, 0, 50, 100), -3000, -5000, container, 8000, 8000));
        Assert.Equal(expected, Apply(CullRect.Infinite, -3000, -5000, container, 8000, 8000));
    }

    [Fact]
    public void ApplyScrollTranslationPartialScrollingContents1()
    {
        var container = Rect(20, 10, 300, 400);
        var expected = Scrolled(20, 1010, 300, 7000, 0, -5000);
        Assert.Equal(expected, Apply(Rect(0, 0, 300, 400), 0, -5000, container, 300, 8000));
        Assert.Equal(expected, Apply(CullRect.Infinite, 0, -5000, container, 300, 8000));
        Assert.Equal(expected, Apply(Rect(30, 10, 100, 200), 0, -5000, container, 300, 8000));
    }

    [Fact]
    public void ApplyScrollTranslationPartialScrollingContents2()
    {
        var container = Rect(20, 10, 300, 400);
        var expected = Scrolled(1020, 3010, 4300, 4400, -3000, -5000);
        Assert.Equal(expected, Apply(Rect(0, 0, 300, 400), -3000, -5000, container, 8000, 8000));
        Assert.Equal(expected, Apply(CullRect.Infinite, -3000, -5000, container, 8000, 8000));
    }

    /// <summary>
    /// A scroller scrolling both ways takes half the distance along each, and what one axis's scroll range can't use goes
    /// to the other (ApplyScrollTranslation): 1000 px to scroll across and 20,000 down, so 1000 across and 3000 down; and
    /// the other way round.
    /// </summary>
    [Fact]
    public void WhatOneAxisCantUseGoesToTheOther()
    {
        var container = Rect(0, 0, 500, 500);
        Assert.Equal(Rect(0, 0, 1500, 3500), Apply(Rect(0, 0, 500, 500), 0, 0, container, 1500, 20500));
        Assert.Equal(Rect(0, 0, 3500, 1500), Apply(Rect(0, 0, 500, 500), 0, 0, container, 20500, 1500));
    }

    /// <summary>
    /// A small scroller's view (kSmallScrollerArea, 100,000 device px², × the ratio squared): at 1.65, 495 × 495 device px
    /// (245,025) is small and 523 × 523 (273,529) isn't; at 1, 316 × 316 is and 317 × 317 isn't.
    /// </summary>
    [Fact]
    public void ASmallScrollersAreaGrowsWithTheRatioSquared()
    {
        Assert.True(CullRect.IsSmallScroller(Rect(0, 0, 495, 495), 1.65f));
        Assert.False(CullRect.IsSmallScroller(Rect(0, 0, 523, 523), 1.65f));
        Assert.True(CullRect.IsSmallScroller(Rect(0, 0, 316, 316), 1));
        Assert.False(CullRect.IsSmallScroller(Rect(0, 0, 317, 317), 1));
    }

    [Fact]
    public void ApplyScrollTranslationPartialScrollingContentsExpansionRatio()
    {
        var container = Rect(20, 10, 300, 400);
        var expected = Scrolled(5948, 11938, 6444, 6544, -9000, -15000);
        Assert.Equal(expected, Apply(Rect(0, 0, 300, 400), -9000, -15000, container, 24000, 24000, ratio: 3));
        Assert.Equal(expected, Apply(CullRect.Infinite, -9000, -15000, container, 24000, 24000, ratio: 3));
    }

    [Fact]
    public void ApplyScrollTranslationPartialScrollingContentsWithoutExpansion()
    {
        var container = Rect(20, 10, 40, 50);
        Assert.Equal(Scrolled(3020, 5010, 30, 50, -3000, -5000), Apply(Rect(0, 0, 50, 100), -3000, -5000, container, 8000, 8000, ratio: 0));
        // Not cut by an infinite cull rect: the whole view.
        Assert.Equal(Scrolled(3020, 5010, 40, 50, -3000, -5000), Apply(CullRect.Infinite, -3000, -5000, container, 8000, 8000, ratio: 0));
    }

    [Fact]
    public void ApplyScrollTranslationPartialScrollingContentsWithTinyExpansionRatio()
    {
        var container = Rect(20, 10, 40, 50);
        var expected = Scrolled(3020, 5010, 40, 50, -3000, -5000);
        Assert.Equal(expected, Apply(Rect(0, 0, 50, 100), -3000, -5000, container, 8000, 8000, ratio: 0.00001f));
        Assert.Equal(expected, Apply(CullRect.Infinite, -3000, -5000, container, 8000, 8000, ratio: 0.00001f));
    }

    [Fact]
    public void ApplyScrollTranslationNoIntersectionWithContainerRect()
    {
        Assert.True(Apply(Rect(0, 0, 50, 100), -10, -15, Rect(200, 100, 300, 400), 2000, 2000).IsEmpty);
        Assert.True(Apply(Rect(0, 0, 50, 100), -10, -15, Rect(200, 100, 300, 400), 2000, 2000, ratio: 0).IsEmpty);
    }

    [Fact]
    public void ApplyScrollTranslationWholeScrollingContents()
    {
        var container = Rect(20, 10, 300, 400);
        var expected = Scrolled(20, 10, 2000, 2000, -10, -15);
        Assert.Equal(expected, Apply(Rect(0, 0, 300, 400), -10, -15, container, 2000, 2000));
        Assert.Equal(expected, Apply(CullRect.Infinite, -10, -15, container, 2000, 2000));
    }

    [Fact]
    public void ApplyScrollTranslationWholeScrollingContentsWithoutExpansion()
    {
        var container = Rect(20, 10, 40, 50);
        Assert.Equal(Scrolled(30, 25, 30, 50, -10, -15), Apply(Rect(0, 0, 50, 100), -10, -15, container, 2000, 2000, ratio: 0));
        Assert.Equal(Scrolled(30, 25, 40, 50, -10, -15), Apply(CullRect.Infinite, -10, -15, container, 2000, 2000, ratio: 0));
    }

    /// <summary>
    /// CanExpandForScroll: not for a select (it prefers not to be composited), not where the user can't scroll, not where
    /// the contents fit the view; then the cull rect is only cut to the view.
    /// </summary>
    [Fact]
    public void OnlyAScrollerTheUserScrollsExpands()
    {
        var container = Rect(20, 10, 300, 400);
        var contents = Rect(20, -4990, 300, 8000);
        Assert.True(CullRect.CanExpandForScroll(true, false, container, contents));
        Assert.False(CullRect.CanExpandForScroll(true, true, container, contents));
        Assert.False(CullRect.CanExpandForScroll(false, false, container, contents));
        Assert.False(CullRect.CanExpandForScroll(true, false, container, Rect(20, 10, 300, 400)));
        Assert.Equal(Rect(20, 10, 280, 390), Rect(0, 0, 300, 400).ApplyScroll(container, contents, canExpand: false, 1, 1, false));
    }

    /// <summary>A layer that may move fast (will-change: transform, sticky): each axis shorter than the distance grown by it.</summary>
    [Fact]
    public void AFastLayerExpandsItsShortAxes()
    {
        Assert.Equal(Rect(-4000, 0, 8300, 5000), Rect(0, 0, 300, 5000).ExpandForTransform(4000));
        Assert.Equal(Rect(-4000, -4000, 8300, 8400), Rect(0, 0, 300, 400).ExpandForTransform(4000));
        Assert.True(CullRect.Infinite.ExpandForTransform(4000).IsInfinite);
        // The distance: 4000 × the device pixel ratio, at least twice 512 × it; a small scroller's is that minimum.
        Assert.Equal((4000, 1024), CullRect.LocalPixelDistanceToExpand(1, 1, smallScroller: false));
        // (In float, as Blink: 512 × 1.65f is a hair under 844.8, 4000 × 1.65f rounds to 6600.)
        Assert.Equal((6600, 1688), CullRect.LocalPixelDistanceToExpand(1.65f, 1, smallScroller: false));
        Assert.Equal((1024, 1024), CullRect.LocalPixelDistanceToExpand(1, 1, smallScroller: true));
        Assert.Equal((8000, 1024), CullRect.LocalPixelDistanceToExpand(1, 2, smallScroller: false));
        // (A scale whose product with the distance an int can't hold: the distance itself, as Blink's guard gives it.)
        Assert.Equal((4000, 1024), CullRect.LocalPixelDistanceToExpand(1, 1e6f, smallScroller: false));
    }
}
