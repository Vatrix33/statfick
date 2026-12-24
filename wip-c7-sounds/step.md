# For `Docs/Game/Towns.md`, "How it works", after step B4

### Step C7: the towns' sounds (2026-12-24; made and wired, not chosen yet)

**The list** (GM6-2: the full set, all new). One sound for each thing that is done, none for what has one:

| Moment | Sound | Why |
|---|---|---|
| Something bought or sold (one, a row's all, all non-favourites), the carriage, a recipe learnt | `coins` | Coins change hands each time; whether they come or go is in the message and the purse. Heard often, so 3 dB softer, its pitch ±3 % by chance |
| A shop entered, all four | `shop-entered` | **In place of `ui-open`**: one goes through a door, and one action makes one sound |
| A piece laid on the anvil | `piece-laid` | |
| A reforge paid and done | `item-reforged` | Its own rather than `item-forged` (one hammer strike, Dev Mode's catalogue): the user wants all new, and this is the anvil's great moment |
| An ingredient laid in a box; a recipe's three at once | `ingredient-added` | Once for the three. Heard often, so as `coins` |
| A brew | `potion-brewed` | The bubbling and its end in one sound of at most 1.2 s, as long as the pot bubbles; one voice, so the next brew takes over from the last |

Kept as they are: a shop left (`ui-close`), every refusal (`ui-refused`), tabs, parts and options, a piece taken off the anvil, an ingredient taken out and
"Clear" (`ui-press`), the question before a favourite is sold (`ui-open`, `ui-close`). New goods arriving in an open window are silent: nobody did anything.

**The wiring.** `SoundNames` has the six and the list `Towns`; `GameSounds.Weight` gives them 5, as the gear's five, so each is heard instead of the click or the
window it comes with. `ShopScreen` and `ApothecaryScreen` ask for `ShopEntered` when they open; their `Answer(message, done, sound)` asks for the thing's sound when it is done
and for the refusal's when not. `AnvilTab` asks for its two itself, so a later shop with an anvil (the Institute, Hearth Home) has them. **Until the patches are in `audio.pak`
these six moments are silent** and say so once each in the log ("no patch at audio/effects/coins in the data, skipped"): nothing else is heard in their
place, neither the click nor `ui-open`. So the wiring's commit goes into a build together with the chosen sounds, or that build's shops are quieter than the last one's.

**The candidates**, made and judged as GM1's, GM2's and GM3's (`Docs/Audio.md`, "The game's sound effects"): each an effect patch, levelled to a mean of the K- and A-weighted
loudness of −31.5 dB over the loudest 100 ms at the first start's effects 60 % (`coins` and `ingredient-added` −34.5); each over within 0.3 s, the brew within 1.2 s.
A is the recommended one. In the table: the patch's level, its layers, when it ends, then peak, RMS and mean loudness; and how much of its energy lies under 350 Hz (a phone's
speaker loses that).

| Candidate | What it is | Level | Layers | Ends | Peak, RMS-100, mean | Low |
|---|---|---|---|---|---|---|
| `coins-a` | two coins laid on the counter, the second rings a little longer | 0.1217 | 10 | 286 ms | −23.4, −38.7, −34.5 dB | 10 % |
| `coins-b` | a leather purse: a short, muffled jingle | 0.2666 | 11 | 236 ms | −25.3, −38.7, −34.5 dB | 1 % |
| `coins-c` | one coin dropped, dancing until it lies still | 0.1872 | 19 | 266 ms | −21.3, −38.9, −34.5 dB | 8 % |
| `item-reforged-a` | two hammer strikes, the second lighter, with a short ring | 0.2123 | 10 | 294 ms | −16.6, −34.2, −31.5 dB | 23 % |
| `item-reforged-b` | a rivet set: three quick, dull taps | 0.5089 | 8 | 277 ms | −16.7, −33.3, −31.5 dB | 3 % |
| `item-reforged-c` | quenched: a tap, then hot iron hissing in water | 0.2339 | 4 | 281 ms | −22.5, −35.5, −31.5 dB | 2 % |
| `piece-laid-a` | set down on the iron: one dull clank | 0.3321 | 6 | 136 ms | −15.6, −32.4, −31.5 dB | 47 % |
| `piece-laid-b` | slid over the iron until it lies: a scrape and a knock | 0.4935 | 5 | 209 ms | −14.0, −30.9, −31.5 dB | 76 % |
| `piece-laid-c` | clamped tight: three quick clicks and a thud | 0.4777 | 10 | 249 ms | −14.7, −30.6, −31.5 dB | 76 % |
| `ingredient-added-a` | a dried herb dropped into a wooden bowl | 0.2933 | 5 | 141 ms | −19.8, −36.3, −34.5 dB | 2 % |
| `ingredient-added-b` | it falls into water: a low plop | 0.2687 | 4 | 179 ms | −22.4, −34.1, −34.5 dB | 64 % |
| `ingredient-added-c` | ground in the mortar: one turn of the pestle, a tap of stone | 0.4329 | 8 | 223 ms | −19.9, −38.4, −34.5 dB | 3 % |
| `potion-brewed-a` | lively small bubbles as long as the pot bubbles, then the cork | 0.2292 | 27 | 1172 ms | −24.5, −32.2, −31.5 dB | 1 % |
| `potion-brewed-b` | a thick brew boiling slowly: few, deep bubbles, then a touch of glass | 0.2511 | 20 | 1191 ms | −21.6, −28.7, −31.5 dB | 87 % |
| `potion-brewed-c` | filled into a flask, five rising glugs, and corked | 0.3041 | 14 | 607 ms | −21.5, −32.7, −31.5 dB | 21 % |
| `shop-entered-a` | the little bell over the door, struck twice | 0.1904 | 11 | 298 ms | −22.3, −35.6, −31.5 dB | 1 % |
| `shop-entered-b` | the latch lifted, and a short creak of the hinge | 0.6147 | 5 | 295 ms | −15.7, −31.7, −31.5 dB | 68 % |
| `shop-entered-c` | a heavy wooden door falls shut, and the latch catches | 0.2816 | 8 | 219 ms | −12.7, −29.1, −31.5 dB | 87 % |

They are in `work-sounds/candidates/<sound>-<letter>.json`, and each patch is also inside the listening page, `work-sounds/towns-sounds.html` (one file, 1.97 MB, for a phone),
so they outlive the scratch folder once the page has been sent. The page plays everything 10 dB louder than the game at its first start, the same for all, and says so. On the PC they are heard
at the game's own level with `Tools/Scripts/play-sounds.sh --candidates <folder of candidates> [coins …]`.

**Choosing is naming letters:** `work-sounds/choose.sh <checkout> coins=a item-reforged=a piece-laid=a ingredient-added=a potion-brewed=a shop-entered=a` (all six). It copies the
patches to `Assets/Audio/effects/`, puts `Towns` into `SoundNames.All`, brings up to date the tests that count the sounds (20 → 26, 138 → 144 entries; the brew may last 1.2 s, the
others 0.3), makes `audio.pak` and `data.pak`'s check file, renders the six in Chromium as their fixtures' goldens, captures the editor's `preview-effect` again (its list has six
rows more) and runs the tests concerned (272 and 42; their results are in what it prints, a failed one doesn't stop it). It commits nothing. Tried twice and taken back: with all
A by hand, and by the script with 1b 2c 3b 4c 5c 6b, every test passing. What stays by hand: the table of the chosen in `Docs/Audio.md`, "The game's sound effects", its counts there (118 + 26
records), and this entry. A sound the user wants otherwise ("like B but softer") is changed in its candidate's file first; one the user wants none of needs its call and its name taken out.

**Checked.** Nobody has heard them. Rendered by the engine's own graph and in Chromium's OfflineAudioContext: all 18 the same within Chromium's summing order (at most
5.96e-8), two to the last sample. No two sounds are alike by octave bands and envelope: the nearest pair is farther apart (7.7) than the nearest among today's twenty (6.1). `TownSoundsTests`
(6): what is heard at each moment in the three windows, once, and the refusal's sound when it is refused; `SoundNamesTests`, `GameSoundsTests`: the names, the weight, each alone over
its click, and silence with one line in the log while there is no patch. Broken on purpose: 39 places, 38 noticed; the other can't be heard (a second sound given to the anvil's
answer: a reforge has already asked for its own, of the same weight). The page: all 27 buttons play and end in Chromium (Electron), and I looked at it at a phone's 390 and 340 px, light and dark.

**Worth knowing.** A window closed while the pot bubbles doesn't stop the sound; it runs out within 1.2 s (an effect can't be stopped). `coins` could serve the inn's 25 Silver (A7) too.
A potion drunk in the pack (B5) has no sound of its own here.

# "Checks by hand on Linux"

- **C7, the sounds** (once chosen): `open-shop=general`: the door, not a window's rustle; buy a few things quickly, sell one, sell a row, each one jingle. `blacksmith`, "Reforge": lay a piece on
  the anvil, reforge. `apothecary`, "Brewing": lay three in, brew: the sound ends as the pot comes to rest. A refusal still sounds as a refusal.

# The table of steps

| C7 | Made and wired 2026-12-24, **three candidates each for the user to choose by ear**: coins, anvil (a piece laid, a reforge), cauldron (an ingredient, a brew), door | M | B2, B3, B4 | made anywhere, heard on the PC |

# Status

- **2026-12-24, C7 made, not chosen** (a cloud session; not heard, not run on Windows or the user's PC): 18 candidates for six sounds, and their wiring.

# Open questions (built as the first answer; asked with the page)

1. Which candidate for each of the six: A everywhere is the recommendation.
2. A shop's door in place of the window's rustle: **yes (built)** / no, the rustle stays and there is no door / the door at the first shop of a visit only. In `ShopScreen.Open`, `ApothecaryScreen.Open`.
3. Buying and selling: **one sound (built)** / two, paying and being paid. In `ShopScreen`, `ApothecaryScreen` (`Sell`).
4. A reforge: **its own sound (built)** / today's `item-forged`. In `AnvilTab.Reforge`.
5. A recipe learnt: **coins (built)** / a page's rustle of its own. In `ApothecaryScreen.Learn`.
6. Leaving a shop: **as every window, `ui-close` (built)** / the door again.
