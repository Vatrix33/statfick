namespace Statventure.Tests.Render3D;

/// <summary>
/// The limits a render is held to against Blender's (Docs/Renderer-3D.md, "Reference harness"): the shading's
/// on the geometry's edges and inside surfaces (<see cref="Render3DReferenceTests.CompareShadowed"/>) and the ink
/// lines' (<see cref="Render3DReferenceTests.CompareInk"/>). <see cref="M6"/> is M6's, measured over the test
/// scenes, for every scene but a detailed stage or figure (<see cref="DetailedFigure"/>, GM2 step 4a: the humanoid
/// family's figures; the race carousel's live figures at their true sizes: <see cref="CarouselFigure"/>, Q89) or a race
/// emblem (<see cref="Emblem"/>, GM2 step 10; the carousel's live emblem: <see cref="LiveEmblem"/>, GM2 step 11).
/// <see cref="DetailedStage"/> (Docs/Scene.md, S7-12) is set from
/// the measurement of Ji'ruan's stage (step 7's ink study), where two things part the engine from Freestyle
/// that M6's scenes don't have: Freestyle drops the far scenery's sub-pixel detail (bark, branches and foliage
/// 30 m away: about 56 % of the extra lines), and it draws no line where separate objects meet or rest in each
/// other, where M6's rule outlines every model against anything else (trunks, roots, rocks and plates standing
/// in the ground, leaves lying on it: about 31 %). It widens only what those make differ; a line the engine
/// misses fails as under M6.
/// </summary>
internal sealed record ReferenceLimits
{
    /// <summary>Freestyle line pixels (coverage ≥ 0.5) without an engine line pixel within one pixel, as a share of them.</summary>
    public double Missed { get; init; } = 0.02;
    /// <summary>Engine line pixels without a Freestyle line pixel within one pixel, as a share of the engine's.</summary>
    public double Extra { get; init; } = 0.03;
    /// <summary>The engine's total ink off Freestyle's, as a share of Freestyle's.</summary>
    public double TotalInk { get; init; } = 0.1;
    /// <summary>The mean coverage difference over pixels either inks.</summary>
    public double Coverage { get; init; } = 0.12;
    /// <summary>Freestyle line pixels whose 7×7 pixels about them hold 0.75 to 1.33 times less or more of the engine's ink than Freestyle's, as a share of them.</summary>
    public double Unlike { get; init; } = 0.03;

    /// <summary>On the geometry's edges (as the engine draws the scene without shadows), one pixel in this many of the frame may differ beyond <see cref="Render3DReferenceTests.Compare"/>'s rule.</summary>
    public int StrayEvery { get; init; } = 10000;
    /// <summary>A scene without shadows (Render3DReferenceTests.Compare with a profile): one pixel in this many of the frame may be an inside pixel off by more than 2 levels (M6: none).</summary>
    public int InsideEvery { get; init; } = int.MaxValue;
    /// <summary>A scene without shadows: one pixel in this many of the frame may be an edge pixel off beyond 0.7 of its contrast and 8 levels (M6: none).</summary>
    public int EdgeEvery { get; init; } = int.MaxValue;
    /// <summary>The mean difference over edge pixels, in levels.</summary>
    public double EdgeMean { get; init; } = 4;
    /// <summary>Inside surfaces, the share of pixels that may differ by more than 16 levels.</summary>
    public double FarInside { get; init; } = 0.002;
    /// <summary>Inside surfaces, the summed difference from Blender as a share of the summed difference between Blender and the render without shadows.</summary>
    public double LeftOver { get; init; } = 0.1;
    /// <summary>
    /// <see cref="LeftOver"/> is judged only where the shadows' own difference (Blender's from the render without shadows)
    /// averages at least this many levels over the pixels inside surfaces (M6: wherever there is any; the item pictures,
    /// where an item's own shadows may be nearly none in view: <see cref="ItemPicture"/>).
    /// </summary>
    public double ShadowFloor { get; init; }

    /// <summary>M6's limits (Render3DReferenceTests' comments give what each was measured at).</summary>
    public static readonly ReferenceLimits M6 = new();

    /// <summary>
    /// Detailed stages (S7-12): measured on Ji'ruan's stage (600 × 340) at its six sampled times on the PC's GPU
    /// and on lavapipe (2026-11-05, against the goldens rendered with the harness's halo rule, S7-8); each limit
    /// widened is the worst measured plus a margin of about a twentieth of it, rounded. The rest stay M6's: missed
    /// lines (measured 0.63–1.21 %), the edges' mean (0.8–1.5 levels), pixels inside surfaces off by more than 16
    /// (at most 7 of 77,000–109,000) and the shadows' difference left over (3.5–6.8 %). Approved by the user as
    /// set (2026-11-05, S7-13).
    /// </summary>
    public static readonly ReferenceLimits DetailedStage = M6 with
    {
        // Measured 8.98–11.91 % (the far and back trees' detail and the outlines where objects meet; worst at 2.5 s on the GPU).
        Extra = 0.125,
        // Measured 5.94–7.97 % (the same lines: Freestyle has fewer of them about its own).
        Unlike = 0.085,
        // Measured 7.23–10.08 % more ink than Freestyle's (worst at 2.5 s on the GPU).
        TotalInk = 0.105,
        // Measured 0.152–0.167.
        Coverage = 0.175,
        // Measured 63–246 pixels of 204,000 (one in 829; the ground at trunk bases, the plates, the mid trees, the
        // king): one in 800 allows 255.
        StrayEvery = 800,
    };

    /// <summary>
    /// Detailed figures (GM2 step 4a; Docs/Game/Hero.md, "How it works", step 4a, "The detailed figures' limits"): the
    /// humanoid family's figures in the game's look (HumanoidReferenceTests' scenes, 360 × 480 and the 320 × 320
    /// close-ups; the game's assembled looks and the sheet's and the maker's live figures are held to them too), measured
    /// on the PC's GPU and on lavapipe; a limit stays widened only where a scene measures past M6's, at the worst plus
    /// about a tenth, the rest M6's. First set on 2026-11-16 (the user's Q55, "approve the limits now, refine the lines
    /// after"), then tightened after GM2's ink task (the user's Q58 and Q60, 2026-11-18: each sample's sheet, a covered
    /// edge hidden as Freestyle hides it, the meshes' silhouettes; Docs/Renderer-3D.md, "Feature edges, how they're
    /// drawn"), and once more after the last race (the user's Q82) on the cel shading at each sample (the user's Q90,
    /// 2026-12-04: the band a hard step at each sample, as Blender's; Docs/Renderer-3D.md, "Cel shading at each sample"),
    /// over the 133 samples (266 measures). What still parts the engine from Blender here: MSAA's edges on the
    /// figures' many small forms, and lines Freestyle judges by a long edge's middle where the engine sees them pixel by
    /// pixel (the sword's and the shield's seen from the side). M6's: missed lines (measured 0–0.24 %), extra lines
    /// (0–1.82 %), the mean coverage difference (0.050–0.098), the total ink (0.1–6.55 % off Freestyle's) and the
    /// edges' mean (1.38–2.90 levels).
    /// </summary>
    public static readonly ReferenceLimits DetailedFigure = M6 with
    {
        // Measured 0–4 inside pixels off by more than 2 levels (23 before Q90); the worst share 4 of 102,400 (the woman's
        // close-up with twin braids, assembled, both drivers; one in 25,600): one in 23,000 allows 4 there, 7 in a full view.
        InsideEvery = 23000,
        // Measured 0–152 edge pixels beyond; the worst share 111 of 172,800 (the man geared, assembled, on the GPU; 108 on
        // lavapipe; one in 1,557): one in 1,400 allows 123 there, 73 in a close-up.
        EdgeEvery = 1400,
        // Measured 0.02–7.56 % (the woman geared from the side, both drivers: the sword's and the shield's lines; 12.71 %
        // before the ink task).
        Unlike = 0.083,
    };

    /// <summary>
    /// The race emblems (GM2 step 10; Docs/Game/Hero.md, "How it works", step 10; EmblemReferenceTests' nine medallions at
    /// 640 × 640 from the pictures' camera, 5° up, each on two grounds): M6's limits with six widened, each the worst
    /// measured on the PC's GPU and on lavapipe plus about a tenth: three for the lines, the user's Q70 ("Accept for now,
    /// fix the engine later", 2026-11-21), and the shading's stray pixels and unlike ink, which until Q82 were the detailed
    /// figures', tightened to the emblems' own measures by Q82's rule on the cel shading at each sample (the user's Q90,
    /// 2026-12-04). What parts the engine from Blender: the engine draws a line along the top of every raised outline,
    /// where its side, seen nearly edge-on, rises from the field or from the outline under it; no mesh edge runs there, so
    /// Freestyle draws none (the engine "can't tell two surfaces crossing from a silhouette": Docs/Renderer-3D.md, "Ink
    /// comparison"). An engine task is to stop that line (Docs/Game-Plan.md, "Engine items the port will meet"); then these
    /// are measured again and tightened. M6's: the edges' mean (measured 2.97–3.80 levels) and missed lines (0–1.54 %).
    /// </summary>
    public static readonly ReferenceLimits Emblem = M6 with
    {
        // Measured 0 inside pixels off by more than 2 levels on the GPU, 1 of 409,600 in each on lavapipe (a rim bead's;
        // 20–34 before the GM2 normals task): one in 370,000 allows 1.
        InsideEvery = 370000,
        // Measured 17–28 edge pixels beyond (the dwarf's, 26 on the GPU and 28 on lavapipe, of 409,600): one in 13,000
        // allows 31.
        EdgeEvery = 13000,
        // Measured 5.50–13.02 % (the Half-Beast's claw marks on lavapipe; 12.77 % on the GPU).
        Extra = 0.143,
        // Measured 6.01–16.95 % more ink than Freestyle's (the Half-Beast's, on the GPU).
        TotalInk = 0.186,
        // Measured 0.097–0.140 (the Half-Beast's).
        Coverage = 0.154,
        // Measured 0.09–4.03 % (the dark elf's, 4.02 % on the GPU).
        Unlike = 0.044,
    };

    /// <summary>
    /// The carousel's live emblems (GM2 step 11; Docs/Game/Hero.md, "How it works", step 11; LiveViewReferenceTests' nine
    /// scenes at 640 × 640 by step 10's pictures' camera, 5° up, the user's Q80, under the emblem's own light from the
    /// front, Q79, the pose 1 s into the sway, 24.7° to the right; the manager's GM2-P47 the size): M6's limits with seven
    /// widened, each the worst measured on the PC's GPU and on lavapipe plus about a tenth: the missed lines, the user's Q81
    /// ("Accept for now, as before", 2026-11-22), and the rest, which until Q82 were the emblems', tightened to the live
    /// emblems' own measures by Q82's rule on the cel shading at each sample (the user's Q90, 2026-12-04). What parts the
    /// engine from Blender in the turned medallion: Freestyle draws a contour where a raised inner wall or the edge of a lit
    /// crescent is seen nearly edge-on (the dark elf's eclipse crescent: the engine draws none there), joined to the engine
    /// task the user accepted with Q70 (Docs/Game-Plan.md, "Engine items the port will meet": the engine's lines on raised
    /// relief); then these are measured again and tightened. (The rim's beads' single pixels inside the gold at the light's
    /// band edge, 82–120 inside pixels and Q81's other widened limit, went with the band shaded at each sample.) M6's: the
    /// edges' mean (measured 2.92–3.46 levels).
    /// </summary>
    public static readonly ReferenceLimits LiveEmblem = M6 with
    {
        // Measured 0–2 inside pixels off by more than 2 levels of 409,600 (the dwarf's, 1 on the GPU and 2 on lavapipe;
        // 82–120 before Q90): one in 180,000 allows 2.
        InsideEvery = 180000,
        // Measured 12–36 edge pixels beyond (the Goliath's, 34 on the GPU and 36 on lavapipe): one in 10,000 allows 40.
        EdgeEvery = 10000,
        // Measured 0.01–3.28 % (the dark elf's crescent contour, the same on both drivers).
        Missed = 0.036,
        // Measured 6.34–8.97 % (the lizardman's, on lavapipe; 8.71 % on the GPU).
        Extra = 0.099,
        // Measured 4.85–11.12 % more ink than Freestyle's (the elf's, on the GPU).
        TotalInk = 0.122,
        // Measured 0.102–0.125 (the dark elf's).
        Coverage = 0.137,
        // Measured 1.73–6.80 % (the dark elf's, both drivers).
        Unlike = 0.075,
    };

    /// <summary>
    /// The item pictures (GM3 step 14; Docs/Game/Arms.md, "How it works", step 14; ItemPictureReferenceTests' ten scenes:
    /// each of five stand-ins' still, its scene at four times its 106 px, and its details' picture at its box at 1.65, on
    /// the boxes' dark ground, in the pictures' own light): M6's limits with three widened and one added, each the worst
    /// measured on the PC's GPU and on lavapipe (2026-12-13; the same on both to a tenth) plus about a tenth. What parts
    /// the engine from Blender: on the thin limbs, blades and rims seen against the dark ground the pixels along the
    /// edges weigh more in the edges' average, where the engine's MSAA and Blender's filter smooth an edge differently (as
    /// <see cref="CarouselFigure"/>'s); and an item's own shadows in its picture are a few small patches (the sceptre's
    /// head, the breastplate's rims), where the fringes' sampling weighs more against the shadows' whole. Set by the step
    /// (worker-rules: a new test's limits), shown to the user with the step's report. M6's: the lines (measured at most
    /// 2.43 % unlike, 0.67 % missed, 0.95 % extra, 2.2 % off the total ink, 0.064 coverage), the inside pixels off by
    /// more than 16 (at most 102 of 175,626) and the stray edge pixels of the pictures without own shadows in view (none:
    /// the user's Q330, 2026-12-19, "Narrow it back"; widened to one in 160,000 for the breastplate's still and its one
    /// such pixel until GM3 step 18 made the plate again on the raised bust, where it shades itself and is compared with
    /// its shadows: a limit stays widened only where a sample measures past M6's; measured 2026-12-19, all ten pictures
    /// are compared with their shadows, so the limit judges none of them now).
    /// </summary>
    public static readonly ReferenceLimits ItemPicture = M6 with
    {
        // Measured 3.5–6.0 levels (the bow's details, its limbs against the ground; both drivers).
        EdgeMean = 6.6,
        // Measured 0–12 edge pixels beyond of 76,593–179,776 (the sceptre's details, 12 of 76,593, one in 6,383): one in
        // 5,800 allows 13 there.
        StrayEvery = 5800,
        // Measured 3.9–12.8 % where judged (the sceptre's still on lavapipe, 12.1 % on the GPU).
        LeftOver = 0.14,
        // The shadows' own difference averages 0.0008–0.034 levels a pixel inside surfaces in five of the ten (their
        // left over 5.6–100 % of next to nothing: the sword's still has 134 levels in all over 170,997 pixels), 0.30
        // and 0.46 in the sceptre's still and the breastplate's details: judged from 0.1. (The bows' two and the
        // breastplate's still had no own shadow in view at GM3 step 14 and were compared as scenes without shadows; on
        // 2026-12-19 all ten have some, the bows' 15 and 13 pixels and the breastplate's still 2 since step 18's plate: Q330.)
        ShadowFloor = 0.1,
    };

    /// <summary>
    /// The race carousel's live figures (GM2 step 11 with the user's Q83: every race at its true size among the races',
    /// LiveViewReferenceTests' <c>live-races-*</c> samples, the human's at 1 and 1.65 and each other race's at 1): the
    /// detailed figures' limits with the edges' mean widened, the user's Q89 ("Own limit for carousel figures", 2026-12-03),
    /// the worst measured on the PC's GPU and on lavapipe plus about a tenth, tightened by Q82's rule on the cel shading
    /// at each sample (the user's Q90, 2026-12-04). Why: drawn at its true size the hobbit's figure is 42 % of the panel's
    /// height (it filled 90 % before), and on a figure so small the pixels along the edges of fine features (its curls,
    /// its eyes, its furry feet) weigh more in the edges' average, where the engine's MSAA and Blender's filter smooth an
    /// edge differently; the two pictures match. The rest are DetailedFigure's. The sheet's and the maker's figures and the
    /// assembly samples stay under <see cref="DetailedFigure"/>.
    /// </summary>
    public static readonly ReferenceLimits CarouselFigure = DetailedFigure with
    {
        // Measured 1.98–4.01 levels (the hobbit's, 4.01 on lavapipe and 3.99 on the GPU; 4.4 on both before Q90, 3.4 when it
        // filled the panel): 4.4 allows it.
        EdgeMean = 4.4,
    };

    /// <summary>
    /// The forged items' parts alone (GM3 step 18; Docs/Game/Arms.md, "How it works", step 18; PartReferenceTests' 235
    /// sheets, every model of the two part families' packs, orthographic, the long side 640 px, each item lying 3° off the
    /// sheet's axes): M6's limits with seven widened, each the worst measured on the PC's GPU and on lavapipe plus about a
    /// tenth, by the rule of GM2's Q55, Q70 and Q81: the user's Q157 ("One parts set", 2026-12-13). Measured after the
    /// faces that lay in one plane were stood 0.2 mm apart (the manager's call of the same day; before, the Hearthforge
    /// dagger's sheath ends gave 72 inside pixels of 249,600). What parts the engine from Blender on the sheets: the
    /// inscriptions' glyphs and the settings' filigree are finer than a pixel there, and the engine's MSAA and Blender's
    /// filter smooth them differently (the edges, the unlike ink); the engine outlines each piece where a part's pieces pass
    /// through each other and Freestyle draws no line there (Outlaw's nails and plates, Dwarven's bands, a panel in its
    /// handle: the extra lines, the total ink, the coverage; the engine item of the stages and the emblems). M6's: the
    /// missed lines (measured 0–1.64 %, Outlaw's metal club on lavapipe).
    /// </summary>
    public static readonly ReferenceLimits Part = M6 with
    {
        // Measured 0–26 inside pixels off by more than 2 levels; the worst share 26 of 323,840 (the Church of Talos's wand
        // handles, both drivers; one in 12,455): one in 11,000 allows 29 there.
        InsideEvery = 11000,
        // Measured 0–555 edge pixels beyond; the worst share 555 of 300,800 (the Vampiric hand on round staffs, on
        // lavapipe; 552 on the GPU; one in 542): one in 490 allows 613 there.
        EdgeEvery = 490,
        // Measured 0.4–4.24 levels (the Abyss flail's chain, both drivers).
        EdgeMean = 4.7,
        // Measured 0–11.90 % (Outlaw's metal club, on lavapipe; 11.15 % on the GPU).
        Extra = 0.131,
        // Measured 0.01–11.94 % more ink than Freestyle's (Dwarven's wand handles, on the GPU; 11.86 % on lavapipe).
        TotalInk = 0.131,
        // Measured 0.058–0.166 (Outlaw's metal club, both drivers).
        Coverage = 0.183,
        // Measured 0–15.07 % (the Elven hand on Dwarven wand handles, on the GPU; 15.04 % on lavapipe).
        Unlike = 0.166,
    };

    /// <summary>
    /// The armour and the clothing worn (GM3 step 18's batches 2a to 2c; Docs/Game/Arms.md, "How it works", step 18;
    /// GarmentReferenceTests' 47 sheets, each heavy and clothing type and the light armour by each maker on one fit body,
    /// the five rarity steps from the front at three-quarters and from behind, 1600 px wide): M6's limits with three
    /// widened, each the worst measured on the PC's GPU and on lavapipe plus about a tenth, by the rule of GM2's Q55, Q70
    /// and Q81: the user's Q210 ("Own set each", 2026-12-14). The worst are the chainmail's (its rings finer than a pixel
    /// on the sheets, which the engine's MSAA and Blender's filter smooth differently), a highlight on a mail skirt (the
    /// user's Q342, 2026-12-21) and the edges' mean of the splint mail and the clothing. Measured on the remade armour
    /// (2026-12-22). M6's: unlike ink (0.24–2.95 %, the Hearthforge full plate on the slender man, on lavapipe; 2.92 % on
    /// the GPU; 3.18 % until Q343 took its hidden rolls away), missed lines (0–0.06 %), extra lines (0.05–2.59 %, the same
    /// sheet on lavapipe), the total ink (0.38–7.68 % off Freestyle's, the Dwarven chainmail on the strong man, lavapipe)
    /// and the coverage (0.080–0.110, Outlaw's light armour on the strong man, both drivers).
    /// </summary>
    public static readonly ReferenceLimits Garment = M6 with
    {
        // Measured 0–157 inside pixels off by more than 2 levels; the worst share 157 of 1,849,600 (the highlight on the back
        // of the Roundtable full plate's mail skirt on the average woman, on lavapipe; 123 on the GPU; one in 11,781): one
        // in 10,500 allows 176 there (the user's Q342; one in 17,500 before the remakes).
        InsideEvery = 10500,
        // Measured 247–2,493 edge pixels beyond; the worst share 2,493 of 1,510,400 (the Dwarven chainmail on the strong man,
        // on the GPU; 2,426 on lavapipe; one in 606; 2,536 before the remakes): one in 540 allows 2,797 there.
        EdgeEvery = 540,
        // Measured 2.4–4.8 levels (the Boreal Bolt robe on the slender woman, both drivers; of the heavy armour 4.6, the
        // Church of Talos's splint mail on the slender woman).
        EdgeMean = 4.8,
    };

    /// <summary>
    /// The shields (GM3 step 18's batch 2a, Outlaw's with the remakes; GarmentReferenceTests' 18 sheets, each shield type by
    /// each maker, the five rarity steps with a wooden face and with a metal one, the long side 640 px): M6's limits with six
    /// widened, each the worst measured on the PC's GPU and on lavapipe plus about a tenth, the user's Q210 ("Own set each",
    /// 2026-12-14); the edges' mean, the extra lines and the coverage by Outlaw's buckler, the user's Q342 (2026-12-21).
    /// M6's: missed lines (measured 0–0.13 %) and the total ink (0.39–6.06 % off Freestyle's, the Hearthforge buckler on
    /// lavapipe).
    /// </summary>
    public static readonly ReferenceLimits Shield = M6 with
    {
        // Measured 0–3 inside pixels off by more than 2 levels; the worst share 3 of 313,600 (the Hearthforge kite shield,
        // on lavapipe; 1 of 266,240 on the GPU, its tower shield; one in 104,533): one in 90,000 allows 3 there.
        InsideEvery = 90000,
        // Measured 6–421 edge pixels beyond; the worst share 421 of 149,760 (the Hearthforge buckler, on the GPU; 418 on
        // lavapipe; one in 355): one in 320 allows 468 there.
        EdgeEvery = 320,
        // Measured 2.8–5.4 levels (Outlaw's buckler, both drivers; 4.7 of the others, the Roundtable kite shield).
        EdgeMean = 5.9,
        // Measured 0.01–3.81 % (Outlaw's buckler, on lavapipe; 3.77 % on the GPU).
        Extra = 0.042,
        // Measured 0.078–0.122 (Outlaw's buckler, both drivers).
        Coverage = 0.134,
        // Measured 0.10–4.29 % (the Hearthforge kite shield, on the GPU; 4.19 % on lavapipe).
        Unlike = 0.047,
    };
}
