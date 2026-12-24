# For `Docs/Game/Combat.md`, "How it works", after step C4 (or C3)

### Step D5: the battle's sounds (2026-12-24; made and wired, not chosen yet)

**The list.** One sound for each thing that happens on the stage, as few as say it; none for what has one (the buttons `ui-press`, the windows `ui-open` and `ui-close`, a refusal
`ui-refused`):

| Moment | Sound | When, and why |
| --- | --- | --- |
| A blow or a shot hits | `hit-blade`, `hit-blunt`, `hit-point`, `hit-fist` | As its number shows. What strikes decides, whoever strikes: 23 weapon types and the beasts' four in four groups the ear can tell apart |
| It is critical | `critical-hit` | Laid **over** the hit, in the same moment: four hits and one layer instead of eight sounds |
| It misses | `miss` | In place of the hit: the weapon cuts the air. One for all weapons |
| A bow or crossbow lets go | `bow-release` | The arrow is on its way for .16 to .38 s; without it the hit would come out of nowhere |
| Guard, Evade | `guard`, `evade` | Guard as the arm is up (.15 s), Evade from the leap on, its landing in the sound |
| Somebody falls | `fall` | .43 s after it is seen, as the clip's body reaches the ground |
| A potion drunk or handed to an ally | `potion-drunk` | |
| A poison, flask or powder on an enemy | `flask-broken` | |
| A trap laid; it goes off | `trap-laid`, `trap-sprung` | One for all eight kinds. It goes off .12 s after the blow that set it off, so that both are heard |
| An attack from near | `step`, twice | The dash's last step, which carries the blow, and the landing back (softer). Also the stumble of a failed flight. Very soft (−39.5 dB); "none" is a good answer |
| Meditate | `meditate` | As the kneel begins; the Mana comes at .7 s |
| A turn of the player's heroes | `hero-turn` | With the banner: the player is needed now. The enemies' turns are silent |
| The battle begins | `battle-begun` | It stands for the first turn too: where a hero has it, no `hero-turn` with it |
| The party flees | `flight` | As they run. "Escaped" itself is silent |
| Victory, Defeat | `victory`, `defeat` | .3 s after the banner, once the last one is down |
| An elemental reaction | `reaction-<id>`, twelve | GM5-3 has each with a burst and a sound of its own. A mod's reaction brings its own patch by its name. Not heard before GM7: only spells set them off |

**Silent on purpose:** the swing itself (the hit or the miss says it), HP and Mana that come back, lifesteal, a barrier, a status that takes hold or ends (its icon; GM7), a skill
(GM8), a summon, a rise, a turn lost.

**Nothing sounds twice:** all of it comes from the show alone (`BattleShow.Cued`), nothing from a figure. The clips' markers are where the show has its times from (`BeatTimes`), so the
sounds fall on the figures' moves; an `Actor`'s own sound table (`Actor.Sounds`, the clips' effect marks) stays empty for the battle's figures. So it also sounds without figures, and at any pace.

**The wiring** (`Screens/Battle/BattleSounds.cs`, one line in `BattleScreen.Attach`): `BattleSounds.Of(beat, cue, skipped, …)` gives a moment's sounds, `HitOf(weapon)` the group of a weapon (a
mod's unknown one cuts, or pierces if it is a bow), the rest is when and how loud. `SoundNames.Battle` lists the thirty-three in the page's order; `SoundNames.BattleSilent` those the user
wants none of. `GameUi.SoundNow(name, volume)` plays at once, past `GameSounds`' "one sound for each action": what happens on the stage isn't what the player did. **Until the
patches are in `audio.pak` the battle is silent** and says so once a sound in the log. `BeatTimes` knows two markers more (`death`'s `fall`, `stumble`'s `step`).

**Thinning**, all in `BattleSounds` as named numbers:

- In one moment each sound is heard once: ×1.2 for two, ×1.4 (3 dB) at most for three and more.
- At most four different ones, those that say most (`Weight`: begin and end, then critical and fall, reactions and traps, hits, the rest, a turn, steps); three or four are each a little
  softer (×.82, ×.71), so that they don't add up to a crash.
- The same sound not again within 120 ms; from then on half as loud, as loud as ever after 400 ms.
- **"Speed up", no combat animations, reduced motion:** only what came of it, no steps and no shot leaving; what falls into the same 120 ms is heard as one moment. So a sped-up fight is at most
  eight soft moments a second, not a rattle.
- The page hidden: silent, also what was on its way.

**How loud.** Levelled as GM1's to GM3's sounds (`Docs/Audio.md`, "The game's sound effects": the mean of the K- and A-weighted loudness over the loudest 100 ms, at the first start's
effects 60 %). The interface is at −31.5 dB, what is heard often at −34.5. Here: **hits, critical hits, reactions, a trap that goes off, beginning and end −28.5 dB, 3 dB over the
interface** (a blow has weight; it still lies under the music); flask −29.5; fall −30; guard, evade, shot, potion, trap laid −31.5; miss, meditate and a turn −33.5; steps −39.5. No patch peaks above −12 dBFS,
so some short or low ones stay a little under their mark (the table): the mix has no limiter. A critical hit at its loudest
peaks at −7.4 dBFS, −2.9 with effects at 100 %; only four at once at "Speed up", each many times over, at 100 % could touch the top. Hits vary by chance by ±5 % in pitch and ±10 % in loudness, a miss ±8 %, steps ±10 % and ±20 %, the others ±3 to 6 %.
Most are over within .3 s; evade, fall, potion, flask, reactions, the beginning, the flight, meditate and the ends take longer, at most 1.2 s (the table).

**The candidates**, 87: three for each, two for each reaction; `a` is the recommended one. The patch's level, its layers, when it ends; peak and mean loudness at 60 %; how much of its energy lies under 350 Hz (a phone's speaker loses that).

| | Candidate | What it is | Level | Layers | Ends | Peak, mean | Low |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1a | `hit-blade-a` | a cut through cloth and mail: a slash with a short ring | 0.5192 | 10 | 158 ms | -13.0, -28.5 dB | 63 % |
| 1b | `hit-blade-b` | steel on steel: a bright, clear clang | 0.2959 | 12 | 240 ms | -16.4, -28.5 dB | 13 % |
| 1c | `hit-blade-c` | a tear through paper with a thud under it | 0.3610 | 16 | 198 ms | -16.2, -28.5 dB | 35 % |
| 2a | `hit-blunt-a` | a heavy thump with a little wood in it | 0.5463 | 7 | 201 ms | -12.0, -29.1 dB | 95 % |
| 2b | `hit-blunt-b` | a dull crunch: mail driven into padding | 0.7324 | 14 | 156 ms | -12.0, -29.0 dB | 92 % |
| 2c | `hit-blunt-c` | a hollow knock, wood on wood | 0.4203 | 8 | 136 ms | -12.0, -28.7 dB | 61 % |
| 3a | `hit-point-a` | pierced: a short puncture, and the point goes in | 0.5029 | 6 | 200 ms | -17.6, -28.5 dB | 40 % |
| 3b | `hit-point-b` | a dry thock, and the shaft quivers | 0.5504 | 11 | 256 ms | -12.0, -30.0 dB | 59 % |
| 3c | `hit-point-c` | a nib stabbed through paper: a small, sharp pop | 0.4156 | 6 | 108 ms | -12.0, -31.7 dB | 30 % |
| 4a | `hit-fist-a` | a dull punch | 0.5773 | 4 | 109 ms | -12.0, -31.0 dB | 90 % |
| 4b | `hit-fist-b` | a slap on leather | 0.7485 | 4 | 92 ms | -12.0, -31.9 dB | 43 % |
| 4c | `hit-fist-c` | two quick thuds, the fist and then the body | 0.5800 | 5 | 192 ms | -14.6, -30.0 dB | 95 % |
| 5a | `critical-hit-a` | a deep beat under the blow and a crack over it | 0.4839 | 6 | 265 ms | -14.5, -28.5 dB | 93 % |
| 5b | `critical-hit-b` | steel rings out bright for a quarter of a second | 0.2334 | 6 | 286 ms | -17.0, -28.5 dB | 0 % |
| 5c | `critical-hit-c` | the sheet is torn through: a long rip over the blow | 0.5259 | 18 | 264 ms | -18.3, -28.5 dB | 0 % |
| 6a | `miss-a` | the weapon cuts the air: one dull whoosh | 0.4144 | 2 | 250 ms | -21.1, -33.5 dB | 2 % |
| 6b | `miss-b` | a quick, thin swish | 0.3541 | 2 | 185 ms | -23.9, -33.5 dB | 0 % |
| 6c | `miss-c` | a cloak flicked aside, and a soft step | 0.4018 | 4 | 231 ms | -19.7, -33.5 dB | 47 % |
| 7a | `bow-release-a` | the string snaps, and the arrow hisses away | 0.3665 | 4 | 232 ms | -16.2, -31.5 dB | 59 % |
| 7b | `bow-release-b` | the deep twang of a long bow | 0.4010 | 3 | 236 ms | -17.2, -31.5 dB | 76 % |
| 7c | `bow-release-c` | a lock lets go: a click and a dry clack | 0.5869 | 5 | 147 ms | -16.0, -31.5 dB | 80 % |
| 8a | `guard-a` | the shield comes up and the arm is braced: leather and wood | 0.4779 | 5 | 169 ms | -13.5, -31.5 dB | 89 % |
| 8b | `guard-b` | a short clank of metal | 0.3805 | 9 | 136 ms | -14.5, -31.5 dB | 53 % |
| 8c | `guard-c` | leather creaks as the grip tightens | 1.2221 | 3 | 244 ms | -15.3, -31.5 dB | 65 % |
| 9a | `evade-a` | a leap: cloth rushes, and a soft landing | 0.3898 | 4 | 346 ms | -18.6, -31.5 dB | 52 % |
| 9b | `evade-b` | boots skid back over gravel | 0.6706 | 18 | 317 ms | -19.9, -31.5 dB | 1 % |
| 9c | `evade-c` | a page whisked aside: a quick, light flutter | 0.4328 | 3 | 251 ms | -19.1, -31.5 dB | 0 % |
| 10a | `fall-a` | two soft thuds, knees and then body, and the cloth settles | 0.5630 | 11 | 395 ms | -12.9, -30.0 dB | 97 % |
| 10b | `fall-b` | one heavy fall, the gear clattering after it | 0.3139 | 19 | 350 ms | -17.9, -30.0 dB | 71 % |
| 10c | `fall-c` | a sheet of paper sinks down and settles | 0.6399 | 4 | 347 ms | -16.9, -30.0 dB | 54 % |
| 11a | `potion-drunk-a` | two gulps | 0.3203 | 7 | 317 ms | -17.1, -31.5 dB | 87 % |
| 11b | `potion-drunk-b` | the cork is pulled, and one gulp | 0.3836 | 6 | 312 ms | -17.5, -31.5 dB | 71 % |
| 11c | `potion-drunk-c` | the flask runs empty: quick rising glugs, and a touch of glass | 0.2752 | 12 | 440 ms | -21.2, -31.5 dB | 10 % |
| 12a | `flask-broken-a` | glass shatters, and the shards tinkle down | 0.4249 | 14 | 307 ms | -13.5, -29.5 dB | 2 % |
| 12b | `flask-broken-b` | an earthen pot bursts | 0.5887 | 15 | 264 ms | -12.0, -32.3 dB | 3 % |
| 12c | `flask-broken-c` | glass breaks, and what was in it hisses | 0.3828 | 7 | 325 ms | -15.5, -29.5 dB | 0 % |
| 13a | `trap-laid-a` | wound up: four quiet clicks and a catch | 0.7328 | 10 | 260 ms | -12.0, -32.1 dB | 56 % |
| 13b | `trap-laid-b` | covered with leaves: two brushing strokes | 0.4369 | 12 | 259 ms | -17.4, -31.5 dB | 2 % |
| 13c | `trap-laid-c` | a cord drawn tight until it creaks | 1.0820 | 3 | 260 ms | -12.0, -32.0 dB | 1 % |
| 14a | `trap-sprung-a` | an iron jaw snaps shut | 0.2408 | 14 | 251 ms | -12.0, -30.8 dB | 44 % |
| 14b | `trap-sprung-b` | a spring lets go: a whirring rattle | 0.5898 | 11 | 236 ms | -16.5, -28.5 dB | 42 % |
| 14c | `trap-sprung-c` | a rope whips, and a net drops | 0.3775 | 5 | 273 ms | -12.0, -32.2 dB | 2 % |
| 15a | `battle-begun-a` | two drum beats, the second heavier | 0.3871 | 16 | 582 ms | -12.0, -30.2 dB | 98 % |
| 15b | `battle-begun-b` | swords drawn on both sides: a long hiss of steel | 0.3596 | 8 | 637 ms | -21.1, -28.5 dB | 0 % |
| 15c | `battle-begun-c` | a horn far off, one low call | 0.2616 | 3 | 640 ms | -18.1, -28.5 dB | 85 % |
| 16a | `hero-turn-a` | one soft stroke on a small drum | 0.2968 | 8 | 182 ms | -17.7, -33.5 dB | 86 % |
| 16b | `hero-turn-b` | a quill tapped at the inkwell’s rim: a tiny ring | 0.2179 | 5 | 170 ms | -20.6, -33.5 dB | 0 % |
| 16c | `hero-turn-c` | a banner snaps once in the wind | 0.4323 | 4 | 234 ms | -19.7, -33.5 dB | 4 % |
| 17a | `step-a` | a soft boot on earth | 0.5206 | 3 | 94 ms | -18.7, -39.5 dB | 93 % |
| 17b | `step-b` | a boot on gravel | 0.6115 | 7 | 102 ms | -23.2, -39.5 dB | 26 % |
| 17c | `step-c` | a leather sole on boards | 0.3743 | 4 | 111 ms | -19.1, -39.5 dB | 90 % |
| 18a | `meditate-a` | one slow breath, in and out | 0.3295 | 2 | 1070 ms | -26.4, -33.5 dB | 1 % |
| 18b | `meditate-b` | a small singing bowl, struck once | 0.1004 | 5 | 755 ms | -26.8, -33.5 dB | 0 % |
| 18c | `meditate-c` | a drop falls into still water, and again, softer | 0.2205 | 9 | 714 ms | -21.4, -33.5 dB | 0 % |
| 19a | `flight-a` | hurried steps, further and further away | 1.0463 | 15 | 791 ms | -12.0, -30.6 dB | 84 % |
| 19b | `flight-b` | one gust: the cloaks sweep away | 0.3708 | 2 | 610 ms | -23.2, -31.0 dB | 1 % |
| 19c | `flight-c` | the book’s pages riffled to the end | 0.5784 | 11 | 489 ms | -17.7, -31.0 dB | 1 % |
| 20a | `victory-a` | a short drum roll, a firm beat, and steel rings out | 0.2989 | 26 | 1022 ms | -13.4, -28.5 dB | 88 % |
| 20b | `victory-b` | four rising notes, plucked | 0.1877 | 20 | 1102 ms | -21.9, -28.5 dB | 0 % |
| 20c | `victory-c` | the last line sealed: a page turned, and the seal’s thump | 0.3151 | 8 | 643 ms | -15.5, -28.5 dB | 90 % |
| 21a | `defeat-a` | one deep drum beat, and once more, softer | 0.3766 | 16 | 952 ms | -12.0, -30.5 dB | 99 % |
| 21b | `defeat-b` | three falling notes, muffled | 0.2090 | 12 | 1106 ms | -19.4, -28.5 dB | 77 % |
| 21c | `defeat-c` | the quill falls from the hand and rolls to rest | 1.3876 | 17 | 560 ms | -13.3, -30.0 dB | 2 % |
| 22a | `reaction-resonance-a` | a struck fork hums, two tones beating | 0.1993 | 5 | 453 ms | -21.8, -28.5 dB | 0 % |
| 22b | `reaction-resonance-b` | three quick ticks, climbing | 0.5172 | 6 | 261 ms | -17.3, -28.5 dB | 1 % |
| 23a | `reaction-melt-a` | ice cracks, then hisses away | 0.4183 | 7 | 385 ms | -15.4, -28.5 dB | 1 % |
| 23b | `reaction-melt-b` | drops falling fast from melting ice | 0.5164 | 11 | 348 ms | -18.6, -28.5 dB | 0 % |
| 24a | `reaction-steam-a` | quenched: one long hiss | 0.2947 | 2 | 394 ms | -18.9, -28.5 dB | 0 % |
| 24b | `reaction-steam-b` | two puffs of steam | 0.5708 | 4 | 364 ms | -17.1, -28.5 dB | 1 % |
| 25a | `reaction-topple-a` | a boulder drops, and pebbles run after it | 0.5731 | 15 | 406 ms | -12.0, -29.2 dB | 95 % |
| 25b | `reaction-topple-b` | the ground cracks open and rumbles | 0.8381 | 5 | 390 ms | -12.0, -29.5 dB | 66 % |
| 26a | `reaction-wildfire-a` | flames leap over: a rising roar with crackles | 0.5972 | 13 | 404 ms | -20.1, -28.5 dB | 9 % |
| 26b | `reaction-wildfire-b` | first the gust, then sparks fly | 0.4927 | 21 | 388 ms | -18.9, -28.5 dB | 3 % |
| 27a | `reaction-electrocute-a` | a dry, crackling buzz | 0.7997 | 12 | 274 ms | -12.0, -30.3 dB | 4 % |
| 27b | `reaction-electrocute-b` | one whip crack, humming after | 0.4545 | 4 | 300 ms | -12.0, -32.2 dB | 10 % |
| 28a | `reaction-flash-freeze-a` | frost shoots across: a glassy crackle, climbing | 0.4474 | 17 | 300 ms | -20.4, -28.5 dB | 5 % |
| 28b | `reaction-flash-freeze-b` | ice closes with two thick cracks | 0.7309 | 6 | 232 ms | -12.0, -32.0 dB | 2 % |
| 29a | `reaction-purify-a` | one small, clear bell | 0.2217 | 6 | 471 ms | -22.8, -28.5 dB | 0 % |
| 29b | `reaction-purify-b` | two notes opening, one after the other | 0.3007 | 5 | 489 ms | -21.9, -28.5 dB | 0 % |
| 30a | `reaction-devour-a` | the air is sucked in and gone | 0.3764 | 6 | 394 ms | -16.6, -28.5 dB | 89 % |
| 30b | `reaction-devour-b` | two bites, snap and snap | 0.7589 | 8 | 213 ms | -12.0, -32.3 dB | 81 % |
| 31a | `reaction-overgrowth-a` | roots creak up out of the earth | 1.1329 | 11 | 358 ms | -13.1, -28.5 dB | 31 % |
| 31b | `reaction-overgrowth-b` | leaves shoot up, and a twig snaps | 0.3677 | 16 | 302 ms | -12.0, -30.9 dB | 1 % |
| 32a | `reaction-exsanguinate-a` | four dull beats, faster and faster | 0.5893 | 16 | 487 ms | -12.0, -28.8 dB | 96 % |
| 32b | `reaction-exsanguinate-b` | a long, low sigh, falling | 0.4170 | 2 | 390 ms | -18.3, -28.5 dB | 91 % |
| 33a | `reaction-blood-harvest-a` | a scythe sweeps through dry stalks | 0.3770 | 13 | 385 ms | -19.0, -28.5 dB | 2 % |
| 33b | `reaction-blood-harvest-b` | two warm pulses, the second stronger | 0.2284 | 12 | 495 ms | -15.5, -28.5 dB | 73 % |

They are in `work-battle-sounds/candidates/<sound>-<letter>.json`, and each patch is also inside the listening page, `work-battle-sounds/battle-sounds.html` (one file, 4.49 MB, for a phone; its
`<script id="patches">`), so they outlive the scratch folder once the page has been sent. The page plays everything 10 dB louder than the game at its first start, the same for all, and says so;
its fight is a real one, recorded from the rules, the stage and these thinning rules (seven blows, a potion, two falls), with the picked letters. On the PC they are heard at the game's own level with
`Tools/Scripts/play-sounds.sh --candidates <folder of candidates> [hit-blade …]`.

**Choosing is pasting the page's answer:** `work-battle-sounds/choose.sh <checkout> 1a 2c 3a … 33a` ("17 none" is silent; `all=a` for those not named). It copies the patches to
`Assets/Audio/effects/`, puts them into `SoundNames.All` (and "none" into `BattleSilent`), brings up to date the tests that count the sounds and say how long each may last, makes `audio.pak` and
`data.pak`'s check file, renders them in Chromium as their fixtures' goldens, captures the editor's `preview-effect` again (its list gets longer) and runs the tests concerned. It commits nothing, and is meant to work with the towns' six
(GM6 C7) in already or not. Tried from end to end once with A everywhere, then taken back: 326 of 326 tests in Statventure.Tests and 43 of 43 in Statventure.Game.Tests. A "none", other letters and the towns' six already in were tried
only on copies of the source files, read and not built. By hand: the table of the chosen in `Docs/Audio.md`, "The game's sound effects", its counts there, and this entry.
A sound the user wants otherwise ("like 2b but softer") is changed in its candidate's file first.

**Checked.** Nobody has heard them. Rendered by the engine's own graph and in Chromium's OfflineAudioContext: all 87 the same within Chromium's summing order (at most 1.2e-7). Spectrograms of all
looked at. By octave bands and envelope (the towns' measure) the recommended ones are at least as far apart as the nearest two of today's twenty (6.1); of all 87 the nearest pair of two different sounds is `hit-blunt-c` and `step-c` (5.3: wood on wood, 11 dB apart in loudness).
`BattleSoundsTests` (13): each moment's sound and frame, what is silent, what is left when skipped, every weapon type of the data, a fight as heard, a refusal, the thinning, "Speed up", no animations, the hidden
page, a battle without patches; `SoundNamesTests`: the thirty-three, the last twelve the data's reactions. A sound asked for now has its volume and isn't weighed with the player's action (`GameSoundsTests`). Broken on purpose: 91 places, all noticed in the end (four first
showed a missing test, two rules that did nothing were taken out). The page: all buttons play and end in Chromium (Electron); looked at at a phone's 390 and 340 px, light and dark.

**Seams:** a skill's or a spell's sound (GM7, GM8) is a line in `Of`; so are healing, a summon, a rise. An effect (D1–D4) needs none of its own. A longer sound than its beat goes on under the next one.

# "Checks by hand on Linux"

- **D5, the sounds** (once chosen): a fight in Dev Mode with a sword, a mace and a bow among the enemies: each hit falls on its number, the critical one has more weight, the body's fall on the ground. Several enemies at once and "Speed up":
  no rattle, nothing distorted. A refusal still sounds as a refusal. The music stays above it; effects at 100 %: no crackle.

# The table of steps

| D5 | Made and wired 2026-12-24, **87 candidates for 33 sounds, for the user to choose by ear** | L | C4 | made anywhere, approved by ear on a real device |

# Status

- **2026-12-24, D5 made, not chosen** (a cloud session; not heard, not run on Windows or the user's PC): the battle's 33 sounds, two or three candidates each, and their wiring.

# Open questions (built as the first answer; asked with the page)

1. Which candidate for each of the 33: A everywhere is the recommendation; "none" is an answer.
2. The twelve reactions: **each its own (built, GM5-3)** / six pairs (melt with steam, wildfire with electrocute …) / the page's twelve wait until GM7.
3. A critical hit: **a layer over the weapon's own hit (built)** / a sound of its own in place of the hit. `BattleSounds.Of`.
4. Steps on the dash and the landing: **both, very soft (built)** / the way in only / none.
5. A blow on somebody who guards: **as any other (built)** / a shield's knock under it. It would need the rules' word that the guard took something.
6. All eight traps: **one sound (built)** / by kind (jaw, rune, smoke …).
7. "Speed up" and no combat animations: **what came of it, thinned (built)** / silent / only falls, victory and defeat.
8. Healing, a summon, somebody raised: **silent until GM7's and GM8's sounds (built)** / a soft sound for healing now.
9. Left and right: **everything from the middle, as the interface (built)** / a little to the side where it happens.
10. The end's sound: **.3 s after its banner, once the last one is down (built)** / with the banner.
