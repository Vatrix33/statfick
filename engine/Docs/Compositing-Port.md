# Compositing port (LCD vs grayscale text)

User decision (2026-10-24): match Chromium exactly — text is grayscale where Chromium 152 puts it in a
cc layer that can't use LCD text, LCD elsewhere. This needs Blink's layerization.

## Ground truth

`contentTracing` with `disabled-by-default-cc.debug` (+ `devtools.timeline.layers`, `viz.quads`) records
`LayerTreeHostImpl:snapshot` instant events. `args.snapshot.active_tree.layers` (with `children`) has,
per cc layer: `layer_name` (Blink debug name: "LayoutFlexibleBox (positioned) ASIDE id='x' class='y'"),
`compositing_reason_ids` (e.g. RootScroller, OverflowScrolling, FixedPosition, BackdropFilter, Overlap,
Scrollbar, Canvas, WillChangeTransform), `layer_quad` (screen quad), `contents_opaque`,
`lcd_text_disallowed_reason` (none, no-text, background-color-not-opaque, contents-not-opaque, …),
`owner_node`, `draws_content`. The renderer's tree is the one with a "LayoutView" layer.

Findings on the game (2026-10-24, 1× and 1.65 alike): the root scrolling contents layer is opaque (LCD);
the fixed side menu (`.main-tools`, fixed + scroller) is its own layer by **Overlap** (MergeFixedLayers:
fixed-only transforms try to merge first) and not opaque (its box shadow widens the layer) → grayscale;
modal layers are FixedPosition + BackdropFilter; their scrolling panels and later siblings that overlap
become Overlap layers; scrollbars are their own layers (RasterInducingScroll is stable on Linux).

## Blink rules collected (Chromium 152)

- LCD text preference: DSF ≥ 1.5 → kIgnored; else kStronglyPreferred (WidgetBase::ComputeLCDTextPreference).
- Direct reasons (CompositingReasonFinder::DirectReasonsForPaintProperties): animations of
  transform/scale/rotate/translate/opacity/filter/backdrop-filter; will-change (transform,
  opacity, filter, backdrop-filter, …; top/left/… → WillChangeOther); 3D transforms; perspective/
  preserve-3d with 3D descendants; root scroller; fixed position when the layout viewport has
  overflow (kFixedPosition), sticky with a scroll-dependent offset; backdrop-filter; 3D scene leaf.
- Composited scrolling (PaintArtifactCompositor::ComputeNeedsCompositedScrolling): direct reasons →
  yes; not user scrollable → no; select / <input> scrollers prefer non-composited; if LCD preference
  isn't kStronglyPreferred → yes; else yes only when the first chunk after the ScrollHitTest chunk
  (skipping chunks in the same transform as the hit test) is in the scroll translation, the overflow
  clip, the same effect, and its rect_known_to_be_opaque contains the scroll contents rect.
- Layerize (Layerizer::LayerizeGroup): chunks grouped by effect recursively; each chunk → pending
  layer (types: ScrollHitTest layer if composited scroll, foreign, scrollbar layer (RasterInducingScroll
  → every scrollbar with a scroll translation), other). A new layer whose nearest directly composited
  transform is seen for the first time can't merge (except fixed-only / sticky-only transforms:
  MergeFixedLayers, MergeStickyLayers stable). Else try merging into earlier layers in the group
  (reverse order, distance limit 0x10000000); stop at the first that MightOverlap → overlap layer.
  Subgroups that produced exactly one layer may be decomposited (DecompositeEffect: no direct
  reasons, CanUpcastWith, blend mode rules) and then merged like a chunk.
- PendingLayer::CanMerge: CanUpcastWith (same effect; transforms in the same compositing boundary —
  same nearest directly composited ancestor, or fixed-only/sticky-only mergeable; same nearest
  composited scroll translation; clip chains within the boundary; scroll translations covered);
  sparsity: merged area − (home + guest) ≤ 10000·DPR²; opaque: MaximumCoveredRect of mapped rects;
  text_known_to_be_on_opaque_background rules; with kStronglyPreferred, refuse merges that would lose
  LCD text of a side that had it.
- Opaque: DrawingDisplayItem::CalculateRectKnownToBeOpaqueForRecord (≤ 8 ops; Save skipped, ClipRect
  narrows; DrawRect/IRect/RRect (inset 0.3·radius)/opaque images with opaque solid colour or opaque
  shader and no colour-changing flags; MaximumCoveredRect). Chunk: rect_known_to_be_opaque =
  MaximumCoveredRect over items; text_known_to_be_on_opaque_background = each text item's visual rect
  inside the chunk's opaque rect so far.
- Background layers in the opaque analysis (2026-11-06, with the background-layer port; Engine-Plan.md Progress,
  "Background layers as Blink paints them"): a layer one tile covers is drawn as that tile (`PaintFastBottomLayer` for the
  bottom layer, square boxes too since `ContouredRect::HasRoundCurvature` holds without radii, else
  `OptimizeToSingleTileDraw`): a DrawRect/DrawRRect with the gradient's shader, opaque when every stop is; a repeated tile
  is a DrawRect with a picture shader (`GeneratedImage::DrawPattern`), never opaque (`PaintShader::IsOpaque`,
  `kPaintRecord`). The game's dialog headers depend on it: `settings` and `companions` at 1× composite as Chromium only
  with the header's gradient one tile (101.296875 px tall with a 1 px border, one tile only by the snapped size the fast
  path tests). Checked in Chromium with layer traces and `LayerTree.snapshotCommandLog` (a single tile is a dithered
  gradient `drawRect`, a pattern a picture shader).
- cc layer: contents_opaque = background colour not transparent && rect_known_to_be_opaque contains the
  layer rect; else contents_opaque_for_text = has text && text known on opaque background. cc
  LCD disallowed: will-change transform (node or ancestors), transform animation, filter/backdrop
  filter effect node (lcd_text_disallowed_by_*), non-integral offset (unless raster translation
  aligns), !contents_opaque_for_text.
- Save layers in a layer's display list: SaveLayerAlpha keeps LCD (kInitWithPrevious) unless the
  list has a SaveLayerOp (filter, blend mode); isolation groups (opacity 1) around blending
  descendants. A kInitWithPrevious layer starts with the backdrop's colours whatever the target's pixel format (Skia
  draws the prior device into it; "The target's format", 2026-11-15).
- Which verdict a drawing gets (2026-11-06, Engine-Plan.md Progress, "Text first in a paint chunk"): cc rasters a
  layer's tiles with or without LCD text as a whole (`TileManager`: `playback_settings.use_lcd_text =
  tile->can_use_lcd_text()`; `RasterBufferProvider`: an unknown pixel geometry turns LCD off), so every display item
  takes the verdict of the layer its chunk went to. A display item joins its chunk when it ends, after its drawings
  were recorded (`DrawingRecorder`'s destructor → `PaintController::CreateAndAppend` → `PaintChunker::
  IncrementDisplayItemIndex` → `EnsureCurrentChunk`): the current chunk, or a new one when one will start
  (`WillCreateNewChunk`: a forced new chunk, or other properties). The engine draws while it records, so text in an
  item takes the verdict of the chunk that will be current when the item ends, which may not exist yet:
  `PaintTarget.UseChunkTextVerdict` before each text drawing (glyph runs and a control's laid-out label). Before
  that fix the verdict was set only when a chunk was made (at an item's end, or at a hit test rect or a drawing
  outside an item), so text first in a chunk (in an `overflow: hidden` or `clip` box, after a stacked layer's
  subsequence) took the previous chunk's: grayscale where Chromium has LCD after a chunk without text, LCD where it
  has grayscale after an LCD layer.
- `background-clip: text` (GM1 step 1a, 2026-11-13; `Docs/Game/Foundation.md`, "How it works", step 1a):
  `BoxPainterBase::PaintFillLayerTextFillBox` clips to the box's snapped border box, opens a layer (a SaveLayerOp), paints
  the layer's colour and image into it, opens a second layer with `SkBlendMode::kDstIn` and paints the box's text into
  it in black (the `kTextClip` phase), then closes both.
  - *In the display item:* a save, a clip and a save layer, which end the item's opaqueness analysis.
    `PaintTarget.PushTextClipLayer` records them so.
  - *The mask layer:* `PushTextMask` composites it with `BlendMode.DestinationIn` (`Graphics/PipelineCache.cs`: the
    destination times the source's alpha). Text drawn into it is grayscale: it is drawn into a transparent save layer,
    whatever the chunk's verdict.
  - *Not modelled:* cc's rule that a SaveLayerOp in a cc layer's record keeps that layer's SaveLayerAlpha ops from
    preserving LCD text (`PaintOpBuffer`'s `has_effects_preventing_lcd_text_for_save_layer_alpha`). Text in a translucent
    element sharing a cc layer with a clip-text box is grayscale in Chromium at 1×, LCD in the engine. No captured game
    screen is expected to have a clip-text box.
- Icons (GM1 step 7; `Docs/Game/Foundation.md`, "How it works", step 7): an icon is a glyph of an icon face in a text
  run, drawn by `Canvas.DrawGlyphs` as its outline through the path fill. *Its part in the verdict:* the painter records
  its run as text (`PaintTarget.DrawGlyphs`: `Record(…, text: true)`, `UseChunkTextVerdict`), so a chunk holding an icon
  is a text chunk for the layerization (`contents_opaque_for_text`, text known to be on an opaque background) as
  Chromium's chunk holding the fallback glyph it stands for was (the drawing's recorded bounds the icon face's box).
  *Its own drawing:* always grayscale with no mask gamma, whatever the chunk's verdict (`Canvas.TextLcd` isn't
  read for it), as Chromium fills an inline SVG path, the icons' reference (`Ui/IconReferenceTests`); letters beside it
  keep the verdict. Why not LCD: an icon isn't a glyph of a font, Skia never draws a path with LCD coverage, and the
  comparison with Chromium is with its path fill.
- A text's y is rounded against its parent's offset (`TextFragmentPainter`'s `ComputeBoxGeometry`; GM1 step 1a).
  - *The parent:* the innermost inline box around it that has a box fragment on the line
    (`LayoutInline::ComputeInitialShouldCreateBoxFragment`: positioned, translucent, filtered, blended, clipped, a
    background, a border, a shadow, padding, margin or an outline), else the line. `BoxFragmentPainter` passes a box
    item's own offset as the parent offset to its children.
  - *Before:* the engine rounded every text against its line's top, so text in a relatively placed span could be one
    device pixel off at fractional scales.
- Turned text (GM4 step C2, 2026-12-24; `Canvas/CanvasText.cs` `DrawTurned`, `SkiaGlyphs.RenderTurned`; the fixtures
  `text-turned` and `text-down` of `TransformPaintReferenceTests`): under a matrix that turns, slants or mirrors, each
  glyph's image is made with the matrix.
  - *The size* it is outlined at is the matrix's height without its rotation (`SkScalerContextRec::computeMatrices`,
    `PreMatrixScale::kVertical`), and the rest of the matrix turns the outline.
  - *Hinting* only where the text still runs along the pixels, across or down (`SkTypeface_Fontations::onFilterRec`).
  - *Its place* goes to quarter pixels on both axes; a baseline along the pixels is still rounded to a whole one
    (`computeAxisAlignmentForHText`).
  - *LCD* by the same rules as other text: Chromium colours the edges of turned text too, which the engine had ruled
    out.
  - *What it costs* (measured 2026-12-25, Release): standing still, nothing beyond straight text. Text that an animation
    turns has new images every frame, about 15 µs a glyph (a line of 45 characters 0.7 ms a frame, 16 to 20 ms in the
    frame that clears the full atlas, about every 1,900th); straight text whose size changes costs about the same. The
    images are forgotten when their atlas is cleared (`TurnedGlyphs`), so the store never holds more than the atlas
    (about 76,000 images).
- Four rules ported by GM1 step 9 (2026-11-14; `Docs/Game/Foundation.md`, "How it works", step 9; the fixtures
  `Ui/LcdTextRuleReferenceTests`, main frames at 1 and 1.65, each case's LCD verdict read from Chromium's pixels and its
  cc trace):
  - *Skia's 48 px limit* (`SkScalerContext.cpp` `too_big_for_lcd`, `SK_MAX_SIZE_FOR_LCDTEXT`): a glyph run larger than 48
    device px is no LCD mask. With a matrix that only translates, the text size past 48 (48 itself keeps LCD); with one
    that scales or skews, the size squared times the signed area of the 2×2 part (each entry `sk_relax`ed to 1/1024) past
    48². One verdict per run (`Canvas/CanvasText.cs`, `TooBigForLcd`). Skia then draws it exactly as text in a layer
    without LCD, which the engine already had; Fontations ignores `kGenA8FromLCD`; Skia's full-to-normal hinting for
    non-LCD text changes nothing, the engine's Full and Medium loading alike.
  - *cc's save layers* (in place of the rule two items up, which made all of a layer's text grayscale when the layer held
    a filter or a blend): Blink's `StartEffect` (`paint_chunks_to_cc_layer.cc`) records a filter and a blend mode as a
    `SaveLayerOp` and opacity alone (an isolation group too) as a `SaveLayerAlphaOp` (a backdrop filter's, a
    `SaveLayerFiltersOp`, is a layer's own: a backdrop filter is a direct compositing reason). A `SaveLayerOp` in a layer's
    record sets `has_effects_preventing_lcd_text_for_save_layer_alpha` (`paint_op_buffer.cc`), and only then do the
    record's `SaveLayerAlphaOp`s lose `kPreserveLCDText | kInitWithPrevious` (`paint_op.cc`; a `SaveLayerOp` never has
    them); Skia gives a layer without `kPreserveLCDText` an unknown pixel geometry (`SkCanvas.cpp`), so its text is
    grayscale. So: text in no save layer keeps its layer's verdict; text in save layers is grayscale when the layer's
    record holds a `SaveLayerOp` (its own among them), else keeps LCD (`Layerizer.TextKeepsLcdInLayer`).
  - *The root element is a stacking context* (`StyleAdjuster`'s `ForcesStackingContext` for `is_document_element`), so
    it is the isolation group around blending descendants no nearer stacking context holds
    (`NeedsEffectIgnoringClipPathAnd2DScale`: a stacking context whose layer `HasNonIsolatedDescendantWithBlendMode`), an
    effect node under the root effect; not the body's, not the view's (`PropertyTreeBuilder.CreatesStackingContext`).
    With it, `ViewPainter::PaintRootGroup`: the view's base background alone (the Root Group's backdrop) in the view's
    contents state, then the root's background in the Root Element Group's state, the root's border-box state without
    its own transform, without the base (`UiPainter.PaintCanvasBackground`, `RootElementGroup`).
  - *A decomposited blend mode's merge* (`PendingLayer::CanMerge` with `force_merge`): it merges whatever the sparsity
    or the text, and the merged layer keeps `Merge`'s defaults: nothing known opaque and no text known to be on an opaque
    background (the engine had kept the home layer's text verdict). Where LCD text is strongly preferred (below 1.5)
    the next layer with text on an opaque ground then refuses to merge into it: in `lcd-blend` at 1 an opacity box after
    the root's blend is a layer of its own (Overlap) and keeps LCD, at 1.65 one layer (`Layerizer.Merge`).

## The iframe and the main frame (2026-11-14)

**A `Tools/PaintReference` capture is an iframe; the game's and the editor's documents are main frames.** For the same
markup, Chromium 152 can composite a fixed (or otherwise separately composited) box over the page differently in the two,
and give its text another LCD verdict. The engine models every document as a main frame and is right for the game. Found
by GM1 step 8's tooltip fixture: the engine drew the tooltip's text grayscale, the fixture LCD.

- **Why, from Blink's source:**
  - *The root scroller:* `CompositingReasonFinder::RequiresCompositingForRootScroller` gives `kRootScroller` only to
    `IsGlobalRootScroller()`, the page's root scroller: the main frame's LayoutView. So the main frame's scroll translation
    is directly composited even when nothing scrolls; an iframe's isn't.
  - *A fixed box:* gets `kFixedPosition` only when its frame's layout viewport `HasOverflow()`
    (`CompositingReasonsForScrollDependentPosition`; the viewport-scroll reasons only in the outermost main frame).
  - *In the main frame:* the fixed box's paint offset translation hangs off the root transform, outside the composited
    scroll translation, so it isn't in the page contents' compositing boundary (`PendingLayer::CanUpcastWith`). It can't
    merge into the page's layer; it overlaps it, so it is a layer of its own (the trace names its reasons `Viewport,
    OverflowScrolling` while the page doesn't overflow, `Overlap` when it does).
  - *Its verdict:* the layer's own, from cc's `PictureLayerImpl::ComputeLCDTextDisallowedReason`. Without
    `contents_opaque_for_text` (text known to be on an opaque background) and with no opaque background colour, the
    reason is `kBackgroundColorNotOpaque`.
  - *The tooltip:* its 2 px radius and its shadow (drawn inside save, clip, restore) each end its display item's opaque
    analysis. With the radius under an opaque border the gradient is painted under a rounded clip (the bleed avoidance's
    shrinking, `BoxPainterBase::PaintFillLayer` off its fast path); and with the box's fractional height one tile doesn't
    cover it, so it is also a pattern, not known to be opaque (`DrawTiledBackground`'s single-tile test). So its text
    isn't known to be on an opaque background, and it is grayscale.
  - *In a non-overflowing iframe:* nothing is directly composited, and the frame's content, the fixed box included, merges
    into the host page's opaque scrolling layer with LCD text.
- **The probe** (`claude-work/gm1/lcd/`: `LayerProbe`, the cc layer trace of `Tools/GameReference/layers.cjs`, the markup
  rendered both ways at 1 and 1.65). A fixed `sv-top-layer` (inset 0, z-index max) holds a box with a leather gradient,
  a border, Lato 14px/1.6, over a parchment page:
  - *In the main frame,* two layers every time: the page's scrolling background (opaque, LCD) and `SV-TOP-LAYER` (not
    opaque). Its LCD is `none` for the plain box. It is `background-color-not-opaque` with a 2 px radius, the
    `0 10px 30px` shadow, both (the tooltip), a solid colour with both, or a translucent background.
  - *In the iframe,* one layer (everything LCD), unless the iframe's page overflows: then the top layer is an `Overlap`
    layer, grayscale, as in the main frame.
  - *The pixels:* Chromium against itself (main frame against iframe, the 800 × 600 tooltip scene) differs in 2,777 pixels
    past 12 levels at 1 (0.58 %) and 5,234 at 1.65 (0.40 %). Step 8 measured 2,830 and 5,515 between the engine and its
    iframe fixture.
- **What changed:** `Tools/PaintReference` takes a fixture field `mainFrame: true`. The fixture's page is the own document
  of a `WebContentsView` of the fixture's size over the window, and everything else is done the same. A fixture without
  the field is captured exactly as before: the `stylesheet-rule` and `chunk-text` lists captured again came out byte for
  byte, their rectangles and computed values too.
  - *Sizes:* a main-frame fixture's size must be whole DIPs, so use sizes that are whole device pixels at 1.65 (multiples
    of 20 px). An iframe can be 664.85 px tall where a view can't, and a layout a fraction apart moves every pane.
  - *When to use it:* for any screen with a fixed box or a box composited apart from the page's layer over it: the top
    layer (tooltips, select lists, validation bubbles) and fixed dialogs or overlays.
  - *The engine's fixtures:* `Ui/TopLayerReferenceTests` (`Reference/top-layer-fixtures.json`, main-frame, 480 × 240,
    a page with two lines of text and boxes in its top layer), each at 1 and 1.65 against Chromium's main frame, pixels
    past 12 levels (limits 230 and 627):
    - `top-layer-tooltip`, the tooltip, two lines and one: 8 and 48. The same markup in an iframe (recorded, not a
      test) differs from the engine in 3,385 pixels at 1 (2.94 %) and 6,564 at 1.65 (2.09 %).
    - `top-layer-plain`, the two-line box alone without radius or shadow (LCD): 0 and 0.
    - `top-layer-radius`, the radius alone (grayscale): 4 and 24. Its box has a height of whole pixels, so its gradient
      is one tile and only the rounded clip ends the analysis.
    - `top-layer-shadow`, the shadow alone (grayscale): 0 and 0.
    - The test also checks each fixture's layers as the main frame's trace has them (the page's layer opaque with LCD;
      the top layer an overlap layer, not opaque, its reason the fixture's), at both scales.
    - *A layer has one rect known to be opaque:* with two boxes even the plain one is grayscale in Chromium's main frame
      and in the engine (the second box's text is off the layer's opaque rect). The variations have one box each.
- **The editor's screens** have no fixed boxes. `checks-problems` and `references-list` at 1.65 composite the same in
  Chromium's main frame as in its iframe (six and eight layers).

## Layout units (GM1's engine task of Q34, 2026-11-14 and 15)

**Blink lays every box out in LayoutUnits, at every scale; the engine now does too.** Not compositing, but it decides which
device pixel a border, a glyph row or a layer's edge falls on, so it is kept here beside the rules that read those pixels.
Found by GM1 step 9's start screen at 1.65: its dialog at 263.9969 device px where Chromium has 264.0, so the buttons'
borders at 314.4969 snapped a pixel left of Chromium's 314.5 (about 2,100 pixels a light start screen); step 10's picker
the same (148.4937 against 148.5).

- **The rule (`platform/geometry/layout_unit.h`).** A LayoutUnit is a whole number of 1/64 px. Blink lays out in device
  pixels: its lengths are zoomed by the device scale and the page zoom first (zoom-for-DSF). The engine has done that since
  2026-10-24 ("Zoom", Engine-Plan.md's Progress), so a CSS-px emulation was never the cause. Three things follow:
  - A float becomes a LayoutUnit by truncation (`LayoutUnit(float)`), unless a rounding is named.
  - `LayoutUnit / int` divides the raw count as integers, so every centring's `free_space / 2` drops its odd 1/64.
  - Sums of LayoutUnits are exact (in a float too, under 2^18 px): what Blink sums, the engine sums once each term is a
    LayoutUnit.
  The engine kept floats and truncated at most of Blink's conversion points, not all. `UI/Layout/LayoutUnit.cs` has
  `Truncate`, `Round`, `Ceil`, `Divide` (the integer division), `MulDiv`, `Ratio` and `LayoutUnitDiffuser` for the rest.
- **The sites, each from its Blink function** (Chromium 152, files saved in
  `reference-src/chromium-152-source/layout-scale/`):
  - *Centring and halves, `LayoutUnit.Divide`:*
    - Grid items: `AlignmentOffset` (`layout_utils.cc` 640, `margin_start + free_space / 2`); auto margins are its
      centre too, never negative (`GridLayout.AlignOffset` and the item's auto margins).
    - Grid tracks: `justify-content` and `align-content`, `start_offset += FreeSpace() / 2`; `space-between`, `-around`
      and `-evenly` share `free / n` (`grid_track_sizing_algorithm.cc` 196–290; `GridLayout.PositionTracks`).
    - Flex items: `align-self: center`, `offset = space / 2` (`flex_layout_algorithm.cc` 1970); cross-axis auto margins
      `margin_space / 2` (1938); `justify-content` and `align-content` positions, `InitialContentPositionOffset` (1624;
      `space-around` `free / (2n)`, `space-evenly` `free / (n + 1)`, the safe centre never negative).
    - Blocks: `ResolveInlineAutoMargins` (`length_utils.cc` 1551): the start margin `(available_space / 2)` never
      negative, the end margin the rest of the available size, whatever its sign (block and replaced boxes,
      `LayoutEngine.ResolveInlineAutoMargins`).
    - Out-of-flow boxes: `ComputeMargins` (`absolute_utils.cc` 256): auto margins `free_space / 2`, the end the rest;
      inline-axis with a negative free space the start margin 0 (start dominant), the block axis halved whatever the
      sign. A static position centred in a flex or grid container: the point `start + size / 2` (flex 582, grid
      `grid_layout_utils.cc` 554), the inset-modified containing block grown equally to its nearer edge and the box
      centred in it, `amount / 2` (`ComputeUnclampedIMCBInOneAxis` 128, `ComputeInsets` 326; `LayoutEngine.StaticOffset`).
    - A button's or an input's content: `AlignBlockContent` (`block_layout_algorithm_utils.cc` 188), `free_space / 2`, a
      button's never negative.
    - Text: `text-align: center`, `LineOffsetForTextAlign` (`length_utils.cc` 1607, `(space_left / 2)` never negative);
      `vertical-align: middle` (`inline_box_state.cc` 1319, `(ascent − descent) / 2` less the parent's x-height halved
      and rounded); the top half-leading `((line_height − height) / 2).Floor()` (`line_utils.cc` 36, CalculateLeadingSpace).
  - *Shares that hand the leftover on:*
    - `LayoutUnitDiffuser` (`core/layout/geometry/layout_unit_diffuser.h`): the remainder's 1/64 steps spread over the
      buckets. Flex `space-between`, `-around` and `-evenly` (`ContentDistributionSpace`, 1679), main-axis auto margins
      (1838) and lines stretched by `align-content` (1763) use it.
    - Flexible lengths: `LineFlexer` (`flex/line_flexer.cc`). Items with a zero factor, or a hypothetical size on the
      wrong side of the base size, are frozen first. Then each pass shares the free space out from the last unfrozen item
      to the first: each item takes its factor's fraction of what is left (`free_space * fraction`, by weighted shrink
      when shrinking), rounded (`FromDoubleRound`), and the first takes the rest. Min/max violations freeze the items on
      the total violation's side (`FreezeItems`) and the pass runs again. Factors summing to less than 1 share only that
      part of the initial free space, truncated. (`FlexLayout.ResolveFlexibleLengths`; it replaced the spec's float
      loop, whose truncated sums lost up to a 1/64 an item.)
    - Grid fr tracks: `ExpandFlexibleTracks` (`grid_track_sizing_algorithm.cc` 1110). The fr size is the leftover's raw
      count over the flex factors (1204), as a float. Each track gets fr × flex plus the fraction the tracks before it
      lost, plus a float epsilon, truncated to a raw count; the lost fraction is carried on. GM1's combat actions (six
      `minmax(0, 1fr)` columns) show it: the fourth column starts 1/64 later than truncated shares put it.
    - Grid free space: `DistributeExtraSpaceToSetsEqually` (537, 776). The tracks are taken by growth potential, the
      smallest first; each gets the space left over the tracks left, in raw integers, up to its potential, and the last
      gets the rest. `MaximizeTracks` (1024) uses it, `StretchAutoTracks` (1054, then beyond the limits) too, and so do
      the engine's simplified spans of intrinsic tracks (`GridLayout.DistributeEqually`).
  - *Truncations the intrinsic sizes missed:* an input button's label width (a text item's `SnappedWidth`, rounded up),
    a flex container's max-content gap (Blink's `gap_between_items_` is a
    LayoutUnit), a flex basis and fixed margins in `BasisOuter`, fixed `width`, `min-width` and `max-width` and a
    `min()`/`max()`/`clamp()` width in `LayoutEngine.IntrinsicWidth`, a grid item's fixed margins in its minimum
    contribution. Step 9's dialog came from the first: a 16 px gap counted 26.4 at 1.65 where Blink has 26.390625. The
    brand's max-content went off the 1/64 grid, the grid's auto column grew to it and stretched by a truncated share to
    1240.80625 instead of 1240.8125, and the dialog was centred in that.
  - *Aspect ratios:* `InlineSizeFromAspectRatio` and `BlockSizeFromAspectRatio` (`length_utils.cc` 281, 295) apply the
    ratio's two LayoutUnit terms with `MulDiv`, a raw product over a raw divisor truncated (a border box never under its
    border and padding). The terms come from `LayoutRatioFromSizeF` (`platform/geometry/physical_size.cc` 37): the terms
    themselves when exact, 1:1 for equal ones, else a continued fraction's convergent. `ComputedStyle.AspectRatioTerms`
    holds them for `aspect-ratio`; `ReplacedContent.NaturalRatioTerms` gives a natural size's or a viewBox's.
- **A control's one line of text** (a second rule, in paint and in the controls' baselines; the known item "Control
  labels a device pixel low at 1.65"):
  - *Blink lays it out on an inner block's line box,* not centred by its glyphs' own height. An input button's value and
    a text field's inner editor are centred by `AlignBlockContent`, a button's never above the top. A menu list's inner
    element (`menu_list_inner_element.cc`) is centred by auto margins in the select's flex box, never above the top, with
    a themed list's 1 × zoom padding above and below; its line-height is the font's height when the select's is initial.
  - *The line:* the top half-leading floored, the ascent and descent rounded at the zoomed size (`InlineLayout.MetricsFor`);
    the glyphs' baseline on a whole pixel because the text painter rounds the line's top (`ComputePhysicalBoxGeometry`,
    `text_fragment_painter.cc` 67).
  - *`LayoutTheme::AdjustStyle`* (`layout_theme.cc` 546, 567) resets the line-height to normal for a themed menu list
    (menulist, menulist-button) and a push button (an `input` button). The engine does it in the style engine, so
    `getComputedStyle` reports `normal` as Chromium's does.
  - *A text field's inner editor* (`TextControlInnerEditorElement::CustomStyleForLayoutObject`,
    `text_control_inner_elements.cc` 133) takes the field's line-height, or normal when the font size reaches the
    field's computed line height in whole pixels, when a fixed height is taller than that, or when the height has a
    percentage. The field's intrinsic height is that line as a LayoutUnit.
  - *In the engine:* `ReplacedContent.LineMetrics` and `LineBaseline` are used by the controls' baselines in lines, the
    input buttons' and menu lists' labels (`UiPainter.LabelTop`), the one-line fields' text, caret and selection
    (`FieldGeometry`), and the fields' intrinsic size. A stat input (`700 26px/1.2 Lato`) now has its text at 25 px under
    its content top, not 26 (the item step 1a recorded).
- **Float arithmetic Blink keeps as floats too** (gone through on 2026-11-15, nothing to port):
  - Justification's space per opportunity (`ShapeResultSpacing::SetExpansion`, float).
  - A glyph run's advances, and the text item's `FromFloatCeil` of their sum (ported earlier).
  - Font metrics and the x-height (floats, rounded where named).
  - A number line-height's percentage of the rounded font size (ported earlier).
  - An SVG's natural size from its attributes and viewBox (floats, truncated by `Units` when they become a size).
  - A form control's average character width (fitted earlier).
  - The scrollbar's parts (whole pixels in the theme, a float thumb position).
  - The auto-repeat count (a floor of a division).
  - Text offsets mapped between the DOM and the processed text.
- **The fixtures** (`Ui/LayoutUnitReferenceTests`, `Reference/layout-unit-fixtures.json`, captured as the main frame by
  `make-scaled-paint-references.sh <scale> <page zoom> layout-unit-fixtures.json`):
  - *The pages:* `units-centring` (a start dialog), `units-flex` (thirteen flex rows), `units-margins` (blocks,
    out-of-flow boxes, a static position, `vertical-align`, six grids, two aspect ratios, centred text),
    `units-controls` (menu lists, input buttons, text fields, a button) and `units-cases` (what the mutation rounds
    showed missing: a grid item's auto margins, three stretched flex lines, auto tracks maximized, fixed `minmax` tracks
    maximized with one capped, a button's content, a fixed width, flex bases and a 3.3 px gap in shrink-to-fit boxes,
    controls in a line, two of them with an odd count of 1/64 px free around their line at 1 and at 1.65, an input
    button's own height, a line 1/64 px tighter than its font, a focused field with a selection at a height where its
    line box's baseline and its glyphs' centre round to different pixels at 1).
  - *Each control of `units-controls`* at 1 and 1.65: at most 60 pixels of its box past 12 levels (a label a device row
    off moves about a thousand, 955 to 2,290 before the port; the themes' arrows and faces and a glyph a subpixel aside
    a few dozen at most: the overflowing input button's label at 1.65 has 34 on the GPU and 44 on lavapipe).
  - *Boxes:* every element's box against Chromium's `getBoundingClientRect`, to 0.002 device px, at 1, 1.25, 1.5,
    1.65, 1.75 and 1.65 with a page zoom of 1.2.
  - *Paint:* at 1 and 1.65 within 12 levels and 0.2 %.
  - *`main` fails them:* 29 of the 30 box cases (`units-controls` at 1.25 matched before), four of the ten paintings
    (`units-controls` at 1×, 3,174 pixels past 12 levels, and at 1.65, 6,503; `units-cases` at 1×, 1,677, and at
    1.65, 1,097) and both per-control checks.
- **Left, recorded in "Small tasks left from earlier milestones":**
  - A 40 px menu list at a device scale of 1.5 has its label a device row lower than Chromium's. Its line-height is
    the font's height; the same select with that height given explicitly matches, as do 59 and 61 device-px tall
    ones. 1.5 is a scale the suite doesn't compare.
  - A text item's ceil'd width at 13 px Lato × 1.65 is 1/64 wider than Chromium's ("Middle ": 70.78125 against
    70.765625). Its glyph advances are the shaper's (`Text/`), so `units-margins` puts its inline-block first.
  - `will-change: transform` boxes' text at 1.65 in an iframe capture lies a device pixel from Chromium's (found by
    trying `AControlsLabelTakesItsChunksVerdict` against Chromium again; the label rows themselves matched).
  - A themed select squeezed below its own height (its inner block and padding taller than its content box) has its
    label, and its baseline in a line, a device pixel lower than Chromium's: the clamped inner block with its padding
    above puts the line a pixel lower than Chromium does.

## The target's format (2026-11-15, the branch `gm1-start-grey`)

**What a layer reads from its target is the target's colours, whatever its pixel format.** Found by GM1 step 11: in the
real program the start screen's whole dialog was drawn grey whenever Continue was greyed, while its fixture passed
against Chromium.
- **Where the canvas reads its target.** A layer that starts from its backdrop (`LayerOptions.StartsFromBackdrop`: an
  opacity, filter or blend layer whose effect holds LCD text, cc's `SaveLayerAlpha` with `kInitWithPrevious |
  kPreserveLCDText`) begins as a copy of the pixels under it (`CanvasRender.CopyBackdrop`), and a backdrop blur copies what
  is under it before blurring (`BlurBackdrop`). Both copied with `vkCmdCopyImage`, which copies bytes.
- **The program's target isn't the tests'.** A program draws into its window's swapchain image, B8G8R8A8_UNORM where the
  surface offers it (`Swapchain.PreferredFormat`, the first choice of `ChooseFormat`; so on the reference PC, on the GPU
  and on lavapipe). The canvas's layers are R8G8B8A8_UNORM (`LayerFormat`), and every test drew into R8G8B8A8 images. From
  a BGRA target into an RGBA layer a byte copy trades red and blue.
- **What it did.** A layer from its backdrop is composited back over the same pixels at its opacity, so where it draws
  nothing the result was opacity × the swapped backdrop + (1 − opacity) × the backdrop. The greyed Continue's layer
  (`opacity: .5`, LCD text kept) spans the canvas, clipped by the dialog's overflow, so the whole dialog came out with
  R = B = (R + B) / 2, which looks grey: its ground (37, 28, 22) → (29, 28, 29), the left-out line's gold (226, 193, 130) →
  (178, 193, 178); Continue itself, drawn in the layer, kept its colours. A layer of opacity 1 from its backdrop comes
  out fully swapped, and so did every backdrop blur: behind each game window's darkened ground the page had red and blue
  swapped (the light theme's parchment (70, 61, 48) as (50, 61, 66); the old game's combat screen, were it in a window,
  (192, 165, 119) as (119, 165, 192)).
- **Chromium.** Skia makes a layer of its parent device's colour type (`SkCanvas::internalSaveLayer`,
  `image_filter_color_type`: RGBA_8888 and BGRA_8888 are kept) and, for `kInitWithPrevious` and a backdrop filter,
  *draws* the prior device into the new one (`internalDrawDeviceWithFilter(priorDevice, newDevice, …)`), so the layer
  holds the backdrop's colours in any format.
- **The engine now** (`CanvasRender.CopyColours`): images of the same format copy their bytes as before (every harness's
  render is unchanged), others are blitted (`CommandList.BlitImage`: `vkCmdBlitImage` one to one with the nearest texel,
  each texel's colour converted; exact between 8-bit UNORM formats; B8G8R8A8 and R8G8B8A8 UNORM have `BLIT_SRC` and
  `BLIT_DST` in Vulkan's required format support). A swapchain image is copied from only when the surface allows it as a
  transfer source (`Swapchain` asks for that use only where supported); the canvas doesn't check it (unchanged; the
  PC's surfaces offer it; Engine-Plan.md, "Small tasks left from earlier milestones").
- **Why every comparison passed:** a byte copy between images of one format is exact, and every test drew into R8G8B8A8.
  No test drew a document the way a program does: into a swapchain image, through the window's host, captured by the
  application.
- **The gap closed.** The comparisons with Chromium of the documents a program shows in its window (the game's screens,
  the editor's screens, the splash, the credits and the crash window) now draw into `Swapchain.PreferredFormat`; and
  real windows are compared with the harness: `Ui/ProgramPathTests` (the engine's: a dialog with a greyed button and a
  blurred window ground, each drawn by a real application in a hidden window, through its `UiHost` into the swapchain
  image and saved by its capture, against the R8G8B8A8 harness, pixel for pixel), `Ui/TargetFormatTests` (both copies
  in both formats, a bounded layer across two grounds), and the game's `Ui/ProgramPathScreenTests` (every game-screen
  fixture at 1 through a real window, pixel for pixel against `GameScreenTests.Render`).
- **Every program's documents, the program's picture before (`main` at `b357aef`) and now** (the same fixtures drawn in
  B8G8R8A8 and R8G8B8A8; now both are the harness's picture): the game's screens 110 of 124 renders changed (all but the
  page, the tooltips and `start-continue-*`), the start screens with Continue greyed most, by up to 79 levels; every
  window's blurred ground by 5–7 levels in the dark theme and 14–35 in the light; the editor's 48 renders, the sandbox's
  page and About unchanged; the old game's states, shown by no program, 20 of 22 (all but `game-sheet`). The full
  table: `Docs/Game/Foundation.md`, "How it works", "The start dialog drawn grey".

## Visual rects tightened to one plain fill (GM2 step 12, 2026-11-15)

Found by GM2 step 12 (`Docs/Game/Hero.md`, "How it works", step 12): seven more sound effects made the game's
`audio/effects` folder overflow the editor's entry list in `preview-effect`, so at 1.65 the list scrolls composited, its
contents an overlap layer over its scrollbar, and the status line under it, whose top is at 1014.75 device px where the
list ends, became an overlap layer of its own in the engine, not opaque, with grayscale text; Chromium keeps it in the
page's layer with LCD text (its traces, main frame and iframe alike). 1913 pixels of text, 3489 in all (0.20 %, over the
editor fixtures' limit). Ruled out first: the overlap test (`GeometryMapper::MightOverlapForCompositing`, ported as
Chromium's), the paint order, composited scrolling (both sides composite it), `PendingLayer::Merge`'s scroll-range cases
(the list's scroll is composited). Chromium's own experiments on the page (the layer probe, main frame, at 1.65): the line
with a border alone, no background, no overflow clip, a 6 px border: no layer; with a background and the border: an
overlap layer; a background with its top at a whole pixel: none; the line overlapping the list by 30 px: a layer.
- **The rule (Chromium 152, saved in `~/.cache/stat-fick-build/reference-src/chromium-152-source/`):**
  `graphics/drawing_display_item.h` 80–100, the `DrawingDisplayItem` constructor: when the record has exactly one op
  (`ShouldTightenVisualRect`), the item's visual rect is `TightenVisualRect(visual_rect, record)` (`drawing_display_item.cc`
  285–321): if the op is a paint op with flags that are a draw-area analysis candidate (`IsDrawAreaAnalysisCandidate`,
  66–82: fill style, no looper, colour filter or image filter, blend src or src-over, and no shader), a DrawRect takes its
  rect enclosed (`ToEnclosingRect`), a DrawIRect its rect, a DrawRRect its rrect's rect enclosed; anything else keeps the
  visual rect it was given. Chunk bounds are the union of the items' visual rects and hit test rects
  (`paint_chunker.cc` 90–110), pending layers start from them, and the overlap test reads them; and the item's
  known-opaque rect is clipped by its visual rect (`CalculateRectKnownToBeOpaqueForRecord`'s `clip_rect`). So the status
  line's border-top, one FillRect of the snapped side from 1015 (`box_border_painter.cc`: one visible side, solid, opaque,
  on a square box takes the general path, `PaintSide` and `DrawSolidBoxSide`, one `FillRect`), doesn't reach the list's
  container rect (to 1015, `ToPixelSnappedRect`, `paint_property_tree_builder.cc` 3461), while the box's ink overflow,
  enclosed, starts at 1014.
- **Which ops Blink records** (the engine's drawings in its terms, for the rule): a colour fill (`FillRect`, a background
  colour alone, square or rounded) is one plain DrawRect or DrawRRect; a gradient or an image is one op with a shader; a
  background's colour under its image is two; a border (`BoxBorderPainter`): with every visible side one colour and style,
  solid, the fast path (`PaintBorderFastPath`, 1276–1331) draws four sides as one stroked rect or ring and fewer sides in a
  translucent colour on a square box as one path (neither a plain fill); otherwise the general path (1470–1495) clips a
  rounded box first and draws each side, a solid side without a miter as one FillRect; so a border is one plain fill only
  when one side is visible, solid, on a square box, and not taken by the fast path (which takes a translucent one, unless
  another side has a width but no visible colour or style: that makes the colours not uniform); outlines, shadows (a save,
  a clip, a draw with a looper, a restore), text, paths and images are never one plain fill.
- **The engine** (`UI/Paint/PaintTarget.cs`): each display item counts the ops Blink's record of it holds
  (`Item.RecordSize`: every save, clip and restore the item records, `RecordOp`, and each drawing's own count, `Record`'s
  `ops`) and keeps its first op's rect when that op is a plain fill (`Item.FirstPlainFill`, given by `FillRect`, `DrawBox`
  and the scrolling contents' background); `DrawBox` with sides counts a background and a border as above
  (`BorderOps`). An item of one op that is a plain fill takes that rect, enclosed, as its visual rect when it joins its
  chunk (`AddItem`), and its known-opaque rect is that fill's clipped by it. Items whose visual rect was their drawings'
  bounds already had it; the change is for items given a box's ink overflow (box decorations).
- **Its fixture** (`Ui/VisualRectTighteningReferenceTests`, `Reference/visual-rect-fixtures.json`, captured as the main
  frame by `make-scaled-paint-references.sh 1 1 visual-rect-fixtures.json` and `1.65 1 …`): the editor's case made
  small, a top bar, a list that overflows and scrolls and a 25 px status line at the bottom of a 640 px page (at 1.65 the
  line's top at 1014.75, at 1013.75 with a border on it), one fixture per case: the line with one plain fill (its border's
  top side, a background, a rounded background: no layer of its own at either scale), with records that aren't one plain
  fill (a background and a border, a background's colour under a gradient, a gradient, a translucent side: an overlap
  layer at 1.65, LCD where its text is on its opaque fill), and two that the list really overlaps (6 px of it over the
  line: with a border, an overlap layer at both scales, grayscale; with a background whose top, 1014.27 at 1.65, the
  snapped fill rounds down where the box's whole pixels inside it start at 1015: an overlap layer from 1014 whose contents
  are opaque, its fill clipped by its tightened visual rect). The layers (which, their kind, the status line's LCD verdict
  and opaqueness) against Chromium's trace (the probe, 2026-11-15), the pictures at 12 levels / 0.2 %.
- **What moved** (every one of the suite's 379 picture comparisons with Chromium, the full suite on the GPU with the rule
  and without it, each comparison's pixels past its limit's levels logged; the layer lists' tests pass either way but for
  the new fixture's): seven moved, all nearer, none farther; every limit unchanged.

  | Comparison | Pixels past 12 levels, before → after | Of the picture |
  | --- | --- | --- |
  | `editor-preview-effect@1.65` | 3,489 → 1,576 | 0.200 % → 0.090 % (the step's case; the old screen, before the step's seven sounds, 1,568) |
  | `editor-checks-problems@1.65` | 3,677 → 2,331 | 0.159 % → 0.101 % |
  | `editor-references-list@1.65` | 3,350 → 1,910 | 0.145 % → 0.082 % |
  | `editor-form-controls@1.65` | 6,548 → 5,733 | 0.134 % → 0.118 % |
  | `editor-form-controls-end@1.65` | 7,458 → 6,643 | 0.153 % → 0.136 % |
  | `editor-preview-model@1.65` | 2,202 → 235 | 0.126 % → 0.014 % |
  | `ui-tight-border@1.65` (the new fixture) | 1,581 → 28 | 0.227 % → 0.004 % |

  The editor's screens are the status line's: it is the known item "A status line's text grayscale at 1.65 beside a tall
  scroller" (`Docs/Engine-Plan.md`, "Small tasks left from earlier milestones", found 2026-11-07), closed by this rule:
  `checks-problems` gained the 1,346 pixels of its status line, `references-list` the 1,440 and `form-controls` the 815
  the item measured. Not checked: the item beside it, the editor's dialog over a composited scroller (its scene isn't a
  fixture). (The table was made on `8a761b5`; after the rebase onto GM2 step 3a, its figure mode's 84 tests pass with the
  rule and without, their eight renders byte for byte the same: 3D views, not drawn by the painter.)
- **Breaks** (`mutate.py`, `claude-work/gm2/step12/mutations-rule.json`): 9, 6 killed (no tightening; an item of several
  ops tightened to its first; a shader not keeping a fill from being plain; a translucent side not taken by the fast path;
  a background and a border counted as one op; the tightened item's opaqueness clipped by the box's whole pixels instead
  of its visual rect). 3 accounted for: the side's own rect against the box's (the box's hit test rect, its pixel-snapped
  border box, is in the same chunk, so the chunk's bounds can't differ; the drawable bounds only say whether it draws);
  FillRect not a plain fill, and an item's saves, clips and restores not counted (in the suite no item given a box's ink
  overflow holds a lone FillRect, and every item that records a save, clip or restore also draws two ops or more, so
  neither can change a visual rect).

## Three text rules (GM2's engine fixes, 2026-11-17, the branch `gm2-engine-fixes`)

Found by GM2 step 7 (the character sheet's screen against Chromium; `Docs/Game/Hero.md`, "How it works", "The engine
fixes"): in a narrow sheet the word PLATINUM drew broken as PLATINU/M, the numbers of the sheet's stat fields sat 7.5 or
15 px off, and a 40 px heading at `line-height: 1.05` was 41.984375 px high where Chromium's is 42. Ported on their own
branch, merged before steps 7 and 8, which rebase onto it. Every rule from Chromium 152's source (saved in
`~/.cache/stat-fick-build/reference-src/chromium-152-source/`, `fetched-gm2-step7/` and `fetched-gm2-engine-fixes/`).
- **Words break only on a line that can wrap** (`LineBreaker::SetCurrentStyleForce`, `line_breaker.cc`): everything
  about breaking inside words is set only when the style wraps (`auto_wrap_`: white-space normal, pre-wrap, pre-line), so
  under nowrap or pre a word overflows whole whatever overflow-wrap or word-break say. Where it wraps: word-break:
  break-word sets `break_anywhere_if_overflow_` in every mode (a word that doesn't fit breaks, and its letters count apart
  for the min-content size); otherwise overflow-wrap: anywhere does the same, overflow-wrap: break-word only in the line
  breaker's content mode (lines, not the min-content size); word-break: break-all picks `LineBreakType::kBreakAll`, whose
  break iterator (`NextBreakablePosition` with `ShouldBreakAfterBreakAll` and `kBreakAllLineBreakClassTable`,
  `text_break_iterator.cc`) adds an opportunity between two characters whose UAX #14 classes the table allows (after a
  letter, digit, solidus or break-after character: before a letter, digit, opening bracket, prefix sign or break-after
  character; after a closing bracket or brace: before a letter, digit or prefix; after an exclamation or postfix sign:
  before a letter, digit, prefix or postfix; after an infix stop: before a letter or digit; prefix before postfix;
  hyphen before digit; '+' read as a letter); keep-all keeps ideographs together. The engine (`UI/Layout/InlineLayout.cs`,
  `AddClusters` and `MarkBreaks`): pieces carry `Anywhere` (lines), `AnywhereMin` (the min-content size) and `BreakAll`,
  all from a style that wraps; `word-break` is a property of its own (`ComputedStyle.WordBreak`; it was folded into
  overflow-wrap, so a later `overflow-wrap: normal` cancelled `word-break: break-word`); `overflow-wrap: break-word` is
  its own value (`OverflowWrapping.BreakWord`; it was read as anywhere); break-all's table for the classes of the
  scripts the game uses (`BreakAllClass`: letters, digits and the ASCII punctuation; anything else adds no opportunity);
  keep-all is normal here (the engine breaks no ideographs).
- **A number field's spin button keeps its room** (`TextFieldInputType::CreateShadowSubtree`, `text_field_input_type.cc`:
  every steppable field gets the button, the last flex item of its decoration container, beside the flexible editing
  view port; `html.css`: `::-webkit-inner-spin-button { appearance: auto; display: inline-block; flex: none }`, its
  `-internal-auto-base()` branch only under the experimental AppearanceBase; `LayoutTheme::AdjustAppearanceWithElementType`,
  `layout_theme.cc`: a number field's `textfield` is its auto look anyway; `LayoutTheme::AdjustInnerSpinButtonStyle`: width
  and min-width the theme's 15 px times the zoom): the button's look is its own, so the field's appearance (auto,
  textfield, none, menulist-button, `-webkit-appearance`; `-moz-appearance` isn't Blink's) changes nothing. The room is the
  button's margin box: the theme's width whatever the author's (an author width under the button's own appearance: none,
  auto then none), its paddings and borders (inside the width under box-sizing: border-box), its margins (auto 0); display:
  none takes the button away. The theme paints it in its border box (nothing under its own appearance: none). The old
  game's stat inputs (`appearance: textfield`, the button's margin 0) keep their 15 px. The engine
  (`UI/Paint/UiPainter.Controls.cs`, `SpinButtonOf`: the box and the room) dropped its rule that a field's textfield or
  none look had no button; the editor's width (`EditorOf`, `FieldGeometry.EditorRects`), hit testing and painting read it.
- **A number line-height keeps its exact value** (`StyleBuilderConverter::ConvertLineHeight`,
  `style_builder_converter.cc`: a number is kept as `Length::Percent(ClampTo<float>(number × 100.0))` from the parsed
  double; `ComputedStyle::ComputedLineHeightAsFixed`, `computed_style.cc`: the percentage of `ComputedFontSizeAsFixed`
  through `MinimumValueForLength`, `length_functions.cc`: a LayoutUnit times the percentage over 100 in float, truncated;
  `ComputedLineHeight`: the same of `LayoutUnit(ComputedSize())`; `CSSToLengthConversionData::LineHeightSize::Lh`: the lh
  unit, `ComputedLineHeight` unzoomed by the font's zoom and zoomed again; `ComputedStyleUtils::ValueForLineHeight`'s
  `FloatValueForLength` for a float). The engine kept the number as a float (1.05 is 1.0499999523, its percentage
  104.99999, so a 40 px heading's line 41.984375; of the old game's numbers 1.05 and 1.06 lose so, on font sizes that are
  multiples of 5 and 25); now `LineHeight.FromNumber` keeps the percentage from the parser's double
  (`ValueReader.TryNumberValue`) and `LineHeight.Resolve` is `MinimumValueForLength`. Its readers: line boxes
  (`InlineLayout.MetricsFor`), controls' lines (`ReplacedContent.CharacterMetrics`: a text field's editor line, the spin
  button's height, a text area's rows), a text field's inner editor rule (`ReplacedContent.LineMetrics`: its line-height
  normal when the font size reaches the int `ComputedLineHeight`; a 20 px field at 1.05 keeps its 21 px line, 3 px
  shorter than normal), the lh unit (`ComputedStyle.LineHeightForUnits`, both places the style engine sets it) and
  `ComputedStyle.ToTextStyle`. (A calc() number line-height still goes through the calc evaluator's float.)
- **Its fixtures** (`Ui/TextRulesReferenceTests`, `Reference/text-rules-fixtures.json`, three Chromium 152 main-frame pages
  captured through `Tools/PaintReference` with the flags of `make-scaled-paint-references.sh`, inside a headless cage, at
  1, 1.25, 1.5, 1.65, 1.75 and 1.65 with a page zoom of 1.2): `textrule-nowrap` (the four properties under nowrap and pre,
  a nowrap span in a breaking block, the same where lines wrap, the two properties against each other, keep-all, the
  min-content sizes and a flex item's automatic minimum, break-all in lines and pair by pair in 27 min-content boxes),
  `textrule-spin-room` (23 number fields: the field's appearance values, the button's appearance none, display none,
  margins, paddings, a border, border-box, author widths, the game's rule, buttons painted by an author opacity, a
  focused field), `textrule-line-height` (40 px headings at 1.05, 20 px at 1.06, the font shorthand, an inherited number,
  the lh unit, text fields and an empty text area at 1.05). Every box Chromium's to 0.002 device px at the six
  configurations, the pages at 1 and 1.65 within 12 levels and 0.2 %, each spin field within 60 pixels past 12 levels, and
  the text style's line height Chromium's 42 px. Sizes multiples of 100 px (whole device pixels at 1.65 × 1.2 too).
- **Shaped around differences that aren't these rules** (found here, left as they are; the manager's word, 2026-11-17):
  the min-content words of `textrule-nowrap` measured letter by letter have their widest letter first ("MILL", not
  "GOLD"); its break-all lines break only between letters that don't kern; the spin page's focused field has no focus
  ring; the text area is empty. Each below, under "Left as they were".
- **What moved** (the full suite on the GPU with the three rules and without them, on `3c22527` with the branch's tests,
  every one of its 385 picture comparisons with Chromium and its 80 layout comparisons with a loose limit logged by a
  scratch line, every render kept; after the rebase onto GM2 step 4a's `86c75c5`, the editor's and the UI's 1,780 tests
  again both ways, step 4a's 18 editor goldens among them): no layout comparison moved (each box and line the same to
  the 1/1000 px logged, the tight ones passing both ways), no editor screen and none of the port's game screens moved (not
  a byte of their renders), and the old game's screens (`game-*`, `Ui/GamePaintTests`, the old stylesheet) moved, all
  nearer to Chromium, none farther, every limit unchanged. The cause is the second rule: the sheet's defence bonus fields
  (`.defense-bonus-input`, `appearance: textfield`, the number at the end) had their "0" at the field's edge, now 15 px in
  as Chromium draws it; in the screens that show the sheet under a dimmed overlay it is a few levels only.

  | Comparison (1× and 1.65) | Pixels past 24 levels (the limit's), before → after | Past 12 levels, before → after |
  | --- | --- | --- |
  | `game-sheet` | 884 → 781; 1,925 → 1,696 | 2,375 → 2,263; 5,120 → 4,874 |
  | `game-settings` | 18 → 18; 111 → 111 | 176 → 170; 906 → 877 |
  | `game-passives` | 76 → 76; 156 → 156 | 108 → 100; 214 → 185 |
  | `game-skills` | 50 → 50; 156 → 156 | 70 → 62; 212 → 183 |
  | `game-classes`, `-inventory`, `-map`, `-shop`, `-spellbook` | unchanged | unchanged; in the fields' strip the pixels past 3 levels 386, 488, 21, 144, 488 → 0, 0, 0, 2, 0 at 1× (1,018, 1,260, 16, 310, 1,260 → 0, 0, 0, 11, 0 at 1.65) |

  Without the rules the new fixtures fail 17 of their 28 tests (every box of `textrule-nowrap` and `textrule-line-height`
  at every configuration, the nowrap and spin pages' pictures, each spin field); with them all pass.
- **Breaks** (`mutate.py` under the lock, `claude-work/gm2/engine-fixes/mutations.json` and `mutations-rerun.json`, the
  new tests' class): 79. The first rule's 54: the nowrap gate for lines and for the min-content size; each property's
  part in each mode (anywhere, break-word, word-break: break-word; the min-content size reading the lines' flag);
  break-all off and its flag never set; each class of each row of its table taken out (19), each row's first classes
  taken out of the row (7), each character class unclassed (11), '+' and '&' not letters; the four values parsed wrongly,
  break-word read as anywhere (the old mapping). The second's 15: the old rule (no button under textfield or none) and
  under textfield alone; display: none ignored; the theme's width under the button's appearance: none, no author width
  there, the author's width over the theme's; borders, paddings, box-sizing, each margin not counted; the box placed
  without its right margin; the editor's clip and the field's text less the box instead of the room; the theme painted
  under the button's appearance: none. The third's 10: the number's percentage from its float, the parser's number as a
  float, each reader through the float (line boxes, controls' lines, the inner editor's rule, the lh unit, the text
  style), the lh unit as the old reader, `Resolve` truncating nothing, the text style reading the percentage as the
  number. **78 killed, 1 that can't differ:** the text style's line height through the number's float (its only
  difference is a float's last step, 21.1999989 against 21.2000008 px for 20 px at 1.06, the same 42 px for 40 px at
  1.05; Chromium shows its own only as a computed value serialized to "21.2px", and no code of the engine reads it).
  The first run's other survivor, the editor's clip less the button's box instead of its room, was a gap: the spin page
  gained a long number clipped at the editor's end beside a button with 12 px margins, and it is killed. Nothing written
  to the player's real folders.
- **Left as they were** (differences from Chromium found beside the three rules; known differences, not fixed here, the
  manager's word of 2026-11-17; also listed in `Docs/Engine-Plan.md` with the small tasks left):
  - *Min-content words after an item's first:* Blink measures the min-content size word by word from the item's shaping
    (`LineBreaker::HandleTextForFastMinContent`, `FastMinTextContext::Add`, `ShapeResult::CachedWidth`, `shape_result.cc`:
    the difference of two character positions, each the run's advance up to it ceiled to a LayoutUnit,
    `ComputePositionData`); the engine ceils each word's own width (`InlineLayout.IntrinsicWidth`, `CloseItem`). A word
    after the first can come out 1/64 px wider: "GOLD" letter by letter (overflow-wrap: anywhere) 12.8125 px where Chromium
    has 12.796875 at 1× (1/64 device px at every scale), a box's width only.
  - *Kerning across a break inside a word:* Blink shapes the end of a line that breaks where it isn't safe to break
    again (`ShapingLineBreaker::ShapeLine`, `shaping_line_breaker.cc`: from the last safe-to-break offset to the break), so
    the kerning to the next letter goes; the engine keeps the cluster widths of the whole word.
    break-all's "12ab.c|d(e)f%…" at 50 px: the first line 46.78125 px, Chromium's 46.890625 ("12ab.c" alone), 7/64 px.
  - *The focus ring at 1.65:* a bordered number field with no appearance at 220 px, focused: its ring's top and bottom
    rows a fraction of a device pixel from Chromium's (`OutlinePainter`, `outline_painter.cc`; the engine's
    `UI/Paint/UiPainter.Outlines.cs`), 615 pixels past 12 levels in that field's box; at 1× it matches. Cause not sought.
  - *Percentage line-heights:* `ConvertLineHeight` makes a percentage a fixed length from the font size times the
    percentage *as an int* (`ClampTo<int>`), so 150.5 % is 150 %; the engine resolves the exact percentage. 150.5 % at
    16 px: Chromium 24 px, the engine 24.078125; 133.9 % at 20 px: 26.59375 against 26.78125. The game's sheets use none.
  - *A number field's own width:* with a finite min and max (and a step that isn't any) Blink sizes it to the digits of
    min, max and step plus the spin button (`NumberInputType::GetSizeWithDecoration`, `number_input_type.cc`;
    `TextFieldIntrinsicInlineSize`, `layout_box.cc`); the engine gives every field 20 characters
    (`ReplacedContent.TextFieldSize`). `min="1" max="50" step="1"` at 16 px Lato: Chromium 62 px, the engine 209 (147
    more). The old game's combat quantity and companion resource fields have both; GM2's screens none. **An engine task
    before the first screen with such a field** (the manager's word, 2026-11-17; `Docs/Engine-Plan.md`, the small tasks).
  - (Known before: a text area lays its text out at the normal line height whatever its line-height,
    `Docs/Editor.md`, step 11.)

## Thin rounded borders (GM2's engine task for step 8's race strip, 2026-11-18, the branch `gm2-round-borders`)

Found by GM2 step 8 (the race carousel; `Docs/Game/Hero.md`, step 8): the strip of 28 small medallions under the stage
(circles of 30 and 38 px, `border: 1px solid` over a fill and an inset shadow, `border-radius: 50%`, the enemy-only ones at
`opacity: .8`, the shown one with a 2 px ring of `box-shadow`, on the dialog's grain) differed from Chromium all along its
rims: Dev Mode's light fixture at 1 had 3,337 pixels past 12 levels (the limit 2,579), 2,746 of them in the strip's band.
Every rule from Chromium 152's and Skia's source (Skia at Chromium 152's pin; saved in `~/.cache/stat-fick-build/
reference-src/skia/`, among them `SkScan_Antihair.cpp`, `SkScan_Hairline.cpp` and `SkScaleToSides.h` fetched for this, and
`chromium-152-source/`, `offset/` and `round-borders/`: `float_rounded_rect.cc/.h`, `contoured_rect.cc/.h`,
`border_edge.cc/.h`). A Python model of Skia's hairline (`claude-work/gm2/round-borders/scripts/hairsim.py`) drew
Chromium's rings to 2 levels before the port.
- **A border Blink draws as one ring is a stroke, and Skia draws a stroke one device pixel wide as a hairline.**
  `BoxBorderPainter::PaintBorderFastPath` (`box_border_painter.cc` 1276–1331): with every side visible in one colour, of
  one style that is solid (`BorderEdge::EffectiveStyle`: a double under 3 device px, a ridge or groove of 1 is solid) and
  an inner edge that is renderable, a rounded box's border is `DrawBleedAdjustedDRRect` (282–318): an inverse fill of the
  inner rrect when the background is clipped as a layer, otherwise `GraphicsContext::FillDRRect` (`graphics_context.cc`
  792–870), which strokes the outer rrect inset by half the width (`SkRRect::inset`) when the pair is simple
  (`IsSimpleDRRect`: one width all round, and at each corner a circle's radius whose inner radius is the outer one less
  the width, or both square; inner radii are the outer ones less the widths, kept at zero by `gfx::SizeF`), and else fills
  the even-odd path of the two. `SkCanvas::onDrawRRect` (`SkCanvas.cpp` 2167) draws an oval as `drawOval`; `skcpu::Draw::
  drawRRect` and `drawPath` (`SkDraw.cpp` 849–1080) draw a stroke as a hairline when the matrix keeps it at most one pixel
  wide along both axes (`DrawTreatAAStrokeAsHairline`, `fast_len`), a narrower one with the paint's alpha scaled by its width
  (`modifyPaintForHairlines`); a square rect never (`drawRect` frames it, `AntiFrameRect`: the band). A 1 px border is one
  device px at every scale under 2 (`ClampLineWidth`), so such a ring is a hairline at 1, 1.25, 1.5, 1.65 and 1.75. The
  hairline (`SkScan::AntiHairPath`: `hair_path` with butt caps; `do_anti_hairline`): the path `SkPath::Oval` (clockwise from
  the right end's middle) or `SkPath::RRect` (from the left side's lower end) makes; each quarter conic cut into 2^n quads
  within a quarter pixel (`SkConic::computeQuadPOW2`, `chopIntoQuadsPOW2`), each quad into 2^level lines
  (`compute_quad_level`, `hair_quad`); every line in 26.6 fixed point, a column (or row) at a time two pixels across it split
  by the fraction of its 16.16 position, its end pixels weighed by its part of them; every blit one src-over, so a pixel two
  lines share is covered twice. The canvas drew the ring as the band between the two rounded rects (distance ramps), which
  spreads it over two pixels where the hairline puts most of it in one.
- **The background under a rounded border that hides its edge shrinks by half the border** (bleed avoidance,
  `BoxDecorationData::ComputeBleedAvoidance`'s `kBackgroundBleedShrinkBackground`; `BackgroundContouredRectAdjustedForBleed
  Avoidance`, `box_painter_base.cc` 1161–1193, a sixth only for a side whose effective style is double): the painter did it
  for image layers only, and a colour went under the whole border box (a known difference since 2026-11-05: "the fill shows
  in the border's outer edge pixels"), which the hairline now uncovered. (A thin double border shrank it by a sixth: its
  effective style is solid.)
- **An outer shadow under an opaque background is cut out one device pixel inside the box** (`ClipToBorderEdge`,
  `box_painter_base.cc` 175–198; a known difference since 2026-11-05): the shown medallion's ring of `box-shadow` reaches
  under the border's outer pixels; cut at the box's edge, a light seam showed between it and the hairline, which Chromium
  hasn't.
- **A box's radii are constrained to its snapped border box** (`ContouredBorderGeometry::PixelSnappedContouredBorder`,
  `CalcRadiiFor` against the unsnapped size, then `FloatRoundedRect::ConstrainRadii` against the snapped rect): the painter
  fitted them to the unsnapped size, so a radius as large as the box (a pill, 50 %) came out a fraction of a pixel short
  where snapping grew it (24.75 for 25 px), which a hairline shows.
- **The engine.** `Canvas/SkiaHairline.cs`: `SkRRect` (setRectRadii's fitting with `SkScaleToSides::AdjustRadii`, `inset`,
  the type) and the hairline, ported line for line into a coverage mask whose blits compose as src-over of the paint's
  alpha. Two of Skia's branches aren't there, as they can't show: `chopIntoQuadsPOW2`'s pair of lines (a quarter circle
  never cuts so) and `do_anti_hairline`'s halving of a line over 511 px (Chromium rasters in tiles and clips a line to its
  tile first; halved, the halves would share a pixel, which Chromium's pictures don't show). `Canvas.StrokeRoundRect`
  (`Canvas/CanvasHairlines.cs`): the rrect in Blink's units (the canvas's units times its scale, put back on 1/1024 px:
  the floats' noise would move a point across a 1/64 px), its conversion and inset, the hairline test, the transform
  (a translation folds into the rect; anything else maps the path's points, `SkPathData::MakeTransform`); the mask cut into
  16 px tiles, the curved ones in an atlas of the hairlines' own and the straight ones (one value along each row, or down
  each column) as plain pixel boxes merged along their line; a wider stroke, or a rect the inset leaves square, is the band
  as before. The hairlines' atlas is cleared between frames only, once half of it is used (`TrimHairlineAtlas`; since
  GM3-P67 `TrimAtlases`): the shared coverage atlas was cleared when it filled, which spoiled the draws made from it
  earlier in the frame (until GM3-P67, 2026-12-11: "What the painter paints"); with the hairlines in
  it, the old game's shop (`game-shop`, its page behind the dialog) filled it and drew stray blocks (44,479 pixels past 12
  levels, within its 3 % at 24 levels). `PaintTarget.StrokeRoundRect` records one op, not a plain fill. The painter:
  `UiPainter.BorderRing` and `IsSimpleRing` decide Blink's ring (`PaintStyledFill`; a clip layer keeps the band),
  `BleedAvoidanceOf` (out of `PaintBoxBackground`, for a box that paints a background) and a colour under a shrinking
  border through `PaintBoxBackground`, `PaintOuterShadows` with the cut's inset (the canvas's outer shadow: `border.x`,
  `canvas.frag`), `BorderRadiiUnconstrained` for the decorations and outlines (their consumers constrain to the snapped
  box; `PaintTarget.DrawBox` records the constrained radii). The same Skia rule's neighbours: a solid outline round rounded
  corners (`PaintSingleRectOutline` is a `BoxBorderPainter`: `DrawOutline`), and the theme's rounded frames
  (`ControlTheme.StrokeRoundRect`, NativeThemeBase's `drawRoundRect`, 1 device px at both scales).
- **Its fixtures** (`Ui/RoundBorderReferenceTests`, `Reference/round-border-fixtures.json`, four Chromium 152 main-frame
  pages captured through `Tools/PaintReference` with the flags of `make-scaled-paint-references.sh`, inside a headless cage,
  at 1, 1.25, 1.5, 1.65 and 1.75): `rborder-circles` (circles of six sizes on a light and a dark ground: a 1 px border
  alone, over a fill, over a fill and an inset shadow, translucent, at opacity .8, with a 2 px ring of `box-shadow`, an
  outline alone and with an offset, a .5 px border, scaled by half), `rborder-radii` (rounded boxes of eight radii, a pill
  and 15 px circles among them, with a fill, without, square, tall, translucent, double, groove and ridge; guards that
  aren't rings: a 2 px border, a 3 px bottom, a side of another colour, a left side alone, a radius under the width, an
  elliptical corner, a translucent border over a fill; an outline round radii that overflow their box; a bar 581 px wide),
  `rborder-strip` (step 8's strip of 28 in Dev Mode, its `races.css` rules as test content, light and dark, without the
  emblems' glyphs), `rborder-theme` (buttons, a text field, a checkbox and a radio). Every box Chromium's to 0.002 device
  px at the five scales, the pages at 1 and 1.65 within 12 levels and 0.2 %, box by box the rule's with no pixel past 12
  levels (at 1 only for the scaled circles and the theme's field, checkbox and radio; the radius under the width, the
  translucent border over a fill and the outline among them) and the other guards within the per-control limit (60,
  `LayoutUnitReferenceTests`'); a pill's known-opaque rect from its constrained radii (`APillIsKnownOpaqueToItsConstrainedRadii`).
  `Canvas/HairlineAtlasTests`: the hairlines keep out of the shared atlas, theirs is cleared between frames only, a long
  straight side takes no room in it, and the draws reproduce the mask (a rounded rect a quarter pixel off the grid, within a
  level). Sizes are multiples of 20 px. **The strip on its page** (the step 8 fixtures' numbers in brackets): light at 1,
  2,715 pixels past 12 levels → 11 (2,746 in step 8's band); dark at 1, 1,927 → 29 (1,977); light at 1.65, 3,359 → 74
  (3,133); dark at 1.65, 1,156 → 65 (1,072). What is left is the shown medallion's ring of shadow (its outer edge, Skia's
  curve fill: below).
- **What moved** (the full suite on the GPU on `main`, `c043ad3`, and with the change, every picture comparison's pixels
  past its limit's levels and past 12 logged by a scratch line, every render kept): of the 419 comparisons with Chromium
  that both runs make, 263 moved, 262 nearer Chromium and one farther; no limit, tolerance, mask or reference changed, and
  no golden of the engine's own pictures moved (the ten compared at 1–4 levels).

  | Comparisons | Moved | Pixels past 12 levels, summed, before → after |
  | --- | --- | --- |
  | The UI fixtures (`ui-*`, `input-*`; the focus rings' fixtures by the theme's frames) | 47, all nearer | 24,838 → 14,790 |
  | The editor's screens | 44, all nearer | 31,256 → 29,016 |
  | The old game's screens (`game-*`) | 22, all nearer | 31,903 → 24,569 |
  | The port's screens (`game-screen-*`; the sheet's among them) | 150: 149 nearer, 1 farther | 56,894 → 39,282 |

  The most: `ui-shadow-rotate` 2,771 → 752 at 1 and 4,545 → 1,219 at 1.65 (the shadow's cut), `game-sheet` 2,263 → 1,098
  and 4,874 → 2,531 (past its 24 levels 781 → 545 and 1,696 → 1,103), the port's sheet (`sheet-played-light` 848 → 214 at
  1, `sheet-dev-light` 2,888 → 1,676 at 1.65), `game-map` 1,516 → 482 at 1.65. The one farther: `settings-mods-dark` at 1,
  663 → 677, where the theme's checkboxes are light and Chromium's dark (below): their rounded frames' corners now
  Chromium's hairline over the wrong fill. Step 8's screens aren't on `main`; its strip is the `rborder-strip` page.
- **Breaks** (`mutate.py` under the lock, `claude-work/gm2/round-borders/mutations.json` and its reruns): 46. Killed 38: in
  the hairline every line orientation's two pixels swapped, a line's first pixel whole and its last part pixel left out,
  quads cut once more, conics within half a pixel, a cut conic's weight kept, blits not composited, the coverage not over
  the paint's alpha, an rrect's sides left out, the inset not taking half the stroke off the radii; in the canvas a 1 px
  stroke not a hairline, a narrower one's alpha kept, the shared atlas, the hairline atlas never cleared, straight pieces
  into the atlas (rows, columns), runs not merged, a run's coverage left out, the theme's frames as the band; in the
  painter no ring, a ring under a clip layer, a colour not shrunk, bleed avoidance without a background, sides of other
  colours or widths a ring, a thin double or a 1 px groove not solid, a corner tighter than the width a ring, an opaque
  box's shadow cut at its edge (in the painter and in the shader), radii constrained to the unsnapped box (decorations and
  outlines), the records' radii unconstrained (both boxes), an outline never a ring, a thin double's background shrunk by a
  sixth. **8 standing:** three move a point by a 1/64 px at most, which no pixel shows past 12 levels (4 levels a blit):
  the 26.6 points rounded instead of truncated, the first column's y not rounded, Blink's units off the 1/1024 grid (the
  float noise of the canvas's units); three can't happen to a rounded rect: a cut quarter circle's y order (its control
  point stays between its ends), radii scaled to fit after the inset (the canvas fits them first, and the inset keeps them
  fitting), the inner edge's renderability (it holds whenever the outer radii fit); one draws the same: an oval as
  `SkPath::RRect`'s path instead of `SkPath::Oval`'s (the same four quarter conics; the rrect's lines have no length); and
  one gap left: an elliptical 1 px border drawn as a hairline moves its guard from 6 to 14 pixels past 12 levels at 1 and
  from 14 to 26 at 1.65, under the guards' per-control limit (an elliptical guard large enough to pass it is past the limit
  already: 12 px / 5 px, 63 at 1.65, Skia's even-odd fill against the band). Nothing written to the player's real folders.
- **Left as they were** (differences from Chromium found beside the rule; known, not fixed here):
  - *Skia's curve fills:* Skia fills a curved edge (a rounded fill, a ring wider than a pixel, a shadow's spread, an
    elliptical border's even-odd path) through quads within a quarter pixel of the curve, the canvas by its distance; a
    curve's edge pixels differ by up to about 0.2 of a pixel's coverage (the shown medallion's 2 px ring of shadow at 1:
    up to 39 levels on a high contrast; the circles page's 2 px rings, avoided; the radii page's guards 0–15 pixels a box).
    The known difference "rounded-corner antialiasing differs from Skia" for everything but the hairline.
  - *A translucent border over a fill:* Blink clips background and border as one layer and fills everything outside the
    inner rrect; the canvas composes the band over the clipped fill (the circles' translucent rows over a fill: 337 pixels
    of a row at 1, avoided; one small guard box kept).
  - *A hairline under a 2D scale at 1.65:* a scaled circle's extreme pixels up to 14 levels (4 pixels); a scaled rounded
    box's straight sides a quarter pixel from Chromium's at 1 too (up to 28 pixels a box, worst 20): the path the model of
    Skia draws there isn't Chromium's, cause not found (the transformed box's own geometry is the suspect). Not in the
    game's screens.
  - *SVG strokes under a pixel:* Skia draws them as hairlines too (the panels' corner brackets in game.css and sheet.css,
    `stroke-width='.9'` at 1); the canvas fills a stroke's polygon. Not measured: on the half pixels the brackets' lines
    lie on, a hairline and a polygon cover alike, so it is their joins and ends (a few pixels a bracket).
  - *Focus rings:* `DrawFocusRingRect` strokes the ring's inner 1 px at 1 as a hairline; routed through the hairline, a
    focused button's ring at 1 came no nearer Chromium's, so it stays the band (and the focus ring's known difference at
    1.65, "Three text rules", stays).
  - *`color-scheme: dark` ignored by the theme:* the game's dark settings and dialogs draw their checkboxes light where
    Chromium draws them dark (`game-screen-settings-mods-dark@1`: about 500 of its 663 pixels past 12 levels, 196 levels
    apart; `color-scheme` is parsed and ignored). **Done 2026-11-22** ("Colour schemes" below).

## Colour schemes (GM2's engine task, 2026-11-21 and 22, the branch `gm2-color-scheme`)

**The engine honours `color-scheme` as Chromium 152 does** (listed as "the theme ignores `color-scheme: dark`" by the
round borders' task: the game's dark screens drew their checkboxes and the theme's other parts light). The game asks for
it in one place, `html.dark-mode { color-scheme: dark; background: var(--paper); }` (`Assets/UI/styles/game.css`, as the
old game's `old-game/styles.css` line 34); the light theme leaves it `normal`, and the editor never sets it (its
convention 2). Every rule from Chromium 152.0.7977.89's source (the reference PC's Electron is .130, whose `html.css`
is the same bytes), saved in `~/.cache/stat-fick-build/reference-src/chromium-152-source/color-scheme/` (and `early/`,
the colour mixers), and every value checked against the reference PC's Chromium.

- **The property** (`longhands_custom.cc`: `ColorScheme::ParseSingleValue`, `ApplyColorSchemeValue`;
  `ComputedStyleBuilder::SetUsedColorScheme`, `computed_style.cc`): `normal`, or idents (`light`, `dark` in lower case, a
  custom ident as written, never a CSS-wide keyword or `default`), with `only` once, first or last, moved to the end;
  inherited (`ComputedStyle.ColorScheme`, the list, and `DarkColorScheme`, the used scheme, both copied to children).
  The used scheme is dark when `dark` is listed and either `light` isn't or the preferred scheme is dark; `normal` takes
  the page's schemes, which only a `<meta name="color-scheme">` gives: the engine's documents have no head, so it is
  light. Forced darkening isn't the engine's. Computed first of all (Blink's priority 2), before `font-size` and `color`.
- **The preferred scheme** (`prefers-color-scheme`, and the scheme of `color-scheme: light dark`):
  `MediaEnvironment.PrefersDark`, from `PlatformBehaviour.PrefersDarkColorScheme`, light unless set (the engine doesn't
  read the desktop's); the tests act as the reference PC, whose Chromium prefers dark (`ReferencePlatform`). The media
  feature was unknown to the engine (false either way); a change of the preference restyles the document.
- **Colours** (`StyleBuilderConverter::ResolveColorValue`, `style_builder_converter.cc`): system colours, `light-dark()`
  (CSS Color 5, `css_parsing_utils`' `ConsumeLightDark`: two colours, nested anywhere a colour goes, color-mix()
  included) and Blink's `-webkit-link`, `-webkit-activelink` and `-webkit-focus-ring-color` resolve at computed-value time
  against the element's own used scheme, and inherit as the colour they gave (a light child of a dark parent keeps the
  parent's white `CanvasText`). `ValueReader.TryColor(current, dark, …)`; `SystemColors` holds both schemes' values as the
  reference PC's Chromium resolves them through its colour provider (`LayoutTheme::SystemColor`,
  `color_provider_utils.cc`'s `CompleteDefaultCssSystemColorDefinition`; `DefaultSystemColor` for those it has no
  provider colour for): Canvas #ffffff/#121212, CanvasText, ButtonText, FieldText, ButtonBorder #000000/#ffffff (the
  provider's button text: the engine's light #767676 was `DefaultSystemColor`'s, wrong), ButtonFace #efefef/#6b6b6b, Field
  #ffffff/#3b3b3b, LinkText and `-webkit-link` #0000ee/#9e9eff, VisitedText #551a8b/#d0adf0, `-webkit-activelink`
  #ff0000/#ff9e9e, SelectedItem #1967d2/#99c8ff, SelectedItemText #ffffff/#3b3b3b, the focus ring #e59700/#eeeeee
  (`FocusRingRespectExplicitOutlineColorInDarkMode`, stable); ActiveText, GrayText, Mark, MarkText, Highlight
  (#0041c6cc) and HighlightText the same in both. The root's colour, when nothing sets it, and `color: initial` are white
  in the dark scheme (Blink's `DocumentElementUserAgentDeclarations` and `InitialColorForColorScheme`). SVG paints in an
  element's scheme too. A registered `<color>` custom property still computes in the light scheme (not used by the game).
- **The user agent's colours** (`html.css`, and `linux.css` after it on Linux): fields', text areas' and selects' borders
  `light-dark(#767676, #858585)`; disabled buttons `light-dark()` of their three colours; disabled fields and text areas
  their background and `light-dark(#545454, #aaaaaa)`; a disabled select's colour `light-dark(GrayText, #aaa)`; a
  range's colour `#9d968e` (`linux.css`; not painted) and its background `Field` (unpainted under its look; the engine had
  transparent); a dialog `Canvas` and `CanvasText`; a fieldset's groove `ButtonFace` (was #c0c0c0; `ThreeDFace`, which
  Chromium resolves as ButtonFace); a colour input `ButtonFace`, `ButtonText`, `ButtonBorder`; links `-webkit-link`.
  Placeholders stay #757575 in both (as `html.css`).
- **The native look** (`ThemePainterDefault` gives `NativeThemeBase` the colour provider of `style.UsedColorScheme()`;
  `color_provider_utils.cc`'s `CompleteDefaultWebNativeRendererColorIdsDefinition`, which `ControlTheme`'s dark palette
  already held for the accent's flip): buttons, fields, text areas, menu lists, checkboxes, radios, slider tracks and
  thumbs and progress bars paint the scheme's palette; an accent next to a checked box, a slider or a progress bar flips
  the scheme both ways now (`CalculateColorSchemeForAccentColor`: a dark scheme turns light for an accent under 3:1 with
  #3b3b3b, as a light one turns dark for one under 3:1 with white), and a translucent accent is made opaque over the
  scheme's Canvas (#121212 in dark; `GetAccentColor`). The number field's spin button and every scrollbar are Fluent's in
  the scheme (`fluent_ui_color_mixer.cc`: dark track, corner and arrow buttons #2c2c2c, thumb and arrows #9f9f9f, hovered
  and pressed #d1d1d1; `scrollbar-color` the same in both); a scrollbar's scheme is its box's (`Scrollbar::UsedColorScheme`),
  the viewport's the root's (the LayoutView takes `DarkColorScheme` from it; the root-scrollbar exception for a page of
  `normal` under a dark preference needs the browser's own preference, light in Electron). The search field's cancel
  button takes Chromium's dark images (`IDR_SEARCH_CANCEL_DARK_MODE`, `…_PRESSED_DARK_MODE`, now in `UI/Resources/`).
  The focus ring's outer stroke is #101010 in the dark scheme (`outline_painter.cc`'s `PaintFocusRing`), its inner the
  outline colour (the scheme's `-webkit-focus-ring-color`). The menu list's arrow already took the text colour.
- **The canvas:** under a dark root the page's base is #121212 (`UiDocument.UsedBaseBackground`;
  `StyleEngine::UpdateColorSchemeBackground` and `LocalFrameView::BaseBackgroundColor`: a main frame's base when it isn't
  transparent; an iframe of another scheme than its element's paints the same colour, so the paint fixtures' iframes
  agree). The game's dark theme gives its root a background, so nothing of it shows there.
- **The select's list** (`internal_popup_menu.cc` writes the owner's `DarkColorScheme` into the popup's
  `<meta name="color-scheme" content="only dark|light">`): the engine's `sv-select-popup` gets the select's scheme as
  `color-scheme: only dark` or `only light` in its style. The title tooltip and the validation bubble are the browser's,
  drawn in its own theme, not the page's: unchanged.
- **Not the scheme's, found on the way and left** (each the same in both schemes): a read-only field painted as disabled
  (Blink 152's `GetWebThemeState` counts only disabled; read-only disables only the spin button); inset, outset, groove
  and ridge borders painted solid (Blink shades a side, `CalculateInsetOutsetColor`: a button with its own background keeps
  the user agent's `2px outset ButtonBorder`, black now as in Chromium, which Chromium draws #a8a8a8 and #545454); a
  drop-down select's background `ButtonFace` on Linux (`linux.css`, `select:not(:-internal-list-box)`, which the engine's
  selectors can't say; only a select without its look and without a background of its own shows it); the search field's
  cancel button a device pixel off and filtered otherwise (both schemes: 56 pixels past 40 levels at 1, about 160 at
  1.65, worst 152–217); text areas one pixel narrower from `cols`, a text field from `size` and a fieldset's own width; the
  engine's meter (its own green bar, Chromium's is styled by `html.css`; the game has none) not switched.
- **Its pages** (`Ui/ColorSchemeReferenceTests`, `Ui/ColorSchemeFixtures`, `Reference/color-scheme-fixtures.json`, captured
  through `Tools/PaintReference` with the flags of `make-scaled-paint-references.sh` inside a headless cage, at 1 and
  1.65, each with Chromium's computed values of its elements with an id): `colors-light|dark` (every system colour as a
  swatch, `light-dark()` seven ways (four of them invalid), the root's colour, `color: initial`, a link, a focused field's ring colour, the user
  agent's colours of a dialog, fieldset, disabled field, text area, button, select and a range, the preference's media
  query, `light dark`, 30 values of `color-scheme`'s grammar, a system colour inherited into the other scheme, an SVG's
  system colour and `light-dark()`, the canvas), `controls-light|dark` (checkboxes, radios, ranges, progress bars,
  fields, selects, buttons, text areas, disabled, with accents that flip the scheme and a translucent one),
  `focus-number|button-light|dark` (a focused window's focus rings and spin button), `scrollbars-light|dark` (bars,
  corners, a thin one, `scrollbar-color`, the root's bars) and `nested` (a dark root, a light section, a dark one in it,
  `light dark` and `only light`, with controls and scrollers in each). Within the paint fixtures' limits (12 levels, the
  controls' 40, 0.2 %). The input fixture `scheme-states-dark` (`Ui/InputFixtures.cs`, Chromium's screenshots at 1 and its
  results at 1 and 1.65): a pressed button, checkbox, range thumb and scrollbar thumb in the dark scheme (the harness's
  offscreen page paints no hovered look, Blink's `GetWebThemeState` without a pointer that can hover; its light twin
  isn't there: in a headless cage the harness captures the first fixture of a run at the output's size).
  `Ui/ColorSchemeTests`: the engine's light default for the preference and a change of it (with and without a media query
  depending on it), a scheme change restyling the children and only painting, the select's list in the select's scheme,
  the dark cancel image, the spin button's dark arrows against Chromium's page (their greys within the controls' 40
  levels), the dark base under a dark root and not under a transparent base.
- **What moved** (the full suite on the GPU on `main`, `b8b2e28`, and with the change, every picture comparison's pixels
  past its limit's levels and past 12 logged by a scratch line, every render kept): of the 451 comparisons with Chromium
  both runs make, 6 moved, all nearer, and only their 6 renders differ byte for byte (of 626 kept): every light page, the
  editor's screens, the old game's and every other dark screen of the port (the emblems' sheet and carousel among them)
  the same bytes. No limit, tolerance, mask or golden changed (the two `control-select` screens captured again for their
  list's style came out the same bytes). The dark settings screens' unchecked boxes are now the scheme's #3b3b3b, as
  Chromium's; nothing else of a game screen changed.

  | Screen | At 1: pixels past 12 levels (worst) | At 1.65 |
  | --- | --- | --- |
  | `game-screen-settings-mods-dark` | 677 → 29 (196 → 76) | 1,786 → 162 (196 → 59) |
  | `game-screen-settings-no-mods-dark` | 649 → 1 (196 → 14) | 1,641 → 99 (196 → 44) |
  | `game-screen-settings-dev-mode-dark` | 326 → 2 (196 → 16) | 913 → 113 (196 → 44) |
- **Breaks** (`mutate.py` under the lock, `claude-work/gm2/color-scheme/mutations.json` and its rerun): 77. Killed 71,
  then the 4 gaps they showed closed and killed (a `light-dark()` argument followed by more, a change of the preference
  where no media query depends on it, the spin button's arrows, a pressed scrollbar thumb). **2 standing**, both unable to
  differ: `color-scheme` computed again in the loop after its early place (the same value twice), and the used scheme left
  out of `AffectsChildrenEquals` beside the computed list (the used scheme changes only with the list or with the
  preference, which restyles everything). Nothing written to the player's real folders.

## Where a scroller ends (GM3 step 23, 2026-12-05 and 06, the branch `gm3-step23`)

**A scroller stops where Blink's whole-pixel sizes put it, not at their difference rounded.** Found by GM3 step 1 (GM3-P53):
with three-vrm's row the game's About scrolled to its end stopped at 3607 device px in the engine and at 3606 in
Chromium, every line of it a pixel apart (`game-screen-about-end-dark@1`: 29,741 pixels past 12 levels on lavapipe,
29,719 on the GPU; the limit 0.2 %). Its scroller's content is 4163.2656 px high (266449/64), its padding box 556.7031
(35629/64): their difference, 3606.5625, rounds to 3607; Chromium takes 4163 − 557.

- **The rule (Chromium 152, files saved in `reference-src/chromium-152-source/scroll-end/`).** Every scroll offset is
  clamped to `ScrollableArea::MaximumScrollOffset()` (`ClampScrollOffset`, `scrollable_area.cc`), which is
  `PaintLayerScrollableArea::MaximumScrollOffsetInt()` (`paint_layer_scrollable_area.cc`): `ComputeScrollableSize()`, the
  contents size less the visible size, **each a whole number of pixels of its own**:
  - the contents, `ContentsSize()` = `PixelSnappedContentsSize(PhysicalPaddingBoxRect().offset)`:
    `ToPixelSnappedRect(PhysicalRect(offset, overflow_rect_.size)).size()`, so `SnapSizeToPixel(size, offset)`
    (`layout_unit.h`: `(fraction + size).Round() − fraction.Round()`, halves up, at least one pixel for a size over 4/64
    px), where `overflow_rect_` is the box's scrollable overflow united with its padding box less its scrollbars
    (`UpdateScrollDimensions`, `LayoutContentRect(kExcludeScrollbars)`). The offset is the border's width, whole device
    pixels (borders are), so its fraction is 0: the contents are the overflow (at least the padding box) rounded.
  - the visible size, `ToRoundedSize(OverflowClipRect(kIgnoreOverlayScrollbarSize).size)`: the padding box less its
    scrollbars, rounded (the root scroller's `RootScrollerVisibleArea()`, the viewport's, whole pixels already).
  - `contents_size.SetToMax(visible_size)`; the difference is the largest offset, per axis.
  The DOM's values follow from it: `scrollTop` at the end is that offset over the zoom (`Element::scrollTop`,
  `element.cc`); `scrollHeight` and `clientHeight` are each rounded on their own (`AdjustLayoutUnit(...).Round()`), as
  the engine already had them.
- **Where the engine differed.** `UiDocument.LayoutMaxScroll` took `ScrollHeight − PaddingBoxHeight` unrounded, and
  `SetScrollOffset` rounded the offset (half away from zero) after clamping: the same as Chromium's whenever the two sizes'
  fractions round the same way, a pixel past it or short of it otherwise (content 300.6 in a padding box of 100.3: the
  engine 200, Chromium 301 − 100 = 201; 300.3 in 100.6: 200 against 199). The page's own end was already Chromium's: its
  visible size, the viewport less its scrollbars, is whole device pixels, and rounding the difference then rounds the
  contents alone.
- **The fix.** `LayoutBox.MaxScrollOffset` (`UI/Layout/LayoutBox.cs`): per axis `LayoutUnit.SnapSizeToPixel(max(scroll
  size, padding box size), border) − LayoutUnit.RoundToInt(padding box size)`; `LayoutMaxScroll` returns it for a scroll
  container and for the viewport. `LayoutUnit.RoundToInt` (`LayoutUnit::Round`) and `LayoutUnit.SnapSizeToPixel` are new in
  `UI/Layout/LayoutUnit.cs`. Everything that clamps an offset goes through `LayoutMaxScroll` (a script's scroll, a wheel,
  keys, a scrollbar's drag and arrows, autoscroll, scroll into view, the offsets kept after a layout), so all of it
  stops at Chromium's end now. The scrollbar's thumb already rounded the two sizes apart (`ScrollbarGeometry`), so its
  range is the offsets' range again.
- **How it was found to be Chromium's.** A probe page of 91 scrollers (72 with padding boxes 100 px plus a fraction and
  contents 300 px plus one, at whole and half pixel tops, and borders, padding, `auto` and `scroll`, small overflows, the
  horizontal axis) measured in Chromium through `Tools/PaintReference --measure=layout` at 1, 1.25, 1.5, 1.65 and 1.75:
  this rule matched all 390 offsets, the engine's old one missed 89, a rule snapping from the scroller's place on the
  page 98 (`claude-work/gm3/step23/probe/`).
- **Left as it was:**
  - *An `overflow: auto` box overflowing by under a pixel.* Chromium gives it a scrollbar only when its scroll size and
    client size, each rounded, differ (`PaintLayerScrollableArea::HasVerticalOverflow`: `ScrollHeight().Round() >
    client_height.Round()`); the engine whenever the overflow is past the padding box by more than 0.01 px
    (`Scrollbars.Update`, `LayoutEngine.cs`). A box of 100 px with content 100.4 px has no scrollbar in Chromium and one in
    the engine. Layout's, not the scroller's end: reported to the manager, not changed.
  - *The compositor's idea of the range* (`PropertyTreeBuilder`'s scroll nodes, used only to grow a visual rect over
    every offset a scroller can take for overlap testing) stays the unrounded difference; Chromium's scroll node takes
    the contents and the container each snapped from the scroller's place (`ScrollNode` contents and container rects).
    It decides no pixel the references show.
- **Tests.** `Tests/Statventure.Tests/Ui/ScrollEndReferenceTests.cs`: three main-frame pages (`scroll-end-fractions`, 72
  scrollers; `scroll-end-kinds`, borders, padding, scrollbars, small overflows, content shorter than its box, a box and
  content under a pixel, one of 1/16 device px or less, the horizontal axis, both axes; `scroll-end-page`, the page
  itself), every scroller scrolled to
  100000; Chromium's references by `make-scaled-paint-references.sh <scale> <page zoom> scroll-end-fixtures.json` and
  `make-scaled-layout-references.sh <scale> <page zoom> scroll-end-fixtures.json` (its fixture list, a third argument
  now, as the paint script's) at 1, 1.25, 1.5, 1.65, 1.75 and 1.65 × 1.2: every box to 0.002 device px, each scroller's
  `clientWidth`, `clientHeight`, `scrollWidth`, `scrollHeight` and the offset it stopped at, and the pages' pictures at 1
  and 1.65 (12 levels, 0.2 %).
- **What moved** (both test projects on `main` before the fix and filtered to every picture comparison with the fix,
  on the GPU and on lavapipe, each comparison's pixels past 12 levels logged by a scratch line): nothing. Of 357
  comparisons each driver, none changed its count; no fixture list changed (the game's screens write their scroll
  offsets into their fixtures, all the same). The scrolled ones, the same before and after (pixels past 12 levels,
  lavapipe / GPU; the limit 0.2 % of the picture):

  | Comparison | At 1 | At 1.65 | Scrolled to (device px, at 1 and at 1.65) |
  | --- | --- | --- | --- |
  | `editor-about-end` | 213 / 212 | 506 / 507 | its end |
  | `game-screen-about-end-dark` | 0 / 0 | 171 / 169 | its end |
  | `game-screen-settings-dev-mode-dark`, `-light` | 2 / 2, 4 / 12 | 115 / 113, 165 / 164 | its end |
  | `game-screen-settings-mods-dark`, `-light` | 29 / 29, 54 / 57 | 162 / 162, 259 / 261 | its end |
  | `game-screen-settings-no-mods-dark`, `-light` | 1 / 1, 3 / 3 | 100 / 99, 189 / 188 | its end |
  | `ui-credits-end` | 198 / 199 | 151 / 151 | its end |
  | `ui-scrollbars` (and at 1.65 × 1.2: 123 / 123) | 18 / 18 | 107 / 107 | one scroller its end |
  | `ui-color-scheme-scrollbars-dark`, `-light` | 20 / 20, 20 / 20 | 192 / 208, 175 / 175 | one scroller its end |
  | `editor-form-controls-end` | 1,948 / 1,947 | 6,595 / 6,563 | 1020 of 1033, 1683 of 1704 |
  | `game-screen-picker-load-long-dark`, `-light` | 0 / 0, 2 / 3 | 782 / 781, 741 / 740 | 18000 of 59709, 29700 of 98516 |
  | `game-screen-sheet-attributes-dark`, `-light` | 339 / 344, 335 / 330 | 541 / 545, 1,098 / 1,043 | the page, 1600 of 1619, 2640 of 2658 |
  | `game-screen-sheet-dev-attributes-dark` | 354 / 356 | 1,412 / 1,414 | the page, 1640 of 1668, 2706 of 2736 |
  | `game-screen-sheet-doll-dark`, `-light` | 370 / 370, 344 / 340 | 573 / 571, 1,064 / 1,058 | the page, 1000 of 1619, 1650 of 2658 |
  | `game-screen-sheet-narrow-doll-dark` | 84 / 84 | 31 / 30 | the page, 1400 of 2664, 2310 of 4373 |

  **With the two credits rows** (three-vrm's and three.js's, GM3-P53, GM3-P58; the credits' and the Abouts' captures
  made again by their scripts in a headless cage): `game-screen-about-end-dark` 0 / 0 at 1 (three-vrm's row with the
  old end had made it 29,741 / 29,719, the engine's end 3607 against Chromium's 3606; both 3681 now) and 160 / 159 at
  1.65; `editor-about-end` 43 / 43 and 296 / 297; `ui-credits-end` 198 / 199 and 218 / 218; the tops (`ui-credits`,
  `editor-about`, `game-screen-about-top-dark` and `-light`) the same counts, their captures changed only in the
  scrollbar's thumb.
- **Breaks** (`mutate.py` under the lock in a headless cage; `claude-work/gm3/step23/mutations/scroll-end.json`, made
  by `make-mutations.py`): 18. Killed 13: the old rule (each axis), the difference rounded, both sizes snapped from the
  scroller's place on the page, the visible size truncated or ceiled (each axis), the contents truncated or ceiled,
  `SnapSizeToPixel` without its pixel under half a pixel, with a pixel for any size above none (it survived the first
  run; killed once `scroll-end-kinds` had a box of 1.3/64 to 2.5/64 device px, captured again, its pictures the same
  bytes), and with halves down, `RoundToInt` with halves down. **5 standing:** four that can't differ: the contents
  without the padding box (each axis: the engine's scrollable overflow starts from the padding box,
  `LayoutEngine.ScrollableOverflow`, as Blink's does), the contents snapped without the padding box's offset (the offset
  is the border's width, whole device pixels), the page's end by the old rule (the viewport's visible size is whole
  device pixels and the page's offset is rounded when set, so the old rule gave Chromium's end there); and one that no
  game screen shows today: the old rule through the game's 182 screen comparisons (with both rows every scrolled game
  screen's two sizes round alike, the About's 4237.86 and 556.70 px at 1 ending at 3681 either way; the rule itself is
  held by the pages above). The credits' rows (`rows.json`): 8, all killed (each row left out, its copyright line
  wrong, its text's name wrong, its text not listed, for three-vrm and three.js). Nothing written to the player's real
  folders.

## What the painter paints (GM3 step 10, 2026-12-11 and 12, the branch `gm3-step10`)

**A scroller's contents are painted within Blink's cull rect, not whole.** The engine item "The painter paints every row
of a scroll container" (found 2026-11-07 by M11 step 8, when an editor entry list of 2,021 rows took 109 ms a frame),
given its go by the user's Q12 (`Docs/Game/Arms.md`): every box, line and item was painted each frame however far it lay
outside every view. On `main` (`1606ebec`), measured again before the change: 15.91 ms a frame for 2,021 rows on the
PC's GPU, 154.32 ms for 10,000, 1.21 ms for 29.

- **The rule (Chromium 152; the files saved in `reference-src/chromium-152-cull/`).**
  - *The cull rect* (`cull_rect.cc`, `cull_rect.h`): whole device pixels, or infinite. A rect meets it when the rect
    enclosed in device pixels isn't empty and overlaps it (`Intersects`); a line's ink by its vertical range alone
    (`IntersectsVerticalRange`); a transform maps it into its local space by the inverse, enclosed (`ApplyTransform`; a
    transform that can't be inverted leaves it infinite).
  - *A scroller* (`ApplyScrollTranslation`, `CanExpandForScroll`, `LocalPixelDistanceToExpand`): its contents' cull rect
    is the cull rect around it cut to its view; or, when the user scrolls it (`overflow` auto or scroll on an axis; not a
    `select`, which prefers not to be composited) and its contents overflow, its **whole view** (if the cull rect meets it
    at all: the clips around it are ignored) grown by 4000 device px × the expansion ratio (`kCullRectPixelDistanceToExpand`;
    the ratio is 1 + (device pixel ratio − 1) × 1, `kCullRectExpansionDPRCoef`) in the scroller's own space
    (`GeometryMapper::SourceToDestinationApproximateMinimumScale`), at least twice 512 × the ratio; half to each axis
    when both scroll, what one axis can't use given to the other, each at most its scroll range; then cut to the
    contents. A small scroller (a view of at most 100,000 × ratio² device px², never the page) grows by that minimum
    only. The page itself is a scroller like any other: its view the viewport, not the user's to scroll with `overflow:
    hidden` on the root.
  - *A layer that may move fast* (`RequiresCullRectExpansion` of its transform node, through `CullRectUpdater`:
    `will-change` of a transform property, a sticky box whose scroller can scroll; anchor positioning and 3D transforms,
    which the engine hasn't): its cull rect grown by the same distance along each axis shorter than it.
  - *Nothing culled* (`CullRectUpdater`, `ShouldUseInfiniteCullRect`) under a filter that moves pixels (blur,
    drop-shadow: what lies outside can be drawn inside) or a running transform animation; only a clip makes an infinite
    cull rect finite again.
  - *What is left out:* a stacked or positioned box whose visual rect (its ink and its layers', through its transform
    and filters) misses it (`PaintLayerPainter::Paint`); a box in flow whose ink overflow misses it
    (`BoxFragmentPainter::ShouldPaint`, in each phase); a line whose ink's vertical range misses it
    (`PaintLineBoxChildItems`); an item on a painted line (text, an inline box, an atomic inline) whose ink misses it.
  - *Not ported:* the hysteresis (`ChangedEnough`: Blink keeps a cull rect across frames until a scroll has moved it
    512 px; the engine paints every frame anew and keeps nothing), printing's `disable_expansion`, a composited
    scroller's separate contents cull rect (the engine paints in one pass: the expanded rect serves both).
- **Why with the expansion.** Q12 asks that rows outside the view aren't painted; Blink's expansion paints 4000 px past
  it. Culled without it, as printing culls, 2,021 rows took about 2.4 ms, but Chromium's layers take their bounds from
  what is painted in the expanded rect, so `CompositingReferenceTests` failed (`shop@1`: a scroller's button layer 405 px
  high in the engine, 793 in Chromium). With it no test changed, and a list paints at most the rows within 4000 px of its
  view (383 rows of 22 px in a view 400 px high) however long it is.
- **The engine** (`UI/Paint/CullRect.cs`, `UI/Paint/UiPainter.Culling.cs`): `CullRect` is the rect and its rules; the
  painter keeps a stack of them: the page's at the start of each traversal (`BeginCulling`), a scroller's or a clip's
  with each overflow clip it pushes (`PushCull`, beside `PushOwnClip`; scroller or clip as
  `PropertyTreeBuilder.NeedsScrollTranslation` decides), a fast layer's growth (`PushLayerExpansion`), a transform's
  mapping (`PushCullTransform`), an infinite one under a pixel-moving filter. `ShouldPaint` and `ShouldPaintLayer` guard
  the phases' child loops and `PaintLayer`; `PaintLines` culls lines and items. The analysis pass and the draw pass cull
  alike (their chunks must match); hit regions are recorded only where something is painted, as Blink's hit test data,
  so a box wholly outside every clip around it takes none (no point of the viewport could reach it). Units: layout's
  coordinates are already zoomed (the device scale and the page zoom applied in style, as Blink's zoom for the device
  scale), so the painter's units are device pixels times the canvas's scale (1 in practice); the expansion ratio takes
  the document's zoom.
- **Ink, bounded rather than measured.** The engine's layout keeps no ink overflow, so the painter finds it each paint
  (kept from the analysis pass to the draw pass): a box's own (`InkOverflowRect`: shadows, outline, a focus ring around
  what it shows), its marker, a range input's thumb, its lines or its children in flow, cut to its overflow clip (a box
  that clips both ways: its padding box, what it holds not looked at); on a line, text from the line's top to its bottom
  and a font size past its end, its glyphs within their face's bounding box (FreeType's, the head table's; an icon face's
  icons' extents) with room for synthetic oblique and hinting, its decorations (the geometry the painter draws them by),
  all of it again at each text shadow grown by its blur; an inline box's fragment and outline; an atomic inline's ink; a
  layer adds its layers', its filters' reach and its transform. It is larger than Blink's measured ink by a few pixels at
  most (a row's text bounded by its line, not its glyphs), so a row at the cull rect's edge may be painted where Blink
  leaves it out, and never smaller: what is culled lies wholly outside every clip around it, so no pixel changes (tested
  to the byte with the expansion off, the cull rect then the view alone).
- **Measured** (`claude-work/gm3/step10/ListBenchmark`, M11 step 8's list measure: the editor's entry list as it was
  before P37, every row an element, in a pane 320 × 640 px; a frame is the painter's two passes, the canvas's render
  and the wait for the device; Release, headless, the mean of 40 frames after 40 to warm up; the PC's GPU, lavapipe):

  | Rows | `main` (`1606ebec`), GPU | With the cull rect, GPU | `main`, lavapipe | With the cull rect, lavapipe |
  | --- | --- | --- | --- | --- |
  | 29 | 1.21 ms | 1.36 ms | 4.07 ms | 4.03 ms |
  | 2,021 | 15.91 ms | 4.14 ms | 23.79 ms | 6.66 ms |
  | 10,000 | 154.32 ms | 19.39 ms | 179.07 ms | 22.93 ms |

  (A frame at the list's top; scrolled to the middle a little more, with the 4000 px on both sides.) What is left grows
  with the list, slowly: the property trees, built anew every paint for every box (`PropertyTreeBuilder.Build`, about
  0.15 µs a box), and the phases' walks over the rows to cull them.
- **What moved:** the old game's shop, by the atlas's fix alone (next). Both test projects run on `main` and with the
  change, every picture read back after a paint hashed (a scratch probe in `GpuImage.ReadPixels`,
  `claude-work/gm3/step10/probe.py`): of the 687 pictures on each driver 685 are the same bytes; the shop at 1 and 1.65
  (`GamePaintTests`, `ScaledGameTests`) is now drawn whole, the same bytes culled or not. No fixture list, golden, limit or
  tolerance changed.
- **The coverage atlas, never cleared in a frame (GM3-P67, the manager's, 2026-12-11; `Docs/Game/Arms.md`).** The probe's
  first run moved the shop's two pictures and nothing else. The cause was older: `TextureAtlas.Add` cleared the canvas's
  shared coverage atlas when its four pages of 2048² were full, in the middle of the frame, and every draw the frame had
  recorded from it then read cleared or reused pages (known since the thin rounded borders, "Thin rounded borders", and
  left). The shop fills it in one frame (its inline SVG scenery drawn as paths), so the rail behind its dialog lost
  glyphs: 889 and 1,527 pixels past 24 levels against Chromium at 1 and 1.65 on the GPU (lavapipe 889 and 1,530), within
  the test's 3 %; culling changed which glyphs were lost (lavapipe 884 and 1,616). Now a full atlas takes another page,
  past its budget (`MaxPages`) if it must, and keeps every entry until the frame ends; `Canvas.Begin` trims each atlas
  that went past its budget (`TextureAtlas.TrimAfterFrame`: cleared, its pages past the budget let go; the hairlines'
  atlas is also cleared once half used, as before). The shop: no pixel past 24 levels at 1 or 1.65 on either driver. A
  frame that needs more than the budget makes its masks again each frame, as it did, now without the damage. Tests:
  `Canvas/CanvasUnitTests.cs`, `AtlasTests` (3 new: the rule on a small atlas; each of the canvas's three atlases trimmed
  when the next frame begins; a star drawn before twenty masks of a megapixel keeps its pixels; the packing test keeps
  its packing and leaves the old clear).
- **Tests.** `Tests/Statventure.Tests/Ui/CullRectTests.cs` (18): Blink's own `cull_rect_test.cc` cases (intersection,
  enclosing, vertical ranges, transforms, a scroller's contents cull rect with and without expansion, small, partial,
  whole, a ratio of 3, a tiny one, no intersection), which scrollers expand, a fast layer's growth and the distance,
  a small scroller's area by the ratio squared, and what one axis's scroll range can't use given to the other.
  `Tests/Statventure.Tests/Ui/LongListReferenceTests.cs` (41): three main-frame pages captured in Chromium
  (`make-scaled-paint-references.sh <scale> 1 long-list-fixtures.json` at 1 and 1.65): `long-list-entries` (300 rows of
  the old entry list, half a row cut at each edge), `long-list-ink` (rows whose shadows, outlines, decorations and tall
  glyphs cross the view's edges from outside, two whose shadows land in it from more than 4000 px away) and
  `long-list-page` (the page scrolled 5003 px under a fixed panel of scrollers: one that only clips, a horizontal one,
  lines of text, positioned and transformed rows), each painted as Chromium paints it and the same to the byte culled,
  culled without expansion and not culled; the rows a traversal paints (its hit regions) for 29 and 2,021 rows at 1 and
  1.65 and under each kind of cull rect (the page, small, at half its size, `overflow: hidden`, a clip, layers, a fast
  layer, a sticky box in a clip, an animation); what is culled left out whole (counted); each kind of ink on a row just
  outside the view.
- **Breaks** (`mutate.py` under the lock in a headless cage; `claude-work/gm3/step10/mutations/culling.json` and
  `atlas.json`, made by `make-mutations.py` and `make-atlas-mutations.py`): 93 breaks.
  The atlas's 12 (the old clear in the middle of a frame, with and without its spill; the trim never, within the budget,
  without a clear, keeping the pages past the budget, reporting no clear; each of the canvas's three atlases left
  untrimmed, the hairlines' half rule gone, no trim at the frame's start) all caught; the old clear also fails 3 of the 4
  `AtlasTests` by hand (the star, its generation check left out, 33,235 pixels off). Of the culling's 81, 75 caught: the
  first run caught 60, and the 21 it missed brought two `CullRectTests` (a small scroller's area by the ratio squared,
  what one axis can't use given to the other) and ten ink cases (a text shadow's blur, a glyph above its font's ascent,
  focus rings around a block's and an inline box's content, an anchor's around a positioned descendant, an inline box's
  shadow, a child's shadow, a slider's thumb, a list marker, a disclosure marker; the focus ring and drop shadow cases
  without the text and background that hid what they test), which catch 15. Nothing written to the
  player's real folders. The 6 left can't move a pixel:
  - *A select's cull rect expanding*: the engine draws a select as a replaced box with no boxes inside, so nothing in it
    is culled.
  - *Culling inside a `background-clip: text` mask*: what it would leave out of the mask lies outside every clip around it.
  - *A solid outline's offset in an inline box's reach on its lines*: such an outline goes around the box's own fragments,
    which `InkOverflowRect` takes in with the offset (the reach is for focus rings around content, tested).
  - *The glyphs' slack* (a sixteenth of the size and 2 px past the face's bounding box): the box bounds every glyph; the
    slack is room for rounding at its edge.
  - *The shift under a transform*: a transformed box's offset rounded to whole pixels, under half a pixel; backgrounds and
    borders are snapped, so a box whose unshifted ink misses the view paints nothing in it.
  - *The decorations' room around their geometry*: they draw within it (snapped lines, the wave's stroke inside its
    whole-pixel box); the room is the clip they are drawn in.
- **Found beside it, not changed** (open engine items in `Docs/Notes.md`, 2026-12-11; each the same on `main`):
  - *A scroller's own lines are painted unscrolled.* Text directly inside a scroll container (the scroller its own
    inline formatting context, no block around the lines) stays where it is at scroll 0 while its atomic inlines scroll:
    `PaintLines` places the lines from the root's place without the root's own scroll. `long-list-page` puts such lines in
    a paragraph.
  - *A transform's overflow isn't in its scroller's scrollable overflow.* Rows moved 14 px right (`translateX`) past a
    scroller's edge give it a horizontal scrollbar in Chromium and none in the engine (0.9 % of `long-list-page`'s
    pixels). `long-list-page` keeps them short of the edge.
  - *A filter's contents are clipped by the clips around it before the filter.* Blink gives a pixel-moving filter a clip
    expander (`PaintPropertyTreeBuilder`, `UpdatePixelMovingFilterClipExpander`), so a blurred box just outside a
    scroller's view blurs into it; in the engine (`Canvas.PushLayer` keeps the clip) it doesn't. Read in the source, not
    captured. The same for a text shadow's blur (Blink's is the draw's, `cc::DrawLooper`, clipped after; the engine's a
    layer's filter, `UiPainter.DrawTextShadows`, clipped first). Fixed by GM3 step 24 (the canvas's clip expander,
    "The view's clip").


## SVG colours and dashes, faded text, dashed sides, the empty gutter, the view's clip (GM3 step 24, 2026-12-12 and 13, the branch `gm3-step24`)

Seven differences from Chromium 152 that GM3 steps 15 and 16 found in the inventory and the paper doll (the user's Q93,
Q94, Q105, Q111 and Q120; the manager's GM3-P69: an engine step of its own). For each: Blink's rule, the engine's change,
and a test of the engine against Chromium's main frame at 1 and 1.65 (`Tools/PaintReference` through
`make-scaled-paint-references.sh <scale> 1 <list>`, in a headless cage). The sources are in
`reference-src/chromium-152-source/dash/` (and `box_border_painter.cc` beside it) and `reference-src/skia/dash/`.

### SVG paint from the cascade

- **The rule.** An SVG element's presentation attributes (`fill="…"`) are presentational hints
  (`SVGElement::CollectStyleForPresentationAttribute`): they cascade below every author rule. The `style` attribute is
  above the rules, and `!important` is above both. The painting properties are inherited in CSS, so an inline svg also
  takes them from the HTML elements around it. Lengths are kept unzoomed (`ConvertUnzoomedLength`). The old game colours
  an epic rune's icon purple with a rule on its path (`styles.css` 3847). The engine read attributes and style attributes
  only (the decision of 2026-10-25, "full Blink SVG styling was not chosen", which the user's Q93 replaced for these
  properties).
- **The engine.** Ten painting properties are longhands now (`UI/Style/Properties.Svg.cs`): `fill`, `stroke`,
  `fill-opacity`, `stroke-opacity`, `stroke-width`, `stroke-dasharray`, `stroke-dashoffset`, `fill-rule`,
  `stroke-linecap` and `stroke-linejoin`. Each records what the element's own rules and style attribute declare, the
  cascade's winner, in `ComputedStyle.SvgDeclared`. A CSS-wide keyword is kept as the value
  (`Property.KeepsKeywords`); `var()` is substituted; `currentcolor` is kept as text. A change to them repaints (a paint
  field in `StyleDifference`).
  - The SVG painter (`UiPainter.Svg.cs`, `Presentation`) takes an element's declaration before its attribute. It
    inherits along the SVG tree as before (use instances, paint servers) and starts the root from what the svg's HTML
    ancestors declare (`InheritedDeclarations`).
  - The stylesheet compiler keeps the ten now, so `ui.pak` was made again. It still drops five as the painter doesn't
    read them: `stroke-miterlimit`, `stop-color`, `stop-opacity`, `vector-effect`, `shape-rendering`.
- **Left as it was** (found here, not this step's):
  - CSS `opacity` and `color` on SVG children: the painter reads their attributes only.
  - The painting properties' transitions are discrete. Blink interpolates their colours, opacities and lengths.
  - The svg root's content isn't snapped to whole device pixels (Blink's
    `SVGRootPainter::TransformToPixelSnappedBorderBox`). An svg at a fractional device pixel differs at 1.65 by about
    0.4 % of its pixels past 60 levels, so the fixture keeps its svgs on whole device pixels.

### SVG dashes

- **The rule.** Blink gives a stroke's dash array to Skia (`StrokeData::SetLineDash`: no values means solid, and an odd
  count is repeated to an even one). Skia's dash path effect cuts the path before it is stroked
  (`SkDashPath::InternalFilter`, walking `SkContourMeasure`):
  - the pattern runs along each contour in the path's own units and starts again at the phase (the dash offset; a
    negative one counts back from the pattern's end) on each contour;
  - a closed contour leaves out its first dash and draws it after its last one, joined to it when the last one runs to
    the contour's end;
  - zero-length dashes are kept (a round cap draws them as dots);
  - an invalid pattern (a negative interval, a sum that isn't positive) makes no effect, so the stroke is solid; a path
    that would make over a million dashes isn't dashed.
- **The engine.** `Canvas/StrokeDash.cs` (the port) and `StrokeStyle.Dash`. `CanvasPaths` dashes a path in its own
  units, flattened as finely as its transform would flatten it, and then takes the dashes to pixels.
- **Left:** a zero-length dash with a square cap isn't drawn (the canvas's stroker draws only round caps' dots).

### Dashed borders

- **Text in a faded slot (Q105).** The rule isn't about opacity: Chromium's verdict comes from its layers.
  - A rounded box whose border doesn't hide its background's edge (a dashed or a translucent border) is painted under
    the clip-layer bleed avoidance (`BoxFragmentPainter::PaintBoxDecorationBackgroundWithRectImpl`): a save, the
    rounded clip, a layer.
  - The rounded clip ends the item's opaqueness analysis (`DrawingDisplayItem::CalculateRectKnownToBeOpaqueForRecord`),
    so the slot's background isn't known to be opaque. The slot's `opacity: .78` group then merges into the dialog's
    layer, which isn't opaque, and its text is grayscale.
  - The engine recorded that background as an opaque fill, so the slot stayed a layer of its own with LCD text.
    `PaintTarget.RecordClipLayer` now records the save and the rounded clip before such a box's drawings
    (`UiPainter.PaintStyledFill`). The box is drawn as before.
  - Chromium's verdicts by case: a dashed, a translucent and an unfaded slot are grayscale; a solid one and a square one
    keep LCD (no rounded clip). The engine's are the same at 1 and 1.65.
- **The dashes (Q105, Q111).** The rule is in `box_border_painter.cc` and `graphics_context.cc`.
  - A border with a dashed side is painted side by side (`BoxBorderPainter::PaintBorder` past its fast paths). Sides go
    by opacity, then in the order top, bottom, right, left (`ComplexBorderInfo`).
  - Each side is dashed by its own width (`StyledStrokeData`): under 3 px, three times the width on and twice off; from
    3 px, two on and one off. If two dashes don't fit, the side is solid. If two and their gaps only just fit, they are
    proportioned to the length. Otherwise the gap is fitted to the length (`SelectBestDashGap`).
  - A straight side (no arcing inner corner at either end) is a row of butt-ended rects down its middle
    (`DrawDashedOrDottedBoxSide`, `DrawLineWithStyle`, Skia's special case for a dashed line). Where a neighbour's colour
    differs, it is clipped to its quad.
  - A side whose inner corners arc is drawn by `DrawCurvedDashedDottedBoxSide`:
    - the centreline is the border box's rrect inset by half of each side's width (truncated to whole pixels);
    - it is dashed as one closed path by the side's own width and stroked 2.2 times the widest of the side and its
      neighbours;
    - the stroke is clipped to the outer rrect less the inner one, and to the side's quad (`ClipBorderSidePolygon`).
      Round corners are hyperellipses there, so the quad goes from the outer corners to the inner ones, each arcing inner
      corner moved out to where the miter meets its arc's chord. The quad is antialiased at a soft miter and hard where
      the colours match.
  - Under the clip-layer bleed avoidance (a rounded box with a background) the outer rrect is the layer's clip
    (`BoxFragmentPainter` clips and begins a layer; `BoxBorderPainter::Paint` then leaves its own outer clip out), so it
    clips all the sides and the background once. It shows where straight sides of one colour overlap at a rounded corner
    (a radius no larger than the width): each side's own clip covered the corner's edge twice, a darker edge than
    Chromium's (69 pixels past 60 levels at 1.65 on a 20 px black border with a 20 px radius, before the engine did the
    same).
  - The engine before: one pattern for the whole border, the widest side's (8 on and 4 off on the inventory slot's 1 px
    sides beside its 4 px left side), and its own dashing round the corners.
- **The engine.**
  - `UI/Paint/DashedBorderPainter.cs` ports the side-by-side path for a border whose visible sides are all dashed. Its
    paths are in device pixels, kept per border.
  - `Canvas/MeasuredContour.cs` is `SkContourMeasure` over the rrect's conics (tolerance 0.5).
  - `Canvas/CanvasMasks.cs` (`Canvas.FillMasked`) draws each colour's shapes times their clips as one coverage mask,
    times the draw's own clips once (`MaskedDraw.Clips`: the clip layer's outer rrect).
  - `PaintTarget.DrawBox` has an overload for it, called by `UiPainter.DrawBoxAndBorder`.
- **Left:** these keep the canvas's border shader and its known dash ends: a border mixing dashed with other styles,
  dotted borders, and dashed outlines.

### The empty gutter

- **The rule.** `scrollbar-gutter: stable` keeps a vertical scrollbar's room whether or not the bar exists
  (`PaintLayerScrollableArea`): `overflow: auto` gets its bar only when the content overflows, and `hidden` never gets
  one. Only a bar that exists is painted (its track, buttons and thumb), so an empty gutter shows the box's background.
  - The overflow clip leaves an empty gutter in (`LayoutBox::OverflowClipRect` excludes scrollbars, not the gutter), so
    wide content paints into it.
  - cc takes the clip's width as the horizontal bar's visible length (the scroll node's container bounds), so the
    horizontal thumb is the same with or without the gutter.
- **The engine.** `LayoutBox.VerticalGutterOnly`, `HasVerticalScrollbar` and `OverflowClipWidth`, set by
  `LayoutEngine` as it decides the scrollbars. The painter's scrollbars, its overflow clip and culling, the compositor's
  scroll and clip nodes and `ScrollbarGeometry`'s horizontal bar use them. The engine drew both arrow buttons in an empty
  gutter.
- **Left:** at 1.65 the engine's horizontal thumb is a device pixel longer than Chromium's for some sizes (300 px of
  content in a box 130 px wide), with or without a gutter. The fixture's wide content is 400 px.

### The view's clip

- **The rule.** The page's content is clipped to the view less its scrollbars (`LayoutView`'s overflow clip; the
  property trees' viewport clip, `UpdateOverflowClip`). Fixed boxes are clipped too (`UpdateOutOfFlowContext` comes
  after it). The document's background (the view's) and the page's scrollbars are outside the clip, so a transparent
  scrollbar track shows the background and not the content under it. The engine showed the content there: step 16's
  paper-doll slot shadows in its narrow fixtures (Q120).
- **The filter clip expander.** A pixel-moving filter (blur, drop shadow) gets a clip expander
  (`UpdatePixelMovingFilterClipExpander`): its output is clipped by the clips around it, its input isn't (Skia's
  saveLayer bounds: the clip mapped back through the filter, a rect).
- **The engine.**
  - `UiPainter.Traverse` clips everything but the background and the page's scrollbars to the viewport's padding box.
  - `Canvas.PushLayer` grows a filtered layer's content clip by how far its filters reach back (`ExpandClipForFilters`:
    a blur by 3σ, a drop shadow by 3σ and by its offset in the other direction; the radii dropped). The layer is still
    composited within the clip as it was.
  - Step 16 tried the view's clip without the expander. That broke four `LongListReferenceTests` filter cases: a blurred
    row below the view no longer blurred into it. With the expander they pass.
  - It closes the step 10 item "A filter's contents are clipped by the clips around it before the filter"
    (`Docs/Notes.md`). A text shadow's blur is drawn from a layer (`UiPainter.DrawTextShadows`), so it now blurs into a
    scroller's view from outside too, as Blink's blur in the draw does (read in the source, not captured).
- **Left:** at 1.65 a page whose content is 0.15 px over the view overflows in the engine where Chromium's doesn't. This
  is the known class "an `overflow: auto` box overflowing by under a pixel" ("Where a scroller ends"); the fixtures keep
  clear of it.

### Tests

Four new suites, 57 tests. The numbers are the pages' pixels past 12 levels (past 60 for the SVG page), at 1 and 1.65 on
the GPU:

| Suite | Pages | What it holds | At 1 | At 1.65 |
| --- | --- | --- | --- | --- |
| `Ui/SvgPaintReferenceTests` (6) | `svg-paint` (21 drawings) | rules over attributes, the style attribute over rules, `!important`, inherited from the nearest HTML ancestor, `fill: inherit` (from a rule and from a paused animation's keyframe), opacities, `var()` and `currentcolor`, the dashes (odd counts, offsets negative and past the pattern, closed and open paths, rects, a triangle whose last dash joins its first at a miter), the epic rune icon with the game's rule; each drawing within 1 % of its box past 60 levels; a class on an ancestor repaints a drawing | 24 (0.006 %) | 92 (0.009 %) |
| `Ui/DashedBorderReferenceTests` (25) | `dashed-borders` (22 boxes) and `dashed-faded-*` (5 slots) | the rune slot (with the same colours too), the doll's slot, square 1–4 px and mixed widths, rounded 2 and 3 px, a circle, translucent, a large radius, four colours, a radius the width swallows, a pill, sides that just fit two dashes, two colours meeting at two corners (16 px), a translucent side painted first, three thick rounded boxes with a background (a 20 px radius the width swallows, arcing inner corners, sides of 24 and 12 px); each box within 10 pixels past 60 levels; each slot's text LCD or grayscale as Chromium's | 935 (0.15 %) | 1,545 (0.09 %) |
| `Ui/ScrollbarGutterReferenceTests` (5) | `scrollbar-gutter` (10 boxes) | `auto` and `hidden` that fit, overflow, `scroll`, thin, dark, wide content in the gutter, colours; each box within 30 pixels | 4 | 29 |
| `Ui/ViewClipReferenceTests` (21) | `view-strip`, `-under`, `-body`, `-fixed`, `-thin` | the strip under the horizontal bar showing the background (at most 20 pixels each; up to 12), content under the bar and past the view, the body's background on the canvas, a fixed box, thin bars | 6–8 | 28–36 |

The faded slots' pages are 0–18 pixels at 1 and 10–57 at 1.65. Each slot is 60 px tall, on whole device pixels at 1.65:
Chromium draws a dark row under a slot that is a layer of its own (LCD text) when its box ends a fraction into a device
pixel, and the engine doesn't (found here, not this rule's).

### What moved

Every picture comparison of both test projects' screens, kept with `STATVENTURE_KEEP_RENDERS=1` and compared before and
after the change on the GPU. First the engine's suites `Ui`, `Editor`, `Canvas`, `Core`, `Graphics` and `Scene` and the
game's `GameScreenTests` on `main` at `8815a5b9` (495 renders); then the game's screens on `main` at `8fc17151`, step
15's inventory among them (248). Nothing got worse; no golden, limit or tolerance changed. The scripts are in
`claude-work/gm3/step24/tools/` (`renders.sh`, `renders-game.sh`, `compare-renders.py`).

- **Better.** In pixels past 12 levels, then past 60, before and after:
  - The old game's screens (`GamePaintTests`): an SVG that a rule leaves unfilled (`fill: none`) was filled solid brown
    at four corners of each window. `game-skills` 50 / 48 to 2 / 0 at 1 and 154 / 144 to 10 / 0 at 1.65;
    `game-passives` 87 / 48 to 39 / 0 and 157 / 144 to 13 / 0; `game-classes` 191 / 128 to 143 / 80 and 1,550 / 296 to
    1,406 / 152; `game-companions` 379 / 24 to 355 / 0 and 1,374 / 345 to 1,302 / 273; `game-inventory` 205 / 77 to
    157 / 29 and 410 / 274 to 266 / 130; `game-spellbook` 155 / 79 to 107 / 31 and 352 / 274 to 208 / 130.
  - `ui-bg-layers@1.65`: the `.d3` box's 3 px dashed border, 847 / 17 to 719 / 17 (at 1 the same bytes).
  - The inventory (step 15's fixtures, its empty-slot mask still in): 30 of its 66 comparisons. The same corners, the
    epic rune's icon purple by the game's rule, and its dashed empty-slot icon. For example `inventory-empty-dev-light`
    38 / 36 to 2 / 0 at 1 and 118 / 108 to 10 / 0 at 1.65; `inventory-armour-end-light` 431 / 10 to 216 / 2 and
    1,392 / 82 to 1,029 / 25; `inventory-long-name-end-light` 523 / 10 to 308 / 2 and 1,403 / 102 to 1,024 / 53.
- **The same counts, other pixels.** The page's vertical scrollbar over a transparent track no longer has the content
  painted under it (the view's clip): `game-screen-page-dark` and `-light`, `page-status-light`,
  `sheet-drawer-closed-light`, `sheet-narrow-doll-dark` and the old game's `game-combat`. The changes are 1 to 9 levels,
  all in the bar's column.
- **Step 15's mask removed** (the user's Q106; `InventoryScreenFixtures.EmptyRuneSlotMask`, `.forged-rune.is-empty`):
  the inventory's 66 comparisons pass with the empty rune slots compared. The four fixtures that show one moved:

  | Comparison | With the mask (this step) | Without it | Without it on `main` (step 15's report) |
  | --- | --- | --- | --- |
  | `inventory-exotic-end-light` (three empty slots) | 144 at 1, 666 at 1.65 | 182 (0.013 %), 1,047 (0.028 %) | 6,951 (0.50 %) at 1 |
  | `inventory-matching-end-dark` (one) | 529, 1,058 | 536 (0.039 %), 1,226 (0.033 %) | 2,855 (0.21 %) at 1 |
  | `inventory-long-name-end-light` (one) | 308, 1,024 | 323, 1,156 | — |
  | `inventory-weapon-end-light` (one) | 290, 1,100 | 305, 1,232 | — |

  The limit is 0.2 % of the picture (2,764 pixels at 1, 7,527 at 1.65).
- **On step 16** (`main` at `45c1996c`, steps 22 and 16 on step 15; this step rebased onto it): every comparison
  again, `main`'s 581 renders against this step's 607 (its own 26 new). The same as above, and step 16's fixtures
  nearer where they show the paper doll's empty slots, whose 1 px dashed borders with a 2 px radius are now dashed round
  the box as Blink's: `doll-two-handed-dark` 2,754 to 1,678 at 1 and 5,302 to 3,528 at 1.65 (`-light` 2,678 to 1,612,
  5,575 to 3,812); `sheet-attributes-dark` 1,913 to 344 and 3,131 to 590 (`-light` 1,903 to 355, 3,616 to 1,100;
  `sheet-dev-attributes-dark` 1,925 to 356, 3,982 to 1,441). In all, 27 fixtures nearer, five at the same counts (the
  bar's column, above), none further but where a mask came off.
- **Step 16's masks removed** (the user's Q111 and Q120; `DollScreenFixtures.EmptySlotBorders` and `PageBarStrip`, with
  `GameScreenFixtures.BorderOnly` and `PageHorizontalBar`, which only they used): the five fixtures pass with what they
  masked compared. The share of pixels past 12 levels, at 1 and at 1.65:

  | Comparison | With the mask (this step) | Without it | Without it on `main` (step 16's report) |
  | --- | --- | --- | --- |
  | `sheet-doll-dark` (empty slots' borders, Q111) | 0.020 %, 0.012 % | 0.020 %, 0.014 % | 0.205 %, 0.124 % |
  | `sheet-doll-light` (Q111) | 0.019 %, 0.023 % | 0.022 %, 0.025 % | 0.204 %, 0.134 % |
  | `sheet-narrow-doll-dark` (Q111) | 0.015 %, 0.002 % | 0.016 %, 0.004 % | 0.375 %, 0.220 % |
  | `doll-narrow-dark` (the bar's strip, Q120) | 0.030 %, 0.011 % | 0.030 %, 0.011 % | passed without it |
  | `doll-narrow-light` (Q120) | 0.022 %, 0.027 % | 0.022 %, 0.027 % | 0.427 %, 0.488 % |

  In pixels without the masks: 279, 512; 298, 954; 92, 68; 243, 242; 179, 606 (the limits 2,764 and 7,527 pixels for
  the wide pages, 1,148 and 3,125 for `sheet-narrow-doll-dark`, 1,640 and 4,464 for the narrow doll).

### Breaks

`mutate.py` under the lock in a headless cage (`claude-work/gm3/step24/mutations/step24.json`, made by `make.py`; the
survivors run again as `step24-rerun.json` to `step24-rerun3.json` after the pages had cases added): 57. Killed 51:
- SVG paint (12): rules not read, the attribute above the rules, nothing or the outermost HTML ancestor's inherited,
  `inherit` read as a value, a keyword applied by the cascade (in a keyframe too) or `KeepsKeywords` off, a shape's paint
  kept across a style change, a rule's `stroke-width`, `fill-opacity` or `stroke-opacity` not read, a length's zoom
  kept.
- SVG dashes (7 of 8): none drawn, an odd count not repeated, the offset's sign, a negative offset, zero-length dashes
  left out, measured in pixels, and a closed contour's first dash never joined to a last one that runs to the end (the
  page's dashed triangle, its miter at the apex).
- Faded text (2): the clip layer's rounded clip not recorded, or not rounded.
- Dashed borders (19 of 22): the old shader path, 2 on 1 off under 3 px, every side by the widest width, a curved side by
  the widest, the gap not fitted or always the fewer dashes, two short dashes not proportioned, a curved side's path
  open, the centreline unrounded, the curved stroke as thick as the side, no side curved, the left's and the bottom's
  miters not swapped, the inner corner not moved, no clip on a straight side, the inner rrect not cut away, and the clip
  layer's three (its outer clip per side, a draw's own clips not applied, the clip layer not passed on).
- The empty gutter (6 of 8): a bar painted in it, the overflow clip or the painter's clip cut at it, the horizontal
  thumb's share, an auto gutter's bar shown, a hidden one's given its bar.
- The view's clip (5): no clip, the clip round the scrollbars too, no clip expander, the drop shadow's bounds mapped
  forward, the blur's bounds not grown.

**6 standing:**
- Four that can't differ:
  - a closed contour's first dash not held back to the end: it is drawn at the start too, and still joined to the last
    dash at the end, so the shapes' union (one coverage mask, non-zero) is the same;
  - a straight side's middle by `thickness / 2f`: the width is whole, so it is the same half pixel;
  - an empty gutter counted as a translucent scrollbar in `BorderBoxIsLikePaddingBox`: a box has an empty gutter only
    with `scrollbar-gutter: stable`, which sends the background to the border box before that test (as Blink's
    `ComputeBackgroundPaintLocation`);
  - the scrollbars painted for an empty gutter: `ScrollbarGeometry` leaves the gutter's bar and corner out itself, so
    nothing is painted.
- Two that move only antialiased pixels, under the boxes' 60-level limit:
  - a curved side's quad antialiased where the colours match: the soft and the hard quad differ only on the pixels its
    edge crosses. Where both sides' dashes cover them, by at most a quarter of the colours' difference. Three thick black
    rounded boxes on white (16 to 24 px, one with sides of two widths) showed fewer than 10 such pixels a box;
  - the sides by priority alone, not by opacity first: it changes the order only when a side is translucent, and then
    only where two quads meet on the same pixel, by at most a quarter of the colours' difference times the alpha
    (`cols3`, a 60 % black side beside white ones: under 40 levels).

## Status (2026-10-25)

**All 22 game screens composite exactly like Chromium** (`CompositingReferenceTests`: every screen
at 1× and 1.65; layer for layer: owner, screen rect ±1.5 px, contents opaque, LCD-disallowed reason).
The shop was finished on 2026-10-25 (see "Shop, finished" below). Full suite then: 467 tests, all
pass (493 at the end of M5, 2026-10-30).

The painter runs two passes per frame (`UiPainter.Paint`): an analysis pass (`Traverse(canvas,
analyze: true)`: `PaintTarget` in record-only mode — everything is "drawn", nothing reaches the
canvas) that builds the property trees, records paint chunks and runs the layerizer; then the draw
pass, which walks the same chunk sequence and, before each text drawing, sets `Canvas.TextLcd` from the
verdict (`PaintChunk.LcdText`) of the chunk the drawing belongs to (since 2026-11-06 the chunk its display
item will join, which may not be made yet; "Which verdict a drawing gets" above). Opacity layers start from
the backdrop only when their effect has LCD text.
The old heuristics (ScanLayerEffects, grayscale scopes) and the `SV_OLD_HINT` switch are gone.

### Files

- `UI/Paint/Compositing/PropertyTrees.cs` — transform/clip/effect/scroll nodes (screen space).
- `UI/Paint/Compositing/PropertyTreeBuilder.cs` — Blink's property tree builder subset (see rules).
- `UI/Paint/Compositing/Geometry.cs` — gfx rect semantics, GeometryMapper (visual rects, visibility
  limit, overlap with scroll ranges).
- `UI/Paint/Compositing/Layerizer.cs` — PaintChunk, PendingLayer, LayerizeGroup, Merge, DecompositeEffect,
  composited scrolling, background colour, cc LCD reason, hit test opaqueness union.
- `UI/Paint/PaintTarget.cs` — chunk recording: `UseState`, `BeginItem/EndItem` (display items),
  `Record` (DrawingDisplayItem opaque/background analysis), `RecordScrollHitTest`, `RecordScrollbar`,
  `RecordForeign`, `RecordScrollingBackground`, `BeginLayer/EndLayer` (subsequences), `SuppressChunks`.
- `UI/Paint/UiPainter*.cs` — calls the above where Blink paints each thing.
- `UI/Paint/UiPainter.Svg.cs` — inline SVG: transforms from computed styles (TransformHelper), Blink's
  bounding boxes, one display item per shape; `UI/Style/SvgTransformList.cs` — the transform
  attribute (parser and CSS mapping).
- Test: `Tests/Statventure.Tests/Ui/CompositingReferenceTests.cs`; references
  `Reference/scaled/game-layers@1.json` / `@1.65.json` (`Tools/Scripts/make-layer-references.sh <scale>`).
  Text's verdict per chunk: `Tests/Statventure.Tests/Ui/ChunkTextLcdReferenceTests.cs` (the `chunk-text-lcd`
  fixture, its own list `Reference/chunk-text-fixtures.json`, Chromium 152 at 1 and 1.65 in
  `Golden/ui-chunk-text-lcd@*.png`: `Tools/Scripts/make-scaled-paint-references.sh <scale> 1 chunk-text-fixtures.json`).
  A box in the top layer as the main frame composites it: `Tests/Statventure.Tests/Ui/TopLayerReferenceTests.cs`
  (`Reference/top-layer-fixtures.json`, a main-frame fixture; "The iframe and the main frame" above).
- **Debugging:** `COMPOSITING_CHUNKS=1 dotnet test … --filter "FullyQualifiedName~CompositingReference&DisplayName~shop"`
  lists each engine layer's first 40 chunks (owner, bounds, drawable, opaque rect, background colour,
  text flags, clip, effect). Blink sources for Chromium 152 are cached in
  `~/.cache/stat-fick-build/reference-src/chromium-152-source` (see the README there; fetch more with the googlesource `?format=TEXT` URL, tag 152.0.7977.89, and keep them in that folder).
- **Threads (2026-11-03):** the analysis pass isn't pure layout: underlines that skip ink load glyph outlines
  from FreeType (`GlyphOutlines`; of the captured screens only the map's, its underlined destinations), and
  the tests run it on many threads sharing fonts. A FreeType face takes one thread at a time, so everything
  that uses a face's FreeType state holds `FontFace.FreeTypeLock` (`FreeTypeThreadingTests`); before that,
  `map` failed now and then in a full run (a NullReferenceException reading an outline another thread's
  glyph load was replacing).

### Rules ported on 2026-10-25 (each one fixed screens)

- **Paint order:** flex and grid items paint atomically (`IsPaintedAtomically`, like inline blocks:
  all phases in the parent's foreground phase, in order-modified order) — `UiPainter.PaintsAtomically`.
  A stacked layer is painted as a **subsequence** that forces new chunks before and after when its
  border box state differs from the last chunk's, it has ≥ 2 descendant PaintLayers, its hit-test
  transparency differs from the current chunk's, or joining the last chunk would be sparse
  (> 10000·dpr² + both areas) — `PaintLayerPainter::ShouldCreateSubsequence`.
- **Display items:** a box decoration item's visual rect is the box's self ink overflow (border box +
  outer shadows' reach of 1.5 × blur + spread, + outline), not its drawings (unless its record is one plain fill of a
  rect: "Visual rects tightened to one plain fill", 2026-11-15); items that draw nothing
  aren't recorded. Opaque analysis (`CalculateRectKnownToBeOpaqueForRecord`): ≤ 8 ops counting saves
  and clips, a restore or rounded clip ends it, so **any outer box shadow makes the item non-opaque**
  (Blink draws shadows first inside save/clip/restore); results are clipped to the visual rect and the
  item's own clips. The background colour candidate is separate: first plain fill, ignoring the
  8-op limit (gradients aren't candidates).
- **Document background:** the base colour fills the pixel-snapped document rect (not the viewport),
  skipped when the root background is opaque.
- **Backdrop filters** are effect properties, not drawings (no chunk item).
- **Hit test data:** every visible box records its border box (snapped) with an opaqueness:
  transparent for pointer-events: none (still recorded), mixed with border radius, else opaque;
  cc's `UnionHitTestOpaqueness`. An inline SVG records its border box even when it takes input at its
  overflowing shapes.
- **Scrollers:** scroll node only for `NeedsScrollAndScrollTranslation` (content overflowing an
  auto/scroll axis by whole pixels, or scrolled, or overscroll-behavior not auto) — overflow: hidden
  boxes don't get one otherwise. Scroll node rects are whole pixels (contents size snapped half up).
  Scrollbars (non-overlay) record in the background phase before the scrolling background; an
  auto/scroll box records its scrolling-contents hit test (contents rect + borders) in its contents
  state, with the background when it goes there.
- **Paint offset translations** (`NeedsPaintOffsetTranslation`): boxes needing a scroll node, with
  scrollbars or a resizer, SVG roots, backdrop filters, effect will-change/animations get a translation
  node of their own; fixed-to-view boxes always do (FixedPosition reason only when the page
  overflows). This decides which clips limit a layer's bounds (VisibilityLimit needs the clip in the
  layer's own transform), e.g. backdrop-filter panels aren't clipped by an ancestor's overflow.
- **SVG roots:** contents in a replaced-content transform node, clipped to the content box unless
  overflow is visible. Replaced content is one display item in the box's contents state.
- **Effects:** `isolation: isolate` alone makes no effect node (only around blending descendants,
  opacity, blend, backdrop filter, mask — `NeedsEffectIgnoringClipPathAnd2DScale`).
- **Canvas:** a drawn `<canvas>` (the host gives it a surface texture) is a foreign layer (reason Canvas),
  as is a `<surface>` showing a 3D view (`UiHost.Views`, Docs/Renderer-3D.md, "3D views in the UI").

### Shop, finished (2026-10-25)

- **Capture setup:** the shop rolls its stock with `Math.random` as it opens, and the layer traces
  (`make-layer-references.sh`) are a separate run from the screen captures, so the trace showed other
  items than the captured markup (that was the "disabled buy button" difference). `game-capture.js`
  now seeds `Math.random` (mulberry32, seed 0x5eed) around `Shop.open`; all game references were
  captured again (only the shop changed; script `?v=` stamps and combat idle delays still differ
  between runs, harmlessly).
- **UA sheet (Blink svg.css):** `svg:not(:root), symbol, image, marker, pattern, foreignObject
  { overflow: hidden }` (clip at the content box, as overflow-clip-margin: content-box) and SVG
  elements' `transform-origin: 0 0` (`svg *`). This fixed `svg.sb-live`'s bounds. Blink's replaced
  elements never scroll, so an inline svg isn't a scroll container (`LayoutBox.IsScrollContainer`);
  flex and grid automatic minimum sizes now look at the axis's computed overflow value
  (`IsOverflowValueScrollableX/Y`: hidden, scroll, auto), as FlexLayoutAlgorithm::ShouldApplyAutoMinSize
  and CalculateIntrinsicMinimumContribution do.
- **SVG transforms from CSS (user decision 2026-10-25):** the capture's freeze sheet
  (`transform: none !important`) overrides the SVG `transform` attribute in Chromium (it's CSS
  transform's presentation attribute), so the weapon art's sword stood upright, overflowing its box,
  and the sparse merge rule split the svg's filter group into two layers. Ported: the attribute
  parsed as SVGTransformList::ParseInternal and mapped to CSS as SVGTransformList::CssValue
  (`Style/SvgTransformList.cs`, a presentational hint shared by attribute text so styles can still be
  shared; changes restyle the element); `transform-box`; SVG children painted, hit tested and
  measured with TransformHelper::ComputeTransform (reference box fill-box/stroke-box/view-box from
  0 0, zoomed reference box, unzoomed translation); CSS `matrix()` translations zoomed
  (TransformBuilder). Blink's SVG geometry: object bounding boxes (rect/ellipse geometry, tight path
  bounds = SkPath::computeTightBounds, containers' unions), ApproximateStrokeBoundingBox, and **each
  shape is a display item whose visual rect is its stroke box enclosed in whole user units**
  (SVGDrawingRecorder) — that is what gives Chromium's fractional layer quads. SVG elements' client
  rects are their object bounding boxes through their transforms (Element::ClientQuads).
- **Unnamed layers:** Chromium reports no debug name for the first layer of the weapon art's filter
  group (its first chunk's client recorded none); the test treats an empty Chromium name as unnamed.

### Known differences left (SVG)

- SVG children with running transform animations get composited transform nodes in Chromium
  (directly composited, own layers); the engine paints them inside their svg's layer. Transform,
  opacity and filter property nodes for SVG children aren't built (group opacity is applied per shape,
  filtered shapes aren't drawn). Opacity and colour come from attributes only (user decision: no full
  Blink SVG styling); since GM3 step 24 fill, stroke, their opacities, the stroke's width, dashes, caps and joins and
  the fill rule come from the cascade as Blink's (the user's Q93; "SVG paint from the cascade").
- A stroke-box reference box uses the approximate stroke box (Blink strokes the path for it); SVG
  text has no bounding box (it isn't drawn).
- Path antialiasing differs from Skia at edges (user decision 2026-10-25: keep the canvas's
  rasterizer); the `svg-transforms` paint fixture compares at tolerance 60 and checks geometry
  exactly through the element boxes at 1.65 and 1.98.

### Next

Compositing is done for every captured screen. Text pixels in composited layers are covered by
GamePaintTests (they pass with the per-chunk LCD verdicts). Nothing is left here; M5 is finished
(2026-10-30, 493 tests). Come back to this doc when a change moves layers or LCD verdicts
(`CompositingReferenceTests` fails) or when new screens are captured.

### The recapture (GM1 step 1b, 2026-11-14)

The 11 states were captured again from today's old game, with the layer traces at 1 and 1.65 (`Docs/Game/Foundation.md`,
"How it works", step 1b).
- *Before the step's layout rules,* `CompositingReferenceTests` failed for 20 states (every state but combat, at both
  scales), on the document's height alone (2231 px against 2780 at 1). That came from the equipment slots' layout (a
  zero percentage taken as `0px`).
- *Once that was ported,* every captured screen's layers and LCD verdicts match at 1 and 1.65. Nothing new in
  compositing came out from behind it.
- *The capture:* the scale-1 trace needs a 1440 × 950 output when cage runs it, since cage maximises the window.
