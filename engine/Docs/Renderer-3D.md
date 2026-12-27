# 3D renderer (M6)

The 3D renderer draws the game's Blender models (characters, enemies, items), the battle stage and
the map terrain in the game's ink style: cel shading in palette colours, ink lines, hatching in
shadow, glow, cast shadows drawn as ink, with particles for effects. Every 3D view, from a portrait
to the battle and the map, is a `surface` element in the UI.

## Decisions (user, 2026-10-30)

- **Reference for the look:** Blender renders of the same test models (EEVEE, cel shading in the
  game's palette, Freestyle ink lines, as in the lizardman test). The engine's renders are compared
  with them the way the UI is compared with Chromium: geometry, shading bands and colours closely,
  ink lines with a tolerance (Freestyle draws lines differently from a real-time renderer).
- **Ink lines** (outlines and inner edges): a fixed width on screen, times the display's pixel
  density, whatever the model's size or zoom.
- **Shadows:** real-time cast shadows on the battle stage and the map, drawn in the art style
  (shadowed areas take the darker palette tone and hatching).
- **Map camera:** orthographic, straight down, as the current map (zoom 1–10× of fit).
  *Note, 2026-12-22:* since port task 8 the old map zooms from the whole continent to 10× one region's fit; the range
  and its numbers: `Docs/Game/World.md`, "The old window, its camera and input".
- **Anti-aliasing:** MSAA 4×.
- **Target:** Vulkan 1.3 GPUs from about 2016 on (GTX 1050, RX 470, recent Intel integrated) at 60
  fps in 1080p.
- **Models:** glTF 2.0 binary (.glb) from Blender; M9 converts them into the packs.
- **glTF reader** (step 2): BRUTAL's glTF package (`Ahwoo.BRUTAL.Gltf`) parses the .glb container
  and its JSON; the engine decodes accessors (component types, strides, sparse) and builds the node
  hierarchy, materials and skins itself. M9's converter reuses it.
- **Cel shading** (step 3): the lizardman test's rule. Two tones: lit is the slot's colour; shadow
  is that colour mixed 42% toward the ink `#130e0b` (in sRGB, as the lizardman script mixed),
  unless the palette gives the slot its own shadow tone. The band edge is where a white diffuse
  surface lit by a sun of strength 3 falls below 0.3; EEVEE's diffuse is strength/π · N·L, so the
  edge is at N·L 0.314, 71.7° from the light. Engine defaults, settable per scene. Band edges are
  antialiased like Blender's render, over about a pixel from how fast the light changes on screen
  (not shaded per MSAA sample). *How it's applied, found by GM2's normals task (2026-11-22; Status):* only on a
  triangle the band can cross; one lit at its three corners is lit at every point, as each of Blender's samples on it
  is ("Cel shading, the band's ramp" below). *Changed by the user's Q90 (2026-12-04): the cel-shaded meshes are shaded
  at each MSAA sample, the band a hard step there as each of Blender's samples has it, where the device has sample-rate
  shading; once per pixel as before where it hasn't ("Cel shading at each sample" below).* *For new-style models (the
  anime look, GP-11; GM3-P14 and GM3-P15, 2026-12-04; GM3 step 6): each material its own lit and shadow tone (no mix
  toward the ink), its own band edge in each draw, a hard highlight following the view and a glow of its own ("New-style
  models, how they're drawn" below).*
- **Terrain** (step 8): per region a 16-bit height image and a cover image on one grid (each point's
  cover: a palette slot), made in Blender (first versions can be generated from today's field
  functions); the engine builds the ground in chunks with level of detail; trees, rocks and ruins are
  placed Blender models. Covers blend softly over three cells around a boundary, the boundary warped
  so it doesn't follow the grid. Water is shaded: a surface at the water level in its palette tones
  with the light band, broken by two sine wave trains (about 1.5 m and 0.6 m long, crossing,
  drifting) that tilt its normal by up to about 8°.
- **Particles** (step 8): flat camera-facing shapes drawn in the shader (disc, ring, spark stretched
  along its motion, puff with a soft edge, shard), in palette colours, optionally ink-outlined,
  glowing through the glow pass; size and opacity follow each particle's age (grow in, shrink and
  fade out), blended over the scene. Asked on 2026-10-31: motion computed from age (start, velocity,
  gravity, drag, spin; deterministic, rewindable, no collisions); sizes in world units; each
  effect sets its shapes' proportions (ring thickness, spark width and stretch, shard length and
  width, puff softness) and its ink line's width (pixels times the device scale, centred on the
  shape's edge as model lines are); growing in and shrinking/fading out eased (smoothstep); colour
  from a start to an end palette slot, mixed in sRGB evenly over the life; depth-tested against the
  scene, casting no shadows, not hatched; emitters: bursts, steady streams and trails (following a
  moving object), from a point, sphere or cone, each particle's speed, size, life and spin drawn
  from ranges with a fixed seed.
- **3D views in the UI** (step 9, asked 2026-10-31): every 3D view is a `surface` element (a replaced
  element the UI lays out, clips and layers like an image), the battle and the map included; each
  view has a background colour or none (transparent: edges, ink lines and the glow's halo blend over
  what's behind); a view renders only when its scene, camera or size changes or the game asks; and
  a view can say which model and part (and how deep) is under a point, for pointer events.
- **GPU skinning** (step 7): linear blend skinning (glTF's and Blender's default), 4 influences per
  vertex (JOINTS_0/WEIGHTS_0, Blender's export default), or 8 where the file has a second set (JOINTS_1/WEIGHTS_1; GM3
  step 18, 2026-12-17: a second `SkinVertex` buffer beside the first, `skin.comp`'s `eight`; a third set is left out;
  the long skirts of GM3's clothing need them, `Docs/Game/Arms.md`, "How it works", step 18, batches 2b and 2c). A posed
  mesh's normals are recomputed from the bent surface as Blender does (measured: its posed normals are the deformed
  mesh's own smooth normals, each vertex averaging its faces weighted by their corner angles, sharp edges kept); the
  bone matrices would turn them up to about 4° off at a bend. *As Blender does it, found by GM2's normals task
  (2026-11-22; Status):* Blender keeps a glTF file's normals as custom normals in each smooth fan's space and a pose
  turns them with that space; the smooth fan normals alone matched it on the step's test models, whose file normals are
  their triangles' own (the same at rest, a hair apart posed), not on models of quads triangulated at export, or split
  by material ("GPU skinning, how it's done").
- **Hatching** (step 6): in every shadow-tone area (a model's shadow side, cast shadows on
  scenery), as the lizardman hatched: lines 6 px apart, 1 px wide, at 72°, 35% toward the ink (the
  old game's battle sprites in a 1080p window), times the device scale. Screen-aligned and moving
  with its model (anchored to the model's origin on screen). A material with `hatch = 0` (glTF
  material extras) has none (the lizardman's crest and blade). *New-style models have none (GM3-P16): every new model's
  materials carry `hatch = 0`; scenery keeps it.*
- **Glow** (step 6), marked by the Blender shader: a Principled BSDF with emission is cel-shaded and
  glows in its emission colour (the lizardman's blade); an Emission shader alone is drawn flat in
  that colour and glows (its badge, emblem); a Background shader is drawn flat without glow (its
  pupils; KHR_materials_unlit). The look is the lizardman's halo (`compose.py`): the glowing parts in
  their colours blurred by 8 px with the alpha boosted 2.2×, a 2.5 px blur over it, all behind the
  whole model (around its outline, never over its own parts); sizes times the device scale. *For new-style models (the
  user's Q28, 2026-12-06; GM3-P60; GM3 step 6c): GM3 step 9's glow, screened over everything, the glowing part's own
  model and the lines included, held out only by what lies in front of it, its spread set per kind of view as the ink's
  widths ("New-style glow, how it's made" below); old-style models keep the lizardman's.*
- **Shadows** (step 5): everything casts shadows; only scenery (the battle stage, the map terrain
  and its features; the game marks scenery models) receives them. Characters, enemies and items keep
  the lizardman's shading, without shadows (not even their own). Edges are softened by the sun's
  size (Blender's sun angle: 3° by default, settable) as Blender renders it: across a shadow's
  fringe the two tones blend by the share of the sun that's visible (EEVEE thresholds each sample's
  hard shadow from one point of the sun, then averages them), sharp near the caster and softer
  further away; everything else stays two-tone. (First answered after a wrong description of mine,
  a crisp edge moved inward; asked again.) No ink
  outline on cast shadows. Shadow maps fitted to the visible area (orthographic views of bounded
  areas need no cascades): 16 maps of 1024², one per direction over the sun's disc as Blender renders
  a sized sun (it jitters 64), in one 4096² atlas, 64 MB. (First decided as one 2048² map; a single
  map can't tell "under" from "behind" for floating parts, so its fringes came out wrong.) *Changed for new-style models
  by the user's O2 (2026-12-04, "Yes, on every view"; GM3 step 6b): a new-style figure or item casts shadows on itself
  and on its group (hair on the neck, an arm on the body, a gem's setting on the blade), on every view, from one sharp
  map a view ("Own shadows, how they're made" below). Old-style figures (GM2's heroes, until their rework) keep receiving
  none (the user's Q26, 2026-12-06); a new-style item in an old-style hero's hand receives the shadows of every caster
  of the hero's group (Q27).*
- **Ink lines** (step 4): screen-space. After drawing, a pass finds edges per pixel from model and
  object IDs, depth and face normals, then draws each line centred on its edge at the set width,
  with soft edges and round ends; only visible lines (as Freestyle's visible-only linesets).
  - Outline per model: each model (a character with its gear, an item, a piece of scenery) gets the
    thick outline wherever it meets anything else. (The lizardman used Freestyle's external
    contour, which only met empty background because it was rendered alone.)
  - Inner lines, thin, the lizardman's set: silhouettes (one part over another), open mesh edges,
    creases where faces meet sharper than 120° (face normals more than 60° apart). No lines at
    colour boundaries.
  - Widths at device scale 1: outline 3.5 px, inner 2 px (the old game's battle sprites in a 1080p
    window), times the device scale. Ink `#130e0b`.
  - *New-style models (the user's O1, 2026-12-04; GM3-P17; GM3 step 6):* their lines in the view's new-style ink (the
    study's warm brown `#43282a` for every new-style model, the user's Q25 of 2026-12-06; the style's `newStyleInk`),
    also where two of their materials meet (Freestyle's
    material boundaries); an old-style model beside them keeps the view's ink and no such lines. The widths are each
    view's own (its style's), chosen when each kind of view is shown (portraits, battle, item pictures; the study's
    2.3 and 1.25 px in the reference scenes).
  - Parts without lines: a custom property on the Blender object, `ink = 0`, exported as glTF node
    extras (the lizardman kept them in a "nolines" collection).
  - Mesh feature edges (user decision during step 7): where a part lies on another (an armour plate
    on a body, a strap, a belt) the per-pixel tests see one continuous surface, but Freestyle inks
    the plate's own creases and open edges. So each mesh's feature edges are found at load and
    inked where they lie on the visible surface (intersections still get none).
- **Colours: palette slots** (step 2). Each Blender material names a slot (`metal.base`,
  `metal.trim`, `cloth`, `skin`, …); the engine fills the slots from a palette when it draws, so one
  sword model shows in every metal and one robe in every cloth, as the old game's palettes (metals
  with base/light/dark/trim/grip, cloths, skin per species) do. A material naming no slot in the
  palette (glows, fixed details) keeps its own base colour.

Already decided on 2026-10-16: characters, enemies and items are real-time 3D models with full
animation sets (animation itself is M7, `Docs/Animation.md`); battles keep the fixed orthographic side view on a 3D stage;
the map is 3D terrain seen from above.

## Method

As with the UI and Chromium:
1. **Reference first.** A test scene (models as .glb, camera, light, palette, line settings) is
   rendered by Blender 5.2 headless (`"$STATVENTURE_BLENDER" -b --factory-startup --python <absolute path>`,
   on the user's PC; since GM2 step 3a the pinned official 5.2.0 build in the build cache, GM2-P10: the
   references were made with the Flatpak's 5.2.0, which updated to 5.3 on 2026-11-14; scripts in
   `Tools/BlenderReference/`, a `Tools/Scripts/make-blender-references.sh` to run them). The renders and the .glb files are committed as references
   (`Tests/Statventure.Tests/Golden/r3d-*.png`, `Tests/Statventure.Tests/Data/Models/`), so the
   tests run anywhere (the cloud has no Blender).
2. **Port the rule.** The engine reproduces what Blender computes (projection, the diffuse term,
   the colour ramp's bands, Freestyle's line rules) rather than tuning numbers until an image
   matches.
3. **Test against the reference**, at a tolerance only where the two renderers sample differently
   (MSAA 4× edges against EEVEE's filtered samples, Freestyle's stroked lines).

Test scene values (palette entries, light, line widths) are test data, not the game's look; the
game's own palette, light setups, line widths and hatch pattern are asked of the user when they
come up.

## Conventions

- glTF's coordinates: right-handed, Y up, metres; Blender's glTF exporter converts from its Z-up.
- Vulkan clip space (Y down, depth 0..1); reversed Z (1 near, 0 far) with a float depth buffer for
  perspective precision.
- Vertex data pulled from buffers by device address, push constants for per-draw data (as the canvas
  does: `Shaders/Source/common.glsl`).
- Renders go to an MSAA 4× colour and depth target, resolved to a single-sample image the canvas
  can composite (3D views inside the UI) or the window shows.
- Colour targets are sRGB (`R8G8B8A8SRGB`): shaders output linear values, the hardware encodes them
  and averages MSAA samples in linear, as Blender's Standard view transform encodes its linear
  render. The renderer takes linear colours (`DrawItem.Color`, the background), as glTF's
  baseColorFactor is; palettes are written in sRGB hex and converted (`Colors.LinearFromHex`).
- Matrices are System.Numerics' (row vectors, `v * M`). Uploaded as they are, GLSL reads each row as
  a column, so the shaders multiply `M * v`. A System.Numerics row is therefore a column of the
  column-vector matrix, which is also glTF's storage order.
- **Front faces are counter-clockwise** (`VkFrontFace.CounterClockwise`), back faces culled. The
  projection's Y flip makes up point up in Vulkan's y-down framebuffer, so the picture is upright,
  not mirrored, and glTF's counter-clockwise triangles stay counter-clockwise on screen (Vulkan's
  "counter-clockwise" is as seen on screen). Clockwise culled the front faces: with flat colours a
  single box still looked right, only boxes cutting through each other showed it.
- **Mirrored nodes** (a model matrix with a negative determinant, e.g. Blender's scale −1) wind
  their triangles the other way, as glTF says; the renderer draws them with clockwise front faces.
- **Double-sided materials** (glTF's doubleSided, Blender's backface culling off, which is Blender's
  default) are drawn without culling. Their back faces' normals get flipped once shading uses them
  (step 3).
- **Skinned meshes are placed by their joints**: glTF ignores the transform of the node a skinned
  mesh hangs on. Each vertex goes through its joints' inverse bind matrix and joint transform, mixed
  by its weights. Until GPU skinning (step 7) `Model` does this once on the CPU, at rest.
- **Ink lines, how they're found** (`ink_edges.frag`, `ink_lines.frag`):
  - The 3D pass writes a surface record per sample next to the colour (`RenderTarget3D.Surface`,
    R32G32_UINT, MSAA 4×, `mesh_surface.glsl`): the model id (10 bits, per `DrawItem.Group`; ids
    repeat past 1023 models in a view), the part (8 bits, the node), the ink flag, the face normal
    in view space turned toward the viewer (octahedral, 6+6 bits; from the screen derivatives of the
    view position, so it's the triangle's own) and the view depth. And beside it the sample's sheet
    (`RenderTarget3D.Sheets`, R16_UINT, MSAA 4×; GM2's ink task): which piece of which mesh it shows, a
    16-bit hash (`mesh_types.glsl`, `sheetOf`) of the mesh drawn (the renderer numbers each mesh of each
    model on each node; its primitives share the number) and the triangle's island (`Model`'s
    `SurfaceIslands`: the mesh's primitives welded by position and joined by their triangles, a flat
    vertex attribute read in `mesh.vert`). A model joined from many pieces (GM2-P19) keeps them apart,
    and so do two meshes of one model whose nodes share a number (garments exported with one skeleton).
  - Pass 1 decides, for each pixel and its right and lower neighbours (sample 0 of each), whether
    their boundary carries a line: the nearer side owns it and needs ink; another model or the
    background on the other side: the outline; within a model, a break in the surface (neither
    side's depth, carried on from the pixel behind it or along its face plane, reaches the other's
    within two pixels' worth): an inner line; two parts meeting without a break: none (Freestyle
    draws no intersections, nor where two surfaces cross between the pixels, as water meets a bank,
    while both face the viewer, |N·V| > 0.2); within a part, face normals more than 180° minus the
    crease angle apart: an inner line, but only within one sheet (two pieces of a part meeting
    without a break are an intersection too: the hair's cap and the forehead, the jaw and the neck,
    a lock on the cap). Faces less than the crease angle apart with one nearly
    edge-on (|N·V| < 0.25) count as continuous (their planes predict nothing) unless their depths
    lie further apart than twice the depth a surface at that angle runs across a pixel (a pixel's
    width over |N·V|): a fold, as a hill's crest before the slope behind it. All eight samples of the two
    pixels then place the line: the samples on the first pixel's side, over 4, are where a straight
    edge crosses the middle of the two-pixel strip (a quarter-pixel step).
  - Pass 2 draws each line centred on those crossing points: coverage = clamp(half width − distance
    to the nearest point + 0.5), over a reach of half the widest line plus one pixel (7×7 at 3.5 px),
    blended over the resolved colour with straight alpha in linear.
  - Needs 4× MSAA R32G32_UINT colour attachments that can be sampled (checked: RADV, lavapipe;
    Vulkan 1.3 desktop GPUs have it).
- **Shadows, how they're made** (`Renderer3D.FitShadow`, `mesh_lighting.glsl`):
  - Draw items carry `CastsShadow` (models: all but the slots marked `CastsNoShadow`, "Glass" below) and `ReceivesShadows` (`Model.Draw(..., scenery)`).
  - The sun's view: orthographic along the light, fitted to the receivers the camera sees (the
    frustum between the nearest and farthest the scene reaches, in the light's view), widened by
    the largest shear, deep enough for every caster; reversed depth.
  - 16 maps, one per direction over the sun's disc (a Vogel spiral, even over its area), each the
    centre's view sheared by distance (x' = x + u·tan(angle/2)·distance), rendered into the tiles of
    a 4096² atlas (1024² each), casters both sides.
  - Each map draws only what can fall into it (GM5 step B2; `Renderer3D.CastsOf`, `Reaches`): a caster's bounds in the
    light's view, moved as that map's shear moves their nearest and farthest side, against the area the maps cover and a
    texel round it. The primitives of one mesh are one draw, as a shadow doesn't tell materials apart (in the own shadow map
    too). What it costs: "Skinned meshes and shadow maps, what they cost" below.
  - A receiver's visibility: in each map its place is its place in the centre's view moved by the
    direction's offset times its distance; the four texels about it are compared and blended
    bilinearly; the point is pushed out along its normal by 1.5 texels. The mean over 16 maps.
  - The tone: the light band gives lit or shadow (antialiased, as before), then blends toward the
    shadow tone by the hidden share of the sun (`mix(shadow, tone, visibility)`): what averaging
    EEVEE's per-sample two-tone results gives.
- **Hatching, how it's drawn** (`mesh_lighting.glsl`): the model's origin (`DrawItem.Anchor`) projected to
  pixels anchors lines across the screen at the hatch angle; the nearest line's share of the pixel
  is the exact box filter of a straight band (the pixel square projected across the lines is a
  trapezoid); the colour mixes toward the ink by hatch ink × line share × the pixel's shadow share
  (Blender mixes each sample in shadow on a line, and averages). Materials: `ModelMaterial.Hatch`
  from the `hatch` material extra (read from the glTF JSON: BRUTAL drops extras).
- **Glow, how it's drawn** (`Renderer3D.RenderGlow`): materials carry `Emission` (glTF emissive ×
  KHR_materials_emissive_strength) and `Unlit` (KHR_materials_unlit); `EmissionOnly` is no base
  colour with emission (an Emission shader). Draw items: unlit → flat, no glow; emission only →
  flat in the emission, glowing; otherwise cel and glowing when emissive (`DrawItem.Glow`). Passes,
  between the 3D pass and the ink lines, in images made when a view first glows:
  1. `glow.frag`: the glowing items alone (their own depth test), sRGB-encoded glow colours, and
     each pixel's model and view depth; then glowing particles (`particle_glow.frag`,
     `particle_owner.frag`: their shapes blended in, their owner id 1023 where they cover half a
     pixel);
  2. `glow_blur.frag`: Pillow's GaussianBlur (BoxBlur.c: an extended box of 2·whole + 1 pixels and
     one more at each end at the fractional weight, three passes per axis, edges repeated) of the
     premultiplied sources, at 8 px and 2.5 px times the device scale (`Renderer3D.BoxOf`);
  3. `glow_owner.frag`: the nearest glowing pixel's model and depth within the halo's reach;
  4. `glow_composite.frag`: compose.py's halo in sRGB (wide blur, straight colours, alpha × 2.2
     capped; the core over it), laid over the view by the share of the pixel's samples that are
     neither its model nor nearer than its glowing parts (over a transparent view, laid on as
     alpha_composite lays one image on another, adding its alpha); then copied back into
     `Resolved`.
- **New-style models, how they're drawn** (GM3 step 6; GM3-P14–GM3-P17, O1; `Palette`, `Model.Draw`, `DrawItem`,
  `mesh_lighting.glsl`, `feature.vert`, `ink_edges.frag`, `ink_lines.frag`; the look's source `Docs/Game/Style.md`):
  - A model is new-style when its palette is (`Palette.NewStyle`); a new-style palette's slot (`PaletteTone`) gives
    the lit and shadow tones and may give a band edge, a hard highlight (`Shine`: colour, roughness, threshold) and a
    glow (colour times strength, linear). `Model.Draw` makes its items `NewStyle` and `OwnShadows`, with the slot's
    `Band`, `Shine` and glow (the material's emission when the slot has none); the hatching stays the material's flag.
    An old-style palette (GM2's models) draws as before.
  - **Glass** (GM6 step C4, 2026-12-25): a slot marked `CastsNoShadow` (`PaletteTone`; off unless a palette says so, in either
    style) lets the sun through: its faces cast no shadow, on nothing, and still receive. Cel materials are opaque, so glass is a
    shell turned inward and culled from behind, of which the far side shows round what is inside. The mark stands on the tone, as
    `Band`, `Shine` and the glow do, not in the model's file: a flag in the glTF would need `model.material` version 2 and every
    pack made anew. Held to Blender by `new-style-glass` and `new-style-glass-ortho` and by `NewStyleTests`
    (`OnlyAMarkedSlotCastsNoShadow`, `WhatCastsNoShadowShadesNeitherTheGroundNorItself`).
  - **The band per draw:** each draw's `DrawData.Band` (the item's, else the view's band edge) is the edge the
    fragment's ramp and the corners' lit flags (`mesh.vert`, "Cel shading, the band's ramp") use.
  - **The hard highlight** (`shineLight`): what a white glossy surface of the slot's roughness reflects of the sun toward
    the viewer, as Blender's Glossy BSDF under a sun of strength S does: π · S/π · D · V · N·L, GGX's distribution D
    (α the roughness squared) and the height-correlated Smith visibility V, 0 where the sun or the viewer is behind the
    surface; the view direction the point's own in perspective, the camera's axis in an orthographic view. Past the
    slot's threshold (antialiased over the pixel as the band is: `fwidth`), the tone mixes toward the shine colour, by
    the lit share (no highlight in shadow, own shadows included). The harness builds the same formula in shader nodes
    rather than taking EEVEE's Glossy BSDF (GM3-P15: "New-style models in Blender" below).
  - **The ink:** a new-style draw sets bit 31 of its surface record (`SurfaceNewStyle`); the edge pass marks each edge it
    finds with the style of the nearer of its two surfaces (bit 16 of a neighbour's result, bits 21 and 22 of the pixel's
    record for the right and lower neighbour) and a feature edge's with its draw's (bit 23, from `feature.frag`);
    `ink_lines.frag` keeps the nearest outline and inner line apart by style and draws the line of the larger coverage in
    its ink, the view's (`CelStyle.Ink`) or the new-style one (`CelStyle.NewStyleInk`, the style record's `newStyleInk`,
    `render.style` v2; v1 reads with the study's `#43282a`).
  - **Lines where materials meet** (Freestyle's material boundaries): `Model.FeaturesOf` marks an edge between two faces
    of different materials (`Model.MaterialBoundary`, bit 31 of the edge's island); `feature.vert` draws such an edge
    of a new-style draw wherever it is visible (not by the crease test), its sheet the island's without the bit, at the
    inner width. An old-style draw's boundary edges are creases or nothing, as before.
- **Own shadows, how they're made** (GM3 step 6b, O2; `Renderer3D.FitOwnShadow`, `BlenderShadowRadius`,
  `mesh_lighting.glsl` `ownVisibility`):
  - One sharp map a view, from the sun's centre: `RenderTarget3D.OwnShadowMap`, 2048² D32 (16 MiB), made the first
    time something in the view receives its own shadows (an old-style view never makes it; `View3DMemoryTests`) and given
    back with the target. Orthographic along the light, fitted round every group with an item that receives its own
    shadows (`DrawItem.OwnShadows`; an item without a group a group of its own) with a texel's margin, deep enough for
    all of them, reversed depth; its casters every casting item of those groups (a figure with its armour and hair, a
    hero with the item in its hand). Drawn before the main pass. On a figure about 1.8 m across the light the texel is
    about 0.9 mm.
  - A receiver's lit share is multiplied by the sun's visibility from the map: the four texels about the point compared
    and blended bilinearly, the point first moved as EEVEE 5.2 moves it before its shadow lookup
    (`eevee_shadow_tracing.bsl.hh`, `shadow_eval`): out along the triangle's own normal (from the position's change
    across the pixel, on the shading normal's side) by (1.1618 sin θ + 0.195 + clamp(sin θ − cos θ, 0, 1)) r
    (`shadow_normal_offset`, and `shadow_pcf_offset`'s push with its filter radius 1), and toward the sun by the mean of
    that filter's cone, ⅔ min(tan θ, 1) r; θ the angle between the normal and the sun. r is Blender's shadow texel
    radius at the point, √2/8192 of its tile map's scale (`shadow_texel_radius_at_position`; `eevee_shadow.cc`'s
    clip-maps and cascades): in perspective twice the point's distance from the camera, at least
    2^(log₂(8192 × 0.00025) − 1) = 1.024 (the references' resolution limit, a quarter millimetre) and
    2^max(0, ⌊log₂ near⌋); in an orthographic view one scale, 2^⌈log₂ max(2d/16, the view's diagonal, ½) + ½⌉, d the
    stretch from the near plane to the far one across the sun's direction (`NewStyleTests`). Where the map's texel is the
    coarser (a figure seen close), r is 0.6 of it: the least that keeps a flat surface from shadowing itself among the
    four texels (0.48 is needed at worst, at θ 45° with the slope straight along a texel; a diagonal texel past that
    weighs about a hundredth), and no more, so a lock of hair still shadows the lock under it as Blender's finer map lets
    it.
  - Measured against Blender: a first version with a fixed offset (1.5 texels along the normal, as the scenery's) left
    every own shadow about a pixel larger near grazing light; EEVEE's rule ended that. With r at least a texel and a
    quarter, the close views of the fit woman lost the shadows thin locks cast on the hair under them (about 60 and 92
    pixels off on the geometry's edges, where M6 allows 15 strays); at 0.6, 8 and 2–3. The nine new-style scenes now
    (the same on the GPU and on lavapipe, within a pixel): at most 4 pixels inside surfaces off by more than 16 (of
    101,000–138,000), the shadows' difference left over 1.1–9.3 % (M6: 10 %; the most, 9.3 %, `new-style-beside-old`,
    whose own shadows are small; the blade's glow scene 7.2 %), at most 8 stray edge pixels (10–15 allowed).
    `NewStyleTests`' convex shapes, seen from afar and close (where the own map's texel is the coarser, so its 0.6 floor
    decides), show no pixel of a lit side shadowed by its own model; each of the offsets taken away, they do.
  - Old-style draws don't receive them (`OwnShadows` false), so GM2's look and references are unchanged (the user's Q26,
    2026-12-06: old-style figures as GM2 approved them, until their rework); an item drawn new-style in an old-style
    hero's hand receives the shadows of its whole group, the hero's body, garments and shield casting on it (the user's
    Q27, the rule of the new-style figures). The map holds every such group's casters, so new-style models near each
    other shadow each other as in Blender.
  - **Several palettes on one figure** (GM3 step 11; `Docs/Animation.md`, "Composite items"): an item, each of its
    parts and each garment draws in a palette of its own (each part's own material's and maker's tones,
    `Game/Statventure.Game/Figures/ItemPalettes.cs`), all with the actor as their owner, so one outline, one glow mask
    and one own-shadow group. `Scenes3D`' `new-style-two-metals` holds it to Blender: the fit woman in a stand-in steel
    breastplate with a glyph and a sword of a gold-alloy blade, an iron guard and an oak handle with two glyphs, each in
    its own colours, the glyphs glowing at 0.6 (the user's Q84), under M6's limits on the GPU and on lavapipe.
- **New-style glow, how it's made** (GM3 step 6c; GM3-P60, the user's Q28 of 2026-12-06; `Renderer3D.NewStyleGlowSource`,
  `NewStyleGlowScreen`, `glow_new_style.frag`, `glow_blur.frag`, `glow_screen.frag`): GM3 step 9's sheets laid their
  glow on by `compose.py` (the manager's, in the build cache's `claude-work/gm3/step9/`): Blender's render of the
  glowing parts alone (every material an emission of its glow, black where it has none: so a glowing part is held out
  only by what lies in front of it, its own model's other parts included) over black, blurred by Pillow's GaussianBlur
  at r and 0.3 r, the halo `wide × 1.1 × 0.8 + tight × 0.5 × 0.8` (each product rounded down, 8-bit), screened over the
  whole picture (`ImageChops.screen`), lines included. The engine does the same, in a view with a new-style item that
  glows (an old-style item's glow keeps the lizardman's rule, "Glow, how it's done" above; a view with both runs both):
  1. After the 3D pass (its colour and depth images free once resolved), every item drawn again at four samples with
     the 3D pass's culling, in its glow colour if it is new-style and glows, else black, with its own depth (stored
     again when particles follow, which test against it); resolved into the glow's composite image (linear, as
     Blender's film averages its samples).
  2. Blurred as compose.py: `glow_blur.frag`'s first pass (`encode`) takes each resolved pixel as compose.py's sRGB
     pixel over black (its colour sRGB-encoded, times its coverage); wide at the view's `CelStyle.NewStyleGlow` times
     the device scale (`render.style`'s `newStyleGlow`, field 16; a radius in pixels at scale 1), tight at 0.3 of it.
     The blur stays in floats: rounding the source and each pass to 8 bits, as the PNG and Pillow do, moved the halo by
     a hundredth of a level on average over the glow's scenes.
  3. After the ink lines, `glow_screen.frag` lays it on: the halo `⌊0.88 wide⌋ + ⌊0.4 tight⌋` in 8-bit levels, screened
     over the view in 8-bit sRGB as `ImageChops.screen` rounds it (255 − ⌊(255 − view)(255 − halo)/255⌋); over a
     transparent view the halo's strongest channel is its alpha. Then the particles, over everything.
  - Its spread is per kind of view as the ink's widths (GM3-P17), by one rule, the user's Q30 (2026-12-07): **4.7 times
    the view's outline** (`OutlineWidth`), the ratio of step 9's sheets' glow to their lines (their r, 0.45 % of the
    picture's larger side, over their outline of 2.3 × 0.62 px per 1000 of the picture's pixels a metre, measured over
    the renders at 2–7.5 times, about 4.7 in the middle). The reference scenes take the engine's default, 11 px (4.7
    times the study's 2.3 px outline); the game's look ("Ember, hearth") 14, 4.7 times its 3 px outline. A view that
    shows new-style items (steps 9, 13, 18) sets its `newStyleGlow` by the rule, not by eye.
  - Held to Blender by three scenes ("Reference harness"; `new-style-glow`, `-hidden`, `-ortho`) and by `NewStyleTests`:
    nothing farther from a glowing part than the wide blur's reach changes, an old-style glow and the particles behind
    a model among it; a new-style item takes no halo of the old rule beside an old-style glow; the halo lightens the
    lines; the spread is the style's times the device scale. What is left: over the halo the engine is half a level
    under Blender on average about the blade's thin rune strokes (1.5 levels off on average; the item's large gem 0.03
    and 0.3): Blender's film filter spreads a thin stroke's coverage wider than the four samples' box, and the sRGB
    encoding before the blur makes spread coverage the brighter. A difference of 8 bits in the screen, the products
    `point()` rounds down, was a level over the whole halo until the screen was done in 8-bit levels.
- **Feature edges, how they're drawn** (`Model.FeaturesOf`, `feature.vert/.frag`): at load a mesh's
  primitives are welded by position; every edge with one face (open) or more than two is kept, every
  edge between two faces keeps the cosine of their normals' angle (the crease test is the style's, at
  draw; crease status is taken at rest), and each edge the vertex opposite it in each of its two faces
  (the second one's looked up by position when that face lies in another primitive) and its island.
  Each frame (after skinning) every edge is a thin quad on screen when it is open, a crease or a
  silhouette (its two faces' normals, from the posed vertices in view space, one toward the viewer and
  one away: Freestyle's contour on a mesh, `use_smoothness` being off in the reference); a pixel within
  0.75 px of it records the nearest point (its offset), its view depth, the edge's sheet, ink flag,
  model and part, and whether it is a silhouette alone. The depth test keeps the nearest edge.
  `ink_edges.frag` keeps the point where its part has ink and nothing covers it: the covering surface,
  judged by the pixel's sample nearest the point when it is another sheet (else sample 0, as before), is
  its plane carried to the point (GM2's ink task, 2026-11-18; Status, "GM2's ink task"):
  - **another sheet** (another model, another mesh, the same mesh on another node, or another island
    of the edge's own mesh): hidden as Freestyle hides an edge under any other surface, however close:
    in front of the point by more than what its normal's precision leaves after carrying it that far
    (6 bits a coordinate, 3.8° at worst, measured over the octahedral code: the offset × 0.067 / |N·V|²
    pixels' worth of depth, never more than half a pixel's); a surface seen nearly edge-on
    (|N·V| ≤ 0.25) predicts nothing, and there two pixels' worth, as before;
  - **its own sheet**: as before, within half a pixel's worth of depth (its normal is coarse, and the
    face seen may be a neighbour of the edge's own); two pixels' worth where the surface is seen nearly
    edge-on;
  - **a silhouette alone** (neither open nor a crease) is dropped where another part of its model shows
    about the point (the pixel's four samples and its four neighbours): the per-pixel tests decide
    there, as M6's scenes were measured (Freestyle judges a long contour by its middle: the tube's
    contour running along the fin in `pose-side` comes out hidden whole, where the engine sees most
    of it).
  `ink_lines.frag` inks it as an inner line. **The one case it can't hide:** another surface seen nearly
  edge-on lying within about a pixel's depth of the edge (a steep slab 15 mm over a crease at 25 mm a
  pixel): its plane, carried even half a pixel, can be off by more than the gap (a coarse normal's slope
  over a grazing angle), and the surface record holds each triangle's depth at the pixel's centre only, so
  the old two pixels stand there. (Its own sheet keeps the old half pixel, so an edge under a fold of
  its own piece, the same island, within half a pixel is drawn too; neither case shows in the humanoid
  scenes.) Tried and left out (the measurement, Status): the exact planes of the edge's own two faces
  compared with the cover's at the pixel's centre (a plane carried a pixel off the edge put a cover
  "behind" it: a rod's contour under a sheet was drawn, and the figures came out farther from
  Freestyle than with the rule above).
- **GPU skinning, how it's done** (`Renderer3D.Skin`, `skin.comp`, `normals.comp`, `CornerFans`): `Model.Draw`
  takes a `ModelPose` (local transforms for some nodes) and gives each mesh a skin moves one
  `SkinJob` (its joint matrices: inverse bind matrix, then the joint's posed transform), shared by the items of all its
  primitives; each item has its own posed bounds for the shadow fit. Before any pass, skin.comp blends each vertex's
  four joint matrices (eight in a mesh where a primitive has a second set, JOINTS_1; one `SkinVertex` buffer more for
  the whole mesh, `SkinData.More`, in which the primitives of four have no weight, so they are posed to the bit as
  alone: `EightJointsTests`) into a per-frame device buffer (one per frame in flight, reset at the frame's first use),
  then normals.comp gives each vertex its normal as Blender's posed mesh has it; every pass draws from the posed buffer.
  **Once a mesh, once a frame** (GM5 step B2; until then once a primitive, and again in every view): a model's mesh keeps all
  its primitives in one vertex and one index buffer (`Mesh.CreateParts`; a primitive is a run of the indices,
  `Mesh.FirstIndex`), with one set of skinning data (`SkinData`), so one pair of dispatches poses them all; a job remembers
  the frame it was posed in, and another view that draws the same items in that frame draws the vertices the first posed.
  **The rule (Blender 5.2's, GM2's normals task, 2026-11-22):** the reference imports a model with Blender's glTF
  importer at its defaults (`io_scene_gltf2/blender/imp/mesh.py`): every glTF vertex stays a vertex of its own (no
  merging, so no fan crosses a primitive or a seam), a triangle is flat when each of its three normals · its face normal
  is above 0.9999999 (`set_poly_smoothing`, single precision), and the file's normals become custom normals
  (`normals_split_custom_set_from_vertices`). Blender's `mesh_normals.cc` (5.2.0, in the reference sources'
  `blender-mesh/`) keeps a custom normal per smooth fan: the corners about a vertex joined across edges that exactly two
  of its faces share with opposite winding, neither flat (`normals_calc_corners`, walked from the first unvisited corner
  forward by next edges, reversed, then back; a closed fan turned to start at its lowest corner); the fan's own normal
  (its faces' normals, Newell's, weighted by `safe_acos_approx` of their corner angles; a single corner's face normal);
  its space (`corner_fan_space_define`: that normal, the first corner's next edge as the reference, the last corner's
  previous edge as the other, the mean angle of the fan's edges to the normal, the angle between reference and other
  about it); and the file's normal as two angles in it, each a 16-bit fraction of the space's own
  (`corner_space_custom_normal_to_data`; none when within 1e-4 of the fan's normal). An armature moves the positions
  only (`MOD_armature.cc`, `armature_deform.cc`), and the corner normal is those two angles read back in the posed
  fan's space (`corner_space_custom_data_to_normal`; an invalid space, an edge within 0.8° of the normal, gives zero).
  So a vertex keeps the file's normal turned and stretched as its own fan's edges turn: across a primitive's border each
  side keeps the file's (whole-object) normal its own way, a lock of hair or a twisted quad keeps the quad's normal, not
  its triangles'. The engine: `CornerFans.Of` at load (each fan walked as Blender walks it, given a vertex of its own,
  a vertex whose corners fall into several fans split, as a flat triangle's corners are; the file's normal encoded at
  rest in Blender's axes and single precision), the fans' corners in Blender's order and the two angles with an open
  fan's flag in two buffers of the mesh's `SkinData`; normals.comp makes each posed fan's space and reads the angles back.
  Measured against Blender's evaluated meshes, corner by corner (the engine's posed normals read back,
  `Renderer3D.Posed`): the man geared at the swing's hit within 0.23° on his body, face and mail (mean 0.002°; main's
  rule before: mean 1.31°, 26,556 of 153,996 corners over 1°, up to 164°); the test model (`CornerNormalsTests`)
  within 0.0091°. What it can't match: where a model has a vertex pair a float's last digit apart joined by triangles of
  no area (every hair style with locks: 40 of the 171 committed models), both Blender's normals and the engine's are
  that rounding (a speck a pixel or two wide up close); and a face exported exactly flat whose importer's test falls on
  either side of 0.9999999 by the last digit (the importer first skins each vertex into its bind pose, which moves it
  by that much: the mail's rows, 12 of 13,344 corners, 4°).
- **Skinned meshes and shadow maps, what they cost** (GM5 step B2, 2026-12-23; counted by `FigureWorkTests`, which hold these
  numbers). The battle's figures: men and women in turn, each with a face, hair, a chain shirt, a sword and a shield (57,546
  triangles in the man's 23 primitives, 16 of them skinned, in 8 meshes, 5 of them skinned). A frame, before → after:

  | Figures | Skinning dispatches | Vertices skinned | Joint matrices uploaded | Draws in the 16 maps, on a plain ground | Triangles in them |
  | --- | --- | --- | --- | --- | --- |
  | 1 | 32 → 10 | 37,147 | 30 → 7.5 KiB | 432 → 192 | 0.93 M |
  | 4 | 132 → 40 | 149,960 | 124 → 30 KiB | 1,568 → 576 | 3.77 M |
  | 16 | 528 → 160 | 599,840 | 495 → 120 KiB | 6,080 → 2,112 | 15.06 M |
  | 16 at the battle level | 512 → 160 | 179,376 | 480 → 120 KiB | | |

  - The vertices skinned and the triangles are the same as before: nothing was skinned twice within one view (every pass
    already drew the posed buffer), only in many small dispatches. A second view of the same items in the same frame
    skinned them all again; now nothing. The posed vertices' memory is the same too but for rounding (32 bytes a vertex, for
    each frame in flight).
  - **What a map can leave out depends on the camera.** With all sixteen in view, nothing: they are all within the maps. In a
    view close on two of them, 30 % of the draws and 29 % of the triangles. In Ji'ruan's wood, 2 of the stage's 85 meshes
    (3.5 % of its triangles), as the maps cover all the ground the view sees. Bounds as tight as the posed vertices left out
    at most 2 % more, so the loose ones stay.
  - **Where the time goes:** a fit over GM2's times on the PC (sixteen figures on the stage 5.60 ms, at the battle level 2.59,
    without it 1.99 and 1.25, the stage alone 0.89) gives about 0.22 ms a million shadow triangles and next to nothing a draw. So
    fewer draws and dispatches save mostly the CPU's time (three Vulkan calls each), and the GPU's shadow time stays with the
    triangles: the battle level (29 % of them; GM5 step B3) is what brings it down. An estimate until it is measured.
  - **To measure on the PC:** `Tools/Scripts/figure-benchmark.sh` (Release, 1080p; nothing else on the GPU) times one, four and
    sixteen figures at both levels, alone, on a plain ground and in the wood, with the CPU's recording apart. For the times
    before, check out `458555d3` in a worktree of its own, copy `Tools/FigureBenchmark/`, the script and `Statventure.csproj`'s
    `InternalsVisibleTo` line for it there, and run it the same way.

- **Instances** (GM4 step B6; `Render3D/InstanceBatch.cs`, `Render3D/InstancedItems.cs`, `mesh_instances.glsl`): one thing at
  many places, each of its materials drawn in one call however many places there are.
  - **To draw them:** `InstanceBatch.Create(device, placements)` once, then `model.Draw(items, batch, palettes, ...)` with each
    frame's items. A `Placement` is a place, a turn about the upright axis, a size (one on every axis), a tone and a rank.
    A draw item with `Instances` has its mesh at `Model` first (the node's own matrix), then at each placement. The CPU works
    out size times cosine and sine once, as `Matrix4x4` does, so an instance's corners lie where a model of its own has them,
    to the last bit.
  - **Tones:** `palettes` are the looks an instance's `Tone` counts to, round past the last; each draw carries a table of its
    lit and shadow tones (`DrawItem.Tones`). What else a palette says (band edge, highlight, glow, style) is one for the whole
    draw, the first palette's.
  - **Thinned out:** `shown` is the share drawn, the lowest `Rank` first, so the same ones stay. With a `fade` above 0 an
    instance grows from nothing to its size while the share passes over its rank, that share of the ranks wide, and nothing
    pops in. (Blended or dithered in, every sample it had would get an ink line of its own.)
  - **To the ink a batch is one model:** one model id a draw (a view has 1,022), so an instance has the thick line against
    everything else and the thin one where it stands clearly before its neighbour. Each is a sheet of its own (numbered past
    the items'), so where two touch at one depth there is no line. `View3D.Pick` finds the draw's owner, not the instance.
  - **In every pass:** the sun's maps, the own shadow map, the shading (once a pixel or at each sample), both glows and the
    feature edges have a pipeline with `mesh_instanced.vert` or `feature_instanced.vert` beside the plain one. Both kinds share
    their text (`mesh_vertex.glsl` and the like; `INSTANCED` tells them apart), and the plain stages' SPIR-V stayed what it was,
    byte for byte. Terrain and water shading have none (`NotSupportedException`).
  - **The picture is the separate models'** (`InstanceTests`: the picture, the ink's records and its edges, 60 to 10,500
    instances). What can tell: separate models have a box each, a batch one round all of it, so the shadow maps lie a little
    otherwise where nothing larger stands round them; at the very same depth the one drawn first stays; and a separate model's
    normals go through its matrix's inverse, which rounds otherwise (one pixel by one level among 10,500 on lavapipe).
- **What a view leaves out** (GM4 step B6; `Render3D/Culling.cs`, `Renderer3D.SeenItems`). No picture tells
  (`ViewCullingTests`, against `EverythingInView` and `EveryCasterInEveryMap`, which only tests set).
  - **An item** is drawn in the shading, the glows and the feature edges only if its bounds (the posed ones where it has them)
    reach into the camera's volume: 4 pixels past the picture's edges, as a line is wider than its mesh, and a thousandth of
    the depth buffer's range before and behind. Model ids, sheets, the shadow maps' fit and whether there is ink or glow at
    all still go over every item.
  - **Instances** go by the bucket, a square of the ground that holds about 32 of them (`bucketSize` sets it), with a box round
    its instances' own. Each pass has a list of the instances it draws, the same for all materials of a mesh, and stays one
    draw a material however many buckets there are. The list takes the buckets in turn, one instance of each: which of two
    comes first doesn't depend on what else is seen, and it is faster (below).
  - **The sun's maps** take what can fall into them, seen by the camera or not. The buckets that reach all 16 are one list for
    all; those at the maps' rim have a list for each map.
  - **A mesh the vertex shader displaces** (a ground that reads its heights) needs bounds that hold the displaced one,
    `DrawItem.PosedBounds`: the view, the maps' fit and their casters all go by them.
- **Instances, what they cost** (GM4 step B6, 2026-12-24, on the PC's RX 9070 XT with other work beside it;
  `Tools/Scripts/instance-benchmark.sh`): a wood of 16,000 trees all in view, two materials each, the default ink. The median of
  7 rounds of 40 frames in milliseconds, the GPU's by its own timestamps:

  | In the view | 1400 × 800 | 2310 × 1320 (a display scale of 1.65) |
  | --- | --- | --- |
  | The ground alone | 0.50 | 1.56 |
  | Trees of 60 triangles, no shadows | 1.73 | 4.13 |
  | The same with shadows (15.4 M triangles in the 16 maps) | 4.25 | 6.75 |
  | Trees of 150 triangles, no shadows | 2.19 | 4.82 |
  | The same with shadows (38.4 M) | 9.27 | 11.97 |

  - The CPU's recording takes 0.1 ms (0.2 on a busier day), whatever the size of a tree: 3 draws in the view, 16 in the maps.
  - The shadows cost the same at either size: about 0.18 ms a million triangles.
  - **The order in a list matters:** the buckets one after another, the 60-triangle trees' shadows took 5.1 ms (now 2.6) and the
    150-triangle ones' 11.5 (now 7.2) at the larger size. With one instance of each bucket in turn, neighbours in the list lie
    far apart in the picture. That the GPU's rasterizers then share the work evenly is the likely reason, not a measured one.
  - **Buckets:** a quarter of that view with 1, 4, 16, 32, 64, 256 trees a bucket and all in one: 5.90, 4.76, 4.50, 4.53, 4.41,
    4.46 and 4.74 ms, the CPU 0.25, 0.14, 0.09, 0.08, 0.08, 0.07 and 0.09. From 16 to 256 it makes no difference worth naming;
    32 leaves out the most of those.

- **Cel shading, the band's ramp** (`mesh_lighting.glsl`: `celTone`, `litThroughout`; GM2's normals task): the ramp
  (the lit share = how far the light is past the band edge over its change across the pixel, `fwidth`) stands for
  Blender's filtered samples where the band crosses the pixel. A triangle whose three corners are all past the band edge
  is past it at every point (its normal anywhere is its corners' mixed and normalized, so N·L never falls below the
  least of theirs), and every sample Blender takes on it is lit: such a triangle is lit, whatever the ramp reads. It
  matters where the light changes fast across a pixel on a triangle that doesn't reach the band, a surface seen nearly
  edge-on: the sides of hair locks where two lie together drew faint seams 3 to 28 levels dark (GM2-P35). Each corner
  says whether it is lit (mesh.vert's `vLit`, a pair: seen from in front and from behind, the normal flipped as the
  fragment's is on a back face; a corner without a normal is not), interpolated as the normal is (centroid): 1 over a
  triangle whose corners all are, under 1 on any other except within a thousandth of the edge facing its unlit corner,
  where that corner weighs under a thousandth and the light is the lit corners' within as much; `litThroughout` reads it
  at 0.999 (above what interpolating ones in single precision leaves). No device feature. Models and terrain, not water
  (its normal is tilted per pixel).
- **Cel shading at each sample** (the user's Q90 and the manager's GM2-P52, 2026-12-04; `mesh_cel.frag`,
  `mesh_lighting.glsl`'s `celToneAtSample`, `Renderer3D.CelShading`, `GraphicsPipelineDesc.SampleShading`,
  `GpuDevice.SupportsSampleRateShading`): *why:* a pixel can hold two surfaces whose light at the pixel's centre differs.
  Shaded once per pixel, each surface's fragment took the band's ramp at the pixel's centre on its own triangle, and the
  ramp gave a sample on the far surface the light of a point it doesn't show: down the lizardman's legs in the carousel
  and the maker, where the forward leg's inner side, seen nearly edge-on, covers three of a pixel's four samples and the
  back leg's front the fourth, the back leg's light at the centre was right at the band edge (N·L about 0.38 against the
  edge's 0.377), so the visible sample took about half the shadow: a column of pixels 3–17 levels dark that Blender,
  which shades each sample where it lies, doesn't draw (Q83's finding; `Docs/Game/Hero.md`, "How it works", "Q90 and
  Q82"). *How:* the cel meshes' pipelines run the fragment shader at each sample the triangle covers (sample-rate
  shading, `minSampleShading` 1), the inputs declared `sample` (the normal, the world position, the corners' lit flags),
  and the band a hard step at the sample (lit or not, as each of Blender's samples is before its filter); the resolve
  averages the four, the shadow lookup is the sample's own, the `litThroughout` guard stays. Two things read the pixel's
  centre so they stay as they were: the surface record for the ink (`surfaceRecord(interpolateAtOffset(vView, 0))`, the
  same in every sample: every ink comparison the same bytes, `CelPerSampleTests.TheInkIsTheSameAtEachSample`) and the
  hatching (`hatchLine` from `floor(FragCoord) + 0.5`: a per-sample invocation's `FragCoord` is its sample's, which moved
  the hatch line's exact box filter by up to 3/8 of a pixel and blurred it: the rise found on M6's edges by the
  prototype, every hatched scene's edges' mean up to 0.24 farther from Blender, gone; `TheHatchingIsTheSameAtEachSample`).
  *The fallback:* a device without `sampleRateShading` (the feature enabled only where it is) runs
  `mesh_cel_pixel.frag`, the shader as it was, once per pixel (`celTone`, the band's ramp), chosen at startup by
  `Renderer3D.CelShading`; a pipeline asking for sample shading of a device without it is refused. The tests run a
  second device as one without it (`GpuFixture.PixelRateDevice`, `GpuDeviceOptions.SampleRateShading = false`): its
  pictures pass M6's limits (`TheFallbackDrawsWhatBlenderDrew`) and keep the line (`BandLineTests`). The PC's RX 9070
  (RADV) and lavapipe both have the feature; the Windows PC's GPU is the Windows check's item 6. *Terrain and water stay
  once per pixel* (`terrain.frag`, `water.frag`, `celTone`), on every device: the cost measured was the meshes' alone, no
  line of this kind has been seen on ground or water, and the old ramp is nearer Blender's filter on a broad band edge
  (a ramp over a pixel against four samples' five levels); a known difference, worth changing if a line of this kind
  appears on terrain. *What moved:* every cel comparison against Blender nearer it or the same (GPU / lavapipe: M6's 29
  of 39 nearer, none farther; the figures' 133 and the carousel's 10 all nearer, their edges' means down 0.10–0.42; the
  emblems' and the live emblems' all nearer; the inside pixels off by more than 2 over all samples 210 → 13 on the
  figures, 72 → 0 on the carousel, 747 → 1 on the live emblems), band edges a fraction of a pixel crisper, the edge pixels
  past their contrast up a little on the emblems (307 → 345); no ink comparison moved; changed pixels where Blender's 3 × 3
  is one colour: 1,577 of 406,874 changed, 1,563 of them nearer Blender. *The cost* (2026-12-04, the final code; each
  frame submitted and waited for, as the engine has no GPU timer: the mean of 20 frames after 10, the median of 7 runs,
  on lavapipe of 3 frames after 2 and 3 runs; Release, headless, under the shared lock; once per pixel on the tests'
  second device, the fallback, the shading as before Q90, against at each sample, two rounds each, the medians' range;
  `claude-work/gm2/races-repo/q90/cost/`):

  | View | Size | PC's GPU (RX 9070 XT): once per pixel → at each sample | lavapipe |
  | --- | --- | --- | --- |
  | Ji'ruan's stage, full window at 1.65, 1.4 s | 2376 × 1568 | 5.94–6.20 → 7.81–7.83 ms (+29 %) | 616–619 → 756–759 ms (+23 %) |
  | the same, 7.0 s | | 3.63–3.76 → 4.42–4.47 ms (+20 %) | 622–625 → 759–760 ms (+22 %) |
  | the same, 3.4 s | | 4.76–5.42 → 5.12–5.23 ms (its runs spread 4.1–6.6 ms) | 628–629 → 765–766 ms (+22 %) |
  | the maker's figure at 1.65 | 542 × 886 | 0.316–0.320 → 0.409–0.412 ms (+29 %) | 28.9–29.8 → 43.4–43.6 ms (+48 %) |
  | the carousel's human at 1.65 | 460 × 674 | 0.258–0.261 → 0.315–0.319 ms (+22 %) | 30.8–33.2 → 48.4–48.7 ms (+52 %) |
  | the carousel's lizardman at 1.65 | 460 × 674 | 0.233–0.235 → 0.281–0.282 ms (+20 %) | 19.1–21.4 → 29.1–29.5 ms (+45 %) |
  | the sheet's man at 1.65 | 509 × 724 | 0.284 → 0.365–0.376 ms (+30 %) | 27.6–31.4 → 41.2–41.5 ms (+40 %) |

  On the GPU 20–30 % on a cel view's frame (the prototype's 20–35 %, as the user was told with Q90). The full suite on
  lavapipe (the cloud's) 898 s against 815 s before, about 35 s of it the new tests (`Docs/Game/Hero.md`, "How it
  works", "Q90 and Q82", Runs).
- **Terrain, how it's drawn** (`Terrain`, `terrain.frag`, `water.frag`): `TerrainData.Load` reads a
  JSON (grid width and depth in points, cell size, the 16-bit height image mapped onto heightMin to
  heightMax, the cover image with each point's cover as an index into `covers`, palette slots, and
  the water level). The ground is cut into chunks of 32 cells, each built at strides 1, 2, 4 and 8,
  every cell split along the reference's diagonal, smooth normals weighted by corner angles
  (Blender's). Along its borders a chunk keeps every grid point at every stride (a border cell is a
  fan about a point inside it), so neighbouring chunks share their border vertices whatever their
  strides: no cracks, and no vertex on another's edge (such T-junctions left single-pixel gaps
  where rasterization rounds). Each frame a chunk takes the coarsest stride whose cells are still
  about 2 pixels on screen. One model (scenery: casts and receives shadows, hatched, inked): the
  ground as part 1, the water as part 2 (casting no shadow). terrain.frag finds the pixel's place on
  the grid, warps it by a fixed sum of sines (0.45 · (sin(0.93 y + 1.3) + 0.5 sin(0.37 (x + y) +
  0.4)) across, 0.45 · (sin(0.81 x + 2.1) + 0.5 sin(0.41 (x − y) + 1.7)) along), weighs the 4×4 grid
  points about it by a separable tent of radius 1.5 cells and mixes their covers' tones (lit and
  shadow from the palette), then shades through the toon chain (`celTone` in mesh_lighting.glsl,
  shared with mesh_cel.frag and water.frag). The water is a quad at its level over the whole grid;
  water.frag tilts its normal by the gradient of two sine trains at the scene's time
  (`Renderer3D.Render(..., time)`): 1.5 m long, toward (cos 20°, sin 20°), slope 0.08, 0.3 m/s;
  0.6 m long, toward (cos 115°, sin 115°), slope 0.06, 0.18 m/s; in the palette's `water` tones.
  The map is open at its edge: seen from beside it, the water shows under the land (the map camera
  never looks there).
- **Particles, how they're drawn** (`Particles.cs`, `particle*.vert/.frag`): an effect
  (`ParticleEffect`) gives the shape and its proportions (`ParticleShape.Disc`, `Ring(thickness)`,
  `Spark(width, stretch)`, `Puff(softness)`, `Shard(width)`), start and end palette slots, opacity,
  ink line width, glow, and the ranges of life, size, speed, angle and spin, gravity, drag, the
  grow-in and fade-out shares and, for trails, the share of the emitter's velocity carried. An
  emitter (`ParticleEmitter`) releases a burst and/or a stream from its path (a fixed point or a
  moving object's place over time), each particle numbered, born at the burst or at n / rate, its
  draws from SplitMix64 over (seed, number, channel); spawns: a point (every direction), a ball
  (positions even through it, outward) or a cone (directions even over its cap). At time t each live
  particle is computed from its age: under gravity g and drag k, v = g/k + (v₀ − g/k)·e^(−kt) and
  x = x₀ + g/k·t + (v₀ − g/k)(1 − e^(−kt))/k (without drag, x₀ + v₀t + gt²/2); size times
  smoothstep growing in and 1 − smoothstep fading out, opacity times the latter; colour mixed in
  sRGB by age. `ParticleQuad.Of` makes each a quad in the view plane (the camera's right and up,
  turned by its angle; a spark's along its motion across the view, as long as its size plus the
  distance it moves in its stretch time) with a pixel's width at its depth and its shape's measures
  in metres. The renderer sorts them far to near and, after the ink lines, draws them into a
  multisampled layer (16-bit float, premultiplied) against the scene's depth (tested, not written),
  resolves it and lays it over the view (premultiplied blending, in linear): particles hide lines
  behind them. particle.frag takes the shape's signed distance from its edge (exact for circle,
  ring, capsule and rhombus), its coverage as a pixel-wide ramp, a puff's fade (smoothstep over its
  outer part), the ink line within half its width of the edge (the lines' coverage rule), ink over
  colour, both times the opacity. Glowing particles join the glow's source (their shape in their
  colour, sRGB-encoded, premultiplied, far to near) and own the halo (model id 1023, their depth)
  where they cover half a pixel; they hold no halo back themselves, as their layer goes on top.
- **Effects as data and emitters on nodes** (M10 step 5; `Docs/Scene.md`, "How it works", step 5, S5-1,
  S5-3): an effect and its parts are records (`particle.effect`, `particle.range`, the unions
  `particle.shape` and `particle.spawn`; float32, the fields and defaults above), in `models.pak` at
  `models/effects/<name>` (Q25), read with `ParticleEffect.Load(files, path)`, which refuses one that
  breaks its rules (`ParticleEffect.Problem`: finite numbers, ranges in order, life, size and speed not
  negative, shares 0–1, proportions in (0, 1], a cone's axis not zero and its half angle 0–180°). An
  emitter's place is either M6's `Path` (its spawn in world space) or a `Frame`, its world matrix at a
  time: a particle born then starts at its spawn offset through the matrix and goes along its direction
  through the matrix's 3×3, normalized, as Blender places a particle from its emitter object
  (`psys_get_birth_coords`), and moves in world space after. On a scene node (`Scene.SceneEmitter`) the
  frame is the node's world recorded each frame, interpolated between frames, a stretch jumped over
  taking the world after the jump; the scene gives the view its emitters' particles.
- **3D views in the UI, how they're shown** (`View3D`, `UI.SurfaceViews`, `view_picture.frag`): a
  view holds a scene (items, particles, camera, background or none, sun, style, time) and its own
  `RenderTarget3D`; `UiHost.Views` (a `SurfaceViews`) shows views in `surface` elements, the UI's
  replaced element for engine pictures (natural size 300×150 like a canvas, laid out and styled by
  CSS, painted as its own layer over its content box). Each frame, before the UI paints, every shown
  view whose element is laid out updates at its content box's size in device pixels and the
  document's zoom (so ink lines keep their width on screen): it renders only if one of its
  properties was set, its camera's settings differ from its last picture's, its size or scale
  changed, or it was invalidated. A render ends with view_picture.frag turning the resolved
  picture (premultiplied linear light) into what the canvas takes as an image: straight colours,
  sRGB-encoded, 8-bit (an opaque view's bytes unchanged), so a transparent view's edges blend over
  the UI as an image's do. A transparent view clears to nothing; ink lines and particles blend in
  premultiplied, and the glow's halo is laid on as compose.py's alpha_composite lays one image on
  another (straight colours in sRGB, adding its alpha). Picking: the main pass resolves sample 0 of
  the surface records into `RenderTarget3D.Records`, which is copied into one of two CPU-readable
  buffers per render (so the last submitted copy stays readable); `View3D.Pick` reads the model id,
  part and depth at a pixel (waiting for that frame if need be) and gives back what the id stood for
  (`Renderer3D.Render` returns it: an item's group, which `Model.Draw` and `Terrain.Draw` take as
  their owner, or the item); `SurfaceViews.Pick` maps a viewport point through the element's CSS
  transforms into its picture.
  Since GM6-115 a picture in a `surface` can say that its colours are premultiplied (`ISurfacePicture.Premultiplied`: it may
  add light) and that it is part of the ground it lies on (`PartOfGround`: no layer of its own, the text over it keeps its
  smoothing); both are no for views and stills, which are painted as before.
- **A view's memory** (GM2-P33, 2026-11-20, GM2 step 11; `View3DMemoryTests`): a view's `RenderTarget3D` makes the sun's
  4096² shadow atlas (64 MiB) only at its first shadow pass (`ShadowMap` on first use, `HasShadowMap`), so a view with
  nothing that receives shadows (a figure alone: the game's portraits and the carousel's emblem) never makes it; its
  `Renderer3D` is disposable and gives back its skinning arenas (device memory for the posed vertices of the frames in
  flight), and `View3D.Dispose` disposes it with the target, the picture and the records' copies (before, every view let go
  kept its arenas: about 3.7 MiB for a humanoid figure). Every user of a `Renderer3D` of its own disposes it.
- **Still pictures** (GM3 step 14; GM3-P19; `Render3D/StillPictures.cs`, `ISurfacePicture`, `View3D.RenderInto`,
  `UI.SurfaceViews.InView`; `Docs/Game/Arms.md`, "How it works", step 14): a `surface` shows any `ISurfacePicture` (a
  bindless texture, updated each frame with its content box's device size, the zoom and whether it is in view); a
  `View3D` is one and is updated as before, in view or not. `SurfaceViews.InView` is the content box (its relative and
  sticky offsets) carried up its containers, clipped at each scroll container's padding box in its scrolled frame, less
  the page's scroll, through the element's CSS transforms, against the viewport; an invisible or empty box is out.
  `StillPictures` draws many small pictures with one `Renderer3D`: a scene is asked for (a `View3D`, made only when it
  is to be drawn) and drawn by `View3D.RenderInto`, the same render and picture pass a view's own update makes, into a
  picture of its own, so a still is its view's picture pixel for pixel (`AStillIsItsViewsPicture`), then the scene is
  disposed. Rules: a still is drawn only when its surface is in view, at most `PerFrame` a frame (6: the budget,
  measured below), once per key, size and scale (a surface at another size or zoom is another picture); a scene that
  can't be made is asked once and its box stays empty; the pictures are kept up to `Bound` bytes (8 MiB, 4 bytes a
  pixel), the least recently seen in view going first and never one seen this frame; the targets are one per size, at
  most `MaxTargets` (4), the least recently used going, and share one own shadow map (`RenderTarget3D(device, width,
  height, sharedOwnShadowMap)`: made by the first that draws own shadows, not disposed with a target); when the last
  `StillPicture` is let go every picture, target, the map and the renderer's arenas are given back. A `StillPicture` let
  go shows nothing from then, so a reused surface never shows the item it showed before. Measured on the PC's GPU (RX
  9070 XT) and on lavapipe, the game's stand-ins in the item pictures' look at a row's 106 device pixels (64 px at 1.65;
  `ItemPictureCost`, `STATVENTURE_ITEM_PICTURE_COST`): a still 0.16–0.56 ms on the GPU (the sword's 0.42–0.56, the
  breastplate's 0.16–0.51), 2.5–10.5 ms on lavapipe (the shield's the most); six in a frame at most 2.7 ms on the GPU (a
  sixth of a frame at 60 Hz, room for a device four times slower), 15–53 ms on lavapipe; a frame of drawn stills 0.04 ms
  (nothing drawn again). Memory: the first still 18.6 MiB on the GPU, 18.0 on lavapipe (the renderer, its target and the
  16 MiB own shadow map), each still more 64 KiB on the GPU (43.9 KiB of picture at 106²), 47 KiB on lavapipe; so the 8
  MiB bound holds about 180 stills at 1.65 and 500 at 1. The game's first window shows about 5 rows (all in the first
  frame), 2560 × 1440 about 10 (two frames), 3840 × 2160 about 20 (four).
- Cameras keep the vertical extent fixed and widen with the aspect ratio (a Blender camera with
  sensor fit vertical): perspective by a vertical field of view, orthographic by the height of the
  world in view (Blender's orthographic scale). `Camera.View` is `Matrix4x4.CreateLookAt`.
- **Cameras and the sun from glTF** (M10 step 3, `Docs/Scene.md`, "How it works", step 3): a model's
  cameras (`ModelCamera`: perspective by glTF's yfov, which Blender's exporter writes as the vertical
  angle of a camera with sensor fit Vertical; orthographic by twice its ymag, which the stage export
  writes from the camera's scale; near and far) and its one sun (`ModelLight`: a white directional
  `KHR_lights_punctual` light, its strength Blender's in the raw lighting units, its angle in degrees
  from its extras) hang on nodes. A scene's `SceneCamera` sets the view's camera from its node's world
  (the origin, one unit down −Z as the target, +Y up), a `SceneSun` the view's sun (toward it: the
  node's +Z), as glTF places cameras and lights; the exporter turns them Rx(−90°) after the Blender
  object's world so these are the Blender camera's and light's own axes. Checked against Blender: the
  camera's place, field of view and projection at two aspects and the sun's direction on a stage's
  frames (`Golden/stage-dolly.json`), and a render through them (`scene-dolly`).

## The shaders' build

(GM2-P51, the manager's, 2026-12-03; `Docs/Game/Hero.md`, "How it works", "The shaders' build". The engine's shaders,
the canvas's and the 3D renderer's alike.)

- **Every build of the engine compiles its shaders before it embeds them.** The sources are
  `Engine/Statventure/Shaders/Source/` (`*.vert`, `*.frag`, `*.comp` are stages, `*.glsl` includes); the SPIR-V goes to
  `Shaders/Bin/<stage>.spv` (git-ignored) with `Shaders/Bin/manifest.txt`, and the engine embeds both
  (`Statventure.Shaders.<stage>.spv`, read by `ShaderLibrary`; `Statventure.Shaders.manifest.txt`). The engine's project
  (`Statventure.csproj`) references `Tools/ShaderCompiler` for the build's order only (`ReferenceOutputAssembly` and
  `Private` false: nothing of the compiler is referenced, copied or published, and ShaderC's package doesn't flow to the
  engine or its programs; built in the engine's configuration and for no runtime, `GlobalPropertiesToRemove`, so it runs
  on the machine that builds even in a publish for Windows), and its target `CompileShaders`, the first of
  `PrepareResources`' steps, runs it (`dotnet <its dll> Shaders/Source Shaders/Bin`, the dotnet that runs the build)
  and then takes `Shaders/Bin`'s files as embedded resources: so `dotnet build`, `dotnet test` (filtered or not), the
  scripts, a publish and an IDE's build all embed the sources' shaders, a clean clone included (no `Shaders/Bin` yet),
  with no step before. A solution build compiles them once (the engine is one project instance).
- **What is compiled, by content** (`Tools/ShaderCompiler/ShaderBuild.cs`): the manifest pairs each binary's SHA-256
  with its source's, under the includes' hashes and the compiler's settings (`shaderc <BRUTAL.ShaderC's version>
  Vulkan_1_3 Performance`). A stage is compiled again when its binary is missing or isn't the one recorded, or its
  source, any include or the settings differ; a binary with no stage is removed. File times don't count: a checkout or a
  copy can leave a binary newer than a source it doesn't belong to (the trap of 2026-12-02 and 03: a worktree's older
  `Shaders/Bin` ran with the posed normals' new code, every 3D test faulted the PC's GPU and the test host crashed on
  lavapipe). Usually nothing is stale: the step takes about 40 ms and leaves the files as they were, so the engine
  isn't compiled again; a full compile of the 39 stages takes 0.3 s. A binary or the manifest is rewritten only when its
  bytes change (an include's change compiles every stage, but rewrites only the binaries that came out different).
- **A stage that doesn't compile fails the build**: its error is printed as MSBuild's (`<file>(<line>): error GLSL:
  ...`, shown at any verbosity), its old binary removed, its record dropped, the exit code 1.
- **One compile of a folder at a time:** the compiler holds `Shaders/Bin/.lock` (an exclusive open; two builds of the
  engine at once, in two processes, wait for each other: the second finds the first's binaries current); each file is
  written beside its place and moved over it.
- **The tests' guard** (`Tests/Statventure.Tests/Infrastructure/CompiledShaders.cs`, linked into the game's tests):
  before any test of the process runs (a module initializer), the engine's embedded binaries are held to its embedded
  manifest and the manifest to the repo's sources; on a difference (a run with `--no-build` after a source changed, an
  engine built some other way) the process prints one message naming the difference and what to run, removes its
  scratch per-user folder and kills itself, before any GPU device is made (`dotnet test` shows "The active test run was
  aborted" with the message). Not `Environment.Exit`: .NET runs the exit handlers on the finalizer thread and waits for
  them, and a handler of the test assembly (`PerUserFolders`', registered by its own module initializer when that runs
  first, as in the game's tests) waits for the module initializer still running: the process hangs.
- `Tools/ShaderCompiler <source folder> <output folder> [--force]` still runs by hand (`--force` compiles every stage).
  Until GM2-P51 the scripts (`build.sh`, `test.sh` through it, `publish.sh`, `end-to-end.sh`, `play-figure.sh`,
  `mutate.py`, and the PowerShell ones) compiled them first and a plain `dotnet build` embedded whatever lay in
  `Shaders/Bin`; those steps are gone, the scripts' commands unchanged.

## Reference harness

(M7 added to these scenes: models placed by a matrix, posed by node world matrices and grouped, a
character with its gear being one model for the glow mask, the ink and the hatching's anchor; and
imported animation data cleared, so an animated model keeps the scene's pose. See
`Docs/Animation.md`, "Rendered gear".)

(M10 step 1 added a model drawn through a scene, `Docs/Scene.md`, "How it works", step 1: a test
model with `Objects` set is instanced under a scene node, each top-level object a model of its own,
and `render_scenes.py`'s objects mode makes each top-level object of the imported file its own model:
materials of its own hatched from its origin, its own glow mask, one baked object for Freestyle's
contour after each mesh's world matrix is put into its vertices (a sheared world survives); the
imported clips are set to their start frame before their animation data is cleared, so objects keep
the file's own transforms. Scene `scene-objects`.)

(M10 step 3 added a stage seen through its own camera and lit by its own sun, `Docs/Scene.md`, "How it
works", step 3: the scene `scene-dolly` takes the camera and sun as the engine imports them from the
stage `dolly.glb` 36 frames into its clip (`DollyStage`), and `render_scenes.py`'s objects mode leaves out
the file's own cameras and lights, which Blender's importer brings in (its sun would light the scene a
second time), and top-level objects without a mesh.)

- **Scenes:** `Tests/Statventure.Tests/Render3D/Scenes3D.cs` (shapes as positions and
  counter-clockwise triangles, objects with scale, rotation X then Y then Z, translation and an sRGB
  colour, a camera, size, background; and as the steps came: placed models with poses, a palette and
  shadow tones, the sun, the cel style and device scale, a terrain, the clock, particle emitters).
  The tests write them to `Reference/r3d-scenes.json` (`Render3DReferenceTests.TheSceneFileIsUpToDate`:
  shapes, each object's model matrix as four columns, the camera, the models' matrices and joint
  deformations, the style, the terrain, and each particle as the engine draws it).
- **Blender:** `Tools/BlenderReference/render_scenes.py`, run by
  `Tools/Scripts/make-blender-references.sh [--out <folder>] [scene ...]` (Blender through
  `Tools/Scripts/blender.sh`: from `$STATVENTURE_BLENDER`, which `env.sh` sets to the pinned official 5.2.0 build in
  `~/.cache/stat-fick-build/blender-5.2/` when it is there, else `blender` on the PATH, else the Flatpak; a Blender
  that isn't 5.2.x is refused, the PC's Flatpak being 5.3 since 2026-11-14 (GM2-P10); always `-b
  --factory-startup`, no display handed to it, and absolute paths, since the Flatpak starts in its own folder and has
  a private /tmp). **Proving a Blender build** (GM2 step 3a): `--out <folder>` makes everything (models, terrain,
  renders, evaluations) into a scratch copy of the test project's layout, and
  `Tools/BlenderReference/compare_references.py <folder>` compares it with what is committed (byte-equal, or measured:
  pixels and levels for a render, the largest number difference for an evaluation, the JSON and float buffers for a
  model). With the pinned 5.2.0 all 109 files came out byte-equal (2026-11-15; 3 min 42 s on the GPU): the 16 models,
  4 terrain files, 56 renders and 33 evaluations. The figure mode's scenes (`Reference/figure-scenes.json`, the
  sandbox's tests) are rendered by the same run (`Docs/Game/Hero.md`, "How it works", step 3a). It converts glTF coordinates to
  Blender's as the glTF importer does (`(x, y, z)` → `(x, −z, y)`), bakes each object's matrix into
  its vertices, builds the camera from the look-at axes (sensor fit vertical, lens from the field of
  view, orthographic scale from the height), and renders with EEVEE: 64 samples, filter 1.0 px,
  Standard view transform, no dither, flat colours as emission of strength 1 on a world background.
  Writes `Golden/r3d-<scene>.png`.
  **A model's `hide`** (GM3 step 18) names nodes of it left out of the render, a body's top or shorts that a garment
  takes the place of; a stage refuses it. **A figure at a time** (`--by-group`, the garments' sheets; GM3 step 18,
  2026-12-19): Blender's peak grows with everything in a scene, 9 to 15.7 GB for a clothing sheet, so the background and
  each figure are drawn in a pass of their own on the same camera, everything cleared between them, and
  `compose_glow.py` (`merge_passes`) lays them together, each pixel from the pass that drew it: 1.75 to 2.94 GB. Against
  the whole renders 10 to 49 pixels of about 1.5 million differ a sheet, by 1 to 4 levels.
- **Models:** `Tools/BlenderReference/make_models.py` builds the test models in Blender and exports
  them to `Tests/Statventure.Tests/Data/Models/*.glb` (the script is their source; the same
  `make-blender-references.sh` runs it first). `blocks.glb`: a node hierarchy, a mesh with two
  materials, one mesh on two nodes (one mirrored, both sunk into the slab so the winding shows), a
  double-sided banner seen from behind, palette-slot materials (`cloth.001` takes `cloth`) next to
  materials no palette names. `rigged.glb`: a tube on a two-bone armature in its rest pose, on a
  translated rig (so a skinned mesh placed by its node instead of its joints shows). Scenes place
  models (`Scene3D.Models`) and give the palette; Blender reads them with its own glTF importer and
  shows each material as its slot's palette colour or its base colour, keeping its backface culling.
  `new-style-item.glb` (GM3 step 6): a sceptre in an item's role slots (`gem`, `wrap`, `main.trim`, `main`), every
  material unhatched, one mesh so the edges where materials meet are shared; a cut gem pommel, a grip, a guard bar and
  a head with four flanges that cast shadows on the grip and the head. `new-style-blade.glb` (GM3 step 6c): a sword in
  the slots `main` (the bevels), `dark` (the flat faces, dark as step 9's fullers under their runes), `main.trim` (pommel
  and guard), `wrap` (the grip) and `rune`, a hexagon-sectioned blade with three glyphs of 4 × 1 mm strokes on each flat
  face, 0.7 mm off it: a glowing part inside its model's outline, in front of the model's other parts. `new-style-glass.glb`
  (GM6 step C4): a ball of which only the far side is drawn (`glass`), half full of a liquid (`main`), with a rod standing in
  it, a stopper and a foot (`main.trim`), all unhatched. The new-style
  scenes (`NewStyle` in `Scenes3D.cs`: the item in three views and beside GM2's shapes, the fit woman with her long hair
  from the front and from behind, the blade's glow in perspective, partly hidden by an old-style sword of its group
  crossing a glyph in front, and orthographic) give their models `tones` and the study's sun and line widths; the fit
  woman's files are read from `engine/Assets/Models/anime/` (GM3 step 2's), not copied.
- **Posed normals** (GM2's normals task, 2026-11-22 to 12-02): `normals.glb` (`make_models.py`'s `normals`: quads in two
  materials meeting at a bend; crossing tubes, a bow of two bands meeting at one vertex and a gently curved patch in one
  material; a patch of hand-set normals turned 120°; a dome with a flat quad, a strip with a quad wound the other way and
  a fan with a face of no area, normals set from the vertices; a flat box) is posed by `Reference/normal-scenes.json`
  (written by `CornerNormalsTests`) and `Tools/BlenderReference/evaluate_normals.py` writes Blender's evaluated corner
  normals per glTF mesh and primitive, triangle by triangle, in world space and glTF's axes, into
  `Golden/normals-<pose>.json` (run by `make-blender-references.sh`, step 9; the scenes named `normals-…`). Not a fan
  without a space (a needle's tip): its normal is a small sum of nearly opposite faces' and turns by a degree with the
  positions' last digit in Blender itself (zero at rest, not posed), so no test can hold it.
- **Cel shading in Blender** (`render_scenes.py`): model materials become the lizardman test's toon
  material: a white Diffuse BSDF → Shader to RGB → RGB to BW → constant colour ramp (shadow tone at
  0, lit tone from the band edge) → emission; the shadow tone from the palette or mixed toward the
  ink in sRGB. The sun has no angular size and no shadows yet. The world shows the background to
  camera rays only (Light Path "Is Camera Ray"), black to lighting, as the lizardman test had no
  world; ray tracing and fast GI are off, so only the sun lights surfaces. Measured: EEVEE's white
  diffuse under a sun is strength/π · N·L (0.9546 · cos for strength 3). Shapes stay flat emission.
- **Hatching in Blender**: the toon material gets the engine's line pattern from Window coordinates
  (times the render size, Y flipped), anchored at the model's origin on screen
  (`world_to_camera_view`); on a line (distance under half the width) and in shadow (the ramp's
  input under the band edge), a sample mixes toward the ink by the hatch ink. Materials with
  `hatch = 0` (the importer keeps it as a custom property) have none.
- **Poses in Blender**: the test writes each posed joint's deformation in model space (back from its
  rest transform, then its posed one: the same for every skin using the joint) into the scene file;
  `render_scenes.py` sets each bone's pose matrix to that deformation in armature space times its
  rest matrix, parents first. Measured: Blender's posed vertices are the engine's deformation to
  3·10⁻⁷.
- **Glow in Blender**: imported materials are sorted by their shader (an Emission shader without a
  Principled BSDF: unlit; a Principled BSDF with a black base and emission: emission only); unlit
  and emission-only parts become flat emission. After the shading render, two more: the glowing
  parts alone in their glow colours (everything else hidden, film transparent) and the coverage of
  the models they belong to, into `Actual/blender-glow/`. `compose_glow.py` (Pillow) then lays the
  halo into `Golden/r3d-<scene>.png` as `compose.py` did, held back where those models cover. Where
  glowing models overlap or something stands nearer than a glowing part (M10 step 7, S7-8;
  `hold_by_owner`), the mask follows the engine's rule (`glow_owner.frag`, `glow_composite.frag`): one-sample
  float renders (filter 0, Raw, OpenEXR, read back through `bpy.data.images`) give each pixel's nearest
  glowing model and its view depth (the Camera Data node's View Z Depth, the engine's `-view.z`) and the
  model and depth of every surface seen; each pixel's halo owner is the nearest glowing pixel within the
  halo's reach, 3 · (box + 1) + 1 pixels from `Renderer3D.BoxOf` (one axis, then the other); the mask is
  the owner model's own coverage, raised to full where another model is nearer than the owner's glowing
  part. With one glowing model and nothing nearer the mask is left as rendered, so M6's goldens are
  unchanged byte for byte. *New-style glows (GM3 step 6c):* a new-style model's glowing slots (a slot's `glow`, or an
  Emission material of a toned model) are kept apart from the old glow's (`NEW_GLOWS`); after the old glow's renders,
  `render_new_style_glow` renders the scene once more with every material a flat emission of its new-style glow or
  black (its backface culling kept), no Freestyle, film transparent, into `<scene>-screen.png`, and
  `compose_glow.py`'s `screened` lays it on exactly as GM3 step 9's `compose.py`: over black, Pillow's GaussianBlur at
  the scene's `newStyleGlow` times its scale and at 0.3 of that, the halo `wide × 1.1 × 0.8 + tight × 0.5 × 0.8` in
  8 bits, `ImageChops.screen` over the view (the lizardman's halo before it, the particles after).
- **Shadows in Blender**: in scenes with scenery, the sun casts shadows with its angle and
  `use_shadow_jitter` (no overblur): the exact disc light, 64 shadow origins over the samples.
  Scenery's materials keep the toon chain (Shader to RGB takes the shadow); other models' light is
  Lambert's from nodes (Geometry normal · sun direction × strength / π: the Geometry normal already
  faces the viewer on back faces), without shadows. Scenes without scenery are unchanged (no
  shadows, a point sun).
- **New-style models in Blender** (GM3 step 6): a scene's model with `tones` (lit, shadow, and maybe band, shine and
  glow per palette slot: `Tone3D`) is new-style. Its materials (`new_style_material`) are the toon chain with the
  slot's tones and band edge, lit by the Diffuse BSDF so they take shadows; a slot with a shine gets the highlight from
  nodes (`shine_light`: the engine's GGX formula, the Geometry node's normal and Incoming, past the threshold on the
  ramp's lit side), a slot with a glow that glow. A scene with a new-style model renders with shadows, its sun's
  `shadow_maximum_resolution` the study's 0.25 mm (the finest texel EEVEE will use there), jittered over its angle as
  the scenery's. The new-style models' visible meshes go into a collection `newstyle` that a third lineset, "Boundary"
  (Freestyle's `select_material_boundary`, visible only, the inner width), draws; for the ink render each of their
  materials gets a holdout of its own with the material's display colour, since Freestyle tells materials apart by
  their colours (one holdout for all, as the old-style models have, drew no boundary at all). Not the importer's hidden
  bone shape ("Ink lines in Blender"): linked into the collection it showed, a sphere in the ink of a skinned model.
- **Terrain in Blender**: `make_terrain.py` (Pillow) writes the test terrain (`Data/Terrain/test.json`,
  a 16-bit height image, the cover image and a one-hot copy of it for Blender's nodes);
  `render_scenes.py` rebuilds the engine's grid mesh (the same diagonal), smooth-shaded, and blends
  the covers in nodes as terrain.frag does (the same warp, the 4×4 tents over the one-hot image),
  through the toon chain. The water is a mesh at its level made of the terrain's cells and inset by
  a millimetre, both for Freestyle (below), its normal from the same wave trains in nodes. Terrain
  and water are one object for the ink, as in the engine.
- **Particles in Blender**: the scene file gives each particle as the engine draws it
  (`ParticleQuad`: centre, axes, half sizes, pixel width, shape measures, colour, opacity, line
  width); `render_scenes.py` lays a quad for each (its object at the centre, UVs across it) with a
  material computing the same signed distances in nodes, per sample: inside below 0, on the line
  within half its width, ink over colour times opacity, emission mixed with transparency, blended
  (EEVEE sorts blended objects by their origin's view depth, as the engine sorts). The shading
  render leaves them out; after it they're rendered alone over a transparent film with everything
  else held out (`<scene>-particles.png`), and `compose_glow.py` lays that over the view after the
  halo, mixing in linear light, as the engine lays its particle layer. Glowing particles join the
  glow render (their shape in their colour) and stay out of its mask.
- **Ink lines in Blender**: after the shading render, each model's parts with ink are joined into one
  object (skins applied, parents cleared keeping places, coincident vertices welded back so a
  material seam is the crease it was in Blender rather than two open borders), so Freestyle's
  per-object "Contour" is the per-model outline. Parts with `ink = 0` go to a collection both
  linesets leave out. Linesets: "Outline" (Contour) and "Inner" (silhouette, border, crease at the
  crease angle), visible only, round caps, widths in pixels times the scene's device scale. Then a
  second render with every surface held out over a transparent film: `Golden/r3d-<scene>-ink.png`,
  whose alpha is the lines' coverage. The engine renders its line coverage alone for the test
  (`Renderer3D.InkCoverageOnly`) and its shading without lines (widths 0).
  **The join, and the trap it fell into until GM2-P50's task (2026-12-03; `Docs/Game/Hero.md`, "How it works", "The
  figure joined for Freestyle"):** Blender's join takes the selected editable meshes into the active object and, when
  the active object isn't one of them, cancels with a warning alone, no Python error ("Active object is not a selected
  mesh", 5.2.0's `editors/mesh/mesh_join.cc`, `join_objects_exec`). The glTF importer adds a bone shape per armature (an
  "Icosphere" in its collection "glTF_not_exported", hidden in the viewport and in renders:
  `io_scene_gltf2/blender/imp/node.py`, `armature_display`), which can't be selected, and Blender keeps names sorted
  case-insensitively (`blenkernel/intern/lib_id.cc`, `id_sort_by_name`). `bake_model` made the model's first inked mesh
  the active object, so for a skinned figure whose body's name sorts after "Icosphere" (the lizardman's `lizardman-…`
  and the Merfolk's `merfolk-…` bodies; the human's, the elves', the dwarf's, the hobbit's, the Half-Beast's and the
  Goliath's sort before it) the bone shape was the target and the join never happened: each of the figure's files (body,
  face, hair, crest, tail) stayed a Freestyle shape of its own, and Freestyle's "Contour" (a silhouette or border whose
  occludee is another shape: `Predicates1D.h`, `ContourUP1D`) outlined a part over another part at the outline's
  width (3 px where the engine, one model per figure, draws the 1.8 px inner line). Now the join's target is the first
  inked mesh that could be selected, and a join that is cancelled, or leaves more than one object, stops the run. The
  other operators `bake_model` calls (`make_single_user`, `convert`, `parent_clear`) act on the selected objects, not
  the active one (`editors/object/object_relations.cc`, `object_add.cc`), so they were never touched by it. No check
  without Blender can see it (the committed renders keep no record of how Blender grouped a figure; the engine's
  comparisons are the witness, and they found it, `ReferenceLimits.DetailedFigure`'s unlike ink on the Saltbraid): the
  harness's own error holds it.
- **Freestyle's limits seen:** a face seen exactly edge-on (a flat top under a level orthographic
  side view) is neither clearly contour nor not, and Freestyle draws it thin with odd corners; the
  test camera looks slightly down. Contour or not is decided per view edge by a vote of its
  segments, each casting a ray behind itself for the shape there (ViewMapBuilder.cpp,
  `computeCumulativeVisibility`, `findOccludee`); the ray only meets triangles its image-space grid
  holds for that cell, placed by their corners' projections, so a long edge's real projection
  strays from the chord between them and borders lying just above it find nothing behind
  (an outline where the same object lies behind); and a ray along the very edge of a triangle hits
  or misses as rounding falls. A water quad of two triangles under the terrain's borders did both:
  some borders were outlines, others not, changing with unrelated objects in the scene (they change
  the grid). Hence the reference's water of terrain cells, inset a millimetre. A face a pixel tall is shaded once per pixel under MSAA (Blender
  per sample); test cameras avoid such slivers.
- **Reproducible:** Blender's PNG stamps (date, render time) are off, so re-running the script on
  unchanged scenes writes the same bytes. The glTF exporter orders triangles differently from run to
  run (not by Python's hash seed), so `make_models.py` puts each index buffer's triangles in one
  order after export (each starting at its smallest index, winding kept, sorted).
- **Comparison** (`Render3DReferenceTests.Compare`): a pixel whose 3×3 neighbourhood in the
  reference is one colour must match within 2 levels. The frame's outermost pixels aren't compared:
  EEVEE's jittered samples reach past the frame, so an edge just outside (a wave band, a slab's
  edge) shades them, where the engine's samples stay inside. On an edge MSAA 4× covers the pixel in
  quarters and resolves it alone, where EEVEE filters 64 samples across neighbouring pixels: they
  differ by up to 0.61 of the edge's local contrast (the 3×3 range), about 3 levels on average. An
  edge half a pixel out differs by about 9 on average; a missing or extra feature by about the whole
  contrast. So each edge pixel within 0.7 of its local contrast (or 8 levels), all within 4 on
  average. Checked: drawing mirrored nodes with the wrong winding, or culling double-sided
  materials, fails `model-blocks` clearly. On failure the render goes to `Actual/r3d-<scene>.png`.
- **Ink comparison** (`Render3DReferenceTests.CompareInk`, on coverage maps): Freestyle line pixels
  (coverage ≥ 0.5) without an engine line pixel within one pixel ≤ 2% (measured 0.31%); engine line
  pixels away from any Freestyle line ≤ 3% (measured 2.85%: where surfaces meet seen almost
  edge-on, the fin on the bent tube in `pose-side` or a hill's far slope going into the lake, the
  engine can't tell two surfaces crossing from a silhouette; and a corner where a part without ink
  meets another); total ink within 10% (measured 2.4%); mean coverage difference over line pixels
  ≤ 0.12 (measured 0.03-0.08); the engine's ink in the 7×7 pixels about each Freestyle line pixel
  0.75 to 1.33 times Freestyle's for all but 3% (measured 1.3%). Checked: missing creases, lines 20%
  thin, lines on parts without ink and outlines only against the background each fail, and a fold
  taken for a surface running on fails `terrain-oblique`.
- **Shadow comparison** (`CompareShadowed`, for scenes with scenery where a cast shadow falls in
  view, and since GM3 step 6 scenes with new-style models, whose own shadows fall on them; without one, as `Compare`,
  since the measure below is then 1 by definition): the engine also
  renders the scene without shadows; where that render has a geometric edge (non-uniform 3×3),
  pixels are compared as in `Compare`, with one stray pixel in 10,000 allowed (a sub-pixel band edge
  or contact shadow shaded once per pixel against Blender's per sample; measured up to 7). Inside
  surfaces: at most 0.2% of pixels may differ by more than 16 levels (measured 0.15%), and the
  summed difference from Blender may be at most a tenth of the summed difference between Blender and
  the shadowless render (measured at most 0.091). Fringes differ by single pixels up to about 10 levels: Blender
  averages 64 jittered maps, the engine 16 (its blend steps by sixteenths). The `shadow-fringe` scene
  (a pole and a floating bar seen from above at about 200 px/m, fringes ~15 px wide) is the one
  that tells the sun's size: hard shadows, a sun 30% too small or too large, shadows on characters
  and no shadows each fail.
- **Detailed stages** (M10 step 7, S7-12; `Tests/.../Render3D/ReferenceLimits.cs`): the limits above are
  `ReferenceLimits.M6`; a detailed stage (Ji'ruan's, `JiruanRenderTests`) is held to
  `ReferenceLimits.DetailedStage`, set from its measurement (`Docs/Scene.md`, step 7, the ink study). Two things
  part the engine from Freestyle there that M6's scenes don't have: Freestyle drops the far scenery's
  sub-pixel detail (bark, branches and foliage 30 m away: about 56 % of the extra lines), and it draws no line
  where separate objects meet or rest in each other, where the engine's rule outlines every model against
  anything else (trunks, roots, rocks and plates standing in the ground, leaves on it: about 31 %). Measured
  at the six sampled times on the GPU and on lavapipe (600 × 340), each widened limit the worst plus about a
  twentieth:

  | Measure | M6 | Measured | Detailed stage |
  | --- | --- | --- | --- |
  | Engine line pixels where Freestyle has none | 3 % | 8.98–11.91 % | 12.5 % |
  | Freestyle line pixels with unlike ink about them | 3 % | 5.94–7.97 % | 8.5 % |
  | Total ink off Freestyle's | 10 % | 7.23–10.08 % | 10.5 % |
  | Mean coverage difference | 0.12 | 0.152–0.167 | 0.175 |
  | Stray pixels on the geometry's edges | 1 in 10,000 | 63–246 of 204,000 | 1 in 800 (255) |
  | Freestyle line pixels missed | 2 % | 0.63–1.21 % | 2 % (M6's) |
  | Edges' mean difference | 4 | 0.8–1.5 | 4 (M6's) |
  | Inside surfaces off by more than 16 | 0.2 % | at most 7 pixels | 0.2 % (M6's) |
  | Shadows' difference left over | 0.1 | 0.035–0.068 | 0.1 (M6's) |

  The stray pixels lie on the ground at trunk bases, on the plates, the mid trees and the king. Each widened
  limit put back to M6's fails the comparison. The user approved these limits exactly as set (2026-11-05;
  `Docs/Scene.md`, "Step details", S7-13).
- **Detailed figures** (GM2 step 4a, the user's Q55, tightened by Q58, Q60 and Q82: "Q82's tightening" below; `ReferenceLimits.DetailedFigure`): the game's
  humanoid figures in its look (`HumanoidReferenceTests`, 14 scenes, shading by `Compare` with a profile and ink by
  `CompareInk`), set the same way from the measurement on the GPU and on lavapipe. Without shadows the stray pixels are
  counted apart, inside and on edges (`InsideEvery`, `EdgeEvery`; M6: none). First set on 2026-11-16 (Q55: "approve the
  limits now, refine the lines after"), when the ink drew many lines Freestyle doesn't. Step 4a put them down to the
  feature edges' depth allowance (an edge drawn up to half a pixel under what covers it); in fact most were the per-pixel
  crease rule within a part: a model joined from many pieces (GM2-P19) is one part, and so are the garments exported with
  the body's skeleton (their nodes share its numbers), so where two pieces met at a steep angle without a break in depth
  (the hair's cap and the forehead, the jaw and the neck, a lock on the cap) the rule drew a crease, an intersection
  Freestyle never draws; the allowance itself drew less, mostly on the gear (the shield's rim over its field, the sword's
  pieces; the exact test alone took the gear's unlike ink from 12.7 to 10.7 % and left the close-ups' extra lines as
  they were). And lines Freestyle draws went missing where a piece's contour lies on another piece of its part without
  a break in depth (a lock on the cap), which only the mesh's silhouette edges find. GM2's ink
  task (2026-11-18; the sheets, a covered edge hidden as Freestyle hides it and the meshes' silhouettes, "Ink lines, how
  they're found" and "Feature edges, how they're drawn" above) brought them near Freestyle's, and the limits were
  measured again and tightened: by the user's Q58 (2026-11-18, on the task's first rule), then by Q60 (the same day, on
  the final rule, which replaces Q58 for the extra lines and the unlike ink; "Tighten as proposed"), by the rule put to
  the user: a limit stays widened only where a scene measures past M6's, at the worst plus about a tenth. Step 5's six
  assembled looks (the game's `AssemblyTests`) are held to them too and were measured with them:

  | Measure | M6 | Measured 2026-11-16 | Then (Q55) | Measured 2026-11-18, final | Detailed figure (Q60) |
  | --- | --- | --- | --- | --- | --- |
  | Inside pixels off by more than 2 levels | none | 1–23 (23 of 102,400) | 1 in 4,200 | the same | 1 in 4,200 |
  | Edge pixels beyond the edge rule | none | 12–88 (88 of 102,400) | 1 in 1,100 | the same | 1 in 1,100 |
  | Freestyle line pixels missed | 2 % | 0.13–2.50 % | 2.7 % | 0–0.09 % | 2 % (M6's) |
  | Engine line pixels where Freestyle has none | 3 % | 0.46–7.68 % | 8 % | 0.09–1.82 % | 3 % (M6's) |
  | Freestyle line pixels with unlike ink about them | 3 % | 1.39–12.71 % | 13.5 % | 0.13–7.56 % | 8.3 % |
  | Mean coverage difference | 0.12 | 0.075–0.134 | 0.14 | 0.067–0.093 | 0.12 (M6's) |
  | Total ink off Freestyle's | 10 % | 0.70–4.94 % | 10 % (M6's) | 0.10–6.56 % | 10 % (M6's) |
  | Edges' mean difference | 4 | 2.06–2.81 | 4 (M6's) | the same | 4 (M6's) |

  (Q58, on the first rule's worst of 3.00 % extra and 8.51 % unlike, had set 3.3 % and 9.4 %.) The 14 scenes with the
  final rule, each measure on the GPU / lavapipe where they differ (the shading's stray pixels, inside / on edges,
  untouched by the ink; `claude-work/gm2/ink-cover/final/` holds every comparison's log):

  | Scene | Missed % | Extra % | Unlike % | Coverage | Ink off % | Inside / edge px |
  | --- | --- | --- | --- | --- | --- | --- |
  | man, front | 0.00 | 0.15 / 0.16 | 0.13 | 0.069 / 0.070 | −1.86 / −1.90 | 11 / 58–61 |
  | man, three-quarter | 0.00 | 0.27 / 0.29 | 0.25 / 0.27 | 0.069 | −1.31 / −1.36 | 6 / 30–35 |
  | man, side | 0.04 | 0.22 / 0.24 | 0.24 | 0.070 | −1.71 / −1.79 | 6–8 / 12–14 |
  | man, back | 0.03 | 0.31 / 0.33 | 0.71 | 0.073 | −1.69 / −1.73 | 18 / 27–29 |
  | man, close-up | 0.00 | 1.55 / 1.65 | 0.90 | 0.080 | +0.56 | 23 / 86–88 |
  | man geared, ¾, posed | 0.04 | 0.15 | 2.55 | 0.077 | −2.91 / −2.95 | 5 / 55–66 |
  | man geared, side, posed | 0.05 | 0.23 / 0.24 | 7.19 / 7.13 | 0.093 | −6.37 / −6.40 | 5–7 / 30–31 |
  | woman, front | 0.00 | 0.09 | 0.32 | 0.067 | −1.71 / −1.77 | 5 / 30–33 |
  | woman, three-quarter | 0.00 | 0.25 / 0.24 | 0.47 | 0.070 | −1.55 / −1.64 | 1–2 / 22–24 |
  | woman, side | 0.00 | 0.38 / 0.41 | 0.17 | 0.071 | −1.31 / −1.37 | 3–4 / 21–26 |
  | woman, back | 0.01 | 0.49 / 0.53 | 0.97 / 0.96 | 0.073 | −0.80 / −0.86 | 9–10 / 38–42 |
  | woman, close-up | 0.00 | 1.74 / 1.82 | 0.86 | 0.086 | +0.19 / +0.10 | 12–15 / 51–53 |
  | woman geared, ¾, posed | 0.02 | 0.19 / 0.20 | 2.50 / 2.49 | 0.078 | −3.13 / −3.19 | 3–4 / 42–47 |
  | woman geared, side, posed | 0.09 | 0.20 / 0.21 | 7.56 | 0.093 | −6.51 / −6.56 | 2 / 29–31 |

  Step 5's six looks: missed 0–0.04 %, extra 0.09–1.82 % (the woman's face close-up), unlike 0.17–2.55 % (the man
  geared), coverage 0.067–0.086. What still parts them from Blender: MSAA's edges on the figures' many small forms (the
  shading's stray pixels; the ink task drew nothing there), and lines Freestyle judges by a long edge's middle where the
  engine sees them pixel by pixel (the sword's and the shield's seen from the side, the unlike ink's worst; the engine
  now draws a little less ink there than Freestyle, 6.5 % less). Each widened limit set just under what its worst scene
  measured fails that scene (`EachWidenedLimitBites`: the stray pixels on the man's close-up, the unlike ink on the
  woman geared from the side).
- **Q82's tightening, on the cel shading at each sample** (the user's Q82 and Q90, 2026-12-04; `ReferenceLimits`;
  `Docs/Game/Hero.md`, "How it works", "Q90 and Q82"): the four sets past M6's (the detailed figures, step 5's assembled
  looks and the live figures; the carousel's figures, Q89; the emblems, Q70; the live emblems, Q81) measured once more on
  every comparison on the GPU and on lavapipe, after the band was shaded at each sample, and each value set by the same
  rule (a value stays wider than M6's only where a sample measures past M6's, at the worst on either driver plus about
  a tenth; never wider than it was). Shares of the frame as one pixel in N (what the worst sample is allowed):

  | Set | Value | Was | Worst before, GPU / lavapipe | Worst after, GPU / lavapipe (sample) | Now |
  | --- | --- | --- | --- | --- | --- |
  | `DetailedFigure` | Inside pixels | 1 in 4,200 | 10 / 9 of 102,400 | 4 / 4 of 102,400 (the woman's close-up with twin braids) | 1 in 23,000 (4) |
  | `DetailedFigure` | Edge pixels | 1 in 1,100 | 121 / 116 of 172,800 | 111 / 108 of 172,800 (the man geared) | 1 in 1,400 (123) |
  | `DetailedFigure` | Unlike ink | 8.3 % | 7.55 / 7.56 % | the same (the woman geared, side) | 8.3 % |
  | `DetailedFigure` | Edges' mean; missed, extra, total ink, coverage | M6's | 3.19; 0.24, 1.82, 6.55 %, 0.098 | 2.90; the lines the same | M6's |
  | `CarouselFigure` | Edges' mean | 4.8 | 4.40 / 4.41 | 3.99 / 4.01 (the hobbit) | 4.4 |
  | `Emblem` | Inside pixels | the figures' 1 in 4,200 | 0 / 1 of 409,600 | 0 / 1 (every emblem, lavapipe) | 1 in 370,000 (1) |
  | `Emblem` | Edge pixels | the figures' 1 in 1,100 | 23 / 26 of 409,600 | 26 / 28 (the dwarf) | 1 in 13,000 (31) |
  | `Emblem` | Unlike ink | the figures' 8.3 % | 4.02 / 4.03 % | the same (the dark elf) | 4.4 % |
  | `Emblem` | Extra lines, total ink, coverage | 14.3 %, 18.6 %, 0.154 | 13.02 %, 16.95 %, 0.140 | the same (the Half-Beast) | the same |
  | `LiveEmblem` | Inside pixels | 1 in 3,100 | 90 / 110 of 409,600 (the elf) | 1 / 2 (the dwarf) | 1 in 180,000 (2) |
  | `LiveEmblem` | Edge pixels | the emblems' 1 in 1,100 | 32 / 32 of 409,600 | 34 / 36 (the Goliath) | 1 in 10,000 (40) |
  | `LiveEmblem` | Missed lines | 3.6 % | 3.28 % | the same (the dark elf) | 3.6 % |
  | `LiveEmblem` | Extra lines | the emblems' 14.3 % | 8.71 / 8.97 % | the same (the lizardman) | 9.9 % |
  | `LiveEmblem` | Total ink | the emblems' 18.6 % | 11.12 / 11.10 % | the same (the elf) | 12.2 % |
  | `LiveEmblem` | Coverage | the emblems' 0.154 | 0.125 | the same (the dark elf) | 0.137 |
  | `LiveEmblem` | Unlike ink | the emblems' 8.3 % | 6.80 % | the same (the dark elf) | 7.5 % |

  The emblems' and the live emblems' edges' means (3.80, 3.46 at most) and missed lines (the emblems' 1.54 %) are M6's.
  M6 and `DetailedStage` weren't Q82's and are as they were; every comparison passes them with the same margins or
  wider (M6: the edges' mean 2.93 of 4, the strays 7 of 10, the inside off by 16 0.04 % of 0.2 %, the shadows' left over
  9.10 % of 10 %; the stage: the strays 245 of 255, the shadows' left over 6.82 % of 10 %; the lines unchanged). Each
  widened value set just under its worst fails that sample on both drivers (the bite tests; the emblems' inside pixel on
  lavapipe alone, where it is), and each value is under a mutation.
- **The item pictures against Blender** (GM3 step 14; `ItemPictureReferenceTests`, `ReferenceLimits.ItemPicture`;
  `Docs/Game/Arms.md`, "How it works", step 14): the five stand-in samples' stills and details' pictures are written as
  their scenes hold them (`Reference/item-picture-scenes.json`, `STATVENTURE_ITEM_PICTURE_SCENES=write`: every model by
  its file, its place and its tones, one group, the pictures' camera, light and style, on the rows' ground `#17110d`)
  and rendered by `make-blender-references.sh` (8b) into `Golden/r3d-item-*.png`. The details at their box at 1.65, 1 s
  into the sway; the stills' scenes at four times the still's 106 px (424², scale 6.6: the same camera, light, pose and
  style, every length four times as many pixels), as the emblems are held at a size of their own (GM2-P47): at 106 px
  the lines are 1–1.65 px and a bow's 3.6 mm string 0.3 px, below what the engine's four samples and Blender's filter
  draw alike. At 106 px, measured once (2026-12-13, the GPU): the edges' mean 3.3–13.4 levels, the unlike ink 0–20 % and
  the total ink 2–17 % under Freestyle's; and the bow's string, at exactly 45° through the pixels' middles, falls
  between the four samples of every pixel and is not drawn at all where Blender draws a line (`claude-work/gm3/step14/
  blender-own-size/`). Measured on the GPU and on lavapipe, alike to a tenth; past M6's (each limit the worst plus about
  a tenth):

  | Value | M6 | Measured (sample) | `ItemPicture` |
  | --- | --- | --- | --- |
  | Edges' mean | 4 | 3.5–6.0 levels (the bow's details: its thin limbs on the dark ground) | 6.6 |
  | Stray pixels, with own shadows | 1 in 10,000 | 0–12 (the sceptre's details, 12 of 76,593) | 1 in 5,800 (13) |
  | Edge pixels, without own shadows in view | none | none judged since Q330 | none (M6's; 1 in 160,000 until 2026-12-19) |
  | The shadows' left over | 10 % | 3.9–12.8 % where judged (the sceptre's still) | 14 % |
  | Judged from (new, `ShadowFloor`) | always | 0.0008–0.034 levels a pixel in five; 0.30 and 0.46 in two | 0.1 |

  `ShadowFloor` (`CompareShadowed`; 0 for every other set, so nothing else changes): the left over is a share of the
  shadows' own difference, which in five of the ten pictures is next to nothing (the sword's still: 134 levels in all
  over 170,997 pixels inside surfaces, its left over 100 % of that); it is judged where the shadows' difference
  averages 0.1 levels a pixel or more. The bows' two pictures and the breastplate's still had no own shadow in view
  and were compared as scenes without shadows; since the plate was made again on the raised bust (GM3 step 18, Q275) all
  ten are compared with their shadows (the bows' own cover 13 and 15 pixels, the plate's still 2), so the edge pixels'
  limit judges none of them and went back to M6's (the user's Q330). The lines are M6's (at most 2.43 % unlike, 0.67 %
  missed, 0.95 % extra, 2.2 % off the total ink, 0.064 coverage), and the inside pixels off by more than 16 too (at most
  102 of 175,626). Each widened value set just under its worst fails that sample
  (`EachOfTheItemPicturesWidenedLimitsBites`); set by the step as a new test's limits and accepted by the user as
  measured (Q158, 2026-12-13).
- **Terrain chunks** (`TheTerrainsLevelsMeetWithoutCracks`): the reference scenes draw every chunk
  at stride 1 (cells 4-6 pixels on screen), so the levels are checked on their own: both terrain
  views drawn with the four chunks at strides 1, 2, 4 and 8 over a magenta background and without
  the water (which would fill a crack from below) show no background where the full-resolution
  terrain covers a pixel and the pixels about it. Borders at the chunk's stride fail (370 and 34
  pixels), as does a border cell cut so its border points lie on another triangle's edge (1 pixel).

## Steps

1. **Core:** cameras (orthographic, perspective), meshes on the GPU, depth, MSAA 4× targets and
   resolve, a flat-colour pipeline; first Blender reference harness and a geometry test (silhouettes
   of simple shapes from both camera types).
2. **glTF import (.glb):** meshes (positions, normals, UVs, joints, weights), materials, the node
   hierarchy, skins; test models exported by Blender.
3. **Cel shading:** the diffuse term from a sun light into palette bands as Blender's
   Shader-to-RGB and constant colour ramp compute them.
4. **Ink lines:** silhouettes and inner edges at a fixed screen width, against Freestyle.
5. **Shadows:** shadow maps; shadowed areas in the shadow tone.
6. **Hatching and glow.**
7. **GPU skinning:** joint matrices from a pose (sampling animations is M7, `Docs/Animation.md`).
8. **Terrain** (a height field under the orthographic top-down camera) **and particles.**
9. **3D views inside the UI:** an element showing a 3D scene, composited by the canvas.

## Status

Started 2026-10-30.

- **Step 1, core (2026-10-30, 501 tests): done.** `Engine/Statventure/Render3D/`: `Camera`
  (orthographic and perspective, reversed depth), `Mesh` (vertices pulled by address, 32-bit
  indices; `FromTriangles` gives flat faces), `RenderTarget3D` (MSAA 4× sRGB colour, D32 float
  depth, resolve target), `Renderer3D` (flat-colour pipeline `mesh.vert` / `mesh_flat.frag`, depth
  compare Greater cleared to 0). The Blender reference harness and three scenes: `ortho-boxes`,
  `perspective-boxes` (a box cutting through another), `shapes-roll` (slanted faces, a wide aspect,
  a rolled camera, shapes cut by the frame). Interior pixels match Blender exactly; edges within the
  MSAA tolerance. Passes on the GPU and on lavapipe.
- **Step 2, glTF import (2026-10-30, 515 tests): done.** `GltfImport` (BRUTAL.Gltf parses; the
  engine decodes accessors: component types, normalisation, strides, matrix column padding, sparse;
  strips and fans to lists; flat normals when a file has none; points and lines skipped; required
  extensions other than KHR_mesh_quantization refused) into `ModelData` (nodes with local matrices
  and TRS, meshes, materials with slots, skins); `Palette` (slot colours, Blender's `.001` suffix
  stripped); `Model` (GPU meshes per primitive, drawn by the hierarchy; skinned meshes posed by their
  joints at rest). Renderer: linear colours, double-sided and mirrored pipelines. Test models from
  `make_models.py`, scenes `model-blocks` and `model-rigged` match Blender; `GltfImportTests` checks
  the models' structure and colours and decodes a hand-written file (interleaved and quantized
  attributes, 8-bit indices, strip, fan, sparse positions, missing normals, a matrix node). Found
  by the references: a skinned mesh must be placed by its joints, not its node.
- **Step 3, cel shading (2026-10-30, 521 tests): done.** `mesh_cel.frag`: Blender's toon chain as
  arithmetic (strength/π · max(N·L, 0) against the band edge, the normal flipped on back faces), the
  band edge antialiased by `fwidth`; normals by the model's inverse transpose, centroid-sampled.
  `SunLight`, `CelStyle` (ink, shadow mix, band edge; the lizardman's values by default, shadow
  tones mixed in sRGB), `Palette` shadow tones per slot, `DrawItem.Shading` (models cel, shapes
  flat). Scenes `cel-shapes` (smooth sphere scaled unevenly, torus, flat box, a palette shadow tone,
  a colour no palette names, a double-sided card seen from behind, a mirrored smooth cone),
  `cel-closeup` (band edges across large surfaces), `cel-side` (orthographic, low sun from the left);
  `model-blocks` and `model-rigged` are cel-shaded now. All match Blender with interiors exact.
  Checked by breaking the rules: no back-face flip, normals by the model matrix and a band edge 2%
  off each fail.
- **Step 4, ink lines (2026-10-30, 530 tests): done.** User decisions: outline per model, 3.5 px
  outline and 2 px inner lines (times the device scale), the lizardman's inner set (silhouettes,
  open edges, creases sharper than 120°), `ink = 0` object property, screen-space technique.
  Surface records in the 3D pass, `ink_edges.frag` and `ink_lines.frag`, `DrawItem.Group`/`Part`/
  `Ink`, `CelStyle.OutlineWidth`/`InnerWidth`/`CreaseAngle`, `Render(..., scale)`; the node extra
  `ink` read from the glTF JSON (BRUTAL drops extras); integer MSAA resolves take sample 0
  (`CommandList`). Freestyle references for every model scene, a two-model scene (`ink-models`) and
  a 2× device-scale scene (`cel-shapes-2x`). Found on the way: edges decided by sample 0 alone sat up
  to ±0.5 px off (all four samples place them to a quarter pixel); a face plane seen nearly edge-on
  predicts no depth (false inner lines inside outlines); Freestyle's degenerate edge-on case.
  Not measured yet: the passes' cost on a 2016-class GPU (per pixel: 12-16 surface fetches, then
  49 edge fetches at 3.5 px).
- **Step 5, shadows (2026-10-30, 538 tests): done.** User decisions: scenery receives, everything
  casts; soft edges from a 3° sun as Blender renders them (a gradient across the fringe; first
  answered after a wrong description of mine, asked again); no ink on shadows; maps fitted to the
  view, 16 maps of 1024² (first one 2048² map; one map can't tell "under" from "behind" for
  floating parts, asked again). `SunLight.Angle`, `Mesh.BoundsMin/Max`, `DrawItem.CastsShadow/
  ReceivesShadows`, `Model.Draw(..., scenery)`, `FitShadow`, the shadow pass (`shadow.frag`), the
  visibility lookup in `mesh_cel.frag`. Test models `stage.glb` (ground, rock, wall, a standing ring)
  and `fringe.glb`; scenes `shadow-stage` (perspective), `shadow-side` (the battle view),
  `shadow-map` (the map view, 4° off straight down: Freestyle can't place faces exactly edge-on),
  `shadow-fringe`. Found on the way: Blender's Geometry normal already faces the viewer on back
  faces; a sized sun through EEVEE's ramp is a gradient, not a moved edge; one shadow map with rays
  marched toward the disc darkens fringes under floating parts; long thin shadows near the
  threshold break into dashes in both renderers. Not measured yet: the cost on a 2016-class GPU
  (16 depth passes of the casters; 64 fetches per receiver pixel).
- **Step 6, hatching and glow (2026-10-30, 543 tests): done.** User decisions: hatching 6 px apart,
  1 px wide, 72°, 35% ink, in all shadow areas, moving with each model, `hatch = 0` per material;
  glow marked by the Blender shader, the lizardman's halo (8 px with alpha × 2.2, a 2.5 px core,
  behind the model). Recovered `compose.py` from the lizardman session for the glow's exact rule;
  measured the old game's sprite hatching (`sprite-kit.js` `hatch`) and glow (`.sp-glow`) for the
  options. Test model `glowing.glb` (a glowing blade, a flat glowing badge, an unlit pupil), scene
  `glow-figure`; every model scene now hatched. Checked by breaking: hatching fixed to the screen,
  `hatch = 0` ignored, another angle, spacing 20% wider and none; no glow, a halo over its own
  model, a wide blur 20% larger and no alpha boost each fail.
- **Step 7, GPU skinning (2026-10-30, 547 tests): done.** User decisions: normals recomputed from
  the bent surface like Blender, linear blend skinning, 4 influences; and, found while testing poses,
  mesh feature edges for the ink lines. `ModelPose`, `SkinJob`, `Renderer3D.Skin` (skin.comp,
  normals.comp, a device arena per frame in flight), flat faces apart for skinned primitives,
  feature edges (`FeatureEdges`, feature.vert/.frag, `ink_edges` visibility). The CPU skinning at
  rest from step 2 is gone (rest is a pose without overrides). `rigged.glb` gained a fin (flat,
  12 segments, lying 5 mm off the tube), `glowing.glb` a belt lying on the body; scenes `pose-side`
  and `pose-perspective`. Found on the way: Blender recomputes posed normals (custom = auto normals
  after import) and shades all-flat faces per face; a joint's deformation for the reference must be
  skin-independent (posed after the inverse of rest, not the inverse bind matrix, which carries its
  mesh's place); an unsubdivided box skinned across a bend folds along its faces' diagonals (test
  models need subdivisions where they bend); a thin face seen edge-on is a sliver MSAA samples
  differently. Checked by breaking: normals turned with the bones, flat faces averaged, joint
  matrices in the other order and one influence each fail `pose-*`; without feature edges the belt's
  lines go missing (`glow-figure`).
- **Step 8, terrain and particles (2026-10-31, 566 tests): done.** Terrain first: User decisions: height and
  cover maps, covers blended softly over three cells, shaded water with two wave trains (and for
  the particles: shapes drawn in the shader, shrinking and fading with age). `TerrainData`,
  `Terrain` (chunks, strides 1-8 with full-resolution borders), terrain.frag, water.frag, the toon
  chain moved into mesh_lighting.glsl, the scene clock (`Render(..., time)`); `make_terrain.py`,
  `add_terrain` in `render_scenes.py`; scenes `terrain-map`, `terrain-oblique` (its near edge inside
  the map) and `terrain-water` (the lake under a 19° sun), and the chunk test. Found on the way:
  Freestyle decides outline or not by rays behind each segment through a grid that places
  triangles by their corners, so a two-triangle water quad under the terrain's borders made some
  borders outlines and others not (the reference's water is now the terrain's cells, inset 1 mm); a
  fold within the terrain (a crest before the slope behind it) went uninked, as one side was nearly
  edge-on (the edge-on exception now ends at twice a pixel's run of depth); looking past the map's
  open edge showed the water under the land, its contact shadow late by the 1.5-texel normal offset
  (a smaller offset brings acne back elsewhere; the camera moved); a chunk's border vertices placed
  on a coarser neighbour's edge left single-pixel gaps (borders are full resolution now); the
  waves sat far above the band edge in both views, so nothing tested them (`terrain-water`); world
  positions interpolated at the centroid kept covers off under-water samples at shores but matched
  Blender worse than the pixel centre overall (Blender filters over 1.5 px), so the centre stays;
  the shadow comparison's "difference left over" is 1 when no cast shadow is in view. Checked by
  breaking: no warp, a blend 20% wider and no blending fail `terrain-map` and `terrain-oblique`;
  flat water, frozen waves, one wave train, waves 20% flatter and the long wave 10% longer fail
  `terrain-water`; borders at the chunk's stride fail the chunk test; the old edge-on rule fails
  `terrain-oblique` (3.5% of its line pixels missed). Not covered by references: level of detail
  against Blender (the test cells are large on screen) and performance on a 2016-class GPU.
  Then the particles (user decisions above: motion from age, world-unit sizes, proportions and ink
  width per effect, eased growth and fading, two palette colours mixed in sRGB, depth-tested
  without shadows, bursts, streams and trails): `Particles.cs` (effects, emitters, closed-form
  motion, `ParticleQuad`), particle.vert/.frag, particle_glow/_owner/_composite.frag, the particle
  layer in `RenderTarget3D`; Blender quads with node-built shapes, a particle render held out by the
  scene, laid on in `compose_glow.py`; scene `particles` (sparks, rings, puffs behind a block, inked
  shards, a glowing trail), `ParticleTests` (the closed form against Runge-Kutta steps, seeded
  draws, burst and stream counts, spawn spreads, trails, the curves and the sRGB mix, quads) and
  `ParticlesCoverTheInkBehindThem`. Found on the way: sparks fallen below the ground glowed over it
  in Blender, as compose.py holds a halo back only by its own model (the scene keeps them in view);
  the frame's outermost pixels can't be compared (EEVEE's jittered samples reach past the frame,
  so an edge just outside shades them). Checked by breaking: the line outside the edge, colours
  mixed in linear light, a linear fade, unstretched sparks, hard puffs, no depth test, near-to-far
  order, no particle glow and reversed spin each fail `particles`; particles before the lines fail
  `ParticlesCoverTheInkBehindThem`.
- **Step 9, 3D views in the UI (2026-10-31, 573 tests): done.** User decisions: every 3D view a
  `surface` element (the battle and the map too), a background colour or transparent per view, a
  new picture only on change, picking in this step. `View3D`, `SurfaceViews` (in `UiHost.Views`),
  view_picture.frag, `RenderTarget3D.Records`/`KeepRecords`, `Frame.SubmittedValue`, owners for
  `Model.Draw`/`Terrain.Draw`, the glow composite over transparent views. `View3DTests`: renders
  only on change; an opaque picture is the scene's render byte for byte; a transparent one is clear
  around the models, the same inside, and its edges laid back over the background in linear light
  are the opaque view; the glow's halo over a transparent background, laid on in sRGB, is the opaque
  view; a surface element in a turned, translucent, rounded frame paints exactly as an image of the
  same picture at device scales 1 and 2; picking finds each part's owner, part and depth, also
  through a turned and scaled element. Checked by breaking: a premultiplied picture, views sized in
  CSS px, picking without the element's transform, an unwatched camera, a part off by one and a halo
  that keeps the view's alpha each fail.
- **M6 done (2026-10-31, 573 tests).** Measured on this PC's Radeon RX 9070: 0.8-1.4 ms a 1080p
  frame for the terrain, particle and glow scenes (`Renderer3D.Render` with submission and wait); a
  2016-class GPU (the target) is untested.
- **A look as data (GM2 step 5, 2026-11-18; `Docs/Game/Hero.md`, "How it works", step 5).** `RenderStyle`
  (`Render3D/RenderStyle.cs`, record `render.style` at `render/styles`, with `render.style.sun`): every number of
  `CelStyle` and the sun's (`SunLight`) under the names of a look file's `style` and `sun` (the humanoid scripts'
  `look.py`), its rules the look file's (the ink a colour, every number finite, the sun's direction not 0, its strength
  and angle 0 or more), `Cel` and `SunLight` for a view, `Of(style, sun)` back, `Load(data, path)` checked; a new one is
  the engine's look (`CelStyle.Default` under the lizardman test's sun). The game's look is its entry
  `render/styles/game` (data.pak); the engine's test scenes keep `CelStyle.Default` (GM2's Q11). Measured beside: a view
  with nothing that receives shadows runs no shadow pass (`FitShadow` finds no receiver), yet its render target allocates
  the 4096² atlas (64 MiB) all the same: an engine task (the atlas only where something receives). *Done by GM2 step 11
  (GM2-P33, 2026-11-20): "3D views in the UI", "A view's memory".*
- **GM2's ink task (2026-11-17/18, a worker on the branch `gm2-ink-cover`; `Docs/Game/Hero.md`, "How it works", "The
  ink's cover").** The engine item step 4a recorded (the feature edges' depth allowance). Each sample's sheet
  (`RenderTarget3D.Sheets`, R16_UINT MSAA: a 16-bit hash of the mesh drawn and the triangle's island; `Model`'s islands,
  a mesh's primitives welded by position and joined by their triangles, a flat attribute in `mesh.vert`); the per-pixel
  crease only within one sheet ("Ink lines, how they're found": two pieces of a part meeting are an intersection);
  feature edges that know their two faces and draw the meshes' silhouettes (`feature.vert`); a point under another sheet
  hidden as Freestyle hides it, within only its cover's normal's precision ("Feature edges, how they're drawn", with the
  case it can't hide). Measured before and after over every 3D comparison on both drivers: the humanoid scenes nearer
  Freestyle in all fourteen (worst missed 2.50 → 0.09 %, extra 7.68 → 1.82 %, unlike 12.71 → 7.56 %, coverage 0.134 →
  0.093; "Detailed figures", with the table), Ji'ruan's stage and nine other ink comparisons nearer, four a little
  farther in a measure or two, far under their limits, no shading moved, no golden changed;
  `ReferenceLimits.DetailedFigure` tightened by the user's Q58, then Q60 (unlike ink 8.3 %, extra lines back to M6's
  3 %). The frame's cost (the RX 9070, step 4a's probe, three alternating rounds before and after of seven runs each,
  medians, holding the full-run lock; the load 3.8–6.9, mostly the measure's own builds, no Blender, the GPU 7–31 % busy
  as each measure began): 16 geared figures at 1080p 1.61 → 1.72 ms (+0.11, +7 %), with Ji'ruan's stage 5.02 → 5.13 ms,
  16 battle-level men 1.00 → 1.07 ms, one figure at 600 × 800 0.24 → 0.25 ms, an empty 1080p frame 0.46 → 0.48 ms (the
  sheet attachment). `InkCoverTests` (10: an edge under another piece, mesh, model or node hidden; an edge on its own
  faces at a grazing angle drawn; two pieces meeting draw nothing; a piece's contour on another drawn, in one primitive
  or across two; a rod's sides drawn over its own curve; a contour under a sheet hidden). 4472 + 796 = 5268 tests on the
  GPU and on lavapipe (`main` `0eca9e5`: 4465 + 796 = 5261; 10 new, 3 bite rows fewer). Mutations: 25 on the final rule,
  20 killed; 5 no test tells apart, each accounted for: the precision's allowance not grown over |N·V|², and no
  allowance against a cover seen edge-on (M6's two pixels, untested before too), matter only for an edge within a
  pixel's depth of another piece's slanted or grazing surface, which no scene has; the cover always judged by sample 0,
  or the edge's own sheet by the nearest sample too, differ only where a cover's border crosses the point's pixel; every
  primitive numbered a mesh of its own differs only where one primitive of a piece covers another's edge within half a
  pixel (a fold).
- **Posed figures (GM2 step 4b, 2026-11-18; `Docs/Game/Hero.md`, "How it works", step 4b).** Six figures posed by the
  game's clips join the humanoid scenes under `DetailedFigure` (Q60's, after the ink's task) and pass it on both drivers,
  the nearest death's last frame's unlike ink (7.06 % of 8.3 %; 11.1 % before the ink's task). Two more, the geared man and
  woman at the swing's hit (three-quarter, 360 × 480), pass every measure but the edge pixels' (the man 178 on the GPU
  and 179 on lavapipe, the woman 160 on the GPU and 155 on lavapipe; the limit 157; the same after the ink's task, which
  brought their ink well inside Q60's limits), about 80 of them in one place: the
  chain shirt's skirt at its front in the lunge, where the edge between the lit and the shadowed band runs a few pixels
  apart. Left out until GM2-P24's task (below) found the cause, the normals' rule, and brought them back.
- **GM2's normals task (2026-11-22 to 12-02, the branch `gm2-normals`; `Docs/Game/Hero.md`, "How it works", "The posed
  normals").** GM2-P24's and GM2-P35's four samples back, two causes found and fixed: a skinned mesh's normals by Blender's
  rule (its glTF importer's custom normals, kept in each smooth fan's space and turned with it: "GPU skinning, how it's
  done"; `CornerFans`, `normals.comp`, `Renderer3D.Posed` for the tests), and the band's ramp left off triangles lit at
  their three corners ("Cel shading, the band's ramp"; `litThroughout`, mesh.vert's `vLit`; no device feature).
  The man's posed normals read back against Blender's evaluated mesh: before a mean 1.31° (26,556 of 153,996 corners past
  1°), after a mean 0.002° within 0.23° on body, face and mail. Every 3D comparison of both projects measured before and
  after on both drivers: 60 / 62 of the engine's 158 (GPU / lavapipe) and 156 / 164 of the game's 273 moved, every one
  nearer Blender or the same but the figure mode's geared figure and the gear's swing (an edges' mean a thousandth more,
  no pixel), two assemblies' inside pixels (1–2 more, their edge pixels 18 to 29 fewer) and the dark elf's race view's
  (3 → 4 of 27 on the GPU); no ink comparison moved
  (`Docs/Game/Hero.md`, "The posed normals", has the list). `CornerNormalsTests` (the test model `normals.glb` against Blender's
  `Golden/normals-*.json`, `evaluate_normals.py`; the triangle lit at its corners). The cost: 16 geared figures at 1080p +0.13 ms on the GPU (1.67 → 1.80, +8 %) and +8 ms on lavapipe (426 →
  434, +2 %), most of it the normals pass; a geared figure's skinning data +295 KB.
- **GM2-P50's task (2026-12-03, the branch `gm2-ink-contact`; `Docs/Game/Hero.md`, "How it works", "The figure joined
  for Freestyle").** The Merfolk Saltbraid's owed ink comparison (unlike ink 9.66 %) was the reference harness's, not
  the engine's: `bake_model`'s join of a figure for Freestyle was cancelled for the lizardman's and the Merfolk's bodies
  ("Ink lines in Blender": the importer's bone shape as the join's target), so each of their parts was a Freestyle shape
  of its own and a part over another part was outlined at 3 px where the engine draws the 1.8 px inner line. The harness
  fixed (a cancelled join stops the run); 22 ink references made again (the two races' assembled samples and carousel
  views), the other 467 files of the references byte-equal (all 533 on the tree rebased on step 9e, its Half-Beast and
  Goliath never affected); no engine code changed, so no other comparison and no cost
  moved; the Saltbraid 9.66 → 0.68 % unlike ink on both drivers, the two races' worst now 0.87 %. The user's Q86 kept the
  thin line the game draws.
- **GM2-P51's task (2026-12-03/04, the branch `gm2-shader-build`; "The shaders' build" above; `Docs/Game/Hero.md`, "How it
  works", "The shaders' build").** No build runs stale compiled shaders any more: the engine's build compiles them by
  content before it embeds them, and the tests stop before any GPU work when the embedded ones aren't the sources'. No
  shader, limit or picture changed: the compiled bytes are main's, byte for byte, in `Shaders/Bin`, in the engine and
  in the four packages.
- **GM2's Q90 and Q82 (2026-12-04, the branch `gm2-races`; "Cel shading at each sample" and "Reference harness", "Q82's
  tightening" above; `Docs/Game/Hero.md`, "How it works", "Q90 and Q82").** The cel-shaded meshes shaded at each sample
  where the device can (the band a hard step there, the ink's record and the hatching from the pixel's centre), once per
  pixel as before where it can't; terrain and water as they were. The line the band drew down the lizardman's legs gone;
  every shading comparison nearer Blender or the same, no line comparison moved; 20–30 % on a cel view's frame on the
  PC's GPU. Then the four limit sets past M6's tightened on the corrected pictures by the user's Q82.
- **GM3 step 6 (2026-12-06, the branch `gm3-step6`; "New-style models, how they're drawn", "Own shadows, how they're
  made" and "New-style glow, how it's made" above; `Docs/Game/Arms.md`, "How it works", step 6).** New-style models
  (the anime look's): each material's tones, band edge, hard highlight and glow; the new-style ink `#43282a` and lines
  where materials meet (Q25); their own shadows on every view from one sharp map (6b; old-style figures unchanged, Q26;
  an item in an old-style hand shadowed by its whole group, Q27); GM3 step 9's glow screened over everything (6c, Q28,
  GM3-P60). Nine new reference scenes held to Blender under M6's limits on both drivers, no limit changed; GM2's look,
  the lizardman's glow and every old-style reference unchanged. The new-style scenes' measures, the same on both
  drivers: at most 4 inside pixels off by more than 16, the shadows' difference left over 1.1–9.3 %, at most 8 stray
  edge pixels ("Own shadows, how they're made"); the glow half a level under Blender on average over the thin rune's
  halo ("New-style glow, how it's made").
- **GM5 step B2 (2026-12-23; "GPU skinning, how it's done", "Shadows, how they're made" and "Skinned meshes and shadow maps,
  what they cost" above).** A mesh in a pose skinned once a frame for all its primitives, passes and views; each shadow map
  draws a mesh once, and only if it can fall there. No picture, shader or limit changed. Owed: the times on the PC.
- **GM4 step B6, part 1 (2026-12-25, the branch `gm4-renderer`; "Instances", "What a view leaves out" and "Instances, what they
  cost" above).** One thing drawn at many places in one call, in every pass; items and instances out of the camera's view left
  out; the shadow maps fitted to instances and to bounds given with an item. No picture of the game changed: the 1,716 that
  the engine's and the game's 3D tests read back are the same, byte for byte, before and after, and so is the SPIR-V of the 34
  shader stages there were. No limit changed.
