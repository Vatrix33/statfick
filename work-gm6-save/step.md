# The save, version 4 (GM6-202): text for the docs

Each part below says where it goes. "Where the docs say otherwise now" at the end names every place that is out of date with it.

## For Combat.md, after step A11's text (its list "What is left once the save has version 3 (GM4's B3)" goes)

### The battle in the save (GM6-202, 2027-01-01)

A character left in a battle is in it when they are opened again, as they left it: whose turn it is, what lasts on whom, the log's last 20 lines, the target chosen, a question that waits, rewards not taken yet.

- **Where.** `save.game` version 4, field 5 `battle` (`battle.state?`), none by default. Version 3 is frozen (`SaveGame.V3`) and upgrades with none. `BattleState` is compared by what is in it (its binary form), so that two saves are.
- **When it is written.** `GameSession.SaveBattle(page)` writes the hero and the battle in one `Change`, after everything the rules did (`BattleScreen.Went`). `LeaveBattle(takes)` sets the field to none in the `Change` that gives the spoils, also where nothing is taken: no save has
  both the spoils taken and still to be taken. A target chosen is only remembered (`KeepPage`) and written with the next action, as the character is left (`Leave`, which closing the program calls) and in a character file (`Export`).
- **The sheet after a battle.** Once a battle is over the sheet can be changed while its result still waits. So leaving and exporting write the battle and the page, not the battle's hero again: the save's hero has been the battle's since the last action, and may be more by now.
- **The rules** of a battle are the session's (`GameSession.RulesOfBattles()`, made once of `GearRules` and `BattleElements.Read`); the screen asks it. `BattleRules.Weather` is set there.
- **Opening.** `GameSession.Corrected` (a slot, a backup and a character file all go through it) corrects the battle with these rules, for the save's own hero, and takes the hero's sheet out of it again. A battle that can't go on, whose hero isn't there, is an enemy or was called by somebody, or that
  the record's checks refuse is dropped; the log says `… : the battle can't go on, it is dropped`, of one that was put right `… : the battle corrected as the old game did`. The character opens all the same, and the file keeps what it had until the next save.
  Where the data can't be read there are no rules: the battle stays in the save as it is, through changes and leaving, and the character opens without it.
- **A character file** whose battle names what the data doesn't know (a spell that waits and would put on a status whose mod is gone) opens: what is unknown does nothing in the battle. The hero's look is held to the data as before.
- **A battle no save takes** is fought all the same: if its record's checks find something (only data nobody checked can bring it in), every action saves the hero alone and the log warns (`the battle can't be saved: …`). Opened again, the hero is in no battle, as the last action left them.
- **HP and Mana** are held to the sheet's maximum only out of a battle: a battle's own may be higher.
- **The page.** `BattleScreen` listens to `Session.Opened` and calls `Reopen(save.Battle)`. Should that fail where there are rules, the field is cleared by `LeaveBattle()`. A hero without a race or a look (only a file written by hand has one in a battle) is finished first; the battle waits for the next opening.

Of the list: **done as written:** 1 (the field), 2 (`SaveBattle` and `LeaveBattle`), 3 (corrected before the checks, by the session's rules, kept without them), 4 (`Reopen` on `Opened`, the field cleared, the target chosen last), 5 (when it is written), 8 (the hero's sheet corrected first) and 9 (HP and Mana held only out of a battle).
**7 is as it was:** a companion's sheet is in the battle's record until the save has them (GM11); `BattleRules.Classes` is asked for the sheet that was opened, and none gives it yet (GM8). **6, the weather, is the next step's.**

**From now on `battle.state` and every record in it are a part of saves.** Until this is on `main` nobody has a save of version 4, and their version 1 can still be recorded anew. From then on a new field or a new kind of what lasts on somebody raises the version of its record, the old one frozen with its
`Upgrade()` (GM7-P12's "one version 2 agreed for all of them" for the rest of GM7). A layout recorded anew at the same version would leave players with files that say one layout and hold another; where a field was renamed or has another type, the whole file of a character who is in a battle couldn't be read, not only the battle. The same holds for `town.state` and what is in it (GM8's and GM10's counts are version 2).

## For Towns.md, after "What is left of A7, A8 and B5 …" (its "B3, the save" goes)

### The towns in the save (GM6-202, 2027-01-01)

- **Where.** `save.game` version 4, field 6 `towns` (`town.state?`), none for who never was in a town. `SaveGame.Corrected` corrects it (with the items' rules what a mod no longer has goes off the shelves, without them only counts and doubles), and the log has a line of its own: `… : the towns' goods,
  recipes or counts corrected`.
- **`TownShops`** takes its `State` from the save as a character is opened, and the hour (`Minutes`) from the save's world; a character without a world has a new hero's 08:00.
- **One change.** `TownShops.Keep(hero, change)` writes the hero, the towns and, for the carriage, the world in one `Change`: what is paid and what is got.
- **Goods that were only looked at** are written too (fault T 1), by themselves right after the window is drawn (a microtask); the windows aren't drawn again for it (`TownShops.SavesGoods`), or the line "New goods …" would go at once.
- **`world.state` version 2** has field 15 `lastRestKm`: the kilometres travelled as the hero last rested or camped, none for who never did; held to 0 … `km`. `WorldState.Rested()` ends the journey and sets it: one function for the inn and for a camp, as in the old game (held to the oracle's `restedAt`, 9 rests and 19 camps).
  Nothing calls it yet: resting comes with the map (D1).
- **The carriage.** With a world in the save the General Store sells the Horse Carriage: `world.carriage` owned, not driven, waiting nowhere (`new WorldCarriage()`), in one change with the 5 Platinum. "Owned" comes from there. "Not sold yet" is left for a save without a world (the world's data can't be read).
  `ICarriage`, `TownShops.Carriage` and the tests' `ShopWindow.Horse` are gone.

Of "B3, the save": 1 to 4 are done as written (4 by writing after the drawing), 6 too (`town_runs` opens the game again and asks for the goods, the pack and the purse); of 5 the field, its bounds and the function are there, the map's part (calling it after a night) is D1's.

### What of "C1, the clock" and "D1, the map" is connected, and what D1 has to do

Connected: the hour of the shops is the world's as a character is opened (every world says 08:00 of day 1 until the clock runs, so nothing looks different), and the carriage is the world's. `ShopPlace.Of(continent, world, classes)` says which settlement the hero stands in (its region, castle city or not, Nocturne
Keep's Vampiric goods; none on the road, in the open, or before a gate that doesn't let them in). It is made and tested, and **not called**: every hero stands in Alderkeep, so Dev Mode's commands would open Alderkeep's shops instead of the made-up town's "Nowhere", and the shops would seem to be where the map isn't yet.
What a player sees today stays: the shops open in Dev Mode only, in "Nowhere"; its goods are in the save as any settlement's and go with their twelve hours.

What D1 has to call:

1. **Place:** `TownShops.Place = ShopPlace.Of(Session.Continent, Current.World, classes)` as a character is opened and after every step of a journey, with `RoomFamily` from the region's record (GM6-151, GM6-157); null on the way lets the rooms' pictures go. Who has the Vampire's class comes with GM8.
   In Dev Mode `Place` gives the made-up town where there is none: for the map's own buttons ask `ShopPlace.Of`, not `Place`.
2. **Hour:** `TownShops.Minutes = world.Minute` after every step of the clock that was saved. New goods, the open window's line and the rooms' light follow.
3. **Busy:** `TownShops.Busy` is `session.InBattle` today (`StatFickGame`); add `clock.Busy` and GM10's waiting encounter, and set it anew as a journey or a trip begins or ends.
4. **The buttons:** draw `TownButtons.Shown(...)`, register `TownButtons.RestCommand` and `CampCommand` and their keys, `TownButtons.Arrived` as a journey ends, the rules for `map.css` (the list above).
5. **A night:** where `Rested.Refusal` is null, one `Change` with the hero, the companions and `World = world.Rested()` (no journey any more, `lastRestKm`), for the inn (600 minutes) and for a camp (480) alike; only then let the minutes pass. `WorldClock` has no method for that yet: it has to say a new day once and
   the shelves' window. An undead companion isn't healed by these hours either (GM6-99).
6. **Every save of the clock** raises `Session.Saved`: the sheet, the pack, the catalogue and an open shop are written anew each time. With a save every idle minute they should look only when the hero (or the towns) changed.
7. **The carriage's switch** at the top right of the map (`World.Carriage.On`), which the shop's words already speak of.
8. **Battles met on the map:** `EnterBattle` is as it was; the save has the battle from its first action on. A character opened in a battle shows the battle's page, whatever page (sheet or map) the opening showed before. The journey stays in the world as it stood, so the clock has to stand for a battle that
   waits in the save without its rules too (`Current.Battle`, not only `Session.Battle`).

### What a player sees changed

- Closing the game, leaving to the start screen or opening another character in the middle of a battle no longer ends it: the character opens in it again (GM5-2). A character file (Save character …) holds the battle too.
- The shops open in Dev Mode only, as before. Their goods, the recipes learned and the counts are still there after a restart.
- The General Store sells the Horse Carriage (5 Platinum), where it said "Not sold yet" (GM6-202). It can't be driven before the map has its switch (D1).
- **Dev Mode's shops have the same goods at every start now.** They were drawn anew each time; now they are the save's, and until the clock runs (D1) it is 08:00 of day 1 at every opening, so their twelve hours never end.

#### Checks by hand on Linux (for the lists of that name)

- **Combat.md, a battle left and gone on with:** Dev Mode on, a character, the Combat tool: three goblins, Guard. Close the window in the middle of it; start again, Continue: the same battle, the same target, Action Points and turn order, the log's lines in its history. Win it, close the game before
  the rewards are taken, start again: they are offered once more. Take them, start again: the sheet, and the items there once.
- **Towns.md, goods that stay:** Dev Mode on, `--run continue --run open-shop=blacksmith`; buy something; the same again: the same goods, what was bought sold out. In the General Store buy the Horse Carriage (5 Platinum): "Owned", after another start too.

## What was found

- **The sheet after a battle would have gone back.** Written plainly ("leave = write the battle and its hero"), leaving would have undone what was changed on the sheet between the battle's end and its result being closed. Leaving writes the battle only.
- **The goods and the line above them.** Saving drawn goods redrew the shop's window, and its line "New goods …" went in the same instant; the windows now leave out the redraw where only the goods they show were saved.
- **Two equal battles weren't equal.** Records with lists compare them by reference, so every opening would have said "corrected"; `BattleState` compares by content.
- **The log said "numbers out of range" for a correction of anything in the save.** Each part (hero, towns, battle, world) has its own line now and compares only itself.
- **A character file was refused for its battle** when a spell waiting in it named a status whose mod is gone: the whole character, with "That file is not a valid character save". Only what the hero is made of is held to the data now.
- **One thing in a battle that no save takes would have stopped the game** at every action, the hero unsaved (`Change` refuses the whole): the hero is saved without it.
- **The last character's hour** stayed for one opened after them who has no world.
- **One file of the items' data that can't be read stopped the game as a character was opened**, where that character (worn) or a shop's shelf had a piece of its type: a staff or a wand whose type's file is broken or gone (`ForgeRules.DecodeCaster` looked it up
  and threw). It was so before for what is worn; the shelves in the save made it likelier. `ItemRules.Get` gives none now, as for any other id nobody knows: theirs stay in the pack as "Unavailable", the shelves go without them (`GameSessionTests.ACharacterOpensWhereATypeOfItemsCantBeRead`).
- **The end-to-end run's battle that is shown** left one that isn't over, and its second part went on with that one (5 of 55 checks of `battle_runs` failed). It puts the save back to what it was before now.

## For World.md, "B3: the world in the save" (and its list "What a later milestone does …")

`save.game` is at version 4 (fields 5 `battle`, 6 `towns`), `world.state` at version 2 (field 15 `lastRestKm`); the next free numbers are 5 with field 7, and 3 with field 16. The list's recipe was followed as it stands. Two things to add to it:

- A part with lists that can't compare itself field by field may compare by its binary form (`BattleState`).
- `GameSession.Import` holds the save to the game's data without its battle: a part that names things of mods may go the same way, when what is unknown does nothing in it.

"Keep to that: never put back a `SaveGame` that was read before" holds: `SaveBattle`, `LeaveBattle`, `TownShops.Keep` and its `SaveGoods` change only their own fields in the save they are given.

## Where the docs say otherwise now

- **CLAUDE.md** (engine), "An open character always has a world": `save.game` is at version 4.
- **Foundation.md:** 634 (the parts of the save: after "GM4's part (the world) is version 3" comes GM5's and GM6's, the battle and the towns, version 4).
- **Combat.md:** 293 ("it counts once the save holds the battle": it does); 626 and 1655 (A11's rows: nothing is left of it); 684 and 711 ("in the save after B3": done, `GameSessionBattleTests`, `battle_runs`); 1357 (`BattleScreen.State()` is gone, `GameSession.SaveBattle` makes the state; `Reopen` is called by the page itself);
  1367 to 1384 (the list: see above; point 6 is the weather's, its place is `GameSession.RulesOfBattles()` now; the random player no longer puts the hero back by hand); 1391 ("no save file holds a battle yet").
- **Towns.md:** 285 f. (GM6-202: done but for the weather's numbers; the PC's session may change the save's format once those are in); 445 (A8's field); 452 (B2's "Owned"); 959 f., 1004 and 1056 (the seams: goods, recipes and counts are the save's, `ICarriage` is gone); 1157 (goods are looked for after a start; the
  recipe and the counts are held by `TownShopsTests`); 1291 ("Not sold yet": only without a world); the list from "B3, the save." (done), its "D1" point 3 (one change with `World.Rested()`).
- **Magic.md:** 349 f. (GM7-P12: a save holds a battle now, see above), 444, 509, 616 f., 805 to 807, 823 and 2244 ("nothing stores a `town.state` yet": it is stored now, so Keen Harvest's count is version 2).
- **World.md:** 661 (`save.game` version 2), 862 ff. (`world.state` version 1; "the kilometres at the last rest GM6"), 2383 ff. (version 3, its table), 2475 ("the kilometres at the last rest (GM6)" isn't carried over), 2519 to 2541 (the shops' seams: done), 2553 ("A character left in a battle opens without it"), 2940 ff. (`Minutes` is set as a
  character opens already).
- **Engine-Plan.md:** 79 and 80 (GM5 and GM6 "wait for GM4": the battle and the towns in the save are done), 6295 and 6306.

## What holds it

- **Of the save's format:** `LibraryRecordLayoutTests` (the layouts of `save.game` 4 and `world.state` 2; the fixture `save.game/ser-alrik-fighting` in both forms, Ser Alrik on a journey, in a battle, with shops looked into; the fixtures of versions 1 to 3 are
  byte for byte what they were and open with everything kept), `SaveGameTests` (version 3's upgrade, what makes two saves equal, the towns corrected), `WorldStateTests` (version 1's upgrade, the bounds of `lastRestKm`, `Rested`), `OldRestTests` (the oracle's `restedAt`),
  `WorldStateOracleTests` (an old save's `lastRestKm` read as the old game reads it).
- **Of the battle in it:** `GameSessionBattleTests` (every action is in the file with its hero, in one save; the target chosen last; the sheet after a battle; the spoils in one save with the end; five battles that can't go on, each dropped with nothing else; one put right; a file that names what is
  gone; one no save takes; a hero not finished; data that can't be read, twice; a page that can't open it; a world made later), `BattleReopenTests` (the page as it was, now through the character's own file in another run of the game).
- **Of the towns:** `TownShopsTests` (goods only looked at are there again, each thing a shop does is one save of hero and towns, every character has towns of their own, the hour, the window isn't written twice, where the hero stands), `ShopScreenTests.TheCarriageIsBoughtOnce`,
  `GameSessionTests` (version 3's file from beginning to end, the towns corrected with a line of their own, a type of items that can't be read).
- **The random player** leaves and opens the character by the session now, as the game does, and by whatever way it comes to it: whoever was left in a battle must be in the same one again (`PlayRules`, "end"). It no longer puts the hero back by hand. Ten minutes of it (158 games, 9,303 steps, 21 battles opened again and 10 left) found nothing.
- **The real program** (`end_to_end.py`, a build of this tree, not a package): `town_runs` 71 of 71 checks (the goods of the smith and the tailor are the same piece for piece in the next start's save; the hero is back in the battle the shop was shut by, and no shop opens), `battle_runs` 60 of 60 (two goblins,
  one felled, the game closed; opened again, one blow more wins against both). Two pictures of a battle left and opened again were compared by eye: the same figures with the same weapons in the same places, the same bars, turn order, target and Action Points.
- **Broken on purpose:** 79 rules one at a time (the two changed records, the save's upgrades and corrections, the session, the battle's page, the towns, the carriage, the place, the item whose type is gone): all noticed. Three weren't at first and have a test since: a battle the page can't open
  stays in the save, a new world costs the towns, goods saved twice. The random player's rule about a battle opened again was given another battle and noticed it.
- **Run:** the tests this touches, on the cloud's lavapipe: 2,260 of 2,261 of the game's (the one is `PickerScreenTests.ASaveThatCantBeWrittenSaysSo`, which can't pass as root), 40 of 40 of the editor's on the game's library.
  The editor's 4 `GamePartTests` weren't run: they copy the packs four times, 6.3 GB at once, and the cloud's disk had 7 GB for everybody (a first run of all the editor's classes together filled it). Not run either: the whole suites, a GPU, Windows, a real package, `game_runs`, `hero_runs` and `gear_runs` of `end_to_end.py`.
- **What a save in a battle costs:** 1,500 bytes against one enemy and 23,000 against fifty; writing it after an action takes the processor 5 to 8 ms (Debug, on the cloud's busy computer), about what the hero alone takes.

