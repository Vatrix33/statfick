# Arms and armour (GM3)

The game's third milestone (`Docs/Game-Plan.md`, GM3): every forged weapon, armour piece, caster and rune, the 37
masterworks and Exotics, the natural weapons, the 85 artifacts with the masterwork artifacts' level ramp and the 5 key
items, as records and rules held to the old game; the inventory, the item details, the paper doll's slots and Dev Mode's
catalogue; the item models in the anime style (GP-11, GM3-7), their pictures in the screens, the weapons and shields in
the hero's hands; and first, the engine part that swings hair, cloth, a little soft body and the races' tails (spring
bones: GP-11g–GP-11i, GM2's Q85). Written on 2026-12-04 (docs only, the branch `gm3-design` from `2c652631`) from two
surveys made that day for the manager, one of the rules, the data and the screens and one of the engine and the art,
each checked against the code of the old game and the port at `2c652631`; the user's detail round (Q1–Q16) and the
manager's decisions (GM3-P1–GM3-P38) were recorded the same day and the design and the steps made final, but for three
questions the manager asked with sample pictures he made, answered the same day ("Decisions", "The picture round"). The
surveys stay in the manager's scratch (`claude-work/gm3/design/rules-ui.md`, `engine-art.md`); what the design takes of
them is here.

Paths are relative to `engine/` unless they start with `old-game/`. "The old game" is `old-game/` on `main`, unchanged
since its last commit `63aeeeda` (2026-11-12), so the plan's line numbers in it still hold. Short names: FE
`old-game/scripts/forge-engine.js`, FA `old-game/scripts/forge-art.js`, SE `old-game/scripts/sprite-equipment.js`;
`app.js`, `combat.js`, `styles.css` and `index.html` are the old game's.

## Decisions

### The user's decisions for GM3 (2026-11-20)

Asked early at the user's request; in full, with the options not taken, in `Docs/Game-Plan.md`, GM3, "Decisions for
GM3". In short:
- **GM3-1** The item models made for close-up: each part modelled for the details and the shops, the same model small in
  a hand in battle.
- **GM3-2** The item pictures live 3D views of the item's own model in its materials and runes (how many are live:
  GM3-P19).
- **GM3-3** Each armour piece fitted to each playable body (the maker's 54) and each humanoid enemy body that wears forged
  armour (read for GP-11's time by Q1).
- **GM3-4, not the recommendation:** the Transformer the round copper shield everywhere.
- **GM3-5** Masterworks and Exotics without a design hint designed by the port from each one's name, effect and maker,
  shown as renders a few at a time for approval.
- **GM3-6** The user's word: the higher an item's rarity, the more fantasy its look (its "common and uncommon armors may
  look realistic" changed by GM3-7).

### The go and GM3-7 (the user, 2026-12-04)

- **The go for GM3: "Go ahead"** (the question tool, asked by the manager after GM2's tick the same day).
- **GM3-7 Armour and items in the anime style too** (the user's own words to the manager): "One change for the style of
  armors and items: They should also get a fitting style for the anime models". Then, asked with the question tool how
  that fits GM3-6: **"Rarity ladder stays, all anime (Recommended)"**: every armour piece and item is made in the anime
  style of the test models (clean shapes, two-tone shading, ink lines); common and uncommon are plain, grounded designs in
  that style; rare and above grow more fantastic, as GM3-6 says. (Not "Fantasy-anime at every rarity", which has no plain
  end.) How the ladder is built is O3's ("The picture round": one shape per part and maker, each rarity adding finish
  and pieces).

### The detail round (Q1–Q16, the user, 2026-12-04)

Asked by the manager with the question tool on 2026-12-04, from the two surveys' questions (their ids in brackets: E the
engine and art survey's, R the rules and screens survey's). One answer is not the recommendation: **Q15**. The options
not taken are the surveys' where the manager didn't word them anew (he did for Q1, Q2 and Q8; Q6 was asked anew with
Q1's fact).
- **Q1 Armour on the bodies until the rework (E6): "Fit models only (Recommended)".** Armour is fitted to the six fit
  bodies now (about 414 garments: 60 designs and 9 masterwork garments, on six bodies each) and to the reworked bodies
  later. Until then a hero's figure keeps its plain outfit (GM2's Q18); equipped armour counts in the rules and shows as
  its own picture; weapons and shields show in the hero's hands. It reads GM3-3 (a) for GP-11's time: the fit to the 54
  bodies comes with their rework. (Not "Also on the 54 old bodies": about 4,140 garments, packs about 620 MB, refitted at
  the rework; not "Rework hero bodies first".)
- **Q2 Weapons and shields per race (E17; the plan's open item from GM2's Q59): "Scaled to the race (Recommended)"**: one
  model, scaled by the race's size in the hand, as Q59 showed the sword and shield. (Not one size for every race; not
  small, medium and large models.)
- **Q3 Tails standing (E4): "Keeps its shape, swings (Recommended)"**: stiff enough to hold its approved shape and swing
  around it; on the ground only when the figure goes down. (Not heavy, lying on the ground behind a standing figure; not
  per tail kind.)
- **Q4 Runes on items (E21): "Glowing glyphs on the item (Recommended)"**: each fitted rune's glyph glowing on its slot
  on the part, as the plan's art list has it. (Not glowing dots as the old game, with glyphs on rune stones only.)
- **Q5 The Dev catalogue (R1): "Everything GM3 makes (Recommended)"**: besides the old "Forge: <type>" of the 23 weapon
  types, the artifacts and the key items, also the 12 armour types and the 37 masterworks and Exotics forged at the
  hero's level, and the 24 runes; Dev Mode only. (Not the same without the five Exotics; not the old catalogue as it is.)
- **Q6 The pictures' places (R2; asked with the fact that the figure wears no armour until the rework): "Rows, details
  and doll slots (Recommended)"**: a square picture in each inventory row (about 64 px) and each catalogue row (about
  44 px); the large one in the details; a small one in each filled slot of the paper doll. (Not without pictures in the
  doll's slots, the survey's recommendation before Q1's fact; not with the catalogue left as text.)
- **Q7 Motion (R3): "Details turn, rows still (Recommended)"**: the rows' and the slots' pictures still, at a fixed
  three-quarter view; the details' picture turning slowly. (Not all still; not a row's picture turning while it is
  hovered or selected.)
- **Q8 An armour piece's large picture (E20): "On a plain mannequin (Recommended)"**: the piece worn by a tailor's dummy
  of the hero's sex and build: the fit body in one neutral tone, no face or hair. The small pictures (rows, slots) show
  the piece alone. (Not "The piece alone"; not "On the anime figure", which needed painted faces in the engine now.)
- **Q9 What a modder can change of the forge (R4): "Tables as data, formulas fixed (Recommended)"**: makers, materials,
  shapes, armour parts, weapon and armour types, stones, inks, runes, masterworks and natural weapons as records; the
  formulas' constants (rarity and tier odds, prices, slot levels and chances, name prefixes) as code, balance GM17's. (Not
  a forge settings record of the constants besides; not only masterworks, artifacts and key items as records.)
- **Q10 The checks on the forge's records (R5): "Only what the ids need (Recommended)"**: unique 2-letter maker codes;
  unique 3-letter material, stone, ink and rune codes; references that exist; a masterwork's shapes among its type's;
  fixed slots at most 4; no limits on the numbers. (Not ranges on the numbers within the old tables' extremes.)
  *Corrected 2026-12-04 (the manager, told to the user):* "a masterwork's shapes among its type's" read literally (each
  place the type's own shape) refuses four of the old game's masterworks: Stunted Sword (a longsword with a short blade),
  Bloody Mary (a spear with a crossguard and a long handle), Quasar Jet (a longsword with a pommel) and Tidepiercer (a
  lance with a crossguard). The check is the role rule: each of a weapon masterwork's three places holds a shape of the
  role of the type's part there (head, guard, handle, body or string), none where the type has no part (the
  quarterstaff's third); a staff's or wand's masterwork has no shapes; an armour masterwork's three are its type's parts
  in their places. FE's decode reads a masterwork's id so (1483–1495); all 37 pass it (GM3 step 3).
- **Q11 Missing items (R6): "Kept, shown as unavailable (Recommended)"**: an id whose data isn't loaded stays in the pack
  and the slot, shown as "Unavailable" with "This item's data isn't loaded: a mod that adds it may be switched off.",
  counting for nothing, whole again when the mod returns. (Not dropped silently when the character opens; not kept in the
  pack but taken off its slot.)
- **Q12 Long lists (R9): "Fix it in the engine (Recommended)"**: the engine item "The painter paints every row of a
  scroll container" done in GM3: rows outside a scroller's view are not painted; the screens make pictures only for rows
  in view. The user's go for that item. (Not the inventory making its rows only where seen, as the editor's list does;
  not nothing until a list is measured slow.)
- **Q13 Sounds (R7): "Five sounds (Recommended)"**, each approved by ear later: a weapon equipped (steel drawn), armour
  put on (leather and buckles), an artifact worn (a small chime), an item taken off, a piece forged in Dev Mode (an anvil
  strike); the star GM1's toggle, a refusal GM1's refusal. (Not two, equipped and taken off; not none new.)
- **Q14 The makers' logos (R8): "Keep the old marks (Recommended)"**: the 11 inline SVG marks at 16–46 px, as the old
  windows have them. (Not redrawn in the anime style as pictures.)
- **Q15, not the recommendation: the doll's filled slots (R11): "Compact"**: the item's name, rarity and three key
  numbers (a weapon's Power, Accuracy and Crit chance; armour's Armor, Evasion and Level; an artifact's description), with
  its small picture (Q6) and "Remove"; the rest in the tooltip. Captures are shown to the user before tests. (Not "As the
  old game", the recommendation: name, logo, rarity, "Remove" and every stat in two columns, about 330 px tall for a
  forged weapon, with parts and runes in the tooltip.)
- **Q16 Collision (E5): "Body and ground only (Recommended)"**: the swinging pieces collide with the head, neck, trunk,
  arms and legs and with the ground; not with shields or held items. (Not the body with the shield and large held items.)

### The picture round (O1–O3, the user, 2026-12-04)

Asked by the manager with the question tool on 2026-12-04, four questions in one round (O3 as two), with the sample
pictures he made for them that day in Blender 5.2 (step 4). Every answer is the recommendation. The samples are scratch
on the PC, not in the repo (`/var/home/Vatrix33/.cache/stat-fick-build/claude-work/gm3/samples/`, made by the scripts
`itemkit.py`, `sword.py`, `artifact.py`, `armour.py`, `export_item.py`, `compose.py` and `sheets.py`; the sheets the
user saw in `samples/for-user/`): sketches for the questions, not the final models, which are steps 9, 13 and 19's.
- `1-sword-ladder.png`: a Roundtable longsword from common to legendary (Iron, Damascus Steel, Blacksteel, Vulcan Alloy,
  Star Metal), one shape, each rarity adding finish and pieces: a plain bar guard and a wheel pommel; a middle plate,
  ferrules and a rimmed pommel; gilded lily ends, a gilded fuller and a blue stone; a crown with glowing stones; the
  table's ring with twelve stones.
- `2-sword-shapes.png`: the same ladder with the blade's own outline changing by band.
- `3-sword-makers.png`: the rare longsword by Roundtable, Elven and Hellmade.
- `4-amulet.png`: one amulet in the four artifact rarity styles.
- `5-armour-ladder.png`: a Roundtable full plate at the five rarities on the average woman fit body as a plain mannequin
  in a warm light grey (lit `#e7e0d4`, shadow `#b5abae`; GM3-P46).
- `6-hero-with-new-sword.png`: a GM2 hero, rendered through `make-humanoid.sh assemble` in the look "Ember, hearth",
  holding GM2's sample sword; then a new-style sword in the study's bright tones with its own shadow tones and no
  hatching; then the same sword toned to the game's look and hatched.
- `7-ink.png`: the hilt with the warm brown ink `#43282a` and lines where materials meet; with the game's black ink and
  such lines; with black ink and no such lines, as the engine draws today.
- `8-own-shadows.png`: the average fit woman with and without shadows cast on herself.

The answers:
- **O1 How new-style items look beside the old-style heroes until the rework (E12, E14): "The study's look
  (Recommended)"**: bright tones with each material's own shadow tone, no hatching, warm brown ink, lines where
  materials meet; everywhere, also in an old-style hero's hand, where the item stands out a little beside the old-style
  hero until the rework; nothing is made twice. (Not "Study's look, black ink": the same tones with the game's black ink
  and lines where materials meet; not "Toned in the hero's hands": the study's look in the items' own pictures, toned
  to the game's look with hatching in an old-style hero's hand until the rework; not "Toned everywhere": toned with
  hatching and black ink until the rework, then retuned.) *Facts:* the game's look "Ember, hearth" is dark and muted on
  a dark warm ground, its ink `#080605`, no lines where materials meet; the study's colours are bright and saturated,
  its ink a warm `#4a2a2c` (the elf's; the man's `#43282a`, `Docs/Game/Style.md`, "The palettes"), with lines at
  material boundaries; the heroes keep GM2's old-style bodies until the rework (GP-11), and hold GM3's weapons and
  shields (Q1).
  *Samples:* `6-hero-with-new-sword.png`, `7-ink.png`. *Sets going:* GM3-P16 (no hatching on new-style models) stands;
  step 6 makes the warm ink and the lines where materials meet for new-style models, the ink the study's (`#43282a` on
  the fit models and the samples), which the step confirms against `Docs/Game/Style.md`, reporting if the study's two
  inks (`#4a2a2c`, `#43282a`) need a choice; steps 9, 13 and 19 make the models in this look, once, and step 18 brings
  them in.
- **O2 New-style figures' own shadows (E13): "Yes, on every view (Recommended)"**: new-style figures (in GM3 the armour
  on the mannequin; later the reworked heroes) cast shadows on themselves, such as hair on the neck, an arm on the body,
  a shoulder plate on the chest, as in the study's pictures the user approved; engine work of medium to large size in
  GM3 (a sharp shadow map a view, about 16 MiB each, with care for thin hair). (Not "Only in close views": the item
  details, the sheet and the maker, not in battle; not "No, as today"; not "Decide at the rework".) *Facts:* figures
  receive no shadows (Decisions for M6); the survey's options were on every view, only in battle, none. *Samples:*
  `8-own-shadows.png`. *Sets going:* step 6b is made (Decisions for M6 changed for new-style figures); what it leaves
  open is the step's to report with options, not to decide: whether old-style figures (GM2's heroes, until their
  rework) keep receiving no shadows (the question was about new-style figures, and a look the user approved is not
  changed without their word), and how an item in an old-style hero's hand is shadowed.
- **O3 How the rarity ladder is built, and whether each part follows the item's rarity or its own material's (E16,
  E16b)**, asked as two questions:
  - **How the ladder is built: "One shape, more finish (Recommended)"**: one shape per part and maker; each rarity adds
    finish and pieces (uncommon trim, rare the maker's motif and a stone, epic a larger motif and faint glow, legendary
    glowing parts); the maker stays recognisable at every rarity; about 1.5 times the triangles. (Not "A shape per
    band": three shapes per part and maker, plain for common and uncommon, fantastic for rare and epic, high fantasy for
    legendary, three times the models; not "A shape per rarity": five times the models.)
  - **Which rarity shapes each part: "The item's rarity (Recommended)"**: every part is shaped by the item's rarity; a
    part's own material only gives its colours (a legendary blade with an iron guard gets the legendary guard, in
    iron); one look per item. (Not "Each part's own material": a common-material guard on a legendary blade looks
    common.)

  *Facts:* a weapon's rarity is its main part's material's (FE 74–75; a caster's its handle's, 123), the guard and the
  third part have materials and rarities of their own; the old art changes only colours by rarity. *Samples:*
  `1-sword-ladder.png`, `2-sword-shapes.png`, `3-sword-makers.png`, `4-amulet.png`, `5-armour-ladder.png`. *Sets going:*
  steps 9, 13 and 19 model one shape per part and maker with the rarity's added finish and pieces, every part shaped by
  the item's rarity and coloured by its own material; step 11's composite items pick each part's variant by the item's
  rarity and its colours by the part's own material; how many models the finish and pieces make is worked out by step
  9's first batch ("What GM3 makes, with counts").

### Questions from the steps (Q17–Q343 and Q383, the user, 2026-12-05 to 2026-12-23)

Asked by the manager with the question tool, Q17–Q19 on 2026-12-05 with step 9's first batch, Q20 the same day when he
built the hands Q17 chose, Q21–Q23 on 2026-12-06 with Dwarven's, Elven's and Boreal Bolt's sets, on sheets he made
for them in Blender 5.2 (scratch on the PC, not in the repo: `/var/home/Vatrix33/.cache/stat-fick-build/claude-work/
gm3/step9/for-user/`), Q24 the same day with step 2's comparison sheets (scratch, `claude-work/gm3/step2/approval/`).
Q17 not the recommendation; Q18–Q24 the recommended option. Recorded in `Docs/Game-Plan.md`, "Decisions for GM3",
too. Q25–Q28 on 2026-12-06 from step 6's report, on its pictures (scratch: `claude-work/gm3/step6/approval/`, the
engine's renders beside Blender's), Q29 on 2026-12-07 with Abyss's set (step 9's sheets) and Q30 the same day from
step 6's glow pictures; all the recommended option. Q31 on 2026-12-07 with step 5's films of the test garments
(`claude-work/gm3/questions/Q31-garments.png`, the films in `claude-work/gm3/step5/approval/hinge/`); Q40–Q42 on
2026-12-11 with step 5's films and measures of the faults (the films and stills in `claude-work/gm3/step5/exp/films/`),
Q43 and Q44 the same day with the measures of Q42's split, Q70 and Q71 the same day with step 5's approval films made
again (`claude-work/gm3/step5/approval/`, the approved ones of 2026-12-07 beside them in `approval/compare/`); Q31,
Q40–Q44 and Q71 the recommended option, Q70 an approval. Q72 and Q73 on 2026-12-11 from step 12's report, recorded with
it ("How it works", step 12). Q89–Q95 on 2026-12-12 with step 15's approval captures (scratch on the PC:
`claude-work/gm3/step15/approval/`, the port beside the old game in `pairs/`, the differences and their reasons in
`differences.txt`), Q105 and Q106 the same day from its report on the fixtures; all the recommended option, Q89 an
approval. Q102–Q104 on 2026-12-12 from step 22's report, on its measures and its sheets of the six clips on five bodies
before and after (scratch: `claude-work/gm3/step22/approval/`), all three the recommended option, after Q72 and Q73. The
art steps' questions are grouped below the rest, by where they came from: Q32–Q39 and
Q45–Q63 on 2026-12-11 with step 9's last makers' weapon parts, the casters' parts, the club, the arrows and the weapons
in GM2 heroes' hands, Q64–Q69 and Q74–Q81 on 2026-12-11 and 12 with step 13's armour, and Q162–Q189 and Q197–Q209 on
2026-12-14 with step 13's again (the light armour of seven makers, the clothing frame's first questions), each on sheets
the manager made in Blender 5.2 (scratch on the PC, not in the repo: `claude-work/gm3/step9/for-user/` and
`claude-work/gm3/step13/for-user/`; "How it works", "The manager's art in scratch"). Not the recommendation among them
and step 13's last heavy makers' (below): Q34, Q35, Q47, Q58, Q60, Q61, Q66, Q67, Q75, Q79, Q86, Q88, Q107, Q112, Q115,
Q117, Q123, Q127, Q128, Q175, Q179, Q183, Q205 and Q206, and Q113 the recommendation with two more picked; Q33, Q74 and
Q130 are rejections and Q36 an approval on a condition, each in the user's words, and Q201, Q202 and Q204 the user's own
answers, quoted. Q82–Q84 on 2026-12-12 from step 11's first report (Q82 and Q83 the recommended option, Q84 not),
and Q96–Q101 the same day from step 16's report at its approval stop, on its pairs (the port beside the old game, both
themes, at 1 and 1.65; scratch: `claude-work/gm3/step16/approval/`), Q108–Q111 the same day from its report at its
pause (what the comparisons with Chromium found after the word), Q119 and Q120 on 2026-12-13 from its report "ready
for finals", Q121 the same day from the next one and Q129 from the one after, all the recommended option; step 11's and
step 16's are listed last, in that order. Q140–Q147 on 2026-12-13 at step 14's approval stop (GM3-P20), on its two
rounds of pictures (the stills in the rows', the slots' and the catalogue's boxes and the details' views in both
themes at 1 and 1.65, a bow lying, the motions, the emblems' light, the stills enlarged at two inks; scratch on the PC:
`claude-work/gm3/step14/approval/`), all the recommended option; listed after step 16's. Q158–Q160 the same day from
step 14's report at its end, on its open questions, all the recommended option; listed after them. Q85–Q88, Q107,
Q112–Q118, Q122–Q128, Q130–Q132 and Q161 on 2026-12-12 to 14 with step 13's last heavy makers (the Church of Talos's
approval, Abyss's, Hearthforge's and Hellmade's armour), on the manager's sheets, recorded from his log with step 18's
second batch and listed after step 13's first; Q190–Q196 and Q210 on 2026-12-14 from step 18's second batch's reports,
listed after step 14's, all the recommended option.
Step 17's are listed last: Q133–Q137 on 2026-12-13 from its report on what Q5's
additions show (all the recommended option), Q149 and Q150 the same day at its approval stop, on its pairs (the port
beside the old game, both themes, at 1 and 1.65; scratch: `claude-work/gm3/step17/approval/pairs/`; both the
recommended option, Q149 an approval), and Q151–Q155 the same day, the five sounds picked by ear from three candidates
each (scratch: `claude-work/gm3/step17/sounds/`).
Q211–Q343, from 2026-12-15 to 21, come after them in four groups: step 13's clothing, its remade armour (on the
manager's sheets) and step 18's later batches (on its worker's reports), recorded with the remakes' commit from the
manager's record of the questions as asked. Q234, Q236, Q276 to Q280 and Q320 stand in the group they belong to, so the
numbers there jump. Not the recommendation among them: Q223, Q227, Q243, Q251, Q253, Q255, Q260, Q261, Q265, Q273, Q275,
Q276, Q279, Q280, Q282, Q284, Q286 to Q289, Q291, Q292, Q296, Q297, Q308, Q312, Q318 and Q324. In the user's own words:
Q221, Q234, Q235, Q244, Q281 and Q314; the user's own answers too, told in design words: Q257, Q271, Q303 and, beside a
picked option, Q307. Where a later answer changed an earlier one, the earlier names the one that holds.
Q383, on 2026-12-23, stands last: a change to an approved garment found by step 18's sheets. The numbers between are
step 19's and come with its record; one of them, Q382 (weapons held in the left hand), is still open here.
- **Q17 How the fit bodies' hands close on a weapon: "Modelled closed, as GM2's"** (step 9's finding; the sheet showed
  three ways side by side: as the bodies are now, the fingers one stiff piece modelled open; modelled closed as GM2's
  mitten hands; finger joints, a trial in which a holding hand is laid round its grip). The fit bodies' fingers and
  thumbs are modelled closed round a grip of 14.5 mm radius at the hand socket's place (the thumb round it from the
  wrist's side beside the forefinger); no engine work. As the option said, an empty hand is then a fist too. The option
  kept the fingers turned by the clips' one value, so that a tight hold (the clips' 85°) closed them through the grip;
  Q20 weights them to the hand instead, so that drawback no longer applies. The manager models the six bodies' hands
  again (the builder's `arm_mesh`, the arm's weights in `skeleton.py`); they come into the repo with step 5, which
  touches the fit bodies anyway; step 2's bodies land as they are, with the open hands. (Not "Finger joints
  (Recommended)": joints that follow the one keyed value, an engine feature, with the six bodies' hands reworked; not
  "Leave them open".) *Facts:* "How it works", step 2, "The fit hands' fingers".
- **Q18 The flail's chain: "Swinging by the springs (Recommended)"**: the flail's chain and ball, modelled as one rigid
  piece with its spiked ball, are a chain of spring bones in the item's model (step 1's springs), hanging and swinging in
  the hand and in every attack; step 9 (the manager) builds the item's rig. (Not "Rigid as modelled".)
- **Q19 Roundtable's weapons: "Approved (Recommended)"**: Roundtable's 20 weapon types at five rarities (the whole set at
  one scale, each type's ladder, in the fit bodies' hands; the pictures in GM2 heroes' hands come with the next batch)
  approved as the pattern for the other seven makers' weapons. Step 9 goes on with the other seven makers, the casters'
  parts and the pictures in GM2 heroes' hands. (Not "Approved with changes"; not "Not yet".)
- **Q20 Whether the clips still turn the closed hands' fingers: "B: fingers stay put (Recommended)"** (came up when the
  manager built the closed hands for Q17; the sheet showed two rows over six poses: a sword held standing relaxed, a
  two-handed hold, a one-handed swing, a two-handed swing, the empty hand in a swing, the string hand at a drawn bow;
  `for-user/24-closed-hands-question.png`). The fit bodies' fingers and thumbs, modelled closed round the 14.5 mm grip
  at the hand socket's place, are weighted to the hand bone, not to `fingers` and `thumb`: the animations no longer turn
  them, every hold and swing lies round the grip, and the hand never opens (empty, at the bow string or casting it is
  the same fist in every clip); no engine work, only the models' weights change. The rig keeps `fingers` and `thumb`
  (the clips key them and GM2's bodies use them); on the fit bodies they move nothing. Q17's drawback, a tight hold
  closing the fingers through the grip, no longer applies. (Not "A: animations turn them": as on the sheet Q17 was
  chosen from; the relaxed hold right, but in a tight hold or a swing the fingers turn through the grip and vanish in
  it.)
  *Built (2026-12-05):* the manager has built the closed, fixed hands into the scratch fit builder and looked at them on
  all six bodies (the fingers and thumb modelled round a 14.5 mm grip at the hand socket, weighted to the hand bone; the
  rig keeps its `fingers` and `thumb` bones); the change's reference is the scratch diff
  `/var/home/Vatrix33/.cache/stat-fick-build/claude-work/gm3/step9/closed-hands.diff`, which step 5 adapts to the repo's
  builder (the repo's `arm_mesh` takes its counts from `detail.count`, so the diff is not applied blindly).
- **Q21 Dwarven's weapons: "Approved (Recommended)"** (2026-12-06): Dwarven's 16 weapon types at five rarities, on
  Roundtable's approved pattern (Q19): plain blocks and rivets; iron straps and bands; bronze, chevrons and square
  garnets; glowing runes on dark plates and battlements; the hold's six-sided badge and glowing stones. Dwarven makes no
  limbs, stocks or strings: a bow's and a crossbow's are another maker's. Step 9 goes on with Elven.
- **Q22 Elven's weapons: "Approved (Recommended)"** (2026-12-06): Elven's 20 weapon types at five rarities, on six
  sheets the manager made in Blender 5.2 (scratch on the PC, `claude-work/gm3/step9/for-user/el-00-set.png`,
  `el-01-blades.png`, `el-02-heads-1.png`, `el-03-heads-2.png`, `el-04-staff-bows.png`, `el-05-bows.png`). Elven makes
  every part of its weapons, the limbs, the stock and the strings too. Its ladder: plain leaf shapes; the living vine
  and veins; gilding, gold leaves and oval green stones; sprouting leaves and tendrils; gold leaf wings and glowing
  blossoms. Step 9 goes on with Boreal Bolt.
- **Q23 Boreal Bolt's weapons: "Approved (Recommended)"** (2026-12-06): Boreal Bolt's parts on the 20 weapon types at
  five rarities, on six sheets the manager made in Blender 5.2 (scratch on the PC,
  `claude-work/gm3/step9/for-user/bb-00-set.png`, `bb-01-blades.png`, `bb-02-butts.png`, `bb-03-staff-bows.png`,
  `bb-04-bows.png`, `bb-05-whole.png`). Boreal Bolt is the hunters' maker: it makes the crossguard, the butt spike,
  the quarterstaff's caps and every part of a bow and of a crossbow (the limbs, the grip and the string; the stock,
  the mechanism and the string); the blades, hilts, heads, hafts and the staff's shaft are left to Roundtable. One
  shape a type; its ladder: common bare wood, flat steel and dark cord; uncommon riveted steel plates bound with cord;
  rare silver, the hunts tallied and sights; epic silver braces and the arrow mark; legendary a ring to aim through and
  lines of cold light. Step 9 goes on with Abyss.
- **Q24 The fit bodies' mannequins: "They match (Recommended)"** (2026-12-06): step 2's six mannequins (in the repo
  since `8afef84e`) match the six fit models the user approved; the armour of steps 10 and 11 is fitted on them as
  they are. Shown on seven comparison sheets, each approved model beside its mannequin (scratch on the PC,
  `claude-work/gm3/step2/approval/compare-front.png`, `compare-three-quarter.png`, `compare-side.png`,
  `compare-back.png`, `compare-hair.png`, `compare-hair-bones.png`, `compare-poses.png`).
- **Q25 The new-style ink: "A: `#43282a` for every new-style model (Recommended)"** (step 6's report, `01-ink.png`: the
  test item and the fit woman in each ink, beside GM2's shapes): the study's man's and the brief's warm brown for every
  new-style model, `render.style`'s `newStyleInk`; old-style models keep the view's ink in the same picture. (Not "B:
  `#4a2a2c`, the study's elf's"; not "C: per race, as the study drew them", a field per look, not built.)
- **Q26 Old-style (GM2) figures' shadows: "A: unchanged (Recommended)"** (`02-old-style-figures.png`: a GM2 hero as
  approved and with its own shadows): they receive no shadows, as GM2 approved them, until their rework. (Not "B: their
  own shadows as new-style figures", one flag in the engine; the picture showed the shield and arm on the chest and the
  shirt on the skirt.)
- **Q27 A new-style item in an old-style hand: "A: every caster in the figure's group shadows it (Recommended)"**
  (`03-item-in-old-hand.png`, a GM2 man holding the sword drawn new-style): the hero's body, garments and shield cast on
  the item, the new-style figures' rule, as built. (Not "B: only the item shadows itself"; not "C: no shadows on the
  item"; under the game's sun the three differ by a few pixels, there the hand's shadow on the guard.)
- **Q28 The glow: "A: a new-style glow by step 9's rule (Recommended)"** (`04-glow.png`, the test item's gem: the engine's
  render beside step 9's `compose.py` on Blender's render of the same scene): a new-style glow in the engine following
  step 9's rule (screened over everything, the glowing part held out only by what lies in front of it), its spread set
  per kind of view as the ink's widths, so step 9's items keep their approved look; the manager put it in step 6 as 6c
  (GM3-P60). (Not "B: the lizardman's glow for new-style models too", which gives a rune inside an outline no halo; not
  "C: step 9's screen with the engine's fixed spread".)
- **Q29 Abyss's weapons: "Approved (Recommended)"** (2026-12-07): Abyss's parts on its weapon types at five rarities, on
  five sheets the manager made in Blender 5.2 (scratch on the PC, `claude-work/gm3/step9/for-user/ab-00-set.png`,
  `ab-01-blades.png`, `ab-02-heads-1.png`, `ab-03-heads-2.png`, `ab-04-staff-bow.png`), on Roundtable's approved
  pattern (Q19). Step 9 goes on with the other makers.
- **Q30 The new-style glow's spread in the game's views: "14 px, as the sheets (Recommended)"** (2026-12-07; step 6's
  `06-glow-spread.png`: the game's look, its outline 3 px, at 7, 14 and 21 px, on the test blade close and about
  200 px long and on the test item's gem): the spread of a view that shows new-style items is 4.7 times that view's
  outline, the ratio of step 9's sheets (their `compose.py` radius over their outline); 14 px in the game's look, and
  the views of steps 9, 13 and 18 take 4.7 times their own outline too. Each view's `render.style` carries it as
  `newStyleGlow` (`Docs/Renderer-3D.md`, "New-style glow, how it's made"), set by this rule, not by eye.
- **Q31 How a garment's chains swing: "Hinged, one-piece skirt (Recommended)"** (2026-12-07; step 5's finding, with its
  approval's question on the skirt's forms). Every garment chain is hinged: each joint carries `VRMC_springBone_limit`'s hinge in the
  model's extras (the identity turn, its plane upright and straight out from the body: the joint's X along the garment's
  edge, its Z out), so a chain swings out from the body and back, never round it; the engine as it is (GM3-P47's
  hinge). The test cape and the one-piece test skirt hung from the waist (every chain on the hips) are the form; it is
  the rule for the armour batches' garments (steps 17–19). The skirt's other forms step 5 tried (the front and back
  chains on the thighs; every other one) are dropped. *Why:* collisions move only the joints (VRM's), so a leg or the seat pushing a
  free chain slid it round sideways, its neighbours spread apart (gaps from about 55 to 180 mm) and the cloth between
  them cut through the body; hinged, a chain can only be pushed out. Standing frames (of 161, idle turning, advance ×2,
  victory, evade, strike) with cloth more than 20 mm into a collider: the cape (variant B) 39 as built, 19 with a hit
  radius of 3.5 cm (death 27 → 53 of 60), 41 and 56 with 12 and 16 links, 30 with 17 chains, **2 hinged** (death 6);
  the skirt (variant C) 54 as the test form, **30 hinged** (death 14), 20 with the legs form, 2 with the legs form
  hinged (death 53 of 60). The forms free, frames with a thigh more than 10 mm through and the hem's median stretch:
  the test form 64 and 3.3×, the legs form 24 and 4.9× (a slit at the front, crooked in the stance), every other one 84
  and 5.1× (ragged). *What it costs in looks:* no sideways sway; the cape flares back from the seat instead of wrapping
  round the hips, and in the strike the skirt rides up over the thigh instead of the thigh going through it. In death
  the hinged cape's middle joints stay up to 34 mm inside, pinched between the back and the floor (hidden under the
  body; the cloth at most 9 mm under the floor). What stayed, a patch at the hip in the skirt's evade and advance, is
  GM3-P63's. (Not "Cape only": the skirt free at 54 frames, its form left open; not "No hinges"; not "Hinged legs form": the
  least standing, 2 frames, but its slit and ragged hem in the stance and death 53 of 60.)
- **Q40 How the skirt covers a lifted thigh: "Soft front, 4.5 cm (Recommended)"** (2026-12-11; step 5's finding, the
  manager's look at its films: in the strike the skirt's front panel stood up off the lifted knee in variants B and C,
  and in A the thigh showed through it; a patch at the hip in the advance). The 13 chains across the front, 67.5° each
  way from the middle (`skirt.27`–`skirt.32`, `skirt.1`–`skirt.7`), hang on a preset of their own, `skirt-front`, softer
  and heavier (stiffness 0.4, gravity 0.9, drag 0.45 in every variant), so a panel the thigh carries drapes over the knee;
  every skirt chain's hit radius 4 cm (was 2); the cloth 4.5 cm out from the hips at rest (was 3). Measured on the
  approval's film (variant B; vertex-frames: each body vertex through the cloth, counted once a frame, standing clips):
  6416 → 2007; the strike at 0.433 s 214 vertices and 27 mm deep → 39 and 18.8 mm (a small patch on the thigh's top by
  the chains' roots); the advance at 0.4 s 14 (5 mm) → 0; no panel's lowest links past level anywhere standing (they
  reached 106–128° from straight down in the advance and the evade; the strike's worst 72–76° in A, B and C). (Not "6 cm":
  12.7 mm at the strike, but the yoke stands out from the waist as a shelf; not "Hit 4 cm, one preset": C's panel still
  stood up, 124°. Tried and dropped: the thighs' capsules made larger, the same as a larger hit radius to the digit and
  failing `BodyColliderTests` by the hair; stiffer front panels, 141°; hinge limits, nothing.)
- **Q41 The cape's seat at the evade: "Hit 3 cm, reword rule (Recommended)"** (2026-12-11; the same look: three light
  patches at the seat in the evade). The cape's hit radius 3 cm (was 2): the evade at 0.133 s 72 vertices through (the
  seat 23, the thigh 8) → 37, none at the seat or the thighs (the 37 left are at the upper arms by the shoulders, not seen through in stills from behind or the sides: step 5's found elsewhere). Its joint over the seat
  (`cape.2.3`) then lies 9.5 mm into the hips' collider at rest, so the garments' rule "nothing pushed at rest" becomes
  **"nothing pushed more than 10 mm at rest"**, each garment with its own preset's hit radius: `BodyColliderTests`
  (`TheFitWomansChainsHangAtMostALittleIntoHerCollidersAtRest`) takes each preset's hit radius in place of a fixed 0.02
  and lets a garment's joint lie up to 10 mm in; a test limit changed on the user's word (`garments.py`'s `CAPE_MARGIN`
  says so too). (Not "Hit 2.5 cm": one vertex left at the seat, 4.5 mm pushed; not "As is". The cape farther out made it
  worse: 4.5 cm left the evade's patches and doubled the strike's.)
- **Q42 Limbs moving fast through the chains: "Split steps when fast (Recommended)"** (2026-12-11, **replaced by Q43** the
  same day; found by step 5's
  widened measure: in the advance at 0.233 s the swinging thigh passed through the skirt's front, 306 vertices and 55 mm
  deep with Q40's skirt, because a knee at about 2.6 m/s moves 4 cm in a 1/60 s step and passes the joints between two
  steps; at 1/120 s, tried, 72 and 15 mm). A spring step is split only when a collider moves fast: GM3-P3's step stays
  1/60 s, and a step in which a chain's colliders move more than a few centimetres against its root is taken in parts
  (GM3-P65 the manager's form and threshold), so nothing changes, bit for bit, while nothing moves fast, and the cost
  rises only at those moments. (Not "All springs at 1/120 s": twice the cost always, the test skirt's step 1.6 ms in
  Release; not "Leave as is".) Built, it cured the thigh's passing (the fit woman's kicked thigh passed three of the test
  skirt's tails in whole steps and none split), but which steps split depended on the poses a frame's steps were taken
  at, so a chain's path changed with the frame rate: GM3-P41's test drew 20.2° between 144 and 30 Hz against its 3°
  (7.0° with the split decided on the clips' poses, 27.6° with the parts taken from them). Its forms are kept as notes
  in step 5's scratch (`claude-work/gm3/step5/exp/`), not in the repo.
- **Q43 How the springs step: "Every step in 2 (Recommended)"** (2026-12-11; Q42's split broke the frame-rate rule).
  Every 1/60 s step is taken in two parts, so the chains move as at 120 Hz, with a tail's drag and its pull kept the
  same per second (GM3-P65); the split-when-fast decision is dropped; the frame-rate rule (GM3-P41, GM3-P42, 3°) stays
  as it is (1.49° measured in two parts, 2.22° in whole steps). It doubles the springs' work in every frame: the fit
  woman in the test skirt 1.33 ms a frame in Release against 0.70 ms whole, at a kick 2.31 ms (most 3.47) against 1.21
  (1.75). The approved spring films are made again for the user.
- **Q44 How neighbouring chains keep together: "Tie neighbouring chains (Recommended)"** (2026-12-11; found by step 5's
  measures with Q43: a knee pushing the skirt's front chains apart parts the cloth between them, a slit). A new engine
  rule beyond VRM: each chain's links stay within their rest distance, plus a small slack, of the neighbouring chain's
  links at the same index, so a knee lifts the cloth instead of parting it. The neighbours are declared per garment
  (the skirt's and the cape's chains); the slack is the manager's (GM3-P66).
- **Q70 The spring films made again: approved** (2026-12-11; step 5's approval films made again with every step in two
  parts (Q43) and the garments tied (Q44), each kind's shown over the one approved on 2026-12-07,
  `claude-work/gm3/step5/approval/compare/<kind>-old-vs-new.mp4`, and its moments, `<kind>-moments.png`): the hair, the
  bust, the skirt and the tails as in the new films.
- **Q71 The cape tied too: "Tie both garments, as now (Recommended)"** (2026-12-11; step 5's finding with the films:
  tied, the cape's right side no longer bulges over the hip in the strike, so in variants A and B the hip and thigh show
  past its edge from 0.4 to 0.5 s, 3 frames (the body through it at 0.433 s 20 and 2 vertices untied, 81 and 88 tied);
  lying in death, more of it under the body). The skirt and the cape both tied, one round, the slack 0.15 (GM3-P66);
  the cape's 3-frame strike edge accepted. (Not "Skirt tied, cape untied": the cape's slit in the idle's turn open
  again; not a slack of the cape's own, 0.5, a new data field: its strike edge gone, 18 vertices and 39 mm, but the slit
  open again.)
- **Q72 and Q73** (2026-12-11, step 12's report): recorded with step 12 ("How it works", step 12).
- **Q102 The bow's draw on another body: "Own anchor while drawing (Recommended)"** (2026-12-12; step 22's finding: the
  keyed full draw puts the string hand 732–738 mm behind the bow's grip, the man's own anchor at his cheek; with the
  second hand's grip taking that place on every body, the fit women's string hand was pulled 209–244 mm past their own
  anchor, behind the head, the wrist bent 81–90° (the keying kit's bound 74°), the hobbit's 324 mm, 95–144°, his arm
  flung straight at the shot). While the string is at rest (the held stance, `hold-bow`, and `bow` until its draw
  starts) the string hand takes the whole place, as every grip does; while drawing it keeps the place across and along
  the bow as keyed (times the item's size, Q2) and takes the body's own distance behind the grip (where the clip's turns
  put the hand on that body: its own anchor at the cheek), reached as the man's draw goes (the share of his way from
  the string at rest to the full draw). The draw's start and its full draw are frames of the clip library's table
  (`library.py`'s GRIPS, the bow's 0 and 25, its keys at rest and fully drawn); the clips' keyed data stays untouched.
  (Not the draw's distance scaled by the body's reach; not the string hand held only until the draw starts; not the
  rule as first written, the man's place throughout.)
- **Q103 The string hand at the shot: "Fade over 0.1 s (Recommended)"** (2026-12-12; step 22's finding: held until the
  shot and let go at once, from frame 36 to 37 the string hand jumped 53–245 mm on the fit bodies and 320 mm on the
  hobbit, the forearm turning up to 81° in one frame, 150° on the hobbit). After the bow's `shoot` the grip lets go over
  0.1 s, six frames: each of the arm's three turns goes from the grip's to the clip's own by the share of the time gone
  (`GripRule.Fade`). (Not the grip cut at the shot.)
- **Q104 The second arm against the body: "Leave it for now (Recommended)"** (2026-12-12; step 22's finding: with the
  grip the Goliath's left forearm lies across his belly in `hold-crossbow`, its skin up to about 45 mm in by the
  measure, against 5 mm before; the hobbit's left forearm sits closer to his belly in the two-handed clips; elsewhere
  the elbow points within 23° of where the clip points it, the bow aside). Nothing is added to the solve, no pole target
  and no limits: step 11's race size in the hand (Q2, Q82: the Goliath 1.162, the hobbit 0.773) moves the weapon, and
  so the grip, outward on big bodies; the arm against the body is measured again once step 11 has landed. (Not a pole
  target for the elbow; not limits on the arm's turns.)
  What the race's size changed (measured after step 11 landed, 2026-12-13; the manager's look at the measures and the
  sheets, `claude-work/gm3/step22/approval-race/`): the arm's skin into the body at most, before the grip → the grip at
  size 1 → at the race's size: the Goliath's `hold-crossbow` −5 → −45 → −23 mm (the forearm by the spine), the
  hobbit's `hold-two-handed` −4 → −88 → −17 mm (the upper arm by the chest), the hobbit's `swing-two-handed` −21 → −106
  → −96 mm (the forearm by the spine); the hands still on their places. The hobbit's deep swing waits for the clips'
  later rework. The Goliath's `hold-two-handed` measures −159 mm at frame 29 at his size: that is his left wrist against
  his right forearm where both hands meet on the haft (the measure counts the other arm as the body), not the body.
  "Leave it for now" stands.

From step 15, the inventory and the details (2026-12-12), on its approval captures (36 scenes in both themes at 1 and
1.65, the port beside the old game captured through `Tools/GameReference`) and its report on the fixtures:
- **Q89 The inventory's look: "Approved (Recommended)"** (2026-12-12; `claude-work/gm3/step15/approval/pairs/`): the
  window, the rows with their 64 px picture boxes (Q6), the details with the dark picture boxes in the old art's sizes,
  as captured. The differences listed with the captures are the design's (Q6, Q11, GM3-P38), step 12's left for later
  (Q95) and the engine's (Q92–Q94).
- **Q90 A key item's picture box: "Yes, like artifacts (Recommended)"** (2026-12-12): the old game draws no art for a
  key item, and GM3 gives each its own model (step 19): its details have a picture box, 220 × 128 after the badges as
  an artifact's, dark until the models come (shown by step 20). (Not: no box until step 19.)
- **Q91 The status line: "Empty at first (Recommended)"** (2026-12-12): the line under the list starts empty, and is
  emptied when another character opens; the old said "Item catalogue ready" when its item files had loaded, which the
  port doesn't do (GM3-P38). (Not: "Item catalogue ready" shown.)
- **Q92 The empty list's width: "Old width in the stylesheet (Recommended)"** (2026-12-12): the old `max-width: 32ch`
  is 32 of Lato's "0" (0.58 em), 18.56 em; `inventory.css` gives the empty list's words that width, so they wrap as the
  old's. The engine item "The `ch` and `ex` units as half an em" (`Docs/Engine-Plan.md`, small tasks) stays open. (Not:
  the engine task first; not: the engine's narrower width kept.)
- **Q93 The SVG painter's two gaps: "Engine task for both (Recommended)"** (2026-12-12; step 15's finding): the painter
  takes fill and stroke only from attributes and style attributes, not from stylesheet rules (an epic rune's icon blue
  where the old's is purple: `styles.css` 3847 colours its path), and draws no `stroke-dasharray` (the empty rune slot's
  diamond solid where the old's is dashed). Both go to step 24, an engine step of their own (GM3-P69); step 15 leaves
  the painter alone. (Not: the markup writing the colours as attributes and the dashes as segments; not: left as
  recorded engine items.)
- **Q94 The scrollbar's arrows in an unused gutter: "Engine task (Recommended)"** (2026-12-12; step 15's finding): a
  list or details pane with `scrollbar-gutter: stable` whose contents don't overflow shows the scrollbar's two arrows in
  the engine, where Chromium leaves the gutter empty (a few pixels, within the fixtures' limits). Step 24's too; step 15
  leaves the scrollbars alone. (Not: left as a recorded engine item.)
- **Q95 Step 12's two texts: "Leave for later (Recommended)"** (2026-12-12): Bloody Mary's price without
  " · Ravenwatch blacksmith" (the settlements' names come with the world's milestone) and "Against monster or Undead
  enemies" where the old says "Monster" (the classes' names come with GM8's catalogue), as step 12 left them ("How it
  works", step 12, "Left for later"). (Not: the inventory giving the old names now.)
- **Q105 Two more engine gaps in the empty rune slot: "Add both to step 24 (Recommended)"** (2026-12-12; step 15's
  report on its fixtures): the slot (`.forged-rune.is-empty`, `styles.css` 3849: dashed, rounded, its left side 4 px and
  the others 1 px, opacity .78) shows two gaps besides Q93's dashes: Chromium draws the text in the .78 opacity group
  grayscale, the engine with LCD fringes; and the engine dashes every side with the 4 px side's pattern (8 on, 4 off),
  where Chromium dashes each side by its own width. Step 24 now has four gaps (Q93's two and these two) and Q94's
  gutter.
- **Q106 Step 15's fixtures until step 24 lands: "Mask the empty slot (Recommended)"** (2026-12-12): with the slot
  compared, `inventory-exotic-end-light` at 1 differed by 6,951 pixels (0.50 %; its three empty slots 6,807 of them:
  the borders 2,135, the icons 265, the text 4,407) and `inventory-matching-end-dark` at 1 by 2,855 (0.21 %; its one
  empty slot 2,326), over the 0.2 % limit. The inventory's fixtures leave out the empty rune slot's box
  (`InventoryScreenFixtures.EmptyRuneSlotMask`, `.forged-rune.is-empty`) and nothing else, everything else compared; no
  limit changed. Step 24 removes the mask and must pass without it. (Not: holding the two comparisons; not: step 15's
  finals after the engine step; not: other states without an empty slot.)

From step 9, the last makers' weapon parts (2026-12-11), on Roundtable's approved pattern (Q19), each maker's six
sheets in `claude-work/gm3/step9/for-user/` (Hellmade's `hm-00-set.png` to `hm-05-bows.png`, Hearthforge's `hf-` and
Outlaw's `ol-` the same):
- **Q32 Hellmade's weapons: "Approved (Recommended)"** (2026-12-11): Hellmade's parts on its weapon types at five
  rarities. Step 9 goes on with Hearthforge.
- **Q33 Hearthforge's weapons as first drawn: rejected** (2026-12-11), in the user's words: "Hearthforge is supposed to
  be a master weaponsmith and these weapons dont look the part". Asked next what shows a master's hand (Q34) and its
  blades (Q35).
- **Q34 What shows Hearthforge's master's hand (two picked): "Heavier, perfect proportions" and "Temper colours"**, not
  the recommendation (2026-12-11): bigger, more confident shapes in flawless balance, wider blades, stronger guards and
  heads, fewer small trinkets; and bands of heat colour along the blades and heads (taken out again by Q36). (Not
  chosen: folded steel shown; ornate masterwork forms.)
- **Q35 Hearthforge's blades: "Straight double-edged blades"**, not the recommendation (2026-12-11): its swords' blades
  straight, two-edged and heavy, where the old game's were single-edged and gently bent; the rest of its forms kept
  where they fit.
- **Q36 Hearthforge reworked: approved on a condition** (2026-12-11), in the user's words: "Remove the colors at the
  base of the swords blade (or whereever they are in other weapons), then its perfect"; and to the question on the
  temper colours: "See previous anwser". The temper colours are removed from every weapon, and Hearthforge's parts are
  approved on that condition (its sheets made again without them).
- **Q37 Outlaw's look: "Scrap, lashed (Recommended)"** (2026-12-11): uneven scrap steel with notches and hammer marks,
  jagged edges, rope lashings and nails, rag-wrapped grips; crude but readable and menacing.
- **Q38 Outlaw's ladder: "Nails, trophies, finery, charm (Recommended)"** (2026-12-11): uncommon more nails and
  lashings; rare trophies (fangs, feathers on a cord); epic stolen finery (a noble's gold ring, a gilded pommel, a silk
  ribbon); legendary a looted charm that glows.
- **Q39 Outlaw's weapons: "Approved (Recommended)"** (2026-12-11). With it all eight makers' weapon parts are approved:
  Roundtable (Q19), Dwarven (Q21), Elven (Q22), Boreal Bolt (Q23), Abyss (Q29), Hellmade (Q32), Hearthforge (Q36) and
  Outlaw.

From step 9, the casters' parts (2026-12-11), on six sheets (`claude-work/gm3/step9/for-user/cs-00-stones.png` to
`cs-05-whole.png`):
- **Q45 The Institute of Magic's casters: "Plain scholar's silver (Recommended)"** (2026-12-11).
- **Q46 The Church of Talos's: "Storm gold, lightning prongs (Recommended)"** (2026-12-11).
- **Q47 The Vampiric's: "Thorns and roses"**, not the recommendation (2026-12-11): black-iron thorns and roses round the
  stone, red glass.
- **Q48 The inscription: "Glowing script cut in (Recommended)"** (2026-12-11).
- **Q49 The Institute's ladder: "Rings, star, orbit, motes (Recommended)"** (2026-12-11).
- **Q50 The Church's ladder: "Bands, rays, storm stone, lightning (Recommended)"** (2026-12-11).
- **Q51 The Vampiric's ladder: "Thorns, bloom, gold, glowing rose (Recommended)"** (2026-12-11).
- **Q52 The stones: "A cut per stone (Recommended)"** (2026-12-11): each stone its own cut, its size by its tier, the
  Greater stones the brightest.
- **Q53 The inscription's ladder: "Longer, framed, two sides (Recommended)"** (2026-12-11).
- **Q54 How the stone is held: "Face to the viewer (Recommended)"** (2026-12-11).
- **Q55 The casters' parts: "Approved (Recommended)"** (2026-12-11): the settings, the handles, the stones and the
  inscriptions on staffs and wands as on the six sheets, the heads life-sized.

From step 9, the club, the arrows and the weapons in GM2 heroes' hands (2026-12-11; the sheets
`claude-work/gm3/step9/for-user/ol-06-club.png`, `ar-00-arrows.png`, `hero-01-hobbit.png` and `hero-02-goliath.png`):
- **Q56 The club: "Knotted cudgel (Recommended)"** (2026-12-11): one knotty length of wood swelling to a heavy lumpy
  end, nails, a rag-wound grip, a crude butt cap; in scrap metal a bent bar with more nails; on Outlaw's ladder (Q38).
- **Q57 The club's length: "About 60 cm (Recommended)"** (2026-12-11).
- **Q58 The arrow: "In the bow maker's style"**, not the recommendation (2026-12-11).
- **Q59 Whose arrow a bow shoots: "The limbs' maker (Recommended)"** (2026-12-11): six arrow makers, Roundtable, Elven,
  Hellmade, Hearthforge, Boreal Bolt and Outlaw.
- **Q60 The crossbow's: "Keep the plain bolt"**, not the recommendation (2026-12-11).
- **Q61 An arrow per rarity: "No, one arrow per maker"**, not the recommendation (2026-12-11): a maker's arrow the same
  at every rarity.
- **Q62 The club and the arrows: "Approved (Recommended)"** (2026-12-11).
- **Q63 The weapons in GM2 heroes' hands: "Approved (Recommended)"** (2026-12-11): eight one-handed weapons on the
  hobbit and the Goliath at their sizes, standing, walking, at the wind-up and at the hit; two-handed weapons, bows and
  staffs in heroes' hands come after step 22 (the second hand's grip).

From step 13, the armour (2026-12-11 and 12), each maker's six sheets in `claude-work/gm3/step13/for-user/`
(Roundtable's `13-01-full-plate.png` to `13-06-shields.png`, Dwarven's `13-dw-01` to `13-dw-06`, the Church of Talos's
`13-ct-01` to `13-ct-06`):
- **Q64 Where the armour starts: "Roundtable first (Recommended)"** (2026-12-11): Roundtable's full plate, splint mail
  and chainmail and its three shields, then one maker a batch.
- **Q65 What an armour covers: "The whole outfit (Recommended)"** (2026-12-11): plate with gorget, pauldrons, gauntlets,
  greaves and sabatons; chain with a coif; light armour with bracers and boots; clothing with sleeves, robe skirts or
  coat tails; the fit body's plain clothes don't show.
- **Q66 Helmets: "As the old game"**, not the recommendation (2026-12-11): a helmet with every heavy armour, by its
  maker, the hair hidden; Roundtable's great helm closes over the face; Dwarven's is horned, Abyss's and Hellmade's
  spiked, the Church's crested, the others' a bascinet, open-faced.
- **Q67 A tabard over Roundtable's armour: "Blue tabard from rare"**, not the recommendation (2026-12-11): a short blue
  surcoat with the gold lily over Roundtable's heavy armour from rare up, swinging on step 5's cloth springs; common and
  uncommon plate alone. (Changed on 2026-12-17 and 18: the tabard to the shins, Q287; below rare a long mail skirt,
  Q324. They hold.)
- **Q68 Roundtable's three armours: "Approved (Recommended)"** (2026-12-11; `13-01` to `13-05`): the other makers'
  armour made the same way, one batch each; it confirms GM3-P46's mannequin tone.
- **Q69 Roundtable's three shields: "Approved (Recommended)"** (2026-12-11; `13-06-shields.png`): the buckler, the kite
  and the tower shield; the other makers' the same way with their own marks.
- **Q74 Dwarven's first batch: rejected** (2026-12-11), in the user's words: "Dwarven armor needs to look heavier and
  bulkier. Also, there is little difference to Roundtable Shields. They need to be more unique and different".
- **Q75 How Dwarven's armour grows heavier: "Bulkier, keep the mail skirt"**, not the recommendation (2026-12-11): the
  plates further off the body with thick rolled riveted edges, big layered pauldrons, massive bracers, gauntlets and
  boots, a deep squared breastplate; the chainmail over a thick padded coat with riveted leather shoulder guards.
- **Q76 Dwarven's shields: "Angular, like a hold's gate (Recommended)"** (2026-12-11): a six-sided buckler, a kite with
  straight faceted sides and a blunt point, a tower with a battlemented top; riveted iron over timber in thick frames; a
  big hammered boss with the hexagon mark.
- **Q77 Dwarven reworked: "Approved (Recommended)"** (2026-12-12; `13-dw-01` to `13-dw-06`): the armour, the helmets and
  the shields.
- **Q78 The Church of Talos's armour: "Storm templar, cape (Recommended)"** (2026-12-12): a cape from the shoulders on
  step 5's cloth springs, fastened by the storm logo; pauldrons, tassets and greaves with jagged lightning-cut edges;
  the gold bolt on the chest, gold zigzag trim. (Changed on 2026-12-17: an open coat of plates to the knee, the cape to
  the shoulder blades, Q289, Q291 and Q292. They hold.)
- **Q79 Its cloth: "Blood red, as the Apostles"**, not the recommendation (2026-12-12): the old game's Apostle red, with
  gold hems at every rarity.
- **Q80 Its helmet's crest: "A gold metal bolt (Recommended)"** (2026-12-12): a raised metal crest cut as a jagged bolt,
  from the brow to the back, in storm gold; glowing blue from legendary.
- **Q81 Its shields: "Jagged storm shapes (Recommended)"** (2026-12-12): rims with lightning notches, the kite's point a
  bolt, the tower's top like a storm cloud, the storm logo big on every face, the buckler a rayed sun. The Church's
  armour is built to Q78–Q81 and checked; approved by Q85.

From step 13, the armour (2026-12-12 to 14), continued (the manager's log, `claude-work/gm3/step13/RESUME.md`; the sheets in
`claude-work/gm3/step13/for-user/`: the Church of Talos's `13-ct-01` to `13-ct-06`, Abyss's `13-ab-01` to `13-ab-05`
(no shields), Hearthforge's `13-hf-01` to `13-hf-06`, Hellmade's `13-hm-01` to `13-hm-06`). GM3's Q85–Q88 are these, not
GM2's of the same numbers:
- **Q85 The Church of Talos's armour, helmets and shields: "Approved (Recommended)"** (2026-12-12; `13-ct-01` to
  `13-ct-06`). Asked with the manager's fit fixes to Roundtable's pieces the Church's reuse (the chainmail's gloves from
  under the sleeve's end, the splint mail's upper arms lined). Built to Q78–Q81; the body at most 9 mm through while
  moving, as in Roundtable's approved set.
- **Q86 Abyss's armour: "Creature carapace"**, not the recommendation (2026-12-12): curved overlapping shell plates like
  an abyssal beast's hide, ridged, with spines down the back and the arms. Less armour, more monster. Its ladder its
  weapons' (the manager's): thorns and riveted straps, then violet teeth and the slit-pupil eye stone, then bone spines,
  fangs and the jagged star, violet fissures alight at legendary. (Not "Bristling, jagged plate (Recommended)": plate
  edges cut in saw teeth, spikes on the pauldrons, elbows, knees and knuckles, the Abyss eye on the chest, blackened
  steel with violet trim; not spiked and otherwise plain, as the old game draws it.)
- **Q87 Abyss's cloth: "None, bare metal (Recommended)"** (2026-12-12). The spiked outline reads clearly from every
  side. (Not a tattered dark cloak with a violet lining; not chains and strips of dark cloth hanging from the belt and
  the pauldrons.)
- **Q88 Abyss's helmet: "One ridge of spikes"**, not the recommendation (2026-12-12): open-faced, one row of spikes from
  the brow to the nape. Abyss makes no shields (the old game's; its Impshield masterwork is step 19's). (Not "Crown of
  spikes, open face (Recommended)": an open-faced helmet ringed by jagged spikes sweeping up and back, saw-toothed cheek
  plates, the eye on the brow; not a closed visor cut like a fanged maw.)
- **Q107 Abyss's first sheets: "More monstrous"** (2026-12-12): bigger, darker spines that show from the front, clawed
  gauntlets, ridged greaves. Not the recommendation. The manager's note with the question: at full-figure size the plate
  read partly as segmented armour, the beast showing most in the spines from behind, the shoulders and the helmet's
  ridge. (Not "Approved (Recommended)"; not changes named by the user.)
- **Q112 Abyss again: "Even more"** (2026-12-12), and **Q113** how: mandibles, the shoulders bigger (about 1.5 times,
  with pincer hooks), horns; no tail. Q112 not the recommendation, on sheets with every spine about 40 % longer and dark
  (bone from epic), thorns on the breast shells' edges, a taller ridge down the front, four claws on each steel fist
  (the plate's and the splint mail's; the chainmail keeps its leather gloves), a spike on each knee, a tall ridge down
  each greave with two spurs and a fang at each cheek plate's point. (Not "Approved (Recommended)"; not changes named by
  the user.) Q113 three picked, "Mandibles (Recommended)", "Bigger shoulders" and "Horns", the recommendation and two
  more: the cheek plates big curved mandibles framing the face like a beast's jaw, their points reaching forward past
  the chin, the face open (Q66); the horns two, curved, sweeping back from the helmet's temples beside the ridge of
  spikes (Q88). (Not "Segmented tail": a beast's tail of overlapping plates from the back of the waist to the knees.)
- **Q114 Abyss's heavy armour and helmets: approved** (2026-12-12; `13-ab-01` to `13-ab-05`). Its light armour is the
  light round's. "Approved (Recommended)": the spines, claws, thorns, knee spikes and keeled greaves of Q107 and Q112
  with Q113's additions; the big shells moved back in once to close a gap. (Its light armour: Q169–Q171.)
- **Q115 Hearthforge's armour: "Plain perfect plate"** (2026-12-13): smooth broad plates, no fluting, in perfect
  proportion; the old game's two copper bands across the chest and the ember dot (`forge-art.js` 619). Not the
  recommendation; the master's hand only in the shape and the proportion, as on its weapons. (Not "Fluted master plate
  (Recommended)": close-fitting plate with many narrow lames at the shoulders, elbows, hips and knees for the evasion
  and crisp fluted ridges fanning across it; not furnace plate, a breastplate like a furnace mouth with flame-cut
  edges.)
- **Q116 Its ladder: "As its weapons"** (2026-12-13): uncommon copper rims, bands and rivets; rare the forge-arch mark
  (FA 561) on the breast and the brow and the ember stone in a round copper seat; epic copper flame tongues on the edges;
  legendary the legs' copper lines burning, with embers. The recommendation; common plain heavy steel. (Not "No flames":
  a second copper band and engraved scrollwork at epic, only the ember stones glowing at legendary.)
- **Q117 Its cloth: a hearth-red surcoat from rare** (2026-12-13): short, with the forge's mark, as Roundtable's tabard.
  "Hearth-red surcoat from rare", not the recommendation. (Not "Nothing (Recommended)", the plate alone; not a smith's
  leather apron with a hammer loop.) Changed on 2026-12-17 to a hip-short tabard, which holds: Q285.
- **Q118 Its shields: arched, fluted metal** (2026-12-13): the kite's and the tower's tops arched like the forge's mouth,
  flutes running out from a big copper boss with the ember; the buckler a deep fluted dish. The recommendation;
  all-metal faces, a copper rim from uncommon, the mark from rare, flame tongues at epic, burning lines at legendary.
  (Not the hearth mark large on classic faces of wood or metal, as the Church's storm logo.)
- **Q122 Hearthforge's armour, helmets and shields: approved** (2026-12-13; `13-hf-01` to `13-hf-06`). Its helmet the
  open bascinet over the mail coif (Q66). "Approved (Recommended)"; the body at most 9.0 mm through in the hardest pose,
  as in the Church's; the copper boss with the ember on every rarity's shield, as Q118 reads. Two small points told with
  the question: a slight kink in the helmet's rim at its lower front corner, and a small mark on the buckler.
- **Q123 Hellmade's armour: "Infernal ornate"** (2026-12-13), **Q124** its ladder as its weapons', **Q125** crimson
  bases from rare (the knife-pleated skirt), **Q126** a crown of spikes for its helmet. Q123 not the recommendation:
  darker, devilish shapes, swept-back horned pauldrons, curling points, flame-shaped edges, still gold-trimmed. (Not
  "Jeweller's plate (Recommended)": smooth flawless plate in elegant scalloped curves, its ornament gold filigree and
  rubies in gold lozenges, as its weapons; not gothic fluted; not embossed parade armour.) Q124–Q126 the recommendation.
  Q124: common flawless bare plate; uncommon gold bands and wire edging; rare gold scrolls and a ruby in its lozenge on
  the breast and brow; epic horns of black horn and rows of gold lozenges with more rubies; legendary gold flames with
  glowing hearts. (Not gold from common; not without the black horns at epic.) Q125: from the waist to above the knee,
  gold-edged. (Not no cloth; not a crimson half-cape over one shoulder; not a crimson tabard with the mark.) Q126: a
  smooth rounded helm whose brow band carries a ring of slender gold-tipped spikes like a coronet. (Not one tall fluted
  spike; not an open face framed by a gold band of short spikes.) Made royal after Q130 (Q131, Q132).
- **Q127 Hellmade's shields: "Flame-cut rims"**, not the recommendation (2026-12-13): ordinary kite, tower and round
  outlines, each rim cut as a ring of gold flame tongues, a ruby boss. (Not "Horned tops (Recommended)": the kite's and
  the tower's top corners sweeping up into two curling horns like the mark, the buckler's rim into two small ones; not
  the mark's horned outline on every shield; not plain and gold-trimmed.)
- **Q128 Their field: "Crimson always"**, not the recommendation (2026-12-13): a crimson enamel field at every rarity;
  the ladder adds only gold and gems. (Not "Crimson from rare (Recommended)", a bare polished face below rare as its
  cloth; not crimson from uncommon.)
- **Q130 Hellmade's first sheets: not approved** (2026-12-13), in the user's words: "The armors do not look "royal"
  enough to be hellmade". Built to Q123–Q128 (the sheets since made again under the same names): round pauldrons, each
  with a steel horn sweeping back (black horn from epic) and three lames cut as flame tongues; flame wings at the elbows
  and knees; a coronet of 12 spikes on the helm; from rare the skirt, belted in oxblood with a ruby buckle, in place of
  the flame-cut tassets and the mail skirt (the manager's choice, told with the question); the shields' rims steel at
  common and gold from uncommon, their steel boss gaining the ruby from rare and black horns from epic.
- **Q131 What makes it royal** (2026-12-13, more than one chosen): "Crown helm (Recommended), Gilded plate, Royal cape"
  (not "Jewels throughout"): a real crown on a higher, rounder skull (a broad circlet with tall flame-shaped points and
  jewels); broad gold borders on every plate and gold filigree over the breastplate, pauldrons, elbows, knees and
  greaves, spreading at each rarity; a long cape from the pauldrons to the calves, gold-edged, held at the shoulders by
  jewelled clasps. The three the manager recommended together; the option had the cape swing on step 5's cloth springs
  in the engine.
- **Q132 How it climbs the rarities: "Shapes always (Recommended)"** (2026-12-13): the crown's form and the cape at every
  rarity, common in plain steel with a black cape; the gold, the crimson (from rare, Q125) and the gems by the ladder;
  common the flawless bare plate (Q124), the borders and the filigree from uncommon, spreading. (Not royal from rare,
  common and uncommon as first built; not gold from common, changing Q124 for its armour.)
- **Q161 Hellmade's armour, helmets and shields: approved** (2026-12-14; `13-hm-01` to `13-hm-06`). "Approve
  (Recommended)": reworked as Q130–Q132 asked, the cape crimson from rare with gold flames rising from its hem; the
  shields unchanged. The body at most 9 mm through, as in the approved makers'.

From step 13 again (2026-12-14), the light armour of the seven makers that make it and the clothing frame's first
questions, the sheets in the same folder (each light armour maker's five, `-01-scale-armor.png`, `-02-brigandine.png`,
`-03-leather-armor.png`, `-04-bodies.png` and `-05-moving.png`: Hearthforge's `13-hfl-`, Abyss's `13-abt-`, Hellmade's
`13-hmt-`, Elven's `13-elt-`, Outlaw's `13-olt-`, Boreal Bolt's `13-bbt-`, the Vampiric's `13-vpt-`):
- **Q162 Which maker's light armour first: "Hearthforge (Recommended)"** (2026-12-14): seven makers make light armour
  (Abyss, Hearthforge, Hellmade, Elven, Boreal Bolt, Outlaw and the Vampiric), each a scale armour, a brigandine and a
  leather armour, one maker a batch as in the heavy round. Hearthforge first, its heavy armour approved (Q122) and its
  cut plain and finely fitted, so it sets the shared light frame the others build on; then Abyss, Hellmade, Elven,
  Boreal Bolt, Outlaw and the Vampiric. (Not Elven first, the maker most at home in light armour; not Abyss first.)
- **Q163 The light armours' cut: "As the old game (Recommended)"** (2026-12-14; the old drawings, `forge-art.js` 669–683
  and `sprite-equipment.js` 384–423): each a fitted vest over a quilted tunic, sleeves to the elbow, with bracers and
  boots (Q65); the scale armour and the brigandine to mid-thigh with a short skirt below, the leather armour shorter
  with a strap across the chest and a buckle; the scale armour covered in overlapping scales, the brigandine cloth with
  rows of rivet heads, the leather armour hardened leather with stitched seams. (Not small shoulder guards added on all
  three; not long and layered, all three to the knee with a split skirt for riding.)
- **Q164 The head with light armour: "Bare head (Recommended)"** (2026-12-14): no helmet, the hair showing, as the old
  game draws light armour (heavy armour has its maker's helmet, Q66). (Not a cloth or leather hood by maker lying on the
  shoulders; not a light leather or metal cap.)
- **Q165 The legs under light armour: "Trousers, tall boots (Recommended)"** (2026-12-14): trousers in the lining's
  material and boots to just below the knee, as the old game draws them. (Not trousers tucked into ankle boots; not a
  light shin guard in the shell's material over the boots.)
- **Q166 The light armours' shells on the sheets: "By the armour (Recommended)"** (2026-12-14): a light armour's main
  part, its shell, can be leather or metal in the forge, and the sheets show one material a rarity: the leather armour's
  in leathers, boiled leather, wolfhide, wyvern hide, drakehide and dragonhide; the scale armour's and the brigandine's
  in the heavy sheets' metals, iron, Damascus steel, Blacksteel, Vulcan Alloy (orange at epic, for every maker) and Star
  Metal; the linings cloth, wool, silk, velvet, woven mana and woven starlight, so they stand apart from a leather
  shell. (Not leathers for all three, the scale armour as scaled leather and the brigandine as leather over its plates;
  not the heavy ladder's metals for all three.)
- **Q167 The brigandine's outside: "The maker's cloth (Recommended)"** (2026-12-14): a brigandine is metal plates
  riveted inside a cloth cover; with a metal shell (Q166) its cover is cloth in the maker's own colour (Hearthforge's
  hearth red, as its surcoat), the plates' bands showing as shapes under it and the rivet heads in rows in the shell's
  metal. (Not the metal showing as the old game paints it, riveted horizontal plates with no cloth over them,
  `forge-art.js` 675; not the cover in the lining's cloth.)
- **Q168 Hearthforge's light armour and the light frame: "Approve (Recommended)"** (2026-12-14; `13-hfl-01` to
  `13-hfl-05`): the shared frame the other six makers build on (Q162–Q167): a quilted tunic, the vest, trousers, tall
  boots and bracers, the head bare. The body at most 8 mm through, as in the approved heavy armour; the leather armour's
  open shoulder caps are left out of that measure, which misreads a lifted flap (the magenta check shows no body under
  them).
- **Q169 Abyss's light armour: "Beast hide (Recommended)"** (2026-12-14): its heavy armour a creature's carapace of bare
  metal (Q86, Q87, Q114), each light vest reads as a beast's hide: pointed, thorned scales like a reptile's; the leather
  dark and hide-like with a spined ridge down the back; spikes on the shoulders (as the old game's on its mail and
  leather, `forge-art.js` 617) and spined bracers. Its ladder its heavy armour's: thorns at uncommon, violet teeth and
  the slit-pupil eye stone at rare, bone spines and the jagged star at epic, violet fissures alight at legendary. (Not
  small carapace shells laid over the plain frame at the chest and shoulders; not the frame with only its ladder's marks
  and the shoulder spikes.)
- **Q170 Abyss's brigandine cover: "Black-violet leather (Recommended)"** (2026-12-14): its heavy armour has no cloth
  (Q87), so the cover is the forge's Abyss leather (black with a violet cast, as its grips) over the plates, the rivet
  heads in the shell's metal. (Not a deep violet cloth; not a plain black cloth.)
- **Q171 Abyss's light armour: "Approve (Recommended)"** (2026-12-14; `13-abt-01` to `13-abt-05`): bigger keeled scales
  drawn to a point, each with a lit and a shaded face; a back ridge of small pointed shells, a spine on each; the
  spikes, the cover and the ladder as Q169 and Q170 gave them (the violet teeth and the eye on the upper chest). The
  body at most 8 mm through, the leather's shoulder caps left out as before. One small change reached Hearthforge's
  approved brigandine, told with the question: a backing under its rows, where a slit under the bust let the tunic show
  through; its look otherwise unchanged.
- **Q172 Hellmade's light armour: "Royal, as its heavy (Recommended)"** (2026-12-14): as royal as its reworked heavy
  armour (Q131, Q161): perfectly regular round scales ("drawn with a ruler and a compass") and its heavy armour's ladder
  (Q124): common the flawless bare vest; uncommon broad gold borders at the neckline, armholes and hem, the old game's
  wavy gold line across the chest (`forge-art.js` 618) and gold rivets; rare gold filigree on the breast and the ruby
  lozenge; epic the filigree spreading to the back and bracers, rows of gold lozenges and more rubies; legendary gold
  flames with glowing hearts along the hem. (Not only the old game's marks, the wavy gold line, the gold hem line and
  the ruby, richer by rarity, with no filigree or broad borders.)
- **Q173 A cape with Hellmade's light armour: "The same cape (Recommended)"** (2026-12-14): the heavy armour's royal
  cape (Q131, Q132), from the shoulders to the calves, with its ladder (black, then crimson from rare; gold borders,
  rubies, flames), clasped at the shoulders as light armour has no pauldrons; it swings on step 5's cloth springs in the
  engine. (Not a short shoulder cape to about the waist; not no cape.)
- **Q174 Hellmade's brigandine cover: "As its cape (Recommended)"** (2026-12-14): black at common and uncommon, crimson
  from rare, matching the cape (Q125, Q132); the rivet heads in the shell's metal at common, gold from uncommon. (Not
  crimson at every rarity; not Hellmade's dark oxblood leather, as its grips.)
- **Q175 Elven's light armour: "Smooth and flowing"**, not the recommendation (2026-12-14): ordinary round scales and
  plain plates, the elegance from long curved seams and a sash across the chest rather than from leaf shapes. (Not "Leaf
  scales (Recommended)": scales cut as pointed leaves with a raised midrib, the brigandine in deep green leather with
  leaf-shaped rivet heads, the leather vest tooled with vine lines, leaf points at the collar and hem; not bark and
  leaf, hardened leather shaped like bark plates.)
- **Q176 Elven's light ladder: "As its weapons (Recommended)"** (2026-12-14): common plain leaves; uncommon a living
  vine climbing from the hem, veins on the leaves; rare gilding, gold leaves at the shoulders and an oval green stone at
  the breast; epic leaves and tendrils spreading to the bracers and back; legendary gold leaf wings sweeping up from the
  shoulders and glowing blossoms on the vine. (Not the same without the wings, glowing blossoms along the hem and collar
  at legendary to keep the outline slim.)
- **Q177 Boreal Bolt's light armour: "Hunter, fur collar (Recommended)"** (2026-12-14): the hunters' maker's practical
  ranger's armour against the cold: a fur collar and fur tops on the boots, dark cord lacing up the sides, cord-bound
  bracers, a pouch on the belt; plain scales and brigandine in flat steel. (Not plain, with no fur anywhere; not a short
  fur mantle over the shoulders with a hood hanging at the back.)
- **Q178 Boreal Bolt's light ladder: "As its weapons (Recommended)"** (2026-12-14): common flat steel, dark cord and
  fur; uncommon riveted plates bound with cord; rare silver trim and the hunts tallied as rows of notch marks on the
  breast and bracers; epic silver bands at the shoulders and bracers and the arrow mark on the chest; legendary lines of
  cold light along the seams, the arrow mark alight. (Not fewer marks, without the tallies.)
- **Q179 Elven's light colours: "Pale, white and silver"**, not the recommendation (2026-12-14): a white silk sash, a
  pale grey-green brigandine cover and silver seams (gold from rare, by Q176). (Not "Deep green, silver (Recommended)":
  a green silk sash and the cover in deep green leather; not earthy, a brown leather sash, a forest green cover and
  bronze seams.)
- **Q180 Boreal Bolt's fur and cover: "Grey wolf, blue-grey (Recommended)"** (2026-12-14): grey-white wolf fur at the
  collar and boot tops, the brigandine's cover a cold dark blue-grey cloth. (Not snow-white fur with a deep dark blue
  cover; not brown fur with a brown leather cover.)
- **Q181 Outlaw's light armour: "Scrap, lashed (Recommended)"** (2026-12-14): as its weapons (Q37): scales of mismatched
  scrap steel with notches and hammer marks, the brigandine patched with odd leather and cloth with nails for rivets,
  the leather vest of crudely stitched patched hides, rope lashings at the shoulders, rag-wrapped bracers, a rag scarf
  at the neck. (Not rough but whole, matching pieces of dull, worn metal and leather.)
- **Q182 Outlaw's light ladder: "As its weapons (Recommended)"** (2026-12-14): common the scrap vest; uncommon more
  nails and lashings; rare trophies, fangs and feathers on a cord at the shoulder; epic stolen finery, a noble's gold
  chain or brooch and a silk sash; legendary a looted charm on the chest that glows. (Not more trophies at epic, a skull
  at the shoulder and a fur strip, in place of the finery.)
- **Q183 The Vampiric's light armour: "Thorns and roses, cape"**, not the recommendation (2026-12-14): as its casters
  (Q47): black-iron scales, a high stiff collar, black-iron thorn vines across the breast and shoulders, roses in red
  glass, the leather and the brigandine's cover a deep crimson-black; and a black cape with a crimson lining and a
  standing collar, from the shoulders to the calves, as Hellmade's light armour has (Q173). (Not "Thorns and roses
  (Recommended)", the same with no cape; not bat and blood, bat-wing shoulder plates and blood-red gems.)
- **Q184 The Vampiric's light ladder: "As its casters (Recommended)"** (2026-12-14): common the black-iron vest and high
  collar; uncommon black-iron thorn vines over the breast and shoulders; rare the roses bloom in red glass; epic gold
  edges the thorns and the collar; legendary a great rose at the breast that glows. (Not the roses from uncommon, with
  more thorn vines on the back and bracers at rare.)
- **Q185 Hellmade's light armour: "Approve (Recommended)"** (2026-12-14; `13-hmt-01` to `13-hmt-05`): royal regular
  scales, gold borders from uncommon, the wavy gold chest line and the ruby, the heavy armour's cape, gold flames at
  legendary; as the cape covers the back, the epic filigree went to the bracers and the skirt's front panel. The body at
  most 8.0 mm through (on the tunic's sleeve), no worse than in the approved frame.
- **Q186 The Vampiric's light metal: "Black, then ladder (Recommended)"** (2026-12-14): its scales and bracers black
  iron at common and uncommon, in place of the frame's pale iron and Damascus steel; Blacksteel at rare, Vulcan Alloy at
  epic and Star Metal at legendary, as every maker's. (Not the frame's ladder at every tier, the black iron only in the
  thorn vines and the collar; not black iron at every tier, the ladder's metal only on the collar's rims, the rivets and
  the edges.)
- **Q187 The Vampiric's light leather: "Crimson-black, then reds (Recommended)"** (2026-12-14): the leather vest and its
  bracers crimson-black in place of the brown, grey and green leathers from common to rare (boiled leather, wolfhide and
  wyvern hide, Q166); drakehide at epic and dragonhide at legendary, as every maker's. (Not crimson-black at common and
  uncommon only, as the metal (Q186); not crimson-black at every tier, the ladder only in the fittings and the lining.)
- **Q188 The Vampiric's cape: "Gold edge from epic (Recommended)"** (2026-12-14): the same black cape with its crimson
  lining at every tier; from epic its standing collar and front edges get a gold border, as the thorns and the vest's
  collar do. (Not the same at every tier; not black-iron thorn vines climbing the cape's hem, red-glass roses on them
  from rare and gold from epic.)
- **Q189 Elven's light armour: "Approve (Recommended)"** (2026-12-14; `13-elt-01` to `13-elt-05`): the white silk sash
  knotted at the hip, silver seams (gold from rare), the vine from uncommon, gold shoulder leaves and the green stone at
  rare, tendrils on the bracers and back at epic, gold leaf wings and glowing blossoms at legendary. The body at most
  8.0 mm through, no failures, as in the approved frame.
- **Q197 Outlaw's light armour: "Approve (Recommended)"** (2026-12-14; `13-olt-01` to `13-olt-05`): mismatched scrap
  scales, some notched and hammer-marked; a patched brigandine and leather vest; rope at the shoulders, rag bracers and
  a red rag scarf; uncommon nails and more lashings; rare fangs and feathers on a cord at the left arm; epic a gold
  chain and a blue silk sash; legendary a looted charm with a glowing green stone. 96 renders, no failures, the body at
  most 8.0 mm through, as in the approved makers'.
- **Q198 Boreal Bolt's light armour: "Approve (Recommended)"** (2026-12-14; `13-bbt-01` to `13-bbt-05`): a grey wolf-fur
  collar and boot tops, dark cord lacing up both sides, cord-bound bracers, a belt pouch and a blue-grey brigandine
  cover; uncommon plates bound with cord; rare silver fittings and tally notches; epic silver bands and the arrow mark;
  legendary cold light in the lacing and hem. The manager's own art call, told with the question: the side lacing sits a
  little forward of the side seam and is wider than first built (at the side the arms hid it, and at a sheet's size it
  read as a crack). 96 renders, no failures, the body at most 8.0 mm through.
- **Q199 Which maker's clothing first: "Institute (Recommended)"** (2026-12-14): clothing, step 13's last armour
  category, is the robe, the coat and the garb, each of three parts (the weave, the main cloth; the lining; the trim, a
  fabric or a metal), made by seven makers (the Institute of Magic, the Church of Talos, Elven, Boreal Bolt, Hellmade,
  Outlaw and the Vampiric). The Institute of Magic first, making only clothing and the plainest ("cut plainly, wards
  stitched along its seams like lecture notes"), sets the shared clothing frame; then the Church of Talos, Elven, Boreal
  Bolt, Hellmade, Outlaw and the Vampiric, one maker a batch. (Not the Church of Talos first; not Elven first.)
- **Q200 The clothing's shapes: "As the old game (Recommended)"** (2026-12-14), on all six bodies: the robe ankle-length
  and flared, the front wrapped over (a trim line from the shoulder to the hip), a sash at the waist, wide sleeves with
  trimmed cuffs, a trimmed hem; the coat fitted and belted, with fitted sleeves and tails to the knee open at the front
  below the belt, a trimmed hem; the garb a tunic to the hips with a wide sash and wide sleeves, over the legwear. (Not
  longer and looser, the robe trailing to the floor with bell sleeves, the coat to mid-calf, the garb to mid-thigh; not
  shorter and practical.)
- **Q201 The head with clothing: "Hood down, but can be toggled to up"**, the user's own answer (2026-12-14): a hood in
  the weave resting down on the back and shoulders on all three, and a hood-up state modelled too, hiding most of the
  hair; where it is switched, Q203. (Not "Bare head (Recommended)", the hair showing as with light armour (Q164) and the
  old game's forged clothing; the answer joins the other two options, "Hood down" and "Hood up".)
- **Q202 What is worn below the clothing: "Trousers and boots for males and skirt with long boots for females"**, the
  user's own answer (2026-12-14): under the coat and the garb, men wear trousers and boots, women a skirt and long
  boots; their length Q204, under the robe Q205. (Not "Trousers, boots (Recommended)": trousers in the lining's cloth
  and the light armour's tall boots for all, soft low shoes under the robe; not the tall boots under the robe too; not
  trousers and soft low shoes under all three.) The men's hold for every maker; the women's were asked maker by maker
  since Q221, which names each, so this one holds for the Institute's.
- **Q203 Where the hood is switched: "Per hero, on equipment (Recommended)"** (2026-12-14): a "Hood up" switch beside
  the worn clothing on the hero's equipment screen, saved with that hero; the hero's figure in battle and in menus
  follows it; the inventory's item pictures show the hood down. Step 20's to do (the screens). (Not one game setting,
  "Hoods up", for every hero at once; not per item, each clothing item keeping its own hood state, carried over to
  another hero.)
- **Q204 The women's skirt and boots under clothing: "Short skirt, with boots up to knees"**, the user's own answer
  (2026-12-14): as the manager builds it, a pleated skirt to mid-thigh in the lining's cloth, as the trousers, with
  boots up to the knees; for now the skirt follows the thighs as the armour's skirts do, and gets cloth springs later
  with the other cloth (step 18). (Not "Knee skirt, tall boots (Recommended)": a skirt to just above the knee with the
  light armour's boots to just below it; not "Short skirt, thigh boots", boots over the knee to the thigh; not a long
  skirt to mid-calf over the tall boots.) It holds for the Institute's; the other makers' women since: Q221.
- **Q205 What is worn under the robe: "Soft shoes"**, not the recommendation (2026-12-14): soft low shoes for everyone
  under the robe, nothing else showing, unlike the coat and the garb. (Not "The same as the others (Recommended)": men
  trousers and boots, women a skirt and long boots, the boots showing at the robe's hem and when it moves.)
- **Q206 The Institute of Magic's clothing: "Scholar's gown"**, not the recommendation (2026-12-14): an academic look in
  the Institute's slate blue and silver (its casters' plain scholar's silver, Q45): a stiff standing collar with two
  tabs, a slate-blue stole with silver ends over the shoulders, a row of small buttons; wards only at the stole's ends.
  (Not "Plain, ward-stitched seams (Recommended)": as the old game's line for it, every seam running with tiny ward
  glyphs stitched in silver thread like notes in a margin, a small silver badge at the breast; not bare at common, the
  ward stitching from uncommon up.)
- **Q207 The Institute's clothing ladder: "As its casters (Recommended)"** (2026-12-14), as its casters' rings, star,
  orbit and motes (Q49): common the plain cut (the option's ward-stitched seams read by the manager as the stole's
  wards, after Q206); uncommon silver bands at the cuffs and hem; rare a silver star badge at the breast and on the
  hood; epic a ring of embroidered orbits round the star and along the hem; legendary the stole's wards and the motes on
  the orbits glow. (Not the wards spreading over more seams at each rarity; not scholar's honours, a cord, a stole, a
  chain and a medal.)
- **Q208 A metal trim on clothing: "Metal-thread braid (Recommended)"** (2026-12-14): the trim (the bands at the hem,
  cuffs, front edges and sash) is a fabric or a metal, the player's pick when forging; a metal trim (iron, silver,
  Vulcan Alloy and so on) is woven braid in the metal's tone with a metallic sheen, still cloth that bends with the
  garment. (Not plain cloth bands in the metal's colour, with no sheen; not thin riveted metal plates at the hem and
  cuffs with a metal buckle on the sash.)
- **Q209 The Vampiric's light armour: "Approve (Recommended)"** (2026-12-14; `13-vpt-01` to `13-vpt-05`): built to Q183,
  Q184 and Q186–Q188: a high black-iron collar open at the throat; the black cape lined in crimson with a standing
  collar, clasped on the chest; uncommon black-iron thorn vines over the shoulders and breast; rare red-glass roses on
  the vines and, the manager's addition told with the question, red stones in the cape's clasps; epic gold on the
  collar, the thorn tips, the clasps and the cape's edges and collar; legendary a great rose alight at the breast (pale
  on the still sheets, red light in the game). 96 renders, no failures, the body at most 8.0 mm through. With it all
  seven makers' light armour is approved: Hearthforge's (Q168), Abyss's (Q171), Hellmade's (Q185), Elven's (Q189),
  Outlaw's (Q197), Boreal Bolt's (Q198) and the Vampiric's (Q209).

From step 11, its report (2026-12-12):
- **Q82 The item's size in the hand: "A field on the race (Recommended)"** (2026-12-12; step 11's question on Q2: GM2-P38
  baked each race's size into its body models, and nothing at run time knew it). An optional `itemSize` ("Size in the
  hand", default 1) on `race`, which goes from v2 to v3 (v2 frozen with its upgrade, the fixtures, `data.pak` made
  again), holding the builders' numbers in the nine playable races: human, Half-Beast, lizardman and merfolk 1; elf and
  dark elf 1.04; dwarf 0.871; hobbit 0.773; Goliath 1.162. The hero's figure scales each weapon and shield by it about
  the grip; women and men of a race alike, as the Q59 and Q63 sheets scaled them; GM9's enemy races take the same field.
  (Not a field on `look.body`, one value per body, letting sex or build differ, which nothing asks for; not measured
  from the skeleton, the hand's length against the man's, which gives the Goliath man 1.325, the dwarf man 0.941 and
  every woman about 0.91 of her race's man, not what the sheets showed; not the size in each body model's skeleton
  extras, read from the model, the nine models packs made again and a modder's body setting it in Blender.)
- **Q83 The arrow on a drawn bow: "Nock on string, aimed at grip (Recommended)"** (2026-12-12; the design said only "on
  the nock until `shoot`", GM3-P13). The manager's `hands.py` rule: the arrow's nock end on the string's `nock`, aimed at
  a rest on the bow's grip (the stave's side, on the archer's left), so it lies over the bow hand as the string moves;
  Blender's reference turns it by a Damped Track. The arrow is drawn only while the string follows the drawing hand.
  (Not fixed in the bow's frame and carried by the nock: it can drift off the grip when the hand isn't straight behind
  it; not held in the drawing hand, on its socket, turning with the hand.)
- **Q84 How strongly the rune glyphs glow: "Softer"** (2026-12-12; not the recommendation): 0.6 of the strength of step
  9's glowing runes, in the rune's colour, so a glyph never outshines a legendary part's own glow. (Not 1.0, as step 9's
  maker runes and step 6's test blade, the recommendation; not stronger with the item's rarity.)

From step 16, the paper doll (2026-12-12), on its approval pairs (`claude-work/gm3/step16/approval/pair-*.png`, with its
list of the differences from the old screen, `differences.txt`):
- **Q96 The compact slots: "Approved (Recommended)"** (2026-12-12): a filled slot is a 64 px picture box with the item's
  name and the old meta line ("rarity · Remove") beside it and three numbers below it in the old stat markup (a weapon's
  Power, Accuracy and Crit chance, a staff's or wand's Melee power for Power; an armour's or shield's Armor, Evasion and
  Level; an artifact's description); every number, the parts and the runes in the old forged tooltip; the maker's mark in
  the tooltip's head only; an empty slot the old "Empty · Choose item" button, the off hand under a two-handed weapon the
  old "Occupied by two-handed weapon". The sheet's own fixtures change with it (the slots, and the attributes 6 px lower).
- **Q97 An id the data doesn't know in a slot: "Unavailable, kept (Recommended)"** (2026-12-12): the slot shows the name
  its id gives, "Unavailable" and Q11's text ("This item's data isn't loaded: a mod that adds it may be switched off."),
  with nothing to click; the id stays in the save (Q72). The old game showed such a slot as empty.
- **Q98 The tooltip taller than the old one: "Keep it scrolling (Recommended)"** (2026-12-12): with every number in it the
  forged tooltip passes the old stylesheet's height (70 % of the window) and scrolls inside, the runes below the fold
  until scrolled; the old stylesheet's rule kept.
- **Q99 The narrow doll: "Smaller picture, 2 columns (Recommended)"** (2026-12-12): below about 1000 px a slot's picture is
  48 px and its numbers stand in two columns, so no label or value is cut; GM2's three-column layout of the doll kept.
- **Q100 The figure holding its gear: "Keep 'stand' for now (Recommended)"** (2026-12-12): the figure keeps its `stand`
  clip with the stand-ins in its hands (a two-handed weapon in the right hand only); looked at again when step 18's
  weapon models and step 22's second hand's grip arrive (waiting on those steps).
- **Q101 Where the equip messages show: "As the old game (Recommended)"** (2026-12-12): only on the inventory's status
  line (`#inventory-status`, step 15's window); the sheet has no status line of its own for them.
- **Q108 The 19 px the engine's grid added: "CSS fix now (Recommended)"** (2026-12-12): Q96's pairs were the engine's
  renders, and its grid gave each filled slot's meta row about 19 px that Chromium doesn't (a picture spanning two rows
  shared out past a row's growth limit); the slots are laid out as Chromium lays out the stylesheet (the old spacing),
  by one rule in `sheet.css` (the compact name not clipped) until the engine's grid is fixed, an engine item in
  `Docs/Engine-Plan.md`'s small tasks that removes the rule.
- **Q109 An unavailable slot under the pointer: "No hover (Recommended)"** (2026-12-12): "It stays still under the
  pointer, and its tooltip still shows": Q97's slot has no lift and no hover colours (nothing to click; `sheet.css`, the
  control `pointer-events: none`), its words in the slot as before (it has no tooltip of its own), every other slot's
  tooltip as it was.
- **Q110 When Q99's narrow layout applies: "The slot's own width (Recommended)"** (2026-12-12): the 48 px picture and two
  columns of numbers whenever a slot is too narrow for three columns, with the Field tools rail or without it, so no
  number is ever cut (Q99's "below about 1000 px" left three columns cut from 1001 to 1271 px with the rail, to 1011 px
  without). The engine has no container queries: media widths with and without the rail giving the same (step 16's
  entry in "How it works", with the widths measured).
- **Q111 The rounded dashed borders: "Step 24 + mask until then (Recommended)"** (2026-12-12): Blink dashes a rounded
  border as one path around the box, the engine each side apart; the port goes to the engine's step 24. Until it lands
  the empty slots' borders are masked in the three GM2 empty-doll fixtures (`sheet-doll-dark`, `sheet-doll-light`,
  `sheet-narrow-doll-dark`) and in no other place; step 24 removes the mask. No limit changes.
- **Q119 Two columns cut with the Field tools rail: "One column there (Recommended)"** (2026-12-13): with the rail
  beside the page, from 842 to 1000 px of window, where a slot has 107–160 px and two columns of numbers need 160.3, each
  slot shows its numbers in one column (91.1 px at the widest), the slots taller; nothing cut at any width from 820 to
  1920 px, with the rail or without it.
- **Q120 The narrow pages' bar: "Mask + fix in step 24 (Recommended)"** (2026-12-13): the engine paints the page under
  the page's transparent horizontal scrollbar track, where Chromium shows the document's background; the bar's strip is
  masked in the `doll-narrow-*` fixtures until the engine's step 24, which takes the scrollbar track's clip as a seventh
  gap and removes the mask. No limit changes.
- **Q121 The names beside the picture with the rail: "Picture above (Recommended)"** (2026-12-13): with the rail beside
  the page, wherever the text column beside the 48 px picture is narrower than the widest word of a name or a meta line
  (119.8 px, a masterwork's rarity tag; from 842 to 1059 px of window, the column 47–119.7 px), the picture sits above
  the name and the meta line, which take the slot's whole width; from 1060 px, with the rail as a drawer (840 px and
  under) and without the rail, beside them.
- **Q129 A slot narrower than its rarity tag: "Narrower padding (Recommended)"** (2026-12-13): with the rail beside the
  page from 841 to 879 px a slot has 107–119.66 px inside its padding, less than a masterwork's tag (119.8 px; to 849
  px an uncommon's, 109.6), so the tag reached into the slot's padding; there the slot's padding is 4 px instead of 12
  (123 px at the narrowest) and every tag fits. From 880 px and with the rail as a drawer, 12 px as before.
- **Q133 The armour types in the catalogue: "As the weapons (Recommended)"** (2026-12-13): each armour type a forge row
  as the weapon types' ("Forge: Full Plate", "Random parts and materials · Level 30 · Heavy", Forge), the old label of
  its category (Heavy, Light, Clothing, Shield; the old `itemTypeLabel`) in the place of the weapons' Melee or Ranged.
- **Q134 The masterworks and Exotics in the catalogue: "Like an item (Recommended)"** (2026-12-13): each as an item's
  row, its name with its rarity's accent and tag (the Exotic's moving wave still in the fixtures, as everywhere), "Weapon
  · Spear · Level 30", and Forge.
- **Q135 The runes in the catalogue: "Inventory's wording (Recommended)"** (2026-12-13): a rune's row as the inventory
  words it, its name, its rarity tag and "Rune · Empowering rune · Not sold by shops", with Add.
- **Q136 Where the runes are: "A Runes filter (Recommended)"** (2026-12-13): a sixth filter, Runes, as the inventory
  has; the runes also under All and in the search.
- **Q137 A forge row's picture: "A fixed sample (Recommended)"** (2026-12-13): one sample of the type, made as the old
  masterwork templates are made (every draw 0.5) at the level the row forges at, the same every time; a masterwork's row
  shows itself, made the same way. Step 20 draws it; step 17 gives the row its sample item through `IItemViews`.
- **Q138 Where the families' models are packed: "A pack per family (Recommended)"** (2026-12-13, from step 18's
  report): `models-weapons.pak` (the weapon parts and the arrows) and `models-casters.pak` (the staffs' and wands'
  settings, stones, handles and inscriptions), beside `models.pak` as the race packs are (the game mounts every
  `models-*.pak`); `models.pak` doesn't change; armour and shields get packs of their own with step 18's second batch,
  split near 100 MB.
- **Q139 What of the families is committed: "Packs only (Recommended)"** (2026-12-13, from step 18's report): the
  Blender sources (the scripts and their tables) and the two packs; no `.glb` (`make-parts.sh build` writes them into
  scratch, `check` builds afresh and proves each committed pack the same bytes); the tests read the packs; nothing large
  in the repo outside the packs.
- **Q140 The details' motion: "Rock about the front (Recommended)"** (2026-12-13): the details' picture rocks 30° each
  way, a whole sway every 8 s, a sine slowest at each side, as the carousel's emblem sways (Q67, Q78). A weapon lies
  point to the right, its flat tilted 15° up toward the light, rocking about its length; the other kinds stand upright
  from the front, rocking about the upright. (Not a whole turn, not a three-quarter rest: shown for the approval and
  taken out.)
- **Q141 The bow in the details: "Lying across (Recommended)"** (2026-12-13): the bow lies across the box as the swords
  do, its string up, rocking about its length (the old drawings stood it upright: `forge-art.js` 547–549). The stills
  keep it rising at 45° (Q144).
- **Q142 The armour's still: "From the front (Recommended)"** (2026-12-13): an armour piece's still is the piece alone
  as fitted to its mannequin, seen from the front (not turned three-quarter).
- **Q143 Armour in the details: "On the piece (Recommended)"** (2026-12-13): the details frame the piece itself, the
  mannequin wearing it cut by the box's edges (not the whole mannequin in the box).
- **Q144 The stills' poses and margins: "As shown (Recommended)"** (2026-12-13): blades and bows rise at 45° to the
  right, their flat turned 30° toward the viewer; shields and goods stand upright, turned 30° to the left; a tenth of
  each side kept clear in the stills, 8 % in the details.
- **Q145 The ink: "Thin small, study large (Recommended)"** (2026-12-13): the stills' outline and inner lines 1.0 and
  0.6 px at device scale 1, the details' the study's 2.3 and 1.25 px; the new-style glow's spread 4.7 times the outline
  in both (Q30).
- **Q146 The light: "The art study's (Recommended)"** (2026-12-13): the study's sun, fixed to the camera, strength π,
  0.8° across, from the front left about 28° up, the same in every picture (not the emblems' light from the front).
- **Q147 The ground: "The boxes' own ground (Recommended)"** (2026-12-13): the views are transparent over the boxes' CSS
  ground and the rarity's radial glow (inventory.css, the old `.forged-art`'s); nothing of the ground is drawn in 3D.
- **Q148 The magic strings: "They glow (Recommended)"** (2026-12-13, from step 18's swatch sheet): the six magic strings
  (magithread, woven mana, voidthread, woven starlight, gold-vulcan thread, dragonvein) glow in their old glow colour,
  as in the old game; the palette rule gains the line "a thread's body glows when its material has a glow", at the
  strength the sheet's "+ glow" column showed, the old colour at 0.8 ("How it works", step 18).
- **Q149 The catalogue's captures: "Approve (Recommended)"** (2026-12-13): step 17's fifteen fixtures (each in one
  theme, the two themes taken in turn; 30 pairs at 1 and 1.65) approved, their Chromium goldens captured headless.
- **Q150 A masterwork's row named: "Its own name (Recommended)"** (2026-12-13): the masterwork's own name, as the old
  templates name it ("Stunted Sword"), not its sample's (a forged masterwork's name adds a word its runes give,
  "Exalted Stunted Sword", which the next forging may not); the search matches that name.
- **Q151–Q155 The five sounds, by ear** (2026-12-13; three candidates each, played with `play-sounds.sh --candidates`):
  `weapon-equipped` b, drawn slowly from leather (Q151); `armor-equipped` b, a buckle snapped shut (Q152);
  `artifact-equipped` c, a ring slipped on (Q153); `item-unequipped` a, a buckle undone and the piece set down (Q154);
  `item-forged` a, one hammer strike (Q155). No changes; the levels as heard.
- **Q156 The flail's chain as filmed: "Approve (Recommended)"** (2026-12-13, from step 18's film, GM3-P9): the presets
  stay as they are, one per maker (`data/springs/flail-chain-<maker>.json`): stiffness 0.1, gravity 1 down, drag 0.2,
  the hit radius the maker's ball's. The film: three heroes playing idle, advance, three swings and idle at 30 a second,
  `/var/home/Vatrix33/.cache/stat-fick-build/claude-work/gm3/step18/flail-film/<hero>/playing.mp4` and its frames
  (`hobbit-hearthforge`, `goliath-roundtable`, `goliath-elven`) with a strip of each swing beside them
  (`<hero>-strip.png`), on the PC only.
- **Q157 The parts' sheets against Blender: "One parts set (Recommended)"** (2026-12-13, from step 18's measures): the
  parts alone are held to a limit set of their own, `ReferenceLimits.Part`: M6's with the limits the sheets measured past
  widened to the worst plus about a tenth, the rule of GM2's Q55, Q70 and Q81, measured on the GPU and on lavapipe after
  the faces that lay in one plane were stood 0.2 mm apart (the manager's call of the same day); the missed lines stay at
  M6's 2 % and no other set changes. The worst per limit and its sheet:
  - inside pixels: 26 of 323,840, one in 12,455 (the Church of Talos's wand handles, both drivers): one in 11,000;
  - edge pixels: 555 of 300,800, one in 542 (the Vampiric hand on round staffs, lavapipe; 552 on the GPU): one in 490;
  - the edges' mean: 4.24 levels (the Abyss flail, both drivers): 4.7;
  - extra lines: 11.90 % (Outlaw's metal club, lavapipe; 11.15 % on the GPU): 13.1 %;
  - total ink: 11.94 % (Dwarven's wand handles, the GPU; 11.86 % on lavapipe): 13.1 %;
  - coverage: 0.166 (Outlaw's metal club, both drivers): 0.183;
  - unlike ink: 15.07 % (the Elven hand on Dwarven wand handles, the GPU; 15.04 % on lavapipe): 16.6 %;
  - missed lines (kept): 1.64 % (Outlaw's metal club, lavapipe), under M6's 2 %.
  Before the faces were stood apart the inside worst was the Hearthforge dagger's, 72 of 249,600 (its sheath ends).
- **Q158 The item pictures' limits against Blender: "Accept as measured (Recommended)"** (2026-12-13):
  `ReferenceLimits.ItemPicture` stays as step 14 set it, M6's with the edges' mean 6.6, the stray pixels one in 5,800,
  the edge pixels beyond one in 160,000 and the shadows' left over 14 %, judged above `ShadowFloor` 0.1 (0 in every
  other set); each the worst measured on the GPU and on lavapipe plus about a tenth (`Docs/Renderer-3D.md`, "The item
  pictures against Blender"). (Not: tightened, and the edges' and shadows' differences looked into.)
- **Q159 The bow's string in the stills: "Accept it (Recommended)"** (2026-12-13): the string (3.6 mm, 0.3 px at a
  row's size) isn't drawn in the bow's stills, falling at exactly 45° between MSAA's four samples in every pixel, as
  the approved stills showed it. (Not: the stills drawn at twice their size and scaled down; not a thicker string in
  the models.)
- **Q160 The bow's details box: "420×112 like weapons (Recommended)"** (2026-12-13): the bow lying (Q141), its details
  box is 420 × 112 px as the weapons' (not step 15's upright 420 × 150, `is-upright`). Step 20's to do (the screens).

From step 18's second batch (2026-12-14), its report at GM3-P23's re-measure point: the approved heavy armour built on
the average man and packed came to about 1,014 MB for the 540 garments on the six bodies, sixteen times the plan's
estimate (scratch: `claude-work/gm3/step18/b2/proto/`):
- **Q190 The armour's size: "Share pieces, in git (Recommended)"** (2026-12-14): an armour on a body is a list of piece
  models, each stored once per maker and body where its geometry and materials repeat; the packs stay in git, each file
  under 50 MB (the manager's rule of the same day: GitHub's recommended largest file). The manager's condition: the real
  totals measured when built, and a stop above about 450 MB ("How it works", step 18, batch 2a: they came to 410.2 MB:
  the garments 391.1 MB, the shields 14.3 MB, the mannequins 4.8 MB). (Not: slots whose tones climb the rarity ladder,
  step 13's materials written again as roles, about 250 MB; GM2-P46's smaller model record, engine work outside the
  step; a lighter build of the dense pieces, a change to the approved look; or the garments as they are, about 1 GB.)
- **Q191 The cloths' tones: "Armour's tones (Recommended)", step 13's, for all ten fabrics, everywhere** (2026-12-14):
  the ten fabrics that are also strings (wool, linen, steel thread, golden thread, magithread, woven mana, voidthread,
  woven starlight, gold-Vulcan thread, dragonvein), which had batch 1's tones in their records and other tones on the
  approved armour sheets, take step 13's (`arm13.py`'s `CLOTHS`), and the bowstrings with them; the leathers, silk and
  velvet, which had none, take step 13's too. (Not batch 1's for all ten; not a tone of their own for a cloth in the
  record.)
- **Q192 A magic thread worn: unlit, "Unlit as a lining (Recommended)"** (2026-12-14): only a string glows (Q148); a
  magic cloth lining an armour stays unlit, as the legendary sheets show the woven starlight lining
  (`ItemPalettes.Part`'s `threadGlows`).
- **Q193 The fit woman's bust preset: "Variant B for now (Recommended)"** (2026-12-14): the female mannequins, packed
  since batch 2a (`models-mannequins.pak`), carry step 5's bust chains, whose preset the game's data hadn't (the editor
  reported each as a missing reference); `bust` comes into `Assets/Data/data/springs/` at step 5's variant B
  (stiffness 3.0, gravity 0.1, drag 0.2, no hit radius, its cone 7°), as the tails' presets are, until the user picks
  a variant per kind. (Not the packed mannequins without their bust chains; not an editor that lets a game pack's
  preset be missing.)
- **Q194 The editor's open: the game's own packs' files listed unread, "List them unread (Recommended)"** (2026-12-14):
  the editor read every entry of every game pack at each open (decompressed and hashed), 5.1 s and 4.0 GB allocated an
  open before the armour; the four garments packs built first added 7.5 s and 8.0 GB, all twelve about 25 s and 27 GB
  more projected, and with the four the editor's tests ran the machine out of memory (the OOM killer took the test host
  after 359 of 683 tests). The game's packs' files are listed by their index's path and length, unread; their records
  read as before, the opened pack's own entries in full; a damaged game file shows when it is used (`Docs/Editor.md`,
  Q194). (Not: one read per process shared by the sessions; the tests without the armour's packs; fewer tests at once.)
  Its premise was wrong (found after the answer): the game's models are records (kind `model`), not files; the only
  files are `ui.pak`'s fonts and pictures, so an open with ten of the armour's packs still took 22.4 s and allocated
  23.0 GB. Corrected by Q195.
- **Q195 The editor's open: every game record unread till used, "All unread till used (Recommended)"** (2026-12-14,
  correcting Q194's premise): at an open every game record is listed from its pack's index (path and length) with its
  kind and version from its first bytes, and read in full only when used: shown, previewed, copied into the mod, or
  needed by a check; a damaged game record shows when used, not at the open; the opened pack's own entries are read in
  full as now; editor only; Q194's change kept as the base. Measured before it: an open with ten of the armour's packs
  22.4 s and 23.0 GB allocated with Q194's change alone, 0.28 s and 0.12 GB reading nothing under `models/`. Two engine
  additions for it, the manager's call (2026-12-14): `PackFile.ReadStart` (an entry's first bytes, not checked against
  its hash) and `RecordSerializer.RootType` (`Docs/Assets.md`; `Docs/Editor.md`, Q195). (Not: models read lazily only;
  a per-process cache of the reads.)
- **Q196 The mod check at a start: "Ship the game's results (Recommended)"** (2026-12-14): a start with a mod that loads
  read and checked every game record (GM1 step 6b's game side): 4.7 s in the mod check with the forged items' packs,
  8.1 s with four of the armour's twelve packs, about 16 s projected with all twelve (the game's Release build, a valid
  one-record mod, 5 rounds' medians, GM1 step 6b's method). The build writes, for each game record, its check result
  over the game's data alone and what it asked (paths, folders listed, the mounts), with every record's kind, in a small
  record in `data.pak` (`data/mods/game-results`, `make-data-pack.sh`), tied to the game's packs by a hash of their
  names and indexes; a start reads and checks a game record only when the mod touches what it asked, the answers exactly
  the full check's; missing, unreadable or made over other packs: the full check as before, never a lighter one. The
  editor's checks share it (`Docs/Editor.md`, Q196). `make-data-pack.sh --check` and the game's
  `GameCheckResultsTests` fail when it is stale. `Docs/Assets.md`, "The mod check's game side, shipped". Measured at the
  batch's end over the 28 packs (nine starts each): the mod check 12.0 s and the start 15.0 s with the full check, 0.32 s
  and 3.5 s with the record shipped.
  (Not: checking the game's records in the background after the start; a cache in the player's folder.)
- **Q210 The garments' and the shields' sheets against Blender: "Own set each (Recommended)"** (2026-12-14, from step
  18's second batch's stop on the sample's measures): the sample's 18 garment sheets are held to
  `ReferenceLimits.Garment` and the 15 shield sheets to `ReferenceLimits.Shield`, each M6's with the limits its sheets
  measured past widened to the worst of the GPU and lavapipe plus about a tenth (the rule of GM2's Q55, Q70 and Q81, as
  Q157); `Part` and `DetailedFigure` stay as they are. Measured under no limits, with the edges' mean to three places:
  under `DetailedFigure` 13 of the 18 garment sheets and 10 of the 15 shield sheets failed on both drivers, under `Part`
  none of the garments and two shields on the GPU (one on lavapipe). The worst per limit and its sheet:
  - garments, inside pixels: 78 of 1,510,400, one in 19,364 (the Dwarven chainmail on the strong man, lavapipe; 49 on the
    GPU): one in 17,500;
  - garments, edge pixels: 2,536 of 1,510,400, one in 595 (the same sheet, the GPU; 2,472 on lavapipe): one in 540;
  - garments, the edges' mean: 4.384 levels (the Church of Talos's splint mail on the slender woman, lavapipe; 4.382 on
    the GPU): 4.8;
  - garments, M6's kept: unlike ink 2.56 % (the Dwarven full plate on the slender woman, both drivers), missed lines
    0.16 %, extra lines 2.16 %, the total ink 7.87 %, the coverage 0.109;
  - shields, inside pixels: 3 of 313,600, one in 104,533 (the Hearthforge kite shield, lavapipe; 1 of 266,240 on the GPU,
    its tower shield): one in 90,000;
  - shields, edge pixels: 421 of 149,760, one in 355 (the Hearthforge buckler, the GPU; 418 on lavapipe): one in 320;
  - shields, the edges' mean: 4.705 levels (the Roundtable kite shield, the GPU; 4.698 on lavapipe): 5.2;
  - shields, unlike ink: 4.29 % (the Hearthforge kite shield, the GPU; 4.19 % on lavapipe): 4.7 %;
  - shields, extra lines: 3.48 % (the Roundtable kite shield, lavapipe; 3.42 % on the GPU): 3.8 %;
  - shields, M6's kept: missed lines 0.13 %, the total ink 6.06 %, the coverage 0.107.
  Each new limit was shown to fail just under its measured worst. (Not: `Part`'s set for the garments, which they pass
  with its lines far looser than they need, with a shield set; one set for both; `Part` widened for both.) On the remade
  armour and Outlaw's shields four of these limits were widened by the same rule on 2026-12-21; those hold: Q342.

From step 13's clothing, the seven makers' looks and approvals (2026-12-15 to 17), on the manager's sheets (scratch:
`claude-work/gm3/step13/for-user/`, `13-<maker>c-01` to `-08`: the robe, the coat, the garb, the bodies, in motion, the
hood, from behind, the hood at legendary). Where a later question changed an answer both are listed, and the later one
is named as the one that holds:

- **Q211 The Institute of Magic's clothing: "Approve (Recommended)"** (2026-12-15; `13-imc-01` to `-06`): the robe, the
  coat and the garb, the hood down and up, and with them the shared clothing frame. Two small flaws named with the
  question were fixed without showing them again: a kink in the skirts' side outline at the thigh, seen from behind, and
  a pale line at the boots' ankles. A third, found afterwards: Q222.
- **Q212 The stole on the Institute's robe: "Ends at the sash (Recommended)"** (2026-12-15), as the coat's; its long
  ends crumpled whenever a leg was raised. (Not long, to the thigh.)
- **Q213 The Church of Talos's clothing: "Storm priest (Recommended)"** (2026-12-15): a short blood-red cape over the
  shoulders with a jagged lower edge, closed at the chest by two round clasps, a metal bolt hanging below them. (Not an
  altar vestment, a long red panel front and back; not a stormcaller's half-cape over one shoulder.)
- **Q214 How much of it is always blood red: "Only the added pieces (Recommended)"** (2026-12-15), with gold edges; the
  garment and the hood show the player's materials. (Not the hood too; not nothing fixed.)
- **Q215 The Church's hems: "Straight, zigzag stitched (Recommended)"** (2026-12-15): a straight trimmed hem, a
  lightning zigzag embroidered above it. (Not cut in jagged points.)
- **Q216 The Church's clothing ladder: "As its armour (Recommended)"** (2026-12-15): uncommon the zigzag above the hem;
  rare gold edging, the storm emblem on the clasp and the back, a gold chain; epic blue stones and a second zigzag;
  legendary the bolts alight in storm blue. The uncommon clasps' metal: Q320. (Not a growing storm, the lightning
  spreading up the cloth.)
- **Q217 Elven's clothing: "Long silk sash (Recommended)"** (2026-12-15): its armour's white silk sash from the left
  shoulder to the right hip, the ends longer and falling beside the skirt; long curved silver seams down the garment.
  (Not a silk shawl; not a second, shorter layer of silk over the skirt.)
- **Q218 How much of it is always pale: "Silk and seams (Recommended)"** (2026-12-15): the silk white, the seams silver,
  gold from rare; the garment, the trim and the hood the player's materials. (Not the hood too; not nothing fixed.)
- **Q219 Elven's hems: "Straight, curved line (Recommended)"** (2026-12-15): a straight trimmed hem, one long flowing
  line stitched above it like a wave. (Not cut in soft waves.)
- **Q220 Elven's clothing ladder: "The same, no wings (Recommended)"** (2026-12-15), as its light armour's: uncommon the
  living vine from the hem; rare gold, gold leaves at the shoulders, the green stone on the sash; epic leaves to the
  sleeves and the back; legendary glowing blossoms and a collar of gold leaves in place of the armour's wings, which
  would cut into the hood. (Not the wings too; not the vine alone.)
- **Q221 The Church's clothing, not approved yet, in the user's words: "The females do not need a skirt for this
  maker"** (2026-12-15): no pleated skirt under its coat and garb (it had followed Q204). From here on the women's
  legwear was asked maker by maker, so Q202's and Q204's skirt and long boots hold for the Institute alone; the others':
  the Church Q223, Elven Q225 to Q227, Boreal Bolt Q233, Hellmade Q244 to Q246, Outlaw Q251, the Vampiric Q260 and Q304
  to Q306. The men's trousers and boots (Q202) stay for every maker.
- **Q222 The robes' movement: "Keep the fix (Recommended)"** (2026-12-15): Q211's sheets had shown the poses from the
  front alone; from behind the feet came 13 to 24 cm through the back of the Institute's robe, and the garb's back hem
  tore into a step. The manager found both, told the user and corrected them in the shared frame: the Institute stays
  approved with the corrected movement, and every maker uses it. (Not a softer fold at the knee.)
- **Q223 The Church's women under the coat and the garb: "B: tall boots"**, not the recommendation (2026-12-15;
  `13-ctc-q-legwear`): trousers in the lining's cloth with the taller boots of the Institute's women, to the knee. (Not
  "A: as the men (Recommended)".)
- **Q224 The rest of the Church's clothing: "Approve (Recommended)"** (2026-12-15; `13-ctc-01` to `-07`), the sheets
  made again with Q223's legwear for the record.
- **Q225 Elven's women under the coat and the garb: "Trousers (Recommended)"** (2026-12-15), as on its light armour.
  (Not the short skirt.) Changed by the user the same evening, in their words: "One thing of note for the elven stuff: I
  want skirts for elven females. Their skirts are a bit shorter than institute clothes with ankle-high boots and
  thigh-highs". The skirt holds, as Q226 and Q227 settle it.
- **Q226 Elven's thigh-highs: "A: white silk (Recommended)"** (2026-12-15; `13-elc-q-stockings`), always white; the line
  at their top silver, gold from rare. (Not the lining's cloth.)
- **Q227 Their lengths: "Skirt a bit shorter"**, not the recommendation (2026-12-15): the skirt about 7 cm shorter than
  the Institute's; the thigh-highs and the ankle boots as shown. (Not "Yes, like this (Recommended)", 4.5 cm shorter;
  not longer.)
- **Q228 The same under Elven's light armour: "Clothing only (Recommended)"** (2026-12-15): the light armour keeps its
  trousers and knee-high boots (Q189). (Not the light armour too.)
- **Q229 The rest of Elven's clothing: "Approve (Recommended)"** (2026-12-15; `13-elc-01` to `-08`), the sheets made
  again with the women's new outfit for the record.
- **Q230 Boreal Bolt's clothing: "Fur-edged hood (Recommended)"** (2026-12-15): a thick wolf-fur edge on the hood (down
  a fur collar, up a fur frame round the face), dark cord lacing up both sides, a pouch at the waist. (Not a short fur
  mantle; not plain, without fur.) It holds in Q237's rework.
- **Q231 Boreal Bolt's hems: "Straight, cord-stitched (Recommended)"** (2026-12-15). (Not fur at the hems and cuffs; not
  plain trimmed hems.) Changed by Q238 to Q240, which hold: the hems are fur, the cord stitches sew the seams.
- **Q232 Boreal Bolt's clothing ladder: "As its armour, in cloth (Recommended)"** (2026-12-15): uncommon leather patches
  bound with cord; rare silver fittings and rows of hunt tally marks; epic silver bands on the sleeves and the arrow
  mark; legendary cold light in the lacing and the hem, the arrow mark glowing. (Not steel plates at the shoulders; not
  without the tally marks.) It holds in Q237's rework.
- **Q233 Boreal Bolt's women under the coat and the garb: "Trousers, fur boots (Recommended)"** (2026-12-15): trousers
  and knee-high boots with wolf-fur tops, as on its armour. (Not a skirt with fur boots, over bare thighs or leggings.)
- **Q235 Boreal Bolt's clothing, not approved, in the user's words: "I want Boreals clothing to have a more cold-area
  feeling. Stuff like jackets, pelt-robes and leather coats"** (2026-12-16): Q237 to Q240.
- **Q237 What is leather and fur, and where the player's fabric shows: "Leather and pelt outside (Recommended)"**
  (2026-12-16): the outside always Boreal Bolt's brown leather and grey wolf fur; the player's fabric on the hood, the
  lining, the sash and the tunic in the open front. (Not leather dyed as the fabric; not a fabric body with much fur.)
- **Q238 Boreal Bolt's robe: "Wolf pelt on heavy hide (Recommended)"** (2026-12-16): a large wolf pelt over the
  shoulders and the back down to the waist; below it a heavy hide robe with wide fur bands down the front, at the cuffs
  and the hem. (Not shaggy fur all over; not smooth hide, the fur inside.)
- **Q239 Boreal Bolt's coat: "Fur-lined leather coat (Recommended)"** (2026-12-16): thick leather, the fur lining turned
  out as a wide collar and lapels, big fur cuffs, a fur hem; belted, the seams sewn in dark cord. (Not a ranger's long
  coat; not a patched hide coat.)
- **Q240 Boreal Bolt's garb: "Thick parka (Recommended)"** (2026-12-16): padded and quilted, closed in front with horn
  toggles and cord loops, a fur-edged hood, fur cuffs, a fur hem. (Not a short leather jacket; not a pelt vest over a
  tunic.)
- **Q241 Hellmade's clothing: "Infernal court dress (Recommended)"** (2026-12-16): a fitted royal uniform, a
  double-breasted front with two rows of gold fastenings, a high standing collar, wide turned-back cuffs, gold
  embroidery; no cape. (Not with the armour's cape; not a royal mantle with a train.)
- **Q242 Hellmade's own colours: "Collar, cuffs and front (Recommended)"** (2026-12-16): these black, crimson from rare,
  with gold edges; the rest and the hood in the player's fabric. (Not only gold and rubies; not the whole outside.)
- **Q243 Hellmade's hems: "Straight, broad gold border"**, not the recommendation (2026-12-16). (Not "Cut in flames
  (Recommended)"; not straight with embroidered flames.)
- **Q244 Hellmade's women under the coat and the garb, in the user's words: "A royal dress"** (2026-12-16); Q245 to
  Q247. (Not "Skirt, dark tights, tall boots (Recommended)"; not a short skirt and thigh-highs; not trousers.)
- **Q245 The dress's length: "To the ankles (Recommended)"** (2026-12-16): a full gown, its wide skirt in deep folds,
  the coat or the garb over it, gold-edged shoes just visible. (Not to mid-calf; not long behind and open in front.)
- **Q246 The dress's colours: "Black, crimson from rare (Recommended)"** (2026-12-16), a broad gold border at its hem.
  (Not the player's lining; not the player's main fabric.)
- **Q247 Hellmade's clothing ladder: "The armour's, in thread (Recommended)"** (2026-12-16): common plain, gold
  fastenings, a narrow gold hem; uncommon the broad gold borders; rare gold filigree on the front and the cuffs and a
  ruby at the collar; epic rows of lozenges with rubies; legendary embroidered gold flames with glowing hearts. (Not the
  broad borders from common; not fewer steps on the cloth.)
- **Q248 Boreal Bolt's second version: "Approve (Recommended)"** (2026-12-16; `13-bbc-01` to `-08`), with the manager's
  own calls told in the question: the robe's leather patches at the elbows, its tallies and arrow on the pelt's strap;
  the coat's tallies on the belt, the arrow in the buckle; legendary light behind the parka's toggles.
- **Q249 Outlaw's clothing: "Ragged road bandit (Recommended)"** (2026-12-16): worn, patched cloth with big crude
  stitches, a tattered half-cape over one shoulder, the red rag scarf, rope and crossed belts with pouches, rag-wrapped
  forearms; lopsided on purpose. (Not a dashing highwayman; not a desert raider.)
- **Q250 Outlaw's hems: "Torn and uneven (Recommended)"** (2026-12-16), some of the tears mended with crude stitches.
  (Not slanted and rough-stitched; not straight with patches.)
- **Q251 Outlaw's women under the coat and the garb: "Trousers as the men"**, not the recommendation (2026-12-16):
  patched trousers with mended knees, worn boots bound in rope. (Not "Ragged skirt over trousers (Recommended)"; not a
  torn skirt over bound legs; not shorts and tall boots.)
- **Q252 Outlaw's clothing ladder: "As its armour, in cloth (Recommended)"** (2026-12-16): common patches, rope, rags;
  uncommon more stitching, lashings, nail studs; rare fangs and feathers on cords; epic a noble's gold chain and a blue
  silk sash; legendary a looted charm that glows. (Not more and more loot; not trophies of the hunt.)
- **Q253 The half-cape's cloth: "Drab canvas, patched"**, not the recommendation (2026-12-16): brown-grey canvas with
  odd patches, as its brigandine's cover; the red scarf stays the only bright spot. (Not "Faded red, as the scarf
  (Recommended)"; not the player's lining.)
- **Q254 The patches: "Odd leather and cloth (Recommended)"** (2026-12-16): small ones in brown hides, drab green and
  grey-blue, a handful a garment. (Not shades of the player's fabric; not large mixed panels.)
- **Q255 Outlaw's three shields: "Stolen and defaced"**, not the recommendation (2026-12-16): once fine knightly
  shields, dented and notched, the old crest scratched out and a crude red mark painted over it. (Not "Looted and nailed
  together (Recommended)"; not hide over a frame.)
- **Q256 Their ladder: "As its weapons (Recommended)"** (2026-12-16): uncommon more nails and lashings; rare fangs and
  feathers on a cord; epic a noble's gold crest nailed on and a silk ribbon; legendary a looted charm glowing at the
  boss. (Not more spikes.)
- **Q257 Hellmade's clothing, not approved yet: the user's own changes, told here in design words** (2026-12-16): the
  women's outfit is a kind of royal dress, so it gets an open, low neckline as most such dresses have; the men's robe is
  to be a little more like a suit. Q261 to Q263 settle them.
- **Q258 The Vampiric's clothing: "Gothic lace and roses (Recommended)"** (2026-12-16): a laced corset waist, black lace
  at the collar, the chest and the cuffs, embroidered thorn vines, red roses; no cape, so the hood can be worn up or
  down. (Not with a cape; not a night count's evening dress; not bat and blood.)
- **Q259 The Vampiric's hems: "Black lace edge (Recommended)"** (2026-12-16): a band of scalloped black lace hanging
  below the cloth's edge. (Not pointed like bat wings; not straight with a thorn vine.)
- **Q260 The Vampiric's women under the coat and the garb: "Long narrow gown"**, not the recommendation (2026-12-16): a
  slim black gown to the ankles with a slit at one side, dark stockings, heeled shoes; the men trousers and black boots.
  (Not "Layered gothic skirt (Recommended)"; not a short ruffled skirt; not trousers.) The gown's cut was changed by
  Q304 to Q306, which hold.
- **Q261 The neckline of Hellmade's women: "V-shaped, open collar"**, not the recommendation (2026-12-16): the collar's
  edges run down into a V, edged in gold. (Not "Heart-shaped, open collar (Recommended)"; not square; not off the
  shoulders.) Its depth: Q271 and Q273.
- **Q262 On which of Hellmade's pieces: "All three (Recommended)"** (2026-12-16), the robe, the coat and the garb; the
  raised hood's cloth covers it. (Not the robe and the garb; not the robe alone.)
- **Q263 Hellmade's men's robe: "Long open frock coat (Recommended)"** (2026-12-16): lapels over a buttoned waistcoat
  and a white neckcloth, squared shoulders, narrow sleeves, the skirt to the ankles and open in front over trousers and
  black boots. (Not a suit above and a closed robe below; not the same front, tailored.)
- **Q264 The neckline of the Vampiric's women: "Open, with lace choker (Recommended)"** (2026-12-16), edged in black
  lace, a black lace choker with a small red rose. (Not with a tall lace collar; not a closed, high one.) Its cut was
  changed by Q274, Q307 and last by Q318, which holds; the choker and the lace edge stay.
- **Q265 The Vampiric's clothing ladder: "Roses from common"**, not the recommendation (2026-12-16): common already one
  red rose; uncommon lace and thorns; rare a garland of roses; epic gold thread; legendary roses that glow. (Not "As its
  armour, in lace (Recommended)"; not silver for the gold.)
- **Q266 The Vampiric's own colours: "Lace, corset and cuffs own (Recommended)"** (2026-12-16): black with crimson
  lacing; the body, the sleeves, the skirt and the hood show the player's fabric; the gown under the coat and the garb
  is black. (Not only the lace and thorns; not mostly black.)
- **Q267 The Vampiric's men's chest: "Laced waistcoat, lace jabot (Recommended)"** (2026-12-16): a black waistcoat laced
  up the front in crimson, a fall of black lace at the throat, a red rose pinned beside it. (Not an open shirt collar;
  not a high closed one.)
- **Q268 The Vampiric's sleeves: "Lace falling over the hand (Recommended)"** (2026-12-16): a tight black cuff, a wide
  ruffle of black lace over the wrist, the robe's the longest. (Not long and pointed; not wide and hanging.)
- **Q269 Outlaw's clothing: "Approve (Recommended)"** (2026-12-16; `13-ouc-01` to `-08`). (Not with fewer patches.)
- **Q270 Outlaw's three shields: "Approve (Recommended)"** (2026-12-16; `13-ouc-09-shields`): the red mark a skull over
  crossed swords, on the buckler a cross of swords; at epic a nailed-on gold crown. (Not a smaller mark.)
- **Q271 Hellmade's reworked clothing, not approved yet: the user's own change, told here in design words**
  (2026-12-16): the neckline's V on the women's outfits ends too high; it goes deeper, to a slight décolletage, as on
  real evening gowns. Q273 settles it.
- **Q272 The height of the women's bust: "Keep it as it is (Recommended)"** (2026-12-16; its fullest point 70 % of the
  way from the crotch to the neck's pit, 71 % on average in a public survey of 1,986 women). (Not raised after the port;
  not raised now.) Changed by the user minutes later ("Changed my mind, raise up the breasts a small bit"), with the
  wish for a picture of four heights: Q275 holds.
- **Q273 The depth of Hellmade's V: "A bit deeper"**, not the recommendation (2026-12-16; `13-hmc-09-neckline`): about 2
  cm lower than shown. (Not "Yes, like this (Recommended)"; not less deep.)
- **Q274 The Vampiric women's round neckline: "Deeper, right pair (Recommended)"** (2026-12-16): 4 cm deeper than built.
  (Not as built.) Changed by Q307 and Q318; Q318 holds.
- **Q275 The height of the women's bust, from the picture of four: "D: 4 cm higher"**, not the recommendation
  (2026-12-16; `13-body-01-bust-heights`), in Q272's place: the fit women's bodies, so the mannequins and every women's
  garment. The manager looked over every women's piece approved before; the approvals stay. (Not "B: 2 cm higher
  (Recommended)"; not 1 cm; not 3 cm.)
- **Q281 Hellmade's clothing, approved in the user's words: "I already looked at the pictures in the folder and i
  approve of them"** (2026-12-17, a message; `13-hmc-01` to `-08`). One flaw was fixed while they looked, and told: with
  the hood up the women's crimson front came through the cowl's edge.
- **Q303 The Vampiric's clothing: the men's approved, the women's changed, the user's own answer told here in design
  words** (2026-12-17): the women's cut closer, the skirt's slit up to the hip, the whole more like a vampire's evening
  gown. Q304 to Q318 settle it, kept by the manager to a gothic evening gown's bounds.
- **Q304 Which garments: "All three (Recommended)"** (2026-12-17): the robe's dress and the gown under the coat and the
  garb, fitted, the slit to the hip on the same side. (Not the robe alone; not the gowns alone.)
- **Q305 The gown's fit: "Mermaid (Recommended)"** (2026-12-17): close at the waist, the hips and the thighs to the
  knee, then flaring into a lace-edged fall to the ankle; the slit lets the legs move. (Not a narrow column; not fitted
  to the hips alone.)
- **Q306 In the slit: "Dark stockings (Recommended)"** (2026-12-17): to the top of the thigh, with a narrow lace top.
  (Not sheer black to the hip; not a bare leg.)
- **Q307 What else: "Open lace back", with a change of the user's own, told here in design words** (2026-12-17): a low
  open back filled with a black lace panel; and a wide V neckline off the shoulders with a generous décolletage, which
  the manager kept at an ordinary evening gown's depth and told the user so. (Not lace sleeves; not a standing collar.)
  The V was changed by Q318, which holds.
- **Q308 The women's robe gets a full fur coat, the user's wish ("an expensive-looking fur full-coat as the robe-part");
  how it is worn: "Off the shoulders"**, not the recommendation (2026-12-17): slipped down and held at the elbows, the
  shoulders and the neckline showing above it. (Not "Open in front (Recommended)", on the shoulders; not closed to the
  waist.)
- **Q309 Its colour: "Black fur (Recommended)"** (2026-12-17), the lining in the player's material, shown at the open
  edges and the cuffs. (Not the player's colour; not silver-white.)
- **Q310 Its length: "To the ankles (Recommended)"** (2026-12-17). (Not to the calf; not to the knee.)
- **Q311 Its ladder: "Clasp and roses (Recommended)"** (2026-12-17): a rose clasp from rare, gold thread at the edges
  from epic, the roses glowing at legendary. (Not plain at every rarity.) What it is made of at each rarity: Q317.
- **Q312 The coat over the new slit: "Keep the coat"**, not the recommendation (2026-12-17): the slit shows only below
  its knee-length hem. (Not "Cutaway coat (Recommended)"; not a wide opening.)
- **Q313 The garb over the slit: "Peplum split (Recommended)"** (2026-12-17): its short skirt opens over the slit, the
  edges curving back. (Not kept whole.)
- **Q314 The women's hood while it is down, in the user's words: "The hood is a seperate piece that only appears when
  its up"** (2026-12-17), as the option "Hidden while down (Recommended)": the shoulders and the whole lace back show;
  raised, it comes up over a closed top. This is the Vampiric's women's alone: every other hood lies on the back when
  down (Q201). (Not hung across the back.)
- **Q315 The robe with the hood up: "Coat stays at elbows (Recommended)"** (2026-12-17): the same hood and short cowl in
  the player's material, over a closed top. (Not the fur coat on the shoulders with a fur hood of its own.)
- **Q316 The robe's dress: "Player's material (Recommended)"** (2026-12-17), its corset, lace and cuffs black. (Not the
  black gown of the coat and the garb.)
- **Q317 The fur coat's first three rarities: "Cloth to fur (Recommended)"** (2026-12-17), after the user's words: "the
  pelt coat should change per rarity. The epic and legendary coat can stay, but the former three should look cheaper":
  common a plain black wool coat without fur; uncommon the wool coat with a fur collar and fur cuffs; rare a full coat
  of short, plain fur without the long locks; one shape for all five. (Not a fur trim that grows on wool coats; not five
  furs, the first three cheaper ones.)
- **Q318 The Vampiric women's neckline, on all three: "Wide, low V"**, not the recommendation (2026-12-17), after the
  user asked for a clearly lower neckline on all three types: a wider V, its tip about halfway down to the corset, as
  deep as a real plunging evening gown and no further. In the place of Q264's, Q274's and Q307's cut: this one holds.
  (Not "Plunge to corset (Recommended)", narrow and deep; not a low sweetheart line.)
- **Q319 The Vampiric women's clothing: "Approve (Recommended)"** (2026-12-17; `13-vpc-01` to `-08` made again), told
  with it: fine strain creases between the knees in the deepest crouch and lunge. With it all seven makers' clothing is
  approved: the Institute's (Q211), the Church's (Q224), Elven's (Q229), Boreal Bolt's (Q248), Outlaw's (Q269),
  Hellmade's (Q281) and the Vampiric's (Q303, Q319).

From step 13's remade armour (2026-12-15 to 20). The user liked how far the clothing's makers stand apart and wanted the
armour's as far apart (Q234); the remake came after the clothing, in step 13, on the user's word of 2026-12-17: "I also
want a small change in plan. Once all clothing is done, i want the armor variation remake to be made in this step
instead of after the port". The looks were asked on two pictures of all makers side by side, their plain outlines in the
bottom row (scratch: `13-remake-01-heavy`, `13-remake-02-light`), the approvals on each remake's own sheets. The remade
sets take the place of the armour approved with Q68 to Q209:

- **Q234 Are the armours' makers as unlike as the clothing's: the user's own answer: "It does not seem. Make a reminder
  for when the port is done to overhaul the armors"** (2026-12-15). (Not one of the options: that they are; that both be
  improved then; the light alone; or left.) Its time was changed by the message of 2026-12-17 above, which holds: done
  in step 13, before the port goes on.
- **Q278 How far the remake goes: "Own cut per maker (Recommended)"** (2026-12-17): the chest, the skirt or hem, the
  shoulders, the arms, the boots and the heavy helmet each maker's own, told apart by the outline alone. (Not new outer
  pieces over the shared base; not the look-alikes only.)
- **Q279 The order: "Maker by maker"**, not the recommendation (2026-12-17): a maker's light and heavy together. (Not
  "Light armour first (Recommended)"; not heavy first.) The makers of both are Hearthforge, Abyss and Hellmade;
  Roundtable, Dwarven and the Church of Talos make heavy alone, Elven, Outlaw, Boreal Bolt and the Vampiric light alone.
- **Q280 Whether it follows the maker's clothing: "Related, but its own"**, not the recommendation (2026-12-17): a few
  details shared, an idea of its own per maker. (Not "Yes, same world (Recommended)"; not today's themes made stronger.)
- **Q282 Hearthforge's heavy armour: "Kettle bulk"**, not the recommendation (2026-12-17): thick rounded plate, big
  round shoulders, a deep barrel chest, a short skirt of wide lames; heavy and squat. (Not "Smith's apron
  (Recommended)"; not a long split surcoat.) Kept apart from Dwarven by Q293 and from Hellmade by Q299.
- **Q283 Hearthforge's light armour: "Apron vest (Recommended)"** (2026-12-17): a short smith's apron vest over a work
  shirt with rolled sleeves, leather gloves to the elbow, heavy work boots; the apron in the armour's own material. (Not
  a short work coat; not a sleeveless jerkin.)
- **Q284 Hearthforge's helmet: "Flue crest"**, not the recommendation (2026-12-17): a tall flat crest like a chimney
  flue, its edge glowing ember-red at legendary. (Not "Grate visor (Recommended)"; not the plain sallet kept.)
- **Q285 Hearthforge's surcoat (Q117): "Short tabard (Recommended)"** (2026-12-17): from rare a hip-short hearth-red
  tabard, the shoulders and the chest showing round it. It holds in Q117's place. (Not red enamel on the metal; not no
  red.)
- **Q286 The light armour's colours: "Soot and leather"**, not the recommendation (2026-12-17): a soot-grey shirt and
  brown leather at every rarity, red only in the forge's mark. (Not "Hearth-red shirt (Recommended)" from rare; not a
  red apron.)
- **Q287 Roundtable's heavy armour: "Crusader"**, not the recommendation (2026-12-17): plain plate under a long tabard
  to the shins, split front and back, with round shoulder discs. (Not "Tournament knight (Recommended)"; not a parade
  knight.) Below rare: Q324.
- **Q288 Roundtable's helmet: "Small wings"**, not the recommendation (2026-12-17): the great helm with two small metal
  wings. (Not "Plume (Recommended)"; not kept plain.)
- **Q289 The Church of Talos's heavy armour: "Templar long coat"**, not the recommendation (2026-12-17): an open coat of
  plates over the armour, tall boots like its clothing's. (Not "Storm mantle (Recommended)"; not lightning rods at the
  shoulders.) Asked to the shins; its length was changed by Q291, which holds.
- **Q290 The Church's helmet: "Visor and crest (Recommended)"** (2026-12-17): the gold crest stays, the face closed by a
  visor with a lightning-shaped eye slit. (Not storm wings; not kept.)
- **Q291 Two hems at the shins, the Church's and Roundtable's: "Church to the knee"**, not the recommendation
  (2026-12-17): the coat of plates ends at the knee, Roundtable's tabard alone reaches the shins. (Not "Flared vs
  straight (Recommended)"; not Roundtable's to the knee.)
- **Q292 The Church's cape (Q78) over the coat: "Short shoulder cape"**, not the recommendation (2026-12-17): red, to
  the shoulder blades only. (Not "Drop the cape (Recommended)"; not kept long.)
- **Q293 Dwarven's heavy armour: "Stepped and angular (Recommended)"** (2026-12-17): the bulk kept, every plate
  flat-faced and square, the shoulders stepped like stairs, a beard guard at the chin, the horned helmet and the mail
  skirt kept. (Not left as it was; not broad and low.)
- **Q294 Abyss's heavy armour: "Keep, add a tail-skirt (Recommended)"** (2026-12-17): the carapace and the spines stay;
  at the hips a skirt of long overlapping segments that ends in a short tail behind. (Not left as it was; not a horned
  beast.)
- **Q295 Abyss's light armour: "Carapace and claws (Recommended)"** (2026-12-17): a segmented carapace over the back and
  the shoulders, a hem of claws in place of the tunic's skirt, greaves shaped like a beast's hind legs. (Not a hide
  wrap; not the heavy's tail-skirt.)
- **Q296 Hellmade's heavy armour: "Throne knight"**, not the recommendation (2026-12-17): big shoulders of layered
  gold-edged lames, a long cape trailing on the ground, a short skirt, the crown kept. (Not "Gown of plate
  (Recommended)"; not a high-collared court suit.) Its shoulders: Q299.
- **Q297 Hellmade's light armour: "Duelist"**, not the recommendation (2026-12-17): a fitted doublet with a short cape
  over one shoulder, puffed sleeves, tall boots; no long cape. (Not "Court jacket (Recommended)"; not an open scale
  coat.)
- **Q298 Elven's light armour: "Leaf tails (Recommended)"** (2026-12-17): long leaf-shaped coat tails behind to the
  knee, one leaf-shaped shoulder guard, a narrow waist, tall slim boots, the white silk sash kept. (Not wrapped silk;
  not a ranger.)
- **Q299 Hearthforge's big shoulders beside Hellmade's: "Rising shoulders (Recommended)"** (2026-12-17): Hellmade's
  lames rise in tiers toward the neck like a throne's back; Hearthforge's sit low and round over the barrel chest. (Not
  Hellmade's pleated skirt kept; not the cape and the crown as difference enough.)
- **Q300 Outlaw's light armour: "Scavenger (Recommended)"** (2026-12-17): a face scarf, crossed belts and bandoliers
  over the chest, wrapped legs, a torn uneven hem, mismatched pieces lashed on. (Not a ragged poncho; not the clothing's
  half-cape.)
- **Q301 Boreal Bolt's light armour: "Fur half-cloak (Recommended)"** (2026-12-17): a hooded wolf-fur half-cloak over
  the shoulders, a long hide skirt split at the sides to the knee, fur boots. (Not a parka's cut; not a whole wolf's
  pelt.)
- **Q302 The Vampiric's light armour: "Corset and collar (Recommended)"** (2026-12-17): a corset-shaped cuirass laced in
  front, a high standing collar flaring behind the head, lace at the wrists, heeled boots, the cape kept. (Not a gothic
  long coat; not a thorned bodice.)
- **Q322 Hearthforge's remade heavy armour: "Approve (Recommended)"** (2026-12-18; `13-hf-01` to `-06`, its shields as
  they were). One change to its full plate since: Q343.
- **Q323 Hearthforge's remade light armour: "Approve (Recommended)"** (2026-12-18; `13-hfl-01` to `-05`): a split
  farrier's apron to mid-thigh. (Not the apron to the knee.) It hides the body's top and shorts: Q341.
- **Q324 Roundtable below rare, where Q67 has no tabard: "Long mail skirt below rare"**, not the recommendation
  (2026-12-18): at common and uncommon a mail skirt to the shins, split front and back, close to the tabard's outline;
  the blue tabard from rare. (Not "Tabard at every rarity (Recommended)"; not plate alone below rare.)
- **Q325 Roundtable's remade heavy armour: "Approve (Recommended)"** (2026-12-19; `13-rtc-01` to `-06`).
- **Q326 The Church of Talos's remade heavy armour: "Approve (Recommended)"** (2026-12-19; `13-ctr-01` to `-06`). (Not a
  darker coat; not a narrower coat skirt.)
- **Q327 Dwarven's remade heavy armour: "Approve (Recommended)"** (2026-12-19; `13-dwr-01` to `-06`). (Not a shorter
  beard guard; not bolder shoulder steps.) One change to its full plate since: Q343.
- **Q328 Abyss's remade heavy armour: "Approve (Recommended)"** (2026-12-19; `13-abr-01` to `-05`). (Not a longer tail;
  not longer skirt shells.)
- **Q329 Abyss's remade light armour: "Approve (Recommended)"** (2026-12-19; `13-abtr-01` to `-05`). (Not longer claws;
  not bolder shoulders.) Its strap and its skirts' movement were changed by Q333 and Q334, which hold.
- **Q331 Hellmade's remade heavy armour: "Approve (Recommended)"** (2026-12-20; `13-hmr-01` to `-05`).
- **Q332 Hellmade's remade light armour: "Approve (Recommended)"** (2026-12-20; `13-hmtr-01` to `-05`): the short cape's
  cord in the place of the leather armour's chest strap.
- **Q333 The strap across the chest of Abyss's leather armour stood on its edge like a fin: "Flat strap (Recommended)"**
  (2026-12-20; `13-abtr-strap-before-after`): laid flat on the vest, its buckle on the belly. Boreal Bolt's remake has
  the same. (Not the old strap; not no strap.)
- **Q334 In a stride the trousers came through the front of the vest's scale or brigandine skirt, up to 59 mm: "Fix all
  four (Recommended)"** (2026-12-20): Abyss's approved light armour and Elven's, Outlaw's and the Vampiric's remakes
  hang their skirts as the robes do; under 8 mm after, the look at rest unchanged. (Not the three drafts alone; not left
  to the engine's cloth springs.) Hearthforge's, Hellmade's and Boreal Bolt's were clear.
- **Q335 Boreal Bolt's remade light armour: "Approve (Recommended)"** (2026-12-20; `13-bbtr-01` to `-05`).
- **Q336 Elven's remade light armour: "Approve (Recommended)"** (2026-12-20; `13-eltr-01` to `-05`).
- **Q337 The Vampiric's remade light armour: "Approve (Recommended)"** (2026-12-20; `13-vptr-01` to `-05`): the leather
  armour's chest strap left off, as it would cross the lacing. One change to its women's cape since: Q383.
- **Q338 Outlaw's remade light armour: "Approve (Recommended)"** (2026-12-20; `13-oltr-01` to `-05`). (Not a bolder
  outline, drafted first: the question said that its front outline comes close to Elven's, Hearthforge's and Hellmade's,
  set apart by the face scarf, the one pauldron, the wraps, the torn hem and the colours.) With it every remake is
  approved, heavy and light.

From step 18's batches 2b and 2c and the remakes in the repo (2026-12-16 to 21), its reports:

- **Q236 When the tabard's and the surcoat's movement is fixed (in wide stances the legs came through them): "With the
  next batch (Recommended)"** (2026-12-16; `13-q-tabard-movement`): Roundtable's and Hearthforge's tabard, surcoat and
  mail skirts hang as the robes do, and the two full plates have a little more room at the lower back; the look at rest
  unchanged. (Not after the port; not right away with a test run of its own.) On the remade Hearthforge: Q340.
- **Q276 How the armour and the clothing are stored: "No engine change, 1,000 MB"**, not the recommendation
  (2026-12-16): each shape stored once a body and coloured by the garment's record, exactly, about 1,000 MB with the
  clothing, against about 1,500 MB as the first batch stored them. (Not "Smallest, about 600 MB (Recommended)", the
  positions rounded; not exact in a smaller engine format, about 810 MB.) With the remakes: Q339.
- **Q277 The gold line of the hip armour's rim through the back of Roundtable's tabard on the women: "Fix it now
  (Recommended)"** (2026-12-16): the tabard's back lifted by about 5 mm. (Not left as approved; not after the port.) The
  remade tabard (Q325) hangs clear of the rim by itself.
- **Q320 The Church of Talos's clothing, its uncommon clasps and buckle: "Plain iron (Recommended)"** (2026-12-17), like
  every other maker's buckles, a slightly darker grey than on Q224's sheets (`#d9dfe6` for `#f0f4f8`). (Not as in the
  sheets.)
- **Q321 How the clothing is split into packs: "Per maker and body (Recommended)"** (2026-12-18): 42 packs,
  `models-garments-clothing-<maker>-<body>.pak`, the largest about 25 MB. (Not a pack per maker, sex and garment; not
  only the five past 50 MB split; not a higher limit than 50 MB a pack.)
- **Q330 The item pictures' limit for stray edge pixels, `EdgeEvery` (step 14's one in 160,000): "Narrow it back
  (Recommended)"** (2026-12-19): M6's again, none allowed; the breastplate made anew for Q275 shades itself, so its
  picture is compared with its shadows and nothing needs the wider limit. (Not kept; not the test left red till the docs
  round.)
- **Q339 The packs' size with the remade armour (about 1,366 MB of garments and shields, against the manager's stop at
  1,100 MB; Boreal Bolt's light armour past 50 MB a pack): "Bigger, split packs (Recommended)"** (2026-12-21): about
  1,400 MB accepted, the light armour packed per maker and body like the clothing,
  `models-garments-light-<maker>-<body>.pak`; the 50 MB a pack and the approved looks stay. (Not lighter meshes; not the
  points stored more compactly, an engine change and a format modders meet.)
- **Q340 Q236's movement on the remade Hearthforge, drawn without it: "Carry it over (Recommended)"** (2026-12-21). (Not
  as drawn; not widened to the other makers' mail skirts.)
- **Q341 The rule that armour never hides a part of the body, and Hearthforge's light armour, whose split apron needs
  the body's top and shorts hidden: "Allow this one (Recommended)"** (2026-12-21): any other armour that hides anything
  still fails. (Not any armour that covers the part fully; not Hearthforge's reworked.)
- **Q342 Five of the remade armour's sheets a little past Q210's limits: "Fix plates, widen rest (Recommended)"**
  (2026-12-21), asked in two steps: the plates of Hearthforge's and Dwarven's full plate that almost touch, which the
  engine drew as broken lines, changed at the source (Q343), so the garments' 3 % for unlike and extra lines stays; by
  Q210's rule the garments' inside pixels one in 10,500 (one in 17,500 before; Roundtable's mail skirt's highlight), and
  for Outlaw's buckler, measured for the first time, the shields' coverage 0.134 (0.12), edges' mean 5.9 (5.2) and extra
  lines 4.2 % (3.8 %). They hold in the place of Q210's. (Not every limit widened with the models as they were; not
  separate limits for the remakes.)
- **Q343 The change to those two full plates: "Approve (Recommended)"** (2026-12-21; `18-q342-plates-before-after`): the
  rolled top edges of the waist plates, hidden under the plate above, poked through it as slivers; only those hidden
  rolls are left off, every visible plate, edge, rivet and colour unchanged. It holds for Q322's and Q327's full plate.
  (Not more pictures first; not the old plates kept.)
- **Q383 The cape of the Vampiric women's light armour, whose red lining came through the black outside as small specks
  at the hips, seen from behind: "Use the mended cape (Recommended)"** (2026-12-23; the manager's before and after,
  `claude-work/gm3/speck/`): the same shape and colours, the outside up to 3.8 mm over the lining round a woman's hips,
  where the cloth bends, in place of 1.6 mm, and no longer pushed out to the lining's own distance from the legs. The
  men's cape is untouched. It holds for Q337's light armour. (Not the approved cape kept as it was.)

### The manager's decisions (GM3-P1–GM3-P73, 2026-12-04 to 2026-12-13)

Taken on the surveys' proposals the same day, each with its reason (the survey's id in brackets: E-M and M the two
surveys' questions for the manager; E a question of the engine and art survey the manager settled as the look study the
user approved).
- **GM3-P1 The design doc is `Docs/Game/Arms.md`**: the plan's rule (`Docs/Game/<Aspect>.md`), GM3's aspect being arms
  and armour.

The springs:
- **GM3-P2 `VRMC_springBone` 1.0 (with its limits and extended collider extensions), ported and held to three-vrm run in
  Node at the fixed step, plus rule tests (E-M1)**: the algorithm the anime-model world uses, with MIT reference
  implementations (pixiv's `three-vrm`, `UniVRM`); an outside implementation as the reference is the project's method,
  and the rule tests cover what three-vrm doesn't (the fixed step, the seek, the ground, the contacts).
- **GM3-P3 A fixed step of 1/60 s, at most 6 steps a frame, in double precision with only +, −, ×, ÷ and √ inside the
  step (E-M2)**: the state after a time is the same however it is split into frames, and IEEE-exact operations give the
  same numbers on the GPU's machine, on lavapipe and on Windows, so the tests pin exact trajectories (1/120 s only if
  fast swings pass through capsules).
- **GM3-P4 The data path: bone custom properties → the joints' glTF extras → the model node's record (`ModelNode` v3);
  the parameters as named presets, data records in `data/springs/` (E-M3, E2 a)**: Blender 5.2's exporter writes a bone's
  custom properties as its joint's extras with `export_extras` on, as the repo exports; presets are tuned and modded
  without rebuilding a model.
- **GM3-P5 After a seek the springs replay the last second at the fixed step (E-M4)**: they hang as continuous playback
  would leave them, with no settling the player sees; a figure built afresh starts at rest and replays its first second.
  **Amended (the manager, 2026-12-11): the replay is 1.25 s** (`FigureSprings.ReplaySeconds`), since the steps are taken
  in two parts (Q43, GM3-P65), which settle more slowly than whole steps: in GM3-P61's far pose the test figure's tail
  still moved 1.722 mm a frame and 5.084 mm over the half second after a replay of 1 s, against GM3-P61's 1 mm and 2 mm
  (0.395 and 0.513 mm in whole steps); 1.25 s leaves 0.204 and 0.663 mm. GM3-P61's limits stay as they are. The cost is a
  quarter more steps a replay: the fit woman in the test skirt (130 chain joints) 123 ms a seek in Release against 90 ms
  at 1 s in two parts and 41 ms in whole steps. Not chosen: 1.5 s (0.020 and 0.069 mm, a fifth more again), a shorter
  rise (0.15 s: 3.23 mm a frame; 0.1 s: 1.73), a rise without inertia (7.5 mm), widening the test's limits.
- **GM3-P6 The springs off in the `DetailedFigure` comparisons, with one skinning check on a simulated pose (E-M5)**:
  Blender can't run the simulation; the engine's simulated pose written into a scene and rendered by Blender still holds
  the swung skinning to Blender.
- **GM3-P7 Vertices weighted to chain joints leave the ground's and the contacts' shapes (`Actor.GroundOf`,
  `ModelData.LowestAtRest`, `Contacts.cs`) (E-M6)**: otherwise a tail's lowest point lifts the figure (GM2's Q85's 80 cm
  in `death`).
- **GM3-P8 Each hanging piece brings its own chain, joined to the body by bone names; the body keeps only the bust's two
  bones (E1 a)**: any hair style or garment gets the chains it needs and a modder adds one with the piece; the fit women's
  26 hair bones become the hair part's.
- **GM3-P9 The motion is shown to the user as three variants side by side per kind of piece, from the engine's figure
  mode on a floor (E3 a, E-M15)**: one round instead of many, and Blender can't show the simulation.
- **GM3-P10 The springs' test models come from `Tools/BlenderReference/make_models.py` (E-M14)**: regenerable and
  committed, as the engine's other test models; the fit woman is the demo.
- **GM3-P39 A joint's length is the specification's: taken once, at rest, in the world (step 1's Q1, 2026-12-04)**:
  three-vrm 3.6.1 takes it again at every update from where the last update left the child, so its length follows the
  frame's movement and so the frame rate (settled states matched, fast moves didn't, by millimetres); the reference
  harness replaces that function (`Tools/SpringReference/length.mjs`, the versions pinned, a changed function failing
  loudly), so the comparison holds within 1e-9 m (8.4e-14 m measured).
- **GM3-P40 A figure's node moved faster than 15 m/s or turned faster than 2 turns a second carries its chains (step 1's
  Q2, 2026-12-04)**: a figure set down elsewhere by game code would otherwise fling its chains across the distance in
  one step; the figure's node is the placement game code gives it, not the clips' hips (a lunge in a clip still swings
  them); the thresholds are named constants, tuned when battles move figures (GM5).
- **GM3-P41 Above 60 Hz the drawn turns are the last two steps' blended by the time left over (step 1's Q3,
  2026-12-04)**: at 144 Hz the chains would otherwise stand still on most frames; the blend is drawn only, never fed
  back, so the states stay the fixed step's, and 144 Hz and 30 Hz draw the same path within 3° (2.2° measured).
- **GM3-P42 The body's world matrices are interpolated between the frame before and this one at each step's time (step
  1's Q4, 2026-12-04)**: at 30 Hz the two steps of a frame would otherwise see the body's whole move in one.
- **GM3-P43 A chain met mid-scene is settled by replaying its last second, its cost measured (step 1's Q5,
  2026-12-04)**: a garment put on or the maker's hair swapped appears hanging as continuous playback would have left it,
  as after a seek (GM3-P5); the replay's frame is measured (`Docs/Animation.md`, "Spring bones": a hitch on lavapipe
  when the maker swaps hair) and the rule kept.
- **GM3-P47 The cone and hinge limits built in step 1, the center space not (the manager, 2026-12-05)**: step 5's bust
  needs the cone, and three-vrm 3.6.1 has both, so the engine is held to it as the rest; the shape and turn are the
  joint's geometry and the angle the preset's `limitAngle` (GM3-P4: step 5 tunes the bust's cone by variants without
  rebuilding a model); the angle's cosine is taken once at load by +, −, ×, ÷ alone (GM3-P3: the same bits on Linux and
  Windows); GM3-P40's carry does the center space's job.
- **GM3-P48 A last pass turns a tail the step left inside a collider or under the ground out by the smallest turn of its
  bone about its head, the length kept exactly (the manager, 2026-12-05)**: three-vrm's step leaves tails inside while a
  body drives a chain into them (the rope 0.11 m under the ground in a fall), which a player would see. It uses only +,
  −, ×, ÷ and √ (closed forms for the plane and the sphere, a capsule by its nearest point), a stated rule for a bone
  straight on and 16 rounds. It is off only for the comparison with three-vrm (the reference unchanged), and gives the
  same bits as without it wherever no tail is inside. The cases it can't clear are named and measured
  (`Docs/Animation.md`, "Spring bones").
- **GM3-P52 Step 1 remakes the nine models packs (`models.pak` and the eight race packs) with `make-models-pack.sh`
  (the manager, 2026-12-05)**: `model.node` v3 changes what the packer writes, as `PackWriter.AddRecord` writes the
  current versions (`Docs/Assets.md`), so the committed packs are no longer what `make-models-pack.sh` makes of
  `Assets/Models` (`HumanoidPackTests`). As GM2-P22's and GM2-P37's engine tasks did, the step that raises the version
  remakes the packs; no exception in the importer (the rule stays one rule). Step 1's "Must not touch: … the packs" was
  there to keep wave 1's workers apart; step 3, the only one that made a pack, had landed and step 2 makes none. Measured:
  all nine differ, each model record by `model.node`'s version in its type table (2 to 3, the same length) and three
  presence bytes a node for the absent `spring`, `collider` and `limit` (96 bytes a body of 32 nodes, 3 to 99 an entry
  in all); every entry's content, read into its current form, the same line for line in the packs' dumps; the
  state machine's entry unchanged in length; about 72 MB of new pack bytes in the repo.
- **GM3-P53 three-vrm's MIT notice travels with every copy (the manager, 2026-12-05)**: the engine's spring step is a
  port of three-vrm's order of operations (GM3-P2, GM3-P39), so its notice goes where the copies go, as Chromium's does
  for its two images. In the source now (step 1): `Engine/Statventure/Animation/SpringSolver.cs` opens with three-vrm's
  copyright line ("Copyright (c) 2019-2026 pixiv Inc.") and MIT permission notice in full (its `LICENSE` at `v3.6.1`)
  and which of its functions follow which of three-vrm's files; `Tools/SpringReference/length.mjs`, which quotes one
  three-vrm function, carries it too. With the packages and in the credits by step 23 (GM3-P57): the text
  (`licenses/three-vrm-LICENSE.txt`, a `text` and a `cover` line in `Tools/Packaging/licenses.txt`) and, by M12's rule
  (every shipped text named by the credits; M12 step 4's follow-up), a credits row last after Chromium, before any
  package leaves the PC.
- **GM3-P57 The split: the credits row and the scroller's end are step 23's (the manager, 2026-12-05)**: adding the
  credits row moved the game's About scrolled to its end at 1× (`game-screen-about-end-dark@1`) by 1 px against
  Chromium (29741 pixels, 5.47 %, against the limit's 0.2 %; 0 before), the engine's scroller ending 1 px further than
  Chromium's (`scrollTop` 3607 against one less; both 3532 before the row; 1.65 passes, both drivers alike). That is an
  engine item, so the scroller's end and the credits row (with the licence text in the packages, the listings and the
  captures, kept on the branch `gm3-step23-wip`) are step 23's. Not chosen: fixing the scroller inside step 1, leaving
  a comparison failing, touching the limit.
- **GM3-P58 three.js's MIT notice travels with the springs' formulas too (the manager, 2026-12-05)**: step 1's
  `Engine/Statventure/Animation/SpringMath.cs` takes its vector, quaternion and matrix formulas from three.js in three.js's
  order of operations, so three.js's notice goes where three-vrm's goes (GM3-P53), by step 23 with it: its licence text and
  copyright line ("Copyright © 2010-2026 three.js authors", plain MIT) in `SpringMath.cs`'s header comment with the
  version the reference runs on (three.js 0.187.0, `Tools/SpringReference/package-lock.json`; its `LICENSE` at `r187`, the
  same bytes as the installed package's); the text in the packages beside three-vrm's (`licenses/three.js-LICENSE.txt`, a
  `text` and the `cover` line in `Tools/Packaging/licenses.txt`); a credits row after three-vrm's, "three.js 0.187.0 (its
  vector and quaternion formulas, in the engine's spring bones)", MIT License, its copyright line. The captures it moves
  are the ones three-vrm's row moves, made once with both rows.
- **GM3-P61 A replay starts from the body's rest pose and rises into the clips' pose over its first 0.25 s (the manager,
  2026-12-06, step 5's Q1 and its follow-up; it revises GM3-P43)**: the replayed second (GM3-P5, still one second; 1.25 s
  since its amendment of 2026-12-11)
  starts with the body in its rest pose, where the garments were made to fit, and blends into the clips' pose over its
  first quarter second (`FigureSprings.RiseSeconds = 0.25`); times under 0 are taken as 0 (before, a replay at the
  clips' start asked for times before 0, which were the bind pose, and its last step jumped into the pose). Found by
  step 5's approval films: every dumped frame had been a seek (the dump's times written to 6 decimals), and a figure met
  at a far pose threw its cape through the body. The replay is before the first shown frame, so nothing of the blend
  may be seen; the first decision's half second left some, measured as the tails' motion after the frame that shows a
  replay's end, the clips' time held: in the test figure's still pose far from rest (hips leant 60° forward, head
  turned 45°, the test presets) a rise of 0.5 s left 1.05, 0.60, 0.50 … mm a frame and 4.4 mm over the next half
  second, 0.25 s 0.40, 0.29, 0.18 … mm and 0.5 mm, the old rule (the replay in the pose, no rise) 0.05 mm and 0.04 mm,
  0.8 s 11 mm a frame and 1.0 s 17 mm; on the fit woman in variant B met at 3.0 s and 5.1 s (idle and advance, the
  strike) the three rules within 0.1 mm a frame of each other (the clips' own motion); met at death's end (6.33 s,
  held) the fall's own motion, no rule smaller throughout (the hair 56, 24 and 36 mm a frame for 0.5 s, 0.25 s and the
  old rule, the cape 70, 85 and 93). Hence 0.25 s; not chosen: 0.5 s with a replay of 1.5 s (half as many steps again
  for every replay, the carousel's and the maker's swaps among them, and GM3-P5's second changed), 0.5 s with the test
  stating about 1 mm a frame. `SpringRuleTests` holds it: after a seek into that far pose the tails move under 1 mm a
  frame and under 2 mm over the half second after, which fails with a rise of 0.5 s or longer.
- **GM3-P62 A bone carries a list of colliders (the manager, 2026-12-06, step 5's Q2)**: each with its own shape and
  offset, as VRM's spring bone colliders do (several colliders may name one node there; GM3-P2 holds us to three-vrm,
  and this follows it). No helper bones: the skeletons stay as they are, so step 2's mannequins keep their bones and the
  tests that pin skeletons stay. A change of step 1's format with its version raised and the old form still read
  (`model.node` 4, its `Colliders` a list; `ModelNode.V3`'s upgrade puts the one collider into it; the extra
  `colliders`, step 1's `collider` read as a list of one), since `main` held the old form (step 1's test models and
  fixtures). With it the trunk is covered by a rule from the mesh, not by hand per body (step 5's choices, internal,
  accepted with the decision): the trunk's and the thighs' outside skin (a vertex whose ray along its normal leaves the
  mesh or first meets a face from behind) in bands 4 cm high, each band's outline (its convex hull, simplified to
  1 cm and each kept edge moved out to the farthest vertex it dropped) shrunk by 5 cm and 4 mm (a capsule of 5 cm
  along each edge of the shrunk outline, so the cover lies 4 mm inside the skin; a band too thin for that a thinner
  capsule, at least 5 mm); the trunk from the crotch up (the thighs' vertices above it with the hips), each band on
  its main trunk bone; each thigh's bands across its bones over all of its vertices, those above the crotch too,
  overlapping the hips' bands (posed, the thigh's skin above the crotch goes with the thigh: with the thighs' bands
  from the crotch down, the fit woman's thigh skin was 4–5 % over 10 mm out, up to 28 mm, from idle's first frame; with
  them over the whole thigh 0.1–0.3 %, at most 12 mm); the tailed bodies fitted to the body as dressed (its outfit's
  pieces too) and kept 4 cm clear of their race's tails' joints at rest (`springs.write`, `tail.clearance`). 268
  colliders on the fit woman, 382 on the lizardman woman (226 and 253 with the thighs' bands from the crotch down).
  Measured at rest (`BodyColliderTests`: every vertex following the chest or spine, the hips, a thigh most, a chain's
  left out): the six fit bodies at most 0.10 % of a part's skin more than 10 mm outside every collider, the largest
  12.6 mm (the strong man's chest; every other part under 0.1 % and 10 mm); the twelve tailed at most 5.65 %, the
  largest 52.0 mm (the Half-Beasts' outfit's flap between the legs, half to each thigh, and the neck's base; the
  lizardmen's hips and thighs none over 10 mm). No resting chain is pushed (the bust, the test skirt and cape, the 72
  tails) but the long hair's tips, which reach the seat: 8 joints within their hit radius of the hips' bands, at most
  14.7 mm, pushed out in the replay before the first frame. The hair's first links lie 14–19 mm into the chest's band
  behind the neck (a band's outline is convex, so at the neck's base it bridges the hollow the hair lies in): accepted
  (the manager, 2026-12-07; unseen under the outer hair, GM3-P22 kept).
- **GM3-P63 A hung garment's top follows the body's skin under it down to the body's widest line, where its chains
  start (the manager, 2026-12-07, in service of Q31)**: the skirt's cloth above its chains (the yoke, from the waist to
  the hips' widest line, about the hip joints' height) takes the weights of the body's skin under it, the thighs' share
  with the hips' as the body's own shorts do, and the chains' roots sit on that line, so no spring link crosses the
  bulge and a lifted thigh carries the cloth at the roots forward instead of passing through it. Measured on the hinged
  skirt in variant C (the films' play list; standing frames of 161 with cloth more than 20 mm into a collider, the
  frames with any cloth inside a collider, death's frames of 60 over 20 mm): the test skirt as Q31 found it (roots on the
  line at 0.870 m modelled, the yoke on the hips and the spine alone) 30, 112 and 14; **its yoke on the skin under it 20,
  49 and 13**, the frames whose deepest cloth follows the yoke or the roots 21 → 7, those along the chains 17 and 17,
  the deepest 47.5 mm both (mid-skirt as the thigh lifts in the evade), death's cloth inside the same (2938 and 2980
  vertex-frames); the roots at the waist (0.95 m) 27, 43 and 14 but death's cloth inside 4.7 times as much (13772); the
  roots below the line (0.83 m) 49 and 142, with the yoke on the skin 31 and 135. The look: the same in stills
  side by side (`claude-work/gm3/step5/exp/yoke/yoke-stills.png`), the waistband and the hem where they were; the
  hem's length and the number of links kept. The cape is not changed: hinged it shows 2 of 161 standing frames, so its
  roots at the shoulder blades were not tried. What stays is along the chains (collisions move joints, so the cloth
  between two links still cuts a thigh lifted into its middle).
- **GM3-P64 The springs' step looks at a bone's colliders only when the tail is within reach of the sphere about them
  all (the manager, 2026-12-11; internal)**: GM3-P62's colliders a bone cost about 0.8 ms a frame per tailed figure in
  the live views against GM2's measure, every tail joint tested against every collider of its groups each step and again
  in the last pass. `SpringSolver` keeps one bound a slot (the middle of its colliders' ends in the slot's space, the
  farthest end's distance and the largest radius), places it at each step (the distance stretched by Gershgorin's bound
  on the slot's largest stretch, so a turned, scaled or sheared bone is held too) and skips the bone's colliders in the
  step, the last pass's rounds and its depth when the tail, with its hit radius, is more than `BoundMargin` (a
  micrometre) past it. A collider skipped so is outside the tail by more than that, so testing it would have pushed,
  turned and answered nothing: the results are the same to the bit (`SpringBroadPhaseTests`: the reference scenes and
  the lizardman's and the Half-Beast's tails on the game's colliders with it and without, 300 random sheared bones, a
  bone coming to a still tail; the step's recorded trajectories unchanged; two approval films, the lizardman's tail and
  the fit woman's hair, made again with it, all 221 frames and the measures byte for byte the films'). Measures: "How it
  works", step 5.
- **GM3-P65 Every spring step in two parts (the manager's form of the user's Q43, 2026-12-11)**: `FigureSprings.Parts`
  is 2. Each 1/60 s step of a figure's chains is two steps of the solver, the first with the slots halfway between the
  last step's and this one's (each node's place and size mixed linearly, its turn by nlerp; worked out once a step for the
  chains that step together), the second with this step's. A part keeps (1 − drag)^(1/2) of the last part's move and
  pulls for s·(1 − keep)/(2·drag), so a tail's drag and its pull a second are a whole step's (`SpringSolver.PartOf`, by
  square roots only; a step of one part is exactly the whole step, so three-vrm's reference scenes, stepped whole, are
  held as before to the bit, and the springs off change nothing). A seek replays in the same parts (GM3-P5, 1.25 s).
  What the parts give: GM3-P41's frame-rate test draws 1.49° between 144 and 30 Hz (2.22° whole); the advance's swinging
  thigh at 0.233 s goes 15 mm into the test skirt's front (74 vertices) against Q42's 55 mm (306) in whole steps. What
  they cost (the PC; the measures in `claude-work/gm3/step5/probe/q43-cost/`): in Release the fit woman in the test skirt
  (130 chain joints) 1.43 ms a frame calm against 0.67 ms whole, at a kick 2.13 ms (most 3.06) against 1.11 (1.56), a
  seek's replay 108 ms against 42 ms (1 s whole); in Debug the live views on the GPU 0.90 ms a sheet frame with the
  lizardman (0.66 whole; 0.37 springs off), 1.19 ms with the Half-Beast (0.82), a replay's frame 33–61 ms (14–25); on
  lavapipe 27.5 ms a sheet frame (25.0; 24.9 springs off), a replay's frame 57–142 ms (37–104); `SpringCostTests` on the
  GPU the springs' share 230 µs a frame for 34 walking bones (127 whole) and 681 µs for 102 (370), chains put on 17.5 ms
  and 49.4 ms (7.7 and 20.8). Tests: `SpringPartsTests` (a part's keep and pull a second against a whole step's, every figure step in two,
  a figure carried while it moves taking its parts as if it stayed, a seek taking its parts from rest).
- **GM3-P66 The ties between a garment's chains (the manager's form of the user's Q44, 2026-12-11)**: a chain root's
  `spring` extras name the chains it is tied to (`"ties": [root, …]`, `model.spring` 2's `Ties`; another chain of its
  model, of as many joints, each pair once: the model's rules). `garments.TIES` declares them: the test skirt's 32 chains
  round the waist (32 pairs), the test cape's 9 across it (8 pairs). A garment's tied chains, directly or through others,
  step as one unit with one clock (`FigureSprings`), a joint at a time across them (`SpringTies.Step`, through
  `SpringSolver.Begin`, `Advance`, `Hold` and `Settle`, the same operations as `Step`'s in its order, so a unit whose ties
  never stretch steps the same bits as its chains untied). At each joint, once each chain's tail is advanced as VRM
  steps it: **the lift**, breadth first from the tails their colliders pushed out (or the last pass turned out), which
  lead: a neighbour farther from a leader than its rest distance and the slack is brought to that distance along the
  line between them, the whole move its own, held again as the step holds it (its length, its limit, its colliders, the
  last pass), and leads in turn; then **one round** (`SpringTies.Rounds`) over every pair still too far, a leader staying
  where it is and two alike sharing the move half and half, each moved tail held again. The rest distances are taken
  when the unit is put at rest at the body's rest (each replay, GM3-P61): the garment as it was made. **The slack is
  0.15** (`SpringTies.Slack`, a share of each rest distance): the garments' own swing never reaches it (the cape hanging
  1.067 times its rest, the pleats' flare in the idle's turns 1.126 at most, both untied in variant B), so the ties change
  nothing until a body parts the cloth; and it is about the cloth the folds give across (the cape's 9 folds 1.00 at its
  top, 1.06 halfway down, 1.28 at the hem). Tried (variant B's films, `claude-work/gm3/step5/exp/q44-slack-*`): 0.05 pulls
  in the hanging cape; 0.3 as 0.15 but for more cape through the seat in death; 0.5 lets the cape's slit in the idle's
  turn open again. The tie moves a tail only as its hinge lets it (Q31: a garment chain swings in its own plane, out from
  the body), so where chains lifted far out fan apart, their planes do too, and the tie can't close the gap: the fit
  woman's thigh kicked 80° up through the skirt leaves its links at most 1.95 times their rest apart (6.16 untied), into
  the cape's middle 3.23 (8.46). **One round, not more:** three rounds held the kick's skirt to 1.83 and the cape to
  3.29 at 6.3 ms and 4.9 ms a frame of springs in Release at the kick, against 2.5 and 2.3 untied; one round costs 3.4 ms
  and 2.9 ms (calm, nothing is tied: 1.61 and 1.14 ms either way); none, the lift alone, leaves the skirt at 6.31
  (`claude-work/gm3/step5/probe/q44-cost.txt`). Stepping in units costs nothing of itself: GM3-P65's kick probe (the skirt,
  the thigh 57° up) 1.34 ms a frame calm against 1.31–1.37 before the ties, at its kick 3.03 ms against 2.26–2.32
  (`probe/q44-overhead.txt`); the game's figures tie nothing yet (their tails are single chains), so the live views'
  frames are GM3-P65's. What the ties give in the films: "How it works", step 5. Tests: `SpringTiesTests` (three chains in a row, the
  first pushed by a ball: the slack held and given, the lift going on through the ties, every length kept; two chains
  pulled apart by their roots, neither pushed: the round brings them together halfway, mirror images; ties that never
  stretch step the same bits, on or off; a tie is two chains of as many joints; the fit woman's garments kicked through,
  every length kept; the skirt's ties keeping their rest when her springs are found again), `SpringModelTests` (the import, the rules, the fixture `model/ties`), `AnimeModelTests` (the garments' ties).

The items:
- **GM3-P11 Each item and each armour garment has its own palette (E-M7)**: a figure's items and garments share the
  actor's one palette today (`Scene/Actor.cs` 131, 135), so a sword and armour of different metals would fight over one
  slot (Hero.md, "Where the plan was wrong" 9).
- **GM3-P12 Items are made to the clips' grips and measured; IK only if that fails (E-M8)**: the 34 clips are keyed and
  approved, and the keying kit's `measure` already finds grips out of reach.
- **GM3-P13 A bow's string is a skinned mesh whose nock bone follows the drawing hand's socket by state (E-M9)**: the
  plan's requirement from GM2's clips; Blender's reference by a Copy Location constraint, evaluated as the gear scenes
  are.
- **GM3-P14 Gear materials carry lit, shadow, shine and glow tones of their own (E9 a, for gear).**
- **GM3-P15 Each material its own band edge, and a hard highlight that follows the view on metal and gems (E10 a, for
  items).**
- **GM3-P16 No hatching on new-style models; scenery keeps it (E11 a).**
- **GM3-P17 Ink widths per kind of view (portraits, battle, item pictures), chosen when each is shown (E15 a).**
- **GM3-P18 Flat two tones, a pattern only as modelled detail where a material's identity needs it (E22 a).**
  GM3-P14–GM3-P18 for one reason: they are the look study the user approved (GP-11; `Docs/Game/Style.md`, "Shading",
  "The ink"), and were shown with the samples; what remained of the look, O1 and O2, the picture round answered.

The item pictures:
- **GM3-P19 Each item drawn once by one shared renderer into still pictures for the rows and the doll's slots; the
  details' picture a live turning view (E19 a, E-M16; Q7)**: a view costs about 160 bytes a pixel (GM2 step 11), so 40
  visible rows as live views would hold 72–160 MiB against 2–4 MB of stills.
- **GM3-P20 The pictures have a light of their own and a fixed pose per kind of item (E18 a), shown at the screens'
  approval**: every item reads the same way, as the emblems' own light did (Q79).

Not in GM3:
- **GM3-P21 Pictures on materials and the painted face (the survey's step S4, E7, E-M10, E-M11) come with the first
  milestone that shows a new-style face in the game; how a painted face takes the maker's colours (E8) with the rework**:
  after Q1 and Q8 no new-style face is shown in GM3's game (the heroes keep GM2's bodies; the mannequin has none).
- **GM3-P22 The fit bodies enter the repo as the six mannequins (Q8), the fit woman's long hair a part of its own with
  its chains for the springs' demo**: the mannequins are what the game shows (armour's large picture); the hair is the
  springs' test of long hair.

Sizes and timing:
- **GM3-P23 GM2-P46's smaller model record not now; measured again when the first armour batch is packed (E-M12)**: Q1
  keeps the armour near 62 MB of packs before the ladder.
- **GM3-P24 The budgets (triangles a figure and an item part at each detail level) set after step 2's lighten trial
  (E-M17)**: the fit bodies are 2.3–2.6 times GM2's geared man at full detail, the battle level must come back near
  GM2's (about 17–25k), and the numbers come from a trial on a fit body, not a guess.
- **GM3-P25 The fit bodies come into the repo in wave 1, beside the springs (E-M13)**: the springs' demo and every fit
  check need them.

The rules (the rules survey's M1–M12, each as recommended, and R10):
- **GM3-P26 The kinds' shape (M1)**: one `forge.material` for the 50 materials with optional weapon, armour and handle
  sides; one `forge.maker` merging the three maker tables and the matching bonus; shapes and armour parts as records:
  the shared ids agree in code, name and rarity in every old table (checked by running FE in Node).
- **GM3-P27 Items in the save as the old id strings (M2)**: the grammar is ported and held to the oracle anyway, later
  milestones' data (drop tables, shops, enemy files, class requirements, quests) names items so, and a forged item is one
  short string.
- **GM3-P28 One `effect` union, v2, with the 89 new subtypes and the grown fields (M3)**, not a union of its own for
  items: the 7 strings races and items share mean the same on both (checked), as GM2-P3 has it. (The count is GM3-P55's:
  103 new subtypes, 126 in all.)
- **GM3-P29 The oracle covers each part once, with the curves, generation and the client module: about 10 MB committed,
  in files of at most about 3 MB (M4)**: every combination can't be (about 5.2 million weapon part combinations a level),
  and a seeded sample (about 2 MB) would leave parts unchecked.
- **GM3-P30 The gear is `actor.gear`, a field of `actor.sheet` v2, and `save.game` goes to v3 (M5, with the versioning
  read on 2026-12-04)**: a companion's and an enemy's gear (GM11, GM9) are the same record. The record format versions
  each type on its own (a file's `$types` table; `Docs/Assets.md`, "Records"), so a save holding `actor.sheet` 1 reads and
  upgrades as it is; but `save.game` v2's committed layout signature
  (`Tests/Statventure.Game.Tests/Data/Records/Layouts/save.game.txt`) holds its `hero` field's default written as JSON
  (`Engine/Statventure/Records/RecordLayout.cs`, `MakeSignature` and `JsonText`), and the writer writes every field but
  a null whose default is null (`RecordLayout.cs` 100–101). The gear field, non-null with an empty gear for its default as the sheet's other
  parts (attributes, bonuses, purse), changes that default, so the layout guard fails on `save.game` v2: it goes to v3
  (`SaveGame.V2` frozen, its `Upgrade()` keeping the name, the hero and the look). **Amended 2026-12-11 (the manager,
  on step 12's report): the gear field is nullable, unset meaning empty gear, and `save.game` stays at v2.** A frozen
  `SaveGame.V2` can't keep v2's signature either: a past version's nested record fields are the current types
  (`RecordFamily.Of` refuses a past version as a field's type), so its hero's default would still gain the gear; a null
  default is left out when written, so v2's layout and fixtures stay as they are ("How it works", step 12).
- **GM3-P31 The gear on open (M6)**: a slot holding an item the hero's race can't wear is emptied silently
  (`enforceRaceEquipmentRestrictions`, `app.js` 3027); the checks refuse what the game can't make (an equipped id not
  carried in enough copies; an off hand holding a two-handed weapon the primary hand doesn't); unknown ids stay (Q11). As
  the old game, in Q45's spirit.
- **GM3-P32 Limitless's `wearable` and the "Level N required" mark in GM3, Limitless always off (M7)**: the equip rule
  and the rows' markup are final now and the oracle's equip cases above Level 100 agree; GM15 adds the switch.
- **GM3-P33 The rune items in GM3 as records, details and the Runes tab; fitting and removing runes in GM7 (M8)**: they
  are inventory items with details, and Q5 adds them to the catalogue.
- **GM3-P34 The pure helpers ported with Node cases of their own: `formatPrice`, `salePrice`, `walletValue`
  (`shop-engine.js` 7–35), `critChanceFromRating` and `criticalMultiplier` (`combat-engine.js` 21, 52) (M9)**: the
  details' prices, the crit chance and Treasure Seeker's luck per platinum need them.
- **GM3-P35 The screens' texts held to the old functions (M10)**: the oracle's client module returns each old function's
  text (rows, meta, stat rows, details, messages) and the port's markup is compared by text, as GM2 did for `selectRace`.
- **GM3-P36 An `IItemViews` seam with `NoItemViews` (M11)**: the screens' steps don't wait for the art (a box shows its
  dark ground, as `NoHeroViews` does).
- **GM3-P37 The steps' order (M12)**: the rules independent of the art; of the screens only the live pictures (step 20)
  wait for models; merged with the engine and art side's order ("Steps").
- **GM3-P38 The texts that named the browser's files (R10), as GM2 did**: the inventory's line "85 artifacts · 71
  consumables · 5 key items loaded" dropped with its "↻ Refresh files" button; the catalogue's intro "Choose from every
  item in the game." (the old one named `artifacts.json` and `consumables.json`).
- **GM3-P44 The masterworks' `effects` are step 8's: step 3 writes `forge.masterwork` v1 with every other field, and
  step 8 adds the field to that v1 in place (no v2)** (asked by step 3's worker, 2026-12-04): the old masterworks' effect
  lists (36 of the 37; Plasma Blade has none) use 45 effect kinds, keyed `kind` (the races' are keyed `type`), three of
  them subtypes the `effect` union has: `defense-cap` and `incoming-spell-damage-percent` (with and without an element) as
  they are, `spell-cost-percent` with an element as it is and with `summonOnly`, a field it grows in step 8 (GM3-P28); 35
  of the 36 need a new subtype (all but Godforged Plate), and the subtypes are step 8's (`Effects/`). Nothing of the kind
  has shipped, so rewriting its v1 breaks no file; no stand-in field; steps 7 and 8 can still run side by side. Step 8
  adds the `effects` field (a list of `effect`), its part of the forge converter, its comparison with the oracle (whose
  `MASTERWORKS` case returns the effects keyed `kind`) and its test, and rewrites the kind's v1 layout, data files and
  fixtures in place.
- **GM3-P45 Every forge kind has an `order`, as the races' (Q43)** (asked by step 3's worker, 2026-12-04): 10, 20, … in
  the old table's order, the same number by id; a material has one per side (weapon, armour, handle: the three old
  tables order the materials each their own way), and a maker's casters' side has its own (`CASTER_MAKERS`). The old
  rules read the tables in order, and a data folder's entries have no order of their own: a forged id lists its runes in
  `RUNE_IDS`' order (`normalizeSpec` sorts them so), the scripted draws pick by index (`partOptions`,
  `armorPartOptions`, `casterMakers`), and the id lists (`MAKER_IDS`, `WEAPON_IDS`, `ARMOR_IDS`, `MASTERWORK_IDS`,
  `RUNE_IDS` …) are the tables' orders. Each `order`'s `[Help]` says what it is for; a test holds the port's ordered lists
  to the old lists.

The mannequin (with the picture round, 2026-12-04):
- **GM3-P46 The mannequin's tone is a palette colour, a warm light grey as the armour sample showed it (lit `#e7e0d4`,
  shadow `#b5abae`; `5-armour-ladder.png`)**: Q8's "one neutral tone", not asked on its own; the user confirms it with
  the first armour batch's approval (step 13).
- **GM3-P49 The fit models' materials are double-sided (the manager, 2026-12-05, step 2's question)**: as built, every
  material of `Tools/Models/anime/` with Blender's backface culling off (glTF's `doubleSided`), unlike the humanoid
  family's one-sided materials (`make_models.material`); the approved renders drew back faces, and once the chains swing
  (step 5) a lock or a hem shows its inside in views no still trial covers. A one-sided trial on the average woman, man
  and hair was stopped unfinished, not needed.
- **GM3-P50 Step 2 lands without the spring extras, and `Assets/Models/anime/` stays out of the models packs (the
  manager, 2026-12-05, step 2's questions)**: the fit bodies' chains' and colliders' extras are step 5's, in the form step
  1 settles (step 1 was not on `main` when step 2 needed it); the hair's 26 chain bones and the bust's two are plain bones
  of the skeletons meanwhile. Until step 18 packs the mannequins, `HumanoidPackTests`' share of `Assets/Models` leaves
  `anime/` out and `make-models-pack.sh` prunes it, so `models.pak` stays as it is.

The grips (2026-12-05):
- **GM3-P51 The second hand is brought to the item (the manager, 2026-12-05, told to the user the same day)**: measured
  for GM3-P12 (step 9's measure: the other hand's socket in the main hand's item frame, every frame of
  `hold-two-handed`, `swing-two-handed`, `hold-crossbow`, `crossbow`, `hold-bow` and `bow`), the clips put the second
  hand exactly on the item only on the body they were keyed on, `human-male-average`: at most 0.9 mm off, on the
  weapon's line 140 mm below the main hand, on the crossbow at across 0, up 40, ahead 180 mm, the string hand 160 mm
  behind the bow's grip. On every other body it is off the weapon's line: GM2's `human-female-average` 31.5–33 mm (the
  crossbow 44–45), `hobbit-male-slender` 15–20 (64–73), `goliath-male-strong` 53–55 (97–98); on the fit mannequins (the
  weapon's line; the crossbow; the string hand) the women average 93–103 mm (127–128; the string hand 96 mm out of the
  bow's plane), slender 103–112 (136–137; 104), strong 69–77 (101–103; 73), the men average 34–42 (49–52; 38–66),
  slender 53–62 (69–72; 55–59), strong 6–12 (18–25; 10). No item's shape meets that on every body, so GM3-P12's "IK
  only if that fails" applies: when a clip is bound to a body (where GM2-P37's ground contacts are worked out), for
  those six clips (`bow` up to the release) the second arm is solved, two bones (the upper arm and the forearm), so that
  the hand's socket takes the place and turn it has in the main socket's item frame on the keyed body, the lengths times
  the item's size in the hand (Q2); nothing changes on the keyed body; out of reach is clamped and counted; Blender's
  side does the same. A new engine step in wave 3 after step 5 (it touches the clip binding beside `Contacts.cs`): step 22,
  "The second hand's grip" ("Steps"); step 9's pictures stand in for it with the same solve in Blender.

From step 7 (asked by its worker, 2026-12-05):
- **GM3-P54 A built item keeps its own spell effects in the forge's form and names its masterwork by key; the `effect`
  list is the item rules'**: what `ForgeRules` builds holds the effects the forge itself gives it as step 3's
  `forge.caster-effect` (a staff's or wand's merged list from `casterItemEffects`; a weapon's or armour's spellCost > 0 as
  one cost effect) and its masterwork's key, and no `effect` list. The old item's `effects` is the masterwork's
  `effects` (step 8's field, GM3-P44) followed by those own effects turned into `effect` subtypes that only step 8's v2
  has (`categories`, `excludeElement`), so step 7 could build it only on step 8's types. Step 12's `getItem` builds the
  list (the masterwork's effects, then the own effects as v2 subtypes) and compares it whole on its cases; the label
  branch of `artifactEffectLabel` for a `spell-cost-percent` or `spell-power-percent` with `categories` or
  `excludeElement` (app.js 3787), which only forged staffs' and wands' effects reach, is step 12's through
  `ForgeRules.SpellEffectText`. Step 7's tests hold the own effects field by field against the old list's tail; the
  oracle asserts its head is `MASTERWORKS[key].effects`, unchanged. Not chosen: the item carrying `effect` values, with
  the comparison filled by whichever of steps 7 and 8 merged second (it bends both steps' "Must not touch"); step 7
  building the list itself after rebasing onto step 8 if it landed first (the same, and a wait).

From step 8 (asked by its worker, 2026-12-05 and 06):
- **GM3-P55 Every kind the old label function names gets a subtype: 103 new subtypes, 126 in all, all 110 labelled**
  (asked by step 8's worker, 2026-12-05): GM3-P28's 89 left out 14 kinds `artifactEffectLabel` names: eight the artifacts'
  loader and fold take though no old artifact uses them (`stat-flat`, `stat-percent`, `max-hp-flat`, `max-mana-flat`,
  `weapon-power-flat`, `armor-flat`, `spell-cost-flat`, `spell-power-flat`) and six the old weapons' and armour's JSON
  loader took though no item has had them since the forge took the catalogue's place (`spell-add-element` …
  `restore-mana-on-elemental-hit-percent`). All 14 are subtypes, so every label is held to the old one; the six's rule is
  the battle milestone's, as each one's `[Help]` and "How it works" (step 8) say. The counts in "The records", "What GM3
  makes" and steps 8's entry follow.
- **GM3-P56 Step 8's own client module `artifact-rules`, `spell-power-percent` v2, and `ArtifactSheetTotals` step 8's
  to grow** (asked by step 8's worker, 2026-12-05): the labels (the 85 artifacts' and the 37 masterworks' effects, every
  kind with its fields varied), the masterwork artifacts at Levels 1–200, the fold (each artifact alone and in pairs,
  with the purse and the Relic Warden), the weapon and spell modifiers and the two loaders' refusals are measured by a
  module of step 8's in the test client (committed files at most about 3 MB each, the module under the 10 MiB hook); step
  12's `item-rules` doesn't repeat them. `spell-power-percent` grows to v2 as `spell-cost-percent` does (`maxTier`,
  `categories`, `excludeElement`; v1 frozen, upgraded with none of them); `incoming-spell-damage-percent` stays v1 (its
  element is a v1 field already). Step 8 grows `ArtifactSheetTotals` (that record only) to the old fold's fields; step 12
  wires `SheetContext.Artifacts`. GM2's sheet tests pass unchanged. With it (the manager's word on step 8's naming, the
  same day): `item.artifact` and `item.key-item` each have an `order` (10, 20, … in the old file's order, as GM3-P45's),
  their ids' starts `artifact-` and `key-item-` are their name rules, and a rarity is a select of the seven;
  `item.artifact` also has `playerSellable` and `droppable`, its `shopOffer` a helper of its own (`item.shop-offer`, the
  forge masterwork's fields: the shops' milestone, GM6, may fold the two), and `item.key-item` `automaticDrop`. The
  standing rule since: a field the old loader reads for a kind that the design's table leaves off is added, optional,
  with the old default, its rule left to the milestone that reads it.
- **GM3-P59 GM2's copies of the race files follow the data's record version** (the manager, 2026-12-06, asked by step
  8's worker; a tooling choice): the live views' overlay (`Tests/Statventure.Tests/Reference/live-view-data/data/races/`,
  nine races) and the assembly overlay (`Reference/assembly-data/data/races/human.json`) are copies of the shipped race
  files that GM2's tests hold to what the data makes (`LiveViewsTests.TheLiveViewsDataIsUpToDate`,
  `AssemblyTests.TheListIsUpToDate`). With the `effect` union at v2 (GM3-P28, GM3-P55, GM3-P56) step 8 writes them again
  with GM2's own switches (`STATVENTURE_LIVE_VIEWS=write`, `STATVENTURE_ASSEMBLY_LOOKS=write`) and GM2's tests stay as
  they are. Why: a record's JSON form always names its types' current versions, so the copies move with the data; what
  moves is the type table (`"effect": 2`; elf's and dark-elf's `spell-cost-percent` at v2, its three new fields written
  at their defaults), no value, and no picture (Blender's `assemble.py` reads neither the type table nor the effects).

The new-style glow (2026-12-06):
- **GM3-P60 The new-style glow is built in step 6, as its part 6c, before its finals (the manager, 2026-12-06, on the
  user's Q28)**: one finals round for the whole step. Step 9's rule is its `compose.py` (the build cache's
  `claude-work/gm3/step9/`, read only). The lizardman's glow and every old-style model stay exactly as they are (GM2's
  references unchanged). The Blender reference for a new-style glow scene follows the same rule, so the comparison stays
  the engine against Blender under M6's limits; no limit or tolerance of any test is changed (if one doesn't hold, the
  step stops and reports with the measures and options). Reference scenes: at least a glowing part in front of its own
  model's other parts (a rune inside a blade's outline), a glowing part partly hidden by another part, and one
  orthographic view; each new test shown able to fail. Before the finals a comparison picture for the manager in
  `gm3/step6/approval/` (the engine's render beside step 9's compose on Blender's render of the same scene, whole and
  enlarged); a spread per kind of view that is a matter of look is proposed with pictures and asked of the user (the
  user's Q30, 2026-12-07: 4.7 times the view's outline).

The coverage atlas (2026-12-11):
- **GM3-P67 The canvas's coverage atlas is never cleared in the middle of a frame (the manager, 2026-12-11, on step 10's
  report)**: when its pages are full it takes another, past its budget if it must, the pages past the budget kept until
  the frame ends, and the clear is at the next `Canvas.Begin`, as the hairlines' atlas is cleared
  (`TextureAtlas.TrimAfterFrame`); fixed in step 10, `Canvas/` in its scope for this. Why: `TextureAtlas.Add` cleared
  the atlas when its four pages of 2048² were full, and every draw the frame had recorded from it read cleared or reused
  pages (known since 2026-11-18, `Docs/Compositing-Port.md`, "Thin rounded borders", and left). The old game's shop
  fills it in one frame (its inline SVG scenery drawn as paths): the rail behind its dialog lost glyphs, 889 and 1,527
  pixels past 24 levels against Chromium at 1 and 1.65 on the GPU (lavapipe 889 and 1,530), within its test's 3 %; step
  10's culling changed which glyphs were lost (lavapipe 884 and 1,616), the only pictures its probe saw move. With the
  fix the shop has no pixel past 24 levels at either scale on either driver and is the same culled or not; no golden,
  limit or tolerance changed. The pictures (`main`, the branch before the fix, the fix, Chromium; the rail's contrast
  stretched): `claude-work/gm3/step10/findings/rail-contrast@1.png` and `rail-contrast@1.65.png`.

The composite items (2026-12-12):
- **GM3-P68 Where an item's tones are stored (the manager, 2026-12-12, on step 11's question)**: optional fields on the
  records they describe, `forge.material` v2 (`tones`: its kind, body, edge and glow), `forge.maker` v2 (`tones`, a tone
  for each of its roles: trim, gem, wrap, accent, bloom, dark, rune and Outlaw's bone, feather, silk and finery) and
  `forge.rune` v2 (`glow`, its glyph's colour), kept from the files by the forge converter as `race` keeps its swatches
  (GM2-P7's pattern). Step 18 fills the real values (the 50 materials and 11 makers from step 9's tables); step 11's
  tests use stand-in tones in a test data folder. Kept with it, step 11's two choices: step 9's role slots and its
  `forge.py`'s `Part.m` rule as the game's palette rule, and a rune's colour, when it gives none, the old game's
  `runeColor` (`forge-art.js` 807–813). (Not records of their own under `data/forge/tones/`, a material's two files and
  a check refusing a material without tones; not tones stored with the item models in the models pack.)
- **GM3-P71 The race's new row in the editor keeps the label "Item size" (the manager, 2026-12-12, on step 11's
  report)**: built from the field's name, `itemSize`, as every other field's label is (the editor's own design is the
  manager's); its help text opens with "Size in the hand", the name the user's Q82 gave it. No editor
  change. (Not the field renamed `sizeInTheHand`, against Q82's `itemSize`; not a label mark of the editor's own, editor
  work outside the step.)

From step 22 (asked by its worker, 2026-12-13):
- **GM3-P72 Step 11's `gear-hobbit` and `gear-goliath` animation references made again with the second hand's grip at
  the races' sizes (the manager, 2026-12-13, on step 22's report)**: the two scenes play `hold-two-handed` on the hobbit
  and the Goliath with a sword and a shield at their races' sizes in the hand (0.773 and 1.162, Q82); made by step 11
  without the grip, the engine with it was 68.2 and 56.5 mm off them on the left arm. Each scene now binds its clip at
  its race's size too (`AnimationScene.ItemSize`, the scenes file's `itemSize`, read by `evaluate_animations.py`), and
  the two references were made again with the pinned 5.2.0: only the left arm and the shield moved, the engine within
  0.0006 and 0.0012 mm of them on frames. Why: they then test the grip as the game plays it (a hero's figure binds its
  clips at its race's size, `LiveViews`). Step 11's references are kept in scratch (`claude-work/gm3/step22/refs-race/
  step11/`). (Not made again at size 1, with no scene change.)
- **GM3-P73 The hero holds the forged weapons from step 20, not step 18's first batch (the manager, 2026-12-13, on step
  18's scope question)**: batch 1 is the families, the packs and the references. Putting the forged weapons in the
  hero's hands (`WornGear` building each equipped forged weapon through `ItemFigures.Weapon`, GM2's stand-in shield
  until step 18's armour batch) goes to step 20, which owns the live pictures and comes after steps 14 and 17 and this
  batch merge; so does GM3-P70's swap of the held items without rebuilding the figure. Why: both change what the
  sheet's and the inventory's figures show, in step 14's, 16's and 20's areas. (Not in batch 1, `WornGear` alone or
  with the swap.)

The paper doll (2026-12-12):
- **GM3-P70 A change of gear swaps the figure's items, not the figure (the manager, 2026-12-12, on step 16's report)**:
  step 16 builds the hero's figure again on every change of what it holds, about 190 ms on the GPU (a save without a
  rebuild 33 ms, with one 215–263 ms). The swap of the held items only is done in step 16 after a rebase on step 11 if
  step 11 is on `main` by step 16's finals; otherwise it is a follow-up for step 18 and the rebuild stays. Measured either
  way (step 16's entry in "How it works"). On 2026-12-13 the manager kept the rebuild in step 16 though step 11 came to
  `main` first: the swap is step 18's follow-up (moved to step 20 by GM3-P73, 2026-12-13). Step 16's own choices stand: `DollSlots` (its old item helpers step
  15's since the rebase onto it; step 16's own `Screens/Items/ItemMarkup.cs` left), the picture box, the commands'
  arguments, the figure's log line's "; wearing …" and "Melee power" for a staff or wand.

### Earlier decisions that bind GM3

- **The plan's:** GP-3 (a milestone closes with its final art), GP-4 (every model regenerable from its Blender script),
  GP-6, GP-7, GP-8 (a lot of effort in the 3D models), GP-11 with GP-11a–GP-11j (every model after GM2 in the look
  study's style; the six fit bodies; spring bones simulated by the engine for hair, cloth and a little soft body, built
  first in GM3); the requirement for the bow string (`Docs/Game-Plan.md`, GM3, from GM2's clips).
- **The engine's:** Decisions for M6 (figures and items receive no shadows, changed for new-style figures by O2's
  answer, step 6b; `.glb` models; cel shading in two tones; glow from emission; colours as palette slots; every 3D view
  a `surface`, rendered when something changes); Decisions for M7, "Gear in detail" (items on `socket.<slot>` bones,
  garments skinned per body, no shape keys; its keyed secondary motion changed by GP-11g); M9 (records with frozen past
  versions, `Upgrade()` and fixtures).
- **GM1's** (`Docs/Game/Foundation.md`): GM1-5 (fresh randomness on every load; the tests hand the service its draws),
  GM1-6 (each milestone's sounds asked and approved by ear), GM1-8 (screens from the old panels in the Gothic ink theme,
  captures before tests), GM1-12 and GM1-13 (Dev Mode), GM1-P17 (the screens' Chromium fixtures), GM1-P19 (generated
  files at merges).
- **GM2's** (`Docs/Game/Hero.md`): Q18 (one plain outfit per race and sex), Q29 and Q49 (the paper doll), Q33 (the slots
  inert until GM3), Q34 (the rail, each tool with its milestone), Q45 (a loaded sheet corrected silently), Q59 (the sword
  and shield shown at the race's size), Q85 (tails on chains, "Simulated like hair"); GM2-P3 (one `effect` union), GM2-P7
  (a figure's colours by the gear's own palette slots), GM2-P12 (3D boxes masked in the screens' fixtures), GM2-P13 (the
  oracle), GM2-P15 (`RandomPicks`), GM2-P16 (a screen keeps only the live views it shows), GM2-P19 and GM2-P20 (pieces
  joined per ink flag; two detail levels), GM2-P37 (contacts kept), GM2-P46 (the smaller model record when the armour
  comes).
- **Old saves are never imported** (2026-10-16): `LEGACY_ITEMS` and the old-save checks aren't ported. "What the port
  never does" (`Docs/Game-Plan.md`): the browser's "↻ Refresh files" lines aren't carried.

## What exists (checked against the code, 2026-12-04)

Nothing of GM3 yet: the sheet's five slots are inert (`equipment-slot-future`,
`Game/Statventure.Game/Screens/Sheet/SheetMarkup.cs` 203–233), the rail's Inventory tool is disabled (195),
`SheetContext`'s artifact and equipment totals are zero, and no item record, model or picture exists.

### The old game: the forge's rules (FE: 1,884 lines, pure, 99 exports for Node at 1874–1883)

- **Makers:** `MAKERS` holds 11: the eight weapon makers at 19–36 (Roundtable, Dwarven, Elven, Boreal Bolt, Abyss,
  Hellmade, Hearthforge, Outlaw) and at 45–52 the Institute of Magic, the Church of Talos and Vampiric with no weapon
  parts; codes `rt dw el bb ab hm hf ol im ct vp`. Which weapon parts each makes: heads 7 (not Boreal Bolt), handles 7
  (not Boreal Bolt), bodies 6, guards 8, strings 5. `CASTER_MAKERS` (53–63) 8 (Vampiric restricted, Abyss
  `fromMainPart`). `ARMOR_MAKERS` (823–840) 11 with their categories: Roundtable and Dwarven heavy and shield; Elven and
  Boreal Bolt light and clothing; Abyss heavy and light; Hellmade all four; Hearthforge heavy, light and shield; Outlaw
  light, clothing and shield; the Institute clothing; the Church heavy, clothing and shield; Vampiric light and clothing,
  restricted.
- **Materials:** 39 weapon materials (`MATERIAL_ROWS` 76–118: 9 common, 7 uncommon, 8 rare, 7 epic, 6 legendary, and
  Mythilium and Exium, both not natural); 12 caster handles (11 natural and Mythilium); 48 armour materials (841–890: 17
  metal, 10 wood, 12 fabric, 9 leather). 50 distinct ids: 37 armour materials are weapon materials too and the handles
  are woods and Mythilium; every shared id has the same code, name and rarity in each table, and no material code clashes
  with another or with a stone's or an ink's. A weapon's rarity is its main part's material's (74–75; a caster's its
  handle's, 123). Exium is Mythilium's numbers +3 each for finalPct, hit, crit and pierce (`limitless-browser.js` 68),
  only on the three Exotic weapons; the two Exotic armour pieces are Mythilium (`uniqueMaterial`, 1388; refused on any
  other piece, `limitless-browser.js` 77, 84, 89–91).
- **Caster parts:** 12 stones (one per element) in the tiers Lesser 5, Regular 10 and Greater 20 (158); 12 inks
  (124–164).
- **Types:** 26 part shapes (`SHAPES` 170–184) and `CRIT` (189–194); 23 weapon types (196–221: 21 regular, the staff and
  the wand; the club Outlaw's only, the quarterstaff with no third part and unarmed bonuses, the spear's two-handed
  primary bonus 0.2); 12 armour types (800–813: 3 heavy, 3 light, 3 clothing, 3 shields) with 9 part roles.
- **Runes:** 24 (228–253: 8 scaling, 12 element, then heft, precision, vital-hit and empower; 19 rare, 5 epic). A
  weapon's slots by level (0 below 40, 3 from 85), then `rollSlots` (317–322) adds one with a 4 % chance and a second
  with a further 15 %, up to 3 (so a Level 1 weapon can have 2); armour (`rollArmorSlots`, 902–907) 1 from Level 40 and 2
  from 60, with the 4 % chance, up to 2; only Cherubim says `s4`.
- **Masterworks:** `MASTERWORKS` (1101–1383) 37: 32 masterworks (22 weapons, 4 of them casters; 10 armour pieces) and 5
  Exotics (Fletcher, Winged Hussar, Cherubim; Tough-Out a tower shield, Connected Balancer a brigandine); 16 flagged
  `placeholderArt`. The old forge has no level rule for Exotics (1347–1389; their drops above Level 100 are Limitless's).
- **The rest:** 4 natural weapons (1524–1530; `naturalWeapon` 1531–1545); `armCharacter` (1725–1776, an enemy's gear);
  the reforge rules (1787–1873, GM6's); `LEGACY_ITEMS` 1575–1645, `RETIRED_ITEMS` (1646) and `migrateLegacyItems`
  (1664–1720), not ported; `MAX_LEVEL` 200 (270), `levelCurve` (274), the rarity odds points (283; above Level 100 the
  odds stay Level 100's), `TIER_ANCHORS` (287; tier odds [85,13,2], [15,75,10] and [3,17,80] at Levels 1, 50 and 100).
- **The ids:** a forged weapon `weapon-forged-<type>-<lvl>-<mk><mat>-<mk><mat>-<mk><mat>|x-s<0–3><rune codes>`
  (428–475); a caster `weapon-forged-<staff|wand>-<lvl>-<mk><stone><tier>-<mk><handle>-<mk><ink>` (428–449); forged
  armour `armor-forged-<type>-<lvl>-<p>-<p>-<p>-s<0–2><runes>` (964–988); masterworks `weapon-masterwork-<key>-…` and
  `armor-masterwork-…` (1438–1500); the templates `masterwork-<key>` (1509–1513) and
  `forge-(weapon|armor)-[12]-types~rarity@element` (1553–1574); `rune-<id>` (780–789); `natural-<kind>` (1531–1545);
  artifacts `artifact-<slug>-artifact`, a masterwork one `…-lv<1–200>` (`app.js` 3322, 280); `key-item-<slug>`
  (`combat.js` 6362). Maker codes have 2 letters; material, stone, ink and rune codes 3.
- **Measured** (FE run in the build cache's Node, 2026-12-04): a regular forged weapon has about 5.2 million part
  combinations a level, before slots, runes and levels; each (maker, material) option once per type and slot is 4,210
  cases for weapons and at most 5,121 for armour; the casters have 831,168 combinations over the staff and the wand. A
  built item as JSON: a weapon 1,341 bytes, armour 1,348, a caster 1,651, Cherubim at Level 120 1,580, a rune item 490, a
  natural weapon 646.

### The old game: the items' art (FA: 1,046 lines, window-only; SE: 492)

- Forged weapons are drawn by parts in the pictures and in battle alike (SE 179 hands any forged item to
  `ForgeArt.sprite`, FA 527–533); SE's 17 sprite shapes draw only old catalogue items. So one 3D part set serves the
  pictures and the battle, as GM3-1 says.
- **Weapon parts** `[main, guard, third]` per type (FE 196–221): a blade with a crossguard and a grip (the pommel the third
  part's); axe, blunt and spear heads by the main part's maker, the haft by the third's, a cap at the butt by the
  guard's; the quarterstaff's haft the main part, caps and a wrap the guard's; a bow's limbs, grip and string; the
  crossbow's stock by its maker, its prod, string and bolt fixed. Outlaw parts jittered by the item's id (FA 464). The 2D
  drawings by maker: 8 blade outlines, 8 crossguards, 8 pommels, grips in 3 widths and 7 wraps, hafts in 3 outlines with
  7 band patterns, axe heads 7 × 2 sizes, blunt heads (an anvil; hammers in 4 outlines; maces, knobs and flails 7), 7
  spearheads and the lance's collar, 4 bow curves, 8 bow grips, 6 crossbow stocks.
- **Casters:** 12 handles drawn as a haft in the handle maker's style; 12 stones, one faceted cut in 3 tier sizes
  coloured per stone and glowing, in a setting by maker (6); 12 inks written along the handle in 6 hands by maker,
  glowing. No runes on casters.
- **Materials:** `PALETTES` 50 (39 at FA 17–57, 11 cloths and leathers at 573–585), each a kind, a base, a light and a
  dark tone; 16 surface patterns (rust, grain, char, waves, runes, frost, birch, bands, rose, veins, cracks, leaves, bark,
  stars, scales, fur), 17 glowing materials; trims, gems and wraps per maker (`STYLE`, 11).
- **Armour:** in the pictures the maker adds only an overlay mark (FA 610–626); in battle, layers on the rig (SE
  306–478): plate with a gorget, tassets, pauldrons, gauntlets, greaves and a helmet hiding the hair; chain with a coif;
  light armour with bracers and boots; clothing with wide sleeves, robe skirts or coat tails. Helmets by the main maker
  (FA 756): Dwarven horned, Abyss and Hellmade spiked, the Church crested, Roundtable a great helm, else a bascinet
  (crested for Godforged). Capes only on Godforged (SE 380); a wizard hat only for "Woven Starlight" names (SE 468–471);
  Seventh Cycle's rings and cape sit in a path a chain piece never reaches (SE 318–327), so they are never drawn.
- **Masterworks:** design hints in FA and SE for about a dozen (an anvil head, a wing guard, the trident lance, the red
  beam, the imp sigil, bark and the seasons' sigil, Godforged's gold, star, crest and cape); `MASTERWORK_SHIELDS`
  `impshield` and `transformer` (SE 241: the round copper shield of GM3-4).
- **Natural weapons:** Beast Claws (three claw tips over each hand), Stardragon Claws (the same, glowing white), Vulcanic
  Ram Horns (molten horns on the head); Sunhorn Antlers have no visual (absent from `sprite-catalog.js` 519–523).
- **Runes:** 24 SVG glyphs (`RUNE_GLYPHS`, FA 789–806), drawn only on the rune stone item (815–822) and the Magic Tower's
  slots; fitted runes are small glowing dots along a blade (466), small diamonds in armour pictures.
- **Artifacts:** 49 shapes drawn (`ARTIFACT_SHAPES`, FA 945–995; the records name them and `masterwork`); rarity changes
  the metal, the gem and its facets, epic adds two side stones and filigree, legendary a halo of 12 glowing rays and a
  core (921–926, 1020–1024); the records' 76 glyph names fall on 5 abstract marks by a hash (934–943); 5 masterwork
  artifacts drawn by hand (1004–1013). Key items have no art (a "◆" in the details).
- **The makers' logos:** 11 marks (`LOGOS`, FA 554–568), inline SVG at 16, 18, 26, 34 and 46 px (`styles.css`
  3820–3860), in the windows and on the kite's and the tower shield's faces.
- **Holding:** two-handed weapons drawn once in the front hand; grip angles per kind; no quivers anywhere.
- **The pictures' boxes** (`styles.css` 3827–3833, 3943): a weapon lying 420 × 112 CSS px, upright 150 tall, armour 156
  tall, goods and runes 220 × 128, small forms 112 × 54 and 42 × 42; on a dark ground `#17110d` with a radial glow in the
  rarity's colour.

### The old game: the item rules, the files, the screens, the checks

- **The item rules** sit in `app.js` 3222–4737 (parsing, `masterworkArtifactAt` 3539–3556, item power, hit and crit
  chance, the labels, the equip rules 4036–4133, the inventory and catalogue windows, the details, `getItem` 3712–3715
  with `unavailableItem` 3717–3733) and outside it: `ARTIFACT_EFFECT_KINDS` and `ARTIFACT_EFFECT_FIELDS` 252–274, the
  masterwork artifact constants and `rampedValue` 278–283, `equipmentSlotDefinitions` 304–311, the artifact fold 451–544,
  `artifactWeaponModifier` and `artifactSpellModifier` 546–560, `normalizeWeaponType` and `classWeaponBonus` 662–690,
  `wieldsTurnAndSpeedLock` 1192, max HP and Mana with gear 1213–1230, the equipped defence items and the spell modifiers
  1232–1296, `calculateEquipmentDefense` 1298–1325, `normalizeCharacter`'s gear 1439–1457, `raceDisallowsItem` and
  `enforceRaceEquipmentRestrictions` 3019–3036, `openInventory` 5726–5749 and the filters 5833–5855. The key items are
  parsed in `combat.js` 6349–6368.
- **The effect labels:** `artifactEffectLabel` (3786–3925) labels 110 kinds (111 keys; `damage-percent-vs-race` twice, at
  3826 and 3896, the later winning). GM3's data uses 96: 56 in the artifacts, 45 in the masterworks, 5 in both
  (`evasion-flat`, `spell-cost-percent`, `healing-received-percent`, `healing-given-percent`,
  `incoming-spell-damage-percent`). 7 of the 96 are the port's effect subtypes already (`stat-permanent-percent`,
  `max-hp-percent`, `spell-cost-percent`, `spell-power-percent`, `trap-limit-flat`, `incoming-spell-damage-percent`,
  `defense-cap`); 89 are new. 14 labelled kinds are used by none of GM3's data. The loader accepts 65 artifact kinds
  (3298–3303 and 252–264).
- **Masterwork artifacts** (3539–3556): a straight line through Levels 1 and 80, rising past 80 (`rampedValue`, 282);
  one decimal (two with `rampDecimals`); the price to the nearest 100; a plain id is the Level 80 copy, and so is the
  catalogue's Add; `-lv80` is a second id with the same numbers, so the two don't stack.
- **Equipping:** an equipped item stays in the pack (`canEquipItem` counts the copies the slots need,
  `requiredEquipmentCounts` 4070–4090); a two-handed weapon's id fills both hands (4061–4063), the off hand then showing
  "Occupied by two-handed weapon" (4146–4148); two copies of one artifact may be worn if both are owned; each actor has
  its own pack (`companions.js` 257–419); one race restriction, the Hobbit's (no heavy armour, `races.json` 77), which
  forged armour meets by its category.
- **The files:** `objects/artifacts.json` 85 (32 uncommon, 24 rare, 16 epic, 8 legendary, 5 masterwork, all
  `placeholderArt`; 1–3 effects each, Worldtree Acorn 9; prices uncommon 1,600–2,600, rare 5,500–7,000, epic
  15,000–18,500, legendary 35,000–40,000, the masterworks by `priceRamp` [2000, 36000], in no shop and no automatic drop;
  50 shape names and 76 glyph names in their `look`); `objects/key-items.json` 5 (Masterwork, price 0, in the catalogue,
  in no shop, not sellable; their uses GM5's, GM6's and GM8's).
- **The screens:** the inventory (`index.html` 394–436) and the Dev catalogue (438–462) in a dialog `min(1160px, 100%)`
  wide and at most `calc(100dvh - 48px)` tall (`styles.css` 2607); the capture `game-inventory`
  (`Tests/Statventure.Tests/Golden/game-inventory.png`, 1440 × 950, light: a Level 30 forged longsword and full plate,
  "85 artifacts · 71 consumables · 5 key items loaded" with "↻ Refresh files", "Item catalogue ready"); no capture of the
  catalogue. The old catalogue forges only the 23 weapon types ("Forge: <type>" at the character's level, source `loot`, a
  0.3 rune fill; `app.js` 4295–4346) and adds artifacts, key items and consumables; forged armour, masterworks, Exotics,
  runes and templates are `catalogueAvailable: false` (FE 652, 729, 787, 1074, 1512, 1543). The Exotic wave (`styles.css`
  3726–3749) and the needs-Limitless border (4140–4148).
- **The checks:** `masterwork-elementals-browser.js` (8 entries), `artifact-rework-browser.js` (12),
  `new-masterworks-browser.js` (10), `limitless-browser.js` (14), and `masterwork-rarity-browser.js` (32 lines: the 37
  masterwork items and 5 key items load as Masterwork, the orange accent in both themes, masterworks out of shop stock),
  which the plan didn't name; the smoke test's forged ids in the inventory, favourites and autosave (`smoke.cjs` 27, 32).
  GM3's entries: `runMasterworkElementalItemChecks` and `runMasterworkElementalRuneChecks`; Peace and Balance's speed
  lock; `checkArtifactSheetEffects`; `checkMasterworkArtifacts` (its drop and golem halves GM5's);
  `checkArtifactCatalogue` (but the 32 retired ids); `checkExoticForging` (but the reforge offers, GM6's, and Sparkling's
  pool, GM5's); `checkLimitlessLooks`' item half; Treasure Seeker's luck per platinum; each masterwork entry's
  definitions; `masterwork-rarity` but its old-save half. Not portable: `checkArtifactLooks` (the placeholder SVGs) and
  `checkArtifactsInOldSaves`.

### The port: what GM2 left for GM3

- **`actor.sheet` v1** (`Game/Statventure.Game.Data/Actors/ActorSheet.cs`, fields 1–11), whose rule is that later
  milestones add their parts as fields of their own records, each a new version (Hero.md, "The actor record and its
  calculations"); `save.game` v2 holds it (`Saves/SaveGame.cs`).
- **`SheetContext`** (`Actors/SheetContext.cs`): `Artifacts` gives `ArtifactSheetTotals` (the stats flat, percent and
  permanent percent; HP and Mana flat and percent; 42–53), lacking the fold's weapon, armour, evasion, spell and trap
  fields; `Equipment` gives `EquipmentSheetTotals` (the speed lock, HP percent, the defence caps, `DefenseFor` returning
  `EquipmentDefense(Armor, EvasionDebuff, EvasionFlat, EvasionPercent)`; 73–84). Both zero.
- **The `effect` union v1** (`Effects/Effect.cs` 18–43): 23 subtypes named after the old strings; adding subtypes is a new
  version of the union (Hero.md, "The effect interpreter"). `RaceTotals.EquipmentRestrictions` is folded and read by
  nothing.
- **`RandomPicks`** (`Game/Statventure.Game/Random/RandomPicks.cs`): `Pick`, `WeightedIndex` and `PickWeighted` in FE
  305–310's form (GM2-P15): the forge's draws. (Corrected at step 7: they are in the program, which the data library
  can't see, so `ForgeRules` has its own two in FE's form on a `Func<double>`: "How it works", step 7.)
- **The paper doll** (`Screens/Sheet/SheetMarkup.cs` 203–233; Q29, Q49): the five slots with the old ids, inert; the
  hands' slots about 350 px wide beside the 480 px portrait (golden `game-screen-sheet-doll-light@1.png`); the rail's
  Inventory disabled (195); Dev Mode's controls `[data-dev-only]` (`SheetScreen.cs` 303).
- **`FigureGear`** (`Figures/HeroFigure.cs` 15–31): garments, `FigureItem(Model, Socket)`, colours by the gear's own
  palette slots (GM2-P7); `HeroFigure.Build(device, data, look, gear?)`; `IHeroViews` and `NoHeroViews`, the pattern for
  a 3D seam with a stand-in (Hero.md 4052–4059).
- **The oracle** (`Tools/OldGameOracle/`, GM2-P13): nine modules, about 4.4 MB of committed results (`race-fold.json`
  2.84 MB); the test client's save hook takes 10 MiB.
- **The screens' tools:** the fixtures (GM1-P17: 12 levels or 0.2 % at 1 and 1.65; 3D boxes masked, GM2-P12; one live
  view a screen, GM2-P16); the command line's `--do` (GM2-P48) and the end-to-end flow's hero part
  (`Tools/Packaging/end_to_end.py`, 1,212 lines); `SoundNames` (`Sounds/SoundNames.cs`: GM1's eight and the hero's
  seven); the old stylesheet with `@property` and `background-clip: text` (GM1 step 1a), so the Exotic wave can be
  drawn; inline SVG painted by the engine (`UI/Paint/UiPainter.Svg.cs`), so the logos can;
  `Tests/Statventure.Tests/Reference/game-capture.js`, which makes the Level 30 longsword and full plate.

### The engine: figures, gear, materials, views

- **No simulation of any kind for figures:** a pose is the clips at the animator's time (`Scene/Actor.cs` `Refresh()`
  86–114, `Draw` 117–136, items placed by their sockets at 131, garments by `Garment.WorldMatrices` at 135);
  `Scene/SceneView.cs` `Advance` (102–131) moves the animators and redraws only on a change; `Animator.Seek` (78) jumps
  without events; a live view paused under a window advances nothing. M7's keyed secondary motion (`Docs/Engine-Plan.md`,
  "Decisions for M7") is changed by GP-11g.
- **Garments** (`Animation/Gear.cs` 46–88): a joint the wearer has moves as the wearer's bone of its name; any other is
  placed by its own hierarchy at its rest offset (82): the seam where a garment's chain joints will be driven. **Items**
  (`ActorItem(Model, Socket, ItemAnimation?)`, Actor.cs 144) may have their own skeleton and clips mirrored from the
  wearer's states (Gear.cs 96–161). Items and garments draw with the actor's one palette (Actor.cs 131, 135).
  `Skeleton(model, worn)` (`Animation/Skeleton.cs` 22–32) merges worn models' nodes by name for the clips.
- **Ground and contacts:** `Actor.GroundOf` (60–67) takes the lowest point at rest of the body and the garments (a tail
  counts: tails are garments, `Tools/Models/humanoid/parts/tail.py`); GM2-P37's contacts are worked out at bind per
  skeleton, worn set and clip (`Animation/Contacts.cs`). The lizardman's rigid tail passes up to 58 cm through the ground
  in `death`, and the contact pass lifts the body up to 80 cm (GM2's Q85).
- **The model data:** `ModelNode` (`Render3D/ModelData.cs` 69–88, record v2) has no extras; `GltfImport.ExtrasOf`
  (143–196) reads extras for ink, hatching, animation events, measures, contacts and the light's angle only.
  `ModelMaterial` (46–59, v1): a slot name, a base colour, double-sidedness, emission, unlit, hatching; no picture.
  `TEXCOORD_0` is kept in the vertex buffer, but no mesh shader samples a picture and the exports write no images
  (`Tools/BlenderReference/make_models.py` 177); the device has bindless textures with mip levels
  (`Graphics/Bindless.cs`, `Graphics/GpuImage.cs`). Blender 5.2's glTF exporter writes a bone's custom properties as its
  joint node's extras when extras are on (`io_scene_gltf2/blender/exp/joints.py` 89, 108–110), and the repo's exports set
  `export_extras=True` (`make_models.py` 176): read in the exporter's source, not yet run on a bone.
- **Tones** (`Render3D/Palette.cs` 41–47): a slot's lit colour and its own shadow if the look gives one, else the lit
  colour mixed toward the ink (`shadowMix` 0.58); a fixed material can't carry its own shadow colour. One band edge a view
  (0.36 in the game's look); no highlight of any kind; no colour for back faces; hatching in every shadow unless a
  material turns it off; one sun per look; figures receive no shadows (Decisions for M6).
- **Ink:** the look's widths (3.0 and 1.8 px at scale 1, fixed on screen), `#080605`, crease 120°, lines at silhouettes,
  open edges, creases and surface breaks, none at colour boundaries (`Docs/Renderer-3D.md`, "Ink lines"); primitives are
  one per material and ink flag (GM2-P19).
- **Sizes:** two detail levels from one sculpt (`Tools/Models/humanoid/levels.py`, GM2-P20); GM2's geared man 57,546
  triangles at full and 16,686 at battle; `models.pak` 10.9 MB and eight race packs of 4.5–10.4 MB, about 72 MB of
  models, 1,444 manifest entries; a vertex 48 bytes, Brotli keeping about 40 % (GM2-P46).
- **Views** (`Render3D/View3D.cs`): rendered only on a change; a 308 × 438 figure view held 24.6 MiB (about 160 bytes a
  pixel), a frame 0.34–0.56 ms on the GPU and 27–34 ms on lavapipe (Hero.md 5298–5314); a view's `surface` takes its
  computed background colour. The UI's painter paints every row of a scroll container, seen or not (2,021 rows: 109 ms a
  frame; `Docs/Engine-Plan.md`, "Small tasks left from earlier milestones").
- **Tried by the survey** (2026-12-04, lavapipe, headless, scratch): the study's leaned face normals survive the repo's
  export exactly (largest difference 0.0°) and the engine shades them as Blender does (0.44–0.51 % of the figure's pixels
  past 12 levels, as with plain normals): the builders set them in Blender and nothing more is needed (Style.md point 3).

### The fit bodies (the manager's scratch, `claude-work/gm2/anime-fit/`)

The six of GP-11j as builders and `.blend` files, never exported: EEVEE toon materials and a face picture; the women 58
bones (the game's 30: 23 deforming and 7 sockets; `bust.L` and `bust.R` on the chest; 26 hair bones, `hair.back1..5` of
four links and `hair.front.L/R` of three, `skeleton.py` 43–103), the men 30; no cloth bones (plain underclothes);
weighted, no motion; no palette slots, no colliders. The woman 148,136 triangles, the man 130,936 (the head 31–32k, the
hair 15–33k, the top 19.7k): 2.3–2.6 times GM2's geared man at full detail. Found on their first poses (Style.md point
10): shoes up to 5 cm off the ground in some clips without contacts data, the left hand's fingers in the bust in the
ready stance, long front locks through a raised forearm or a shield. Since step 2 (2026-12-05) in the repo as the
family `Tools/Models/anime/`, the bodies as mannequins without face or hair and the woman's hair as a part; the first
poses' findings measured again in the engine ("How it works", step 2).

### Where the plan was wrong or has moved

Found on 2026-12-04 against `Docs/Game-Plan.md`'s GM3 section (corrected there where a sentence was wrong):
1. "Exotics in Exium": only the three Exotic weapons; the two Exotic armour pieces are Mythilium.
2. "`artifactEffectLabel` for about 40 artifact kinds": 110; GM3's data uses 96, 89 of them new to the port.
3. "`LOGOS` 8": 11. "`PALETTES` 39 at 17–58": 50, a second block at FA 573–585. "39 weapon and 48 armour materials": 50
   distinct, sharing ids.
4. "`LEGACY_ITEMS` (1575–1619)": 1575–1645, with `RETIRED_ITEMS` and `migrateLegacyItems` to 1720. "`MAKERS` 19–36":
   11 entries, 45–52 adding three makers of casters and armour only.
5. "Up to 3 rune slots on weapons by level (0 below 40, 3 from 85)": the standard count; extra slots by chance (4 %,
   then 15 %), so a Level 1 weapon can have two; armour 1 from 40, 2 from 60.
6. The checks: a fifth, `masterwork-rarity-browser.js`, and the smoke test's forged ids.
7. The item rules "at 3222–4737": also at 252–311, 451–560, 662–690, 1192, 1213–1325, 1439–1457, 3019–3036 and
   5726–5855, and the key items in `combat.js` 6349–6368.
8. "`ForgeRules` in Node, exhaustively over what the tests name": every combination can't be (about 5.2 million a
   level); each part once (GM3-P29).
9. "The inventory against `game-inventory`": GM3-2's pictures, Q6 and Q15 change the screens; captures for approval,
   then Chromium on the port's markup, as GM2's sheet (Hero.md, "Method").
10. "Every item a 3D model, worn on the figure as it is made" and armour "made per body type (GM3-3)": since Q1, armour
    is fitted to the six fit bodies now and worn on the figure after the bodies' rework; weapons and shields are in the
    hands now.
11. "Materials as palette slots": one palette a figure today (Hero.md, "Where the plan was wrong" 9); each item and
    garment its own (GM3-P11), its tones its material's (GM3-P14).
12. "The maker logos" among the art: the old SVG marks are kept (Q14).
13. "The Blender reference checks each part and design ... worn by a GM2 figure": armour worn by the fit bodies; weapons
    and shields by GM2's figures and the fit bodies.
14. GM3-6's "common and uncommon armors may look realistic": GM3-7, every item in the anime style, the low rarities
    plain and grounded.
15. Not in the plan: Seventh Cycle's rings and cape are never drawn (SE 318–327), Sunhorn Antlers have no visual, key
    items have no art, 16 of the 37 masterworks are placeholders.
16. "`surface` views for item pictures": stills from one renderer, a live view only in the details (GM3-P19); the
    painter's limit for long lists is removed by GM3 (Q12).
17. Q10's "a masterwork's shapes among its type's" (found by step 3): read literally it refuses Stunted Sword, Bloody
    Mary, Quasar Jet and Tidepiercer, whose shapes differ from their types' own; the check is the role in each place
    (corrected under Q10, 2026-12-04). And "The records"' table gave the inks makers: `INK_ROWS` has none (any maker of
    inscriptions takes any ink), so `forge.ink` has none.

Found by step 1 against this doc's own design ("The springs"; 2026-12-04, decided 2026-12-05):
18. The limits and the center space: "The springs" took `VRMC_springBone_limit` (cone, hinge) and a chain's center
    space, and step 1's Finished asked for their mutations, while step 1's brief left both out. The limits are built in
    step 1 (GM3-P47); the center space isn't, GM3-P40's carry doing its job.
19. "Frame splits of 1/30, 1/60, 1/144 s and uneven ones give identical states": with GM3-P41 and GM3-P42 they are
    identical on a still figure only; on a moving one the path drawn is the same within 3° (2.2° measured).
20. "No tail inside a collider or under the ground after a step": three-vrm's step, which GM3-P2 holds the engine to,
    leaves tails inside while a body drives a chain in (the rope 0.11 m under the ground in a fall, the tail 0.05 m, a
    skirt panel 0.012 m into a thigh, a hair lock 0.003 m into a collider). The last pass (GM3-P48) takes them out, but
    for the cases it can't clear, named in the test line.

Found by step 5 on the figures (2026-12-06 and 07, decided by the manager and the user the same days):
21. "Colliders: ... a head sphere, neck, chest and hips capsules ... About 80 chain joints a figure against about 15
    colliders": one capsule a trunk bone left the buttocks, the lower back and the shoulder blades 2–5 cm uncovered, and
    the seat came through the cape. A bone carries a list of colliders now (GM3-P62), the trunk and the thighs in bands
    from the mesh: 268 colliders on the fit woman, 382 on the lizardman woman. Their cost: "How it works", step 5.
22. "A ring of skirt panels" swinging freely: collisions move only joints (VRM's), so a leg pushing a one-piece skirt
    spread its chains apart and the cloth between them cut through the leg. Every garment chain is hinged (the user's
    Q31) and the skirt's top follows the body's skin (GM3-P63).
23. "A figure built afresh starts at rest and replays its first second" (GM3-P43): a replay met at a far pose threw a cape
    through the body; it starts from the body's rest and rises into the pose over its first 0.25 s (GM3-P61).
24. "Tails ... on the ground ... only when the figure goes down": on the ground in `death` a tail slides under the back
    toward the head, three-vrm's own behaviour (the design's "Tails").

## The boundary

| Milestone or time | GM3 takes | The later one keeps |
| --- | --- | --- |
| GM5 battle | All 96 kinds as records with labels and their sheet side (power, accuracy, crit chance and damage, armour, evasion, HP %, caps, the speed lock, the artifacts' totals); `naturalWeapon` as a rule; `armCharacter` | The battle side of every kind; weapon attacks; drops (artifacts 1 %, masterwork drops, Sparkling, the Shadow Crystal); the Titanfall golem; Treasure Seeker's battle silver; potions in battle; the figures' weapons in battle clips |
| GM6 towns | `formatPrice`, `salePrice`, `walletValue` for the details' prices and Treasure Seeker's luck; the Consumables and Ingredients tabs, empty | Stock, buying, selling; reforging (FE 1787–1873, `reforge.js`); consumables and ingredients as records; a potion's Use outside battle; Bloody Mary's and the Storm Reliquary's offers (`shopOffer`, `soldAt` kept as data in GM3) |
| GM7 magic | The casters as items (stats, parts, `spellEffectText`); the rune items (records, details, the Runes tab; GM3-P33) | Fitting and removing runes at the tower and their fees; the weapon and armour spell modifiers when casting (`app.js` 1244–1296) |
| GM8 classes | Class totals zero (`classWeaponBonus` reads them) | The classes' item bonuses; Relic Warden ×1.1; the key items as class requirements |
| GM9 bestiary | `armCharacter` and the placeholder templates, ported and held to Node | Enemy files naming templates; drop tables; enemies wearing gear; the humanoid enemy bodies' armour fits (GM3-3), in the new style |
| GM11 companions | The gear record per actor, so a companion's is the same | The companion sheet's gear; giving and taking; recruits' starting gear |
| GM15 Limitless | `wearable` and "Level N required", Limitless always off (GM3-P32) | The switch; gear above Level 100 taken off when it goes off; the sheet's wave; Exotic drops |
| GM16 dungeons | The kinds a mod or GM16 adds to | Task 14's three masterworks, its Exotic and the smithing materials |
| The first milestone that shows a new-style face | — | Pictures on materials, the painted face, its Blender reference, the face picture's size (GM3-P21) |
| The rework after the port | The six fit bodies and the armour fitted to them | Armour fitted to the reworked bodies and worn on the heroes' figures (Q1); the maker's colours on painted faces (E8, GM3-P21); new-style hair with its ring of light and the swatches' shadow tints (not decided); GM2's hair and outfits swinging |

## Method

GM3 has five kinds of work, each with its reference. Every check runs headless and silent, on scratch per-user folders,
never the player's real ones; Blender work runs only on the user's PC ("How each step is finished", items 1 and 2).
- **Rules against the old game** (GM2's oracle, `Tools/OldGameOracle/`): FE in Node (the tables, every id grammar and its
  refusals, the items built from ids, the curves, generation with scripted draws, `armCharacter`), the item rules inside
  `app.js` in the test client (power, hit, crit, armour, the equipment's defence, the artifact fold, the equip rules,
  `getItem`, the masterwork ramp, the labels and the screens' texts), and `shop-engine.js` and `combat-engine.js`'s
  helpers (GM3-P34), each a module of cases whose results are committed and reproduced byte for byte. Each GM3
  expectation of the old checks ("What exists") gets a port test with the same expectation, named after its entry. Draws
  through the randomness service in the old order; the tests hand it the draws and check how many it took. Numbers as the
  old game computes them (doubles, `floor`, `ceil`, JavaScript's `round` at the same points).
- **Screens against Chromium.** The inventory, the details, the catalogue and the doll's slots are new or changed (GM3-2's
  pictures, Q6, Q15): built from the old markup, classes and panels (GM1-8), shown to the user as captures in both
  themes first, then tested against Chromium rendering the port's own markup (GM1-P17, at 1 and 1.65, 12 levels /
  0.2 %), every picture's box masked (GM2-P12) and tested on its own; the texts against the old functions (GM3-P35).
- **3D against Blender** (`Docs/Renderer-3D.md`, "Method"; `Docs/Animation.md`, "Reference harness"): every part and
  design rendered alone and worn, by Blender and the engine from the same `.glb` (`ReferenceLimits.M6` for items,
  `DetailedFigure` for the fit bodies, or another limit only with the user's word); gear on sockets, the bow string and
  the item pictures against Blender's evaluation and render; every model regenerable from its script (GP-4), checked
  byte for byte on the PC.
- **The springs by their rules and three-vrm** (GP-11g, GM3-P2): no Blender comparison of motion; rule tests, three-vrm's
  trajectories, exact determinism across drivers, one skinning check on a simulated pose (GM3-P6).
- **What only the user's eye or ear can judge**, each approved before its tests: the samples and the picture round
  (step 4, done 2026-12-04); the swing of each kind of piece (GM3-P9); every model family in batches (GP-8: as many
  rounds as the user wants); the screens' captures (the compact slots among them, Q15); the item pictures' light and
  pose (GM3-P20); the five sounds by ear (Q13). Measured before the user sees a clip or a model (the manager's rule):
  grips in reach, the tails' and the locks' distances into colliders and the ground, no frame-to-frame jump past a
  bound.

## Design

The design the steps work from, decided (GM3-1–GM3-7, Q1–Q16, the picture round O1–O3, the manager's GM3-P decisions),
each choice naming its question or decision.

### The records (Q9, Q10; GM3-P26, GM3-P28)

13 kinds and 310 entries, all written from the old game by a converter in the game's tests as the races are
(`STATVENTURE_FORGE_DATA=write`, and the items' likewise), from a new oracle module (`forge-tables`) and the two JSON
files, committed under `Assets/Data/` and packed into `data.pak` by `make-data-pack.sh`. Ids are the old ones; every
field's `[Help]` names the old field.

| Kind | Entries | From | Fields |
| --- | --- | --- | --- |
| `forge.maker` | 11, `data/forge/makers/<id>` | `MAKERS`, `ARMOR_MAKERS`, `CASTER_MAKERS`, `MATCHING_BONUS` | code (2 letters), name, byName, motto, flavor; weapon roles and bonus, the matching bonus; armour categories, flavor and bonus; caster parts, effects, `fromMainPart`; restricted, lootOnly, price % |
| `forge.material` | 50, `data/forge/materials/<id>` | `MATERIAL_ROWS`, `ARMOR_MATERIAL_LIST`, `CASTER_HANDLE_ROWS` | code (3), name, rarity, natural; a weapon side (roles, makers, bonus), an armour side (kind, bonus, onlyOutlaw, noOutlaw), a handle side (makers, effects) |
| `forge.shape` | 26 | `SHAPES` | name, role |
| `forge.armor-part` | 9 | `ARMOR_PARTS` | name, material kinds |
| `forge.weapon` | 23 | `WEAPONS`, `CRIT` | name, ranged, handed, power at Levels 1 and 100, primary and secondary stats with their ratios, shapes, crit base and damage, onlyMaker, unarmedBonuses, twoHandedPrimaryBonus, caster (jewel or gem), kindName, itemType |
| `forge.armor` | 12 | `ARMORS` | name, category, armour at Levels 1 and 100, scaling, evasion %, roles |
| `forge.stone` | 12 | `STONE_ROWS` | code, name, element, makers |
| `forge.ink` | 12 | `INK_ROWS` | code, name, element, effects (no makers: "Where the plan was wrong" 17) |
| `forge.rune` | 24 | `RUNES`, `ARMOR_RUNE_EFFECTS`, `ARMOR_RUNE_RESIST` | code (3), name, rarity, group, weapon effect, armour effect |
| `forge.masterwork` | 37, `data/forge/masterworks/<key>` | `MASTERWORKS` | name, type, shapes, mainMaker, effects (`effect`; step 8's, GM3-P44), story, element, resist, soldAt, shopOffer, armorBonusPercent, attacksAs, fixedRunes, totalsBonus, exotic, fixedSlots, perRuneBonus |
| `forge.natural-weapon` | 4 | `NATURAL_WEAPONS` | name, primary, secondary, crit, fixed level, masterwork, description |
| `item.artifact` | 85, `data/items/artifacts/<id>` | `artifacts.json` | name, rarity, price, price ramp, description (a template for masterworks), effects with their ramps and decimals, shopAvailable, automaticDrop, catalogueAvailable, playerSellable, droppable, shopOffer (`item.shop-offer`), order (GM3-P56) |
| `item.key-item` | 5, `data/items/key-items/<id>` | `key-items.json` | name, rarity, description, price, catalogueAvailable, playerSellable, droppable, automaticDrop, order (GM3-P56) |

- **Left out:** `placeholderArt`, `color` and `look` (shape and glyph): the models replace them; the art side keeps the
  artifacts' shape names as the brief of each model.
- **Two helper records,** not kinds: `forge.bonus` (one field per bonus key: `finalPct`, `hit`, `crit`, `pierce`,
  `element`, `spellCost`, `pricePct`, `primaryPct`, `secondaryPct`, `basePowerPct`; armour's `armorPct`, `evasion`,
  `resist`, `resistAll`, `hpPct`, `thorns`, `lifesteal`, `critDefense`, `totalArmorPct`), which the totals add (FE
  `totals` 491–516, `armorTotals` 989–1064) and which are not effects; `forge.caster-effect` (`{stat: cost|power,
  amount, element, categories, excludeElement}`), which `casterEffects` turns into `spell-cost-percent` and
  `spell-power-percent` effects with categories.
- **The constants stay code** (Q9): `RARITIES`, `RARITY_PRICE`, `ODDS_POINTS`, `TIER_ANCHORS`, the slot levels and
  chances, `RUNE_PRICE`, `RUNE_FIT_SHARE`, `RUNE_REMOVAL_MULTIPLIER`, `ELEMENT_SHARE`, the name prefixes,
  `ARMOR_CATEGORY_PRICE`, `MASTERWORK_MYTHILIUM_CHANCE`, the natural weapons' curves, the masterwork artifacts' base
  level 80 and cap 200.
- **The `effect` union v2** (GM3-P28, GM3-P55): 103 new subtypes (`effect.<kind>`) with the fields the old code reads
  for each (`ARTIFACT_EFFECT_FIELDS` 265–274 and the masterworks'), 126 in all; existing subtypes grow fields where items
  use them (`spell-cost-percent` gains `MaxTier`, `MinTier`, `SummonOnly`, `Categories`, `ExcludeElement`;
  `spell-power-percent` `MaxTier`, `Categories`, `ExcludeElement`, GM3-P56; `incoming-spell-damage-percent` keeps v1,
  whose element it already has), each to its own v2; an artifact effect carries a weapon type
  (melee, ranged, bow, magic-wand, spell-staff) where the old loader allows it (3484–3488); the ramp is the artifact's (a
  list of effect index, field, values at Levels 1 and 80, decimals 1 or 2), allowed only on masterwork artifacts
  (3509–3519).
- **The checks** (G4): for artifacts what `parseItemFile` (3337–3537) refused (ids starting `artifact-`, no duplicates, a
  name, one of the seven rarities, a description, a whole price of 0 or more, a known effect kind, a stat among the
  eight, weapon types only on weapon effects, elements only where allowed, the per-kind fields: percentages 0–100, turns
  and counts 1–20, ramps and `priceRamp` only on masterworks); for key items `combat.js` 6358–6364's; for the forge's
  tables, which had no loader, only what the ids and rules need (Q10).
- **Versions:** `effect` v1 → v2 and each grown subtype to its v2, with their `Upgrade()`s and fixtures
  (`LibraryRecordLayoutTests`); the new kinds start at v1.

### `ForgeRules` and `ItemRules`, held to the oracle (GM3-P29, GM3-P34, GM3-P35)

In `Statventure.Game.Data` (`Forge/`, `Items/`), plain functions of the records and a draw source, as `ActorRules` is.
- **`ForgeRules`**, FE without reforge, the legacy items and the tower's id edits: `levelCurve`, `rarityOdds`,
  `tierOdds`, `rollSlots`, `rollArmorSlots`; `partOptions` and `pickPart` (the rarity fallback, the main maker weighted
  1.5); `generate`, `generateArmor`, `generateCaster`, `generateMasterwork`; `encode` and `decode` for every grammar;
  `totals`, `armorTotals`, `stats`, `price` and the casters' price; the names, descriptions and texts (`statPrefix`,
  `name`, `description`, `effectText`, `runeText`, `armorRuneText`, `spellEffectText`, `describePart`,
  `matchingBonusText`); `buildItem`, `buildArmorItem`, `buildRuneItem`, the masterwork and placeholder templates,
  `naturalWeapon`; `armCharacter`. The old `item()` cache of 4,000 entries is a cost choice, not a rule, and isn't kept.
- **`ItemRules`**, the old item functions with the sheet's values as inputs: `getItem`'s families in the old order
  (catalogue entries, levelled masterwork artifacts, forged ids, rune ids, templates; an id that resolves to nothing is
  the old `unavailableItem`, Q11); `masterworkArtifactAt`; `calculateItemPower`, `calculateWeaponHitChance`,
  `weaponCritRating` with `critChanceFromRating` and `criticalMultiplier`, `forgedArmorValue`,
  `calculateEquipmentDefense`, `equippedDefenseCap`, the worn armour's HP %, `wieldsTurnAndSpeedLock`; the artifact fold
  (`ArtifactSheetTotals` grows the fold's other fields, with the weapon and spell modifiers by type and element and the
  luck per platinum from the purse); `itemEquipSlots`, `candidateEquipment`, `requiredEquipmentCounts`, `canEquipItem`,
  equip and unequip with their five messages (4094–4102, 4112, 4131); the labels (`itemTypeLabel`, `itemKindLabel`,
  `itemCategoryLabel`, `itemRarityLabel`, `artifactEffectLabel`, `forgedItemStats`, `forgedArmorStats`,
  `equipmentItemStats`, `forgedAvailability`). `SheetContext.Artifacts` and `.Equipment` are then built from the hero's
  gear. (Step 8 made `masterworkArtifactAt`, the artifact fold with the modifiers and `artifactEffectLabel` as
  `Items/MasterworkArtifacts.cs`, `Items/ArtifactFold.cs` and `Effects/EffectLabels.cs`, with the loaders' cleaning in
  `Items/ArtifactLoading.cs` and `KeyItemLoading.cs`: `ItemRules` calls them.)
- **The oracle's new modules**, eleven (about 10 MB committed, files of at most about 3 MB; `artifact-rules` step 8's,
  GM3-P56):

| Module | Where | Covers | Size, estimated |
| --- | --- | --- | --- |
| `forge-tables` | Node | every table and constant: the converter's source and the check that the records equal the old tables | ~0.3 MB |
| `forge-ids` | Node | every grammar round-tripped; the refusals (unknown codes, a wrong slot count, `s4` off Cherubim, Exium off an Exotic weapon, runes beyond the slots, Levels 0 and 201, the caster and armour forms, templates, `-lv` artifacts) | ~0.3 MB |
| `forge-items-weapons` | Node | the built item (the fields the port reads) for each (maker, material) option once per type and slot (4,210), every one-maker combination, each rune on each type, slots 0–3 | ~2.5 MB |
| `forge-items-armour` | Node | the same for armour (at most 5,121), every armour rune, slots 0–2 | ~2.5 MB |
| `forge-items-casters` | Node | each stone × tier × maker, handle × maker and ink × maker once per type; the caster masterworks | ~0.3 MB |
| `forge-items-masterworks` | Node | the 37 at Levels 1, 50, 100, 150 and 200, with their fixed runes; Cherubim's per-rune bonus with 0–4 runes; Exium's parts | ~0.4 MB |
| `forge-curves` | Node | one fixed id per type (35) at every level 1–200 (power, scaling, price); the natural weapons at 1–200 | ~0.8 MB |
| `forge-generate` | Node | the four generators and `armCharacter` with scripted draws, over the types, Levels 1, 20, 40, 60, 85, 100, 150 and 200, both sources | ~0.6 MB |
| `item-helpers` | Node | GM3-P34's five helpers over their edges | small |
| `artifact-rules` (step 8, GM3-P56) | test client | the catalogue as the old loaders made it (85 artifacts, 5 key items); `artifactEffectLabel` over the 85's and the 37 masterworks' effects and 1,519 crafted effects (every kind, each field varied, the forge's branch); `masterworkArtifactAt` 1–200 for the 5 with the levelled ids read and made; the fold (each artifact alone and in pairs, crafted wears of every summed kind, Treasure Seeker's purse, the Relic Warden); `artifactWeaponModifier` and `artifactSpellModifier`; `parseItemFile`'s 127 and `loadConsumables`' 17 refusal cases | 0.99 MB, measured |
| `item-rules` | test client | power, hit, crit chance and damage, armour and the equipment's defence over sample sheets; the equip rules (slots, counts, two-handed, the Hobbit, Limitless off); `getItem` per family; the labels step 8's module doesn't measure; the stat rows' labels, values and titles; the details' and the rows' texts and messages (not again what `artifact-rules` measures: the fold, the masterwork artifacts, the effects' labels) | ~2–3 MB, under the 10 MiB hook |

### The ids (GM3-P27)

The old grammars unchanged ("What exists"), encoded and decoded by `ForgeRules` and held to `forge-ids`. The save, later
milestones' data and the oracle's cases name items by these strings. The grammar fixes the codes' lengths, hence Q10's
checks: a mod's maker needs a 2-letter code no other maker has.

### The gear, the equip rules and the paper doll (Q11, Q15; GM3-P30–GM3-P32)

- **`actor.gear` v1** (`[NotAPackKind]`), a field of `actor.sheet` v2: `Items` (the old `inventory`, ids in order,
  repeated for quantity), `Equipment` (`PrimaryHand`, `OffHand`, `Armor`, `Artifact1`, `Artifact2`, each an id or none;
  a two-handed weapon's id in both hands), `Favourites` (ids; one star marks every copy). `ActorSheet.V1.Upgrade()` gives
  empty gear (the field unset); `save.game` stays at v2 (GM3-P30 as amended 2026-12-11); fixtures for the layout guard.
- **On open** (GM3-P31): a slot the race can't wear emptied silently; the checks refuse an equipped id not carried in
  enough copies and an off hand holding a two-handed weapon the primary hand doesn't; unknown ids stay (Q11).
- **The equip rules** are the old ones (4036–4133) with their messages in the status line: a weapon in the primary hand,
  or the off hand if one-handed; armour in the armour slot, a shield in the off hand; an artifact in either artifact
  slot; the race restriction hides the buttons; a two-handed weapon takes both hands, and equipping in the primary hand
  frees an off hand of a two-handed weapon; the copies counted; two copies of one artifact worn only if both are owned;
  `wearable` with Limitless off (no gear above Level 100, GM3-P32).
- **The paper doll** (Q15, Q6): the five slots lose `equipment-slot-future`. A filled slot shows the item's small still
  picture, its name, its rarity tag, three key numbers (a weapon's Power, Accuracy and Crit chance; armour's Armor,
  Evasion and Level; an artifact's description) and "Remove"; the rest (the maker's logo, every stat, parts and runes)
  in the old tooltip beside the slot (4407–4428). An empty slot shows "Empty · Choose item", which opens the inventory
  filtered to it (`openInventory(slot)`); the off hand under a two-handed weapon "Occupied by two-handed weapon".
- **The figure** (Q1, Q2): rebuilt through `FigureGear` on each change, wearing the weapons and the shield on their
  sockets (both hands for a two-handed weapon; `socket.shield.L` for a shield), scaled by the race's size in the hand;
  armour isn't worn on the figure until the bodies' rework, and the plain outfit stays; artifacts aren't worn visibly.
  Stand-in models until the art.

### The screens (Q5–Q7, Q11, Q15; GM3-P35, GM3-P36, GM3-P38)

From the old markup and classes (GM1-8), shown as captures in both themes first, then held to Chromium on the port's
markup (GM1-P17) with every picture's box masked (GM2-P12).
- **The inventory** (`index.html` 394–436): the header ("FIELD INVENTORY", "Your *inventory*", "N items" with copies
  counted, ×); no source line (GM3-P38, "What the port never does"); "OWNED ITEMS", "Your *belongings*", the "+" in Dev
  Mode (`data-dev-only`), the seven filters (All, Weapons, Armor, Artifacts, Consumables, Ingredients, Runes; Consumables
  and Ingredients filled since GM6 step A2). The rows (4268–4276) in pack order: a square still picture (about 64 px, Q6), the
  name, ×quantity, the rarity tag, the category, the kind, "· Lv N" on forged pieces, "Level N required" (GM3-P32);
  ★/☆; the equip buttons, disabled when the rule says no. The status line, empty at first (Q91), and the empty states
  (4262–4265: "No items owned yet. Use + to add one from the catalogue." in Dev Mode; "…Visit a Blacksmith or General
  Store…" otherwise), as wide as the old's (Q92).
- **The details pane**, following hover and focus (4280–4281): forged pieces (4440–4454: the eyebrow with type and
  level, the maker with logo and motto, the large live picture, badges, availability or price and sell price, the stat
  list, the parts with their logos, the runes, empty or fixed); artifacts with a masterwork's level (4520–4536); key
  items (4509–4516), rune items (4540–4550), unavailable items (4517–4519, Q11's text). The picture in the old box (a
  weapon lying 420 × 112, upright 150 tall, armour 156 tall, artifacts, runes and key items 220 × 128, a key item's
  after its badges, Q90) on the dark ground with the rarity's radial glow; an armour piece on the plain mannequin of
  the hero's sex and build (Q8); turning slowly (Q7).
- **The Exotic wave** (the tag's moving colour, the row's glow; `styles.css` 3726–3749): drawn by the engine; the
  fixtures freeze it, as the capture script's `animation: none` does.
- **The Dev catalogue** (`index.html` 438–462): "ITEM CATALOGUE", "Add an *item*", the intro "Choose from every item in
  the game." (GM3-P38), the search and five filters; "Forge: <type>" for the 23 weapon types and (Q5) the 12 armour types
  first, then the 37 masterworks and Exotics, all at the hero's level, then the catalogue's items (artifacts, key items,
  the 24 runes) with their price or "Not sold by shops", each with Add and a square picture (about 44 px, Q6). Forging is
  the generator with `source: "loot"` and a 0.3 rune fill at the hero's level; Add puts the item in the pack, shows its
  details and says so in the status line.
- **The sheet:** the slots as above and the rail's Inventory tool enabled (Q34's rule).
- **The pictures through `IItemViews`** (GM3-P36): `NoItemViews` (the dark box) until the real views (step 20).
- **As built** by step 15 (the inventory and the details; "How it works", step 15).
- **Fixtures (a first list):** the inventory empty with Dev Mode off and on; one of each family (a forged weapon, a
  caster, armour, a shield, a masterwork, an Exotic, an artifact, a masterwork artifact, a key item, a rune, an
  unavailable item); each filter; slot-filtered; each family's details; a long name; the catalogue plain, searched and
  per filter; the sheet with all five slots filled, with a two-handed weapon, with the tooltip open, and the narrow doll;
  both themes, at 1 and 1.65.

### Getting items in GM3 (Q5)

Without shops (GM6), battles (GM5) or the tower (GM7), the only source is Dev Mode's catalogue, as in the old game, now
with everything GM3 makes so each can be tried and approved on the figure and in the details. In normal play the pack
stays empty in GM3, the old text sending the player to the shops GM6 brings.

### Sounds (Q13)

Five new patches, approved by ear, named in `SoundNames` (names the step's): a weapon equipped, armour put on (one for
every category), an artifact worn, an item taken off, a piece forged in Dev Mode; one per action through
`parts.Ui.Sound` (GM2-P17's form). The star plays GM1's `ui-toggle`, a refusal `ui-refused`, the windows `ui-open` and
`ui-close`. Made by step 17 (the user's picks Q151–Q155): `weapon-equipped`, `armor-equipped`, `artifact-equipped`,
`item-unequipped`, `item-forged` ("How it works", step 17).

### The editor

The new kinds with `[Kind(name, folder)]` and `[Help]`; `[References]` for makers, materials, shapes, weapon and armour
types, runes, masterworks and race ids in effects (`damage-percent-vs-race`, `incoming-race-damage-percent`);
`[Choices]` for rarities, elements, stats, armour categories, part roles and weapon types in effects. Enemy ids
(Titanfall's `steelguard-golem-level-35`) and class ids stay strings until GM9 and GM8 make those kinds. The `effect`
union's list shows 112 subtypes; a grouping by source (race, item, both) is the editor's own design, the manager's, asked
only if it changes what a modder sees. `data/springs/` presets are records the editor lists. No item preview in GM3 (the
editor's views of the game's kinds are GM18-2's).

### End to end

After GM2's hero flow (`Tools/Packaging/end_to_end.py`): Dev Mode on, the Inventory opened
(`--do click=#inventory-open-button`) and "+"; a longsword forged (`click=[data-forge-type=longsword]`, the log's
"<name> forged and added to your inventory"); equipped with its "Primary" button ("… equipped in Primary hand"); the
sheet captured and the slot judged by the approved look's colours; the character continued and the sword still worn;
an armour piece forged and its slot filled. `check-packages.sh` gains the new `data.pak` entries and the models' packs.

### The springs (GP-11g–GP-11i, GM2's Q85; Q3, Q16; GM3-P2–GM3-P10, GM3-P39–GM3-P43, GM3-P47, GM3-P48)

How they are built and what was measured: `Docs/Animation.md`, "Spring bones".
- **The algorithm** (GM3-P2): `VRMC_springBone` 1.0 with `VRMC_springBone_limit` and `VRMC_springBone_extended_collider`
  1.0. Per joint from root to tip: inertia `(currentTail − prevTail) · (1 − drag)`; stiffness `dt · (parent world
  rotation · initial local rotation · bone axis) · stiffness`; external `dt · gravity direction · gravity power`; the
  next tail their sum with the current tail, put back at the bone's length from its head (taken once, at rest, in the
  world: GM3-P39) and within its limit; pushed out of each sphere and capsule collider (radius plus the joint's hit
  radius) and the length and the limit kept again; then the engine's last pass (GM3-P48) turns a tail still inside out
  by the smallest turn of its bone; the bone turned from its rest axis onto the new tail. A figure moved or turned
  faster than the chains swing with carries them (GM3-P40), so a figure set down elsewhere doesn't fling them.
  **Taken:** the joints' parameters (stiffness, gravity power and direction, drag, hit radius), sphere and capsule
  colliders in collider groups the chains name, the limits' cone and hinge (GM3-P47), the extended collider's plane (the
  ground), root-to-tip order. **Not taken:** the frame-rate-dependent update (three-vrm and UniVRM step once a rendered
  frame), VRM's 7 cm virtual tail (the bone's own tail from Blender instead), the VRM JSON extension as a file format,
  inside colliders, the spherical limit (it needs trigonometry in the step, GM3-P3), the center space (GM3-P40's carry
  does its job, GM3-P47).
- **Where it runs:** in `Actor.Refresh`, after the clips' pose and the contacts and before skinning: the skeleton's world
  matrices with the actor's placement (so a lunge swings the hair), the chains stepped, each chain joint's local rotation
  written back into the pose. Garment-borne chains run the same way after the wearer's bones (their root's parent a
  wearer bone by name, through `Garment`'s seam); an item's chains (a tassel, a banner) in its own skeleton after the
  socket (item work: not built by step 1). The springs never move a bone a clip or the contacts move.
- **The clock** (GM3-P3, GM3-P5, GM3-P41–GM3-P43): a fixed 1/60 s step with the time carried between frames, at most 6
  steps a frame (a longer gap drops the rest); the body taken between the frame before and this one at each step's time;
  the turns drawn the last two steps' blended by the time left over; on the CPU in double precision, chains in data
  order, only +, −, ×, ÷ and √ in the step (a from-to rotation needs no trigonometry; a limit's cosine taken once at
  load by the four operations). A held animator still steps the springs so they settle; a paused or hidden live view
  doesn't advance, so they freeze with it; settled springs stop causing redraws (every tail moving under 1e-6 m a step).
  After a jump (a sequence's restart, a cutscene sought in the editor) the last second is replayed at the fixed step; a
  figure built afresh starts at rest and replays its first second, and a chain met mid-scene replays its last second
  (GM3-P43).
- **Where chains and parameters live** (GM3-P4, GM3-P8): the chains' joints and the colliders are geometry, made by the
  Blender scripts and carried in the model (a chain's root names its preset and collider groups; a collider bone its
  shape and radius; bone custom properties to joint extras); `ModelNode` v3 holds them and `GltfImport.ExtrasOf` reads
  them (a joint's limit its shape and turn). The parameters are named presets, data records at `data/springs/<name>`
  (`hair-long`, `skirt-pleated`, `tail-lizard`, `bust` …; a limit's angle among them). Each hanging piece brings its
  chain, its root parented to a body bone by name (`head`, `hips`, `chest`); the body keeps only `bust.L` and `bust.R`;
  chain joints are left out of clip binding.
- **Colliders** (Q16): per body, generated by its builder from its own mesh (each capsule fitted to its bone's vertices):
  a head sphere, neck, chest and hips capsules, upper arms, forearms, thighs and shins, hands as spheres; the ground a
  plane at the figure's ground (y 0 after `Actor.Placement`) for tails, long hair and capes. Each chain names the groups
  it collides with (hair: head, neck, chest, upper arms; skirts: hips, thighs; tails: thighs, ground). No shields or held
  items. About 80 chain joints a figure against about 15 colliders: an estimate under 0.1 ms of CPU a frame per figure,
  under 1 ms for a stage's 16. Measured by step 1 on its test figure (34 chain bones against colliders on the head,
  chest, hips, thighs and shins; `Docs/Animation.md`, "Spring bones", "The cost"): 0.53–0.83 µs a chain bone in a
  Release build, so 42–66 µs for 80 joints and 0.7–1.1 ms for 16 figures; about 0.33 ms a figure in the Debug build the
  tests run.
- **The bust** (GP-11h): one joint a side, high stiffness, low drag, a cone limit of about 6–8°, no colliders; female
  bodies only.
- **Tails** (Q3, GM2's Q85): stiff enough to keep their approved shape and swing around it; on the ground, by the plane
  collider, only when the figure goes down. GM2's 72 tail models (12 kinds × 6 bodies, `parts/tail/*`) get chains and are
  rebuilt, the lizardman's and the Half-Beast's packs with them. Vertices weighted to chain joints leave
  `Actor.GroundOf`, `ModelData.LowestAtRest` and the contact shapes (GM3-P7), so `death` no longer lifts the figure.
  *On the ground in death, the tail slides under the back* (step 5's finding; the manager's option (a), 2026-12-07:
  three-vrm's own behaviour, GM3-P2, the solver stays): each joint's stiffness pulls its tail toward its rest
  direction, which turns with the hips; leant back far enough, that direction points into the ground, the ground keeps
  the tail from it, and the tail slides along the ground until it lies along the direction's projection on it. With
  the hips leant 45° or more that projection points forward, so the tail's place behind the figure is an unstable
  balance: a test tail (stiffness 2.5, gravity 0.3, drag 0.25, hit 3 cm) on hips leant 60° back and 0.5 m down held
  behind for 15 s in an exactly symmetric scene; the hips turned 1e-6 about the up axis sent it under the body, between
  the legs, to the front within about a second (0.81 m, at most 140 mm a step), and a replay's rounding starts the same
  later; leant 30° it stays behind, swung 0.28 m aside. Held to three-vrm (the reference harness's pinned copy) in 14
  held scenes of 900–1800 steps (rises of 0.25–2 s, leans of 30–60°, sideways nudges of 0–0.01): the engine without
  its last pass (GM3-P48) within 8e-15 m of it in every one, with the pass a few millimetres apart at the end, so
  neither the hit radius nor the constraints' order is the cause. Of the clips only `death` lays a tailed figure down
  far (the hips to 87°, on the back; the others turn them at most 13.5°): every tail ends on the ground under the back,
  pointing toward the head, hidden from the films' view; the tails' approval has a top view and a view from beside the
  shoulders of each kind at death's end so the user judges it by picture. The alternative put to the user: a limp
  preset (gravity at least the stiffness, as the hair's) while a lying clip plays, an engine change outside the solver.
  No preset cures it (gravity adds no sideways pull and less stiffness only slows the slide); a solver change (ground
  friction, the target held above the ground) would leave three-vrm.
- **The old-style models meanwhile:** GM2's hair stays bound to the head and its outfits skinned as approved until the
  rework; the tails are the exception (GM2's Q85).
- **Tests** (GM3-P2, GM3-P6, GM3-P10), each shown able to fail: test chains built by `make_models.py` (a pendulum, a
  ring of skirt panels, a tail over a ground, a hair chain around a head sphere); the length kept exactly every step;
  gravity alone hangs a chain straight down; stiffness 1 and gravity 0 keep it at rest; no tail inside a collider or
  under the ground after a step (distance ≥ radius − 1e-9) with the last pass, but for the cases it can't clear, each
  measured: a head deeper inside than the bone is long (a head 0.3 m under the ground on a bone of 0.2 m: 0.12 m left),
  colliders that leave no free direction (a skirt panel between two thighs: 0.0398 m, three-vrm's own depth), a limit
  holding the bone inside (a 10° cone into a ball: 0.0366 m) and a narrow corner of two colliders that 16 rounds don't
  close on (the test tail on the ground against a shin: 7.4e-6 m); a chain at rest on the ground on its surface; with no
  tail inside the pass changes no bit; limits never exceeded; drag above 0 loses energy; frame splits of 1/30, 1/60,
  1/144 s and uneven ones give identical states on a still figure, and on a moving one the same drawn path within 3°
  (2.2° measured); the seek replay equals continuous playback; a paused view's state unchanged; a long gap capped;
  three-vrm run in Node (the build cache's) on the test scenes, one call per fixed step, its tails per step committed as
  JSON and the engine held to them within 1e-9 m; a recorded trajectory equal on the GPU, on lavapipe and on Windows;
  the swung skinning against Blender once (the engine's pose at a chosen time rendered by Blender), every other figure
  comparison with the springs off. Mutations: the length constraint dropped, a collider skipped, the frame's delta used
  for the step, gravity's sign, drag ignored, the cone and the hinge, the carry, the seek replay, the ground plane, the
  contacts' exclusion, the step cap; the last pass dropped, its length not kept, its straight-on rule, a collider it
  skips, its rounds.
- **What the user sees** (GM3-P9): engine videos on a floor (`Tools/Scripts/play-figure.sh --dump` with a floor scene,
  headless, in a cage), side and three-quarter: the fit woman (long hair, bust), a skirted and caped test outfit through
  the 34 clips, the lizardman's tail through `idle`, `advance`, `swing`, `hurt`, `death`; each kind of piece in three
  variants side by side, lighter to heavier, one picked, then corrections by word. Measured before: every tail point's
  distance into colliders and the ground per frame, every chain's largest angle, no frame-to-frame jump past a bound.

### The items' model families (GM3-1, GM3-4–GM3-7; Q1, Q2, Q4, Q14; GM3-P11–GM3-P13, GM3-P18)

- **A weapon is a composite item:** the main part's model carries named join points (empties exported as nodes:
  `join.guard`, `join.handle`, `join.pommel`, the rune slots `rune.1..4`) where the engine places the guard and third
  part models. Each part a rigid model shared by every type of its family, one design per part shape and maker, in the
  variant of the item's rarity (O3, "The ladder" below); a type's length by its own handle and blade shapes, never by
  stretching (GM3-1's close-up detail doesn't survive it). The old rule of which part's maker shapes what (the head by
  the main part's maker, the haft by the third's, the butt cap by the guard's) is kept. `ActorItem` takes a list of part
  models joined at points.
- **Materials are tones, never models** (GM3-P11, GM3-P14, GM3-P18; O3): each part model's materials are role slots
  (`main`, `main.trim`, `wrap`, `gem` …) filled from the part's own material: its lit, shadow, shine and glow tones; a
  part's material gives only its colours, never its shape (O3); flat two tones, a pattern (grain, frost, scales …) only
  as modelled detail where a material's identity needs it. Each item and each armour garment draws with its own
  palette, so a sword and armour of different metals sit on one figure.
- **Armour:** one garment design per type and main maker (the old rule: the maker shapes the piece, FA 610–626, 756),
  the lining and fittings role slots coloured by their materials; fitted by script to the six fit bodies (Q1), so a
  rebuild runs the fit again (as GM2's chain shirt, `gear.py`, `outfit.py`); the helmets with heavy armour by the main
  maker, hiding the hair as the old plate's do; capes on Godforged only. Shields are rigid items.
- **Casters:** handles by maker in two sizes, stone settings by maker, the stone's cut in three tier sizes, the
  inscriptions in six hands, glowing; no runes.
- **Bows** (GM3-P13): the string a thin skinned mesh with three bones (two tips fixed to the limbs, a nock bone) whose
  nock follows the drawing hand's socket in `hold-bow` and in `bow` until the marker `shoot`, then straight between the
  tips; an arrow model on the nock until `shoot`. An item bone constrained to a wearer socket by state; Blender's
  reference a Copy Location constraint.
- **Runes** (Q4): each fitted rune's glyph, a modelled glyph from the old SVG path (no pictures on materials in GM3,
  GM3-P21), glowing in its element's colour on its slot (`rune.<n>`) by emission; on armour and shields likewise.
- **Glow:** runes, the caster's stones and inks and glowing materials by emission (`Docs/Renderer-3D.md`, "Glow").
- **The race's size** (Q2): one model, scaled at the socket by the race's size in the hand (a scale on `ActorItem`).
- **Grips** (GM3-P12): an item's origin is its grip and its axes the socket's (`rig.py` 30: `socket.hand.L/R`,
  `socket.hip.L/R`, `socket.shield.L`, `socket.back`, `socket.head`); a two-handed item's second grip lies where the clips
  put the off hand, measured per item and clip ("grips out of reach"); IK only if that fails. The stand-ins GM2's clips
  were shown with (a dagger, a staff, a greatsword, a bow, a crossbow, a flask in the left hand, an off-hand dagger) are
  GM3's to make.
- **The ladder** (GM3-6, GM3-7; O3): every rarity in the anime style; common and uncommon plain and grounded; rare and
  above more fantastic; the maker's silhouette kept; masterworks and Exotics each their own design (GM3-5), the Exotic's
  wave in the UI. Built as O3's answers say: one shape per part and maker, each rarity adding finish and pieces
  (uncommon trim, rare the maker's motif and a stone, epic a larger motif and faint glow, legendary glowing parts), the
  maker recognisable at every rarity, about 1.5 times the triangles; every part shaped by the item's rarity and coloured
  by its own material (a legendary blade with an iron guard has the legendary guard, in iron), one look per item.
- **Artifacts:** the 49 shapes as models in the old four rarity styles' structure (metal, gem cut, side stones, halo),
  drawn in the anime look; 5 masterwork artifacts their own (Second Wind a glass lung with wind, Wraithguard a pale
  gauntlet trailing mist, Arrowtip Rain a quiver with falling arrowheads, Titanfall a cracked stone fist, Treasure Seeker
  a gilded compass over coins). Key items: 5 designs of their own (no old art). Natural weapons: claws, glowing claws,
  ram horns; the Sunhorn Antlers designed new (no old visual).
- **The masterworks** (GM3-5): each its own design from its name, effect, maker and the old hints, a few at a time; the
  Transformer the round copper shield (GM3-4); Doctor's Orders the forged robe in white; Winged Hussar's wings its
  defining feature; Seventh Cycle's rings and cape designed though the old game never drew them.
- **Logos** (Q14): the 11 old SVG marks in the windows; on a modelled kite or tower shield's face the maker's mark is
  modelled.
- **Checking an item on a figure:** each new item on each fit body standing, walking and swinging (`clip-video` for rigid
  items; for garments a Blender measure of body vertices outside the garment's inner surface per frame, the largest
  penetration per clip), rendered on a floor, then approved; weapons and shields also in GM2 heroes' hands on the
  smallest and largest bodies (the hobbit's, the Goliath's; Q2); the Blender references hold each part and design alone
  and worn (`ReferenceLimits.M6`, the gear scenes).

### The item pictures (GM3-2; Q6–Q8; GM3-P19, GM3-P20)

- **How:** one shared `Renderer3D` and target draws each item once into a still picture, kept while its list shows (a
  cache keyed by item and look, bounded); the rows (about 64 px), the catalogue's rows (about 44 px) and the doll's slots
  take stills; the details' picture is one live view turning slowly (rocking about the front: the user's Q140). A still
  is the live view's picture at the same pose, pixel for pixel (a test holds them equal). About 45–100 KB a still at
  1.65; 40 rows 2–4 MB.
- **When:** pictures only for rows in view (Q12): the first frame shows the visible rows' pictures, or their dark boxes
  for a frame or two; a row scrolled into view shows its picture within two frames, under a per-frame budget; a reused
  row never shows another item's picture; a still costs nothing a frame once drawn; a row out of view holds no live
  view. How many at once (the rules survey's measure of the old dialog): about 5 rows at 1440 × 950, 10 at 2560 × 1440,
  20 at 3840 × 2160; the catalogue 11–25; one large view; the sheet's figure paused under the inventory (GM2-P16).
- **What a picture shows:** a forged or masterwork piece from its spec (type, level, rarity; its three parts, each with
  its shape or role, maker and material, a stone's tier; its runes with their elements for the glow; a masterwork's key;
  `attacksAs`; the element); an artifact by its id and rarity; a key item or rune by its id; a natural weapon by its kind.
  An armour piece's large picture worn by the plain mannequin of the hero's sex and build (Q8: the fit body in one
  neutral tone, no face or hair), its small pictures the piece alone as fitted to that body. A light of its own and a
  fixed pose per kind (blades diagonal, armour from the front …), the same for every item (GM3-P20), on the old box's
  dark ground with the rarity's radial glow (the view over the CSS ground or the glow drawn in 3D: the step's, shown at
  the screens' approval).
- **Tests:** a still equal to its live view; the memory bounded and given back; the frame budget; every box masked in
  the screens' fixtures and each picture held to Blender on its own; the views' memory and frame cost measured on the GPU
  and on lavapipe (GM2-P16's rule).

### The fit bodies in the repo (GP-11a–GP-11j; Q8, Q17, Q20; GM3-P22, GM3-P24, GM3-P25, GM3-P46, GM3-P49, GM3-P50)

A new Blender script family, `Tools/Models/anime/`, from the manager's builders (read only): the six bodies as
mannequins (the fit body in one neutral tone, a palette colour, the warm light grey of GM3-P46, no face or hair,
`bust.L` and `bust.R` on the women; GM3-P8), the fit
woman's long hair as a part of its own with its 26 bones for chains; exported to `.glb` with palette slots, double-sided
(GM3-P49), built byte for byte twice (GP-4), its manifest, a `make-humanoid.sh`-style build and check. The chains' and
each body's colliders' extras are step 5's (GM3-P50), and so are the hands modelled closed round a grip and weighted to
the hand bone, so that the clips' finger values move nothing on them (Q17, Q20). The game ships the mannequins for
armour's large picture (packed with the first armour batch); the hair is the springs' demo, not a hero's choice. A
lighten trial on one body gives the budgets (GM3-P24). The fit bodies' first poses' findings (shoes over the ground
without contacts data, the hand in the bust, the locks through a forearm) are measured on them in the engine (GM2-P37's
contacts are worked out per skeleton at bind) and reported.

### The look for new-style models (GP-11; GM3-P14–GM3-P18; O1, O2)

As the study the user approved (`Docs/Game/Style.md`, "Shading", "The ink"), for GM3's items, armour and the
mannequins: each material its own lit and shadow colour (no mix toward the ink), shine and glow; its own band edge (the
band into each draw, not the scene's); a hard highlight following the view on metal and gems, held to Blender by
building the reference's highlight from the same formula in shader nodes (not EEVEE's Glossy); no hatching (the material
flag, set by every new model, scenery keeping it); flat two tones; ink widths per kind of view (portraits, battle, item
pictures), each chosen when shown. **The study's look everywhere** (O1): the same tones, no hatching, the warm brown ink
(the study's, `#43282a` on the fit models and the samples; step 6 confirms it against `Docs/Game/Style.md`) and lines
where materials meet, also in an old-style hero's hand, where the item stands out a little beside the hero until the
rework; nothing made twice. **New-style figures' own shadows on every view** (O2, step 6b): in GM3 the armour on the
mannequin, later the reworked heroes, cast shadows on themselves (hair on the neck, an arm on the body, a shoulder plate
on the chest), from a sharp shadow map a view (about 16 MiB each, with care for thin hair); the old-style figures and an
item in an old-style hero's hand are step 6b's to report with options ("Where the answers pull against each other",
12). The mannequin's tone a warm light grey (GM3-P46). Not in GM3: pictures on materials, painted faces, their
filtering and references (GM3-P21). Not decided, since no new-style face or hair is in GM3's game: the maker's swatches
with shadow tints (the other half of the survey's E9) and the hair's ring of light (of E10), for the milestone that
brings new-style heroes (the rework, or the first that shows a new-style face).

### What GM3 makes, with counts

| What | How many | From |
| --- | --- | --- |
| Record kinds | 13 kinds, 310 entries (11 makers, 50 materials, 26 shapes, 9 armour parts, 23 weapon types, 12 armour types, 12 stones, 12 inks, 24 runes, 37 masterworks, 4 natural weapons, 85 artifacts, 5 key items); 2 helper records (3 as built by step 3, with `forge.scaling`, and 7 records of the forge kinds' parts: 21 forge record types; step 8's 4 item record types, the two kinds with the ramp and the shop offer, and Turning Seasons' two parts of the union) | Q9, GM3-P26, GM3-P56 |
| Effects | the `effect` union v2: 103 new subtypes, 126 in all, grown fields (v3 since GM6 step A2: 153) | GM3-P28, GM3-P55 |
| The gear in the save | `actor.gear` v1, `actor.equipment` v1, `actor.sheet` v2 (`save.game` stays v2) | GM3-P30 (amended) |
| The oracle | 11 new modules, about 10 MB | GM3-P29, GM3-P34, GM3-P56 |
| Screens | the inventory with its details, the doll's compact slots, the Dev catalogue with Q5's 73 entries more | Q5, Q6, Q15 |
| Sounds | 5 | Q13 |
| Spring presets | about 6 (long hair, bust, pleated skirt, cape, the tails' kinds) | GM3-P4 |
| Fit bodies | 6 mannequins and the fit woman's hair part | GM3-P22 |
| Tails rebuilt with chains | 72 (12 kinds × 6 bodies) | Q3, GM2's Q85 |
| Spring test models | 4 test chains and a skirted, caped test outfit | GM3-P10 |
| Weapon parts | about 175 part designs (blades 4 × 7, axe heads 2 × 7, blunt heads 4 × 7, spearheads 2 × 7, handles 3 × 7 and the staff's 7, the club 1, guards 4 × 8, bow limbs 3 × 6, crossbow stocks 6), one shape each with the rarities' finish and pieces (O3); the models that makes worked out by step 9's first batch | GM3-1, O3 |
| Caster parts | about 35 (handles about 6 makers × 2 sizes, settings 6 × 2, 3 stone cuts, 6 hands) | |
| Strings and arrows | 2 | GM3-P13 |
| Body armour | 60 designs (heavy 3 × 6, light 3 × 7, clothing 3 × 7), each on 6 fit bodies: 360 garments | Q1 |
| Helmets | about 7 designs (the five old styles, the coif, Godforged's crest), fitted per head | |
| Shields | 18 (3 types × 6 makers), rigid | |
| Masterworks and Exotics | 37 designs: 25 weapons and 3 shields rigid, 9 armour garments on 6 bodies (54) | GM3-5 |
| Natural weapons | 4 | |
| Rune glyphs | 24, modelled | Q4, GM3-P21 |
| Artifacts | 49 shapes, about 10 shared rarity pieces, 5 masterwork designs | |
| Key items | 5 | |
| Item pictures | one shared renderer for stills, one live view in the details | GM3-P19 |

The garments come to about 414 (360 and 54) before the ladder, about 62 MB of packs at GM2's rate (about 150 KB packed
a garment); weapons and shields about 230 rigid parts, 15–25 MB. O3's answer, one shape with each rarity adding finish
and pieces, puts the ladder at about 1.5 times the triangles (the answer's estimate), not three or five times the
models; how many models the finish and pieces make, and what they add to the packs, is worked out by step 9's first
batch (the garments' by step 13's first). A full build of the garments about 20 minutes at GM2's rate (about 3 s a
model). **The same as work:**

| Work | Made how | Step |
| --- | --- | --- |
| The springs | the engine part, its reference and rules | 1, 5 |
| The fit bodies | the manager's builders brought into a family | 2 |
| The samples for O1–O3 | the manager in Blender | 4 |
| Weapon and caster parts | the first maker's full set for approval, then the other seven, by the manager | 9 |
| Armour, helmets, shields | per maker on the six fit bodies, in batches, by the manager | 13 |
| Masterworks, Exotics, artifacts, key items, natural weapons, rune glyphs | a few at a time, by the manager | 19 |
| The families in the repo | each approved batch brought in, built, packed and tested by a worker | 18 |

**Approvals in all**, at the counts above: the samples and O1–O3 (step 4, done 2026-12-04); the swing, about five kinds
of piece (step 5); the weapon parts (about 9 batches: one per maker and the casters), the armour (about 11, one per
maker, with the helmets and shields), the masterworks and Exotics (about 8 batches of a few), the artifacts (about 4),
the key items, natural weapons and glyphs (about 2): some 35 model stops, each more than once if the user asks; the
screens' captures (steps 15, 16, 17), the pictures' light and pose (step 14 or 20), the sounds (step 17).

### Where the answers pull against each other

Each resolved without a choice the user didn't make.
1. **GM2-2 (the figure wears the equipped gear) and Q1:** the figure wears the weapons and the shield; armour shows as
   its pictures (the slot's, the details' on the mannequin) until the bodies' rework. Q6 and Q8 were asked on that fact.
2. **GM3-3 (a) and Q1:** the fits to the 54 bodies come with their rework; the humanoid enemy bodies' with GM9, in the
   new style.
3. **Q8's mannequin "of the hero's sex and build" and the races:** the fit bodies have human proportions (GP-11a), so a
   dwarf's or a Goliath's armour is shown on the human fit body of its sex and build, fitted to it; the races' own fits
   come with the rework.
4. **Q16 and Style.md point 10:** the arms collide, so locks no longer pass through a raised forearm; shields don't, so
   locks may pass through one.
5. **Q3 and GM2's Q85 ("resting on the ground"):** a standing figure's tail holds its shape; it lies on the ground when
   the figure goes down.
6. **Q4 (glyphs on items) and GM3-P21 (no pictures on materials):** the glyphs are modelled, 24 meshes from the old SVG
   paths.
7. **Q15 (compact) and GM1-8 (the old panels):** a deviation from the old slots by the user's choice, shown as captures
   before tests; the old content stays in the tooltip.
8. **Q5 (Exotics at the hero's level) and GM15:** the old forge has no level rule for Exotics, so Dev Mode's catalogue
   makes them at the hero's level (at most 100 with Limitless off); their drops above 100 stay GM15's.
9. **GM3-P16 (no hatching on new-style models) and O1:** the answer is the study's look everywhere, without hatching,
   also in an old-style hero's hand, so GM3-P16 stands; the answers that toned the items with the game's hatching were
   not taken.
10. **Q2 (scaled to the race) and GM3-1 (close-up):** a hobbit's sword is the same model smaller in the hand; the
    pictures show every item at one scale.
11. **O1 (the study's look in an old-style hero's hand) and GM2's approved look ("Ember, hearth"):** the item stands out
    a little beside the old-style hero until the rework, as the answer says; nothing is made twice.
12. **O2 (new-style figures' own shadows) and Decisions for M6 (figures receive no shadows):** the M6 decision changes
    for new-style figures (step 6b). The question was about new-style figures: whether old-style figures (GM2's heroes,
    until their rework) keep receiving no shadows, and how an item in an old-style hero's hand is shadowed, step 6b
    reports with options and doesn't decide; a look the user approved is not changed without their word.
13. **O3 (every part shaped by the item's rarity) and the old forge (a weapon's rarity its main part's material's, the
    guard and the third part with rarities of their own, FE 74–75):** the rules and the ids keep each part's own
    material and rarity, as the old game has them; in the model a part's own material gives only its colours.

## Left to the steps

Small internal choices, each recorded by the step that makes it; a step that finds one players or modders would see
stops and asks.
- The records' field names beyond the table; the converters' and the oracle's case lists in GM3-P29's form; the five
  sounds' names; the commands and log lines the end-to-end flow reads.
- Where a material's tones are stored (fields of `forge.material` or a record of their own per material): the step that
  writes the first tones (11 or 18) proposes it to the manager, as GM2-P7 was decided.
- Where the race's size in the hand comes from (Q2): a step that adds a field to `race` asks the user, as Q43 and Q44
  were asked.
- Which pack the item models go in: `models.pak`, or packs of their own asked of the user (as GM2's Q77, a pack per
  race, was).
- The gear's palette slot names; the table from an item's parts, makers and rarity to part models (O3: each part's
  variant by the item's rarity); the join points' names; the colliders per body; the presets' values (tuned in the
  videos, GM3-P9).
- How many models the ladder's finish and pieces make (O3) and what they add to the packs: worked out by step 9's first
  batch.
- Seen by players, so reported with options and not decided by the step: step 6's ink colour if the study's two inks
  (`#4a2a2c`, `#43282a`) need a choice (O1); step 6b's old-style figures' shadows and the shadows on an item in an
  old-style hero's hand (O2).
- The pictures' camera per kind and the light's direction (shown at the screens' approval, GM3-P20); the cache's bound
  and the frame budget (measured); whether the rarity's glow is the CSS ground under the view or drawn in 3D. Settled
  by step 14: the user's Q140–Q147, the budget and the bound measured ("How it works", step 14).
- The scenes of the Blender comparisons; the bodies the springs' videos use beyond the fit woman and the lizardman.
- A step whose screen meets an engine item ("Engine items the port will meet" in `Docs/Game-Plan.md`) stops and reports.

## Steps

Final (2026-12-04), with what waited for O1–O3 set by the picture round the same day. Each step ends as "How each step
is finished" says (`Docs/Game-Plan.md`):
its tests, the full suite (both test projects) on the GPU and on lavapipe under the shared lock inside a headless
compositor, a mutation list for every rule it adds, its entry under "How it works" and Status here, its Progress line,
`Docs/Notes.md`; a step that changes a screen, a command, a log line or a pack the end-to-end flow passes through runs
it once. At most six workers at once (the user, 2026-12-22; four before), each in its own worktree on the branch
`gm3-step<k>` (step 1's `gm3-springs`); one full run or mutation run at a time. Workers don't touch Engine-Plan's
"Current task" (the merge worker does). Generated files at merges as GM1-P19 (`data.pak`, `models.pak`, the race packs,
`ui.pak`, `audio.pak`, `Reference/game-screen-fixtures.json`, the oracle's results: the step merged second makes them
again).

**Steps with an approval stop twice or more:** first what the user must see (renders, videos, captures, sounds) under
`/var/home/Vatrix33/.cache/stat-fick-build/claude-work/gm3/step<k>/approval/`, reported to the manager, who shows the
user; then, with the verdict, the tests and the rest. A change the user asks for is made and shown again before any test
is written on it.

**The 3D design work is the manager's own** (steps 4, 9, 13 and 19), in Blender 5.2 on the user's PC (GM2-P10), with
priority over workers (GP-8): most of GM3's weight; workers bring the approved models into the repo's families, build,
pack and test them (steps 2, 5, 18). Where it lives and its tools: "How it works", "The manager's art in scratch". **The
rules (3, 7, 8, 12) and the screens (15, 16, 17) run beside them** on stand-ins (`NoItemViews`, stand-in item models),
never shipped (GP-3). Each step names its kind of work and the surveys' name for it (S1–S8 the engine and art survey's;
A1–A4, B1–B4 and C the rules and screens survey's).

| Step | Wave | Who | After | Waits for |
| --- | --- | --- | --- | --- |
| 1 The springs in the engine | 1 | a worker (engine), done 2026-12-05 | — | — |
| 2 The fit bodies in the repo | 1 | a worker (models), done 2026-12-06 | — | — |
| 3 The forge's tables as records | 1 | a worker (rules), done 2026-12-05 | — | — |
| 4 The samples for the open questions | 1 | the manager, done | — | — (it asked O1–O3, answered 2026-12-04) |
| 5 The springs on the figures | 2 | a worker (engine and models) | 1, 2 | — |
| 6 The tones and the ink for new-style models | 2 | a worker (engine) | — | — (O1 answered) |
| 6b The figures' own shadows | 2 | a worker (engine) | 6 | — (O2 answered: made) |
| 7 `ForgeRules` | 2 | a worker (rules) | 3 | — |
| 8 Artifacts, key items, the effect kinds | 2 | a worker (rules) | 3 | — |
| 9 Weapon and caster parts | 2 | the manager, done 2026-12-11 (scratch) | 4 | — (O1, O3 answered) |
| 10 The painter's long lists | 3 | a worker (engine), done 2026-12-12 | — | — |
| 11 Composite items | 3 | a worker (engine) | 5, 6 | — (O3 answered) |
| 12 The item rules and the gear in the save | 3 | a worker (rules) | 7, 8 | — |
| 13 Armour, helmets, shields | 3 | the manager, running since 2026-12-11 | 2, 9's first batch | — (O1, O3 answered) |
| 14 The item pictures | 4 | a worker (engine), done 2026-12-13 | 6, 10, 11 | — |
| 15 The inventory and the details | 4 | a worker (screens), done 2026-12-12 | 10, 12 | — |
| 16 The paper doll and equipping | 4 | a worker (screens) | 12 | — |
| 17 The Dev catalogue and the sounds | 4 | a worker (screens) | 15, 16 | — |
| 18 The families in the repo | 3–5, per batch | a worker (models) | 11 and each approved batch | the batches |
| 19 Masterworks, Exotics, artifacts, key items, natural weapons, glyphs | 4 | the manager | 9 | — (O1, O3 answered) |
| 20 The live pictures in the screens | 5 | a worker (screens) | 14–17, 18's first batch | the first models |
| 21 End to end and the close | 5 | a worker | 20 | the first weapons in the hands |
| 22 The second hand's grip | 3 | a worker (engine), done 2026-12-12 | 5 | — |
| 23 The scroller's end as Chromium's; three-vrm credited | 2 | a worker (engine), done 2026-12-06 | 1 | — |

**Wave 1** (in parallel; the springs first, GP-11i)

1. **The springs in the engine** (engine; the survey's S1). Done 2026-12-05 by the engine worker on `gm3-springs` ("How
   it works", step 1).
   - Owns: the spring files in `Engine/Statventure/Animation/` (new), their tests, the reference harness for three-vrm
     (Node, its package fetched once into the build cache as Node is) with its committed trajectories,
     `Docs/Animation.md`'s new section ("Spring bones"), and the nine models packs, remade by `make-models-pack.sh` for
     `model.node` v3 (GM3-P52).
   - The rest of the springs' design (GM3-P4, GM3-P7, GM3-P10: the calls in `Scene/Actor.cs`, `Scene/SceneView.cs` and
     `Animation/Gear.cs`; `ModelNode` v3 with `GltfImport`'s chain and collider extras; the presets' record and its
     loader; the ground's and the contacts' exclusion; the test chain models in `make_models.py`) goes with step 1 as far
     as its brief takes it; what it leaves is step 5's, named at step 1's merge.
   - Must not touch: `Tools/Models/humanoid/`'s models and manifest, the other packs (`data.pak`, `ui.pak`,
     `audio.pak`), the renderer's shaders, the old game, the game's program and data library, the other wave-1 steps'
     files.
   - Finished: the rule tests and three-vrm's trajectories (within 1e-9 m) pass in `test.sh` on the GPU and lavapipe, a
     recorded trajectory exact on both; the cost measured (a figure's chains a frame); the mutations of "The springs"
     killed; docs current. No approval (the motion is step 5's).
   - **Done (2026-12-05):** the solver with the cone and hinge limits (GM3-P47) and the last pass (GM3-P48), held to
     three-vrm within 1e-9 m; a figure's springs on the scene's clock (GM3-P39–GM3-P43); `ModelNode` v3 with the chains,
     colliders and limits from the joints' extras; the presets as records; worn chains joined by bone names; the ground,
     the contacts and the clips leaving the chains out (GM3-P7); the test models and the three-vrm harness; the nine models
     packs remade for `model.node` v3 (GM3-P52); three-vrm's notice in the source (GM3-P53). **Left to step 23**
     (GM3-P57): three-vrm's licence text in the packages and its credits row, with the scroller's end. **Left to
     step 5:** the real chains and presets (the fit woman's hair and bust, a skirt and a cape, the 72 tails) and the
     body builders' colliders; `Tools/Models/humanoid/render.py`'s `figure_ground` leaving the chain vertices out as the
     engine does; the springs in the game's live figures (the game's program setting `Actor.SpringPresets` from
     `data/springs`); their figure comparisons with the springs off and the one swung skinning check against Blender
     (GM3-P6); the carousel's cost. **Left to item work:** an item's own chains in its own skeleton (a tassel, a
     banner): `FigureSprings` takes only the body's and the worn models' chains.
2. **The fit bodies in the repo** (models; S2; GM3-P22, GM3-P24, GM3-P25, GM3-P46, GM3-P49, GM3-P50). Done 2026-12-06 by
   the models worker on `gm3-step2` ("How it works", step 2).
   - Owns: the family `Tools/Models/anime/` (the six mannequins and the fit woman's hair part by script from the
     manager's builders, glb export with palette slots), its manifest and its build and check (`make-humanoid.sh`'s form
     or a script beside it), the models in `Assets/Models/anime/` (not packed yet); a lighten trial on one fit body (a
     battle level) measured and reported for GM3-P24; the bodies played through the 34 clips in the figure mode and the
     poses' findings measured (Style.md point 10); for GM3-P50 only, `HumanoidPackTests.Shares()`'s `anime/` filter and
     `make-models-pack.sh`'s prune. Not the chains' and colliders' extras (GM3-P50: step 5's).
   - Must not touch: the manager's scratch (read only), `Tools/Models/humanoid/`, the engine, the packs.
   - Finished: each model built twice to the same bytes; rendered by Blender beside the manager's approved sheets, the
     same to the eye (the manager's check); the counts and the trial reported. No approval of the user (GP-11j approved
     the bodies; the mannequin's tone, shown with step 4's samples, is GM3-P46's warm light grey, lit `#e7e0d4` and
     shadow `#b5abae`, confirmed by the user with the first armour batch).
   - **Done (2026-12-06):** the family `Tools/Models/anime/` with its manifest and `make-anime.sh`, the six mannequins
     and the fit woman's long hair in `Assets/Models/anime/` (not packed), each built twice to the same bytes; the
     lighten trial and the 34 clips' findings recorded ("How it works", step 2); 10686 + 1414 = 12100 tests on the GPU
     and on lavapipe (30 new); 35 mutations, all killed. **Left to step 5:** the chains' and colliders' extras (GM3-P50)
     and the hands modelled closed and weighted to the hand (Q17, Q20). **Left to step 18:** the mannequins packed with
     the first armour batch.
3. **The forge's tables as records** (rules; A1; Q9, Q10; GM3-P26, GM3-P44, GM3-P45). Running since 2026-12-04, a worker
   on `gm3-step3`; done 2026-12-05 ("How it works", step 3).
   - Owns: `Game/Statventure.Game.Data/Forge/` (the eleven forge kinds and the two helpers), `Assets/Data/data/forge/`,
     the oracle module `forge-tables`, the converter (`STATVENTURE_FORGE_DATA=write`), `data.pak`, tests.
   - Must not touch: the screens, `Effect.cs`'s existing subtypes, models, step 1's and step 2's files.
   - The masterworks' `effects` are left to step 8 (GM3-P44): `forge.masterwork` v1 has every other field.
   - Finished: every record equals the old table; Q10's checks; `data.pak` made; the editor shows the kinds; mutations
     killed. No approval.
   - **Done (2026-12-05):** 220 entries of the eleven kinds, each equal to its old table entries (the masterworks but
     their effects); Q10's checks with the role rule; the orders (GM3-P45) held to the old lists; `data.pak` made; the
     editor's kinds; 21 record types under the layout guard; 10519 + 1414 = 11933 tests on the GPU and on lavapipe (41 new).
4. **The samples for the open questions** (the manager, Blender; his own).
   - O3: a longsword of Roundtable parts at the seven rarities in a row; one heavy armour on the average woman fit body
     likewise; the rare longsword by Elven and Hellmade beside the Roundtable one; one artifact shape in the four rarity
     styles; each way of building the ladder as its own row. O1: a forged sword and shield in a GM2 hero's hands on the
     sheet's panel in the study's colours and warm ink, and toned toward the game's look. O2: a fit body with and without
     its own shadows. The mannequin's neutral tone shown with them.
   - Then the three questions asked with the question tool and answered here ("The picture round").
   - **Done (2026-12-04):** the manager made the samples in Blender 5.2, scratch on the PC
     (`claude-work/gm3/samples/`, its sheets in `samples/for-user/`): `1-sword-ladder.png` (the longsword from common to
     legendary, five material rarities), `2-sword-shapes.png`, `3-sword-makers.png`, `4-amulet.png`,
     `5-armour-ladder.png` (a Roundtable full plate on the average woman fit body as the mannequin),
     `6-hero-with-new-sword.png` (a new-style sword in a GM2 hero's hand, both ways), `7-ink.png`,
     `8-own-shadows.png` ("The picture round" says what each shows); then asked O1, O2 and O3 (as two questions) in one
     round with the question tool, all four answered as recommended, and set the mannequin's tone (GM3-P46).

**Wave 2**

5. **The springs on the figures** (engine and models; S3; Q3, Q16; GM3-P4, GM3-P7–GM3-P9, GM3-P50). After 1 and 2.
   Done 2026-12-12 by a worker on `gm3-step5` ("How it works", step 5; with GM3-P61–GM3-P66).
   - Owns: what of the springs' joins step 1 leaves (listed in step 1); the chains and presets of the fit woman's hair and
     bust, a test skirt and cape; the 72 tails with chains (`Tools/Models/humanoid/parts/tail.py`; the lizardman's and
     the Half-Beast's packs rebuilt); the colliders by the body builders (the fit bodies' and the tailed races'); the fit
     bodies' chains' and colliders' extras (GM3-P50: `Tools/Models/anime/`'s builders, the chains from
     `skeleton.hair_chains` and the bust's bones, written by one function in the form step 1 settles); the six fit
     bodies' hands modelled closed round a grip and weighted to the hand bone (Q17, Q20: the manager's scratch change to
     the builder's `arm_mesh` and the arm's weights in `skeleton.py`, brought into `Tools/Models/anime/` and the six
     mannequins built again); the approval videos (GM3-P9).
   - Must not touch: GM2's other models, the renderer, the rules and the screens.
   - Approval stop: the videos (hair, bust, skirt, cape, tails; three variants each), a variant picked per kind, then
     corrections by word; measured before (the tails' and locks' distances into colliders and the ground, the largest
     angles, no jump past a bound).
   - Finished: GM2's Q85's `death` without the lift; the tests on the real chains; the springs running in the game's
     live figures (the sheet, the carousel, the maker: tails swing), their comparisons with the springs off and one
     skinning check (GM3-P6); the cost of the carousel's figure measured on the GPU and lavapipe.
6. **The tones and the ink for new-style models** (engine; S5's decided part; GM3-P14–GM3-P17). A worker on `gm3-step6`
   from 2026-12-06 (with 6b and 6c); done 2026-12-07 ("How it works", step 6).
   - Owns: per-material lit, shadow, shine and glow tones; the band per material in each draw; the hard highlight
     following the view and its Blender rule in shader nodes; hatching off by the material flag for new-style models;
     ink widths per kind of view; each with its reference scenes and tests; `Docs/Renderer-3D.md`. Since O1 ("The
     study's look"): the warm brown ink and the lines where materials meet for new-style models (the harness's Freestyle
     `select_material_boundary`), with GM3-P16's no hatching. The ink's colour is the study's, `#43282a` on the fit
     models and the samples; the step confirms it against `Docs/Game/Style.md` ("The ink", "The palettes"), and if the
     study's two inks (`#4a2a2c` the elf's, `#43282a` the man's) need a choice, reports it with options.
   - Must not touch: `Animation/`, the springs, models, the game's screens.
   - Finished: a test item and a fit mannequin held to Blender in these rules; GM2's look and figures unchanged (their
     references pass as they are). No approval (the samples showed the look).
   - **6b, made (O2, "Yes, on every view"):** new-style figures' own shadows on every view (in GM3 the armour on the
     mannequin; later the reworked heroes): a figure-sized sharp shadow map a view (about 16 MiB each), bias for thin
     hair; Decisions for M6 changed for new-style figures; with their Blender references. Left open, the step's to
     report with options, not to decide: whether old-style figures (GM2's heroes, until their rework) keep receiving no
     shadows (the user's question was about new-style figures, and a look the user approved is not changed without their
     word); how an item in an old-style hero's hand is shadowed. *Answered 2026-12-06 (Q26, Q27): old-style figures
     unchanged; the item shadowed by every caster of its hero's group.*
   - **6c, added by GM3-P60 (the user's Q28, 2026-12-06):** a new-style glow in the engine by step 9's rule (`compose.py`:
     screened over everything, the glowing part held out only by what lies in front of it), its spread set per kind of
     view as the ink's widths, so step 9's approved sheets keep their look in the game (the user's Q30, 2026-12-07: 4.7
     times the view's outline); the lizardman's glow and every
     old-style model's unchanged (GM2's references as they are); the Blender references laid on by the same rule and
     held under M6's limits, none changed; scenes with a glowing part in front of its own model's other parts, one
     partly hidden by another part, and an orthographic view; a comparison picture for the manager before the finals
     (`claude-work/gm3/step6/approval/`); one finals round with 6 and 6b.
7. **`ForgeRules`** (rules; A2; GM3-P27, GM3-P29, GM3-P54). Running since 2026-12-05, a worker on `gm3-step7`; done
   2026-12-06 ("How it works", step 7).
   - Owns: `Forge/ForgeRules*.cs`; the modules `forge-ids`, `forge-items-weapons`, `forge-items-armour`,
     `forge-items-casters`, `forge-items-masterworks`, `forge-curves`, `forge-generate`; tests.
   - Must not touch: the item rules, the save, the screens.
   - Finished: every module's cases equal; `armCharacter` and the templates done; mutations killed. No approval.
   - **Done (2026-12-06):** the seven modules' 13,568 cases equal (7.8 MB, made twice byte for byte); the built items in
     GM3-P54's shape; `armCharacter`, the templates and the natural weapons; 10686 + 1425 = 12111 tests on the GPU and
     on lavapipe (11 new); 168 mutations, 156 killed, 12 that can't differ. **Left to step 12** (GM3-P54): a forged
     item's `effect` list and `artifactEffectLabel`'s branch for the casters' spell effects.
8. **Artifacts, key items and the effect kinds** (rules; A3; GM3-P28, GM3-P55, GM3-P56, GM3-P59). After 3; beside 7.
   Running since 2026-12-05, a worker on `gm3-step8`; done 2026-12-06 ("How it works", step 8).
   - Owns: `Items/` (`item.artifact`, `item.key-item`), `Effects/` (the union v2, the 103 subtypes (GM3-P55), the grown
     fields, the labels), the masterwork ramp, the artifact fold (`ArtifactSheetTotals`, GM3-P56), the converter for the
     two files, the client module `artifact-rules` (GM3-P56); and (GM3-P44) the `effects` field
     of `forge.masterwork` (a list of `effect`), its part of the forge converter (`OldForgeTables`), its comparison with
     the oracle's `MASTERWORKS` (`ForgeOldForms`, `ForgeDataTests`) and its test, the kind's v1 rewritten in place (its
     layout `forge.masterwork.txt`, its 37 data files, its fixtures; `data.pak` made again).
   - Must not touch: `ForgeRules`, the screens.
   - Nothing of the built items is step 8's: their `effect` list and the label branch for the casters' spell effects are
     step 12's (GM3-P54).
   - Finished: the 85 and the 5 written from the JSON; the labels of all 110 kinds equal the old ones; the fold equal on
     the `artifact-rules` cases; the union's upgrade fixtures; mutations killed. No approval.
   - **Done (2026-12-06):** the 85 artifacts and 5 key items equal to the old files; 103 new subtypes, 126 in all, the
     110 kinds labelled as the old ones (1,519 crafted labels); the fold on its 206 wears; the masterworks' 48 effects;
     `data.pak` made again (686 entries); GM2's copies of the race files written again (GM3-P59); 10688 + 1489 = 12177
     tests on the GPU and on lavapipe (66 new); 115 mutations, 114 killed, 1 that can't differ; the end-to-end flow
     639 of 639.
9. **Weapon and caster parts** (the manager, Blender). After 4 (O1 and O3 answered). Done 2026-12-11 in the manager's
   scratch on the PC ("How it works", "The manager's art in scratch"); it goes into the repo by step 18.
   - The first maker's full set of weapon parts for approval, then the other seven; the casters' parts; the string and
     the arrow; made to the clips' grips and measured (GM3-P12); shown on the fit bodies and in GM2 heroes' hands (the
     hobbit's and the Goliath's at their sizes), standing, walking and swinging; batches approved.
   - One shape per part and maker with each rarity's added finish and pieces, every part shaped by the item's rarity and
     coloured by its own material (O3); in the study's look (O1). The first batch works out how many models the finish
     and pieces make and what they add to the packs ("What GM3 makes, with counts").
   - The first batch, Roundtable's 20 weapon types at five rarities in the fit bodies' hands, approved on 2026-12-05
     (Q19) as the pattern for the other seven makers; with it the user's Q17 (the fit hands modelled closed, the
     manager's builder change, brought in by step 5; their fingers weighted to the hand by Q20) and Q18 (the flail's
     chain and ball a chain of spring bones in the item's model, its rig built here). Dwarven's 16 types approved on
     2026-12-06 (Q21), Elven's 20 (Q22) and Boreal Bolt's 20 (Q23) the same day, Abyss's on 2026-12-07 (Q29).
   - **Done (2026-12-11), in the manager's scratch:** Hellmade's weapon parts approved (Q32); Hearthforge's rejected as
     first drawn (Q33), made again heavier with straight double-edged blades (Q34, Q35) and approved without the temper
     colours, taken out of every weapon (Q36); Outlaw's of lashed scrap, with its own ladder (Q37–Q39): all eight
     makers' weapon parts approved, the strings among the parts of the makers that make them. The casters' parts
     (Q45–Q55: the Institute of Magic's, the Church of Talos's and the Vampiric's looks and ladders, the inscription and
     its ladder, a cut per stone, the stone face to the viewer). The club, a knotted cudgel of about 60 cm on Outlaw's
     ladder, and the arrows, one per maker of a bow's limbs (six), the crossbow's plain bolt kept (Q56–Q62). The flail's
     chain rigged as a chain of spring bones (Q18; `flail_rig.py`). The weapons in GM2 heroes' hands (Q63: eight
     one-handed weapons on the hobbit and the Goliath at their sizes; two-handed weapons, bows and staffs after step
     22). Nothing of it is in the repo yet: step 18 brings it in.

Added to wave 2 on 2026-12-05 (GM3-P57), numbered after the others:

23. **The scroller's end as Chromium's; three-vrm credited** (engine; GM3-P53, GM3-P57). After 1. Running since
    2026-12-05, a worker on `gm3-step23` (from `5b29c1b5`; it rebases on `main` with steps 1 and 2); done 2026-12-06
    ("How it works", step 23).
    - Why: adding three-vrm's credits row (GM3-P53: three-vrm's MIT notice travels with the ported spring code) moved
      the capture `game-screen-about-end-dark@1` by 1 px: scrolled to its end the engine's scroller stands at
      `scrollTop` 3607 where Chromium stands one less (both stood at 3532 before the row). That is an engine item (the
      scroller's scroll height and greatest scroll offset against Chromium's), not a reason to move a limit. Step 1
      lands without the row (the notice is in the ported source file's header); step 23 makes the scroller's end as
      Chromium's and brings the row.
    - Owns: the engine's scroller's scroll height and greatest scroll offset as Chromium's, with its tests and reference
      cases; the row in `Engine/Statventure/UI/Credits.cs`; `Tools/Packaging/licenses.txt` and
      `licenses/three-vrm-LICENSE.txt`; the credits' and the Abouts' captures (made again against Chromium on the PC);
      the packages' listings.
    - Must not touch: the springs' code and tests, models and packs, the game's rules, any other step's files; no limit
      or tolerance.
    - Finished: `game-screen-about-end-dark@1` within its unchanged limit with the row in; every comparison scrolled to
      an end listed before and after; mutations killed; the end-to-end flow run once; the full suite on the GPU and on
      lavapipe.
    - It lands before GM3's tick, and no package leaves the PC before it has landed (GM3-P57).
    - **Done (2026-12-06):** a scroller and the page stop at Chromium's largest offset, the contents and the visible
      size each made whole before the difference (`LayoutBox.MaxScrollOffset`); `game-screen-about-end-dark@1` 0 pixels
      past 12 levels with the rows in, on both drivers (29,741 with three-vrm's row and the old end); every scrolled
      comparison listed before and after, none moved (`Docs/Compositing-Port.md`, "Where a scroller ends"); three
      new reference pages (`ScrollEndReferenceTests`, 43); three-vrm's and three.js's rows (GM3-P58), texts and
      listings; the captures made again; 26 mutations, 21 killed, 5 standing; the end-to-end flow 639 of 639;
      10731 + 1489 = 12220 tests on the GPU and on lavapipe (43 new).

**Wave 3**

10. **The painter's long lists** (engine; Q12: the engine item "The painter paints every row of a scroll container").
    Done 2026-12-12 by the engine worker on `gm3-step10` ("How it works", step 10; with GM3-P67).
    - Owns: `UI/Paint/` (a scroller's content painted within its cull rect as Blink's `CullRect` and
      `PaintLayerPainter`'s interest rect), its tests against Chromium, `claude-work/m11/step8/ListBenchmark`'s measure,
      `Docs/Compositing-Port.md`.
    - Must not touch: the game's screens, the editor's own list (it keeps P37's rows).
    - Finished: 2,021 rows painted in about the time of the rows in view; every engine, editor and game screen fixture
      unchanged; mutations killed.
11. **Composite items** (engine; S6; Q2, Q4; GM3-P11, GM3-P13). After 5 (`Actor.cs`, `Gear.cs`) and 6 (the tones).
    - Owns: parts joined at points in `ActorItem`; a palette per item and garment; the race's scale at the socket; the
      bow string's nock by state and the arrow; the rune glyphs' slots and glow; the gear scenes' Blender references.
      Since O3: each part's variant picked by the item's rarity and its colours by the part's own material (a legendary
      blade with an iron guard has the legendary guard, in iron).
    - Must not touch: models beyond stand-ins, the screens, the rules.
    - Finished: a stand-in forged sword of three parts by three makers and a bow through `hold-bow` and `bow` held to
      Blender's evaluation; a sword and a shield on the hobbit and the Goliath scaled; a sword and armour of two metals on
      one fit body, each in its own colours; mutations killed.
    - A worker on `gm3-step11`; done 2026-12-12 ("How it works", step 11). The user's Q82–Q84 and the manager's GM3-P68
      and GM3-P71 settled its questions.
12. **The item rules and the gear in the save** (rules; A4; GM3-P30–GM3-P32, GM3-P34, GM3-P35). After 7 and 8.
    A worker on `gm3-step12`; done 2026-12-11 ("How it works", step 12: `save.game` stays at v2, GM3-P30 amended).
    - Owns: `Items/ItemRules*.cs`; `actor.gear`, `actor.sheet` v2, `save.game` v3 and their fixtures; `SheetContext`'s
      two seams filled; the modules `item-rules` and `item-helpers`; the old checks' item and sheet halves.
    - Also owns (GM3-P54): a forged item's `effect` list, its masterwork's `effects` (step 8's field) then the item's own
      forge effects (`ForgeItem.OwnEffects`) as step 8's v2 subtypes; `artifactEffectLabel`'s branch for a spell cost or
      power effect with `categories` or `excludeElement`, through `ForgeRules.SpellEffectText`.
    - With step 8 (GM3-P56): `item-rules` doesn't measure again what step 8's `artifact-rules` does (the fold, the
      masterwork artifacts, the effects' labels); step 12 builds `SheetContext.Artifacts` with step 8's `ArtifactFold`
      and gives `EffectLabels` its `SpellEffectText` (`EffectLabelNames`, a function of an `effect`) as step 7's
      `ForgeRules.SpellEffectText`, which takes the forge's `ForgeCasterEffect`, of the v2 spell effect.
    - Must not touch: the screens, models.
    - Finished: equal on every case; a GM2 save opens with empty gear; GM3-P31's corrections; mutations killed. No
      approval.
13. **Armour, helmets and shields** (the manager, Blender). After 2 and 9's first batch (O1 and O3 answered). Running
    since 2026-12-11 in the manager's scratch on the PC ("How it works", "The manager's art in scratch").
    - Per maker: the body armour designs fitted to the six fit bodies (Q1), the helmets, the shields; measured
      (penetration per clip) and shown on the fit bodies standing, walking and swinging, and on the mannequin as the
      details will show it (Q8); batches approved.
    - One shape per part and maker with each rarity's added finish and pieces, every part shaped by the item's rarity
      and coloured by its own material (O3); in the study's look (O1). The first batch works out the garments' count
      after the ladder, and its approval confirms the mannequin's tone (GM3-P46).
    - **How it went (done 2026-12-21):** Roundtable first, one maker a batch (Q64), each armour the whole outfit (Q65),
      a helmet with every heavy armour as the old game's (Q66), Roundtable's blue tabard from rare (Q67). Roundtable's
      full plate, chainmail and splint mail approved on 2026-12-11 (Q68, confirming GM3-P46's mannequin tone) and its
      three shields (Q69). Dwarven's first batch rejected the same day (Q74), made again bulkier with the mail skirt
      kept and angular shields (Q75, Q76), and approved after the rework on 2026-12-12 (Q77). The Church of Talos's
      (Q78–Q81: a storm templar with a cape, in the Apostles' blood red, a gold bolt for the helmet's crest, jagged
      storm shields) built and checked, approved on 2026-12-12 (Q85); then Abyss's (Q86–Q88, Q107, Q112–Q114, approved
      2026-12-12), Hearthforge's (Q115–Q118, Q122, 2026-12-13) and Hellmade's (Q123–Q128, Q130–Q132, Q161, approved
      2026-12-14): the heavy armour of all six makers approved, in the repo with step 18's batch 2a. The light armour is
      approved for all seven makers that make it (Abyss, Hearthforge, Hellmade, Elven, Boreal Bolt, Outlaw and the
      Vampiric), on the shared frame Hearthforge's set, on 2026-12-14 (Q162–Q189, Q197, Q198, Q209), for step 18's batch
      2b. The clothing followed, one maker a batch: the Institute of Magic (Q199–Q208, Q211, Q212), the Church of Talos,
      Elven, Boreal Bolt, Outlaw with its three shields, Hellmade and the Vampiric (Q213–Q275, Q281, Q303–Q319), all
      approved by 2026-12-17, as the old game's `ARMOR_MAKERS` give them (FE 823–836). Then, on the user's word (Q234),
      every armour was made anew, each maker with a cut of its own (Q278–Q302), and approved between 2026-12-18 and 20
      (Q322–Q338), with one change to two full plates the day after (Q343). What step 18 must take from the approved
      batches: "How it works", "The manager's art in scratch".

Added to wave 3 on 2026-12-05 (GM3-P51), numbered after the others:

22. **The second hand's grip** (engine; GM3-P12, GM3-P51; Q2). After 5 (the clip binding beside `Contacts.cs`).
    - Owns: to be fixed in its brief.
    - When a clip is bound to a body (where GM2-P37's ground contacts are worked out), for `hold-two-handed`,
      `swing-two-handed`, `hold-crossbow`, `crossbow`, `hold-bow` and `bow` (up to the release) the second arm solved,
      two bones (the upper arm and the forearm), so that the hand's socket takes the place and turn it has in the main
      socket's item frame on the keyed body (`human-male-average`), the lengths times the item's size in the hand (Q2);
      nothing changed on the keyed body; out of reach clamped and counted; Blender's side the same.
    - Until it lands, step 9's pictures stand in for it with the same solve in Blender.

**Wave 4**

14. **The item pictures** (engine; S7; Q6–Q8; GM3-P19, GM3-P20). After 6, 10 and 11.
    - Owns: the shared renderer, the stills' cache and its frame budget, the details' live view; the pictures' camera and
      light per kind; the mannequin for armour's large picture; tests (a still equal to its live view, memory bounds, the
      budget); `Docs/Renderer-3D.md`.
    - Must not touch: the screens' markup, models beyond stand-ins.
    - Finished: the tests; the memory and frame cost measured on the GPU and lavapipe; the light and pose shown to the
      user on stand-ins or the first models (GM3-P20).
    - A worker on `gm3-step14`; done 2026-12-13 ("How it works", step 14). The user's Q140–Q147 settled the poses, the
      motion, the ink, the light and the ground at its approval stop; Q158–Q160 its report's open questions (the limits
      against Blender accepted as measured, the bow's string in the stills accepted, the bow's details box for step 20).
15. **The inventory and the details** (screens; B1; Q6, Q7, Q11; GM3-P35, GM3-P36, GM3-P38). After 10 and 12.
    - Owns: `Screens/Inventory/`, its stylesheet, `IItemViews` and `NoItemViews`, the rail's Inventory enabled, the
      fixtures.
    - Must not touch: the sheet's slots, the catalogue, models.
    - Approval stop: captures in both themes (the families, the details, the empty states).
    - Finished: the fixtures pass at 1 and 1.65; the texts equal the old functions'; rows in view only (step 10).
    - A worker on `gm3-step15`; done 2026-12-12 ("How it works", step 15). The user's Q89–Q95, Q105 and Q106 settled
      its questions.
16. **The paper doll and equipping** (screens; B2; Q1, Q2, Q15). After 12; beside 15.
    - Owns: the sheet's slot markup (compact, Q15) and tooltip, the slots' small pictures through `IItemViews`, the
      equip actions and the status line, the figure's `FigureGear` from the gear (weapons and shields only, Q1; stand-in
      models until the art).
    - Must not touch: the inventory's list, the models.
    - Approval stop: the captures of the compact slots (Q15) in both themes, all five filled, with a two-handed weapon,
      with the tooltip open, the narrow doll.
    - Finished: the fixtures; the figure rebuilt on every change.
17. **The Dev catalogue and the sounds** (screens; B3; Q5, Q13). After 15 and 16.
    - Owns: the catalogue screen with Q5's additions; the five sound patches (approved by ear: candidates played with
      `play-sounds.sh --candidates`), `SoundNames`, their calls in the inventory's, the doll's and the catalogue's
      actions; `end_to_end.py`'s forge-and-equip steps.
    - Must not touch: the rules, models.
    - Approval stops: the catalogue's captures; the sounds by ear.
    - Finished: the fixtures; each sound's fixture against Chromium (GM2 step 12's form); the end-to-end flow with the
      forge and the equip passing on the GPU and lavapipe.
    - **Done (2026-12-13, the branch `gm3-step17`; "How it works", step 17):** the catalogue with Q5's additions as the
      user answered them (Q133–Q137, Q150), held to the new oracle module `item-catalogue` (157 cases), its fifteen
      fixtures approved (Q149) and held to Chromium; the five sounds picked by ear (Q151–Q155), each fixture against
      Chromium, wired in the inventory's, the doll's and the catalogue's actions; `end_to_end.py`'s forge and equip
      (`gear_runs`). Breaks 62, 61 caught (one can't differ). 11292 + 1804 = 13096 tests on the GPU and on lavapipe (80
      new), tested on `7e7b9ef0`; the end-to-end flow 669 of 669 on the GPU (491 s).
18. **The families in the repo** (models; S8; GM3-P23). After 11; once per approved batch of steps 9, 13 and 19.
    - Owns: the Blender families `weapon-parts`, `caster-parts`, `garments` (fitted by script to the six fit bodies),
      `shields`, `masterworks`, `artifacts`, `key-items` from the manager's approved scripts; their models, references
      and tests; the mannequins packed with the first armour batch; the packs (in `models.pak`, or a pack of their own
      asked of the user as GM2's Q77 was); the parts' table; the materials' tones (with "Left to the steps").
    - Must not touch: the manager's scratch, GM2's models, the engine.
    - Finished per batch: built byte for byte, each part and design held to Blender alone and worn, the pack sizes
      measured (GM2-P46's record measured again at the first armour batch, GM3-P23).
    - Takes from the manager's art (recorded 2026-12-12; "How it works", "The manager's art in scratch"): Roundtable's
      chainmail with its mail skirt built with `seat=True` and the chausses standing out over the shorts
      (`CHAUSSES_OVER`), as Dwarven's, and its gloves starting under the sleeve's end (the wrists showed when bent);
      Roundtable's splint mail with the upper arms lined under its coat (the armpit showed with the arm raised). These
      came from the manager's checks after Roundtable's approval; the look is unchanged. The Church of Talos's cape and
      Roundtable's tabard were to swing on step 5's cloth springs in the engine; in the scratch renders they follow the
      hips by a weight rule, and in the repo too since batch 2a (the manager's choice of 2026-12-14: the chains come when
      armour is first worn on a moving figure).
    - Takes from step 13's light armour and clothing, for batch 2b and the clothing's batch (the user's answers of
      2026-12-14 in "Questions from the steps"): the seven makers' light armour as approved (Q168, Q171, Q185, Q189,
      Q197, Q198, Q209), its shells by the armour on the sheets (Q166) and the brigandine's cover in the maker's cloth
      (Q167); Hellmade's and the Vampiric's light capes on step 5's cloth springs (Q173, Q183), as the other capes when
      armour is first worn on a moving figure; the clothing as its makers are approved, its hood both down and up (Q201,
      Q203) and the women's skirt following the thighs until the cloth springs (Q204).
    - **Batch 1, done** (step 9's weapons and casters; a worker on `gm3-step18`, 2026-12-13; "How it works", step 18):
      - the families `weapon-parts` and `caster-parts` and `make-parts.sh`, with faces that lay in one plane stood
        0.2 mm apart (the manager's call);
      - a pack per family (Q138), with only the packs committed (Q139);
      - the tones for every material, maker, stone and ink, with the magic strings glowing (Q148);
      - the flail's presets, approved as filmed (Q156);
      - each part held to Blender alone under its own limits (Q157), and ten items worn.
      Left to later batches: batch 2 (step 13's armour and shields, the mannequins packed, GM2-P46's record measured
      again) and step 19's (masterworks, glyphs and their slots). The hero's figure holding the forged weapons
      (`WornGear`) and GM3-P70's swap went to step 20 (GM3-P73).
    - **Batch 2a, done** (step 13's heavy armour and shields; a worker on `gm3-step18b`, 2026-12-14; "How it works", step
      18, batch 2a):
      - the families `garments` (each heavy armour by its six makers on the six fit bodies, its pieces shared per maker
        and body: the user's Q190) and `shields` (five makers' by the kind of their face), a garments pack per maker and
        sex, `models-shields.pak` and `models-mannequins.pak`, every file under 50 MB;
      - step 13's tones for the cloths and the leathers, a magic thread worn unlit (Q191, Q192), and the makers' design
        colours;
      - the cloth on the approved weight rules (the manager's choice: chains when armour is first worn on a moving
        figure); the chainmail's seat fix and Hellmade's gem fix in the builders;
      - a sample of the garments (each type by each maker on one body, the bodies rotated: the manager's choice of
        2026-12-14) and every shield held to Blender on sheets, and two shields worn;
      - the `bust` preset in the game's data at variant B (Q193), and the six mannequins offered in a cutscene role's
        model select as figures (the manager's choice, the editor's design: M11's exception);
      - the editor's open listing the game's own packs' entries unread, each record read when used (Q194, Q195), and the
        mod check's game side shipped in `data.pak`, a start and the editor's checks reading only what a mod touches
        (Q196).
      Its heavy armour was replaced by the remakes (below).
    - **Batches 2b and 2c and the remakes, done** (a worker on `gm3-step18e`, 2026-12-16 to 25;
      "How it works", step 18, batches 2b and 2c and the remakes):
      - the remade heavy and light armour, the clothing and Outlaw's shields in the families, each shape on a body
        stored once whoever wears it (Q276), the light armour and the clothing a pack per maker and body (Q321, Q339);
      - `forge.garment` 3 (shared shapes' slots, the body's pieces a garment hides) and eight bones a point in the
        engine;
      - the clothing, the light armour and Outlaw's shields on the reference sheets, the limits as Q342 has them;
      - the women's bodies as Q275 has them, with everything made on them.
      Left: step 19's, and the hero wearing the armour (step 20).
19. **Masterworks, Exotics, artifacts, key items, natural weapons and rune glyphs** (the manager, Blender). After 9
    (O1 and O3 answered).
    - The 37 designs a few at a time (GM3-5; the Transformer the round copper shield, GM3-4); the 49 artifact shapes in
      the four rarity styles and the 5 masterwork artifacts; the 5 key items; the 4 natural weapons; the 24 glyphs;
      batches approved.
    - In the study's look (O1); the ladder as O3 sets it, one shape with each rarity's added finish and pieces, every
      part shaped by the item's rarity and coloured by its own material (the artifacts' four rarity styles so, as
      `4-amulet.png` showed).

**Wave 5**

20. **The live pictures in the screens** (screens; B4). After 14–17 and 18's first batch.
    - Owns: the real `IItemViews` on step 14's renderer in the inventory, the details, the catalogue and the doll's
      slots; the views' counts and cost measured on the GPU and lavapipe (GM2-P16's rule); the masks; since GM3-P73 the
      hero's figure holding the forged weapons (`WornGear` through `ItemFigures.Weapon`, the stand-in shield until step
      18's armour batch) and GM3-P70's swap of the held items without rebuilding the figure.
    - Must not touch: models.
    - Finished: "The item pictures"' timings met (the first frame, two frames for a scrolled row, no stale picture) and
      measured; masks in place; the screens' fixtures unchanged.
    - To do (the user's Q160, 2026-12-13): the bow's details box 420 × 112 like the weapons' (step 15's
      `InventoryMarkup.ForgedViewClass` gives it the upright 420 × 150, `is-upright`), the bow lying in it (Q141).
    - To do (the user's Q203, 2026-12-14): a "Hood up" switch beside the worn clothing on the hero's equipment screen,
      saved with that hero; the hero's figure in battle and in menus follows it; the inventory's item pictures show the
      hood down (step 13 models the clothing's hood both ways, Q201).
21. **End to end and the close** (C). After 20 and the first weapons and shields in the hands.
    - Owns: `end_to_end.py`'s last steps (an armour piece forged and its slot and picture; the sword in the hero's hand
      on the sheet); the old checks' remaining GM3 halves; `check-packages.sh`'s new entries; the user's "Checks by hand
      on Linux" gathered from the steps; the docs.
    - Finished: the flow passing on the GPU and lavapipe; every GM3 expectation of the old checks held; the tick asked
      of the user.

## How it works

Each step's entry is added here when it lands.

### Step 3: the forge's tables as records (2026-12-05)

- **The oracle** (`Tools/OldGameOracle/modules/forge-tables.cjs`, Node over FE alone): one case per table, the table as
  FE exports it (`MAKERS`, `ARMOR_MAKERS`, `CASTER_MAKERS`, `MATCHING_BONUS`, `MATERIALS`, `ARMOR_MATERIALS`,
  `CASTER_HANDLES`, `SHAPES`, `ARMOR_PARTS`, `WEAPONS`, `CRIT`, `ARMORS`, `STONES`, `INKS`, `RUNES`, `MASTERWORKS` whole
  with their effects keyed `kind`, `NATURAL_WEAPONS`); `ARMOR_RUNE_EFFECTS`, which FE doesn't export, read through
  `armorTotals` (a plain full plate with one rune against none: what each rune adds on armour, its element resistance and
  its scaling stat); the constants the records leave to code (Q9) and the id lists (`MAKER_IDS`, `WEAPON_IDS`,
  `REGULAR_IDS`, `CASTER_IDS`, `RUNE_IDS`, `ARMOR_IDS`, `MASTERWORK_IDS`, `EXOTIC_IDS`). 20 cases,
  `Reference/old-game/forge-tables.json`, held to the old game by `OldGameReferenceTests` as every module.
- **The records** (`Game/Statventure.Game.Data/Forge/`, all v1; the folders and words in `ForgeNames`): the eleven kinds
  `forge.maker`, `forge.material`, `forge.shape`, `forge.armor-part`, `forge.weapon`, `forge.armor`, `forge.stone`,
  `forge.ink`, `forge.rune`, `forge.masterwork`, `forge.natural-weapon`, each at `data/forge/<kind's folder>/<the old
  id>`; their parts `forge.maker.armor` and `forge.maker.caster` (the armour and casters' maker tables' sides),
  `forge.material.weapon`, `.armor` and `.handle` (the three material tables' sides, each optional), and
  `forge.masterwork.shop-offer` and `.attacks-as`; the helpers `forge.bonus` (one optional field per old bonus key, the
  resistances a map in the old key order), `forge.caster-effect` and `forge.scaling` (a stat with its share at Levels 1
  and 100): 21 record types under the layout guard, with fixtures from the game's own entries. Every `[Help]` names the
  old field. A rune holds its weapon effect and its armour effect (`ARMOR_RUNE_EFFECTS`' part, the element runes' 25 %
  resistance and the scaling runes' stat being `armorTotals`' constants). Left out: the masterworks' `placeholderArt`,
  `color` and `effects` (GM3-P44: step 8 adds the last to this v1).
- **The orders** (GM3-P45): every kind's `order`, a material's per side, a maker's casters' side its own; `ForgeTables`
  reads the tables from the data as the game and the checks need them, each kind in its order (the same number by id),
  and the side lists `WeaponMaterials`, `ArmorMaterials`, `HandleMaterials`, `CasterMakers`; `Load` strict (an entry of
  another kind in a forge folder is the data's `DataFileException`), `Read` the checks' (it passes over one).
- **The checks** (Q10, corrected 2026-12-04): a maker's code 2 small letters a–z, a material's, stone's, ink's and
  rune's 3, and with the data no two of a kind with one code (both refused, each naming the two; a rune and a stone may
  share one, as Cinder and Cinnabar do); references by the records' marks (a material's makers on its weapon and handle
  sides, a stone's makers, a weapon type's shapes and only maker, an armour type's parts, a masterwork's main maker,
  fixed runes and attack's weapon type); a masterwork's type a weapon or armour type and its shapes the role rule (Q10's
  note); a weapon type that isn't a staff or wand has the shape of its main part and a secondary scaling, an armour type
  exactly three parts, and what a masterwork attacks as (`attacksAs`) two scalings and a type that isn't a staff or wand
  (all 2026-12-23: no piece could be made without them); how many of an item a masterwork's offer costs a whole number,
  1 or more (GM6-41, the one limit on a number); fixed slots 0 to 4; the elements of a resistance map among the twelve; the words among their choices; no
  other limits on the numbers.
  A weapon type's and a masterwork's name is one the ids can hold (2026-12-23): `ForgeWeaponNameRule` one word of small
  letters a–z ("warscythe"), `ForgeMasterworkNameRule` such words joined by "-" ("bloody-mary"). They are the kinds'
  name rules, as the artifacts' and consumables' are: the editor makes no entry named otherwise, a reference to one says
  so, and the tables pass over one. The mod check, at the start and in the editor, reports one with its name and the rule
  (2026-12-23, the user's answer, for all kinds). An armour type may have any name.
- **The data** (`Assets/Data/data/forge/`, 220 files: 11 makers, 50 materials (39 with a weapon side, 48 with an
  armour side, 12 with a handle side), 26 shapes, 9 armour parts, 23 weapon types, 12 armour types, 12 stones, 12 inks,
  24 runes, 37 masterworks, 4 natural weapons) is the converter's (`Tests/Statventure.Game.Tests/Forge/OldForgeTables.cs`)
  output, written with `STATVENTURE_FORGE_DATA=write` (`ForgeDataTests`); a key of an old table it doesn't know is
  refused. `make-data-pack.sh` packs it into `data.pak` (596 entries).
- **The tests** (`Forge/ForgeDataTests.cs`, `ForgeRecordTests.cs`; the editor's `Editor/Game/ForgeKindTests.cs`): the
  committed data is the converter's output; every kind has its tables' entries; each record, written back in the old
  form (`ForgeOldForms`), equals its entry in each old table it is in (a maker in its four, a material in its three, a
  weapon type in `WEAPONS` and `CRIT`, a rune on a weapon and on armour), the masterworks every field but `effects`,
  which isn't compared yet (step 8's, GM3-P44); the ordered lists equal the old lists; the 220 records pass their checks
  with the game's data and the references over it, and so do all 37 masterworks the role rule; each check's refusals;
  `data.pak` holds the same records. In the editor the game's 220 entries are of their kinds, a mod's material opens in
  the form with its sides, its code's checks at their field (another material's code after the checks' pause), a maker
  that isn't one at its place, and New entry offers the eleven kinds in their folders; `Assets/Data` holds the forge's
  files only directly in the eleven kinds' folders (`LookDataTests`). Mutations (`claude-work/gm3/step3/mutations.json`,
  71, and `mutations-assets.json`, 2): each check's rule, each reference mark, each refusal of the role rule, the literal
  reading of Q10 (the game's masterworks refused), the orders (the tables', the sides', ties, data files moved in the
  order), the kinds in the editor and `Assets/Data`'s folders; 72 killed (three of them after tests were added for a
  side's ties, an entry in a folder below its kind's and a malformed code another entry shares), one equivalent (the
  role compared only where the shape isn't the place's own: the same shape has the same role).
- **For step 7:** `ForgeTables` gives the tables in the old orders; a `forge.bonus` keeps no key order but the
  resistances' (the totals add by key); a weapon type's id is read by the forged ids' grammar as small letters only (FE
  456), which its name rule holds since 2026-12-23.

### Step 1: the springs in the engine (2026-12-05)

The engine's spring bones (GM3-P2–GM3-P10, GM3-P39–GM3-P43, GM3-P47, GM3-P48), written out with what was measured in
`Docs/Animation.md`, "Spring bones"; the extras' exact form there too ("The data").
- **What a model carries:** a chain's root names its preset and collider groups (`spring`), a body bone its collider
  (`collider`: a sphere or a capsule), a chain's joint its limit (`limit`: a cone or a hinge), as bone custom properties
  that Blender 5.2's exporter writes as the joints' glTF extras; `GltfImport` reads them strictly into `ModelNode`
  version 3. The numbers are presets, `spring.preset` records at `data/springs/<name>` (stiffness, gravity's power and
  direction, drag, the hit radius, the limits' angle). A worn model's chain hangs from the body's bone of its name.
- **What runs:** `Actor.SpringPresets` set (null leaves the chains at rest, as the figure comparisons with Blender run),
  `Actor.Refresh(seconds)` steps the figure's chains after the clips' pose and their contacts and `Actor.Draw` sets
  their turns before skinning (`FigureSprings`, `SpringSolver`). A fixed 1/60 s step, at most 6 a frame; the body
  interpolated per step; the drawn turns blended between the last two steps; a figure moved faster than 15 m/s or turned
  faster than 2 turns a second carries its chains; a seek and a chain met mid-scene replay the last second; the last
  pass turns a tail left inside a collider or under the ground out of it. The sandbox's figure mode takes `--springs
  <data folder>`.
- **Held:** to three-vrm 3.6.1 run in Node (`Tools/Scripts/make-spring-references.sh`, `Tools/SpringReference/`) on
  seven scenes, within 1e-9 m (8.4e-14 m the largest gap), the pass off; the engine's trajectories, with the pass and
  without, the recorded bytes on the GPU's machine and on lavapipe (only +, −, ×, ÷ and √ in the step).
- **Measured:** 144 Hz and 30 Hz draw the same path within 2.22° (3° held); the pass's leftovers (a head deeper inside
  than its bone is long 0.12 m, a panel between two thighs 0.0398 m, a cone held into a ball 0.0366 m, the test tail's
  corner 7.4e-6 m) and the depths before and after it per scene; the cost: 0.53–0.83 µs a chain bone a frame in a
  Release build (28 µs for the test figure's 34), 4.0–5.1 µs in Debug; a chain met mid-scene, its last second replayed
  in one frame, 1.5–1.6 ms for 34 chain bones and 3.0–4.5 ms for 102 in Release (7.7–9.8 ms and 23.0 ms in Debug).
- **Tests:** the springs' 127 (`Tests/Statventure.Tests/Animation/Spring*.cs`, listed in Animation.md; the mutations
  ran against 126 of them, all but the cost measurement) and 10 new cases of the engine kinds' theories
  (`RecordDraftTests` and `EngineKindsFormTests` for `model.spring`, `model.collider`, `model.limit` and
  `spring.preset`; `EngineKindMarksTests` for `spring.preset` and its sample): 137 new, 10656 + 1414 = 12070 tests on
  the GPU and on lavapipe; the end-to-end flow 639 of 639 on the GPU (433 s).
- **Checked by breaking:** 113 mutations, all killed: the step's rules, the clock's, the data's, the limits' (GM3-P47)
  and the last pass's (GM3-P48: dropped, its length not kept, its straight-on rule, a collider it skips, its rounds,
  its best kept). The first run's three survivors were killed by tests added for them: the body's last frame not
  carried (a jump at 30 Hz), the ground at the model's origin instead of the figure's node (a body raised off its node),
  the cone's singular case (a bone straight against its cone).
- **The videos** (scratch, `claude-work/gm3/springs/video-lavapipe/` and `video-gpu/`): the test figure with its rope,
  tail, skirt, hair and cape walking three times and falling (`play-figure.sh … --springs … --play walk:3,fall`);
  `strip-ground.png` the fall's lower half with the last pass, `strip-ground-before.png` beside it without.
- **The packs and the licence:** the nine models packs remade for `model.node` v3 (GM3-P52; their dumps equal main's
  line for line but each entry's length, stored length and hash; each model record longer by three presence bytes a
  node); three-vrm's notice at the head of `SpringSolver.cs` and in `length.mjs` (GM3-P53). The licence text in the
  packages and the credits row are step 23's (GM3-P57: the row moved the game's About end capture at 1× by 1 px, an
  engine difference in the scroller's end; the work kept on `gm3-step23-wip`).
- **Left:** to step 5 and to item work, as step 1 says ("Steps").
### Step 2: the fit bodies in the repo as mannequins (2026-12-04 and 05, the branch `gm3-step2`)

**The family `Tools/Models/anime/`** (its README), a port of the manager's approved builders
(`claude-work/gm2/anime-fit/`, read only) into the repo's form, beside `Tools/Models/humanoid/` (which it reads, never
changes: the game's `rig.py`): `kit2.py` (the manager's mesh kit, unchanged but its header), `body.py`, `head.py` (the
woman's head, ears and long hair), `man_head.py`, `fitbody.py` (the six builds; `configure` puts the shared tables back
from a snapshot first, so models build the same in any order in one Blender), `skeleton.py` (the game's skeleton on the
fit body's joints, the bust's bones, the hair's chains and every piece's weights), `detail.py` (every piece's rings and
points in one table, `FULL` the approved counts), `figure.py` (the builders the manifest names), `tones.json`,
`manifest.json`, `build.py` and `study.py` (the approved sheets' renders: toon bands, Freestyle ink, clips laid on the
figure). `Tools/Scripts/make-anime.sh build | check | render`: `make-humanoid.sh`'s form (Blender 5.2.0 headless,
8 threads); `check` builds into scratch and compares byte for byte (each model built twice, the same bytes, in any
order).
- **The models**, in `Assets/Models/anime/` (not packed, GM3-P50): `mannequins/human-<female|male>-<slender|average|
  strong>` and `parts/hair/long/human-female-average` (the springs' demo; the builder takes any woman). Each one mesh,
  one primitive, one material: the mannequins the palette slot `mannequin` (GM3-P46's warm light grey, lit `#e7e0d4`,
  as its own colour), the hair `hair` (the approved blonde, `#f7e6b1`); unhatched (`hatch` 0, GM3-P16), double-sided
  (GM3-P49), no texture coordinates (no face picture: GM3-P21). The pieces joined as the approved `.blend` builds them
  (head, neck, ears, torso, arms, legs, shoes, top, shorts), every piece's vertices, faces, weights and the face's custom
  normals exactly the approved `.blend`'s (all six bodies and the three women's hair, compared piece by piece); the ears'
  hollows and the shoes' soles kept as shapes in the one tone.
- **Skeletons:** a mannequin the game's 30 joints (the human body's of its sex, the same parents), the women with
  `bust.L` and `bust.R` on the chest (32); the hair the average woman's 32 resting where hers do and its 26 chain bones
  (`hair.back1`–`5` of four links, `hair.front.L`/`R` of three, each chain's first on the head), 58; plain bones until
  step 5 writes their extras (GM3-P50). The soles rest within 2 mm of the origin's plane.
- **Counts** (full detail): the women 102,768 triangles, 51,759 vertices; the men 103,568 and 52,159; the hair 45,368
  and 22,821. Files: the women 2,905,324–2,905,448 bytes, the men 2,927,192–2,927,276, the hair 1,296,008.
- **What differs from the approved sheets** (Blender's renders side by side, scratch `claude-work/gm3/step2/approval/`):
  one tone (no skin, cloth or shoe colours), no face picture (eyes, brows, mouth, blush), no hair on the mannequins (the
  skulls and the women's ears show, the men's short hair not in the family), no ink where materials meet (the top's,
  the shorts' and the shoes' own edges still draw); the poses the same.

**The lighten trial (GM3-P24; nothing of it ships).** The average woman with her hair and the average man at two
lighter tables of `detail.py` (scratch `step2/trial/`), against GM2's geared man at battle (16,686 triangles; 57,546 at
full):

| | full | battle-a | battle-b |
| --- | --- | --- | --- |
| the woman's mannequin | 102,768 | 10,528 | 15,248 |
| her long hair | 45,368 | 8,136 | 9,632 |
| the woman with her hair | 148,136 | 18,664 | 24,880 |
| the man's mannequin | 103,568 | 10,528 | 15,192 |

At battle size (the figure about 200 px tall, in the study's look) the lighter models differ from the full ones in
0.39–1.14 % of the silhouette, by 1.2–4.3 of 255 in mean colour, in 0.27–1.16 % of the pixels by more than 48; at twice
that size battle-a shows facets at the shoulders and in the bust's shading, battle-b hardly. At full, the trunk hidden
under the top is 22 % of a mannequin's triangles and the head 30 %: where a battle level saves most.

**The 34 clips on the bodies in the engine (findings for the bodies' rework and step 5; the clips not changed).** Each
mannequin played through every clip in the sandbox's figure mode (`play-figure.sh --dump --scene-file`, 60 fps), the
average woman with her hair as a garment, and skinned from the scene files as the engine skins; GM2's two average
bodies the same way for comparison. The ground (y 0, each body's soles at rest):
- Every mannequin's lowest point at most 2.0 mm under it in every clip (as GM2's bodies), but the three women in
  `meditate`: 10.6 mm (slender), 10.9 (average), 11.7 (strong) under, the right shoe's top on `shin.R` at 0.37 s (the
  men 2.2 mm there, GM2's woman 2.2). Where GM2's man (the clips' keyed body) has his lowest point down, the mannequins
  stand at most 0.4 mm over him (the average woman 4.2 mm in `death`). Style.md point 10's "shoes up to 5 cm off" isn't
  seen: GM2-P37's contacts are worked out per skeleton.
- The hand in the bust (point 10) isn't seen: no woman's left hand enters the top in any clip, nor any hand in a ready
  stance (in `guard`, `guard-hold` and `idle` the nearest stays 45–70 mm off it). The right hand does enter the top:
  `bow` at 0.6 s, the fingers 31–32 mm into the collar at the neck (the draw's anchor); `swing` at 0.05 s, the thumb
  17–22 mm into the waist (the hand on the hip); `thrust` at 0.117 s, 9–18 mm into the hip.
- The long locks (chains following the head, no simulation) pass through a forearm 10–20 mm deep in `bow`, `cast`,
  `crossbow`, `death`, `drink` (the left), `punch` (both), `stand`, `swing` and `swing-two-handed`, 0.4–2.8 mm in
  `hold-unarmed`, `strike` and `stunned`: what step 5's arm colliders are for.
- **The fit hands' fingers** (step 9's finding, 2026-12-05; answered by the user's Q17 and Q20 the same day, "Modelled
  closed, as GM2's" and "B: fingers stay put"): the rig has one `fingers` and one `thumb` bone per hand. GM2's mitten
  hands are modelled closed round a grip at rest, and the clips' finger values were keyed for them (Euler Z: `stand`
  `fingers.L` 25°, `fingers.R` −17°; the two-handed and crossbow holds ±85° with the thumbs ∓30°; `hold-bow`'s string
  hand −60°). The fit bodies' hands (four fingers of three segments, modelled open, each weighted rigidly to `fingers`)
  therefore hold a weapon in `stand` with open fingers, and at 85° fold at the knuckles only. By Q17 and Q20 the fingers
  and thumbs are modelled closed round a 14.5 mm grip at the hand socket's place (the thumb from the wrist's side beside
  the forefinger) and weighted to the hand bone, so the clips' finger values move nothing on the fit bodies (the rig
  keeps `fingers` and `thumb`), with no engine work; an empty hand is the same fist in every clip. The manager models
  the six hands again (the builder's `arm_mesh` and the arm's weights in `skeleton.py`) and they come in with step 5;
  step 2's bodies land with the open hands.

**Tests** (`Tests/Statventure.Tests/Anime/AnimeModelTests.cs`, 9 tests, 30 cases): the manifest makes exactly the seven
models at the full level into their places and every file in `Assets/Models/anime/` is one of them; the tones are
GM3-P46's and the approved blonde; each model one double-sided, unhatched, lit surface in its slot's tone with no
texture coordinates; the mannequins carry the game's skeleton (the women the bust's bones); the hair rests on the
woman's skeleton with its chains link by link; weights summing to one, no socket followed, the hair only the head and
its chains; the soles on the origin's plane, the lowest point a foot's; the three builds of a sex one detail and three
shapes. `HumanoidPackTests` leaves `anime/` out of the models packs' shares and `make-models-pack.sh` prunes it
(GM3-P50; `models.pak` unchanged). Mutations: the manifest's, the tones' and the pack test's filter by `mutate.py`;
each rule of the `.glb` files (a committed model rewritten with one rule broken), `make-anime.sh check` (a committed
byte changed) and the pack's prune (without it `models.pak` changes and the pack test fails) by a runner of the step's.
No reference picture of these models is in the tests yet, so step 6b's own shadows (O2) renew none of step 2's (the
comparison sheets are scratch).

### Step 7: `ForgeRules` (2026-12-05 and 06)

- **The rules** (`Game/Statventure.Game.Data/Forge/ForgeRules*.cs`, one class over `ForgeTables`, `new
  ForgeRules(tables)`, holding nothing but the tables' code maps and id lists): FE without reforge (GM6), the legacy
  items (never imported) and the tower's id edits (GM7), each function under its FE name in its summary. `ForgeRules.cs`
  the constants Q9 left to code, `levelCurve`, `rarityOdds`, `tierOdds`, `weightedIndex`, `pick`, `rollRarity`,
  `rollSlots`, `rollArmorSlots`, the id lists and JavaScript's number text (`String(n)`) for the texts; `.Parts`
  `partOptions`, `pickPart`, armour's two, `casterMakers`, the masterworks' makers; `.Generate` `generate`,
  `generateCaster`, `generateArmor`, `generateMasterwork`, `armCharacter`; `.Ids` `encode` and `decode` for the five
  grammars (regular weapons, staffs and wands, armour, weapon masterworks in the regular and the caster form, armour
  masterworks), the rune items (`rune-<id>`), the masterwork templates (`masterwork-<key>`) and the placeholders'
  `forge-weapon-…` and `forge-armor-…` (`TemplateSpec`); `.Totals` `totals`, `armorTotals`, `stats`, `price`,
  `casterPrice`, `armorPrice`, the matching maker and bonus, the rune prices; `.Texts` `statPrefix`, `name`,
  `description`, `effectText`, `runeText`, armour's name, description and texts, the masterwork description,
  `casterEffects`, `spellEffectText`, the caster's name and description, `describePart`, `matchingBonusText`; `.Items`
  `item(id)` (rune items, masterwork templates, placeholders, then the forged ids), `buildItem`, `buildArmorItem`,
  `buildRuneItem`, `buildMasterworkTemplate`, `buildTemplateItem`, `naturalWeapon`; `.Values` the records. No `item()`
  cache: an item is built on each call.
- **Draws:** a `Func<double>` (FE's `random` option), called once a draw in FE's order. The data library can't see the
  program's `IGameRandom` and `RandomPicks` (GM2-P15, "What exists"), so `ForgeRules` has `WeightedIndex` and `Pick` in
  FE's form: a pick from an empty list takes its draw and gives nothing, as FE's does (`RandomPicks.Pick` refuses an
  empty list). The game hands it `IGameRandom.Next`.
- **Numbers and words** as FE makes them: JavaScript's `Math.round` (`JsNumbers.Round`), `clampLevel` (0 and NaN as 1,
  floored, held to 1–200; a spec's level is whole), `||` where FE takes a falsy value as missing, numbers in texts as
  `String(n)` writes them, "−" (U+2212) for a minus and " · " between effects. `levelCurve` is the C library's `pow`, as
  V8's on Linux.
- **The built item (GM3-P54):** `ForgeItem`, a record per family: `ForgeWeaponItem` (staffs and wands too, with
  `Forged.Caster`; a caster masterwork that attacks as a melee weapon with its `AttacksAs`), `ForgeArmorItem`,
  `ForgeRuneItem`, `ForgeNaturalWeaponItem`, `ForgePlaceholderItem`; a masterwork template is its sample's family with
  no `Forged`. The old item's fields under their old names; `OwnEffects` the item's own spell effects as
  `forge.caster-effect` (a staff's or wand's merged `casterItemEffects`; a weapon's or armour's spellCost > 0 as one
  cost effect), `Masterwork` the masterwork's key (armour's too, which the old item has only in its details),
  `MasterworkTemplate` a template's key. No `effect` list: step 12 builds it.
- **Where the old code throws** on an id it decodes or options it takes (a TypeError: "Ported as it is" below), the port
  throws `ForgeRulesException`; the tests hold each such case to a throw.
- **The oracle** (seven modules, Node over FE alone, their shared helpers in `Tools/OldGameOracle/shared/forge-cases.cjs`;
  7.8 MB in all; each made twice byte for byte):

| Module | Cases | Size | Covers |
| --- | --- | --- | --- |
| `forge-ids` | 613 | 0.23 MB | every weapon type and armour type at the eight levels (generated, both sources); every masterwork; the edges of each grammar (levels 0, 201 and `007`, slot counts, unknown codes, a part where none is or none where one is, a maker or material out of place, runes beyond the slots or of one group, `s4` off Cherubim, Exium off an Exotic, the caster grammar's tiers, a caster masterwork in both grammars); ids that aren't forged (`-lv` artifacts, near misses of each prefix), placeholders, rune items, templates, `null`; `encode` on specs (the level held, the runes ordered) |
| `forge-items-weapons` | 5,200 | 2.97 MB | every (maker, material) option of each part once per type and slot (4,442), with the texts at each option's first case; every one-maker piece; each rune on each type (504); slots 0–3 filled; Mythilium where it decodes; the makers of no weapon part on each part (18 throws) |
| `forge-items-armour` | 5,525 | 2.79 MB | each material of the part's kinds by each maker of the category, once per type and part (5,121); every one-maker piece; each rune on each type (288); slots 0–2 filled; Vampiric pieces |
| `forge-items-casters` | 494 | 0.51 MB | per type each stone × maker (the three tiers by the first maker, one by each other), each handle × maker, each ink × maker; plain pieces at 1, 100 and 200; the caster masterworks at four levels and with other handles and inks |
| `forge-items-masterworks` | 243 | 0.45 MB | the 37 generated at Levels 1, 50, 100, 150 and 200; the 37 templates; Cherubim with 0–4 runes; Tidepiercer past 100 armour pierce; Exium and Mythilium on an Exotic's other parts; a rune of a fixed rune's group beside it; 11 placeholders; the 24 rune items |
| `forge-curves` | 239 | 0.22 MB | `levelCurve`, `rarityOdds`, `tierOdds` and the four natural weapons at Levels 1–200 and 0, −5, 201, 250, 1.5, 99.9, NaN; each type's plain piece at every level 1–200 (power, ratios, price); pieces and natural weapons whole past 100 and below 1; each type's plain id |
| `forge-generate` | 1,254 | 0.67 MB | `generate` and `generateArmor` over every type at the eight levels and both sources, no type with each caster share, each rarity, maximum, element and maker, level edges; `generateMasterwork` for each key; constant draws 0 and 0.999, and draws equal to a chance (a caster share, a rune fill chance, the epic rune's 20 %); `armCharacter` on 21 bearers at four enemy levels and the edges |

- **The forms:** a case's output is the whole old item (`full`: every field, the parts' texts, the matching bonus text,
  the own effects after the oracle asserted the masterwork's effects head the old list unchanged) or, for the bulk cases,
  a lean form (what changes with a part: name, rarity, price, shop, power, armour, ratios, element, the totals' non-zero
  keys; the description and the part's text at an option's first case), so no file passes 3 MB. A generated case's draws
  are recorded from a seeded mulberry32 and replayed by the tests' `ScriptedRandom`: the same spec and id, every draw
  taken (where the old code throws, the throw only: the port may throw a draw sooner).
- **The tests** (`Tests/Statventure.Game.Tests/Forge/ForgeRulesOracleTests.cs`, 11; the old forms written by
  `ForgeItemForms.cs`): the ids read and written (each decoded spec, its id again, forged or not, the template's spec,
  the rune, the masterwork template); the four item modules field by field (keys in any order but the resistances'); the
  curves (`levelCurve` within an ulp for other C libraries, the rest exactly) and the plain pieces at every level built
  from the oracle's plain ids; the generators on their draws; every masterwork and template naming its key; and three
  rules the data never reaches: the numbers in texts as the sheet's `SheetTexts.Number` writes them (held to V8 there) at
  every scale, `weightedIndex` with no weight above 0 (as `RandomPicks`), spell effects that add up to 0 dropped.
- **Mutations** (`claude-work/gm3/step7/mutations.json`, 168, written and checked by `make-mutations.py` there): every
  constant, curve, odds anchor, comparison and draw order, each grammar's checks, the totals' factors and sources, the
  prices, the texts' words, order and signs, the items' fields, the templates' sample, `armCharacter`'s hands and
  marks; 156 killed (six after the first run: cases where a draw equals a chance, Tidepiercer past 100 pierce, and the
  three rule tests above; FE's `doubled` flag on the effect texts, which nothing passes, dropped instead of covered).
  12 can't differ: with any data, `clampLevel`'s 0 (the clamp makes it 1 too), `armCharacter`'s line 1752 and the off
  hand the armour loop reads ("Ported as it is" 7), a part's merged bonus keeping a 0 (its text skips a 0 as a missing
  value), a matching maker of one part (every regular type has two or more); with the game's data, a cap above legendary
  (the odds have five rarities and no natural material is above legendary), the code maps' order on a repeated code
  (step 3's checks refuse one), a maker by a shape's second role (the one such shape, the staff shaft, is a head too, and
  every maker of handles makes heads), the first part's element winning (one material has an element, a string, and no
  type has two), base power below 1 (the lowest is 2, and nothing lowers it), `totalArmorPct` in the armour prefix (no
  entry sets it) and an Exotic weapon's rarity (its main part is Exium, itself exotic).
- **Ported as it is** (the old game's, each held by the oracle; reported, nothing changed):
  1. A regular weapon whose second or third part is by a maker of no weapon part (Institute of Magic, Church of Talos,
     Vampiric) decodes, and its totals throw (FE 500: the maker has no `effect`); the main part by one builds. The port
     throws too. A mod's maker who does make weapon parts and has no `bonus` adds nothing (2026-12-23), as the Help of
     `forge.maker`'s `bonus` says.
  2. A caster masterwork's key in the weapon masterworks' regular grammar with slots 0–3 throws (FE 1485: a caster
     masterwork has no `parts`); with `s4` it is refused.
  3. Decode checks neither that a regular weapon's maker makes the part's shape nor that it works the material (only
     the material's roles); armour decode takes any material of the part's kinds by any maker of the category, Outlaw
     on a fine material and a crude one by another maker included; Mythilium decodes on a regular weapon's head or body;
     a masterwork id may carry a rune of its fixed rune's group (the fixed one isn't in the id).
  4. A placeholder's `~exotic` is taken as its rarity (only `~masterwork` is refused, FE 1560). **`lootOnly` works**
     (2026-12-23; FE never read it and named Outlaw, who alone has it in the game's data): no shop sells a piece with a
     part by a maker marked so (weapons, armour, staffs and wands), no anvil offers one, no masterwork is made with one
     but by its own main maker, other makers' loot has none (as it never had Outlaw's), and a piece whose main part is
     theirs is "Looted only (<the maker's name>)". Outlaw by name stays where it is about him: the crude materials only
     he works and the fine ones he never gets (`onlyOutlaw`, `noOutlaw`), and a masterwork's id that names him, which
     isn't read while he has the mark. A masterwork's id that names another marked maker is read, so what a hero had
     before a mod marked them stays theirs. A masterwork whose own `mainMaker` is marked is offered if it has a
     `shopOffer`: the offer is the modder's word.
  5. `generate` with a fixed maker that makes none of a fixed type's main part (Boreal Bolt on a longsword) throws (FE
     376–377: `pickPart` finds nothing); a staff or wand with an element no stone has is made and then can't be encoded
     (no maker): the port throws in `generateCaster`.
     Without an element, a maker of jewels or gems whom no stone lists (only a mod's) isn't drawn (2026-12-23).
  6. Every masterwork has a main maker, so the old rule for one without (`masterworkMainMakerOk`) is unreachable with
     the data; ported.
     A mod's staff or wand masterwork without a main maker is made by any maker of its jewel or gem who cuts such a
     stone, and its id read with any maker of that part (2026-12-23); its main maker may be one who makes no staffs.
  7. In `armCharacter`, a two-handed new primary put in the off hand too when another weapon placeholder was there (FE
     1752) is always replaced by that placeholder's own forged piece a few lines later; ported, so the armour loop
     (1766) reads the off hand as it then is, which is never an armour placeholder after a change.
  8. A masterwork no maker can make (a part whose role nobody works, a type another mod made into something else) is a
     `ForgeRulesException`, and its template's id is no item; it ended in other errors. A weapon type may have no second
     part: its masterwork's id has "x" there, which FE's grammar took for the third part alone. An element rune that
     names no element gives armour no resistance.
  9. A masterwork that attacks as a weapon without two scalings, or as a staff or wand, keeps its own attacks (its check
     refuses it).
  10. A new type of staff or wand by another name than "staff" and "wand" (a mod's "sceptre") still can't be read from
     an id (the grammar names the two): such pieces stay off the shelves, and nothing tells the modder.
- **For the later steps:** step 12 builds a forged item's `effect` list (GM3-P54) and is the lookup `armCharacter` takes
  (combat.js 1390 hands it `getItem`); `Item` throws `ForgeRulesException` on the ids of "Ported as it is" 1 and 2,
  where the old `getItem` met a TypeError; `SpellEffectText` labels the casters' effects. Steps 15–17 have the texts
  (`Name`, `Description`, `DescribePart`, `MatchingBonusText`, `EffectText`, `RuneText`, `ArmorRuneText`) and the
  prices; the catalogue's forging is `Generate`, `GenerateArmor` and `GenerateMasterwork` with fixed options (maker,
  rarity, element, type) and `PartOptions` for the parts. Step 8: the Help of `effect.spell-cost-percent` has the sign
  backwards (app.js 2387: `cost × (1 − total/100)`, a positive amount a discount).

### Step 8: artifacts, key items and the effect kinds (2026-12-05 and 06)

- **The oracle** (`Tools/OldGameOracle/modules/artifact-rules.cjs`, GM3-P56; in the old game's page, as the race rules):
  eight parts over the old files and functions as they are (`artifacts.json`, `key-items.json`, `races.json`, `app.js`,
  `combat.js`, `forge-engine.js`, `shop-engine.js`), its crafted inputs in `Tools/OldGameOracle/cases/artifact-cases.json`
  (written once by a scratch script from the effect records' fields, kept by hand since): the catalogue as `parseItemFile`
  and `loadConsumables` made it, with each artifact effect's `artifactEffectLabel` and the race and class names it read;
  the 37 masterworks' effects with their labels; 1,519 crafted effects' labels (every kind, its amount negative, zero, in
  tenths' halves and past 10²¹, each other field varied, defaulted, unset and empty, the tiers' and summons' ends, the
  forge's branch); the five masterwork artifacts at Levels 1–200 through `getItem`, eleven levelled ids read and eleven
  levels made into ids (`masterworkArtifactIdAt`); the fold (`calculateArtifactEffectsUncached`, the worn artifacts,
  purse and class levels stubbed) of each artifact alone, in 85 pairs and in 36 crafted wears (every summed kind, the
  kept modifiers, Treasure Seeker at three levels with five purses, the Relic Warden's class level about 4); the weapon
  and spell modifiers (11 weapon types × 5 kinds, 48 spells × 4 kinds); `parseItemFile`'s refusals on 127 crafted entries
  (one rule broken at a time, and the edges) and `loadConsumables`' on 17 (through a `fetch` stub, restored after). 8
  cases, `Reference/old-game/artifact-rules.json`, 0.99 MB.
- **The records** (`Game/Statventure.Game.Data/Items/`, all v1; the folders, prefixes and word lists in `ItemNames`):
  `item.artifact` at `data/items/artifacts/<id>` (name, rarity, priceSilver, priceRamp, description, effects, ramps,
  shopAvailable, automaticDrop, catalogueAvailable, playerSellable, droppable, shopOffer, order) and `item.key-item` at
  `data/items/key-items/<id>` (name, rarity, description, priceSilver, catalogueAvailable, playerSellable, droppable,
  automaticDrop, order); the helpers `item.artifact.ramp` and `item.shop-offer`. What a modder meets (GM3-P56): the old
  ids are the entries' names, their starts `artifact-` and `key-item-` the kinds' name rules (`ArtifactNameRule`,
  `KeyItemNameRule`: one segment, the start and more); the rarity a select of the seven, in small letters; `order` 10,
  20, … in the old file's order (the catalogue lists by it, the same number by id: `ItemCatalogue`); every flag the old
  loaders read as `!== false` true when absent, with `playerSellable`, `droppable`, `shopOffer` and the key item's
  `automaticDrop` saying in their `[Help]` that their rule comes with a later milestone's (the shops', GM6; the loot's).
  `item.shop-offer` has the same fields as step 3's `forge.masterwork.shop-offer` (region, settlement, item, quantity);
  the shops' milestone (GM6) may fold the two. Left out: an artifact's `look` and `placeholderArt`; a key item's `type`
  (always `key-item`) and `shopAvailable` (the old loader refused any but false; the converter does too).
- **The ramps' shape:** `priceRamp` is the old pair as it is (the prices at Levels 1 and 80). An effect's `ramp` and
  `rampDecimals` move off the effect, whose union the races and the forge share, to the artifact's `ramps`, a list of
  `{effect, ramp, rampDecimals}`: `effect` the effect's place in the list (from 0), `ramp` the old object as it is (each
  ramped field, `amount` or `strengthPercent`, with its values at Levels 1 and 80), `rampDecimals` 1 or 2 (not set: 1, as
  `rampDecimals || 1`). The checks hold a ramp to a masterwork artifact, an effect it has, once each, the fields the old
  rule ramps.
- **The `effect` union v2** (GM3-P28, GM3-P55, GM3-P56; `Effects/ArtifactEffects.cs`, `EquipmentEffects.cs`): 103 new
  subtypes after GM2's 23 (tags 24–82 the artifacts' loader's kinds in its order, 83–126 the old weapons' and armour's
  loader's and then the masterworks' in the order `MASTERWORKS` names them), 126 in all, with Turning Seasons' two parts
  (`effect.turning-seasons.season`, `.timed`). Each field is one the old code reads, under its old name, with the old
  default where the old rules agree on one; a number the old rules read differently when absent is optional (not set:
  absent; a low-HP summon's strength, an optional Mana or Armor share), and Critical Chain's `maxAmount`, which the old
  battle reads as Infinity in one place and 300 in the other, is not set when absent ("Game inconsistency" in
  `Docs/Notes.md`). `spell-cost-percent` v2 adds `minTier`, `maxTier`, `summonOnly`, `categories`, `excludeElement`;
  `spell-power-percent` v2 `maxTier`, `categories`, `excludeElement`; both v1s frozen with their `Upgrade()`, which keeps
  every field and limits nothing. Its `amount` Help said "added to the Mana cost"; the old rule takes it off
  (`artifactSpellModifier`, the label's "reduction"): corrected to "taken off the Mana cost (below 0 makes spells
  dearer)", the rule unchanged. The six kinds of the old weapons' and armour's loader that no item has had since the
  forge (`spell-add-element`, `damage-percent-vs-slower`, `bonus-basic-attack-percent`, `golden-apex-choice`,
  `weapon-crit-percent-vs-class`, `restore-mana-on-elemental-hit-percent`) are records whose rule is the battle
  milestone's, as their `[Help]` says; so are all the battle's kinds (GM5).
- **The labels** (`Effects/EffectLabels.cs`): `artifactEffectLabel` (app.js 3786–3925) for every kind, the 110 it names
  and the races' 16 others by their type string, with the tiers' and summons' ends; numbers as the old one writes them
  (`formatValue`, JavaScript's `String`, `toFixed(1)` exactly: `JsValues`); the races' and classes' names from
  `EffectLabelNames` (an id with no name shows as the id). A `spell-cost-percent` or `spell-power-percent` with
  categories or an excluded element is the forge's text (`ForgeRules.spellEffectText`, step 7's), which
  `EffectLabelNames.SpellEffectText` gives: step 12 passes it; without it the label throws. Not ported here (the forge's).
- **The loaders** (`ArtifactLoading`, `KeyItemLoading`): an artifact as `parseItemFile` left it (the name trimmed, its
  first letter a capital; the rarity in small letters; each effect with only the fields the artifacts' loader kept (since GM7 step A7 a percentage on spells keeps all its limits:
  the old loader dropped five that no old artifact has), its
  weapon type and element trimmed and in small letters, "meele" read as melee, race ids slugified once each; a masterwork
  artifact the Level-80 copy); a key item's name trimmed (its first letter as written). The records hold the files as
  written; the catalogue (`ItemCatalogue.Load`, strict, and `Read`, the checks') gives them by id in their order.
- **The masterwork artifacts** (`MasterworkArtifacts`): `At(baseId, artifact, level)` is `masterworkArtifactAt` (each
  ramped field on the straight line through its Levels 1 and 80 values, rounded to its decimals; the description's
  `{amount}`, `{amount2}` and `{strength}` filled, "NaN" for an effect it hasn't; the price ramp to the nearest 100, not
  below 0), its id always `<base>-lv<level>`; the catalogue's plain id is the Level-80 copy, as `getItem` gave it.
  `ParseId` reads `<base>-lv<1–3 digits>` at Levels 1–200 (`-lv007` is Level 7), `IdAt` makes the id of any number
  (clamped to 1–200 after `toInteger`, NaN as 1).
- **The fold** (`ArtifactFold`, GM3-P56): `Of(worn, walletSilver, relicWardenLevel)` is `calculateArtifactEffectsUncached`
  in its order into `ArtifactSheetTotals` (grown to every field of the old totals: the weapon, armour, evasion, accuracy,
  spell cost and power, trap limit, the modifiers kept aside); Treasure Seeker's Luck counts whole Platinums of the purse
  (`floor(wallet / 10000 × amount)`); a Relic Warden of class level 4 or more has the attributes' three totals × 1.1.
  `WeaponModifier` and `SpellModifier` are `artifactWeaponModifier` and `artifactSpellModifier`. GM2's sheet doesn't read
  the new fields yet (step 12 wires `SheetContext.Artifacts`): its tests pass unchanged.
- **The checks** (G4; `ItemArtifact`, `ItemKeyItem`, `ItemChecks`): what `parseItemFile` (3364–3535) refused, at the
  field: a name; a whole price of 0 or more; a ramp or price ramp only on a masterwork artifact, a price ramp two whole
  numbers; each effect a kind the artifacts' loader took (65), a finite amount, a stat among the eight, the low-HP kinds'
  threshold and summons, a weapon type on the weapon kinds and an element on the spell kinds and the two element kinds
  only, among their words, race ids, `ARTIFACT_EFFECT_FIELDS`' percentages (0–100) and turns and counts (1–20), a tier
  1–10; a shop offer's three ids and whole quantity. A key item: a name and a whole price. Duplicate ids can't be (an
  entry is its id). Where the port parts from the old loaders on purpose (`ArtifactRulesTests` holds each as a
  difference): a rarity in capitals or padded, which the old loaders made small (and the artifacts' trimmed), is refused
  by the select; an empty weapon type or element, which the old artifacts' loader refused, is none (the record can't tell
  it from absent); an empty category list, which the old label took to the forge's branch (`[]` is true), is none (the
  forge's tables never write one, FE 695).
- **The masterworks' effects** (GM3-P44): `forge.masterwork` v1's field 5, `effects` (a list of `effect`), the fields
  after it one number on; the converter (`OldForgeTables`) reads each effect into its subtype (a member no field has is
  refused), `ForgeOldForms` writes it back; the 37 data files, the layout and the three fixtures rewritten in place. 48
  effects on 36 masterworks (Plasma Blade has none), 45 kinds.
- **The data** (`Assets/Data/data/items/`, 90 files) is the converter's (`Tests/Statventure.Game.Tests/Items/
  OldItemFiles.cs`, with `OldEffects` for the effects) output, written with `STATVENTURE_ITEM_DATA=write`
  (`ItemDataTests`); a key it doesn't know is refused. The races' 28 files and the 37 masterworks' are written again with
  the union at v2 (`STATVENTURE_RACE_DATA=write`, `STATVENTURE_FORGE_DATA=write`), and with them GM2's two copies of race
  files, the live views' nine and the assembly's human (`STATVENTURE_LIVE_VIEWS=write`, `STATVENTURE_ASSEMBLY_LOOKS=write`;
  GM3-P59). `make-data-pack.sh` packs it all into `data.pak` (686 entries).
- **Comparing with the old objects:** a record can't tell a member written at its default (`turns: 2`, `amount: 0`,
  `target: null`) from one left out, and the old rules read the two alike; both sides are compared with the members at
  their field's default left out (`OldEffects.ToOld` and `Comparable`), keys in any order (`ForgeOldForms.Difference`).
- **The tests** (`Items/ItemDataTests.cs`, `ItemRecordTests.cs`, `ArtifactRulesTests.cs`; the editor's
  `Editor/Game/ItemKindTests.cs`): the committed data is the converter's output; each artifact and key item, written back
  in its old form apart from the converter (`ItemOldForms`), is its old entry; the orders; the 90 records pass their
  checks; `data.pak` holds them. Against the oracle: the catalogue as the old loaders made it, each label of the 85's and
  the masterworks' effects, the 1,519 crafted labels (the forge's branch through a given `SpellEffectText`, and throwing
  without one), 110 kinds labelled; the five masterwork artifacts at every level, the ids read and made; the fold on its
  206 wears, exactly; the modifiers; each loader refusal, the port refusing the same entries by the converter, the name
  rule or a check, but the listed differences. The fixtures: an artifact holding one of each of the 126 effects with
  ramps and a shop offer, the game's Second Wind Artifact and Shadow Crystal; GM2's race fixtures read as v2 with every
  effect kept. In the editor the game's 90 entries are of their kinds and named by their ids, a mod's artifact opens in
  the form (its rarity a select, its checks at their fields) and New entry offers the two kinds; `Assets/Data` holds the
  items only directly in their two folders (`LookDataTests`); the entry list's goldens with `data/items` recaptured
  (list-marks 880 px tall). What the oracle can't show has tests of its own: a forge text given with a small first letter
  gets its capital (the forge's own begins with its sign); an amount that isn't a number counts as 0 in the fold and the
  loader still cleans a rarity in capitals (neither can be written in a record's JSON); an effect's numbers are finite;
  JavaScript's `String`, `toFixed(1)` and `formatValue` at their edges (`JsNumberTextTests`); a falling price ramp and
  the ramps' decimals (`ItemRecordTests`). Mutations (`claude-work/gm3/step8/mutations.json`, 115): each label rule
  (the forge's branch, the signs, the ends, the "and", the names, the defaults the old `||` gives), the number texts,
  the masterwork artifacts' ramp, price, description and ids, the fold's sums, Relic Warden and Treasure Seeker, the
  modifiers, the loaders' cleaning, each check, the catalogue's order and strictness, the name rules and the two
  `Upgrade()`s; 114 killed (eight of them after the oracle's three label cases and the tests above were added), one
  equivalent: the weapon modifier's exact type compared in small letters, which the mechanical comparison implies
  (`normalizeWeaponType` makes both small first).
- **For steps 7, 12 and 15–17:** step 7's `ForgeRules.SpellEffectText` is the labels' forge branch (`EffectLabelNames`);
  step 7's built items hold no effect list, step 12 builds it from `forge.masterwork.effects` and the casters' effects as
  `spell-cost-percent` and `spell-power-percent` v2 with their categories (GM3-P54). Step 12 wires
  `SheetContext.Artifacts` to `ArtifactFold.Of` with the worn artifacts (`ArtifactLoading.Load`, a levelled id through
  `MasterworkArtifacts.ParseId` and `At`), the purse's worth (`ShopRules.walletValue`) and the Relic Warden's level, and
  gives the labels the races' and classes' names; `item-rules` doesn't measure again what `artifact-rules` does. The
  screens (15–17) show `EffectLabels.Label` for an artifact's effects and the masterworks'.

### Step 23: the scroller's end as Chromium's; three-vrm and three.js credited (2026-12-06)

GM3-P53, GM3-P57, GM3-P58; the rule written out in `Docs/Compositing-Port.md`, "Where a scroller ends".
- **The scroller's end:** a scroller (and the page) stops at Chromium 152's largest offset,
  `PaintLayerScrollableArea::MaximumScrollOffsetInt`: its contents (the scrollable overflow, at least the padding box)
  and its visible size (the padding box less its scrollbars) each made a whole number of device pixels first
  (`SnapSizeToPixel` from the padding box's place, `ToRoundedSize`), then the one taken from the other
  (`LayoutBox.MaxScrollOffset`, with `LayoutUnit.RoundToInt` and `LayoutUnit.SnapSizeToPixel`; `UiDocument.LayoutMaxScroll`
  returns it, and every scroll is clamped to it). Before, the engine rounded the difference of the unrounded sizes, a
  pixel off Chromium's wherever the two sizes' fractions round apart: the game's About at its end with three-vrm's row,
  3607 against 3606 at 1×. Measured first on a probe page in Chromium (390 offsets at five scales: this rule all, the
  engine's old one 89 wrong). No comparison of the engine's, the editor's or the game's moved with it (the table in
  Compositing-Port.md); two differences found beside it left to the manager (`Docs/Game-Plan.md`, "Engine items the
  port will meet").
- **The credits:** three-vrm 3.6.1 (the spring step, `SpringSolver.cs`) and three.js 0.187.0 (the formulas,
  `SpringMath.cs`, whose head now carries three.js's MIT licence in full, GM3-P58) are rows 38 and 39, after Chromium,
  each with its copyright line and its licence text, `licenses/three-vrm-LICENSE.txt` and `licenses/three.js-LICENSE.txt`
  (taken byte for byte from the tags `v3.6.1` and `r187`, the same bytes as the pinned npm packages'), shipped in all
  four packages and covering `Statventure.dll` (`Tools/Packaging/licenses.txt`; `Docs/Packaging.md`, step 4 and step 3's
  shipped set). The listings made again by `check-packages.sh --listing`. The
  captures made again by their scripts in a headless cage (`credits`, `credits-end`, the editor's `about` and
  `about-end`, the game's `about-top-dark`, `about-top-light` and `about-end-dark`, at 1 and 1.65; the splashes came out
  the same bytes): the tops differ from main's only in the scrollbar's thumb, the ends by the two rows' lines;
  `game-screen-about-end-dark@1` 0 pixels past 12 levels on both drivers (with three-vrm's row and the old end,
  29,741), at 1.65 160 and 159 (lavapipe, GPU).
- **Tests:** `Ui/ScrollEndReferenceTests.cs` (43): three pages in Chromium's main frame, `scroll-end-fractions` (72
  scrollers, boxes and contents a whole pixel plus a fraction, at whole and half pixel places), `scroll-end-kinds`
  (borders, padding, `auto` and `scroll`, overflows under a pixel, content shorter than its box, a box under 1/16 device
  px, both axes) and `scroll-end-page` (the page itself), every scroller scrolled past its end, at 1, 1.25, 1.5, 1.65,
  1.75 and 1.65 × 1.2: every box, each scroller's `clientWidth`, `clientHeight`, `scrollWidth`, `scrollHeight` and the
  offset it stopped at exactly as Chromium's, the pictures at 1 and 1.65 within the paint fixtures' limits.
  `make-scaled-layout-references.sh` takes a fixture list as its third argument, as the paint script does. 10731 + 1489
  = 12220 tests on the GPU and on lavapipe (43 new); the end-to-end flow 639 of 639 on the GPU (454 s).
- **Checked by breaking:** 26 mutations (`claude-work/gm3/step23/mutations/`: `scroll-end.json`, 18; `rows.json`, 8),
  21 killed: the rule's two sizes, their rounding and snapping each way, and each credits row left out, its copyright
  line wrong, its text's name wrong, its text not listed (three-vrm's and three.js's); `SnapSizeToPixel`'s pixel for
  any size above none only after the kinds page gained a scroller under 1/16 device px. 5 standing, explained in
  Compositing-Port.md: four that can't differ, and the old rule through the game's screens, whose ends it gives alike
  today.

### Step 6: the tones and the ink for new-style models, their own shadows (6b) and their glow (6c) (2026-12-06 and 07, the branch `gm3-step6`)

The engine's rules, its harness and its measures are written out in `Docs/Renderer-3D.md` ("New-style models, how
they're drawn", "Own shadows, how they're made", "New-style glow, how it's made", "New-style models in Blender"), with
M6's decisions amended there for new-style models (Cel shading, Hatching, Glow, Shadows, Ink lines).
- **A new-style model** is one drawn with a new-style palette (`Palette.NewStyle`): each slot's lit and shadow tone (no
  mix toward the ink; GM3-P14), its own band edge in each draw and a hard highlight following the view (`Shine`: colour,
  roughness, threshold; GM3-P15; the harness builds the engine's formula in shader nodes, not EEVEE's Glossy BSDF), its
  own glow (colour × strength), no hatching by the material flag (`hatch = 0`, which every new model carries: step 2's
  mannequins and hair, the test item; GM3-P16), the new-style ink and lines where its materials meet (O1), and its own
  shadows (O2). Old-style palettes (GM2's models) draw exactly as before. Nothing in the game draws a new-style model
  yet: the item and armour models and their palettes come with steps 9, 13 and 18.
- **The ink** (O1): `render.style` v2 with `newStyleInk` (a v1 style reads with the study's `#43282a`), the game's
  look `render/styles/game` written again with it (`data.pak` made again) and `look.py`'s two looks carrying it; GM2's
  ink and every other number of "Ember, hearth" unchanged. `#43282a` is the study's ink on the fit models and the
  samples (`Docs/Game/Style.md`, "The palettes": the man's; the elf's is `#4a2a2c`), for every new-style model by the
  user's Q25; old-style models keep the view's ink. The lines where materials meet are Freestyle's material boundaries,
  at the inner width.
- **Ink widths per kind of view** (GM3-P17): a view's style carries its own widths (`View3D.Style`), so each kind of view
  (portraits, battle, item pictures) takes its numbers when the step that shows it chooses them; the reference scenes
  use the study's 2.3 and 1.25 px.
- **Own shadows** (6b, O2): one sharp 2048² map a view (16 MiB, made only when something in the view receives its own
  shadows) round the groups of the new-style items, every caster of those groups in it; the lookup moved as EEVEE moves
  it (out along the triangle's normal and toward the sun by Blender's shadow texel radius at the point), at least 0.6 of
  the map's texel: thin locks shadow the hair under them as in Blender ("care for thin hair"). Old-style figures receive
  none, as M6 decided and the user's Q26 kept; an item drawn new-style in an old-style hand receives its whole group's,
  the hero's body, garments and shield casting on it (Q27).
- **The glow** (6c; Q28, GM3-P60): a new-style model's glow is step 9's (`compose.py`): its glowing parts drawn again
  with everything else black (held out only by what lies in front of them, their own model's other parts included),
  taken as sRGB and blurred as Pillow at the view's spread and 0.3 of it, and screened in 8-bit levels over the whole
  view after the lines (`render.style`'s `newStyleGlow`, field 16 of v2, 11 px by default; "Ember, hearth" 14). The
  spread is 4.7 times the view's outline, the ratio of step 9's sheets (the user's Q30, 2026-12-07): a view that shows
  new-style items sets its own by that rule (steps 9, 13 and 18's too), as it sets the ink's widths. Over a thin
  glowing stroke the engine's halo is half a level under Blender's on average (1.5 levels off; a large gem's 0.03):
  Blender's film filter spreads a thin stroke's coverage wider than the engine's four samples, and the sRGB encoding
  before the blur makes the spread coverage brighter; left as it is (the manager, 2026-12-07). The harness lays its
  references on by the same rule (`render_new_style_glow`, `compose_glow.py`'s `screened`). The lizardman's glow and every
  old-style model's are as they were (a fix to it made earlier in the step, a glowing node's other materials holding its
  glow out, was taken back for GM3-P60: GM2's references never moved with it).
- **The references** (`NewStyle` in `Scenes3D.cs`, 18 Blender files): the test item `new-style-item.glb` (`make_models.py`:
  a sceptre in the role slots `gem`, `wrap`, `main.trim`, `main`, its flanges shadowing the grip and the head, the gem
  glowing) in three views (perspective, turned, orthographic) and beside GM2's shapes (each model its own ink), the fit
  woman with her long hair (step 2's `Assets/Models/anime/`, read in place) from the front and from behind, in
  `tones.json`'s tones with Style.md's bands, and the test blade `new-style-blade.glb` (a rune of three glyphs glowing on
  each dark flat face, inside the blade's outline, in step 9's Boreal tones) in perspective, crossed in front by an
  old-style sword of its group (the glyph's glow held out there, the halo over the sword, the sword's shadow on the
  blade) and orthographic; all under M6's limits on both drivers, none changed (the shadows' comparison: at most 8
  stray edge pixels where 10–15 are allowed, at most 4 inside off by more than 16, the shadows' difference left over
  1.1–9.3 % of M6's 10 %). Two faults of the harness found by them
  and fixed: one holdout for every material left Freestyle no material boundary to draw, and the importer's hidden bone
  shape, linked into the new-style collection, showed as a sphere in a skinned model's ink.
- **Tests:** `NewStyleTests` (each model's ink by its style, beside each other; the lines where materials meet only on
  new-style models; a material's band in every place it decides; no highlight in shadow; the highlights' size Blender's
  on both devices; Blender's texel radius in perspective and orthographic views; a convex model doesn't shadow itself;
  the new-style glow changes nothing farther than its reach, an old-style glow and the particles behind a model among
  it; its spread the style's times the device scale), `View3DMemoryTests` (the own map only for new-style views, 16 MiB,
  given back), `RenderStyleTests` and `FigureModeTests` (the new fields, v1's fixture read, the look file's keys), the
  reference scenes; `ModelPackTests` counts the two new test models.
- **Reported to the manager with pictures** (`claude-work/gm3/step6/approval/01`–`04`) and answered by the user on
  2026-12-06 (Q25–Q28, "Questions from the steps"), all as recommended: the ink `#43282a` for every new-style model;
  old-style figures unchanged; an item in an old-style hand shadowed by its whole group; a new-style glow by step 9's
  rule, built here as 6c (GM3-P60). 6c's comparison picture for the manager, `approval/05-glow-6c.png`, seen by him
  on 2026-12-07 (the engine's glow and Blender's with step 9's rule alike to the eye in all four scenes); the spread
  asked of the user with `approval/06-glow-spread.png` (the game's look at 7, 14 and 21 px) and answered on 2026-12-07
  (Q30): 4.7 times the view's outline, 14 px in the game's look.

### Step 12: the item rules and the gear in the save (2026-12-11, the branch `gm3-step12`)

- **The gear** (`Game/Statventure.Game.Data/Actors/ActorGear.cs`, GM3-P30): `actor.gear` v1 (`[NotAPackKind]`: `items`,
  the old `inventory`, an id once for each copy, a worn item still in it; `equipment`, the record `actor.equipment` v1
  with the five slots `primaryHand`, `offHand`, `armor`, `artifact1`, `artifact2`, each an id or none, a two-handed
  weapon's id in both hands; `favourites`, each id once) as field 12 `gear` of `actor.sheet` v2. `ActorSheet.V1` is
  version 1 frozen (fields 1–11), its `Upgrade()` leaving the gear unset.
- **GM3-P30 as amended (the manager, 2026-12-11):** the gear field is nullable, unset meaning empty gear (`ActorSheet.GearOrEmpty`),
  and `save.game` stays at v2. Freezing `save.game` v2 as `SaveGame.V2` doesn't keep v2's layout signature either: a
  frozen version's nested record fields are the current types (`RecordFamily.Of` refuses a past version as a field's
  type: "records are read and written as their current type"), so v2's signature would write the hero's default with
  the new non-null gear and change. With the gear's default null, the writer leaves it out (`RecordLayout.cs` 100–101) and
  `save.game` v2's signature and its committed fixtures are as they were; a GM2 save (`actor.sheet` 1 in its `$types`)
  reads and upgrades as before and opens with no gear. A save written now names `actor.sheet` 2 in its table (and, with
  gear, `actor.gear` 1 and `actor.equipment` 1). Fixtures: `actor.sheet/geared` and `save.game/ser-alrik-geared`, both
  forms; the layouts `actor.gear.txt`, `actor.equipment.txt` and `actor.sheet.txt` (version 2 added).
- **On open (GM3-P31):** `SheetCorrection.Correct` keeps the favourites each once and leaves out an empty id (the old
  `normalizeCharacter`, `app.js` 1442–1444; the old renames of retired potions and tomes are the old saves' and not
  ported); `SaveGame.Corrected(items, context)` then empties, silently, each slot holding an item the hero's race can't
  wear (`ItemRules.EnforceRaceRestrictions`, the old `enforceRaceEquipmentRestrictions`, 3027), the item left in the
  pack, an id the data doesn't know left where it is (Q11). `GameSession` reads the item rules and the races once from its
  data (`ItemRules.Read`, `RaceCatalogue.Load`; none without data, and then only the numbers are corrected) and logs
  `<slot or file>: items the race can't wear taken off as the old game did` when a slot was emptied, beside Q45's line.
- **The checks (GM3-P31)** on `actor.gear`: an id worn in more slots than the pack holds copies of it is refused at
  `equipment.<slot>` ("<id> is worn in 2 slots but carried once", "… in 1 slot but not carried"), the copies counted as
  the old `requiredEquipmentCounts` with the data (a two-handed weapon in both hands one copy) and, checked alone, the
  same id in both hands counted once; an off hand holding a two-handed weapon the primary hand doesn't is refused with the
  data ("the off hand holds the two-handed <id>, which the primary hand doesn't"). Unknown ids pass. A character file
  refused shows them after "That file is not a valid character save: ".
- **The rules** (`Game/Statventure.Game.Data/Items/ItemRules*.cs`, one class over `ItemCatalogue` and `ForgeRules`;
  `ItemRules.Load` strict, `ItemRules.Read` as the checks read the data): `Get(id)` is the old `getItem` (3712–3715): a
  catalogue artifact (a masterwork artifact's plain id a Level 80 copy), a key item, a levelled masterwork artifact
  (`<id>-lv<level>`, step 8's `MasterworkArtifacts`), a forged piece, rune item, masterwork template or placeholder
  through `ForgeRules.Item` (an id the forge throws on is none here); `Unavailable(id)` the old `unavailableItem`
  (3717–3733). A `GameItem` carries the old item's fields and the built `ForgeItem`, `ItemArtifact` or `ItemKeyItem`. A
  forged item's `effect` list (GM3-P54): its masterwork's (or template's) `effects`, then its own forge effects as v2
  `spell-cost-percent` and `spell-power-percent` (`ItemRules.ToEffect`; `ToCasterEffect` back), whose label goes through
  `ForgeRules.SpellEffectText` (`EffectLabelNames.SpellEffectText`). The values (479–483, 1192–1325, 3605–3705): power,
  the armour a weapon reads outside battle, accuracy, the crit rating's terms and chance, the worn equipment's defence,
  its caps, HP percentage and Speed lock, a forged armour's value; the equip rules (3019–3036, 4036–4133, 4233–4245): the
  slots, the race's restrictions, Limitless's level rule (off, GM3-P32), two-handed weapons, the copies counted, the
  five refusals' and the success's messages, unequipping, the favourites and their messages, the buttons' words; the
  texts (3686–3780, 3929–4034, 4431–4438): the kind, category, type and rarity labels, "Level N required", the purchase
  and sale prices, `forgedAvailability`, the description with its power, the crit chance's title, the crit damage and the
  details' rows. The classes' terms are GM8's (0 now, as the old empty class totals), the battle's GM5's. The helpers
  (GM3-P34, `Items/ShopRules.cs`): `walletValue`, `walletFromValue`, `salePrice`, `formatPrice`, `critChanceFromRating`,
  `criticalMultiplier`.
- **The seams:** `ItemRules.Context(context)` fills `SheetContext.Artifacts` (step 8's `ArtifactFold.Of` over the worn
  artifacts, with the purse's worth for Treasure Seeker; the Relic Warden's level 0 until GM8) and `.Equipment`
  (`EquipmentSheetTotals`: Speed lock, HP percent, the defence caps and the equipment's defence, now given the context
  too: `DefenseFor(values, context)`). The screens take it with their steps (15, 16).
- **Left for later:** `forgedAvailability` names a shop offer's settlement through `SettlementName` (none until the
  world's milestone, so Bloody Mary shows "5 × Blood Crystal" without " · Ravenwatch blacksmith"); the classes' names in
  the labels through `ClassNames` (GM8's catalogue; the tests give the old ones).
- **The oracle:** `item-rules` (in the old game's page, `shared/sheet-page.js`'s `sheetSet` now taking a case's gear),
  609 cases, 3.08 MB: 657 ids in 11 cases (the 85 artifacts and 5 key items, the masterwork artifacts at eight
  levels and at levels out of range, the old forge's own generators' weapons, staves, wands and armour at Levels 1,
  37, 100, 101 and 200 and the 37 masterworks at five levels, every rune item and template, placeholders, unknown and malformed ids) with every
  label and the details' rows on one sheet; 244 sheets wearing real gear (every race, the sheet's values, the
  equipment's defence, caps and Speed lock, each worn item's power, accuracy, crit, description and rows); 354 equip
  cases (each kind into each slot for a human and a hobbit, over what is worn, taking off, unknown ids, the favourites,
  the race enforced, Limitless on, 120 drawn at random). `item-helpers` (Node over `shop-engine.js` and
  `combat-engine.js`): 1,345 cases. Not measured again (GM3-P56): the fold, the masterwork artifacts, step 8's labels.
- **The tests:** `ItemRulesTests` (every case of `item-rules`; the buttons' words; `ModdedItemsFollowTheOldRules`, rules
  no shipped item shows, on masterworks replaced by an overlay folder mounted over the game's data: a two-handed weapon's
  Evasion percent counted once, an Armor cap on the Armor a weapon's power reads, a standalone X in a description),
  `ItemHelpersTests`, `GearSaveTests`
  (a GM2 save opens with no gear; the race's slots emptied on open; the favourites; the checks with the data and
  without), `GameSessionTests.ASlotTheRaceCantWearIsEmptiedOnOpen`, and `OldItemChecksTests`, the old checks' item and
  sheet halves, one test per entry: `MasterworkRarity`, `MasterworkElementalItems`, `MasterworkElementalRunes`,
  `Tidepiercer`, `PeaceAndBalanceOnTheSheet`, `ArtifactSheetEffects`, `MasterworkArtifacts`, `ArtifactCatalogue`,
  `ExoticForging`, `LimitlessLooks`, `TreasureSeeker`, `NewMasterworksDefinitions` (their battle, drop, shop, look and
  old-save halves the later milestones'). The layout guard and the record tests cover the new records; the editor's
  `LibraryKinds` is 170.
- **Mutations** (`claude-work/gm3/step12/mutations.json`, 101, written and checked by `tools/make_mutations.py` and
  `check_mutations.py` there): every family of `getItem`, the unavailable item, the effect list's order, the values'
  terms, the equip rules and messages, the texts and rows, the helpers, the gear's correction and checks, the session's
  wiring and the sheet's upgrade. 99 killed (three of them by `ModdedItemsFollowTheOldRules`, written for them after the
  first pass), 2 that can't differ: the Evasion debuff's rounding (every forged armour's `evasionDebuff` is 0, as the old
  forge's) and the Armor button's own branch (the slot's label gives the same word).
- **The step's choices, accepted by the manager on 2026-12-11:** GM3-P30 amended (above); an id the forge throws on
  (`ForgeRulesException`) is an unavailable item, where the old page threw; the favourites deduplicated on open, as
  `normalizeCharacter`; forge level 150 left out of the oracle's cases to keep the file near 3 MB (Levels 101 and 200 are
  above 100 already). **The user's answers (2026-12-11):** Q72, the old `unequipItem` kept (an unknown id stays in its
  slot, `app.js` 4116–4119); Q73, the checks' messages kept as written (`Docs/Game-Plan.md`, Status, step 12).

### Step 10: the painter's long lists (2026-12-11 and 12, the branch `gm3-step10`)

Q12; the engine item "The painter paints every row of a scroll container"; the rule written out in
`Docs/Compositing-Port.md`, "What the painter paints".
- **The rule:** the painter culls as Blink 152 does (`CullRect`, `CullRectUpdater`, `PaintLayerPainter`,
  `BoxFragmentPainter`; `UI/Paint/CullRect.cs`, `UI/Paint/UiPainter.Culling.cs`): a scroller's contents are painted
  within its view grown by 4000 device px × the expansion ratio along the axes it scrolls, when the user scrolls it and
  its contents overflow (a small scroller by 1024; the page itself as any scroller); a clip that doesn't scroll cuts the
  cull rect, a layer that may move fast grows it, a transform maps it, a pixel-moving filter or a running transform
  animation turns it off; a layer, a box in flow, a line and an item whose ink misses it are left out. The painter
  bounds the ink itself, never smaller than what it draws, so no pixel changes. Blink's expansion is kept (culled to the
  view alone, Chromium's layer bounds weren't the engine's: `CompositingReferenceTests` failed), so a list paints the
  rows within 4000 px of its view, however long it is.
- **Measured** (M11 step 8's list measure, the PC's GPU, Release): 2,021 rows 4.14 ms a frame (`main`: 15.91),
  10,000 rows 19.39 (154.32), 29 rows 1.36 (1.21); what is left grows with the list, slowly (the property trees,
  built anew every paint).
- **Pictures:** every picture both test projects read back after a paint, hashed on `main` and with the change on the
  GPU and on lavapipe: of 687 on each driver 685 the same bytes; the old game's shop at 1 and 1.65 moved, by the
  coverage atlas's fix (GM3-P67): cleared in the middle of a frame, it had lost glyphs of the rail behind the shop's dialog
  (889 and 1,527 pixels past 24 levels against Chromium on the GPU), and culling changed which; now it takes pages past
  its budget within a frame and is cleared at the next (`Canvas/TextureAtlas.cs`), and the shop has no pixel past 24
  levels, culled or not. No fixture list, golden, limit or tolerance changed.
- **Tests:** `Ui/CullRectTests.cs` (18; Blink's own cases and two of the rule's edges) and
  `Ui/LongListReferenceTests.cs` (41: three main-frame pages captured in Chromium at 1 and 1.65, painted as Chromium
  paints them and the same to the byte culled, culled without expansion and not culled; the rows painted under each kind
  of cull rect; what is culled left out whole; each kind of ink on a row just outside the view);
  `Canvas/CanvasUnitTests.cs`, `AtlasTests` (3 new: the atlas's rule).
  10838 + 1514 = 12352 tests on the GPU and on lavapipe (62 new), tested on `64923c1b`.
- **Checked by breaking:** 93 breaks (`mutate.py`): the atlas's 12 all caught; of the culling's 81, 75 caught and 6 that
  can't move a pixel left with their reasons (`Docs/Compositing-Port.md`, "What the painter paints", "Breaks": a select's
  cull rect, a text mask, a solid outline's offset on an inline box, the glyphs' slack, the shift under a transform, the
  decorations' room).
- **Found beside it** (each the same on `main`; open engine items in `Docs/Notes.md`, 2026-12-11): a scroller's own
  lines painted unscrolled; a transform's overflow left out of its scroller's scrollable overflow (no scrollbar where
  Chromium gives one); a filter's contents (and a text shadow's blur) clipped before the blur.
### Step 5: the springs on the figures (2026-12-06 to 11, the branch `gm3-step5`)

The springs of step 1 on the game's figures and the fit bodies: the chains and their colliders in the models, the presets
in the data, the live figures swinging, and what was measured on the way (GM3-P61–GM3-P66, Q31, Q40–Q44, the tail on
the ground).
- **One writer for the extras** (`Tools/Models/humanoid/springs.py`, used by both families): a chain's bones
  (`chain_bones`: a line of bones with a leaf `<name>.end`, which deforms nothing, each rolled toward a given way: a
  garment's Z out from the body), its weights along it (`chain_weights`, `along_weights`: by arc length, half and half with the parent at the root),
  the extras (`write`: a root's `spring`, a joint's `limit`, a body bone's `colliders`), and the colliders fitted from the
  body's own mesh (GM3-P62: the head a sphere, the neck, the shoulders, the arms, the shins and the hands one capsule
  each fitted to their bone's vertices; the trunk and the thighs in bands 4 cm high, each band's outline shrunk to
  capsules 4 mm inside the skin, `BAND`, `SIMPLIFY`, `SHELL`, `INSET`, `LEAST`), scaled with a race's size
  (`scale_colliders`).
- **The fit bodies** (`Tools/Models/anime/`, the nine models built again): the hands modelled closed round the 14.5 mm grip
  and weighted to the hand bone (Q17, Q20: the manager's scratch diff brought into the repo's `body.py`, `skeleton.py`
  and `fitbody.py`, its counts from `detail.count`; the hand socket measured where the grip is); the bust's two chains
  (`bust.L`, `bust.R` with leaves, preset `bust`, a cone limit, meeting nothing); the colliders (268 on the average
  woman); the long hair's seven chains (preset `hair-long`, 67 joints with the leaves, meeting the head, neck,
  shoulders, chest, waist, hips, upper arms, forearms, thighs and the ground: the hips and thighs since its tips reached
  15–43 mm into the seat). `figure.write_springs` writes them, `springs.write` for each.
- **The test garments** (`garments.py`, the manifest's `parts/skirt/test` and `parts/cape/test` on the average woman,
  tones `cloth` and `cloth.trim`; not the game's clothes): each one cloth surface hanging clear of the body at rest,
  the skirt 4.5 cm out (`SKIRT_MARGIN`, Q40), the cape 3 cm (`CAPE_MARGIN`). The skirt from the waist to above the knee,
  16 pleats and 32 chains of four links on the hips, their roots on the hips' widest line, the yoke above them on the
  body's skin (GM3-P63); the cape over the shoulders to under the knee, 9 folds and 9 chains of seven links on the chest.
  Every joint hinged (Q31). Presets `skirt-pleated` (the 13 chains across the front `skirt-front`, softer and heavier:
  Q40, `garments.SKIRT_FRONT`, `figure.CHAIN_PRESETS`) and `cape`; the approval's variants give the skirt's a hit radius
  of 4 cm and the cape's 3 cm (Q40, Q41; the hair's 2 cm).
- **The tails** (`Tools/Models/humanoid/parts/tail.py`; Q3, GM2's Q85): GM2's 72 (12 kinds × 6 bodies) built again with
  a chain `tail.0` … `tail.end` under the hips along the tail's own path (2 links the bear's, 3 the lynx's, 4 the short
  lizard's, 5 the wolf's, 7 the whip's, 6 the others'), skinned along it with the root half on the hips, each kind's
  preset (`tail-lizard`, `tail-whip`, `tail-brush`, `tail-curled`, `tail-stub`), meeting the hips, thighs, shins and the
  ground; the tailed races' 12 bodies carry the trunk's and thighs' bands and the shins' capsules
  (`springs.TAIL_BODY_COLLIDERS`, fitted to the body as dressed, kept 4 cm clear of their race's tails' joints at rest:
  382 colliders on the lizardman woman), no head or arm colliders. The nine models packs made again (`model.node` 4).
- **The presets** (`Assets/Data/data/springs/`, in `data.pak`, 691 entries): the tails' five, at variant B of the
  approval films until the user picks a variant per kind (stiffness, gravity, drag, hit radius: `tail-lizard` 2.0,
  0.2, 0.5, 3.5 cm; `tail-whip` 1.0, 0.15, 0.35, 1.5 cm; `tail-brush` 1.5, 0.2, 0.45, 3.5 cm; `tail-curled` and
  `tail-stub` 3.0, 0.1, 0.5, 3 cm). The fit woman's `bust` is there too since step 18's batch 2a (Q193, 2026-12-14:
  at variant B, stiffness 3.0, gravity 0.1, drag 0.2, no hit radius, a 7° cone, for the packed mannequins' bust chains);
  her `hair-long`, `skirt-pleated` and `cape` stay scratch until something in the game uses them.
- **The engine:** a node's colliders a list (GM3-P62, `model.node` 4, step 1's form still read); the replay's rise from the
  body's rest (GM3-P61, `FigureSprings.RiseSeconds` 0.25 s) and its times under 0 taken as 0; a held item's own chains
  (`HeldItem`: hung from the item's nodes as `Socket.ItemTransform` draws it, in its own clips' pose; refused on a socket
  the body's springs move; the form an item's `.glb` needs is in `Docs/Animation.md`, "An item's own chains");
  `Actor.Drawn()`, what the figure is drawn by (the body's pose and each garment's swung node worlds).
- **The game's figures** (`HeroFigure.Build` gives its actor the data's presets, `SpringPreset.LoadAll`; `LiveFigure.Use`
  carries them to the live actor): the sheet's, the carousel's and the maker's figures swing their tails; the human's,
  with no chain, has no springs.
- **Blender's side follows the engine's rules** (GM3-P7): `render.py`'s `figure_ground` and `clip_contacts.py` leave
  what a chain moves out of a figure's ground and its contact shapes.
- **GM2's Q85, death without the lift:** with the tails on chains the fallen body's hips go where they go with no tail
  (to 1e-6 m on all 12 tailed bodies); the same tails rigid on the hips, as GM2's were, lift it 40.2 mm (the bear's) to
  800.4 mm. At death's end (two turns of `death`, the game's presets) the lizardman's and the Half-Beast's tails lie on
  the ground: every joint above it, the lowest 15–35 mm over it (its hit radius). Where they lie (under the back, the tip
  toward the head): the design's "Tails" (step 5's finding; the views from above and beside the shoulders in the films).
- **Held to Blender once with the springs on (GM3-P6):** `humanoid-lizardman-tail-swung`, the lizardman with his lizard
  tail through two turns of `evade` at 11/60 s, from the side, the game's presets: the sandbox's scene file carries the
  drawn pose (`FigureView.SceneOf` writes `Actor.Drawn()`: the body's pose and the garments' own chain joints), Blender
  renders it, the engine is held to it under `ReferenceLimits.DetailedFigure` as every figure. Every other figure
  comparison runs with the springs off (`AssemblyTests` and `LiveViewReferenceTests` take the presets away). The rebuilt
  tails moved 13 tailed scenes' camera targets by about 6e-8 m: their 20 goldens rendered again by Blender (within
  5/255 of the old on a handful of pixels).
- **The cover, measured** (`BodyColliderTests`, at rest; every vertex following the chest or spine, the hips or a thigh
  most, a chain's left out): the six fit bodies at most 0.10 % of a part's skin more than 10 mm outside every collider,
  12.6 mm the farthest (held at 0.12 % and 14 mm); the twelve tailed at most 5.65 % and 52.0 mm (held at 6.2 % and
  57 mm). Posed (the approval films' measure), the fit woman's thighs 0.1–0.3 %, at most 12 mm. At rest no chain joint
  is within its preset's hit radius of a collider but the hair's 8 tips in the seat (14.7 mm at most, held at 15 mm)
  and the cape's joint over the seat (`cape.2.3`, 9.5 mm with its 3 cm; a garment's held at 10 mm, the user's Q41). Shown
  able to fail (`claude-work/gm3/step5/tools/q40-fail.sh`): the skirt as it was, every chain on `skirt-pleated`, fails
  `TheSpringExtrasAreTheFamilysOwn`; a cape hung 2 cm out (a joint 15.4 mm into the hips), the rule's 10 mm as 9 and the
  cape's hit radius as 3.1 cm each fail `TheFitWomansChainsHangAtMostALittleIntoHerCollidersAtRest`.
- **Q31's hinges, measured** (`AnimeModelTests`): each hinged joint's axis within 0.0° of level and of across its chain's
  hang on the skirt, 4.5° and 0.4° on the cape (held at 10°).
- **The cost** (a scratch probe, `claude-work/gm3/step5/probe/`: the live views' frame with the springs on and off, in
  alternating rounds; Docs/Animation.md, "Spring bones", "The cost", "With the bodies' colliders"): a tailed figure
  first cost about 0.8 ms more a frame than one without springs in the Debug build (the lizardman's tail 1.13–1.34 ms
  a frame against 0.33–0.53 on the GPU), past GM2's measure; with the broad phase (GM3-P64) 0.2–0.5 ms more (0.55–0.76
  ms against 0.32–0.53; the fox tail 0.79–1.13 against 0.36–0.61), the same on lavapipe's animation work.
- **The body through the cloth, measured** (2026-12-11, the manager's look at the films: light patches where the body
  showed through the skirt and the cape): the sandbox's measure counts each frame the body's skin vertices a garment
  covers at rest that are more than 1 mm outside the part of the cloth that covered them (`FigureMeasure`; Docs/
  Animation.md, "The sandbox"), "vertex-frames" summing a film's frames; shown able to fail by breaking its rules in
  turn (the side flipped, the cover 8 cm, no part, the edge kept, 30 mm: every count moved;
  `claude-work/gm3/step5/exp/measure-breaks/`). With it Q40 (the skirt's soft front, 4.5 cm out, a hit radius of 4 cm),
  Q41 (the cape's 3 cm, the rule of 10 mm at rest) and Q42 (replaced by Q43) were answered.
- **Two parts a step (Q43, GM3-P65):** every 1/60 s step of a figure's chains is two steps of the solver, the body halfway
  for the first; a whole step stays one solver step (three-vrm's scenes, the springs off: the same bits). The fit woman's
  advance at 0.233 s: the thigh 15 mm into the skirt's front (74 vertices) against 55 mm (306) in whole steps; the cape's
  victory at 0.233 s (the right leg stepping back through it) 553 vertices → 330. The frame-rate rule (GM3-P41) 1.49°
  between 144 and 30 Hz (2.22° whole). Replayed 1.25 s (GM3-P5 as amended: the rise's swing settles more slowly in
  parts; at 1 s the test tail moved 1.722 mm a frame against GM3-P61's 1 mm). The cost: GM3-P65.
- **The ties (Q44, GM3-P66):** the test skirt's 32 chains tied round the waist, the cape's 9 across (`garments.TIES`,
  `springs.write`'s `"ties"`). In the approval's films (untied → tied, variants A, B and C; vertex-frames standing, then
  in death; `claude-work/gm3/step5/approval/compare/q44-abc.txt`): the skirt 1202, 1196, 1189 → 1134, 1124, 1122 and
  16119, 16126, 16340 → 12906, 12223, 11746, its front no longer parting into a slit over the knee in the advance and the
  idle's wide stance; the moments as they were (the advance at 0.233 s 74 vertices, 15 mm, the thigh under the front;
  the strike 39 → 38). The cape 4778, 4581, 4375 → 4906, 4741, 4504 and 34840, 40922, 34791 → 66638, 77646, 69148 (lying
  on its cape: the hips and the spine), its slit in the idle's turn closed; the victory at 0.233 s (the right leg
  stepping back between its chains) 347, 330, 317 → 327, 320, 310, the slit left (the leg pushes both neighbours out,
  each its own way); the strike at 0.433 s 20, 2, 2 → 81, 88, 2: held to its neighbours, its right side no longer
  bulges over the hip, which shows past its edge from 0.4 to 0.5 s in A and B (3 frames, accepted: Q71; the films
  approved, Q70). Tried and dropped (variants A and B,
  `exp/q44-oneway/`): one-way ties, a free chain brought to a leader only the way the leader was pushed (the cape's
  strike as two-way, 81 and 88; the kicked skirt 2.62 times its rest apart against 1.95); the cape's slack 0.5 (its
  strike 18, its slit in the idle's turn open again).
- **The approval films** (scratch, `claude-work/gm3/step5/approval/`: `hair.mp4`, `bust.mp4`, `skirt.mp4`, `cape.mp4`,
  `tails.mp4`, each kind's variants A, B and C side by side on a floor, 800 px each, idle turning 180° and back, advance
  twice, victory, evade, strike, death held a second; `measures.txt` and each dump's `measure.json`, per frame every
  chain's depth into the colliders and under the ground and its turns; stills in `look/`; the tails' death end from
  above and beside the shoulders, `look/tails-death-top-B.png`, `-shoulder-B.png`; the earlier sets in `old-1/` and
  `old-2/`). Made with the sandbox's new `--floor <glb>` (a model at the figure's ground), `--turn <at>:<seconds>:<degrees>`
  (the figure turned on the clock) and `--measure <file>` (`FigureMeasure`), passed by `play-figure.sh`.
- **Tests** (44 new, 6 of step 1's rewritten; the suites' counts in "Status"):
  - `SpringPartsTests` (Q43, GM3-P65): a part keeps and pulls as much a second as a whole step (drag 0 to 1; one part
    the whole step's own numbers; 0, 3 and 16 parts refused); a figure's every step two parts, the body halfway for the
    first (stepped by hand, bit for bit); a carried figure's parts as if it stayed (1 µm); a seek's parts from rest;
    a seek's replay done by hand (from the rest pose, rising over 15 steps, two parts a step) the figure's, bit for bit.
  - `SpringTiesTests` (Q44, GM3-P66): a chain pushed out lifts its tied neighbours (the slack held and given, every
    length kept); two chains pulled apart meet halfway (mirror images); ties that never stretch change no bit; a tie is
    two of the chains of as many joints; the fit woman's skirt and cape kicked through (tied 1.95 and 3.23, untied 6.16
    and 8.46); the ties' rest kept when her springs are found again (bit for bit after).
  - `SpringBroadPhaseTests` (GM3-P64): a bone out of reach never tested; a bone that comes to a still tail meets it the
    step it arrives; random bones and a scene the same bits with the broad phase as without.
  - `SpringRuleTests` (GM3-P5 as amended, GM3-P43, GM3-P61): a seek replays the 1.25 s before it from the body's rest;
    the rise over before the frame that shows the replay (GM3-P61's 1 mm a frame, 2 mm in the half second); a replay
    asks for no time before 0; a new chain replays while the others keep their state; a second flail of the same
    model brings its own chain (a chain known by its owner, root and item).
  - `SpringActorTests`: a held item's chain hangs from the item as it is drawn and swings, and from the item in its
    own clips' pose (every chain drawn where its springs put it, the body's rope among them); a seek gives the
    springs of what it replays, whatever came before.
  - `SpringModelTests`: a bone brings a list of colliders (`model.node` 4, GM3-P62) and a chain its ties (`model.spring`
    2, GM3-P66): the import, the refusals, the model's rules, the fixtures `model/springs`, `model/colliders` and
    `model/ties`.
  - `AnimeModelTests`: the manifest's models (the mannequins, the hair, the test garments and nothing else); the test
    garments made on the woman with their chains, each one surface in its cloth and hem; the hinges swing them out from
    the body (Q31); the spring extras the family's own (presets, the skirt's front, colliders, ties).
  - `BodyColliderTests` (GM3-P62, Q41): each body's skin close outside its colliders; a tail clear of them at rest; the
    fit woman's chains at most 10 mm into them at rest.
  - `HumanoidModelTests`, `TailGroundTests` (Q3, GM2's Q85): a tail on its kind's preset, following the hips and its
    chain; a tailed race's body carrying the colliders its tails meet; a tail on its chain not lifting the fallen body;
    a fallen figure's tail on the ground.
  - `HumanoidReferenceTests`: `humanoid-lizardman-tail-swung` held to Blender (GM3-P6).
  - The game's: `HeroFigureTests` (a game figure's tail swings by the game's presets), `LiveViewsTests` (the presets
    carried to the live views; a chain per tailed race), `FigureWalkTests` (a part's chain joints its own, each chain on
    a preset of the game's data), `LookDataTests` and `RaceDataTests` (the tails' presets in `data.pak`),
    `AssemblyTests` and `LiveViewReferenceTests` (their comparisons with the springs off).
- **Checked by breaking:**
  - **The code**: 81 mutations (`mutate.py`): the step's 27 (the rise, the swung check, the live figures, GM2's Q85, the
    colliders' lists, the items' chains), GM3-P64's 13 (the broad phase) and Q43's and Q44's 41 (the parts, the
    replay, the ties and their data), all killed but two that can't change anything. A tail the last pass turned out
    not leading: the pass turns only a tail still inside after the pushes, which pushed it already. A leader sharing
    the round's move: with one round no pair of a leader and a follower is still too far after the lift, as each
    follower too far was lifted and leads. The first runs' seven other survivors were killed by tests written for
    them (a seek's replay by hand: no rise, a half-second rise; an item in its own clips' pose, every chain drawn
    where its springs put it: the item's clips not passed, its chain set into the body's pose; a second flail:
    chains kept across items by place) or by the filter taking the test that covers it (the contacts keeping a
    garment's chain vertices: `SpringModelTests`); four that didn't build were made to.
  - **The models and the data**: 22 breaks (`glb_breaks.py`: Q31's hinges, GM3-P63's yoke, GM3-P62's cover, the
    tails, GM2's Q85's rigid tail, GM3-P66's ties; the tails' preset gone from `data.pak`), all killed. The cape's root
    turned 30° about its bone is broken on the outer chain: on the middle one, whose root hangs straight down, the
    turn swings the whole chain with its hinge about the upright, and the hinge still lies across the way the chain
    hangs out (0.0° as before), which is all Q31's rule asks.
  - **Q40 and Q41**: the skirt before Q40, the cape made 2 cm off the body instead of 3 (a joint 15.4 mm into the
    hips), the 10 mm held as 9 mm and the cape's hit radius 31 mm in the test's table each fail their test; the
    files as they are pass.
  - **The through-cloth measure** (`FigureMeasure`): its side flipped, covered within 8 cm, no region, the edge
    kept and a 30 mm threshold each change its counts (the test skirt's 2880 vertex-frames as it is: 397554, 860,
    3089, 2882, 101).
- **The references brought up to the step** (the finals, 2026-12-12, on the manager's word; no limit or tolerance
  changed): the new `data/springs` folder in `data.pak` shows in the editor's tree over the repo's packs, so
  `EntryListTests`' four lists of the game's folders name it (and the 300 rooms' list counts 325 rows), and the eight
  editor fixtures whose tree it moves down a row (`import-again`, `import-path`, `import-replace`, `list-marks`,
  `preview-cutscene`, `preview-model`, `saving-mod-info`, `saving-save-as`) were captured again in Chromium 152 at 1
  and 1.65 (`make-editor-references.sh`'s way, one fixture a run in the headless cage: 16 goldens;
  `Reference/editor-fixtures.json` as the run writes it). `list-marks` is 900 px tall (880 since GM3 step 8): with the
  new row its tree overflowed the pane, where Chromium's `focus()` scrolls the focused tree into view and the engine's
  `Focus()` doesn't, as each step that added a folder found. Step 6's fit woman (`new-style-fit-woman` and `-back`,
  shaded and inked) had been rendered from the mannequin and long hair before this step: her four goldens rendered
  again by the pinned Blender 5.2.0 from this step's (the hands closed round the grip), step 6's scenes unchanged
  (old, new and the engine's side by side: `claude-work/gm3/step5/probe/fit-woman-refresh.png`).
- **Found elsewhere:** `flee`'s hips stand turned 176° (its frame 0, Y 176–184° through all 32 frames, where `idle`,
  `advance`, `evade` and `return` hold about −24°), so a cut into `flee` turns the figure about 160° between two frames;
  left out of the films, not this step's to change.

### Step 15: the inventory and the details (2026-12-12, the branch `gm3-step15`)

Q6, Q11, Q14, GM3-P35, GM3-P36, GM3-P38; the user's Q89–Q95, Q105 and Q106 ("Questions from the steps").
- **The screen** (`Game/Statventure.Game/Screens/Inventory/`, attached last by `StatFickGame.NewScreens`): the old
  window `#inventory-modal` (`index.html` 394–436 without the source line, GM3-P38) as a `GameWindows` layer (its two
  close buttons and Escape close it; the focus on its × when it opens). `InventoryMarkup` writes the rows and the
  details as the old `renderOwnedItems`, `ownedItemActions`, `itemDetailMarkup`, `forgedDetailMarkup`,
  `runeDetailMarkup` and their helpers write them (`app.js` 4220–4550), every text from step 12's `ItemRules`;
  `InventoryMarkup.List` the list (the pack's items in the order they first come, each with its copies; the filter, all
  or a category; the slot the window was opened for, only the items that go in it, each row only that slot's button;
  none: the empty state's words). The makers' eleven marks (Q14) are the old `ForgeArt.logo`'s drawings
  (`MakerMarks.cs`).
- **The port's boxes:** a row's square still (`<surface class="item-row-view">`, 64 px, first in the row, Q6) and the
  details' picture in the old art's box (`.forged-art`, its dark ground and the rarity's glow) at the old drawings'
  sizes: a weapon lying 420 × 112, a bow upright 150 tall (not a masterwork with a layout of its own), armour 156 tall,
  artifacts, runes and (Q90) key items 220 × 128, a key item's after its badges. `assets/UI/styles/inventory.css` holds
  only these and Q92's width; game.css draws the rest as the old window.
- **The pictures (GM3-P36):** `IItemViews` (`ItemViews.cs`) has three calls: `ShowStill(surface, item)` for each row's
  box when the list is written, `ShowLarge(surface, item, wearer)` for the details' box (the open character's look, for
  armour on its mannequin, Q8) and `Hide(surface)` for every box the screen lets go (the list written again, other
  details). `NoItemViews` (the screen's default) draws nothing: the boxes show their ground until steps 14 and 20.
- **The commands:** `open-inventory [slot]` (enabled while a character is open; the rail's Inventory runs it, enabled
  now by Q34's rule, `SheetScreen.InventoryCommand`; with a slot key, the old `openInventory(slotKey)`: the filter back
  to All, only that slot's items, as step 16's slots will ask); `equip-item <slot> <id>` run by an equip button (step 16
  registers it; the old `equipItem`); `open-item-catalogue [slot]` run by Dev Mode's "+" (step 17's catalogue). Logged:
  `Inventory: the inventory opened[ for the <slot label> slot]: N items, M rows (filter F)` or `N items, empty (filter
  F): <its words>`, and each favourite's message.
- **The status line and step 16 (the contract):** `#inventory-status` (`<p class="spellbook-status" aria-live="polite">`
  under the list) is empty at first and when another character opens (Q91; the old said "Item catalogue ready", its
  files' load). `InventoryScreen.SetStatus(message, state)` is the old `setInventoryStatus`: the text, and the class
  `spellbook-status` with ` is-<state>` when a state is given (`success`, `error`, as the old); since step 16 it calls
  the line's one writer, `InventoryMarkup.SetStatus`. The favourites write `success`; step 16's equip actions write
  their messages there through the same writer (the old `equipItem`'s and `unequipItem`'s), and the list follows the save (`Session.Saved` writes it again while the window is open).
- **The favourites:** ★/☆ through `ItemRules.ToggleFavourite`: the save changed, the message in the status line, the
  focus back on the item's new button (the page laid out first: a browser's `focus()` does, and an element not laid out
  can't take it).
- **Following the game:** the details follow the pointer's entering a row and its button's focus (the old 4280–4281);
  Dev Mode's change writes the list again (the "+" and the empty state's words); a character closing closes the window,
  and one opening finds the details' first words and an empty status line.
- **Differences from the old (each approved or decided):** the boxes (Q6, Q90); no source line (GM3-P38); Q11's words
  for an item nothing loads ("This item's data isn't loaded: a mod that adds it may be switched off."); the status line
  empty at first (Q91); a potion's "Use" button only since GM6 step B5; another character's opening resets
  the details; Q95's two texts left for later (step 12's seams `SettlementName` and `ClassNames` unset in the game:
  Bloody Mary's "5 × Blood Crystal" without " · Ravenwatch blacksmith", "Against monster or Undead" for "Monster").
- **Waiting on step 24 (GM3-P69; Q93, Q94, Q105):** an epic rune's icon blue where the old's is purple (a stylesheet's
  fill and stroke on SVG, `styles.css` 3847); the empty rune slot's diamond solid where the old's is dashed
  (`stroke-dasharray`); a list or details pane that doesn't overflow shows the scrollbar's arrows in its stable gutter
  where Chromium leaves it empty; the empty rune slot's text (Chromium draws it grayscale in the slot's .78 opacity
  group, the engine LCD) and its dashed border (the engine dashes the 1 px sides with the 4 px left side's 8 on, 4 off;
  Chromium each side by its own width). Until then the fixtures mask the empty rune slot's box (Q106,
  `InventoryScreenFixtures.EmptyRuneSlotMask`, `.forged-rune.is-empty`): step 24 removes the mask and must pass without
  it. Without the mask `inventory-exotic-end-light` at 1 differs by 6,951 pixels (0.50 %, its three empty slots 6,807 of
  them) and `inventory-matching-end-dark` by 2,855 (0.21 %). **Done by step 24** (2026-12-13; "How it works", step
  24): the five gaps closed and the mask removed; with the slots compared `inventory-exotic-end-light` differs by 182
  pixels at 1 (0.013 %) and `inventory-matching-end-dark` by 536 (0.039 %).
- **Q92:** the empty list's words as wide as the old's 32ch (32 of Lato's "0", 0.58 em: 18.56 em, `inventory.css`); the
  engine item "The `ch` and `ex` units as half an em" stays open.
- **The fixtures** (`Tests/Statventure.Game.Tests/Screens/InventoryScreenFixtures.cs`, 33 at 1440 × 960, the themes
  taking turns): the empty states (Dev Mode off and on); each family's details at their top (a forged weapon, a caster,
  armour, a shield, a masterwork, one with fixed runes, the Exotic, a matching longbow, the longest name, an artifact, a
  masterwork artifact, a key item, a rune in Dev Mode, an unavailable item) and the forged ones' at their end (the
  longest name's with the list's end); the six filters; the Primary hand and the second artifact slot. Ser Alrik (the
  sheet's played human) carries the approval captures' 16 items, given by their ids (`InventoryItems`). Masked: the
  surfaces (GM2-P12), the sheet's seal (GM2's Q50) and the empty rune slot (Q106). A mask is now cut to what the
  scrollers around its box show (`GameScreenFixtures.MaskBoxes`; a row's still below the list's fold masked nothing
  beside it). The sheet's ten fixtures the enabled Inventory changes were captured again (only those).
- **The texts (GM3-P35):** the oracle module `inventory` (`Tools/OldGameOracle/modules/inventory.cjs`, in the old game's
  page; its approval sheet and gear are the fixtures' Ser Alrik's, which a test checks), 52 cases, writes each part's
  markup as a canonical text (every element with its attributes in order, every text with its white space made one
  space, the old drawn art inside `.forged-art` left out; the port's side leaves out its own boxes): 35 lists
  (`renderOwnedItems` on the approval set with every filter, every slot, Dev Mode, the empty pack (also under a filter),
  owned-but-none states, and 16 packs drawn from every family on random sheets of the playable races, worn and favoured
  at random), the details of 383 ids (the old forge's own generators' weapons at Levels 5, 30 and 101, armour at 30 and
  101, the 37 masterworks and Exotics, the 85 artifacts, masterwork artifacts at Levels 1, 40 and 120, the key items,
  the 24 rune items, the 37 masterworks' templates and the old saves' 67 placeholders (no forged spec: the details'
  plain weapon and armour), ids nothing loads) on sheets wearing gear, and 6 favourites toggled (the status line's text
  and class, the favourites, the focus, the list after). `InventoryTextsTests` compares the lists through the screen
  itself and the details with the two names given (the old ones), checks the screen's own details differ only in Q95's
  two lines, and that texts are escaped as the old `escapeHtml`.
- **Rows in view only (step 10):** 2,021 rows at 1 and 1.65, scrolled to the top, the middle and the end: every row in
  the list's view painted, none past the view grown by 4000 px, only those in view without the growth.
- **Tests:** `Screens/InventoryScreenTests.cs` (12), `Screens/InventoryTextsTests.cs` (6), the 33 fixtures at 1 and 1.65
  (66), `GameScreenTests.AMaskIsCutToWhatItsScrollersShow`; `SheetScreenTests`' rail test and drawer test (renamed
  `OutsideDevModeTheDrawersStopsAreTheInventoryAndItsToggle`) for the enabled Inventory; the engine's
  `UiResourcesTests.Stylesheets` lists `inventory` (`ui.pak` 111 entries, made again by `make-ui-pack.sh`).
- **Mutations** (`claude-work/gm3/step15/mutations/`, `make.py` writes the list): 80, 72 killed at the first run; five
  more killed by cases added for them (the oracle's empty pack under a filter, the masterworks' templates and the old
  saves' placeholders, whose details are the plain weapon's and armour's; a name's quotes escaped; the × focused when
  the window is opened again for a slot); three that can't differ with the game's data: an unavailable item's equip
  buttons left out (`ItemRules.EquipSlots` gives it no slot, as the old code), a masterwork's own layout before the
  bows' upright box (none of the seven masterworks with a layout of their own is a bow), a part's "No effect" (every
  part has an effect: none in 30,000 pieces the old forge generated of every type at five levels).

### Step 16: the paper doll and equipping (2026-12-12, the branch `gm3-step16`)

- **The slots** (`Game/Statventure.Game/Screens/Sheet/DollSlots.cs`, the old `renderEquipmentSlots`, `app.js`
  4135–4167, with the user's compact slots, Q15 and Q96): a filled slot is the old control (its classes,
  `data-unequip-slot`, `data-item-category`) with a `surface` picture box (`#equipment-picture-<slot>`, Q6: the sheet's
  `ItemViews`, step 15's `IItemViews`, show the item's still there when the slot is written and let it go when it is
  written again or the sheet hides; until step 20's views, `NoItemViews`, its dark box with the rarity's glow), the
  name, the old meta line and three key
  numbers in the old stat markup (`DollSlots.KeyRows`: a weapon's Power, Accuracy and Crit chance, a staff's or wand's
  Melee power for Power; armour's and a shield's Armor, Evasion and Level; an artifact's description, clamped); anything
  else in a slot keeps its first three rows. Every number, the parts and the runes are in the old forged tooltip
  (`DollSlots.Tooltip` and `Stats` on step 15's old helpers, `InventoryMarkup` and `MakerMarks`: the makers' 11 marks,
  the parts, the runes; the slot's stats block between the description and "Parts"); the maker's mark in the tooltip's
  head only. An empty slot is
  the old "Empty · Choose item" button (`data-open-inventory`, which runs step 15's `open-inventory=<slot>`), the off
  hand under a two-handed weapon the old "Occupied by two-handed weapon" (`is-blocked`). An id the data doesn't know
  (Q97) shows its name as the id gives it, "Unavailable" and Q11's words, nothing to click, and stays still under the
  pointer (Q109: `pointer-events: none`). The old markup is held to the new oracle module `equipment-slots`
  (`Tools/OldGameOracle/modules/equipment-slots.cjs`, the old `renderEquipmentSlots`, `placeForgedTooltip` and the
  makers' logos, in the test client), slot for slot, for every forged kind and rarity, the artifacts, the masterworks
  and the unknown ids (`DollSlotsTests`).
- **The tooltip** (`DollSlots.PlaceTooltip`, the old `placeForgedTooltip`, 4407–4421, on `pointerenter` and `focus` of
  a forged item's control): beside the slot, to the right when it fits in the window (12 px from its edge, 10 px from
  the slot), else to the left, else where the stylesheet puts it; its top the slot's, shifted up to stay in the window;
  taller than the old one with every number in it, it scrolls inside past 70 % of the window (Q98).
- **Equipping** (`SheetScreen`): `unequip-item=<slot>` (a filled slot's click) and `equip-item=<slot> <id>` (step 15's
  form; the inventory's buttons run it) are the old `unequipItem` and `equipItem` through `ItemRules.Equip` and
  `Unequip` with the sheet's context: done, the hero saved and logged (`[Sheet] <message>: <numbers>`), the slots
  written again (only a slot whose content changed: the one under the pointer keeps its tooltip); refused, nothing saved
  or logged. Either message goes to the inventory's status line, `#inventory-status`, through its one writer
  `InventoryMarkup.SetStatus`, the old `setInventoryStatus` (Q101; out of sight while the inventory is shut, as in the
  old game). The sheet's numbers count the gear
  (`ItemRules.Context`: the artifacts' and the worn equipment's totals; `ForgeRules.FixedRunes` made public for it).
- **The figure** (`Figures/WornGear.cs`; `LiveViews.ShowFigure(surface, race, look, gear)`): the primary hand's weapon
  on `socket.hand.R`, a one-handed weapon in the off hand on `socket.hand.L`, a shield on `socket.shield.L`, a
  two-handed weapon in the right hand only (its second hand's grip is step 22's), as GM2's stand-in sword and shield
  until the art (steps 11 and 18); armour and artifacts not worn (Q1, Q2); the `stand` clip kept (Q100, waiting on
  steps 18 and 22). Other gear on the same look builds the figure again into the same view, its clock carried on; a
  colour alone recolours it. Gear that can't be worn (a mod's model or socket missing) is logged and the figure shown
  without it. The figure's log line ends `; wearing <model> on <socket>, …`. The portraits frame the figure without what
  it holds (`Portraits.RestPoints(actor, items: false)`), so taking up a shield doesn't move it in its panel.
- **The rebuild, measured (GM3-P70)** (the GPU, the sheet's view, `ShowFigure` and a frame, twelve gear changes after
  the view was ready): 1108, 638, 595 and 560 ms for the first four (the models read and the pipelines made), then
  225–289 ms, a median of 257 ms; a change of colour alone 0.3–1.6 ms. Step 11 came to `main` before step 16's finals
  and the manager kept the rebuild (2026-12-13): swapping the held items without rebuilding the figure is a follow-up
  for step 18 (GM3-P70).
- **Merged with steps 11, 15 and 22** (2026-12-13, the rebase onto them): step 16's own old item helpers
  (`Screens/Items/ItemMarkup.cs`) left for step 15's: the doll writes with `InventoryMarkup`'s `E`, `RarityTag`,
  `RarityClass`, `Logo`, `Parts` and `Runes` (the last three made public; `Parts` no longer takes the item) and
  `MakerMarks`, and keeps only its tooltip, its stats and `ForgedOf`. One `open-inventory` (the inventory registers it;
  an empty slot runs it, `SheetScreen.InventoryCommand`); `equip-item` registered by the sheet, run by the inventory's
  buttons (`InventoryScreenTests.TheEquipButtonsAskForTheSlotAndTheItem` now sees the real equip: the weapon in the hand,
  the message on the line); the status line's one writer `InventoryMarkup.SetStatus` (`InventoryScreen.SetStatus` and
  the sheet both call it); the slots' pictures through `IItemViews`. Step 11's composite items in the portraits' rest
  points (`Portraits.RestPoints`: the items' parts, skipped as the items are with `items: false`). The sheet's ten
  goldens captured again (step 15's enabled Inventory with step 16's slots).
- **The narrow doll (Q99, Q110, Q119, Q121, Q129)**: a slot too narrow for three columns of numbers has a 48 px
  picture and two columns, and one too narrow for two has one. The engine has no container queries, so `sheet.css`
  gives the slot's own width as window widths: three columns need 250.4 px of the slot (a staff's MELEE POWER,
  ACCURACY and CRIT CHANCE, the widest labels; no value is wider than its label at any level up to 999: measured with
  a probe over the 556 ids of the slots' oracle and those ids at levels 99–999), which the slots have from 1012 px
  without the Field tools rail taking room and from 1272 px with it. Two need 160.3 px, which the slots lack only with
  the rail from 842 to 1000 px (107–160 px; 160.66 at 1002): there one column (91.1 px at the widest; Q119), from 841
  px (the rail beside the page; at 840 px and under it is a drawer) to 1001 px. The names and the meta lines beside
  the picture need 119.8 px (their widest word, a masterwork's rarity tag; a name's longest word, "Thunderstone", 99.8
  px; the same probe), which the column beside the 48 px picture has without the rail at every width (129 px at 820
  px) and with it from 1060 px (180 px of slot less 60): from 841 to 1059 px the picture stands above them and they
  take the slot's whole width (Q121). From 841 to 879 px the slot itself is narrower than that inside its 12 px
  padding (107–119.66 px), so its padding is 4 px there (123 px at the narrowest; Q129).
  `DollSlotsTests.ASlotTooNarrowForThreeColumnsOfNumbersHasTwoAndForTwoOne` holds it at every even width from 820 to
  1920 px and at 841 and 879 px (Q129's edges), with the rail and without: the picture's size and place, the numbers
  10 px under the text, the slot's padding, the columns, nothing cut, no name, meta line or tag sticking out of its
  box, an artifact's description one column the numbers' whole width.
- **The engine's grid (Q108)**: `sheet.css`'s `overflow: visible` on the compact name (`.is-compact >
  .equipment-slot-item-name`) lays the slot out as Chromium does until the engine's grid shares a spanning item's space
  as Blink does (`Docs/Engine-Plan.md`'s small tasks, "A grid item spanning rows …", which removes the rule).
- **An engine fix (the hover after a forced layout)**: a script's forced layout (`UiDocument.UpdateLayout`: an
  element's size asked for) no longer moves the hover; as Blink, the hover under a still pointer follows the content at
  the next frame (`UiDocument`'s `_forcedLayouts`; Blink's `MayUpdateHoverWhenContentUnderMouseChanged`, the hover
  updated at `BeginMainFrame`). Before, the doll's tooltip placing itself on `pointerenter` under the pointer recursed
  without end (the stack overflowed: the tooltip's layout moved the hover, which entered the control again).
  `UiInputTests.AForcedLayoutLeavesTheHoverToTheFrame`.
- **The fixtures** (`Tests/Statventure.Game.Tests/Screens/DollScreenFixtures.cs`, both themes): `doll-filled`,
  `doll-two-handed`, `doll-tooltip`, `doll-unknown` (1440 × 960 scrolled 870) and `doll-narrow` (820 × 1000 scrolled
  1198). Chromium's references are captured in a headless compositor whose pointer rests 1200 device px down and right
  of the page's corner (at 1.65 the page's 727 px): each page is scrolled so that nothing under it lights
  (`DollScreenFixturesTests`, GM2's three fixtures of the empty doll held to it too, `sheet-doll-*` scrolled to 800 for
  it). `doll-tooltip` shows the primary hand's tooltip as the pointer's entering places it, the tooltip itself not
  under the pointer (`pointer-events: none` in the fixture): hovered, its slot rises 1 px, and the engine draws the
  tooltip's lines softened under that fractional lift at 1.65 where Chromium draws them crisp (0.21 % of the light
  page; `Docs/Notes.md`, step 16's gotchas). The narrow pages have
  the gap below the doll under the page's horizontal bar (the hidden tooltips overflow the page, in Chromium too), where
  the engine paints the slots' shadows through the bar's transparent track and Chromium the document's background
  (`Docs/Engine-Plan.md`'s small tasks, "The page's contents paint under its scrollbars"): the bar's strip is masked in
  the two until the engine's step 24 (Q120, `DollScreenFixtures.PageBarStrip`, the mask entry
  `GameScreenFixtures.PageHorizontalBar`: the window's width, from a pixel above the bar, 10 px thick at 1 and 17 device
  px at 1.65, to the window's bottom). With it `doll-narrow-light` differs in 0.022 % at 1 and 0.027 % at 1.65 (0.427 %
  and 0.488 % without), `doll-narrow-dark` in 0.030 % and 0.011 % (it passed without it too). GM2's
  three fixtures of the empty doll mask the empty slots' borders alone (Q111,
  `DollScreenFixtures.EmptySlotBorders`: a mask selector ending ` |border` masks the border's ring and the corners'
  radii, `GameScreenFixtures.BorderOnly`) until the engine's step 24. With the mask (without it), the share of pixels
  past the tolerance, the limit 0.2 %: `sheet-doll-dark` 0.020 % (0.205 %) at 1 and 0.012 % (0.124 %) at 1.65,
  `sheet-doll-light` 0.019 % (0.204 %) and 0.022 % (0.134 %), `sheet-narrow-doll-dark` 0.015 % (0.375 %) and 0.002 %
  (0.220 %). The step's own fixtures need no mask (every slot filled, or blocked). **Both masks removed by step 24**
  (2026-12-13; "How it works", step 24; `Docs/Compositing-Port.md`, "What moved"): without them `sheet-doll-dark` 0.020 %
  and 0.014 %, `sheet-doll-light` 0.022 % and 0.025 %, `sheet-narrow-doll-dark` 0.016 % and 0.004 %, `doll-narrow-dark`
  0.030 % and 0.011 %, `doll-narrow-light` 0.022 % and 0.027 %.
- **Tests**: `DollSlotsTests` (the markup against the oracle, the marks, the key rows, the tooltip's place, the narrow
  widths, the old helpers' branches no item reaches), `DollActionsTests` (the click, the commands, refusals, an
  unavailable item, the numbers and the figure, the slots' pictures through the item views), `WornGearTests` (the sockets, the rebuild in place, gear that can't be worn), `DollScreenFixturesTests` (the resting
  pointer, Q111's mask the borders alone), `SheetScreenTests` (Q33's test on the approved slots; GM2's fixture tests
  given the new framing and masks) and `UiInputTests.AForcedLayoutLeavesTheHoverToTheFrame`. `DollActionsTests` read the
  log, so they run in the "Game log" collection, apart from the tests beside them.

### The manager's art in scratch (steps 4, 9 and 13)

Recorded 2026-12-12 (docs only, the branch `gm3-docs-answers`), brought up to date 2026-12-15 (the branch `gm3-docs13`)
and 2026-12-23 (with step 18's remakes). The manager's 3D design work (steps 4, 9, 13 and later 19) is made in Blender
in his scratch, not in the repo, and lives only on the user's PC:
`/var/home/Vatrix33/.cache/stat-fick-build/claude-work/gm3/samples/` (step 4's samples; its scripts are named in "The
picture round"), `/var/home/Vatrix33/.cache/stat-fick-build/claude-work/gm3/step9/` (step 9, weapon and caster parts,
done 2026-12-11) and `/var/home/Vatrix33/.cache/stat-fick-build/claude-work/gm3/step13/` (step 13, armour, helmets,
shields and clothing, done 2026-12-21). **A cloud session can't reach it:** there the approved looks are known only from
this doc's records ("Questions from the steps"), so step 18 runs on the PC. Each step's folder holds its `RESUME.md`
(the manager's dated log: each answer as the user gave it, what was built and changed, what is next), its scripts,
`out/` (renders, exports and earlier forms kept as backups) and `for-user/`, the sheets shown to the user: **the
approved sheets are there** and are each approval's picture (step 9's for all eight makers, the casters, the club, the
arrows and the heroes' hands; step 13's heavy armour of all six makers that make it, Roundtable's `13-01` to `13-06`,
Dwarven's `13-dw-01` to `13-dw-06`, the Church of Talos's `13-ct-01` to `13-ct-06`, Abyss's `13-ab-01` to `13-ab-05`,
Hearthforge's `13-hf-01` to `13-hf-06` and Hellmade's `13-hm-01` to `13-hm-06` as reworked, and the light armour of all
seven, `-01` to `-05` of Hearthforge's `13-hfl-`, Abyss's `13-abt-`, Hellmade's `13-hmt-`, Elven's `13-elt-`, Outlaw's
`13-olt-`, Boreal Bolt's `13-bbt-` and the Vampiric's `13-vpt-`; all these as first approved; the clothing's `13-imc-`,
`13-ctc-`, `13-elc-`, `13-bbc-`, `13-ouc-`, `13-hmc-` and `13-vpc-`, and the remade armour's `13-hf-`, `13-rtc-`,
`13-ctr-`, `13-dwr-`, `13-abr-`, `13-hmr-` (heavy), `13-hfl-`, `13-abtr-`, `13-hmtr-`, `13-bbtr-`, `13-eltr-`,
`13-vptr-` and `13-oltr-` (light), which hold; Hearthforge's two kept their names, the first ones copied to
`out/approved-hf-old/`).
- **Blender:** only the pinned official 5.2.0 (GM2-P10), never the Flatpak's 5.3:
  `/var/home/Vatrix33/.cache/stat-fick-build/blender-5.2/blender-5.2.0-linux-x64/blender`, the build
  `$STATVENTURE_BLENDER` names. Each folder's `run.sh <script> [args]` runs one of its scripts
  headless (`env -u DISPLAY -u WAYLAND_DISPLAY`, `-b --factory-startup -t 8 --python-exit-code 1`, the folder's `out/`
  the script's first argument) under `flock /var/home/Vatrix33/.cache/stat-fick-build/claude-work/blender.lock`: one
  Blender at a time on the machine, the lock the workers take too.
- **Step 9's tools** (`gm3/step9/`), each in a line:
  - `itemkit.py`: the meshes, the materials and the ink.
  - `forge.py`: the forge's materials and parts by maker and rarity.
  - `specs.py` and `weapons.py`: the 20 weapon types, a weapon built from its parts.
  - `rt.py`, `dw.py`, `el.py`, `bb.py`, `ab.py`, `hm.py`, `hf.py`, `ol.py`: one module per maker (Roundtable, Dwarven,
    Elven, Boreal Bolt, Abyss, Hellmade, Hearthforge, Outlaw), its parts' builders (Roundtable's crossbow in
    `rt_xbow.py`).
  - `cs.py`: the casters' settings, handles, stones and inscriptions.
  - `arrows.py`: the arrows, one per maker of a bow's limbs (Q59).
  - `flail_rig.py`: the flail's spring chain (Q18).
  - `hands.py` and `measure_grips.py`: the grips against the clips.
  - `export_weapon.py`: an item's `.glb` and its slots at a race's size.
  - `hero_hands.py` with `hero-batch.sh` and `hero_sheets.py`: the weapons in GM2 heroes' hands (Q63).
  - The batch scripts (`batch2.sh`–`batch4.sh`, `maker-batch.sh`, `maker-sets.sh`, `cs-batch.sh`, `hands-batch.sh`) and
    the sheet composers (`sheet.py`, `sheets9.py`, `cs_sheet.py`, `cs_sheets.py`, `arrows_sheet.py`,
    `club_arrow_sheets.py`; `compose.py` lays the glow on, the rule step 6c took, GM3-P60).
- **Step 13's tools** (`gm3/step13/`), each in a line:
  - `fitkit.py`: rings on the six fit bodies, and the bulk for heavier makers.
  - `arm13.py`: the lining, the gloves, the shoes, the mail rows, the upper arms' lining under a coat.
  - `wear.py`: builds a maker's outfit on a fit body, binds it by weight rules, poses it in GM2's clips and renders it;
    `WEAR_MEASURE` measures how far the body comes through each piece per pose, `WEAR_LOUD` draws the body magenta to
    find gaps, `WEAR_SKIP` hides pieces.
  - `rt13.py`, `dw13.py`, `ct13.py`: one module per maker (Roundtable, Dwarven, the Church of Talos); since then
    `ab13.py`, `hf13.py`, `hm13.py` with `hmroyal13.py` (Abyss, Hearthforge, Hellmade).
  - `sh13.py`, `dwsh13.py`, `ctsh13.py`: their shields; since then `hfsh13.py`, `hmsh13.py`.
  - `light13.py`: the light armour's shared frame (Q162–Q168); `hflt13.py`, `ablt13.py`, `hmlt13.py`, `elt13.py`,
    `bblt13.py`, `oult13.py`, `vlt13.py`: one module per maker's light armour (Hearthforge, Abyss, Hellmade, Elven,
    Boreal Bolt, Outlaw, the Vampiric).
  - `marks13.py`: the makers' marks (the hexagon, the storm logo and bolt, rune glyphs).
  - `shield_sheet.py`: a shield type's ladder, face on.
  - `batch_maker.sh` and `loud.sh`: a maker's renders, and the magenta check (`NO_SHIELDS=1` for a maker with no
    shields, `TYPES` to choose the armour types); `light_batch.sh`: a light armour maker's batch.
  - `cloth13.py` and `cloth_batch.sh`: the clothing frame and a maker's batch; `imcl13.py`, `ctcl13.py`, `eltcl13.py`,
    `bbcl13.py`, `oucl13.py`, `hmcl13.py`, `vpcl13.py`: one module per maker's clothing; `oush13.py`: Outlaw's shields.
  - The remade armour, a module a maker and kind ("How it works", step 18, batches 2b and 2c and the remakes, has the
    table), with `strap13.py`, `skirtrule13.py` and `tucked13.py`; `makers_sheet.py`: all makers side by side with their
    outlines.
  - `WEAR_UNDER` in `wear.py` measures chosen pieces as if they were the body (the trousers through a skirt, Q334: the
    magenta check can't see them).
  - `sheets13.py`: the sheets per maker (six for a heavy armour with shields, five otherwise).
  - `look13.py` and `crop13.py`: pictures side by side.
- **What step 18 must take from it** (also in step 18's entry, "Steps"):
  - Roundtable's chainmail: its mail skirt with `seat=True` and the chausses standing out over the shorts
    (`CHAUSSES_OVER`), as Dwarven's; its gloves start under the sleeve's end (the wrists showed when bent). Roundtable's
    splint mail lines the upper arms under its coat (the armpit showed with the arm raised). These came from the
    manager's checks after Roundtable's approval (Q68); the look is unchanged.
  - The Church of Talos's cape (Q78) and Roundtable's tabard (Q67) were to swing on step 5's cloth springs in the
    engine; in the scratch renders they follow the hips by a weight rule. Since 2026-12-14 (the manager's choice, on step
    18's batch 2a): the cloth follows the approved weight rules in the repo too, and the chains come when armour is first
    worn on a moving figure.
  - Since 2026-12-14 (the manager's, on step 18's batch 2a): the chainmail's seat fix is in `rt13.chainmail`, which every
    other maker's chainmail is built on, so it goes to all five; Hellmade's crown settings' and cape clasps' rubies are
    built as gems (`hm13.py`, `hmroyal13.py`; the old files kept as `*.pre-gemfix`). On its approved heavy and light
    sheets they lay at the world's origin, a red speck on the floor between the feet from rare.

### Step 11: composite items (2026-12-12, the branch `gm3-step11`)

An item made of parts, each in its own palette, at the race's size in the hand, a bow's string drawn by the other hand
with its arrow, and the runes' glyphs on their slots (S6; Q2, Q4, O3; GM3-P11, GM3-P13; the user's Q82–Q84, the
manager's GM3-P68). The engine's side is general; the game's side builds a forged weapon's figure from the records
through a seam for step 18's part models (no real part model exists yet: the tests use stand-ins).
- **Parts joined at points** (`Engine/Statventure/Animation/Gear.cs`, `Docs/Animation.md`, "Composite items"): an
  `ActorItem` has `Parts` (`ItemPart`: a model joined at the node `Join` of the part `On`, 0 the item's own model, the
  root, or an earlier part), as an object parented to that node in Blender: at an empty as it is, at a bone (a skin's
  joint, a bow string's `nock`) with glTF's object axes undone first, as on a socket (C⁻¹). `ItemAssembly` places them in
  Blender's order (a part's place, its follows, then the parts joined to it) and refuses what it can't place (a join or
  an aim at a later part, a node a part hasn't, an aim with no axis, a part drawn while followed that no follow moves).
- **A palette per item, part and garment** (GM3-P11): `ActorItem.Palette`, `ItemPart.Palette` and `ActorGarment.Palette`,
  each falling back to the one above it and then the actor's; a garment's parts (a breastplate's glyph) are placed on
  the garment's own deformed node worlds.
- **The size in the hand** (Q2, Q82): `race.itemSize` (`Race.cs`, v3; `Race.V2` frozen with its upgrade to v3, the
  colour titles kept; the fixture `race/item-size`; the nine playable races' numbers in `Assets/Data/data/races`, the
  converter keeping each file's value; the other races 1). `ActorItem.Scale` scales the item about its grip under its
  socket (`Socket.ItemTransform(..., scale)`: S · C⁻¹ · socket · placement, Blender's root under the socket scaled so);
  its parts and its own spring chains (`HeldItem.Scale`) go with it. `FigurePlan.ItemSize` takes the race's, and the
  portraits' framing (`Portraits.RestPoints`) takes the scaled item and its parts.
- **The string's nock by state** (GM3-P13): an `ItemFollow` names a part's node, a socket of the wearer and the clips it
  follows in, each until a marker (`hold-bow` throughout, `bow` until `shoot`): Blender's Copy Location in world space,
  the node's place only, toward the socket's head by a weight. The weight is 1 where the wearer's acting strip plays a
  listed clip before its marker and 0 elsewhere, mixed over the layers as a channel mixes (`AnimationStack.MixAt`: a
  Replace strip by its influence, a Combine strip leaving it, a fade layer's entries by their fades, muted layers
  skipped), so a fade from `bow` into `idle` lets go as the fade goes. The bow's drawing hand is the other hand
  (`ItemFigures.OtherHand`).
- **The arrow** (Q83): a part on the string's `nock` with an `ItemAim` (Blender's Damped Track, `ItemAssembly.DampedTrack`:
  the least turn pointing the part's axis, along the item, `ItemAim.Along`, at a node of an earlier part) at the grip's
  `rest`, drawn only while a follow moves its join (`WhileFollowed`): from `hold-bow` to `shoot`.
- **The palettes** (`Game/Statventure.Game/Figures/ItemPalettes.cs`; GM3-P68, O3): the records' optional tones
  (`Game/Statventure.Game.Data/Forge/ForgeTones.cs`: `forge.tone` with lit, shadow, shine, glow and strength;
  `forge.material.tones` with the material's kind, metal, wood or thread, its body, edge and glow; `forge.material` v2's
  `tones`, `forge.maker` v2's `tones` by role, `forge.rune` v2's `glow`; each v1 frozen with its upgrade; the converter
  keeps them from the files; the fixtures `forge.material/vulcan-alloy-toned`, `forge.maker/elven-toned`,
  `forge.rune/empower-glow`). A part's palette is step 9's `Part.m` rule on its own material and its maker at the item's
  rarity: the body in a 0.30 band (a metal's with its highlight), a metal's edge its own or derived toward white, its
  channels (`deep`) its shadow darkened or a glowing material's light, a wood's own edge and darker channels, inlays a
  glowing metal's light or the trim, the maker's trim, stones (a 0.22 band, glowing by the rarity's step: epic 0.7,
  legendary and above 1), wrap, grip (`hold`: the material if a wood, else the wrap), plain fittings in iron's tones,
  marks, accent, bloom and dark; a slot the records give no tones for keeps the model's own material. A rune's glyph
  glows in its rune's colour, its own `glow` or the old `runeColor` (an element's glow, `#9fd8ff` for a scaling rune,
  `#ffd47a` for the others), at 0.6 (`ItemPalettes.GlyphGlow`, Q84).
- **A forged weapon's figure** (`ItemFigures.Weapon`): its main part's model on the socket, each other part's at the main
  part's `join.<role>` (`join.guard`, `join.handle`, `join.string`), each the model of its shape and maker at the item's
  rarity (the seam `PartModels`, step 18's table) in a palette of its own material and maker; each rune's glyph
  (`ItemModels.Glyph`, step 18's) on the main part's `rune.<n>`; a bow's follow and arrow (`ItemModels.Arrow`). A part
  or table entry it can't find is named in one `ArgumentException`. The hero's figure (`HeroFigure.cs`) takes such an
  item (`FigureItem.Parts`, `Palette`, `Follows`), checks its parts' models and builds it; nothing in the game makes one
  yet (the hero holds no forged item until the screens and step 18).
- **Blender's side** (`Tools/BlenderReference/make_models.py`: the stand-ins `composite-blade`, `-guard`, `-handle`,
  `-glyph`, `-limbs`, `-grip`, `-string`, `-arrow`, `-shield` and `-breastplate`, the last made on the fit woman's torso;
  `evaluate_animations.py`'s `attach_composites`): each part parented to its join, a follow a Copy Location whose
  influence a driver takes from a rig property keyed constant per clip (1 before the marker, 0 after), so Blender's NLA
  mixes the weight as the engine does; the arrow a Damped Track (TRACK_Y) at the grip's `rest`. The gear scenes
  `gear-composite` (the sword in the figure's swing), `gear-bow-hold`, `gear-bow-shoot`, `gear-bow-fades` (hold-bow,
  bow cut before its shot and idle with fades, and an idle at half influence over the bow) and `gear-hobbit` and
  `gear-goliath` (a sword and a shield at 0.773 and 1.162, in `hold-two-handed`); `GearReferenceTests` holds every part's
  root and every followed bone to Blender's within the gear scenes' tolerance and each weight to 10⁻⁶, and that the arrow
  is drawn exactly while its weight is above 0 (measured: within 0.0047 mm, the bow's fades the most, and the weights
  within 6·10⁻⁸). The hobbit's and the Goliath's scenes use a hold: in `strike` the engine's
  bones were 39.3 mm (the hobbit's right shin) and 52.3 mm (the Goliath's right thigh) off Blender's, the contacts
  Blender's side keeps on those bodies not being the engine's (outside this step; reported).
- **Two metals on one body** (`Scenes3D`'s `new-style-two-metals`, `NewStyle.TwoMetals`): the fit woman at rest in the
  stand-in breastplate in steel's tones with a water glyph, and the forged sword (a blade of a gold alloy by Elven, a
  guard of iron by Dwarven, an oak handle by Roundtable, two glyphs) in her right hand, each part in its own colours;
  held to Blender's render and Freestyle's ink under M6's limits (no limit changed), on the GPU and on lavapipe.
- **Tests:** `CompositeItemTests` (the weights over the layers and the fades, the follows' markers, the refusals, the
  Damped Track, the size about the grip) and `CompositeActorTests` (each part drawn where it joins in its own palette at
  the item's size; a garment's part; the arrow while the nock follows; a held item's chain at its size) in the engine's
  tests; `ItemPaletteTests` (step 9's tones for the stand-in materials and makers, exact), `ItemFigureTests` (a sword of
  three makers and a bow from the records) and `CompositeFigureTests` (the heroes' items at their races' sizes; a forged
  item's figure built) in the game's (`StandInTones.cs`: step 9's tones for iron, steel, a gold alloy, Vulcan alloy, oak
  and a string, and three makers, in a scratch data folder); the record tests for the new fields and their fixtures. The
  editor shows the two new kinds (`GameTesting.LibraryKinds` 172) and the race's new row ("Item size", GM3-P71).

### Step 22: the second hand's grip (2026-12-12, the branch `gm3-step22`)

GM3-P12, GM3-P51; Q2; the user's Q102–Q104 ("Questions from the steps"); the rule written out in `Docs/Animation.md`,
"How it's done", "The second hand's grip".
- **What it fixes:** the six clips that hold an item in both hands (`hold-two-handed`, `swing-two-handed`,
  `hold-crossbow`, `crossbow`, `hold-bow`, `bow`) are keyed on the man (`humanoid/bodies/human-male-average`); on every
  other body, its contacts kept (GM2-P37), the second hand missed the item: the most a clip, the bow aside, GM2's woman
  32–45 mm, the hobbit 51–73, the Goliath 57–98, the fit women 68–137, the fit men 14–72.
- **The data:** the clip library's table `GRIPS` (`Tools/Models/humanoid/clips/library.py`) writes each clip's `grip`
  into its animation's extras: the keyed body, the main hand's socket (the right's for the two-handed weapon and the
  crossbow, the left's for the bow), the second hand's socket and its arm (upper arm, forearm, hand), the event up to
  which it holds (the bow's `shoot`) and a draw's two frames (the bow's 0 and 25, its keys with the string at rest and
  fully drawn), written in seconds. `clips.glb` made again with the pinned 5.2.0: only those six animations' extras
  changed, its binary chunk the same; `models.pak` made again by its script, the race packs the same bytes. In the engine
  the `model.grip` record (v1) in `model.animation` v4 (v3 upgraded: no grip); the model's check refuses a grip without a
  body, sockets or joints the model lacks, an arm not three joints each the child of the one before or with a turn the
  clip doesn't key, a second socket off the hand or a main socket on the arm it moves, an event the clip lacks, a draw
  that isn't two of the clip's key times, the first before the second; the clip's loading refuses the same draw and
  event again (`ClipGrip`), and a gripped clip bound to a body with a mesh without its keyed body.
- **The solve** (`Animation/Grips.cs`): the second socket's place and turn in the main socket's frame are measured on the
  keyed body at every key time; when the clip is bound to a body, after the contacts, once per skeleton, clip and item
  size, the second arm is solved at every key time so the socket takes them, the place times the item's size in the hand
  (Q2; `ClipBinding(clip, skeleton, itemSize)`, 1 by default; the game's figures bound at their race's, Q82,
  `LiveViews`); the arm's turns become linear
  curves the binding plays instead of the clip's. On the keyed man nothing moves and the binding has no grip (his poses
  the clip's to the bit); GM2's other male builds share his skeleton, so the same; a body without a mesh isn't solved.
- **Out of reach (the rule, kept on the manager's word of 2026-12-12):** a place the arm can't reach leaves it straight
  toward the place and the key is counted (`GripCorrection.Clamped`, the most left over `LeftOver`). Measured: the
  Goliath's `swing-two-handed`, 13 keys about the hit (frames 17–29), up to 32.9 mm short, the elbow straightening 38° in
  a frame at frame 17 (the clip's own most 15.6°); the Goliath's `bow`, 3 keys early in the draw (frames 9–11), up to
  5.3 mm; nothing else on any body.
- **The bow (Q102, Q103):** while the string is at rest the string hand takes the whole place; from the draw's start it
  keeps the keyed place across and along the bow (times the size) and goes from the keyed distance behind the grip to the
  body's own by the share of the man's draw done (his socket's way behind the grip from frame 0 to 25, 0 to 1, 1 beyond):
  at full draw (frames 25–36) the string hand sits 467–555 mm behind the grip on the hobbit, 521–674 on the fit women,
  652–787 on GM2's woman, 644–829 on the fit men, 985–1170 on the Goliath, at each one's cheek (the man's 732–878), the
  wrist bent at most 27–35° (the Goliath 61.6°; the kit's bound 74°; the rule as first written up to 144°). After `shoot`
  the grip lets go over 0.1 s (`GripRule.Fade`): each arm turn slerped from the grip's to the clip's own by the time's
  share, nothing held from frame 42; the most in a frame over frames 36–43 the wrist 2.3–9.4 mm and the forearm 1.2–4.0°
  (cut at the shot it was 53–320 mm and 20–150°; the clip's own 2.4–5.0 mm and 1.2°).
- **Measured** (every frame at 60 a second, GM2's woman, hobbit and Goliath and the six fit mannequins; the table in
  scratch, `claude-work/gm3/step22/approval/measures-q102.txt`): the socket on its place within 0.05 mm and its turn within
  0.01° (the tests' bounds) at every key but the clamped ones; the wrist bent at most 41.5° (the fit slender woman's swing; the bow's above),
  under the kit's 74°; the jumps in a frame of the elbow and the wrist within a few degrees of the clip's own but the
  Goliath's clamped swing; the elbow pointing within 23° of where the clip points it (the bow 5–18°). Q104 left as it is:
  the Goliath's left forearm across his belly in `hold-crossbow`, up to about 45 mm into the skin by the measure (5 mm
  before); at his race's size 23 mm, and the hobbit's two-handed clips at hers 17 and 96 mm (88 and 106 at size 1; Q104
  in "Questions from the steps"; the Goliath's clamped swing keys 11, 22.7 mm, from 13, 32.9; his bow none clamped,
  from 3). A body's 34 clips are bound in 0.7–0.9 s on
  one thread, the grip's curves 27 KiB on the woman (`HumanoidCostTests`); a frame costs what it did.
- **Blender's side** (`Tools/BlenderReference/clip_grips.py`): the same measure on the keyed body's `.glb`, the same
  solve on the action's F-curves at every frame after `clip_contacts.py`, the arm's turns keyed back (linear), in
  `evaluate_animations.py` and `render.py`'s `pose_at` (so `assemble.py`'s). The woman's six gripped scenes made again
  with the pinned 5.2.0 (`Golden/anim-humanoid-<clip>-female.json`): the engine on frames within 0.0039 mm of them (the
  limit 0.02), between frames at most 0.62 of the allowance; the man's six came out the same bytes; `render.py`'s pose
  within 0.0005 mm of the evaluation's at frames 24 and 38. A scene's size in the hand (`AnimationScene.ItemSize`, the
  scenes file's `itemSize`, 1 when not given) is the size `evaluate_animations.py` holds at; step 11's `gear-hobbit` and
  `gear-goliath` at their races' 0.773 and 1.162, made again (GM3-P72): only the left arm and the shield moved, the
  engine within 0.0006 and 0.0012 mm of them on frames.
- **Pictures** (scratch, `claude-work/gm3/step22/approval/sheets/` and `approval-q102/sheets/`): each body and clip
  before above after, from two sides on a floor, with plain stand-in items; the bow for five bodies after Q102 and Q103;
  the Goliath's and the hobbit's at their races' sizes (`approval-race/sheets/`).
- **In the game:** a hero's figure binds its clips at its race's size in the hand (`FigurePlan.ItemSize`, Q82;
  `LiveViews`), so the hand meets the item as it is drawn there.
- **Beside it:** `ContactsKeptTests` binds without the grip (the contacts alone, which the grip follows); the editor's
  `preview-model` fixture shows the new Grip row, its two Chromium goldens captured again at the finals (the manager's
  choice, `make-editor-references.sh preview-model`): the form a row taller, its scrollbar thumb's end moved (19 pixels
  at 1 and 31 at 1.65 past 12 levels), the engine 29 and 306 pixels from them (44 and 323 from the old ones; the limit
  0.2 %).
- **The step's own choices:** the full draw a second frame of the table (25), so the hand comes to its own distance as
  the man's draw goes, with no snap at the draw's start; across and along the bow kept as keyed (the man's string hand
  76–86 mm across it while drawing), which keeps him unchanged; the fade a slerp of each turn by a weight linear in time;
  times in seconds in the extras and the record, frames in the table; a straight arm's plane square to the upper arm
  through the forearm's X; a wrist already in place turning the hand alone; a socket within 1 µm and 1e-6 rad left as it
  is (`GripRule`).
- **Tests:** `Humanoid/SecondHandGripTests.cs` (20: the six clips' grips; on the keyed man the hand on the item and
  nothing changed; on every other body the hand on its place or the key clamped and counted, the fade's held turn
  recovered; the item's size; the bow's own anchor; the release over 0.1 s; once per body, clip and size; the keyed body
  missing; the hand turned alone; a place inside the arm's fold clamped; the loading's refusals),
  `Render3D/ModelPackTests.cs` (the record's round trip, the extras read and the broken ones refused),
  `Render3D/ModelValidationTests.cs` (16 new: the grip's checks), the records' layouts, fixtures and marks; the two gear
  scenes at their races' sizes in `AnimationReferenceTests` and `GearReferenceTests` (both bind a scene's clips at its
  size); the game's `LiveViewsTests` (each race's figure in the carousel with its clips bound at its race's size).
- **Checked by breaking:** 61 mutations (`mutate.py`): 60 killed (the weight and the fade, the draw's share and blend, the
  solve's steps, the counts, the cache by size, the binding, the records' checks, the import); one that can't differ on
  the data: the grip solved on the clip without its contacts, since the contacts turn no arm joint of the six clips on
  any of the nine bodies (the largest difference 0) and their lift of the hips moves the main socket and the second arm
  alike. The fold's clamp, first a survivor, is held by its own test. Then 5 on the race's size (2026-12-13): a hero's
  figure bound at 1 (5 races' figures fail) and a scene bound at 1 in either reference test (the two gear scenes fail)
  killed; the scenes file written without the size not, since its test writes the file and fails on none of its
  fields: the change shows as the file's diff, and the references made from it would be held at 1, which the gear
  scenes then fail; nor `GearReferenceTests`' stack bound at 1, which can't differ: a scene of one clip is posed by its
  binding, the stack giving only the follows' weights, by time.
### Step 24: SVG colours and dashes, faded text, per-side dashes, the empty gutter, the view's clip (2026-12-12 and 13, the branch `gm3-step24`)

Seven engine gaps against Chromium 152 that steps 15 and 16 found (the user's Q93, Q94, Q105, Q111 and Q120; GM3-P69):
Blink's rule ported for each, and held to Chromium's main frame at 1 and 1.65. The rules, the engine's files and the
numbers are in `Docs/Compositing-Port.md`, "SVG colours and dashes, faded text, dashed sides, the empty gutter, the
view's clip".
- **SVG paint from the cascade (Q93).** `fill`, `stroke`, their opacities, `stroke-width`, the dashes, `fill-rule`, the
  caps and the joins are taken from author rules and the style attribute above the presentation attributes, inherited
  from the HTML around an svg too (`UI/Style/Properties.Svg.cs`, `UiPainter.Svg.cs`). An epic rune's icon is purple
  by the game's rule, as the old game's. `ui.pak` was made again: its compiled stylesheets keep these properties now.
- **SVG dashes (Q93).** `stroke-dasharray` and `stroke-dashoffset` are drawn as Skia's dash path effect
  (`Canvas/StrokeDash.cs`), so the empty rune slot's diamond is dashed.
- **The faded slot's text (Q105).** Under the clip-layer bleed avoidance (a rounded box whose border doesn't hide its
  background's edge) the painter records Blink's rounded clip. That clip ends the opaque analysis, so the empty rune
  slot's text in its .78 group is grayscale as Chromium's.
- **Dashed borders (Q105, Q111).** A border whose visible sides are all dashed is painted side by side as Blink's
  `BoxBorderPainter` paints it (`UI/Paint/DashedBorderPainter.cs`). Each side is dashed by its own width; a rounded side
  is dashed round the centreline and clipped to its quad. Under the clip layer a rounded box with a background is
  clipped to its outer edge once, not side by side.
- **The empty gutter (Q94).** `scrollbar-gutter: stable` with nothing to scroll keeps its room and paints no bar or
  arrows. Content may paint into the empty gutter, and the horizontal thumb is as long as Chromium's
  (`LayoutBox.VerticalGutterOnly`, `OverflowClipWidth`).
- **The view's clip (Q120).** The page is clipped to the view less its scrollbars, so a transparent track shows the
  page's background. A blur or a drop shadow reads its input from past the clip, as Blink's clip expander does
  (`UiPainter.Traverse`, `Canvas.PushLayer`).
- **Tests:** `Ui/SvgPaintReferenceTests` (6), `Ui/DashedBorderReferenceTests` (25), `Ui/ScrollbarGutterReferenceTests`
  (5) and `Ui/ViewClipReferenceTests` (21): main-frame pages captured in Chromium in a headless cage, compared page by
  page and drawing by drawing, box by box or strip by strip, and each faded slot's text checked LCD or grayscale as
  Chromium's. `LcdTextRuleReferenceTests`' fringe count is shared (internal).
- **What moved:** of every screen comparison of both test projects, nothing got worse. 25 existing comparisons moved:
  the old game's screens (an SVG a rule leaves unfilled), `ui-bg-layers@1.65` and step 15's inventory came nearer
  Chromium, and six pages' scrollbar columns changed by 1 to 9 levels.
- **Step 15's mask removed (Q106):** the inventory's fixtures compare the empty rune slot again and pass:
  `inventory-exotic-end-light` 182 pixels past 12 levels at 1 (0.013 %; 6,951 on `main` without the mask) and
  `inventory-matching-end-dark` 536 (0.039 %; 2,855).
- **Left for the manager** (found beside it, not this step's; `Docs/Game-Plan.md`, "Engine items the port will meet"):
  - the svg root not snapped to whole device pixels;
  - CSS `opacity` and `color` on SVG children;
  - the SVG painting properties' transitions are discrete;
  - dotted borders, dashed outlines and borders mixing dashed with other styles still on the canvas's shader;
  - a square-capped zero-length dash;
  - the horizontal thumb a device pixel long at 1.65 for some sizes;
  - a page 0.15 px over the view overflowing at 1.65;
  - Chromium's dark row under a box that is a layer of its own, where it ends a fraction into a device pixel at 1.65.
- **Checked by breaking:** 57 breaks (`mutate.py`, `claude-work/gm3/step24/mutations/`), 51 caught after the pages had
  cases added for the first run's survivors (black and white boxes 16 to 24 px thick, nested HTML ancestors, a keyframe's
  `inherit`, a dashed triangle's apex). Six stand: four can't differ, and two move only antialiased pixels under the
  60-level limit (`Docs/Compositing-Port.md`, "Breaks" in this step's section).

### Step 14: the item pictures (2026-12-13, the branch `gm3-step14`)

GM3-P19, GM3-P20; Q6–Q8; the user's Q140–Q147 at the approval stop and Q158–Q160 on the report's open questions
("Questions from the steps"). The engine's half is in `Docs/Renderer-3D.md`, "Still pictures" and "The item pictures
against Blender".
- **The engine** (`Render3D/StillPictures.cs`, `View3D`, `UI/SurfaceViews.cs`, `RenderTarget3D`): a `surface` shows any
  `ISurfacePicture`, told each frame whether its content box is in view (the viewport and every scroller's clip,
  `SurfaceViews.InView`); `StillPictures` draws the stills with one renderer, a target per size and one own shadow map,
  only in view, at most six a frame, each once, kept up to 8 MiB (the least recently seen in view going first) and all
  given back with the last still; a still is drawn by the same render and picture pass as its view
  (`View3D.RenderInto`), so it is its view's picture pixel for pixel.
- **The pictures** (`Figures/ItemPictures.cs`): an `ItemPicture` is a kind (weapon, bow, shield, armour, goods) with a
  `FigureItem` (its model and parts, step 11's) or an armour piece's garments and its mannequin, and the item's frame;
  `ItemPictureRules` holds the choices: each kind's pose at each size, the study's 110 mm lens and its light, the
  margins, the ink and the glow. `ItemScene` rents the models from a shelf (`ModelShelf`: each model read once and
  shared, up to 48 kept unrented, another data starting afresh), joins a rigid item's parts by `ItemAssembly` with no
  follows (the bow's string straight; its arrow, drawn only on the string, left out), fits armour's garments to the
  mannequin's body at rest, frames what it draws (every moment of the sway for the details) and gives the draw items at
  any moment, one group (one outline, one glow, one own shadow map). `ItemPictures.Still` gives a `StillPicture` of the
  small pose; `ItemPictureViews` shows stills and the details' live view (`LiveItemView`, a `View3D` of its own, drawn
  only in view, reframed on a new size, rocking by the document's frames and paused while the window is hidden) in
  surfaces and lets them go; a picture that can't be made (a model missing, a part joined where its model has no point,
  an armour piece without its mannequin) logs a warning under "Items" and leaves its box empty.
- **The user's choices** (Q140–Q147): stills: a blade or a bow rising at 45° to the right, the flat turned 30° toward
  the viewer; a shield or goods upright, turned 30° to the left; armour from the front, the piece alone as fitted to the
  mannequin; a tenth of each side clear; ink 1.0 and 0.6 px. Details: a weapon and a bow lying point to the right, the
  flat 15° up, rocking about the length; the rest upright from the front rocking about the upright; ±30° over 8 s, a
  sine; armour on the mannequin (GM3-P46's tone, its rest pose: the manager's Q1 at the first stop) framed on the piece,
  the mannequin cut by the box; 8 % clear; the study's ink, 2.3 and 1.25 px. Both: the study's sun fixed to the camera;
  the glow's spread 4.7 times the outline (Q30); the view transparent over the box's CSS ground and rarity glow.
- **The mannequin** (Q8, `ItemPictures.MannequinOf`): the fit body of the hero's sex and build
  (`models/anime/mannequins/human-<sex>-<build>`, the look's body's build; average when the data hasn't the body; the
  average man's without a hero).
- **On the window since GM6 step C3** (2026-12-25, `Figures/ScreenPictures.cs`): one `ItemPictures`, `ItemPictureViews` and
  `LiveItemViews` for the pack, the catalogue, the sheet, the shops and the Apothecary; `ItemPictureKind.Thing` is a flask, an
  ingredient, a trap (`ItemPictureRules.PoseOf(ItemPicture, size)` tilts it by its `FromAbove`). **Left to step 20:**
  `LiveItemViews.PictureOf` for forged items, artifacts, key items and runes, and what `ShowLarge` does with the wearer.
- **Not wired by step 14** (the manager's Q2 at the first stop): step 20 writes `IItemViews` for `GameItem` (which picture an
  item has: its kind, its `FigureItem` from `ItemFigures`, an armour piece's garments, the hero's mannequin) and wires
  `ItemPictureViews` into the inventory's, the doll's and the catalogue's surfaces. The fit bodies are read from the
  data at `models/anime/mannequins/`, where step 18 puts them (GM3-P50); the tests mount them from
  `Assets/Models/anime/`. The item pictures' Blender references were rendered from those committed bodies: rebuilding
  the mannequins (step 18) means rendering the item-picture references again (`make-blender-references.sh`, 8b; the
  manager tells step 18, 2026-12-13).
- **The budget and the bound (the step's, measured; `Docs/Renderer-3D.md`, "Still pictures"):** six stills a frame, at
  most 2.7 ms on the PC's GPU, so the game's first window (about 5 rows) shows every picture in the first frame, 2560 ×
  1440 (about 10) in two, 3840 × 2160 (about 20) in four; a row scrolled into view by the wheel is drawn the next frame.
  The cache 8 MiB, about 180 stills at 1.65. A live view of the details holds 27.6–54.8 MiB on the GPU (25.5–49.9 on
  lavapipe: its target, its own shadow map, the picture) and a frame of it costs 0.16–0.74 ms on the GPU (5.5–62 ms on
  lavapipe, the breastplate on its mannequin the most). The live view keeps its own shadow map (the manager's ruling,
  2026-12-13); it could share the stills' map instead, saving about 16 MiB, if memory ever matters.
- **Against Blender:** each sample's still (at four times its 106 px) and details' picture held to Blender's render of
  its scene under `ReferenceLimits.ItemPicture` (M6's, the edges' mean, the stray pixels and the shadows' left over
  widened where measured, the left over judged only where an item's own shadows are more than next to nothing;
  accepted as measured by the user's Q158; `Docs/Renderer-3D.md`, "The item pictures against Blender").
- **Found:** the bow's string (3.6 mm, 0.3 px at a row's size) isn't drawn in its stills: at exactly 45° through the
  pixels' middles it falls between the four samples of every pixel (Blender draws a faint line); the approved stills
  showed it so, and the user accepted it (Q159). The bow's details box is still the old upright one (`is-upright`, 150
  px tall: step 15's `InventoryMarkup.ForgedViewClass`); lying (Q141) it is framed in it as it is, with room above and
  below, until step 20 makes it 420 × 112 like the weapons' (Q160).
- **Tests:** `StillPicturesTests` (8: a still its view's picture at 1 and 1.65, the budget and the drawing in view, a
  surface showing only its own still, the bound and its order, one target a size and one map and everything given back,
  `InView`, a list scrolled), `ItemPicturesTests` (4: the poses, the framing in every box at 1 and 1.65, a still its
  scene in a view, the details rocking and pausing), `ItemPictureMemoryTests` (5: the mannequin, armour alone and worn,
  the shelf, what can't be made, everything given back), `ItemPictureReferenceTests` (Blender: the scenes up to date,
  the list the scene's draw, the ten pictures, the limits and each one's bite); `ItemPictureCost` (the measures, with
  `STATVENTURE_ITEM_PICTURE_COST`) and the approval's pictures (`STATVENTURE_ITEM_PICTURES`) run only when asked.
- **Checked by breaking:** 75 breaks (`mutate.py`, `claude-work/gm3/step14/mutations/`), 69 caught at first; the six
  that stood were gaps, each closed by a test and then caught: a target made again for a size held, the shared own
  shadow map disposed with a target, a still let go keeping its texture, a model given back once too often, the same
  item shown again drawn again, the live view not framed again at a new size.

### Step 17: the Dev catalogue and the sounds (2026-12-13, the branch `gm3-step17`)

- **The window** (`Game/Statventure.Game/Screens/Catalogue/CatalogueScreen.cs` and `CatalogueMarkup.cs`;
  `Assets/UI/styles/catalogue.css`): the old `#item-picker` (`index.html` 438–462: "Item catalogue", "Add an item", the
  intro "Choose from every item in the game.", the search, the filters with Q136's sixth, Runes) and the old
  `renderAvailableItems` (`app.js` 4295–4346) with Q5's additions, in this order: the weapon types' forge rows (the
  old, 4305–4316: "Forge: <type>", "Random parts and materials · Level N · Melee|Ranged"), the armour types' in their
  form (Q133, the old label of the type's category: Heavy, Light, Clothing, Shield), the masterworks and the Exotics in
  their order as items (Q134: the masterwork's own name, Q150; its rarity's accent and tag; "<category> · <kind> · Level
  N"), the catalogue's artifacts and key items as the old list has them (its consumables and ingredients since GM6 step
  A2: the Consumables filter showed the old empty state until then), then the runes as the inventory words them (Q135: "Rune ·
  <kind> · Not sold by shops"). A row shows when its category is the filter's (All: every one), it fits the slot the
  inventory's "+" was opened for, and its name holds the search (trimmed, lower case; the old 4297). A forge row and a
  masterwork fit a slot by their kind alone (a one-handed weapon either hand, a two-handed one the primary hand, a
  shield the off hand, other armour the armour slot; no race's or strength's check, the manager's ruling of
  2026-12-13); the catalogue's items by `ItemRules.EquipSlots`, as the old list. No row: the old three messages.
- **Opening and closing**: the inventory's "+" runs `open-item-catalogue[=<slot>]` (step 15's command, enabled only in
  Dev Mode with a character open): the slot remembered, the search emptied and focused, the list written, the window
  opened over the inventory, and the log says what it shows (`[Catalogue] the item catalogue opened for the Off-hand
  slot: 29 rows (filter all)`, or `empty (filter F): <its words>`). The filter stays as chosen until the inventory opens
  again (the old `openInventory` sets it back to All, 5726–5749). Escape, the close buttons and the backdrop close it
  before the inventory (the old order, 5921–5941); it closes with the session.
- **Forge and Add** (4323–4345): Forge makes a weapon or armour type with the run's randomness and the old forge rows'
  options (`Source = "loot"`, `RuneFillChance = 0.3`) at the hero's level, a masterwork or an Exotic by
  `GenerateMasterwork` at the hero's level, at most 100 while Limitless is off (Q5; decision 8); Add takes the item (a
  rune its item). The piece goes into the pack, saved; its details show in the inventory (a new command of the
  inventory's, `show-item-details <id>`); "<name> forged and added to your inventory" (or "<name> added to your
  inventory") goes on the inventory's status line through its one writer (`InventoryMarkup.SetStatus`, Q101's line) and
  into the log with the id (`[Catalogue] <message> (<id>)`); an Add writes the list again, a Forge leaves it and its
  focus as the old one does.
- **The pictures** (Q137): each row's `surface` (`.item-catalogue-view`, 44 px: the rarity's glow on a dark ground in
  `catalogue.css` until step 20 draws it) is given to `IItemViews.ShowStill` with the row's item: a forge row's fixed
  sample (the type forged at the row's level with every draw 0.5, as the old masterwork templates are made;
  `CatalogueSamples`, kept by kind, key and level), a masterwork's sample, a catalogue item itself.
- **Held to the old game**: the new oracle module `item-catalogue` (`Tools/OldGameOracle/modules/item-catalogue.cjs`,
  in the old page through the test client): `list`, 69 cases (each of the six filters, the five slots and none, 17
  searches from the empty one to markup and quotes, Ser Alrik at Level 30, heroes of seven races and none at Levels 1 to
  100), each the canonical form of the old function's list and of Q5's form of it, written by the module
  from the old page's own helpers (its rarity tag, kind and labels); `forge`, 80 cases (the 23 weapon types, 12 armour
  types and 37 masterworks, and 8 at a new hero and at level 100), each with 120 draws of mulberry32 given to the old code
  as its randomness (the old Forge button clicked for a weapon type; `generateArmor` with the forge rows' options; the
  masterworks at the capped level), its status, its class and the pack; `add`, 8 cases. 157 cases, 1.87 MB.
  `CatalogueTextsTests`: the list equal to Q5's form case for case and Q5's form keeping the old rows as they are (over
  a thousand rows); each forge, with the same draws, the old one's status, class and piece; each Add the old one's.
- **The five sounds** (Q13; the user's picks by ear, Q151–Q155, 2026-12-13, each source a byte-identical copy of its
  candidate): three candidates a sound, 15 in all, each its own image (steel drawn, buckles, a ring or a chime, a
  piece set down, the anvil), every voice over within 0.3 s with its 50 ms release (GM1's rule), levelled as GM1's and
  GM2's (the mean of the K- and A-weighted loudness over the loudest 100 ms at −31.5 dB at the first start's effects 60
  %), told apart from each other and from the game's fifteen offline by octave bands and envelope (scratch:
  `claude-work/gm3/step17/sounds/`, with the measurements and the scratch tools). The user listened with `play-sounds.sh
  --candidates` and the renders' WAV files.

  | Sound | Pick | What it is | Patch level | Layers | To −40 dB | At 60 %: peak, RMS-100, loudness |
  | --- | --- | --- | --- | --- | --- | --- |
  | `weapon-equipped` | b | a blade drawn slowly from a leather scabbard | 0.3003 | 3 | 245 ms | −23.6, −36.1, −31.5 dB |
  | `armor-equipped` | b | a buckle snapped shut | 0.5821 | 5 | 100 ms | −15.8, −35.1, −31.5 dB |
  | `artifact-equipped` | c | a ring slipped on | 0.2138 | 4 | 210 ms | −24.9, −36.3, −31.5 dB |
  | `item-unequipped` | a | a buckle undone, the piece set down | 0.7852 | 4 | 165 ms | −15.2, −30.4, −31.5 dB |
  | `item-forged` | a | one hammer strike on the anvil | 0.1679 | 6 | 230 ms | −18.3, −34.8, −31.5 dB |

- **Where they are**: `Assets/Audio/effects/<name>.json`; `audio.pak` made again by `make-music-data.sh` inside the
  headless compositor (138 entries; reusing the old pack, reusing again and fresh: the same bytes);
  `Game/Statventure.Game/Sounds/SoundNames` (`WeaponEquipped`, `ArmorEquipped`, `ArtifactEquipped`, `ItemUnequipped`,
  `ItemForged`; `Gear`, the five in Q151–Q155's order; `All`, the twenty). They weigh 5 in `GameSounds.Weight`, as the
  hero's seven, so each is its action's one sound over the press, a refusal, a save or a window.
- **The wiring:**

  | Action | Sound |
  | --- | --- |
  | An item put on (`equip-item`: the inventory's equip buttons), a weapon | `weapon-equipped` |
  | Armour or a shield put on | `armor-equipped` |
  | An artifact put on | `artifact-equipped` |
  | A slot's item taken off (a filled slot's click, `unequip-item`) | `item-unequipped` |
  | An equip refused (the rules' message on the status line) | `ui-refused` |
  | The inventory's star, either way | `ui-toggle` |
  | Forge in the catalogue (a weapon or armour type, a masterwork) | `item-forged` |
  | Add in the catalogue | GM1's `ui-press` |

  The blocked off hand's click and a malformed command do nothing and sound nothing of their own.
- **The leave for the pack's new content** (the manager's, 2026-12-13): `MusicLibraryTests.TheCommittedPackHoldsTheGamesMusic`
  (15 → 20 effects), `AudioMarksTests.TheCommittedPackPasses` (133 → 138 entries), the editor's fixture `preview-effect`
  (its markup and its two goldens captured again headless: five rows more). `SoundNamesTests.AllIsTheFifteen` is
  `AllIsTheTwenty` (the list holds the five too). No tolerance changed.
- **Checks**: a fixture per sound against Chromium (`AudioFixtures.GameSound`, M8's rule; the goldens are the renders
  the user heard: `weapon-equipped` and `item-unequipped` sample for sample, `armor-equipped`, `artifact-equipped` and
  `item-forged` within Chromium's summing order, 2.2e-8, 1.5e-8 and 3.0e-8); the engine's `GameSoundsTests` (the twenty
  sources, the pack holding exactly them, each registered and over within 0.3 s); the game's `SoundNamesTests` (the
  five names, `Gear`, `All`), `GameSoundsTests` (the five weigh 5; a click asking for one sounds it alone; they play
  from the committed pack), `DollActionsTests.EachGearActionSoundsItsOwn`,
  `InventoryScreenTests.TheStarTogglesAndAnEquipSoundsItsCategory`, `CatalogueScreenTests.AForgeSoundsTheHammerAndAnAddThePress`.
- **The fixtures** (`Tests/Statventure.Game.Tests/Screens/CatalogueScreenFixtures.cs`, 1440 × 960, the two themes in
  turn): `catalogue-plain`, `-end` (the list scrolled to its end), `-searched` ("sword"), `-no-match`, `-filter-weapon`,
  `-filter-armor`, `-filter-artifact`, `-filter-consumable` (the old empty state), `-filter-rune`, `-filter-weapon-end`,
  `-slot-primary-hand`, `-slot-off-hand`, `-slot-armor`, `-slot-artifact` and `-forged` (a masterwork forged with the
  run's randomness seeded 1717: its details in the inventory under the catalogue). Ser Alrik with the approval stop's
  gear; the Exotics' wave stopped; the pointer moved to the page's corner. Chromium's goldens are captured with the
  headless output at 3200 × 3200 (`MODE=3200x3200 make-game-screen-references.sh catalogue-…`): at 2400 × 2400 the
  cage's resting pointer (1200 device px from the corner, the page's 727 px at 1.65) lit a row under it in eight of the
  1.65 captures (0.23–3.12 % of the pixels past the limit); at 3200 it rests outside the page at both scales (1584
  device px tall at 1.65). All 30 within the screens' limits (12 levels, 0.2 %).
- **The end-to-end flow** (`Tools/Packaging/end_to_end.py`, `gear_runs`, after the new hero's flow, on a per-user folder
  of its own): a human hero made; in Dev Mode the inventory opened from the sheet's rail, its "+", the first row (a
  longsword) forged, the catalogue closed by Escape and the sword put in the primary hand by its row's button, the
  inventory closed: every step read from the log (the forge's line with the id, "<name> equipped in Primary hand", the
  figure's line ending `wearing models/humanoid/gear/sword on socket.hand.R`), and the sheet's capture judged by the
  approved look's colours (a filled slot's 5 px rarity bar, 60 px tall at least, in one of the colours the approved
  captures of the doll and the inventory show, `#9a9a92`, `#4fae63`, `#3d8fe0`, `#a65ad6`, `#e8b53a`: one bar; none on
  the new hero's sheet); opened again outside Dev Mode, the sword still held and its slot still filled; in Dev Mode
  again, the Armor filter's first row (full plate) forged and put on by its row's Armor button: two bars, the armour's
  below the sword's. The armour slot's picture and the sword in the hand on the sheet are step 21's.
- **Choices of the step's own** (internal): the inventory's `show-item-details <id>` command, so the catalogue shows the
  forged or added item's details without reaching into the inventory; the catalogue writes the inventory's status line
  through `InventoryMarkup.SetStatus`; the buttons `data-forge-type` (weapon and armour types: their ids differ) and
  `data-forge-masterwork`; the picture box `.item-catalogue-view` in `catalogue.css` (a sheet of the step's own in
  `ui.pak`); the command enabled only in Dev Mode with a character, the window closed with the session; the samples
  kept by kind, key and level; the masterworks forged at the capped level; the Consumables filter showing the old empty
  state; the oracle module's name `item-catalogue`; `make-music-data.sh` run from a scratch copy writing its folder in the
  step's scratch (the cache's `music-data` folder is shared by every worktree).
- **Tests**: `CatalogueTextsTests` (4, the oracle), `CatalogueScreenTests` (11: opening, the filter's life, Escape and
  the backdrop, Dev Mode only, Forge, a masterwork and an armour type at the hero's level, the cap of 100 and Limitless,
  Add, the pictures, the search, the sounds), the sound tests above, and the fixtures through `GameScreenTests`. The new
  tests' own limits: the oracle's comparisons exact; the screens' at the existing limits.
- **Breaks**: 62 breaks (`mutate.py`, `claude-work/gm3/step17/mutations/`: the markup, the screen, the sounds' names,
  weights and wiring, three patches, their fixtures and the engine's list), 61 caught. 58 of the first 61 at once;
  W3 (the five weighing 4) stood only because the run's filter missed the game's `GameSoundsTests` (in
  `Statventure.Game.Tests`) and was caught with it right; C21 (a row's sample kept by its key alone, not its level) was a
  gap, closed by a case at the hero's level 60 and then caught; C20b (the samples' rune fill 0.6, added in the second
  run) stood at level 31, which has no rune slots, and is caught by the case at 60 (two slots). One stands: C20 (the
  rune fill 0.5 for 0.3) can't differ, since every draw is 0.5 and 0.5 passes both.

### Step 18: the families in the repo, batch 1: step 9's weapons and casters (2026-12-13, the branch `gm3-step18`)

S8; GM3-P23; the user's Q138, Q139, Q148, Q156 and Q157 ("Questions from the steps"); the manager's rulings of
2026-12-13 (below).
Batch 1 is step 9's approved art (Q17–Q63): the eight makers' weapon parts, the caster parts (settings, stones, handles,
inscriptions), the arrows, and the flail's spring chain. Batch 2 (step 13's armour and shields, with the mannequins)
comes after this batch merges. Step 14's item-picture references are rendered on the committed mannequins
(`models/anime/mannequins/…`): if batch 2 rebuilds the mannequins or moves them into a pack, it renders those again
(step 14's block of `make-blender-references.sh`).
- **The manager's rulings (2026-12-13, on the step's reports; the user answered Q138, Q139 and Q148):**
  1. The materials step 9 never drew get tones. The manager approved the 15 proposals as his art decision ("The tones"
     below).
  2. `forge.stone` v2 and `forge.ink` v2 carry tones, and step 9's rule for the casters' palettes is approved.
  3. A rune without a glyph or a slot is left out of the figure. This is an internal choice; the slots come with
     step 19.
  4. Step 11's hook changes as follows:
     - the weapon type is in the model's name, and the club's body is chosen by its material's kind (Q56);
     - the arrow is chosen by the limbs' maker (Q59);
     - the crossbow holds a fixed plain bolt (Q60);
     - each caster stone is its own model at the setting's `join.stone`.
     Step 14 (`gm3-step14`) builds the item pictures through the figures, so whichever branch merges second may need a
     fix.
  5. The flail swings on the springs. Its film goes to the user for approval (GM3-P9) without holding the batch.
  6. The arrow is 0.82 m long, an internal choice.

  Finding the models by path, with the duplicate entries kept in the packs, was accepted too. On the step's scope
  question the manager ruled GM3-P73: the hero's figure holding the forged weapons (`WornGear` through
  `ItemFigures.Weapon`) and GM3-P70's swap go to step 20; batch 1 leaves `WornGear` and the live views as they are.
- **The families** (`Tools/Models/weapon-parts/`, `Tools/Models/caster-parts/`): the manager's step 9 builders copied from
  his scratch (`claude-work/gm3/step9/`), byte for byte but three lines and the faces that lay in one plane (below):
  - `itemkit.py`'s `FIT`: the anime family's kit, `Tools/Models/anime`, in place of the manager's scratch.
  - `rt.py`'s `MACE_TURN`: fixed at its default 22.5, no longer read from the environment.
  - `cs.py`'s path line: it finds the weapons' kit in `../weapon-parts`.
  Copied unchanged but for those faces: `itemkit.py`, `forge.py`, `specs.py`, `weapons.py`, the makers' `rt.py`,
  `dw.py`, `el.py`, `bb.py`, `ab.py`, `hm.py`, `hf.py`, `ol.py`, `rt_xbow.py`, and `arrows.py`. New files:
  - `flail.py`: `flail_rig.py`'s helpers, without its render or its arguments.
  - `slots.py`: the export with role slots, shared by both families.
  - `table.py`: the weapons' table from the forge's data.
  - Each family's `build.py`.
  Each file's header says what it does.
- **The models and their names** (`Game/Statventure.Game/Figures/PartModelPaths.cs`; the families' tables and these
  names are one rule):
  - `weapon-parts/<type>/<shape>/<maker>/<rarity>`: a shape by each maker that can make it, by the forge's
    `partOptions`: a natural material of the shape's role that the maker works, or the type's only maker. The rarity is
    one of the five steps (O3). The club's body is `…/<rarity>-metal` or `-wood`, by its material's kind (Q56).
  - `weapon-parts/crossbow/bolt`: the plain bolt (Q60), at the heft's `join.bolt`.
  - `weapon-parts/arrow/<maker>`: the arrow, by the bow limbs' maker (Q59). Six makers have an arrow; any other maker's
    bow draws Roundtable's.
  - `caster-parts/<staff|wand>/setting/<maker>/<cut>/<grade>/<rarity>`: a setting for each cut of the stones its maker
    sets, at the stone's grade (lesser, regular, greater: its tier and size). The stone is left out, and its place is
    `join.stone` (the manager's ruling 4).
  - `caster-parts/<staff|wand>/stone/<stone>/<grade>`.
  - `caster-parts/<staff|wand>/handle/<maker>/<rarity>`.
  - `caster-parts/<staff|wand>/inscription/<hand>/<dwarven|round>/<rarity>`: the script in its maker's hand on
    Dwarven's eight-sided handle or on a round one.
  Each part is built as step 9's `weapons.py` builds it for its type, by its maker's builder at its rarity's step. The
  main part sits in the item's frame. Every other part sits in its own frame, joined at the main part's `join.<role>`.
  Two rules are unchanged from step 11: a bow's grip carries `rest` (Q83), and a bow's string is skinned to
  `string.bottom`, `nock` and `string.top` (GM3-P13).

  The models: 2102 weapon parts and 1112 caster parts, 473 MB of `.glb`. The packs keep 308 entries whose bytes another
  entry also has: 248 weapon parts and 60 caster parts, such as an axe's and a mace's butt caps, the strings, and
  Outlaw's parts across rarities. Finding models by path and keeping these duplicates was accepted on 2026-12-13 (the
  report counted 255 at the time).
- **Faces in one plane** (the manager's art call of 2026-12-13, with Q157's stop: a fault, not a change of the approved
  look): where a face laid over another lay in the other's plane, which of the two shows was the renderer's choice, and
  Blender's and the engine's differed (the Hearthforge dagger's copper sheath ends showed steel in the engine: 19 pixels
  of each dagger on its sheet). Such a face now stands `PROUD` (0.2 mm, `forge.py`) out of the other, along its normal.
  The models were searched for faces of two materials facing the same way in one plane (to 0.05 mm) and overlapping, and
  each such overlap tested for being seen (not inside another piece); the scripts are in the step's scratch
  (`claude-work/gm3/step18/coplanar/`). Fixed, 205 models:
  - Hearthforge's crossguards (dagger, longsword, greatsword, zweihander, rapier; uncommon to legendary): each horn's
    copper sheath ends `PROUD` beyond the horn's end face (`hf.py`, overlaps of 10–18 mm);
  - Boreal Bolt's bow limbs (all five bows, uncommon to legendary): the cord bound over a knee plate stands `PROUD` out
    of the plate's face where it lay closer than that (`bb.py`; the longbow's in its plane, 1.8 mm);
  - the inscriptions (every hand, surface and rarity) and the Abyss settings' fissures (legendary): the ink's or the
    light's stroke ends `PROUD` beyond its groove's ends (`forge.proud_ends`; overlaps up to 0.4 mm);
  - Boreal Bolt's arrowhead: the ground edges' rim `PROUD` out of the head's (0.4 mm);
  - Outlaw's trophy (legendary, every part that hangs one): the charm's light `PROUD` out of the feather's back face
    where it lay closer than that (0.2 mm);
  - Dwarven's crossguards (epic and legendary dagger and rapier): the niello's bevels `PROUD` out of the block's where
    they lay closer than that (0.2 mm).
  Left as they are: faces in one plane inside another piece, never seen (Hearthforge's sword grips' ends in their
  collars and pommels; the crossbows' hefts and mechanisms; Hellmade's staff settings; an arrowhead's gem seat), and
  two slivers of a stroke's side in its groove's (0.03 mm in the Elven hand on round staffs, epic and legendary;
  0.12 mm in the Institute of Magic's hand on round wands), which aren't laid faces but strokes whose sides meet by
  chance.
- **The slots** (`slots.py`): each material a builder asks for becomes the slot its name stands for. The slots:
  - step 9's roles, `ItemPalettes.Roles`;
  - `metal`, `metal.edge` and `hold`: the roles step 9 resolved by the part's material when it built the part. The
    palette resolves them by the game's material;
  - `body.plain`: a blade's flats;
  - a caster's slots: `stone.table`, `stone.a`, `stone.b`, `stone.c`, `stone.dome`, `stone.fleck`, `ink`, `groove`,
    `rune.faint`, `rose.glow`, `living-wood`.
  Each slot's own colour is the sample material's lit tone. Slots are unhatched (GM3-P16) and double-sided. A part's
  pieces are joined into one mesh, with its join points and nodes as empties under it. The flail's head carries its
  chain's spring bones (Q18, `flail.py`): joints where the links meet, each piece skinned whole to its nearest bone,
  and the ball on the last bone. The arrow is 0.82 m long for every bow (the manager's ruling 6): the keyed man's full
  draw (his string hand 732–738 mm behind the grip, step 22's measure) plus the 85 mm step 9's `hands.py` gave it past
  the rest.
- **The tool** (`Tools/Scripts/make-parts.sh build | check | glb <folder> [family [path prefix ...]]`): builds the
  families in the pinned Blender 5.2.0, headless, with 8 threads, and packs a pack per family (the user's Q138):
  `Assets/Packs/models-weapons.pak` (69,958,179 bytes, 2102 entries) and `models-casters.pak` (51,557,972 bytes, 1112
  entries). Only the packs are committed (Q139). The `.glb` files are made in a scratch folder of the run's own and
  removed after.
  - `check` builds both families afresh and proves each pack the same bytes. Two builds made the same `.glb` files.
  - A full build takes 34–37 s and 20–22 s of Blender, then about 80 s of packing: 2 min 9 s to 2 min 46 s in all.
  - `glb` keeps the files, for the references' Blender side.
  - `make-models-pack.sh` leaves the two packs alone, and `models.pak` is unchanged.
  - `HumanoidPackTests` covers only the humanoid packs (`TestPaths.HumanoidPacks`): the family packs keep their
    duplicates.
  - The game's packages list both packs (`Tools/Packaging/listings/stat-fick-*.txt`).
- **The game's side** (`ItemFigures.cs`, `ItemPalettes.cs`; step 11's hook changed as the manager approved, ruling 4):
  - `ItemModels(Parts, Glyph)` finds a part's model by its name in the families. `ItemModels.Game` is the families'
    models at `models/<name>`, with no glyphs yet.
  - The weapon type is in the model's name, with the club's material's kind (Q56).
  - The arrow is chosen by the limbs' maker (Q59). The crossbow has its fixed plain bolt, Roundtable's oak and iron
    (Q60).
  - A staff or wand is `ItemFigures.Caster`: the setting on the socket in its maker's palette over iron, and each part
    at the setting's joins (the manager's ruling 4):
    - the stone at `join.stone`, in its own colours and glowing by its tier;
    - the handle at `join.caster-handle`;
    - the inscription at `join.inscription`, its ink glowing and cut into the handle's material.
  - The palettes (`ItemPalettes.CasterSlots`, `Setting`, `Stone`, `Handle`, `Inscription`) follow step 9's caster rule,
    which the manager approved (ruling 2).
  - A rune without a glyph or a slot is left out of the figure. This is an internal choice, recorded on the manager's
    ruling 3. The glyphs and their slots come with step 19.
- **The tones** (the data; the manager's rulings 1 and 2): every material, maker, stone and ink the families draw has
  its tones (`tools/inject_tones.py` in the step's scratch wrote them, and the converter keeps them, GM3-P68).
  - Step 9's own tones are kept as he made them.
  - The 15 materials step 9 never drew were approved on 2026-12-13 as the manager's art decision. Each one comes from
    an old-game colour (`forge-art.js`): wool (line 20), linen (25), steel thread (26), golden thread (32), magithread
    (40), elvenleaf string (54), woven mana (33), voidthread (48), woven starlight (47), gold-vulcan thread (53),
    dragonvein (41), scrap metal (29), abyssal iron (51), gold-manyullin alloy (50), exium (57).
  - The method for those 15:
    - a thread is fitted from step 9's woods onto the old woods;
    - a metal is the nearest step 9 metal moved by the old game's difference between the two;
    - exium is the same as mythilium, as line 55 of the old game has it.
  - `forge.stone` v2 and `forge.ink` v2 carry tones, as `forge.material` v2 does (the manager's ruling 2). The ink's
    glow is the old ink colour.
  - **The user's Q148 (2026-12-13), "They glow":** the six magic strings glow in their old glow colour at 0.8, as their
    old colours did: magithread `#8fd0ff`, woven mana `#7fc0ff`, voidthread `#a07aff`, woven starlight `#fff4c8`,
    gold-vulcan thread `#ffb050`, dragonvein `#ff6a4a`. This adds a line to the palette rule: a thread's body glows
    when its material has a glow (`ItemPalettes.Part`). The strength is 0.8, the "+ glow" column of the swatch sheet;
    it broke no rule.
- **The flail's chain** (Q18; the manager's ruling 5): a spring preset per maker,
  `Assets/Data/data/springs/flail-chain-<maker>.json` for the seven makers that make the head. Each preset has
  stiffness 0.1, gravity 1 downward and drag 0.2, with the hit radius the maker's ball's (0.038–0.050 m). The chain's
  colliders are the chest, waist, hips, thighs, shins and the ground. The film of it swinging (GM3-P9) is three heroes
  playing idle, advance, three swings and idle, in scratch (`claude-work/gm3/step18/flail-film/`). The user approved it
  as filmed on 2026-12-13 (Q156).
- **Held to Blender alone** (`Tests/Statventure.Game.Tests/Figures/PartReferenceTests.cs`): every model of both packs is
  on one of 235 sheets of `Reference/part-scenes.json`, 65 MP and 4488 models in all.
  - The scene file is written on demand (`STATVENTURE_PART_SCENES=write`). It is 7.8 MB, so it is git-ignored, and its
    hash `part-scenes.sha256` is committed and checked.
  - The sheets:
    - each weapon type's parts by each maker at its five rarities, assembled as the figures assemble them, in each
      part's first material for its maker at that rarity (the club by kind);
    - the arrows;
    - for each caster type: the settings with their stones (a sheet per maker and grade: rows the cuts, columns the
      rarities); the stones (4 rows of 3 stones × 3 grades); the inscriptions on their handles (a sheet per hand and
      surface); the handles alone (a sheet per maker).
  - Each item lies 3° off the sheet's axes, so no edge runs along a pixel row. Orthographic, the long side 640 px.
  - `make-blender-references.sh` builds the `.glb` files into its own scratch (`make-parts.sh glb`) and renders the
    sheets into `Golden/r3d-part-*.png` and `-ink.png` (470 files, 35 MB, as small for their pixels as the earlier
    sheets'; covered by Q139, whose question named 35 MB of reference pictures: the manager, 2026-12-13).
  - The engine draws each sheet with `Model.Draw`. The shading is compared by `Render3DReferenceTests.Compare`, not
    `CompareShadowed`, an internal choice: on lying parts the own shadows are almost nothing (4 pixels of the longsword
    sheet change with them), and `CompareShadowed`'s left-over ratio then divides by almost nothing (67–140 %). The ink
    is compared by `CompareInk`.
  - The limits: `ReferenceLimits.Part`, the user's Q157 ("Questions from the steps"): M6's with seven widened to the
    worst of the GPU and lavapipe plus about a tenth. What parts the engine from Blender on the sheets: glyphs and
    filigree finer than a pixel, smoothed differently by the engine's MSAA and Blender's filter (the edges, the unlike
    ink), and the engine's lines where a part's pieces pass through each other, where Freestyle draws none (the extra
    lines, the total ink, the coverage).
- **Held to Blender worn** (`Tests/Statventure.Game.Tests/Figures/ForgedAssemblyTests.cs`): ten forged items as the
  forge builds them (`ForgeRules.BuildItem`, level 60) and the game's figures assemble and colour them, in the hands of
  GM2's slender hobbit (0.773) and strong Goliath (1.162). They are posed by the family's clips, as step 9's hero
  renders were:
  - a Roundtable longsword at idle;
  - an Elven longsword in a swing;
  - a Dwarven greataxe held two-handed;
  - a Hellmade mace in a swing;
  - an Abyss dagger in a stab;
  - a Hearthforge flail at idle;
  - a staff and a wand held;
  - a Boreal Bolt crossbow held;
  - an Elven longbow at idle in the left hand, with the glowing magithread string.

  How the list is made and checked:
  - The list `Reference/forged-looks.json` (`STATVENTURE_FORGED_LOOKS=write`) is AssemblyTests' form with composite
    items: each model with its tones, each part with its join, the part it joins, its aim, and whether it is drawn only
    while followed.
  - `assemble.py` and `render.py`'s `figure_models` place the parts on Blender's side, from the race's record (its
    size in the hand) and each join at rest. A part drawn only while followed (the arrow) is left out at rest.
  - A scene may give its framing's margin. The forged scenes use 0.25, which keeps a raised axe in the picture (the
    mace's swing 0.35, the staff's jewel 0.5); the figure mode's default is 0.06.
  - The swings and the stab are taken on a clip's key (10/60 s, 17/60 s, 5/60 s), an internal choice: between keys the
    engine turns a joint by a spherical blend and Blender's import blends the quaternion's numbers, 0.04 mm apart at the
    Goliath's grip, past the place check's micrometre.
  - `make-blender-references.sh` lays the families' build beside `Assets/Models`' humanoid models. It writes
    `Reference/forged-scenes.json` with its model folder named `parts` (the build is the run's own) and renders
    `Golden/r3d-forged-*.png`.
  - The test checks each figure against that assembly: the same files, the camera, and each model's place within a
    micrometre. It then compares the shading and the ink under the detailed figures' limits
    (`ReferenceLimits.DetailedFigure`), which all ten pass on both drivers: no new limits.
- **The editor over the two packs** (by step 5's precedent, the manager's leave of 2026-12-14): the editor's file
  browser lists them (`BrowserTests`), its tree has two more folders, `models/caster-parts` and `models/weapon-parts`
  (`EntryListTests`; the fixture `list-marks` 960 px tall so the whole tree shows), its library one more kind
  (`forge.stone.tones`, `GameTesting.LibraryKinds`), and the eight fixtures that show the tree (`import-again`,
  `import-path`, `import-replace`, `list-marks`, `preview-cutscene`, `preview-model`, `saving-mod-info`,
  `saving-save-as`) were captured again in Chromium at 1 and 1.65 (16 goldens; `Reference/editor-fixtures.json` as the
  tests write it). No limit changed. A cutscene role's selects leave the part models out (the manager's ruling,
  2026-12-14: part models are not offered as a cutscene role's model; `Docs/Editor.md`, P34).
- **Checked by breaking:** 76 breaks (`mutate.py` and the Blender-side runners in `claude-work/gm3/step18/mut/`: the
  game's names, palettes, tones and records, the builders' faces and slots, the limits, the worn figures, the editor's
  filter), 64 caught at first. Seven stood for want of a test and were caught once tests closed them (the bow's arrow
  by its limbs' maker, the arrow's wood, a setting's and a handle's palette by rarity, the ink's glow strength, the
  stone's tones' field number, the editor's filter matching a family's name anywhere in a path); three glow strengths
  the worn figures are too small to show are caught by the palette tests; one can't differ (a record's cut by default:
  every record writes its cut); one was code that couldn't differ (the clips select's part filter: no part has clips),
  taken out.

### Step 18: the families in the repo, batch 2a: step 13's heavy armour and shields (2026-12-14, branch `gm3-step18b`)

S8; GM3-P23; the user's Q190–Q196 and Q210 ("Questions from the steps"); step 13's approvals Q68, Q69, Q77, Q85, Q114,
Q122 and Q161; the manager's decisions of 2026-12-14 (below). Batch 2a is step 13's approved heavy armour (full plate,
splint mail, chainmail, each the whole outfit with its helmet: Q65, Q66) by the six makers of heavy armour (Roundtable,
Dwarven, the Church of Talos, Abyss, Hearthforge, Hellmade), the shields of the five makers step 13 made them for
(Outlaw's are later art), and the six mannequins packed. The light armour (approved for all seven makers: Q168, Q171,
Q185, Q189, Q197, Q198, Q209) goes into the repo with batch 2b and the clothing (Q199–Q208, being made) with a later
one; nothing of step 13's light frame (`light13.py`, `*lt13.py`) is here.
**Since the remakes** (the section after this one) the heavy armour here is the remade one, so this section's builders,
packs' sizes, sharing, record version and limits are the state of 2026-12-14; its shields, tones, mannequins and
palettes stand.
- **The decisions (2026-12-14)**, on the batch's stop report (the armour as built, about 1 GB of packs):
  1. **Q190, the user: shared pieces in git, the materials unchanged.** An armour on a body is a list of piece models,
     each stored once per maker and body where its geometry and materials repeat; the packs stay in git, each file under
     50 MB (the manager's rule: GitHub's recommended largest file). The manager's conditions: the real totals measured
     and a stop above about 450 MB (they came to 410.2 MB, below), no test tolerance or limit changed, and GM2-P46's
     smaller record (option 3) not part of this step.
  2. **Q191, the user: step 13's tones for the ten cloths, everywhere** ("The tones" below); **Q192: a magic thread worn
     is unlit**, only a string glows.
  3. **The cloth follows the approved weight rules** (the manager's choice): the tabard, the capes, Hellmade's skirt and
     Hearthforge's surcoat are skinned by step 13's weight rules (`weights.py`), as approved; their cloth chains come
     when armour is first worn on a moving figure.
  4. **The chainmail's seat fix goes to all five makers that share `rt13.chainmail`** (the manager's): Roundtable's mail
     skirt built with `seat=True` and the chausses `CHAUSSES_OVER` (4.5 mm, the module's default) over the shorts, in
     `rt13.chainmail`, which Dwarven's, the Church of Talos's, Abyss's, Hearthforge's and Hellmade's chainmail are built
     on. The manager measured Roundtable's chainmail unchanged (the strong man's 4.5, 8.5 and 8.4 mm) and the seat clean
     from behind, and told the user.
  5. **The gem fix** (the manager's, in step 13's scripts before packing): Hellmade's crown settings' rubies (`hm13.py`)
     and its cape clasps' rubies (`hmroyal13.py`) built as gems; the batch's copies are the fixed files (the scratch
     keeps the old ones as `*.pre-gemfix`). Every Hellmade garment's pieces were built from the fixed files; nothing was
     packed before the fix.
  6. **Q193, the user: the fit woman's `bust` preset in the game's data at step 5's variant B** (on the batch's second
     report): the packed female mannequins carry step 5's bust chains, whose preset only step 5's scratch had, so the
     editor reported each as a missing reference; `Assets/Data/data/springs/bust.json` (stiffness 3.0, gravity 0.1, drag
     0.2, no hit radius, a 7° cone) stays at B, as the tails' presets do, until the user picks a variant per kind; the
     long hair's, the skirt's and the cape's stay scratch (`AnimeModelTests.TheMannequinsChainsSwingByTheGamesPresets`).
  7. **The mannequins offered as figures** (the manager's choice, the editor's design: M11's exception): a cutscene
     role's model select offers the six as it offers the humanoid bodies (`CutscenePreviewTests`).
  8. **Q194 and Q195, the user: the editor lists the game's own packs unread at an open** (on the batch's third and
     fourth reports): each open read every entry of every game pack, decompressed and hashed, and the editor's tests ran
     out of memory with four of the twelve garments packs. Q194 listed the files unread, its premise wrong (the models
     are records: still 22.4 s and 23.0 GB allocated an open with ten of the packs); Q195 lists every game record by its
     kind and version from its first bytes, read in full only when used (shown, previewed, copied into the mod, or
     needed by a check), a damaged one failing then (`Docs/Editor.md`, Q194, Q195). Two engine additions for it, the
     manager's call: `PackFile.ReadStart` and `RecordSerializer.RootType` (`Docs/Assets.md`).
  9. **Q196, the user: the mod check's game side shipped** (on the batch's fourth report): a start with a mod that loads
     read and checked every game record, 4.7 s with the forged items' packs, 8.1 s with four of the armour's packs,
     about 16 s projected with twelve; the build now writes each game record's results and what it asked into `data.pak`
     (`make-data-pack.sh`), a start and the editor's checks reading only what a mod touches, with the full check's
     answers, and falling back to the full check when it is missing or stale (`Docs/Assets.md`, "The mod check's game
     side, shipped").
  10. **The sheets a sample** (the manager's choice, the tests' scope): "Held to Blender" below.
  11. Approved internal choices: the makers' design colours keyed by their code (`dw.gold` is Dwarven's gold on every
     maker's shield); the shields built per kind of face; one garment per armour and body, with its helmet;
     `models-mannequins.pak`; the game's side as below.
- **The families** (`Tools/Models/garments/`, `Tools/Models/shields/`; each file's header says what it does): the
  manager's step 13 builders copied from his scratch (`claude-work/gm3/step13/`, read-only to the step: the snapshot in
  `claude-work/gm3/step18/b2/src13/` with its hashes, `src13.sha256`) unchanged: `arm13.py`, `fitkit.py`, `marks13.py`,
  `rt13.py` (with the seat fix), `dw13.py`, `ct13.py`, `ab13.py`, `hf13.py`, `hm13.py`, `hmroyal13.py` (with the gem
  fix), and the shields' `sh13.py`, `dwsh13.py`, `ctsh13.py`, `hfsh13.py`, `hmsh13.py`. New files:
  - `weights.py`: step 13's `wear.py`'s weight rules and body copies, copied unchanged (its clips, measures and renders
    are the scratch's own);
  - `wear_slots.py`: what a piece's materials become (below), shared by both families;
  - each family's `build.py`.
- **The garments** (`garments/build.py`): each heavy armour type by each maker at each rarity step on each of the six
  fit bodies, 540 garments. Each is built as step 13's `wear.py` builds it: the fit body built first, the family's
  modules imported anew (they set each other's globals when imported), the maker's `outfit(kind, tier)`, each piece
  weighted by its rule, the body's own pieces removed. Each piece is exported alone with the body's skeleton; the rig's
  spring properties (the body's colliders and chains) are taken off the pieces, the engine takes them from the body. A
  maker's pieces on a body whose bytes are the same are one model (Q190), named after the piece and the garment that
  uses it first:
  - `garments/<maker>/<body>/pieces/<piece>/<type>-<rarity>[-n]`: a piece, skinned to the body's skeleton at its rest;
  - `garments/<maker>/<body>/<type>/<rarity>`: the garment, a `forge.garment` record
    (`Game/Statventure.Game.Data/Forge/ForgeGarment.cs`): its pieces' models in step 13's order, at least one, none
    twice. `make-parts.sh` builds the family a Blender run per maker and body (`build.py --units` lists them), each in a
    Blender of its own, two to ten minutes each (Church of Talos's and Hellmade's the slow ones; about three hours in
    all on the PC). Two builds made the same bytes: the full build's pieces against garments built each in a fresh
    Blender first (four: the Dwarven chainmail at legendary on the strong woman, the Church of Talos's full plate at
    epic on the slender man, Abyss's splint mail at rare on the slender woman, Hearthforge's full plate at legendary on
    the average man).
- **The shields** (`shields/build.py`): each shield type by each maker at each rarity step with a wooden and a metal
  face, 150 models, `shields/<type>/<maker>/<rarity>-<wood|metal>`: the pieces joined into one mesh in the shield
  socket's frame (as GM2's stand-in shield, on `socket.shield.L` as step 13 laid it). Step 13's sheets had wood at the
  first two steps and metal from rare; the game's shield takes its face's kind from its face's material.
- **The slots** (`wear_slots.py`): a step 13 material keyed by an item part becomes `<part>/<role>` (the part one of
  `plates`, `lining`, `fittings` or `face`, `rim`, `grip`; the role one of step 9's, `ItemPalettes.Roles`); a maker's
  design colour, step 13's fixed `<code>.<name>` (`rt.tabard`, `dw.gold`, `hm.cape`, …), stays a slot of that name. A
  slot's own colour in the `.glb` is the same at every rarity (a part's role for its first-rung sample, a design
  colour's own lit tone), so a piece that repeats is the same bytes. Every slot is unhatched and double-sided.
- **The packs** (`make-parts.sh`, the user's Q138 and Q190): `models-shields.pak` and a garments pack per maker and sex,
  `models-garments-<maker>-<female|male>.pak` (each maker's three bodies of a sex), so no file is past 50 MB; only the
  packs are committed (Q139). `make-parts.sh pack [--check] <folder> [family ...]` packs what `glb` built, apart from
  Blender (its dotnet outside any lock a caller holds for Blender). The mannequins, the anime family's six fit bodies,
  are `models-mannequins.pak` (`make-models-pack.sh`: `models/anime/mannequins/…`; the fit woman's long hair,
  `anime/parts`, stays out); `models.pak` and the race packs came out the same bytes. The new packs (MB = 10^6 bytes):

  | Maker | Female | Male | Both |
  |---|---|---|---|
  | Roundtable | 21.4 | 21.1 | 42.5 |
  | Dwarven | 39.0 | 38.6 | 77.6 |
  | Abyss | 35.3 | 34.8 | 70.1 |
  | Hellmade | 39.7 | 39.4 | 79.1 |
  | Hearthforge | 26.3 | 26.0 | 52.2 |
  | Church of Talos | 35.2 | 34.5 | 69.6 |
  | **The garments** | | | **391.1** |

  `models-shields.pak` 14.3 MB, `models-mannequins.pak` 4.8 MB: 410.2 MB in all, against about 1 GB before Q190.
- **GM2-P46's record measured again** (GM3-P23), with GM2's encodings (`claude-work/gm2/races-repo/tools/variants.py`,
  copied, its indices past 65,535 kept as 32 bits: some dense pieces have more vertices) over one unit of each maker
  (the sample's first body: 856 pieces, 338.0 MB of records, 65.0 MB stored, a sixth of the garments), each at the
  pack's Brotli: the meshes' arrays as the record stores them 62.0 MB; 16-bit indices and 8-bit joints 101 % (Brotli
  takes their zeros already); the float arrays as byte planes and the indices as deltas, lossless, 84 %; 16-bit
  positions, normals and weights 80 %, as byte planes 66 %. Over the garments' 391.1 MB that is about 60 MB less
  lossless and about 125 MB less quantised; the skeleton each piece carries is about 3.6 KB stored. Still not now (Q190;
  `claude-work/gm3/step18/ b2/p46/`).
- **The game's side** (`ItemFigures.cs`, `ItemPalettes.cs`, `PartModelPaths.cs`):
  - `ItemFigures.Armour(tables, item, body, models)`: an armour's pieces on a fit body, each piece's model with one
    palette, `ItemPalettes.Worn`: each part's `<part>/<role>` slots from its own material and maker at the item's rarity
    (step 9's rule, `Part`, with a thread's glow off: Q192), and every maker's design colours from its tones. A
    template, an unknown part, material or maker, or a garment the families haven't is refused with what is missing.
  - `ItemFigures.Shield(tables, item, socket, models)`: the shield's model by its type, maker, rarity and its face's
    material's kind, in the same palette.
  - `ItemModels.Of(data)`: the families' models and garments as the game's data has them (a garment's pieces read from
    its record). `PartModelPaths.Garment` and `Shield` name them.
  - The hero's figure wearing the armour and the swap of worn items are step 20's (GM3-P73); the armour figures are
    not yet in `WornGear`.
- **The tones** (Q191, Q192; the data): the ten fabrics' body tones are step 13's (`arm13.CLOTHS`), their glows kept:
  linen `#ece3cc`/`#b6aa8e`, wool `#c9bfad`/`#8f8573`, steel thread `#d9dde1`/`#9aa0a8`, golden thread
  `#f2cf66`/`#b08a30`, magithread `#8ec4ff`/`#3f78c0`, woven mana `#7cbcff`/`#3a72c0`, voidthread `#9a70e8`/`#52309a`,
  woven starlight `#fff6cc`/`#d8c78a`, gold-vulcan thread `#f6b456`/`#b06a24`, dragonvein `#cc4a3c`/`#7a1c16`. The
  leathers, silk and velvet, which had none, take step 13's: silk `#d0606e`/`#8a2a38`, velvet `#7a4a8a`/`#46225a`,
  rawhide `#c29e72`/`#86663f`, boiled leather `#82563a`/`#4f3020`, scalehide `#6a9686`/`#34584a`, wolfhide
  `#958b82`/`#5c534c`, wyvern hide `#869668`/`#4a5634`, shadowhide `#4a4456`/`#25212c`, drakehide `#b0533a`/`#6a2818`,
  hellhide `#74302a`/`#3a1414`, dragonhide `#c65238`/`#7a2418`. The makers' design colours are step 13's materials'
  tones (`<code>.<name>` in each maker's tones, `ForgeToneRoles.Design`; the maker's check takes them): Roundtable's
  tabard, belt, field and table; Dwarven's gold (with its shine), horn, hex, mountain and anvil; the Church's cape,
  thread and navy cloth; Hearthforge's surcoat and core; Hellmade's skirt, skirt fold, cape, cape lining, black cape and
  its lining, and field. What the cloths' new tones changed: the 48 bow and crossbow sheets of the parts
  (`Golden/r3d-part-<bow>-<maker>`, the shading only, their inks the same bytes; `part-scenes.sha256`), the forged
  crossbow and longbow (`forged-looks.json`, `forged-scenes.json`, `Golden/r3d-forged-goliath-crossbow`,
  `r3d-forged-hobbit-longbow`), `ItemFigureTests`' magic string; rendered again with the pinned 5.2.0, no limit changed.
  They pass their unchanged limits on both drivers (`PartReferenceTests`, `ForgedAssemblyTests`).
- **Held to Blender** (`GarmentReferenceTests`): a sample of the garments and every shield (the manager's choice of
  2026-12-14, the tests' scope, on the batch's trial). A sheet per heavy armour type and maker on one body, 18 sheets,
  each the five rarity steps from the front at three-quarters and from behind (figures about 480 px tall, 1600 px
  sheets), worn by the body's mannequin in its tone; and the 15 shield sheets (each type by each maker, the five steps
  with a wooden face and with a metal one, 640 px). The bodies rotate (`BodyOf`: the `(maker + 2 × type) mod 6`-th of
  the bodies, the makers and types in their records' order), so each type is worn by all six bodies, each maker's three
  by three bodies of both sexes, each body on three sheets:

  | Maker | Full plate | Splint mail | Chainmail |
  |---|---|---|---|
  | Roundtable | woman, average | woman, strong | man, slender |
  | Dwarven | woman, slender | man, average | man, strong |
  | Abyss | woman, strong | man, slender | woman, average |
  | Hellmade | man, average | man, strong | woman, slender |
  | Hearthforge | man, slender | woman, average | woman, strong |
  | Church of Talos | man, strong | woman, slender | man, average |

  The pieces made on the other bodies are not compared with Blender: every garment's structure is `GarmentFamilyTests`'
  and every pack's bytes `make-parts.sh check`'s. (Not chosen, as the trial measured them: every garment on its body,
  108 sheets, about 5 hours of Blender, 0.8–1.1 MB of goldens a sheet, about 100 MB again at each rebuild of the armour,
  and about 10 minutes more a full run on the GPU and 23 on lavapipe; or the 108 at half the size, about 25–30 MB, the
  rivets and trims under a pixel.) The sample: 66 goldens, 20.5 MB (the garments' 16.7 MB, the shields' 3.8 MB), about
  85 minutes of Blender (`make-blender-references.sh --parts`, in batches that let the Blender lock go between them);
  `GarmentReferenceTests` run alone take 1 min 14 s on the GPU and 3 min 30 s on lavapipe.
- **The limits** (the user's Q210, "Questions from the steps"): the garment sheets under `ReferenceLimits.Garment`, M6's
  with three widened (inside pixels one in 17,500, edge pixels one in 540, the edges' mean 4.8), the shield sheets under
  `ReferenceLimits.Shield`, M6's with five widened (one in 90,000, one in 320, 5.2, unlike ink 4.7 %, extra lines 3.8
  %), each the worst of both drivers plus about a tenth; measured with a test kept out of the repo (every sheet under no
  limits, the edges' mean bisected to three places; `claude-work/gm3/step18/b2/measure/`). Each new limit fails just
  under its measured worst (mutations).
- **Worn**: `ForgedAssemblyTests` holds two shields too, a Dwarven kite with a wooden face on the hobbit and a Hellmade
  tower of Vulcan alloy on the Goliath (`Golden/r3d-forged-hobbit-kite-shield`, `r3d-forged-goliath-tower-shield`).
- **Tested** (`GarmentFamilyTests`, `WornFigureTests`): every heavy armour and shield the forge makes has its models and
  the packs hold nothing else; every piece is skinned to its body's bones at the body's rest, with no chain or collider
  of its own; every slot is one the palettes fill, unhatched and double-sided; every design colour a model has is its
  maker's tone, and every maker's design colour is on a model but Hellmade's two cape linings (`hm.cape-in`,
  `hm.cape-black-in`: step 13's `hmroyal13.py` defines them and no piece draws them, both sides of its capes in the
  outside's colour as approved; kept in the maker's tones as the source has them, the manager's word of 2026-12-14); no
  new pack file is past 50 MB; the figures and their refusals; a garment's pieces looked up as the mod check looks them
  up (`ModCheck.KindLookup`: the data alone gives a check no reference lookup; the manager's, 2026-12-14).
- **The editor over the new packs** (by batch 1's precedent): the file browser lists the twelve garments packs,
  `models-mannequins.pak` and `models-shields.pak` (`BrowserTests`); the tree has four more folders, `models/anime`,
  `models/garments`, `models/shields` and `data/mods` (Q196's record) (`EntryListTests`, the 300 rooms' list 331 rows;
  the fixture `list-marks` 1040 px tall so the whole tree shows, where Chromium's focus would scroll an overflowing tree
  and the engine's doesn't; the manager's, 2026-12-14); its library one more kind (`forge.garment`,
  `GameTesting.LibraryKinds`, its layout and fixture recorded); New offers every kind but the engine's
  `mod.game-results`, its first kind marked not a pack kind (Q196; `SessionEntriesTests`); a cutscene role's selects
  leave the armour's pieces and the shields out with the other parts (`CutscenePreview.PartFolders`; 8,500 models; a
  garment's record is no model) and offer the six mannequins as figures (the manager's choice); and an open lists the
  game's packs unread, each record read when used (Q195: listing the 28 packs, 11,433 entries, takes about 0.5 s and 60
  MB, where reading them took 22.4 s and 23.0 GB with ten garments packs). The fixtures that show the tree were captured
  again in Chromium at 1 and 1.65 (twelve: `checks-problems`, `import-again`, `import-path`, `import-replace`,
  `list-marks`, `list-unreadable`, `preview-cutscene`, `preview-effect`, `preview-model`, `references-list`,
  `saving-mod-info`, `saving-save-as`; their markup changed only in the tree's rows and its spacer's height; the 59
  screen tests pass). The game's start with a mod: the mod check read every game record (GM1 step 6b's game side), 4679
  ms in the mod check without the armour's packs and 8096 ms with four of them (a valid one-record mod, medians of five
  starts, Release, GM1 step 6b's way; `claude-work/gm3/step18/b2/starttime/`; a first measure with GM1's "small" mod was
  void: that mod is left out at its entry read since GM2 step 1 removed its kind, `stand-in.item`); over the batch's 28
  packs (nine starts each, medians) 11,987 ms in the mod check and 14,983 ms in all with the full check (the record left
  out of `data.pak`), and with the game's side shipped (Q196) 323 ms and 3,490 ms; both loaded the mod. No limit
  changed.
- **Checked by breaking:** 122 breaks (`mutate.py` and the Blender-side runner in `claude-work/gm3/step18/b2/mut/`: the
  game's palettes, names, figures and records, the garments' and shields' builders, the editor's open and its uses
  (Q195), the shipped game side (Q196) and its place in `Assets/Data` and New, the new limits each just under its
  measured worst (Q210), the bust preset), 112 caught at first. The ten others: four stood for want of a test and were
  caught once tests closed them (a record version below 1, `ReadStart`'s stream ending early, a record that doesn't read
  left out of the shipped side, a union's kind) and four once tests named what they broke (a palette role's target read
  first, an armour part the tables haven't, a metal shield face in the rim's slots, the garments' edges' mean, whose
  first filter matched no test: xUnit cuts a display name's argument at 50 characters); one was taken as the better rule
  (a record whose start doesn't read is read in full, so it gets the mod check's own words); one didn't build as written
  (a design band of null) and was caught as 0. The two new breaks of the fixes were caught.

### Step 18: the families in the repo, batches 2b and 2c and the remakes (2026-12-16 to 25, branch `gm3-step18e`)

S8; GM3-P23; the user's Q236, Q276, Q277, Q320, Q321, Q330, Q339–Q343 and Q383 ("Questions from the steps", from step
18's batches 2b and 2c). One commit for what were three batches: 2b (step 13's light armour), 2c (its clothing) and the
remakes (Q278–Q338), which came in while 2b waited, so the light armour as first approved never reached the repo and
batch 2a's heavy packs are replaced. In it now: the heavy armour of six makers and the light armour of seven, all
remade; the clothing of seven; Outlaw's three shields, the last of the six makers'; 3,690 garments in all on the six fit
bodies.
- **The builders** (`Tools/Models/garments/`): the manager's step 13 modules, copied from his scratch by a snapshot with
  its hashes (`claude-work/gm3/step18/b2c/src-remakes`, `src-q343`, `src13`, `src13b`) and changed only where the header
  or a comment says "(GM3 step 18 ...)": his environment switches are constants at their approved values, and Outlaw's
  random patterns are drawn with `crc32` in place of Python's `hash()`, which changes from run to run (so every approved
  picture already had another draw: the style is what was approved). A maker's module by category (`outfits.py`,
  `MODULES`):

  | Maker | Heavy | Light | Clothing |
  |---|---|---|---|
  | Roundtable | `rtc13` | | |
  | Dwarven | `dwr13` | | |
  | Church of Talos | `ctr13` | | `ctcl13` |
  | Abyss | `abr13` | `abltr13` | |
  | Hearthforge | `hf13` | `hflt13` | |
  | Hellmade | `hmr13` | `hmltr13` | `hmcl13` |
  | Elven | | `eltr13` | `eltcl13` |
  | Boreal Bolt | | `bbltr13` | `bbcl13` |
  | Outlaw | | `oultr13` | `oucl13` |
  | Vampiric | | `vpltr13` | `vpcl13` |
  | Institute of Magic | | | `imcl13` |

  The first forms (`rt13`, `dw13`, `ct13`, `ab13`, `hm13`, `hmroyal13`, `ablt13`, `bblt13`, `elt13`, `hmlt13`, `oult13`,
  `vlt13`) stay: the remakes and the clothing build on them, so changing one changes others' garments. Shared: `light13`
  and `cloth13` (the frames), `strap13` (Q333), `skirtrule13` (Q334), `tucked13` (Q343). `same_look.py` (scratch) held
  each port to step 13's own build: points, faces, normals, weights, materials and hidden pieces equal, but for the
  weights of the pieces Q236 moves and Outlaw's draws.
- **The weight rules** (`weights.py`, step 13's `wear.py`'s): beside batch 2a's the clothing's `robe`, `mantle`, `cowl`
  and the seats (a small thing on a cloth rides as one with it), the Vampiric women's `mermaid`, `mermaid-coat`,
  `peplum` and `furcoat`, and the remakes' `train` (a cape to the ground: Hellmade's). Q236's pieces hang by `robe`. The
  capes and skirts still wait for their cloth chains (batch 2a's third decision).
- **Shapes shared by all makers** (Q276; `share.py`, plain Python, run by `make-parts.sh share`): a shape that repeats
  on a body is stored once, whoever wears it, named after the first garment that does in the family's order (heavy,
  light, clothing; the makers, types and rarities in their records' order), so a maker added later moves nobody's. The
  3,690 garments' 16,542 pieces are 11,260 models.
- **The record** `forge.garment` 3 (`ForgeGarment.cs`; versions 1 and 2 read through their upgrades): `pieces`, each a
  `forge.garment.piece` (`model`; `slots`, which of the garment's own colours a shared model's slots take), since
  version 2 (Q276); and `hides`, the body's pieces the garment takes the place of, since version 3 (the manager's,
  2026-12-17). The mannequins keep `top` and `shorts` as nodes of their own for it; `ItemFigures`, the item pictures
  (`ItemPicture.Hides`) and their framing leave a hidden one out. 390 garments hide: Elven's women's coat and garb the
  shorts, Hellmade's and the Vampiric's women's the top under the open neckline, and Hearthforge's light armour the top
  and the shorts, the only armour that may (Q341, `HearthforgeLightHides`).
- **Eight bones a point** (the manager's, 2026-12-17; for every garment, armour too, 2026-12-18): a robe's skirt follows
  five or six bones about the knees, and with the four largest alone neighbouring points of the Institute's robe parted
  by up to 94 mm in the advance clip. No point of the garments measured has more than six. `model.primitive` 2, the
  importer, the skinning shader and the ground contacts: `Docs/Renderer-3D.md`, "GPU skinning"; `Docs/Assets.md`.
- **The clothing's variants**: a garment for each kind of trim and each state of the hood,
  `garments/<maker>/<body>/<type>/<rarity>-<fabric|metal>[-hood-up]`, its pieces in `pieces-clothing/` (the light
  armour's in `pieces-light/`). A metal trim's braid (Q208) is a piece of its own, `<piece>-braid`, so the rest is
  stored once. Which state a hero wears is step 20's (Q203).
- **The tones**: the makers' design colours for the light armour, the clothing, Outlaw's shields and the remakes in the
  makers' records (`ForgeToneRoles.Design`), with their highlights: a metal's (`DesignMetals`), a glossed thing's
  (`DesignGloss`: Outlaw's glass vials, the Vampiric's lacing cord and heels) or a trim's. The Church of Talos's
  uncommon clasps are plain iron (Q320).
- **The women's bodies** (Q275): `body.BUST` at 1.1976, so the fit women, their test hair, skirt and cape, the
  mannequins' pack and the stand-in breastplate were made again. `make_models.py` writes the mannequin's sha256 into the
  plate (`fittedOn` in its node's extras), and `CompositeActorTests.TheBreastplateIsFittedOnTheCommittedFitWoman` fails
  when the body has moved on without it.
- **The packs** (`make-parts.sh pack`; Q321, Q339): the heavy armour a pack per maker and sex,
  `models-garments-<maker>-<female|male>.pak`; the light armour and the clothing a pack per maker and body,
  `models-garments-light-<maker>-<body>.pak` and `models-garments-clothing-<maker>-<body>.pak`
  (`…-vampiric-human-female-average.pak`). 96 garment packs, 112 packs in the game. In MB (10^6 bytes), over the six
  bodies:

  | Maker | Heavy | Light | Clothing |
  |---|---|---|---|
  | Roundtable | 35.1 | | |
  | Dwarven | 54.4 | | |
  | Church of Talos | 27.8 | | 112.2 |
  | Abyss | 59.1 | 36.1 | |
  | Hearthforge | 56.7 | 30.5 | |
  | Hellmade | 57.4 | 84.6 | 101.5 |
  | Elven | | 39.7 | 36.2 |
  | Boreal Bolt | | 122.1 | 107.3 |
  | Outlaw | | 61.2 | 109.5 |
  | Vampiric | | 30.6 | 113.4 |
  | Institute of Magic | | | 62.0 |
  | **All** | **290.4** | **404.9** | **642.1** |
  | The largest pack | 29.7 (Abyss, women) | 22.1 (Boreal Bolt, strong man) | 24.9 (Vampiric, average woman) |

  1,337 MB of garments; with `models-shields.pak` 29.3 MB, Q339's figure; every models pack together 1,565 MB. A Blender
  run per maker, category and body (`build.py --units`: 78 of armour, 1 to 11 minutes each; 42 of clothing, 6 to 14), at
  most 0.8 GB; packing the 96 takes about 24 minutes.
- **Held to Blender** (`GarmentReferenceTests`): 65 sheets: the 18 heavy ones of batch 2a on the remade armour; 8 of the
  light armour (the manager's, 2026-12-23): one a maker, its three types in turn over the five rarity steps in step 13's
  light sheets' materials (Q166), the seven makers over all six bodies, and a second one of Hearthforge's, whose light
  armour hides the body's top and shorts, on the other sex; a sheet per clothing type and maker (21, the same rotation
  of bodies as the heavy ones, the hood down, the trim's kinds in turn over the five steps; the manager's choice of
  2026-12-19); and 18 of shields, Outlaw's three with them. The hidden pieces have a check of their own
  (`TheHiddenPiecesAreLeftOutAsBlenderLeftThemOut`), since the sheets' limits are wider than a hidden piece's mark: the
  engine draws each of the seven sheets that hide anything a second time with nothing hidden, and where the two differ
  Blender's render must be nearer the first. On lavapipe the class runs in parts: a sheet takes about 2.5 GB, three 3.8.
- **The renders a figure at a time**: a clothing sheet drawn whole took Blender 9 to 15.7 GB (its peak grows with
  everything in the scene). `render_scenes.py --by-group` draws the background and then each figure alone on the same
  camera, clearing between them, and `compose_glow.py` lays them together: 1.75 to 2.94 GB and about two and a half
  minutes a sheet. Against the whole renders 10 to 49 pixels of about 1.5 million differ a sheet, by 1 to 4 levels; the
  ink is the same but for five pixels of one sheet. All 21 were made this way, and the light armour's 8 after them (1.7
  to 3.6 GB, Outlaw's the most; two and a half to four and a half minutes); `make-blender-references.sh` hands Blender
  only the scenes asked for.
- **The limits** (Q342, in the place of Q210's; the rest of Q210's stand): measured on the remade armour on the GPU and
  on lavapipe,

  | Limits | Value | Before | Measured worst, GPU / lavapipe | Now |
  |---|---|---|---|---|
  | `Garment` | Inside pixels | 1 in 17,500 | 1 in 15,037 / 1 in 11,781 (the highlight on Roundtable's mail skirt, average woman) | 1 in 10,500 |
  | `Shield` | Edges' mean | 5.2 | 5.4 / 5.4 levels (Outlaw's buckler) | 5.9 |
  | `Shield` | Extra lines | 3.8 % | 3.77 / 3.81 % (the same) | 4.2 % |
  | `Shield` | Coverage | 0.12 (M6's) | 0.122 / 0.122 (the same) | 0.134 |

  Unlike and extra lines stay at M6's 3 % for the garments: Hearthforge's full plate on the slender man, past both
  before Q343, is at 2.92 / 2.95 % and 2.45 / 2.59 % since, Dwarven's on the slender woman at 2.47 / 2.46 % and 1.89 /
  1.96 %. The closest left is the edges' mean, 4.8 levels of the 4.8 allowed (Boreal Bolt's robe, both drivers). The
  item pictures' `EdgeEvery` is M6's again (Q330).
- **The cape of the Vampiric women** (Q383, `vlt13.py`, 2026-12-24): its red lining came through the outside as specks
  at the hips, seen from behind, which step 18's light sheet showed. Two causes: the rule that keeps the cape off the
  legs (`clear_legs`, below 0.92 m) set the outside and the lining at the same distance, and where the cloth bends there
  1.6 mm between them was too little. Now up to 3.8 mm round the hips, on the women's bodies alone. Measured on the
  models, the outside's least distance to the lining: round the hips (0.85 to 1.00 m) 0.00 mm before, 1.68 mm now, which
  the test holds at 1.5; above and below, the cape is as first approved, 0.64 mm at the least near the hem (so 1.5 mm
  holds round the hips, not everywhere). Remade: the three women's packs, 18 models; the men's units and packs, made
  again, are the same bytes.
- **The other guards**: `AssemblyTests` and `LiveViewReferenceTests` compare the scenes' style key for key (two
  committed scene files had lacked GM3 step 6's two new keys, unnoticed). `RecordDraftTests`, `BrowserTests` and
  `CutscenePreviewTests` hold the 112 packs (14,654 part models, none offered as a role's model).
- **Memory**: these packs are 6,776 MB once read, which the plain mod check held at once; since the task found here
  (`e851ad19`, on `main` before this step) it holds one record at a time and its five heavy test classes need 0.9 to
  1.1 GB over the 112 packs (`Docs/Assets.md`, "One record held at a time"; `Docs/Notes.md`, 2026-12-22 and 23). A whole
  `test.sh` in one go held 21 GB, so the suite runs in parts, each test class in exactly one.
- **Tested** on the final tree, on `main` with pull requests 25 and 26 (`91f5b61c`): 11,932 + 4,008 = 15,940 tests on
  the GPU and on lavapipe, in parts, tested on `5473ea4a` (the commit's files but the docs), and the end-to-end flow 752
  of 752 on the GPU (1323 s).
- **Checked by breaking**: `mutate.py`'s 19 (`claude-work/gm3/step18/b2c/mut/remakes.json`: the hide rule, the packs by
  body, the tabard, the highlights, a tone, Outlaw's shields on the sheets, Q342's four limits each just under its
  measured worst): 18 caught. One can't be caught on the committed packs (the hide rule checked on the heavy armour
  alone: no light maker but Hearthforge hides anything); packs with an Elven scale armour that hides the top and a
  Roundtable full plate that hides the shorts, made in scratch, were both named by the test. Before them, by hand on the
  batches' own rules: 25 breaks of the eight bones, 10 of the hides, 4 on garments built wrong in scratch, and the
  renders' two (Blender ignoring `hide`, the engine ignoring it), all caught once the hides' check stood. For the light
  armour's sheets: Elven's one shoulder guard (Q298) mirrored onto the other shoulder, laid over the packs: the six
  tests of the family and the scene file's still pass, Elven's sheet alone fails, in its shading and in its lines. The
  cape's test (`TheVampiricWomensCapeStaysOverItsLiningRoundTheHips`) fails on the packs before Q383. On the skinning as
  merged with GM5's step B2 (`EightJointsTests`, a mesh of four, eight and four joints): the second set laid without its
  primitive's place, and looked for in the first primitive alone, both caught. The battle's stage shares its figures'
  models (GM5 step C4, `ModelShelf`): a figure in armour rented from it is the same picture as one with its own
  (`HeroFigureTests`), and a skeleton shared by body alone, whatever is worn, was caught. The figures wear no armour yet
  (Q1).
- **Found and left**: the editor's save says nothing when its check fails on anything but a file's error
  (`Docs/Engine-Plan.md`, "Small tasks left from earlier milestones").

## Checks by hand on Linux

What only a person at a real window can check, gathered by the steps as they land and by step 21 (as `Docs/Game/Hero.md`'s
list).
- **The five sounds in the game** (step 17): in Dev Mode with a character, the inventory's "+", Forge on a weapon type:
  one hammer strike (`item-forged`), heard once over the press; its row's equip button: the blade drawn
  (`weapon-equipped`); a filled slot clicked on the sheet: the buckle undone (`item-unequipped`); an armour piece or a
  shield put on: the buckle snapped shut (`armor-equipped`); an artifact: the ring (`artifact-equipped`); the star: GM1's
  toggle; Add: GM1's press. Each at a level with the other interface sounds, no click or gap at its start or end.

## Status

**GM3 started on 2026-12-04 on the user's go; the design is decided in full (the picture round O1–O3 answered the same
day); waves 1 and 2 are done (steps 1–9 and 23; steps 4 and 9, the manager's, in his scratch, step 9 going into the repo
by step 18); wave 3 is done (steps 10, 11, 12 and 22; the manager's step 13, 2026-12-11 to 21: the armour, the clothing
and the armour's remakes, all approved, Q211–Q343, Q383); in wave 4 steps 14, 15, 16 and 17 are done and step 18 is
running (step 9's parts and all of step 13's work in, but for the last runs; step 19's art to come);
step 24, the engine gaps steps 15 and 16 found, is done.**

- **2026-12-04:** written on the user's go for GM3 ("Go ahead") and GM3-7 (docs only, the branch `gm3-design` from
  `2c652631`), from the two surveys the manager had made that day (the rules, the data and the screens; the engine and
  the art), checked against the code of the old game and the port: what moved ("Where the plan was wrong or has
  moved"), the boundary, the method, the design, the counts and 21 steps in five waves. Recorded the same day: the
  user's detail round Q1–Q16 (Q15 not the recommendation: compact slots), the three open picture questions O1–O3, and the
  manager's GM3-P1–GM3-P38 (the versioning read for GM3-P30: `save.game` goes to v3). Step 1 (the springs) started the
  same day on `gm3-springs`, beside this doc.
- **2026-12-04, the picture round (docs only, the branch `gm3-answers` from `6ad708bc`):** step 4 done, the manager's
  samples made in Blender 5.2 (scratch on the PC, `claude-work/gm3/samples/`, eight sheets); with them the user answered
  O1–O3 in one round of four questions, all as recommended ("Decisions", "The picture round"): the study's look for
  new-style items everywhere, also in an old-style hero's hand (O1); new-style figures' own shadows on every view, so
  step 6b is made (O2); one shape per part and maker with each rarity adding finish and pieces, every part shaped by the
  item's rarity and coloured by its own material (O3). Recorded with them: the manager's GM3-P46 (the mannequin's warm
  light grey). Set going in the design, "Where the answers pull against each other" (9, 11–13), "Left to the steps" and
  the steps (6, 6b, 9, 11, 13, 18, 19). Steps 2 and 3 running on `gm3-step2` and `gm3-step3`, beside step 1.
- **2026-12-05, step 3 done (`gm3-step3`):** the forge's eleven tables as records, 220 entries written from the old
  tables by the converter and held to them through the new oracle module `forge-tables`, the masterworks but their
  effects (the manager's GM3-P44: step 8's); Q10's checks, the masterworks' shapes by the role in each place (Q10's
  correction, told to the user); an `order` on every kind (GM3-P45); `data.pak` made again; the editor shows the kinds
  ("How it works", step 3). 10519 + 1414 = 11933 tests on the GPU and on lavapipe (41 new).
- **2026-12-05, step 1 (the springs in the engine), on `gm3-springs`:** done ("How it works", step 1). Recorded with it:
  the manager's GM3-P39–GM3-P43 (on step 1's questions, 2026-12-04), GM3-P47 and GM3-P48 (2026-12-05: the limits built,
  the center space not; the last pass), GM3-P52, GM3-P53 and GM3-P57 (2026-12-05: the nine models packs remade for
  `model.node` v3; three-vrm's notice in the source; its licence text in the packages and the credits row split off to
  step 23 with the scroller's end), and three corrections of "The springs" ("Where the plan was wrong or has moved",
  18–20). 10656 + 1414 = 12070 tests on the GPU and on lavapipe (137 new); 113 mutations, all killed.
- **2026-12-06, step 2 done (the branch `gm3-step2`; paused on the user's word on 2026-12-04 and resumed the next
  day):** the fit bodies in the repo as mannequins ("How it works", step 2): the family `Tools/Models/anime/` with its
  manifest and `make-anime.sh`, the six mannequins and the woman's long hair in `Assets/Models/anime/` (not packed),
  each exactly the approved `.blend`'s and built twice to the same bytes; the lighten trial for GM3-P24 (about 18.7k and
  24.9k triangles for the woman with her hair at two battle levels); the 34 clips' findings measured in the engine and
  recorded, the clips unchanged. The manager's GM3-P49 (double-sided) and GM3-P50 (the extras step 5's; `anime/` out of
  the models packs) settled its questions. Comparison sheets in scratch (`claude-work/gm3/step2/approval/`), shown to
  the user on 2026-12-06: the mannequins match the approved fit models (Q24). 10686 + 1414 = 12100 tests on the GPU and
  on lavapipe (30 new); 35 mutations, all killed. Wave 1 has landed with it.
- **2026-12-06, step 7 done (`gm3-step7`, worked on 2026-12-05):** `ForgeRules`, the old forge without reforge on the
  records, held to seven new oracle modules (13,568 cases) case for case; the manager's GM3-P54 (asked by the step: a
  built item keeps its own spell effects in the forge's form and names its masterwork by key; the `effect` list and its
  label branch are step 12's); the old game's oddities ported as they are and listed ("How it works", step 7). Recorded
  with it: the user's Q22 (Elven's weapons approved, 2026-12-06). 10686 + 1425 = 12111 tests on the GPU and on lavapipe
  (11 new); 168 mutations, 156 killed, 12 that can't differ.
- **2026-12-06, step 8 done (`gm3-step8`, worked on 2026-12-05):** the 85 artifacts and 5 key items as records, written
  from the old files by the converter and held to them and to the new oracle module `artifact-rules`; the `effect` union
  at v2, 103 new subtypes, 126 in all, the 110 labelled (GM3-P55); the forge's spell fields (GM3-P56, the cost's Help
  corrected); the masterwork artifacts' levels; the fold; the masterworks' effects (GM3-P44); `data.pak` made again; the
  editor shows the kinds ("How it works", step 8). Recorded with it: the manager's GM3-P55 and GM3-P56 (2026-12-05) and
  GM3-P59 (2026-12-06: GM2's copies of the race files follow the data's record version), and the user's Q23 (Boreal
  Bolt's weapons approved) and Q24 (step 2's mannequins match the approved fit models), 2026-12-06. 10688 + 1489 = 12177
  tests on the GPU and on lavapipe (66 new); 115 mutations, 114 killed, 1 that can't differ.
- **2026-12-06, step 23 (the scroller's end; three-vrm and three.js credited), on `gm3-step23`:** done ("How it works",
  step 23). A scroller ends where Chromium's does (its two sizes made whole before the difference); no other comparison
  moved. Recorded with it: the manager's GM3-P58 (2026-12-05: three.js's MIT notice with `SpringMath.cs`'s formulas, in
  the source, the packages and the credits). 10731 + 1489 = 12220 tests on the GPU and on lavapipe (43 new); 26
  mutations, 21 killed, 5 standing (four that can't differ, one no game screen shows today).
- **2026-12-07, step 6 done (the branch `gm3-step6`, worked on 2026-12-06):** the tones and the ink for new-style models, their own shadows
  and their glow, 6b and 6c made in the same commit ("How it works", step 6): each material's tones, band, hard
  highlight and glow; the new-style ink `#43282a` (`render.style` v2, `data.pak` made again) and lines where materials
  meet; one sharp own shadow map a view, moved as EEVEE moves its lookup; step 9's glow screened over everything
  (`newStyleGlow`, 4.7 times the view's outline: Q30); a test item, the fit woman and a test blade with a glowing rune
  held to Blender under M6's limits; GM2's look, the lizardman's glow and every old-style reference unchanged. Recorded
  with it: the user's Q25–Q28 (step 6's report, all as recommended), Q29 (Abyss's weapons approved, 2026-12-07, with
  step 9's batch) and Q30 (the glow's spread, 2026-12-07, as recommended), and the manager's GM3-P60 (6c). 10776 + 1489 = 12265 tests on the GPU and on lavapipe
  (45 new); 82 mutations, 76 killed, 5 standing (three that can't differ, one the drivers make alike, one under every
  limit), 1 withdrawn with the rule it broke; the end-to-end flow 639 of 639 on the GPU (447 s).
- **2026-12-11, step 12 done (the branch `gm3-step12`):** the item rules and the gear in the save ("How it works", step
  12): `ItemRules` held to the new oracle modules `item-rules` (609 cases) and `item-helpers` (1,345), equal on every
  case; `actor.gear` and `actor.equipment` as field 12 of `actor.sheet` v2, `save.game` staying at v2 with the gear
  unset meaning none (GM3-P30 amended: a frozen v2 can't keep its layout); GM3-P31's correction and checks; the sheet's two
  seams; the old checks' item and sheet halves as twelve tests. 10776 + 1514 = 12290 tests on the GPU and on lavapipe
  (25 new), tested on `ccc853ba`; mutations 101, 99 killed, 2 that can't differ.
- **2026-12-12, step 10 done (the branch `gm3-step10`, worked on 2026-12-11):** the painter's long lists ("How it
  works", step 10): a scroller's contents painted within Blink 152's cull rect, its 4000 px expansion kept; 2,021 rows
  4.14 ms a frame on the GPU (`main`: 15.91). The canvas's coverage atlas no longer cleared in the middle of a frame
  (GM3-P67): the old game's shop, which filled it, drawn whole, the only pictures that moved. Three engine differences
  found beside it, each the same on `main`, left open (`Docs/Notes.md`). 10838 + 1514 = 12352 tests on the GPU and on
  lavapipe (62 new), tested on `64923c1b`; 93 breaks, 87 caught and 6 accounted for.
- **2026-12-12, step 5 done (the branch `gm3-step5`, worked on 2026-12-06 to 12, rebased on `88cb6ac6`):** the
  springs on the figures ("How it works", step 5): the chains and their colliders in the models (the fit bodies built
  again with the hands closed round the grip, the bust's and the long hair's chains; the test skirt and cape, every
  joint hinged and the neighbouring chains tied; GM2's 72 tails on chains; the colliders fitted from each body), the
  tails' presets in `data.pak` (`data/springs`), the game's figures swinging their tails, every step in two parts, the
  replay rising from the body's rest, the broad phase and a held item's own chains. Recorded with it: the user's Q31,
  Q40–Q44, Q70 and Q71 and the manager's GM3-P61–GM3-P66. At the finals the references were brought up to the step,
  on the manager's word: the editor's tree with the new `data/springs` folder (`EntryListTests`' lists, 16 editor
  goldens captured again, `list-marks` 900 px tall) and step 6's fit woman, whose four Blender goldens were rendered
  again from this step's models in step 6's scenes; no limit or tolerance changed. 11144 + 1515 = 12659 tests on the GPU
  and on lavapipe (307 new), tested on `2dbe3a6d`; breaks: the code's 81 mutations, 79 killed and 2 that can't differ;
  the models' and the data's 22, all killed.
- **2026-12-12, the answers from the art steps (docs only, the branch `gm3-docs-answers` from `6e186471`):** the user's
  Q32–Q39 and Q45–Q63 (2026-12-11, step 9: Hellmade's, Hearthforge's after a rework and Outlaw's weapon parts approved,
  so all eight makers'; the casters' parts; the club, the arrows and the weapons in GM2 heroes' hands) and Q64–Q69 and
  Q74–Q81 (2026-12-11 and 12, step 13: Roundtable's armour and shields approved, Dwarven's after a rework, the Church of
  Talos's design) recorded ("Questions from the steps"); step 9 done in the manager's scratch on 2026-12-11 and step 13
  running ("Steps"); the manager's scratch, its pinned Blender and lock, its tools and what step 18 must take from it
  ("How it works", "The manager's art in scratch"; step 18's entry); the decisions' and questions' ranges brought to
  GM3-P67 and Q81 in the docs. No code changed, nothing run.
- **2026-12-12, step 11 done (the branch `gm3-step11`):** composite items ("How it works", step 11): parts joined at
  points in the engine's items, a palette per item, part and garment, the race's size in the hand (`race.itemSize`, v3,
  the user's Q82; `data.pak` made again), the bow string's nock following the drawing hand by state with its arrow aimed
  at the grip (Q83), the rune glyphs on their slots glowing at 0.6 (Q84), the tones as optional fields on
  `forge.material`, `forge.maker` and `forge.rune` v2 (the manager's GM3-P68), the palettes by step 9's rule; held to
  Blender's evaluation in six new gear scenes and to its render in one new scene. Recorded with it: the user's Q82–Q84
  and the manager's GM3-P68 and GM3-P71 (2026-12-12). 11174 + 1529 = 12703 tests on the GPU and on lavapipe (44 new),
  tested on `29cbdef1`; mutations 90, all killed (4 by tests added for them); the end-to-end flow 639 of 639 on the GPU
  (521 s).
- **2026-12-12, step 15 done (the branch `gm3-step15`):** the inventory and the details ("How it works", step 15): the
  old window as a game window, its rows, filters, favourites and details written as the old functions write them, every
  text from step 12's rules, equal to the old ones on the new oracle module `inventory` (35 lists, 383 items' details, 6
  favourites); the pictures' boxes (Q6, Q90) through `IItemViews`, dark until steps 14 and 20; the rail's Inventory
  enabled; 33 fixtures at 1 and 1.65 against Chromium (66 goldens; the sheet's ten the enabled Inventory changes
  captured again), the empty rune slot masked until step 24 (Q106); only the rows in view painted (step 10). Recorded
  with it: the user's Q89–Q95 (the captures; Q93 and Q94 for step 24), Q105 and Q106 (its report on the fixtures).
  11174 + 1647 = 12821 tests on the GPU and on lavapipe (118 new), tested on `f57016dc`; mutations 80, 77 killed (5 by
  cases added for them), 3 that can't differ; the end-to-end flow 639 of 639 on the GPU (449 s).
- **2026-12-12, step 22 done (the branch `gm3-step22`):** the second hand's grip ("How it works", step 22): the six
  clips holding an item in both hands carry their grip, and where such a clip is bound to a body the second arm is
  solved so the second hand's socket takes its place and turn in the main socket's frame on the keyed man, the place
  times the item's size in the hand (Q2); out of reach the arm straight, counted (the rule); nothing changed on the keyed
  body; Blender's side the same, the woman's six gripped animation references made again from it. Recorded with it: the
  user's Q102 (the bow drawn to the body's own anchor), Q103 (the string let go over 0.1 s) and Q104 (the arm against
  the body left for now), 2026-12-12, all as recommended. After step 11 (2026-12-13): a hero's figure binds its clips at
  its race's size in the hand (Q82), step 11's two gear scenes' references made again at their races' sizes (the
  manager's GM3-P72), Q104 measured again at those sizes and left. 11216 + 1647 = 12863 tests on the GPU and on lavapipe (42 new), tested on `73f18136`; mutations 66: 63 killed,
  2 that can't differ, 1 the scenes file's writer can't see; the end-to-end flow 639 of 639 on the GPU (443 s).
- **2026-12-12 and 13, step 16 (the paper doll and equipping), on `gm3-step16`, done:** built ("How it
  works", step 16): the compact slots and the old forged tooltip, equipping and taking off with the messages on the
  inventory's status line, the sheet's numbers counting the gear, the figure holding its weapons and shield (the
  stand-ins) and built again on a change (257 ms, GM3-P70: the swap is step 18's), the narrow doll by the slot's own
  width (Q110), one column of numbers where the Field tools rail leaves too little room for two (Q119), the picture
  above the name where it leaves too little beside it (Q121) and a narrower padding where the slot is narrower than a
  rarity tag (Q129), the engine's grid worked round (Q108), an engine fix (the hover after a forced layout; the doll's
  tooltip had overflowed the stack), GM2's three empty-doll fixtures masked at the empty slots' borders (Q111) and the
  narrow doll's two at the page's horizontal scrollbar (Q120), both until the engine's step 24. Recorded with it: the
  user's Q96–Q101 (its approval stop), Q108–Q111 (its report), Q119 and Q120 (its report "ready for finals"), Q121 and
  Q129 (the next two), and the manager's GM3-P70. Rebased on 2026-12-13 onto steps 11, 15 and 22 and merged with step
  15's code ("How it works", step 16, "Merged with steps 11, 15 and 22"); the new test of the slots' pictures through
  the item views found a picture let go twice (the slot's new markup stored before its old picture was let go), fixed.
  Breaks: 121, the code's 90 mutations (13 of the merge) and the stylesheet's 31 (`sheet.css`, `ui.pak` made again for
  each): 117 caught (the three that first stood as branches no item reaches
  caught by a test of the old helpers, the drawer's picture over two rows once the width test held the picture over
  the name's and the meta line's rows), 4 that can't differ: a caster's rune line, which no old caller shows either;
  the gear's colours, which no gear has until step 18; a refusal's guard, which the sheet's `Act` already makes; the
  compact artifact's one column, which the old stylesheet gives too unless a word is wider than the slot. 11217 + 1706 =
  12923 tests on the GPU and on lavapipe (60 new), tested on `e90b37b6`; the end-to-end flow 639 of 639 on the GPU
  (445 s).
- **2026-12-13, step 24 done (the branch `gm3-step24`, worked on 2026-12-12 and 13):** SVG colours and dashes, faded
  text, per-side dashes, the empty gutter and the view's clip ("How it works", step 24): the seven engine gaps steps 15
  and 16 found (the user's Q93, Q94, Q105, Q111 and Q120; GM3-P69) closed as Blink 152 paints them, each held to
  Chromium on new pages (57 new tests); step 15's empty rune slot mask removed (Q106) and its fixtures passing without
  it; step 16's two masks removed (Q111's empty slots' borders in GM2's three empty-doll fixtures, now 0.004–0.025 %,
  0.124–0.375 % on `main` without the mask; Q120's strip in the narrow doll's two, now 0.011–0.030 %, 0.427–0.488 % for
  `doll-narrow-light` without it). Against `main` at step 16, 27 fixtures nearer Chromium and none further but where a
  mask came off. 11274 + 1704 = 12978 tests on the GPU and on lavapipe (57 new), tested on `98332e58`; mutations 57, 51
  caught, 6 that can't differ or differ in anti-aliasing alone; the end-to-end flow 639 of 639 on the GPU (446 s).
- **2026-12-13, step 14 (the item pictures) done (the branch `gm3-step14`):** built ("How it works", step 14): the
  engine's still pictures (one renderer, a target per size, one own shadow map, drawn only in view, six a frame, cached
  to 8 MiB, all given back with the last still; a still is its view's picture pixel for pixel), the game's item pictures
  (each kind's pose at each size, the study's lens and light, the mannequin of the hero's sex and build, the models'
  shelf) and their views (stills and the details' rocking live view), not wired until step 20 (the manager's Q2). Shown
  at its approval stop in two rounds; recorded with it the user's Q140–Q147, all the recommended option. Held to
  Blender: the five stand-ins' stills and details' pictures, under the item pictures' limits (M6's, four widened where
  measured and the shadows' left over judged above a floor; set by the step, accepted by the user, Q158). Measured on
  the GPU and on lavapipe: a still 0.16–0.56 ms (2.5–10.5), a details' view 27.6–54.8 MiB. Found: the bow's string isn't
  drawn in its stills (0.3 px at 45°, between MSAA's samples; accepted, Q159); the bow's details box is still the
  upright one (420 × 112 by step 20, Q160). Breaks: 75, all caught (6 after tests closed their gaps). 11282 + 1734 =
  13016 tests on the GPU and on lavapipe (38 new), tested on `1ebbd537`; the end-to-end flow 639 of 639 on the GPU
  (460 s).
- **2026-12-13, step 17 done (the branch `gm3-step17`):** the Dev catalogue and the sounds ("How it works", step 17):
  the old item catalogue with Q5's additions as the user answered them (the armour types' forge rows, Q133; the
  masterworks and Exotics as items under their own names, Q134 and Q150; the runes in the inventory's words under a
  Runes filter, Q135 and Q136; each forge row's picture a fixed sample, Q137), held to the new oracle module
  `item-catalogue` (157 cases), its fifteen fixtures approved (Q149) and held to Chromium; the five sounds picked by ear
  (Q151–Q155), each fixture against Chromium, wired in the inventory's, the doll's and the catalogue's actions with the
  manager's leave for the pack's counts and the editor's `preview-effect`; the end-to-end flow's forge and equip
  (`gear_runs`). Breaks 62, 61 caught (one can't differ). 11292 + 1804 = 13096 tests on the GPU and on lavapipe (80
  new), tested on `7e7b9ef0`; the end-to-end flow 669 of 669 on the GPU (491 s).
- **2026-12-15, step 18's batch 2a done (the branch `gm3-step18b`):** the families in the repo, step 13's heavy armour
  and shields ("How it works", step 18, batch 2a): the 540 garments (full plate, splint mail and chainmail with their
  helmets, by the six makers on the six fit bodies; each piece stored once per maker and body, Q190) in twelve packs,
  the 150 shields, the six mannequins; the tones (Q191, Q192), the bust preset (Q193), the editor's open listing the
  game's records unread (Q194, Q195), the mod check's game side shipped in `data.pak` (Q196), and the garments' and
  shields' sheets each under a limit set of their own (Q210). Every new pack under 50 MB, 410.2 MB in all. Breaks 122,
  112 caught at first, the ten others caught once tests closed them (one taken as the better rule, one made valid).
  11317 + 2394 = 13711 tests on the GPU and on lavapipe (105 new), tested on `e0e75e26` with the batch's changes (the
  commit's files but the docs); the end-to-end flow 669 of 669 on the GPU (721 s).
- **2026-12-15, step 13's answers (docs only, the branch `gm3-docs13`, on `dc7707df`):** the user's Q162–Q189 and
  Q197–Q209 (2026-12-14: the light armour of all seven makers approved; the clothing frame's first questions) recorded,
  and Q85–Q88, Q107, Q112–Q118, Q122–Q128, Q130–Q132 and Q161, recorded with batch 2a, completed from the questions as
  asked (the options not taken, what was shown) ("Questions from the steps", now Q17–Q210 without a gap); step 20's
  "Hood up" switch (Q203) in its to-do; step 13's entry in "Steps", step 18's takes and "The manager's art in scratch"
  brought up to date; GM2's Q85 named so where this doc cites it. No code changed, nothing run.
- **2026-12-25, step 18's batches 2b and 2c and the remakes done (the branch `gm3-step18e`):** the remade heavy and
  light armour, the clothing and Outlaw's shields in the repo ("How it works", step 18, batches 2b and 2c and the
  remakes): 3,690 garments on the six fit bodies as 11,260 shared models in 96 packs, 1,337 MB, every pack under 50 MB;
  `forge.garment` 3 and eight bones a point; the clothing's 21 sheets, the light armour's 8 and Outlaw's 3 held to
  Blender beside the 18 heavy and the 15 others; Q342's limits; the Vampiric women's mended cape (Q383). The user's
  Q211–Q343 and Q383 recorded ("Questions from the steps"; between them step 19's, still to come, Q382 open). 11,932 +
  4,008 = 15,940 tests on the GPU and on lavapipe, in parts, tested on `5473ea4a` (the commit's files but the docs), and
  the end-to-end flow 752 of 752 on the GPU (1323 s); breaks 19, 18 caught, one that the committed packs can't show.
