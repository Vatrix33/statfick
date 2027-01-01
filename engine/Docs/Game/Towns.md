# Towns: the shops, the Apothecary and resting (GM6)

The game's sixth milestone (`Docs/Game-Plan.md`, GM6): the Blacksmith, the Tailor, the General Store and the Apothecary in
every settlement, the reforge anvil, brewing, resting and camping, the 71 consumables, 56 ingredients and 62 recipes, and
the rooms the shops are in.

Written on 2026-12-23 (docs only) from two surveys made that day: `Survey/towns-trade.md` (shops, money, stock, the anvil,
resting, the windows, the rooms) and `Survey/towns-alchemy.md` (the Apothecary, brewing, the data). This document decides;
those describe. Paths are relative to `engine/`. "T 4" is fault 4 of the trade survey, "A 4" of the alchemy survey.

## Decisions

### The go (the user, 2026-12-23)

"Take 2 more agents and start with GM6 while GM5 works." GM6 starts beside GM3's, GM4's and GM5's open work and in a cloud
session, so its first steps are the ones that need neither the PC's GPU, nor Blender, nor GM4's unfinished steps.

### The user's decisions (2026-12-23, the question tool)

- **GM6-1 The rooms, not the recommendation: "Finished pictures".** Pictures made in Blender for each room and time of day;
  nothing in them moves. (Not live 3D rooms.) The user was told that the old rooms never changed with the hour, by a fault. Since
  2026-12-25 fire, sparks, steam and the lanterns' glow are to move (GM6-115), and each time of day has a scene of its own (GM6-164).
- **GM6-2 Sounds: "The full set (Recommended)".** Coins on buying and selling, the anvil, the cauldron, the door; all new,
  approved by ear. (Not coins and cauldron only; not none.)
- **GM6-3 New goods, in the user's own words: "Up the goods cycle from 6 hours to 12. Change at once with a message".** Every
  shop's goods last twelve game hours, and an open shop changes on the spot and says so. (Not kept until the shop is
  closed, the recommendation.)
- **GM6-4 A brewed potion, not the recommendation: "Straight into the pack".** Nothing waits on the cauldron. (Not saved
  there until collected.)
- **GM6-5 Resale: "Never above your own price (Recommended)".** A shop never pays more than the hero would now pay for such a
  piece at the cheapest place that sells it, all discounts counted. (Not a fixed 60 %; not left open.)
- **GM6-6 Earning by brewing: "It stays (Recommended)".** (Not a quarter of the price; not dearer ingredients.)
- **GM6-7 Questions before a sale: "One rule for all shops (Recommended)".** Asked before a favourite is sold, one or many, and
  at "Sell all" when something rare or better is among it. (Not at every "Sell all"; favourites can be sold.)
- **GM6-8 Camping Supplies: "Always have them (Recommended)".** Always on the General Store's shelf, beside the drawn goods.
- **GM6-9 Too poor to rest: "Button off, with the reason (Recommended)".** "You need 25 Silver to rest here."
- **GM6-10 Equal pieces on the anvil: "Two entries (Recommended)".** The worn one and the spare apart; exactly the chosen one is
  reforged.
- **GM6-11 What counts as an item reforged: "Every paid reforge (Recommended)",** companions' gear included. Counted from the
  first town on, for GM8's Smith (5), Mastersmith (25) and Fletcher (3 bows or crossbows).
- **GM6-12 The three cure potions: "Only in battle (Recommended)".** Their text says so, and the pack shows no Use for them.
- **GM6-13 Potions outside battle: "The same rules (Recommended)".** Every healing bonus counts everywhere, and an undead
  companion isn't healed by potions anywhere.
- **GM6-14 The region's rarer ingredients: "Say the true number (Recommended)".** (Not filled up from the neighbours.)

Six that the steps raised, asked the same day:

- **GM6-16 Rest and camp for an undead companion: "The hero's rule for all (Recommended)".** Whom nothing can heal isn't healed by
  resting or camping either, hero and companion alike. (Not the old game's, where the companion was; not rest heals everyone.)
- **GM6-17 An artifact a settlement offers: "Blacksmith's rack (Recommended)".** In an armour's place among the rare offers, as A3
  built it; only a mod's can be one. (Not in the General Store; not never.)
- **GM6-18 Camping Supplies in the General Store: "Last (Recommended)".** Below the goods that change, as A3 built it. (Not first.)
- **GM6-19 Two alike worn at once, on the anvil: "By the hand (Recommended)".** "Your pack · main hand", "Your pack · off hand". (Not
  both "equipped"; not numbered.)
- **GM6-20 A part that makes the reforge cheaper: "The saving and the total (Recommended)".** "−10 Gold · 80 Silver", and what
  the whole reforge costs with it. (Not "0 Silver", as before; not the total alone.)
- **GM6-21 The anvil's list: "Worn first (Recommended)".** Before the spare ones of the same piece, as A5 built it. (Not after.)

Three from step A6 and beside it, asked the same day:

- **GM6-22 The Apothecary's new texts: "Yes, all of them (Recommended)".** Where the old game was silent or gave a wrong reason, the
  words A6 wrote stand (full and empty boxes, three that make nothing, an Undead, a potion that can't be drunk).
- **GM6-23 The Triage Pouch's text: "Drop 'in battle' (Recommended)".** "Healing you receive +10%", as it works everywhere since
  GM6-13; it still says that resting and camping aren't raised. (Not a longer text; not its old one.)
- **GM6-24 "Three recipes you don't know yet": "The true number (Recommended)".** The Apothecary says how many she really has, and has
  her own line when the hero knows all. (Not the old fixed sentence.) For B4.

Eighteen from step B1 and the review of the rules, asked the same day:

- **GM6-25 Goods that change in an open shop: "New goods have arrived." (recommended).** Without the hour. For B2.
- **GM6-26 The header's line, not the recommendation: "A countdown", in "Hours only".** "New goods in 3 hours", in the last hour "New
  goods in less than an hour". (Not the old "Stock refreshes at Day 1 · 12:00"; not hours and minutes.) For B2 and B4.
- **GM6-27 The question before one favourite is sold: "Yes, that sentence (Recommended)".** "This item is favorited. Sell Camping
  Supplies for 40 Silver?"
- **GM6-28 The General Store's traps: "7 in a castle, 4 in a town (Recommended)".** The Camping Supplies take one of the shop's places.
  (Not all eight in every castle city, as A3 had built it by GM6-P7.) The user was told that GM6-3 and GM6-8 replace DG41's six hours and
  its Camping Supplies.
- **GM6-29 "Sell price" in the pack: "What you really get (Recommended)".** With the hero's bonuses, in shops and outside. For B2.
- **GM6-30 Masterworks: "Up to the full price (Recommended)".** GM6-5's limit is for pieces that shops sell. (Not cut like their kind.)
- **GM6-31 The Silver a Treasure Seeker lost: "Mend it (Recommended)".** 15 % on 100 Silver pays 115, not 114.
- **GM6-32 An artifact's details in the General Store: "Once each (Recommended)".** Its picture and its badge. For B2.
- **GM6-33 The Apothecary's details after a sale or a recipe learnt: "Go on to the list's first entry (Recommended)".** For B4.
- **GM6-34 A part's card on the anvil: "Over the window, whole (Recommended)".** Never cut off. For B3.
- **GM6-35 A reforge that leaves the name as it was: "Name the changed parts (Recommended)".** "Empowered Lumium Greataxe was reforged:
  Silver Handle, Iron Pommel." For B3.
- **GM6-36 The cauldron without room: "The pot keeps its room (Recommended)".** Never lower than a least height; the panel scrolls. For
  B4.
- **GM6-37 Shop discounts and recipes: "Yes (Recommended)".** A recipe costs ten times what the potion costs this hero.
- **GM6-38 A mod's recipe with the same three ingredients as another: "The mod check refuses it (Recommended)".** Naming both. A mod
  that wants to change a recipe of the game replaces that one.
- **GM6-39 `lootOnly` on a maker: "It works (Recommended)".** Shops and anvils leave out every maker marked so, not only the Outlaw, and
  "Looted only" names that maker.
- **GM6-40 A mod's potion for the whole party, drunk outside a battle: "One line, with the sum (Recommended)".** "Everyone drinks Round
  for All: +210 HP."
- **GM6-41 A masterwork offered without a whole amount of 1 or more: "Yes, as for artifacts (Recommended)".** The mod check says so, and
  the offer stays off the shelf. (GM3's Q10, no limits on the forge's numbers, isn't about this.)
- **GM6-42 The words of an eaten ingredient's healing: "Say both (Recommended)".** "heals 25 HP + 10% of max HP". (Not only the share, as
  the old words.) Seen with GM8.
- **GM6-43 Why "Sell all non-favorites" can't be pressed: "On the button (Recommended)".** Greyed out, it reads "No non-favorites to sell". (Not a
  text beside it, nor only the tooltip.)
- **GM6-44 The line about the goods with one or none left: "Keep them (Recommended)".** "1 weapon or armor piece is on the racks.", "The racks are
  empty.", and the like in each shop. (Not the old plural with 1 or 0.)
- **GM6-45 The room above a shop at 820 × 600: "When the rooms exist (Recommended)".** It keeps its 90 px for now, though the list then shows barely
  one row; asked again with the pictures of the rooms, C1 to C6. Answered on 2026-12-25: list and details side by side (below).

**The questions of the night of 2026-12-24, answered the same day.** In the night each was built as the first option ("Use my pick for now"; GM6-64 to GM6-67 left as in the old game);
then the user went through a page with all of them: "All as built, except: …". The last column has the answer. What is "changed" was built the same day ("What the answers change").

| | Question (step) | Built in the night | The others | Where | The user, 2026-12-24 |
| --- | --- | --- | --- | --- | --- |
| GM6-46 | The look of Brew and Clear (B4) | in the window's dress, like the menus and "Sell all non-favorites" | the browser's plain grey buttons (old) | `apothecary.css`, `.cauldron-action` | as built |
| GM6-47 | A button that is off at the cauldron (B4) | faint; pressed, it says why; also as a tooltip | the reason on the button, as in GM6-43; it can't be pressed at all (old) | `CauldronPanel.SetOff` | as built |
| GM6-48 | After a brew (B4) | the message, and the pot bubbles for 1.2 s | also the potion shown on the pot for that time (with C3) | `CauldronPanel.Brew`, `PotView` | **changed:** the potion also appears over the pot |
| GM6-49 | The window's new lines (B4) | "You have learned every recipe here. New goods bring others.", "You know all 62 recipes.", "One recipe you don't know yet. …", "Every common ingredient. This region has no rarer ones of its own.", "1 other potion or poison, …", "Sold out" in the details | other words | `ApothecaryMarkup` | as built |
| GM6-50 | How low the pot may get (B4) | 160 px, 108 px in a window up to 700 px high: Brew shows without scrolling | 160 px always, Brew then below the fold in a small window | `apothecary.css` | as built |
| GM6-51 | Inks that can't be read in the old window (B4) | light rarity colours on the dark pot, dark green and red for a recipe's counts on parchment | the old ones | `apothecary.css` | as built |
| GM6-52 | The new total under a part's saving (B3) | "7 Gold · 20 Silver in all" | "Total 7 Gold · 20 Silver"; "then 7 Gold · 20 Silver" | `AnvilMarkup.OptionRow` | **changed:** "Total 7 Gold · 20 Silver" |
| GM6-53 | The price in the message when a reforged piece keeps its name (B3) | not said, as GM6-35 is worded | "… for 18 Gold." at its end | `Anvil.Told` | as built |
| GM6-54 | A part of which only the maker changes, in that message (B3) | "Quenchwood Pommel by Dwarven" | without the maker; every part with its maker | `Anvil.Told` | as built |
| GM6-55 | The line "Becomes …" when the name stays (B3) | shown, as in the old window | hidden; it names the changed parts instead | `AnvilMarkup.Stage` | **changed:** it names the changed parts |
| GM6-56 | The free slot's words while a piece is chosen (B3) | "Choose a piece from the list", for in a narrow window the list is above | "… on the left" (old) | `AnvilMarkup.EmptyStage` | as built |
| GM6-57 | A part whose list is open, with the keyboard on it (B3) | the old ember outline alone | the outline and the keyboard's ring | `shop.css` | as built |
| GM6-58 | The anvil's panel at 820 × 600, about 130 px high (B3) | it scrolls; decided with the rooms, as GM6-45 | a lower room above already now | `shop.css` | as built; since 2026-12-25 side by side, with GM6-45 |
| GM6-59 | A potion's Use during a battle (B5) | grey, "Locked during a battle", as everything else the battle locks | the old words, "In battle, use it from the battle's item menu" | `InventoryMarkup.Use`, `InventoryScreen.Drink` | as built |
| GM6-60 | The details once the last copy is drunk (B5) | those of the item now in its place in the list, which has the focus; the pane's first words when the list is empty | the list's first item, as in the shops (GM6-33); the potion that is gone stays (old) | `InventoryScreen.Drink` | as built |
| GM6-61 | The focus when Use can't keep it (B5) | after the last copy on the row in its place (when the hero is full, Use keeps it: GM6-62); never on another potion's Use, so that a key pressed once too often drinks nothing | on the next potion's Use | `FocusKept.OverRows` | as built |
| GM6-62 | A Use that would do nothing (B5) | grey, the reason as its tooltip (old) | faint but pressable, and it says why, as at the cauldron (GM6-47); the reason on the button (GM6-43) | `InventoryMarkup.Use` | **changed:** faint; pressed, it says why |
| GM6-63 | The sound of drinking (B5) | none but the button's, as in the old game | a cork and a gulp of its own with C7 | `InventoryScreen.Drink` | **changed:** a cork and a gulp |
| GM6-64 | "+10% hit chance" (Hawkeye Drops), "-15%" (Blinding Powder) and some artifacts change Accuracy: 79 % becomes 81 %, not 89 % (A 8, D1) | as in the old game | **recommended:** the texts say "Accuracy"; or the rule becomes true to the text, as GM5-6 did for others | `EffectWords`, the items' descriptions; `WeaponHitPercent` in `Battles/` | **changed:** the texts say "Accuracy" |
| GM6-65 | The pack's and the catalogue's rows say "Consumable · Consumable" of potions, poisons and traps (D1) | as in the old game | **recommended:** "Consumable · Potion", "· Poison", "· Trap"; or the kind alone | `ItemRules.ItemKindLabel` | **changed:** "Consumable · Potion", "· Poison", "· Trap" |
| GM6-66 | A button that turns off under a still pointer shows its reason at once: at the cauldron's lowest row it covers the message about what was just done (D1) | as Chromium does | **recommended:** only after the pointer has moved again; or the cauldron's message elsewhere | the engine's tooltips | **changed:** only after the pointer has moved |
| GM6-67 | The countdown to new goods is in capitals at the three shops and not at the Apothecary's (D1) | as in the old game | **recommended:** no capitals anywhere; or capitals at all four | `shop.css` | **changed:** no capitals anywhere |

**The towns' sounds (step C7, GM6-2), answered on 2026-12-24** (the page with three candidates each: "take recommended"; the five questions on the same page as the others):

- **GM6-68 The sounds: `a` each (Recommended):** two coins on the counter (`coins-a`), a dull clank for a piece laid on the anvil, an herb dropped into a wooden bowl, a lively boil and then the
  cork, the little bell over the door. The sixth, a reforge's own two hammer strikes, isn't used: see GM6-71.
- **GM6-69 Entering a shop: as built,** the door's sound in place of the window's rustle. (Not both; not only at the first shop of a visit.)
- **GM6-70 Buying and selling: "Two sounds", not the recommendation.** (Not one for both.) The second one, chosen by ear on 2026-12-24 (`a`, recommended): a handful of
  coins into the purse. (Not goods set down and one coin; not the counting frame.)
- **GM6-71 A reforged piece: "The forge's sound", not the recommendation:** `item-forged`, as in Dev Mode's forge. (Not a sound of its own.) It is the more exact of two answers: the page of the
  sounds, taken as recommended, had proposed a sound of its own.
- **GM6-72 A recipe learnt: "A page", not the recommendation.** (Not coins.) By ear (`a`, recommended): a page turned, and the quill writes it down. (Not parchment unrolled; not a leaf slipped in.)
  Drinking from the pack (GM6-63) likewise `a`: the cork is pulled, and one gulp.
- **GM6-73 Leaving a shop: "The door", not the recommendation.** (Not the window's closing sound.)

**Fifteen that came up while the answers were built (asked and answered 2026-12-24, on a page; three here).** The user: "All as built, except: GM5-124 b; GM5-133 b; GM6-74 b; GM6-75 b." The third column is what was built before the answer:

| | Question | Built now | The others | Where | The user |
| --- | --- | --- | --- | --- | --- |
| GM6-74 | Rows in the pack that say the same word twice: "Ingredient · Ingredient", "Artifact · Artifact", "Key Item · Key Item" | Leave them | **recommended:** Say it once: "Ingredient" | `ItemRules.ItemWords` | **changed:** once |
| GM6-75 | The label in the details of traps and Camping Supplies | "Consumable" | **recommended:** "Trap" and "Supplies", as the rows say now | `ItemRules.ConsumableKind` | **changed:** "Trap", "Supplies" |
| GM6-76 | At the anvil, before the changed parts | "New: Damascus Steel Reinforcement" | Only the parts, without a word before them · "Changes: Damascus Steel Reinforcement" | `AnvilMarkup.Stage` | as built |

**Three more of the same kind (2026-12-24, asked at once, each answered "(Recommended)"):**

- **GM6-77 The shops' rows call a consumable what the pack does:** "Consumable · Potion", "· Poison", "· Trap", "· Supplies", in the General Store and in the Apothecary's Sell. (Not the kind alone, as on the Apothecary's
  shelves; not "Consumable" for all, as in the old game.)
- **GM6-78 The line under a trap's badge** begins like a potion's: "Trap · 1 AP in battle", and Camping Supplies' "Supplies · Used from the regional map". (Not without the first word; not the old "Consumable · 1 AP in combat"
  and "Travel consumable · …".)
- **GM6-79 An artifact's badge in the pack's details: once,** as in the shops (GM6-32). (Not twice, as in the old game.)

**The questions that had gathered until the morning of 2026-12-25, answered the same day,** together with GM5's (`Combat.md`), on one page: "All as recommended, except: …" (the exceptions are marked **changed**, the user's own words in quotes). "As built": it
had been built so already. What had to be built or painted after the answer is in "What the answers change", 7 to 13.

*Rest, camp and shelves* (steps A7, A8):

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM6-95 | What a rest says when nothing heals somebody, for example an undead companion | "HP and Mana fully restored, but nothing heals Alda." | that only of the hero · always the old words | `RestRules` | **changed:** always "HP and Mana fully restored." |
| GM6-96 | The Rest button when too poor | faint; the reason in its tooltip, and in the status line when pressed | the reason on the button · it can't be pressed | `TownButtons` | as built |
| GM6-97 | The arrival when too poor to rest | "Arrived in Alderkeep. You need 25 Silver to rest here." | always "You can rest here." · only "Arrived in Alderkeep." | `TownButtons.Arrived` | **changed:** only "Arrived in Alderkeep." |
| GM6-98 | A saved shelf with goods on it that are broken or no longer sold | only those go | the whole stock made anew, as in the old game · they stay | `TownState.Corrected` | as built |
| GM6-99 | Do the clock's hours heal an undead companion? | no, the hero's rule for all, as GM6-16 | while travelling, not during a rest or camp · always, as in the old game | GM4's clock | as recommended |

*Shops and pack in smaller windows:*

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM6-140 | A shop's row in a window up to 1,240 px, where a price of three coins ran over the words | price and buttons together, beside the name while the whole name fits, else under it | always under it · one line, the name cut off · one list under the other | `shop.css` | as built |
| GM6-141 | The shops at 820 × 600 with a UI scale over 100 %, where the list was 20 px high at 120 % | the lists keep their height and the window scrolls | as before · the room above goes | `shop.css` | as built; with the rooms GM6-155 has its place |
| GM6-142 | The pack in a small window, where no name could be read | the buttons under the name where it has no room beside them; the list keeps its height, the window scrolls | rows without pictures · the details under the list up to 1,120 px | `inventory.css` | as built |

*Flasks, ingredients and traps* (steps C4 to C6; the user named none to be made again):

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM6-80 | What the goods' pictures are | models the engine draws, turning in the details | finished pictures | `Tools/Models/things/` | as built |
| GM6-81 | A flask's shape | says what it does | its rarity | `flasks.py` | as built |
| GM6-82 | The sign on the label | on all but the ten Health and Mana Potions | on all · on none | `flasks.py` | as built |
| GM6-83 | How a thing stands in its picture | flasks from the front, the others as each looks best | flasks turned as the other goods | `UPRIGHT` in `build.py` | as built |
| GM6-84 | Liquids among the ingredients | in open vessels | in flasks | `beasts.py`, `plants.py`, `blooms.py` | as built |
| GM6-94 | Dust and ash | the heap with a sign of what it comes from | the heap alone | `beasts.py`, `minerals.py` | as built |
| GM6-120 | Signs in the air around a thing (music, cold, light) | yes | none · only from rare on | the slots marked `airy` | as built |
| GM6-92 | The horse carriage | with its horse | the wagon alone | `vehicles.py` | as built |
| GM6-85 | A picture in the pack's details of a potion or an ingredient | yes | none | `InventoryMarkup` | as built |
| GM6-129 | Where it stands in the shops' details | under the name and the badges, as in the pack | over the name, as in the old shops | `ShopMarkup.Detail` | as built |
| GM6-136 | The badges of artifacts and key items touch their picture's frame | a small gap, as potions have it | no gap, as in the old game | `inventory.css`, `.spell-badges + .goods-art` | as recommended |
| GM6-93 | Details for the carriage's row | yes | none | `ShopMarkup.CarriageDetail` | as built |
| GM6-128 | What the General Store opens with | the first ware's details | the carriage's, its first row | `ShopScreen.Render` | as built |
| GM6-121 | A mod's item without a picture | its box with the rarity's glow | a plain flask, herb or trap by its kind | `LiveItemViews.PictureOf` | as built |

*The cauldron and the anvil* (step C3):

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM6-86 | The brew's colour | by what goes in; a recipe the hero knows has its potion's | always green · only by what goes in | `BrewColours.Of` | as built |
| GM6-87 | The cauldron's words | beside the pot | over it | `apothecary.css` | as built |
| GM6-127 | An ingredient laid into a box | lies in the pot at once | falls in with a splash | `PotView` | as built |
| GM6-122 | The cauldron while nothing happens | stands still | simmers all the time the tab is open | `PotView` | **changed:** simmers all the time |
| GM6-88 | What lies on the anvil | the piece itself | the anvil alone | `AnvilTab.ShowPicture` | as built |
| GM6-124 | A new part, chosen but not paid for | the anvil still shows the old one | the new one at once | `AnvilTab.ShowPicture` | as built |
| GM6-125 | Metal armour, which has models only as it is worn | the anvil stays empty | the armour stands beside it on a stand | `AnvilView` | **changed:** on a stand beside it |
| GM6-89 | The anvil's picture | 420 × 150, in low windows 88 high | 160 × 88 | `shop.css` | as built |
| GM6-90 | A reforge | two blows of the hammer with sparks | only sparks · nothing | `AnvilView.Fill` | as built |
| GM6-91 | At the Tailor's | a cutting table | the same anvil | `AnvilTab.ShowPicture` | as built |
| GM6-126 | The Tailor's words | all say "table": "Place a piece on the table" | only the heading | `AnvilMarkup.PlaceOf` | as built |
| GM6-123 | What stops the cauldron's and the hammer's movement | the system's "Reduce motion" | "Combat animations" off too · a setting of its own | `FixtureView.Unmoved` | **changed:** a setting of its own (GM6-165) |

- **GM6-165 How that setting works: "Shop animations" (Recommended)** (asked after the page, 2026-12-25). A box under "Combat animations" in the settings, on at first; off, it stops the simmering, the brewing and the hammer. Whoever has
  "Reduce motion" on in their system sees none of it either way.

*The seven rooms* (steps C1, C2; the question to each: "Is this the one you want?"). The rooms themselves are approved, but the user wants another scene at each time of day:

| | Question | Recommended | The others | The user, 2026-12-25 |
| --- | --- | --- | --- | --- |
| GM6-110 | The town's Blacksmith | yes, as shown | with changes · another direction | **changed:** "A different scene for each time of day. The dusk scene can stay, the other two need to be changed accordingly" |
| GM6-119 | Which Blacksmith | the new one: folds, a coat for the dog, a real tree and a farmhouse outside | the first one | as recommended |
| GM6-116 | Who is in it | smith, apprentice, a farmer (a woman), the dog | the farmer a man · only smith and dog | **changed:** "Changes according to the time of day" |
| GM6-117 | The town's General Store | yes, as shown | plain wood instead of the green paint · with changes · another direction | **changed:** "Same as Blacksmith, scene changes according to time of day. With the general store, the day scene can stay, the others change" |
| GM6-118 | The town's Apothecary | yes, as shown, without an animal | an owl or a toad too · without the patient · another direction | **changed:** "Scene changes with daytime. Here, the day scene stays" |
| GM6-134 | General Store and Apothecary painted again (the dog no longer black by night, faces and floor darker) | the new ones | as they were first | as recommended |
| GM6-130 | The Tailor | yes, as shown | without the customer · with changes · another direction | **changed:** "Scene changes with time of day. Here, day scene stays. Also, the womans neck is too long" |
| GM6-131 | The castle city's Blacksmith | yes, as shown | more visitors · with changes · another direction | **changed:** "Scene changes with time of day. Here, day scene stays" |
| GM6-132 | The castle city's General Store | yes, as shown, with coloured lanterns | lanterns of one colour · with changes · another direction | **changed:** "Scene changes with time of day. Here, dusk scene stays" |
| GM6-133 | The castle city's Apothecary | yes, as shown: the keeper alone | an owl too · an apprentice too · another direction | **changed:** "Scene changes with time of day. Here, night scene stays" |

- **GM6-164 The scenes for the other hours: "These scenes (Recommended)"** (asked after the page, 2026-12-25). The room and the view stay the same, only people, actions and light change; the house folk are the same persons at all three hours. The user sees every
  picture before it goes into the game. In bold the pictures that stay:

  | Room | Day | Dusk | Night |
  | --- | --- | --- | --- |
  | `smithy` | the smith hammers an iron ring onto a farmer's cart wheel, the dog begs | **stays** | he sharpens a sword alone, the apprentice sleeps on the wood pile |
  | `store` | **stays** | a traveller warms his hands at the stove, the keeper lights the lanterns | the keeper counts coins by lantern, the cat sleeps on the counter |
  | `apothecary` | **stays** | a child brings a basket of herbs, she hangs bundles up to dry | she brews alone by the fire, the patient sleeps |
  | `tailor` (towns and castle cities) | **stays,** the customer's neck shorter | the gown is on a dress form, the master cuts cloth, the apprentice sweeps | the apprentice sleeps over the sewing, the master sews on by candle |
  | `armshall` | **stays** | two guards bring in dented shields after their watch | the master quenches a glowing blade in steam, the dwarf polishes a helm |
  | `emporium` | a captain looks through the spyglass, the porter carries crates in | **stays** | the merchant writes in the ledger, the boy sleeps on the crates |
  | `laboratory` | the master teaches an apprentice at the mortar, a messenger waits | the master reads from a great book while the apprentice stirs | **stays** |

- **GM6-166 to GM6-187, the new scenes seen, and what was found while they were made** (a page with the pictures and nine questions, answered through the question tool, 2026-12-25): "All good, except: GM6-169 b “Dog should be asleep”."
  So all scenes are approved but the General Store's night, where the dog is to sleep; it is painted anew for it.

  | | Question | Recommended | The others | The user, 2026-12-25 |
  | --- | --- | --- | --- | --- |
  | GM6-166, 167 | The town's Blacksmith by day, by night | good | change it | good |
  | GM6-168 | The General Store at dusk | good | change it | good |
  | GM6-169 | The General Store by night | good | change it | **changed:** "Dog should be asleep" |
  | GM6-170, 171 | The town's Apothecary at dusk, by night | good | change it | good |
  | GM6-172 to 174 | The Tailor by day (the shorter neck), at dusk, by night | good | change it | good |
  | GM6-175, 176 | The castle city's Blacksmith at dusk, by night | good | change it | good |
  | GM6-177, 178 | The castle city's General Store by day, by night | good | change it | good |
  | GM6-179, 180 | The castle city's Apothecary by day, at dusk | good | change it | good |
  | GM6-181 | The armour on its stand beside the anvil (GM6-125) | good | change it | good |
  | GM6-182 | How fire, sparks, steam and light move in the rooms (GM6-115; nine films) | good | change it | good |
  | GM6-183 | Does "Shop animations" stop the rooms' movement too? | yes, one setting for everything that moves in the shops | no, only the cauldron and the hammer | as recommended |
  | GM6-184 | A click on the open tooltip of a worn piece on the character sheet takes the piece off, as in the old game (it can lie over the buttons beside it) | a click on the tooltip does nothing; only the slot takes the piece off | as in the old game | as recommended. **The sheet is GM3's and GM4's part (the session on the user's PC): handed over, "What waits for others"** |
  | GM6-185 | The shop's line over people's faces in the smallest window (820 × 600) | leave it | hide it in small windows · shorten it there | as recommended |
  | GM6-186 | By day the dog in the town's Blacksmith begs from the apprentice at the door, on a block | yes | at the anvil, smaller and partly behind the lists | as recommended |
  | GM6-187 | At night the hanging lanterns are out in the General Store and the Apothecary, so that one light tells the hour | yes | they burn too | as recommended |

- **GM6-188 to GM6-201, the rooms in the other lands and four small ones** (one page with GM5's and GM7's, with all 84 finished pictures, 2026-12-26): "All as recommended, except: GM6-188 c; GM7-35 b; GM7-41 b; GM7-26 c." With it all 84 pictures are approved.

  | | Question | Recommended | The others | The user, 2026-12-26 |
  | --- | --- | --- | --- | --- |
  | GM6-188 | The shop's line lies over faces in the castle city's Apothecary at 1440 × 900 too: by day over the messenger's brow, at dusk over the top of the apprentice's head (GM6-185 was asked with the words that all scenes read well there) | shorten it to "New goods in 2 hours" wherever it would reach people | hide it in small windows and shorten it in this shop · leave it | **changed:** "Leave it" |
  | GM6-189 | Where the data of what moves in the rooms lies | beside each picture in `rooms.pak`, under the picture's name: a mod that brings a picture brings its movement in the same place | a folder of its own | as recommended |
  | GM6-190 | The General Store's dog sleeps on its rug, which the shop's lists cover | it stays there | beside the shopkeeper, where it shows | as recommended |
  | GM6-191 | The painted counters and shelves in the dark lands | a dark green | oxblood red or plum | as recommended |
  | GM6-192 | The burning mountain before the dark lands' windows | in two shops, the town's Blacksmith's and the castle city's General Store | nowhere | as recommended |
  | GM6-193 | The floor of the dark lands' Apothecary | red and grey squares | two greys | as recommended |
  | GM6-194 | The Tailor in the mountains | blue-white walls and grey boards | the earlier cream | as recommended |
  | GM6-195 to 201 | `smithy`, `store`, `apothecary`, `tailor`, `armshall`, `emporium`, `laboratory` in the desert, the mountains and the dark lands | good | change it | good |

- **GM6-202, who builds what waited for the world in the save** (one page with GM5's and GM7's, 2027-01-01): a battle, the towns' goods and their clock, the carriage that was bought, and the weather's numbers in battle. The recommendation: this cloud
  session builds all of it, now that GM4's B3 is on `main`; until it says that it is done, **the session on the user's PC leaves the save's format alone** (`save.game`, `world.state`, and of `world.weather` the one new field of GM5-202). The others: the PC's session builds it · it waits. **Built 2027-01-01** (the save: "The towns in the save", Combat.md, "The battle in the save" and "The weather's numbers as data"): the format is free for the PC's session again as soon as pull request 27 is on `main` and pulled there.

*The rooms' hours, regions and windows:*

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM6-15 | How many hours for each room (it followed from GM6-1) | three: day, dusk, night; dawn (5 to 6) shows dusk's | four, with a dawn · day and night · only day | `ShopRooms.HourOf` | as recommended |
| GM6-111 | Rooms of the regions' own materials | four families: green lands (oak), desert (sandstone), mountains (granite), dark lands (basalt and bloodstone); 84 pictures, about 53 MB | all nine sets of the old game · one look everywhere | `tones.REGIONS` | as recommended |
| GM6-157 | Which region has which | the list below | another family for a region | the regions' records (GM4) | as suggested |
| GM6-112 | The size the pictures are kept in | 1920 × 1350 | 2560 × 1800 · 1280 × 900 | `pictures.py` | as recommended |
| GM6-113 | The panels in a large window | half the height | 58 %, as it was · clearer panels | `shop-rooms.css` | as built |
| GM6-154 | In a low window | half, but up to 58 % (at most 400 px), so that more rows stay | always half | `shop-rooms.css` | as built |
| GM6-45 | At 820 × 600 (with GM6-58, the anvil's panel) | list and details side by side, the room above them | 90 px of room, one under the other, as before · no room above | `shop-rooms.css` | as built |
| GM6-155 | The same with a UI scale of 125 or 150 % | side by side, the window scrolls over the room | one under the other, as before | `shop-rooms.css` | as built |
| GM6-114 | The line of text over the picture | on a dark strip | as it was · the picture's top darker | `shop-rooms.css` | as built |
| GM6-161 | The keyboard's ring over a room | cream, like the title | the leather's gold · as in every other window | `shop-rooms.css` | as built |
| GM6-162 | "Sold 3 items …" where the whole window scrolls | stays at the window's lower edge on a dark strip | lower lists, so that it fits more often · below the edge, as it was | `shop-rooms.css`, `ShopFrame` | as built |
| GM6-163 | A shop's title that needs two lines | the shadow behind it reaches as low as the title | always 220 px, as it was | `shop-rooms.css` | as built |
| GM6-152 | The hour changes in an open shop | the next picture comes over the last within a second | at once · only when the shop is opened again | `RoomScene` | as built |
| GM6-115 | Does anything move in the rooms? | yes: fire, sparks, steam and the lanterns' glow; people stand still | a still picture | a step after the rooms | as recommended; built 2026-12-25 ("What moves in the rooms") |

  The families (GM6-157; the Summit and the Ancient Battlefield have no shops):
  - *Green lands* (`oak`): the Alder Vale, the Verdant Reach, the Sunward Coast, Stormwake Hills, Gloamfen Marsh, Verdigris Jungle, Mirrormere Basin, the Starpit Plain, the Low City.
  - *Desert* (`sandstone`): the Saffron Expanse, the Deep Desert.
  - *Mountains* (`granite`): the Stoneveil Foothills, the High Stoneveil, the Hollow Tors.
  - *Dark lands* (`basalt`): Cinder Isle, the Crimson Divide, the Bloodstone Coast, Duskpine Forest.

*Technical:*

| | Question | Recommended | The others | Where | The user, 2026-12-25 |
| --- | --- | --- | --- | --- | --- |
| GM6-135 | Where the data of the things' pictures lies | in a pack of its own, each look beside its model | among the items' data | `models-things.pak` | as built |
| GM6-150 | Where the rooms' pictures lie | in a pack of their own, `rooms.pak` | in `ui.pak` · one pack for each family | `make-rooms-pack.sh` | as built |
| GM6-151 | How the game knows which room a place has | by the picture's name and one new field in the region's record | a table in the data · in the code | `ShopRooms`, `ShopPlace.RoomFamily` | as built |
| GM6-153 | When the pictures are loaded | a settlement's four on arriving (53 MB while in town) | each as its shop opens (13 MB, a dark ground for a moment) | `TownRooms` | as built |
| GM6-160 | How large a picture from a mod may be | up to 33 million pixels | up to 16 million, so that a mod's four rooms take at most 320 MB of the graphics card's memory, not 670 · no limit | `UiResources.MostPixels` | **changed:** up to 16 million pixels |
| CLOUD-1 | Blender in the setup of the cloud sessions (some 400 MB more to download at each start) | yes, so that every new session can make models and rooms at once | no, a session gets it when it needs it | `Tools/Scripts/cloud-setup.sh` | as recommended |

**What the answers change**, in the order it is built; each gets its own test:

1. **Done (2026-12-24). The sounds in** (GM6-68, 69, 71), leaving by the door (GM6-73).
2. **Done (2026-12-24). Texts:** "Accuracy" (GM6-64), "Consumable · Potion" (GM6-65), no capitals (GM6-67), "Total …" (GM6-52), the changed parts in place of "Becomes …" (GM6-55).
3. **Done (2026-12-24). Use in the pack** faint, and it says why (GM6-62); a tooltip under a still pointer only after it has moved (GM6-66, in the engine).
4. **Done (2026-12-24). The potion over the pot** after a brew (GM6-48).
5. **Done (2026-12-24). New sounds:** selling (GM6-70), a page for a recipe (GM6-72), a cork and a gulp in the pack (GM6-63).
6. **Done (2026-12-24). Of the fifteen:** a word said once in the rows (GM6-74), "Trap" and "Supplies" in the details (GM6-75); the same words in the shops' rows (GM6-77) and in the details' first line (GM6-78), an artifact's badge once in the pack too (GM6-79).
7. **Done (2026-12-25). Words:** a rest always says "HP and Mana fully restored." (GM6-95), the arrival only "Arrived in Alderkeep." to one too poor (GM6-97).
8. **Done (2026-12-25):** "Shop animations" in the settings (GM6-165), the cauldron that simmers (GM6-122), armour on a stand beside the anvil (GM6-125), images up to 16 million pixels (4096 × 4096; GM6-160), the gap between the badges and the picture of artifacts and key items (GM6-136).
9. **Painted in the green lands' materials and approved (2026-12-25):** the 14 new scenes and the Tailor's day with the shorter neck (GM6-164, GM6-166 to GM6-180). One is changed: the General Store's dog sleeps at night (GM6-169).
10. **Done (2026-12-26).** The family of the dark lands, the final renders of all 84 pictures (GM6-111, GM6-112), approved (GM6-191 to GM6-201), `rooms.pak` in the repo with what moves in them: "What is left of the rooms".
11. **Done (2026-12-25). CLOUD-1:** Blender into `cloud-setup.sh`.
12. **Built: what moves in the rooms:** fire, sparks, steam and the lanterns' glow (GM6-115, approved as films, GM6-182; "What moves in the rooms"; stopped by "Reduce motion" and by "Shop animations", GM6-183).
13. **With GM4:** the regions' families in their records (GM6-151, GM6-157), hours that don't heal an undead companion (GM6-99): "What is left of A7, A8 and B5 …".

Two answers of the same round are GM5's (`Combat.md`): GM5-16, effects last as many whole turns as their text says, thrown
poisons among them, and GM5-17, the turn list knows what is certain.

### Earlier decisions that bind GM6

- **R1–R29** (port task 3) and **P1–P31** (task 9), in `Docs/Engine-Plan.md`: the shops' sizes, who buys what, the anvil's
  prices, the recipes' price, the ten Health and Mana Potions always there. GM6-3 replaces P13's and P15's six hours.
- **DG41** (task 14): GM16's new goods join the General Store's weighted draw. GM6-3 replaces its six hours and GM6-8 its
  Camping Supplies "sometimes sold out".
- **GM5-6** ("make all true to text"): what the consumables do in battle.
- **GM4-P2:** resting and camping are GM6's, and with them the arrival's second sentence, "You can rest here." (B5).
  **GM4-18:** the carriage is used on the map (GM4); GM6 sells it (B2).

### The manager's decisions (GM6-P1–GM6-P13, 2026-12-23)

Internal: no player sees them, or an earlier decision already fixes what is seen.

- **GM6-P1 The rules are a library** without a screen, as GM5-P1: `Game/Statventure.Game.Data/Shops/` (stock, trade, the
  Apothecary) and `Forge/ForgeRules.Reforge.cs`. Money stays in `Items/ShopRules.cs`.
- **GM6-P2 The draws stay in the old order** where a rule stays, so whole stocks can be compared draw by draw.
- **GM6-P3 New goods come at 00:00 and 12:00,** the same moment everywhere: the old window's rule with 720 minutes. GM4's
  clock raises its event at those times.
- **GM6-P4 A click buys what was shown.** A purchase names the item, not its place on the shelf. If the goods changed under
  the click and it isn't there any more, nothing is bought and the shop says so.
- **GM6-P5 Every settlement keeps its own stock with the window it was made in,** and only that one is made again. A change
  to one shop's rules never empties another's.
- **GM6-P6 Records** in the form of `item.key-item`: `item.consumable`, `item.ingredient`, `alchemy.recipe`; a consumable's
  effects are the `effect` union with who receives them and for how long. One bad record keeps only itself out (A 30).
- **GM6-P7 Camping Supplies are taken out of the draw** and take one of the shop's places (GM6-28), so a castle city has them and 7 of
  the other 8 kinds, a town 4 of them. Their number is drawn as the others' (3–6, 2–4), after them.
- **GM6-P8 The cheapest place (GM6-5)** is known by the item's kind: Hearth Home's 90 % for weapons and armour, the Institute's
  85 % for staffs, wands and clothing, else and for a masterwork (GM6-30) the full price; then the hero's own discounts.
- **GM6-P9 The region's rarer ingredients come from the data,** never from what happens to be loaded (A 15). Until GM9 and
  GM10 bring the enemies and forage tables, a table made from the old ones stands in; the three new regions have no rarer
  ones of their own until then.
- **GM6-P10 The counts** (items sold, potions brewed, items reforged, bows reforged) are fields of the save from the first
  version that has a shop.
- **GM6-P11 The window is one frame** with a room behind it, used again by GM7, GM11 and GM13. Without its picture the
  room is a plain dark ground.
- **GM6-P12 A picture's hour** comes from GM4's clock through the one function that names day, dusk and night.
- **GM6-P13 The Magic Tower draws too.** A castle city's shelves are all made in one go, the Tower's staffs, wands and spells
  among them, so A3 makes these as well and GM7 shows them; the spells' draws are taken from the old game's list until GM7
  has the spells.

### Told, not asked

These faults are mended without a question, because the text or an earlier decision already says what is right:

| Fault | In the port |
|---|---|
| T 1 every load makes all goods anew | the goods are saved |
| T 3 anvils add up: masterworks at 15 % off, two paid for one | one anvil, the open shop's |
| T 5 the anvil's options are squeezed into a narrow column | they have the room's whole width |
| T 6 two equal swords change for the price of one | GM6-10 |
| T 7, A 19 Escape stops working after a purchase | it always closes the window |
| T 8 two prices for one thing | the details show the price you pay or get (the rule is A4's, the screens' part B2's and B4's) |
| T 11 selling doesn't ask for a waiting encounter | the same locks for both |
| T 12, A 18 a favourite's mark outlives the last copy | it goes with it, also when a battle used the copy up |
| T 15, A 20 texts that can't be read on their ground | inks that can (GM1's palette) |
| T 16 "HP fully restored" to one who can't be healed; "enough coin" for a sold-out piece | texts for each |
| A 4 (outside battle), A 5 wrong reasons for not drinking | the true reason |
| A 13 a potion kept is "recovered after placing it" | "kept" |
| A 17 what lies in the boxes can be sold | it counts as used |
| A 21, A 22 buttons without a word, panels that jump | a reason on each, a fixed line for messages |
| A 26 who drinks jumps back to "You" | it stays |

Not mended, because they are balance: A 28 (the Ultimate Mana Potion's worth), A 29 (three zones without forage, GM10).

## Open questions

GM6-1 to GM6-202 are answered ("Decisions", the last on 2027-01-01; GM6-100 to 109, 137 to 139, 143 to 149, 156, 158 and 159 were never given out). None is open.

What a step finds is asked then and added above.

- For GM8, when eating comes: the three ingredients that do nothing before Assimilator Level 6 (A 2), and three that get
  worse there (A 3).

## What GM6 makes

| | Count |
|---|---|
| Records | 71 consumables, 56 ingredients, 62 recipes |
| Effect kinds the records need | 37, of which 10 exist |
| Windows | the shop (Buy, Sell, Reforge), the Apothecary (Potions, Ingredients, Brewing, Recipes, Sell) |
| Rooms | 7: Blacksmith, General Store and Apothecary for castle city and town, the Tailor |
| Pictures of things | 50 potions, 12 poisons, 56 ingredients, 8 traps, Camping Supplies, the carriage |
| Settlements | 33: 14 castle cities, 19 towns (GM4's six new ones among them) |

## Steps

Every step ends with its tests, the whole suite, the docs, and shown able to fail. "Cloud" says whether a cloud session can
do all of it.

### Wave A: the rules

| Step | What | Size | After | Cloud |
|---|---|---|---|---|
| A0 | The surveys, this design | M | | yes, done |
| A1 | The oracle's `town-*` modules: stock, trade, the anvil, the Apothecary, brewing, rest, camp | L | | yes, done |
| **A2** | **Done 2026-12-23.** The records: consumables, ingredients, recipes, their effect kinds; the inventory's and catalogue's tabs filled | L | | yes |
| **A3** | **Done 2026-12-23.** Stock: bands, weights, the sampler, each shop's goods, the twelve hours, Camping Supplies | M | A1, A2 | yes |
| **A4** | **Done 2026-12-23.** Buying and selling: `spend`, the bonuses, GM6-5's limit, GM6-7's questions, what each shop takes | M | A3 | yes |
| **A5** | **Done 2026-12-23.** The anvil: what can be reforged, the options, the price, the new piece, whose piece it is | M | A1 | yes |
| **A6** | **Done 2026-12-23.** The Apothecary: its stock, recipes, brewing, potions outside battle | M | A2, A3 | yes |
| **A7** | **The rules: done 2026-12-24.** Rest and camp; their place on the map comes with B5 | S | GM4's C1 | yes |
| **A8** | **The record: done 2026-12-24, in the save since 2027-01-01** (GM6-202). Shops, recipes and counts in the save | S | A3, A6; GM4's B3 | yes |

### Wave B: the windows

| Step | What | Size | After | Cloud |
|---|---|---|---|---|
| **B1** | **Done 2026-12-23.** Captures of the old windows: every shop, tab and state, the rooms masked ("Step B1") | M | | yes; the PC's Chromium makes the ones the repo keeps |
| **B2** | **Done 2026-12-23.** The shop window: Buy and Sell for the Blacksmith, Tailor and General Store; the hero's own prices in the details (T 8); the horse carriage: its purchase, "Owned", its two messages (survey, 4.3) | L | A4, B1; the carriage GM4's B3 | yes |
| **B3** | **Done 2026-12-24.** The anvil's tab, a cheaper part's saving and the new total in it (GM6-20) | M | A5, B2 | yes |
| **B4** | **Done 2026-12-24.** The Apothecary's window; the hero's own prices in the details (T 8); "restocked every 12 hours" (GM6-3); no "Sell all non-favorites", as in the old window | L | A6, B2 | yes |
| B5 | **Use in the pack: done 2026-12-24. The map's buttons and the arrival's words as functions: done 2026-12-24.** Then their place on the map, Rest and Camp; the arrival's "You can rest here." (GM4-P2) | M | A6, A7; GM4's D1 | yes |

### Wave C: looks and sounds (each a sample first, approved, then the rest)

| Step | What | Size | After | Cloud |
|---|---|---|---|---|
| **C1** | **Done 2026-12-24, approved 2026-12-25.** One room as a picture by day, dusk and night: the town's Blacksmith | L | | yes, with Blender |
| **C2** | **Done 2026-12-26.** The other six rooms, a scene of its own for each hour (GM6-164), four families of lands, 84 pictures, approved; the rooms in the windows | XL | C1 approved | yes, with Blender |
| **C3** | **Done 2026-12-25, approved the same day.** The anvil, the cauldron, the Tailor's table; what the answers changed in them: "What the answers change", 8 | M | C1 | yes, with Blender |
| **C4** | **Done 2026-12-25, approved the same day.** 62 flasks | L | | yes, with Blender |
| **C5** | **Done 2026-12-25, approved the same day.** 56 ingredients | L | | yes, with Blender |
| **C6** | **Done 2026-12-25, approved the same day.** Eight traps, Camping Supplies, the carriage with details of its own | M | | yes, with Blender |
| **C7** | **Done 2026-12-24.** The sounds: coins, a sale, a recipe, anvil, cauldron, door, a potion from the pack | M | B2, B3, B4 | made anywhere, heard on the PC |

### Wave D: the end

| Step | What | Size | After | Cloud |
|---|---|---|---|---|
| D1 | The old checks rule by rule, the end-to-end run through a town, the user's checks by hand (**what exists: done 2026-12-24**) | M | all | partly |

### What waits for others

- **The character sheet (GM3, GM4; the session on the user's PC):** a click on the open tooltip of a worn weapon or armour piece takes the piece off today (the old game's rule: the tooltip lies in the slot). The user, 2026-12-25
  (GM6-184): a click on the tooltip does nothing; only the slot itself takes the piece off. Found by the towns' random player, which wanted a button under the tooltip and lost its sword.
- **GM4:** real settlements, the clock, the map's buttons (B2, B3, C1). Until then a made-up settlement opens the windows.
- **GM5:** what a potion, poison or trap does in battle (its step A5, which needs A2's records), ingredients won in battle
  (its A9).
- **GM9, GM10:** which enemies and zones give an ingredient. **GM11:** companions' gear on the anvil, companions who drink.
- **GM7, GM13** use the shop's window and stock again (the Magic Tower, the Institute, Hearth Home, the Storm Reliquary).

## How it is checked

- **Against the old game's rules:** A1's modules, run by the old code itself. Where a decision above changes a rule, the test
  names the decision and the new result.
- **Against its look:** Chromium's captures of the old windows (B1), the room behind them masked; the rooms and things
  have no reference and are approved by the user.
- **By tests of the new rules:** GM6-3 to GM6-14, each able to fail.

The old checks, function by function, with the step each belongs to: `Survey/towns-trade.md` part 11 and
`Survey/towns-alchemy.md` part 12.

## How it works

Each step adds its part here.

### Step A1: the oracle's town modules (2026-12-23)

Ten modules of the old game's oracle (`Tools/OldGameOracle/modules/town-*.cjs`), all in plain Node, no Electron, their
results in `Tests/Statventure.Game.Tests/Reference/old-game/town-*.json` (4.1 MB):
`Tools/Scripts/make-old-game-references.sh town-wallet …`, all ten in about 10 seconds.

| Module | Cases | What | For |
| --- | --- | --- | --- |
| `town-wallet` | 572 | value, change, paying, half price, price texts, level bands, rarity and tier weights, the refresh window; how goods and spells are drawn from a list | shops |
| `town-stock` | 133 | the Blacksmith's, Tailor's and General Store's shelves: 27 settlements at three levels, every band's ends, masterwork offers, the carriage; which saved shelves are kept | shops |
| `town-trade` | 106 | buying and selling as visits: exact coins, worn copies, favourites, "sell all" and its question, a Salesman, a Treasure Seeker, Bloody Mary, time passing with the shop open; 48 random | shops |
| `town-reforge` | 802 | the reforge's rules: which of the four anvils takes a piece, each part's options, the new id and its cost or why not | anvil |
| `town-anvil` | 71 | reforging as visits: from the pack, worn, on a companion, two equal copies, not enough silver, two anvils in one game; 40 random | anvil |
| `town-apothecary` | 173 | the Health and Mana Potions by level, each region's own ingredients, the shelves of 27 settlements at three levels, recipes left to offer, which saved shelves are kept | Apothecary |
| `town-brewing` | 156 | every two and three of the 56 ingredients (30,856 threes, 62 make something, no two do); the cauldron, recipes, buying and selling there as visits; 40 random | Apothecary |
| `town-potions` | 330 | each of the 71 consumables used outside battle by a hurt, a healthy and an undead hero and on companions, or why not | pack |
| `town-rest` | 85 | resting and camping, the supplies kept by chance, the 5% an hour, skills back at midnight, shelves emptied; 40 random | resting |
| `town-data` | 252 | the 71 consumables, 56 ingredients and 62 recipes as loaded, their effects in words, their details' texts; the settlements; the lists stock is drawn from | data |

**A visit** (`shared/town/visit.cjs`, its form in its head comment) is a hero, companions, a place, the clock, what the
shelves hold and a list of actions, all plain data. Its result has for each action **the draws it took and what took them**
(weapon, caster, armour, clothing, masterwork, goods, spells, potions, recipes), the status line, whether it was refused, the
question asked, and only what changed of the purse, pack, favourites, equipped pieces, companions, stock and clock. The
action `look` gives the window's texts as they read.

- **The draws** are thousandths from the case's own name, so a new case moves no other's. Stock is made in a fixed order:
  masterwork offers, weapons, the Blacksmith's armour, clothing, goods, the Magic Tower's staffs, wands and spells, then
  the counts; the Apothecary's: potions, their counts, rarer ingredients, their counts, recipes. A forged piece that is there
  already is thrown away and made again.
- **All of a settlement's shelves are filled at once**, so a castle city's results hold the Magic Tower's too (GM7).
- **The regions' ingredients** are those with the enemies loaded; `"beforeAnyBattle"` gives the shorter list (A 15).
- **An action can go where the button is off or missing**: then the result is the old function's own refusal, or
  `"nothing": true` where the window shows nothing to click.
- `item-helpers` and `inventory` (GM3) hold the wallet over more shapes of number, and an item's details as markup.
- **Left out:** Hearth Home's stock and its 15% and 10% (GM13); the Magic Tower's window, the Institute's anvil and runes
  (GM7; both anvils' rules are in `town-reforge`); foraging (GM10); resting or camping refused on a journey or before an
  encounter, and the route a rest drops (GM4, GM10); eaten ingredients (GM5's A8). Not data: the rooms, the cauldron's
  animation, focus, Escape, sounds.
- **Checked:** two runs, the second with the modules in the opposite order, give the same bytes; each module's cases played
  backwards give the same results; the `battle-*` files, made again over the changed `load.cjs`, are unchanged.
  `OldGameReferenceTests` fails when an old file they read changes. The rules' own tests come with the steps that build them.
- `shared/battle/load.cjs` can now load more of the page's scripts (`add`) and run code in each one's closure (`inside`);
  `shared/town/kit.cjs` adds the map, shops, anvil, Apothecary and companions with it.

**Where the old faults show**, for the tests of the mended rules: T 1 `town-trade` "the save read again"; T 3 `town-anvil`
"both anvils, the game opened again" and the two before it; T 6 "a copy in each hand", "a companion's copy in each hand",
"one worn, one in the pack"; T 8 `town-trade` "a Salesman", "a Treasure Seeker, base" beside `town-data`'s details; T 9
`town-rest` "rest in a town, a silver short"; T 12 `town-trade` "a favourite's last copy sold, then bought again",
`town-brewing` "favourites brewed away", `town-rest` "camp with a favourite's last"; A 14 `town-brewing` "the game closed
on a finished potion"; A 15 `town-apothecary` "stoneveil-foothills" with `beforeAnyBattle`; A 16 `town-brewing` "the window
ends with the Apothecary open"; A 17 "an ingredient sold out of its box"; A 18 "what the Apothecary takes"; A 4, A 5, A 24
and A 25 `town-potions` by the potion's name with "an undead", "companions" or "a Quartermaster of level 2".

### Step A3: the shops' goods (2026-12-23)

In `Game/Statventure.Game.Data/Shops/`, rules only: nothing is shown, bought or saved yet. Every draw comes from the
`Func<double>` handed in, in the old order (GM6-P2).

- **`StockRules`**: the level bands, how likely a rarity and a spell's tier are at a level, the sampler (a rarity first, then a
  good of it: two draws each), and the clock. `Window` is now 720 minutes, so new goods come at 00:00 and 12:00 (GM6-P3);
  `NextGoodsAt` says when, for the window's header; `GoodsChanged(seen, now)` says that what an open shop shows is
  no longer true (GM6-3, GM6-P4). A clock turned back counts as changed too, as in the old game.
- **`StockMaker.StockUp`** makes all of a settlement's goods in one go: its own offers (which take places of the armour),
  weapons, armour, clothing, the General Store's kinds, a castle city's spells, staffs and wands, then the counts. No two pieces of
  a shelf have the same name; after ten tries a piece and ten more a shelf stays short.
- **`StockUpApothecary`** the same for the Apothecary: potions and poisons, the 15 common ingredients, the region's rarer ones,
  up to three unknown recipes. The Health and Mana Potions that are always there aren't stock: `AlwaysAtApothecary(level)`.
- **Goods stay until their window is over** (GM6-P5): both give back *the very same* `ShopStocks` while they do, so the caller
  knows that nothing was drawn and nothing needs saving. The Blacksmith, the Tailor, the General Store and the Magic Tower of a
  settlement share one stock, the Apothecary has its own. A shelf that couldn't be filled stays short (fault 18; the old game
  made it anew at every look).
- **Camping Supplies** (GM6-8, GM6-28, GM6-P7) are out of the draw, take one of the shop's places and are the last row, their count drawn
  after all the others.
- **`RarerIngredients(stock)`**: how many kinds the Apothecary really has (GM6-14), sold-out ones too. A region's ingredients
  come from a table handed in (GM6-P9); a region that isn't in it has none. The table is there since
  A6 (`IngredientSources.ByRegion`).
- **`ShopOffers.In`** reads a settlement's own offers from both kinds of record that can have one, `forge.masterwork` and
  `item.artifact`. The game has one: Bloody Mary in Ravenwatch.
- **`ShopStocks`** (`shop.stocks`, with `shop.settlement`, `shop.apothecary`, `shop.entry`) is what a save will hold (GM6-P10), inside
  `town.state` (step A8).
- **What goes in:** `ShopGoods`, the lists the shops draw from, in the old game's order (the order decides which good a draw hits),
  made by `ShopGoods.Of(catalogue)` from step A2's records but for the spells (GM7);
  and `ShopSettlement` (region, castle city or town, whether Vampiric pieces are sold), until GM4's settlements fill it. `StockSettings` has the window's length and what every General Store has; the comparison with the old game
  sets 360 minutes and nothing.

**Left out, each where it belongs:** buying and selling (A4), the anvil and paying (A5), brewing (A6); a damaged stock in a
save and goods whose time is over came with A8.

**Checked** against the old game's results, draw by draw, the same goods, counts and number of draws: the odds and the sampler
(`StockRulesTests`), 107 settlements' stocks and 109 Apothecaries' at every band's ends (`OldStockTests`). Of 42 saved
stocks looked at again the port keeps every one the old game kept, and 23 more that it threw away for what was on the shelves.
By hand (`StockMakerTests`): each change above, an artifact's offer through a mod, the edges no old result hits (a higher spell,
a draw exactly between two groups), the stocks through both forms of a record. The oracle's `town-stock` has one case more, the
list the spells are drawn from (133). 107 mutations, all noticed; three more could change nothing, and what they broke is gone
from the code.

### Step A5: the anvil's rules (2026-12-23)

`Forge/ForgeRules.Reforge.cs` holds which parts fit and what they cost, `Shops/Anvil.cs` the anvil at work, `ShopRules.Spend`
the paying. No screen: the window is B3's.

- **What an anvil takes** (`ReforgeReason`, `ForgeAnvil`): the Blacksmith weapons, armour and shields, the Tailor clothing, the
  Institute staffs and wands, Hearth Home every masterwork and nothing below one of another trade. The first reason that holds
  is the one told; "" means it can. A shop without an anvil hands in none ("No anvil here.").
- **The parts on offer** (`ReforgeOptions`): for a weapon or armour every natural part up to the main part's rarity, common first, a
  masterwork's own metal last; for a staff or wand every handle its jewel's or gem's tier carries, and every ink by every maker.
  Never Outlaw's nor Vampiric's. The main part has no list, and `ReforgeParts` has no place for one.
- **The price** (`ReforgePartCost`): three times the part price of the new part's rarity, for each changed part. Ink has no rarity and
  costs as the handle beside it, the new one if that changes too. The discount comes off the sum, rounded as the old game rounds.
- **An `Anvil` keeps nothing.** It is made for the open shop with its kind, a discount and a rarity limit; what lies on it and
  which parts are chosen is the window's. So there is only one anvil, the open shop's (fault T 3).
- **`Pieces`** lists the hero's pack in its order, then what each companion wears. Each worn copy is an entry of its own, before the
  spare ones, which share one (GM6-10). A two-handed weapon is one entry. An id that names no item is never listed.
- **`Options`** gives each part with what choosing it adds to the price beside the other choice. With a changed ink, a plainer
  handle makes the ink cheaper too and can come out below 0; the old window wrote "0 Silver" there.
- **`Offer`** is the piece it would become, the price and why the button is off. **`Reforge`** does it or changes nothing and says why,
  in the old order: the anvil's reason, nothing chosen, not enough money, the piece gone (nothing is paid then).
- **Exactly the chosen copy changes** (fault T 6): its slot, both for a two-handed weapon, and one copy in the pack, the new piece in
  its place. A favourite's mark goes over to the new piece and leaves the old with its last copy (fault T 12).
- **`ReforgeCounts`** goes up with every paid reforge, companions' gear included, and apart for bows and crossbows (GM6-11). They are
  handed in and given back; the save's fields are `town.state`'s.
- **Companions are handed in** as `GearOwner` (id, name, gear) until GM11 makes them.

**Room for later, nothing built:** Hearth Home's 15 % (GM13) and the Smith's 20 % (GM8) are the discount; the Mastersmith's finer parts
(GM8) are `rarityAbove`, never past legendary, and don't move a staff's tier limit; a carried material that makes its part cheaper (GM16)
has its place in `ReforgePartCost`, which every price is made of; the Institute (GM7) needs only its place.

**Checked** (`ReforgeRulesTests`): all 802 cases of the old forge's reforging. (`OldAnvilTests`): the old game's 71 visits played again,
click for click: purse, pack, slots, favourites, companions, words, and what the window reads. Eight differ on purpose, each named in the
test with its reason: two by T 3, two by T 6, four by GM6-10 (a reforged spare isn't called equipped). (`AnvilTests`): GM6-10 and GM6-11,
the marks, refusals, discounts and the raised limit by hand. `ItemHelpersTests`: paying, on the old `spend` cases. 75 broken rules tried, 73
noticed. Two can't show with the game's own data: that a finer part is limited by the rarest natural material
(`TopNaturalRarity`: no natural material is a masterwork's), and that a restricted maker makes no handles (none does); a mod could.

**Later the same day, by the user's answers:** two alike worn at once read "Your pack · main hand" and "Your pack · off hand"
(a companion's "Alda · main hand"; GM6-19). An `AnvilOption` also knows the whole price with it, and
`ShopRules.FormatChange` writes a saving with a minus: where a part makes the reforge cheaper, its row shows "−10 Gold · 80
Silver" and under it what the whole reforge would then cost (GM6-20; how that looks is step B3's). Ten broken rules, all noticed.

### Step A2: the consumables, ingredients and recipes (2026-12-23)

The 71 consumables, 56 ingredients and 62 recipes are records of the game's data, and every screen that shows an item knows
them. In `Game/Statventure.Game.Data/`:

- **`item.consumable`** (`data/items/consumables/<id>`): name, rarity, price, description, its **use** (potion, poison, trap,
  camp: the old marks `potion`, `poison`, `mapAction` as one), which of the ten Health and Mana Potions it is (`resource`),
  whether it is drunk outside a battle, its effects, its place in the order. `IsAlchemy` (what the Apothecary draws) and a
  poison's element (always Nature) follow from that and aren't written down.
- **`effect.applied`**, a part of it: an `effect`, who receives it, for how many turns, and what follows as it ends
  (`effect.aftermath`, only the Elixir of Ascendance's). It knows the 40 kinds a battle can put on somebody and which of
  them last. Permanent effects (races, artifacts, the forge) stay the bare `effect`.
- **The `effect` union is version 3**: 27 kinds more (153; `Effects/ConsumableEffects.cs`), a turn's restore with a Mana share
  and a resistance with a list of elements (each its version 2). Version 2 is frozen beside it, so saved and modded data
  reads as before. The numbers that no rule read (`amount: 1` of the immunities, Undying and the Weighted Net, `amount: 0` of
  the turn's restore) have no field; the converter refuses any other value there.
- **`item.ingredient`** and **`alchemy.recipe`** (`data/alchemy/recipes`: the product, three ingredients, known from the start).
- **The checks** are the old loader's refusals and what a use means: camping supplies do nothing by themselves, everything else
  has an effect; a poison goes to enemies; turns where an effect lasts and only there.
- **One bad record keeps only itself out** (GM6-P6): `ItemCatalogue.Read`, which every screen uses, passes it over; `Load`, the
  tests' and the game's own data's, refuses it. A recipe is out too when its product or an ingredient isn't there. **Three ingredients are one recipe's** (GM6-38): the mod check
  refuses a second recipe that takes them, in any order, and names both; a mod that changes a recipe of the game's replaces that
  recipe's own entry. Two mods can still clash that are each right alone: then the recipe stays whose entry was there first, the
  game's before any mod's, an earlier mod's before a later one's, whatever their `order` says; of two entries of the game's, each
  replaced by a mod, the earlier mod's. The catalogue asks the file system for it (`VirtualFileSystem.LayersOf`: which mounts have a
  path, from the bottom).
- **GM6-12:** Antidote, Clarity Draught and Purging Elixir aren't drunk outside a battle, and their texts end with "Only in
  battle." Nothing else in them changed but the Purging Elixir's turn (GM5-25). Panacea stays as it was.
- **For the next steps**, all on `ItemCatalogue`: `GeneralGoods` (Camping Supplies and the 8 traps), `AlchemyGoods` (52),
  `IngredientsOf(rarity)`, `RecipeOf(three ids)` in any order.
- **Words:** `EffectWords` is the old `describeEffect`. `IngredientSources` says where an ingredient is found; it is **a
  stand-in** with the old tables in it (GM6-P9) until GM9 and GM10 bring theirs.

The inventory's Consumables and Ingredients tabs show what is owned, with the old details; Dev Mode's catalogue lists both in
the old order. Use is B5's; the pictures are C4 to C6's. The details' "Sell price" is
the hero's own since B2 (T 8, GM6-29).

**The converter** (`OldItemFiles`, `STATVENTURE_ITEM_DATA=write`) writes all 279 item and recipe files. `alchemy-data.js` is
JavaScript, so it takes them from the oracle's `town-data.json`. Races, masterworks and artifacts were written again, because
their files name the union's version.

**Checked** (`ItemDataTests`, `ConsumableRecordTests`, `ConsumableTextsTests`, `CatalogueTextsTests`, `InventoryScreenTests`,
`ItemKindTests`): each of the 189 records, written back in its old form by code of its own, is its old entry, every number of
its effects included; all 71 and 56 details and all 71 effects in words are the old texts, but the three cures'; the pools
are the old lists; each recipe is found in all six orders; each check and each way to be left out has its case.

### Step A4: buying and selling (2026-12-23)

`Shops/TradeRules.cs`, rules only: a hero and the goods in, the hero and the goods after it out. No screen yet (B2).

- **`Buy`** names the thing, not its place on the shelf (GM6-P4). It takes one off the shelf, pays, and puts it at the pack's end;
  nothing is put on. A settlement's own offer takes its items instead of coins (Bloody Mary: five Blood Crystals), the first in the
  pack that aren't worn. Refused, it gives back the very same hero and goods, with the reason and a text for each:
  too few coins, too few items, sold out, no longer on the shelf (fault T 16: the old game spoke of coins every time).
- **`SellableIn(shop)`**: what can be sold there, each id once, without the copies the hero wears. Who takes what is `Takes`: the
  Blacksmith weapons (staffs and wands too), armour and shields, the Tailor clothing, the Apothecary potions, poisons and
  ingredients, the General Store the rest. Nobody buys key items, runes (the Magic Tower, GM7) or what the game doesn't know.
- **`Sell`** takes a list, no more of each than is there. The first copies go; a favourite's star goes with the last one (fault T 12).
  It gives the number sold for the save's count (GM6-P10, A8).
- **What a shop pays** (`SalePriceOf`): half the price, more by the Salesman's and the party's best Treasure Seeker's percent, never
  above what the piece would cost the hero at the cheapest place for its kind (GM6-5, GM6-P8): 90 % for weapons and armour, 85 %
  for staffs, wands and clothing, the full price for masterworks (GM6-30) and the rest, less the hero's own discount. A percent is rounded
  down only where a real fraction is left (`More`, GM6-31).
- **`QuestionBefore`** (GM6-7) gives the question to ask, or none: before a favourite goes, one or many, and before a "Sell all" with
  something rare or better in it. The two "Sell all" questions are the old ones' words; the one for a single favourite is new
  ("This item is favorited. Sell X for Y?"), as the old game didn't ask there.
- **`TradeBonuses`** holds what changes prices. The classes' parts of it (the Salesman's sale, later discounts) are handed in until GM8.

**The caller's part:** asking `StockUp` for the goods of now before a purchase, and one rule for when the hero may trade at all, the
same for both (fault T 11: no battle, no encounter waiting, not on the way).

**Left out, each where it belongs:** the save's counts (A8), Hearth Home's shop (GM13), the
Magic Tower's and the Institute's (GM7), what the carriage's purchase changes (GM4: only its price is here).

**Checked** (`OldTradeTests`): the old game's 106 visits (`town-trade`), each purchase and sale from the state the old game was in: all
301 purchases, 338 of the 340 sales and 157 refusals give the same purse, pack, shelf and words. Where they differ on purpose the
test counts them: three sales with a Treasure Seeker pay less (GM6-5), 63 go without a question (GM6-7), 18 stars go with the last copy
(T 12), 87 refusals name the true reason (T 16). Two sales with a spell's tome wait for GM7. By hand (`TradeRulesTests`): the
limit for each kind, the questions, the refusals. 56 broken rules tried: 50 noticed; three of
the rest were code that did nothing and is gone, three now have a test.

### Step A6: the Apothecary (2026-12-23)

Rules only, as A4: a hero, the goods and the boxes in, the same after it out. No screen yet (B4, B5).

- **Her shelves** are bought from and sold to through `TradeRules`, by the rules of every shop (GM6-5, GM6-7, GM6-P4). Two things
  are hers alone, both handed in: `Buy`'s `always` are the Health and Mana Potions that never run out
  (`StockMaker.AlwaysAtApothecary(level)`; the goods stay the very same), and the `inUse` of `SellableIn`, `UnstarredIn` and `Sell` is
  what lies in the boxes (fault A 17): it is still in the pack, but it can't be sold. Too poor, she names the thing.
- **`AlchemyRules`**, recipes: `Known` (the two from the start and the learned ones, the plainest first, then by name), `Offered` (the
  stock's, less those learned since), `PriceOf` (ten times what the potion costs this hero, GM6-37) and `Learn`. What is learned
  is a list of recipe ids in the order they were bought: that is what the save will hold (A8). One whose mod is gone stays in it
  and does nothing.
- **`Cauldron`**: three boxes, each an ingredient's id or empty; not saved. `Put` fills the first empty one, `Take` empties one, `Clear` all,
  `Fill` lays a known recipe's three there whatever lay there before. `Loose` lists the pack's ingredients less what is in the
  boxes, for the ingredients' list. A recipe that takes two of one ingredient works (only a mod can have one).
- **`Brew`**: the three make what the recipe says in any order, and it is in the pack at once, at its end (GM6-4); the first copies of the
  ingredients go, a favourite's star with the last one (A 18). One potion at a time, no draw, no failure. **Three that make
  nothing and three whose recipe the hero doesn't know get the same answer**, and nothing is used: nobody finds a recipe by trying.
- **`PotionRules`** (in `Items/`), potions outside a battle: `DrunkOutside` (which ones have a Use button: the ten Health and Mana
  Potions and Panacea), `WhyNot` and `Drink`, by the hero or a companion, always out of the hero's pack.
  - They restore what they do in a battle (GM6-13): what the drinker wears for healing received, times what the hero, who gives
    it, wears for healing given; of a masterwork that has both, the hero's own potion gets the larger alone. **One rule for both
    places, `ItemRules.HealingFactor`;** the battle's own is gone. The Quartermaster's 5 % and 15 % (GM8) are `PotionBonuses`; a draw is
    taken only when there is a chance to keep the potion.
  - Nothing heals an Undead, hero or companion: a Health Potion is refused, Panacea still gives its Mana.
  - **Each effect goes to whom its recipient names** (GM6-40), as in a battle: `all-allies` the hero and every companion, `self` the
    hero, any other whoever it is handed to. All of the game's go to the one they are handed to. When the whole party drinks, the
    line has the sum: "Everyone drinks Round for All: +210 HP." (a hero without companions: "You drink …"). It is drunk when one of
    them gains something, and "Already at full strength." when nobody does; whom nothing heals isn't healed and keeps nobody from it.
    `Hp` and `Mana` of a `PotionUse` are the sums. A potion whose effects go to two of several (some to the hero, some to the
    companion it is handed to) names the companion.
- **Every refusal is a value and a text** (`CauldronRefusal`, `RecipeRefusal`, `PotionRefusal`), and gives back the very same hero, boxes and
  companions. The old game was silent for a full or an empty box (A 21), and blamed "full strength" for an Undead (A 5).
- **`IngredientSources.ByRegion`** is the table A3 asked for (GM6-P9): what is foraged in a region and what its ordinary enemies drop,
  in the old order, whether a battle was fought or not (A 15). It is part of that stand-in, until GM9 and GM10. `ShopGoods.Of`
  puts it in, so an Apothecary has her region's rarer ingredients in the game now, and `RarerIngredients` says how many (GM6-14).

**The caller's part:** the goods of now (`StockUpApothecary`, with `Known` as what isn't offered), one rule for when the hero may trade,
brew or drink at all, and the counts of GM6-P10: one potion for each `Brewing.Product`, `Sale.Count` items.

**Left out, each where it belongs:** the counts, the learned recipes and the stock in the save (A8), who the companions are (GM11),
the classes that change a potion (GM8: the Quartermaster; Red Triage of the Sanguine Medic), the window and its words (B4), Use in the pack (B5).

**Checked.** `OldApothecaryTests`: of all the ways to put two or three of the 56 ingredients together the same 62 make something, in all
six orders; the old game's 92 visits (`town-brewing`), each click from the state the old game was in, with its purse, pack,
favourites, shelves, recipes, boxes and words. `OldPotionTests`: all 330 cases of `town-potions`, 804 uses alike, 164 otherwise on purpose.
Both name each difference with its fault or decision and count it. `OldStockTests`: the regions' table is the old one for all 18
regions. By hand (`AlchemyRulesTests`, `PotionRulesTests`, one in `BattleTurnsTests`): each change above. The last one also closes a gap
of GM5's: no test noticed when healing gear did nothing in a battle. 117 mutations, all noticed (seven only after new tests).

### Step B1: captures of the old shops' windows (2026-12-23)

`Tools/Scripts/make-town-references.sh` plays the old game, unchanged, in Chromium and captures the shop window (with its
anvil), the Apothecary's and, since B5, the pack with its Use in 62 states (58 at first) at the scales 1 and 1.65: `Golden/town-ui[@1.65].json.gz` (every state) and
`Golden/town-<state>[@1.65].png`, 11.0 MB together. At 1.65 only seven states have their picture (`LARGE` in the
script): `smith-bought` (a list with its details, a faded row, a message), `smith-small`, `smith-sell-small` (rows with two
buttons), `anvil-options-dark`, `anvil-poor` (changed parts), `brewing-known`, `brewing-small`. The others show nothing there
that these don't, and all of them would be three times the size.
`Reference/town-capture.js` makes the hero, puts them in a settlement, opens the shop as the map's button does and presses
the window's own buttons; each state is a line in its `STATES` and checks that it got where it says ("Sold out", "You can't
afford it."). With a folder, and state names if wanted, the script writes there instead, all of them at both scales, and also
the pictures as a player saw them (`town-<state>-whole.png`), which aren't committed.

- **Shared with magic's captures since GM7's step C1 (2026-12-26, `Magic.md`):** the draws, the clock, the hero and the taking of a window are in `Reference/window-capture.js`, Chromium and the files in
  `Tools/Scripts/capture-windows.sh`, the test's part in `WindowCaptures.cs`. The hashed files of the old game (`SOURCES`) then gained those that write a window's words and numbers: `shop-engine.js`, `forge-engine.js`,
  `alchemy-data.js`, `alchemy-engine.js`, `world-engine.js`, `world-region-data.js`, `consumables.json`, `artifacts.json`.
- **The same every run:** the draws are seeded for each state, the clock stands at 10:00 on day 1, animations and transitions
  are off. The order of the states doesn't matter either: each begins with the lists scrolled back, the window shut and no
  anvil listening (in the old game every anvil once opened works in every other's tab, T 3).
- **What the states stand on:** Ser Alrik, a human of Level 30, in Alderkeep (castle city), Millhaven (town, for the short
  shelves) or Ravenwatch (five rarer ingredients, and a weapon for 5 × Blood Crystal). `smith-*` and the rest are 1440 × 950,
  `*-small` 820 × 600 (the port's smallest window: the panels one above the other, only Brewing's side by side),
  `smith-sell-narrow` 900 × 700 (just wide enough for the shop's side by side).
- **The page has the focus** (`--focused`, new in `Tools/GameReference/main.cjs`; only this script asks for it): the capture
  window never gets it, and without it nothing matches `:focus-visible` and no `focusin` comes, so a part's card and the
  details of the row just pressed would be missing. `focus` is the focused element and whether it shows the ring: a press with the pointer, so none,
  except in `smith-buy-dark` (opened with the key: the ring on "×") and `anvil-card`. A test sets it before it compares.
- **Masked in the committed pictures:** the room, the anvil, the cauldron and every drawing of goods, the parchment's grain;
  the window stands on plain brown instead of the blurred page. The style that does it is in the file (`flat`): B2 adds
  it to the port's page before it compares.
- **The markup is only what shows,** as in C1 (`Combat.md`): hidden parts and the insides of drawings are out, and the script
  checks that nothing moves by it.
- **The question before a sale** is a window of the system's, so it is on no picture: its text is in `asked`.
- **The reference PC's fonts,** as in C1. New for the tests: ★ comes from Adwaita Sans there (`TestFonts.SymbolFonts`).

`TownReferenceTests` checks that both scales have every state, that each picture the file names is there, that the
captured files of the old game are today's, and that the engine lays out each state as Chromium did.

**The states.** What changes in every one of them isn't repeated in the table:

- the room is a finished picture (GM6-1); until it is there, a plain dark ground (GM6-P11);
- "every 6 hours" is 12 (GM6-3), and the next time is a countdown in hours (GM6-26);
- `#shop-refresh`, the potion's name on the pot and the recipes' counts can be read (T 15, A 20);
- every button that is off says why, and messages have a line of their own that moves nothing (A 21, A 22): in the old
  windows the first message pushes the panels up by 9.5 px, so compare the panels' places only between states that both have one
  or both have none;
- after a click the focus stays in the window and Escape closes it (T 7, A 19): the old states after a click that redraws the list have no focus;
- the names and the numbers follow the mended rules (GM6-5, GM6-8, GM6-10).

| State | What it shows | What the port changes |
| --- | --- | --- |
| `smith-buy`, `smith-buy-dark` | the Blacksmith's nine pieces, the first one's details; the same in the dark theme, opened with the key | |
| `smith-buy-end` | the list and the details scrolled to their ends | |
| `smith-poor` | an empty purse, a town's six pieces: "Cannot afford" on each | |
| `smith-bought` | a piece bought: "Sold out", the row faded, the message | the description's "9 … are on the racks" still counts it (T 16) |
| `smith-offer`, `smith-offer-bought` | a price in Blood Crystals, too few of them; paid with five | |
| `smith-sell` | six rows: a favourite's ★, three alike, "Sell one", "Sell all (3)", "Sell all non-favorites · `price`" | the details show the price you get, not the plain half (T 8) |
| `smith-sell-favorites` | only favourites: the bulk button is off | |
| `smith-sell-empty` | "You have nothing this shop will buy." | |
| `smith-sold` | one of three favourites sold, without a question; the details are the sold row's | it is asked (GM6-7; T 13) |
| `smith-sold-copies` | all three sold, the details go to the list's first row; asked: "This item is favorited. Sell all 3 unequipped copies of … Equipped copies will be kept." | the words are GM6-7's; the ★ goes with the last copy (T 12) |
| `smith-sold-rest` | "Sell all non-favorites" done, two favourites left; asked: "Sell all 4 non-favorited items to the Blacksmith for …" | asked only if something rare or better is among it (GM6-7), as here |
| `smith-small`, `smith-sell-small` | Buy and Sell at 820 × 600, the list above the details | |
| `smith-sell-narrow` | Sell at 900 × 700: names cut by "…" | |
| `anvil-empty` | the free slot, "Click the anvil's free slot to choose a piece." | |
| `anvil-pieces` | the pieces of the hero and two companions, worn ones named | equal pieces, one worn and one spare, are two entries (GM6-10) |
| `anvil-nothing` | "Nothing you or your companions carry can be reforged here." | |
| `anvil-placed`, `anvil-small` | a bow on the anvil: its three parts, "Reforge" off; the same at 820 × 600 | the reason stands beside the button, not only in its `title` (A 21) |
| `anvil-card` | the main part's card, opened by the focus: "The main part: it never changes." The panel cuts it off at the bottom and gets a scrollbar, with 190 px empty below | GM6-34 |
| `anvil-options`, `anvil-options-dark` | part 2's list from its top; part 3's in the dark, at the one chosen ("Keep") | the text has the row's whole width, not 66 px (T 5) |
| `anvil-chosen` | a changed part (green edge), "Becomes …", the cost | |
| `anvil-poor` | both parts changed, "You can't afford it." | |
| `anvil-reforged` | Torvald's axe reforged; the message names the same piece twice, "Empowered Lumium Greataxe was reforged into Empowered Lumium Greataxe" | GM6-35; companions' gear counts too (GM6-11, unseen) |
| `tailor-buy` | six pieces of clothing | |
| `tailor-sell-dark` | Sell in the dark; the bow isn't taken here | |
| `tailor-sold` | two alike sold; asked: "Sell all 2 unequipped copies of …" | asked only if rare or better (GM6-7), as here |
| `tailor-anvil` | a robe on the anvil, the options of its last part | as `anvil-options` |
| `general-buy` | eight wares and the carriage: "Cannot afford" | Camping Supplies always, in the last row (GM6-8; the place is GM6-18, open) |
| `general-bought` | one ware bought to "×0 available" and the carriage: "Owned" | the message is about the carriage, "at the top right of the map": the place is GM4's |
| `general-poor-dark` | an empty purse in a town, in the dark | |
| `general-sell` | traps, supplies, two artifacts; an artifact's details have its picture and its badge twice | GM6-32; a Salesman's price also in the details (T 8) |
| `potions`, `potions-dark` | twelve potions, nothing pointed at; the first pointed at, in the dark | |
| `potions-end` | the list's end, a poison's details | |
| `potions-poor` | a purse for some of a town's nine | |
| `potions-bought` | one bought until "Sold out"; the details still say "Price" | "Sold out" there too, as in the shop window |
| `ingredients` | the list's end in Ravenwatch, a rarer one's details, "×`N` owned" | "5 … rarer ones" is the true number everywhere (GM6-14) |
| `ingredients-lore` | an Assimilator's and Alchemist's details, with "Ingredient Lore", scrolled to the end | |
| `recipes`, `recipes-learned`, `recipes-none` | three recipes; one learnt, its details still open with "Recipe price"; all known | GM6-33 |
| `apothecary-sell`, `apothecary-sold`, `apothecary-sell-empty` | Sell; three favourites sold without a question; an empty pack | asked (GM6-7; A 18); what lies in the boxes isn't sold (A 17) |
| `potions-small` | Potions at 820 × 600 | |
| `brewing-empty` | three empty boxes; "You carry no ingredients.", dark brown on dark green | an ink that can be read (as A 20) |
| `brewing-one` | one box filled: "Add 2 more" | |
| `brewing-missing` | "View" on a recipe: "You lack Spirit Dew … for …" | |
| `brewing-known` | "These make Potion of Lesser Health" | |
| `brewing-unknown` | an unknown mix, Brew pressed: "Nothing was used." | |
| `brewing-ready`, `brewing-collected` | a potion waits on the pot, "Collect"; then taken | no Collect, it goes straight into the pack (GM6-4); so no `brewing-ready` in the port |
| `brewing-full-dark` | every ingredient and all 62 recipes, in the dark: the pot's row is gone, its drawing lies over boxes and buttons | GM6-36 |
| `brewing-small` | two boxes filled at 820 × 600: the same fault | GM6-36 |

**What the user answered** (faults found here, in neither survey; the same day):

1. *The cauldron gets no room* when the pack is full or the window small: its row shrinks to nothing and its drawing covers what is
   around it. In `brewing-full-dark` the pointer reaches neither Brew nor Clear nor box 2 (`hits`), in `brewing-small` neither box 2 nor
   box 3 nor Clear. It keeps a least height and the panel scrolls (GM6-36).
2. *A part's card on the anvil is cut off* at the end of the panel's contents: the main part's by 4 px, those of the two others all but
   their top, until one scrolls. It lies over the window, whole (GM6-34).
3. *The Apothecary's details keep what is gone:* the recipe just learnt with its price, the potions just sold. They go on to the first
   entry, as the shop window's do (GM6-33).
4. *An artifact's details in the General Store* have its picture and its badge twice: once each (GM6-32).
5. *A reforge often leaves the name as it was,* so "X was reforged into X" and "Becomes X" say nothing. The message names the changed
   parts then (GM6-35).

**Left out:** Hearth Home's forge (GM13), the Magic Tower and the Institute (GM7), the Church's store; the map's buttons, Rest,
Camp and the pack's Use (B5); "That piece is no longer there." (only by T 3); the shelves changing under an open window (T 14: the
port says so, the old game doesn't); a shop with no stock (it can't happen); the bubbling brew (its values: `Survey/towns-alchemy.md`
8.4); larger windows (the dialog ends at 1280 × 900).

**What the engine laid out differently.** 26 of the 116 layout tests failed at first, for five places in the shared layout, all mended
the same day after Blink's source (Chromium 152); each rule has a layout fixture measured in Chromium at 1, 1.65 and a page zoom:

- *`ch` and `ex`* were half an em. They are the font's "0" and x-height now, at the element's size, for `font-size` itself at its
  parent's (`StyleEngine.MeasureFont`, asked only where a stylesheet uses them; half an em where there is no font). That closes the
  small task open since GM1 step 10. The stylesheets' widths in em stay, they are approved looks. Fixture `font-units`.
- *A space at a block's end or before a break* is taken away before the text is shaped, so the letter before it isn't kerned with it
  (`InlineLayout.EndText`; `RemoveTrailingCollapsibleSpace`): a list's count stood 0.7 px too far left. Fixture `text-ends`.
- *The bottom margin at a scrolling box's end* is the one that collapsed out of its last descendants, not only the last child's own;
  and a box whose margins collapse through it stands above its own bottom margin. Fixture `scroll-ends`.
- *Letters' widths* are whole 1/65536 px, truncated, kerning rounded as HarfBuzz rounds it, and a text's positions are their exact
  sums rounded up to 1/64 px (Blink's `TextRunLayoutUnit` and `ToCeil`). By that a line that starts in the middle of a text fits or doesn't, a word's least
  width is found, and a line whose last letter is wider without the space after it breaks earlier; a line kerned from its start to its
  end is shaped by itself, and one that comes out too wide by itself is broken again, a pixel narrower (`HandleOverflow`). Until now a text could wrap in the
  very width it had asked for (`background-clip-text` had begun to). Fixtures `text-fits` (123 phrases in their own width, among others) and `least-widths` (240 columns side by side).
- *A name cut by "…"*: the "…" is as wide as Blink's (rounded up to 1/64 px, without the text's letter spacing), and what lies behind
  it still counts for the boxes around it, the line's height and the scroll width. Fixture `text-cuts`.

**Checked:** I looked at every picture, the seven at 1.65 too, and at each whole picture of the first run. The set made again in the
reversed order has the same layout, markup and texts in all of the then 58 states at both scales, and the same pictures byte for byte but two:
`brewing-collected`, and `brewing-known` at 1.65, differ by 1 of 255 in a few pixels. `TownReferenceTests`, 185 tests, all pass
with the places above mended. Seven things broken on purpose (a state missing at 1.65, a picture missing from the list, one
missing from the folder, one of another size, a changed source, a box moved by 3 px, the focus not written down) were each noticed.
Of the 27 rules of the layout mended or added for it (letters' widths, line breaks, `ch` and `ex`, scroll ends, cut texts), each broken
once, 26 were noticed; the other one can make no difference (`ch` read before the text's own font is known).

### A mod's faults in the shops (2026-12-23)

A review of the shops, the anvil and the Apothecary found faults only a mod's data can cause. What happens to each now: a
**rune of a rarity without a price** (all but rare, epic and legendary) adds nothing to its piece's price (it made the price no
number, and selling the piece emptied the purse), and `ShopRules.Earn` never takes coins, whatever it is given. **The anvil**
refuses a part unless the new id gives back exactly the parts chosen ("That part can't go on this piece.", nothing paid): two
mods, each fine by itself, can bring the same code twice, and the piece became the other's or an unreadable one. **A shelf** takes
a forged piece only as its id reads (`StockMaker.Made`): one the forge can't make or no rule can read costs a try, never the
stock, and an offer like that leaves its place to a piece of armour. **An offer** whose cost isn't a whole number, 1 or more,
isn't made (`ShopOffers.In`); it gave the piece away, and the mod check tells the modder too (GM6-41, `ItemChecks.CostQuantity`, the
same rule and words as for an artifact's offer). The rest is cured in the forge's own rules and checks (Arms.md, step 3's
"The checks" and step 7's "Ported as it is"). Held by `ModFaultTests` (made-up entries over the game's data) and
`ForgeRecordTests`; the game's own goods, prices and draws are the old game's as before (the oracle's tests unchanged). The same guard, `ItemRules.Forged`, stands
where a masterwork is found after a battle (one nobody can make isn't there; it stopped the battle's end with an error) and where Dev Mode's
catalogue forges.

### Step B2: the shop window (2026-12-23)

Buy and Sell for the Blacksmith, the Tailor and the General Store, in the old window's markup and classes. All in
`Statventure.Game/Screens/Shops/`; the few rules of its own style are in `Assets/UI/styles/shop.css`.

- **`TownShops`** is what stands behind every shop's window: where the hero is, the hour, the goods, buying and selling for the
  open character. One for all windows, so that they share the goods. Every change to `Place`, `Minutes` or `Busy` makes an open
  window look again.
- **`ShopFrame`** is the window itself (GM6-P11), for the anvil (B3), the Apothecary (B4), GM7 and GM13: `new(ui, prefix, …, tabs)`
  makes one with its own ids; `Hall`, `Toolbar`, `Workspace`, `Detail` and `List` are open for a shop's own parts. It does what all
  shops do alike:
  - a row pointed at or focused shows its details; when that entry is gone, the first one's (GM6-33);
  - when a click writes the list again, it stays scrolled where it was and the focus stays in the window, so Escape always closes
    it (T 7): on the same button, else on its row, else on the row now in its place, else on the tab. Never on another
    row's button, or a second press of the key would sell something else. The focus given back so doesn't change the details;
  - the line for messages has its room from the start, so no message moves the panels (A 22);
  - the pictures asked for by `IItemViews` are let go when the list or the details are written again and when the window closes.
- **`ShopScreen`** is the three shops' own: the command `open-shop <blacksmith|tailor|general>`, on only where `MayTrade` says so (a character,
  a place, not `Busy`; one lock for buying and selling, T 11). It shuts when that ends or the place changes. A refused purchase
  plays the refusal's sound; coins are C7's.
- **`ShopMarkup`** has the rows, the details and all words; the Apothecary's lists can use its rows.

**What a player sees that the old window hadn't:** "New goods in 3 hours" in the heading, in whole hours, readable now (GM6-26, T 15), and
"New goods have arrived." when they change under an open window (GM6-25); a question before one favourite is sold (GM6-27); what is sold out
isn't counted in the line about the goods (T 16), which has words for one and for none; an artifact's picture and badge once (GM6-32).

**One price everywhere** (T 8, GM6-29): `InventoryState.Bonuses` are the hero's own, so the pack's, the catalogue's and the shop's details all
show what a sale really pays (`TradeRules.SalePriceOf`). Without a Treasure Seeker nothing changes: no captured text of the inventory or the
catalogue is another. A smith's own offer names its place in the shop ("5 × Blood Crystal · Ravenwatch blacksmith").

**The seams** (all on `TownShops`): `Place`, `Minutes` and `Busy` for GM4 and GM5; the carriage is the world's and the goods (`TownShops.State`) are the save's since 2027-01-01; the classes' prices go into `InventoryState.Bonuses` (GM8), the companions' Treasure Seekers too (GM11).
**Without a map** Dev Mode opens the shops in a made-up castle city, "Nowhere", at 08:00.

**Left out, each where it belongs:** the "Reforge" tab (B3), the room (C2) and the pictures of traps, supplies and the carriage (C6), the coins'
sounds (C7): all done since; the live pictures of forged pieces (GM3 step 20: the boxes show their ground until then).

**What the engine painted differently.** Side by side with the captures, a panel's shadow fell on the wrong panel. The two change places by
`order`, and Chromium lists the layers of flex and grid items by it too, out of flow ones as order 0
(`PaintLayerStackingNode::CollectLayers`); the engine took them in the page's order. `UiPainter.ChildrenOf` does it now. Eleven groups of
overlapping boxes measured in Chromium hold it (`PaintOrderReferenceTests`, `Golden/ui-paint-order@1.png`).

**Checked.** `ShopReferenceTests`: all 23 captured states of Buy and Sell, at 1 and 1.65, brought about in the port's own window with the same hero, goods and
presses; every element lies within half a pixel of the old one's and every text says the same. What differs on purpose is named there:
the goods sold out not counted, the price in the General Store's details, the artifact's picture and badge once, "Against monster" (as in the
pack until GM9); and what is put back as it was before the comparison, so that all around it can be compared: the Reforge tab's place, the old words
about the next goods, the line for messages without its room. `ShopScreenTests`: the window's own behaviour. `TradeRulesTests` has one more, for what the
rows ask before a click (`PriceLabelOf`, `CanPay`). I looked at 11 of the states beside their pictures (light and dark, 1440 × 950, 900 × 700,
820 × 600, two of them also at 1.65). Broken on purpose: 107 places in the
shops' code and rules, 3 rules of `shop.css`, 2 in the painter. 13 of the 107 weren't noticed at first, so tests were added for them; now every one is.

### Step B3: the anvil's tab (2026-12-24)

"Reforge" in the Blacksmith's and the Tailor's window, in the old window's markup and classes, over step A5's rules. In
`Statventure.Game/Screens/Shops/`; the few rules of its own style are in `Assets/UI/styles/shop.css`, "The anvil's tab".

- **`AnvilTab`** is the tab: what lies on the anvil, the parts chosen, which list is open, and the card. It is made with a `ShopFrame`, `TownShops`
  and a way to answer, and told its `Kind`; the Institute (GM7) and Hearth Home (GM13) can use it as it is. It works out nothing itself: the pieces, the
  options and the offer are `Anvil`'s, asked again whenever the window is written. What lay there is looked for again each time and taken off when its
  owner no longer has it. `ShopScreen` empties it when the window opens and when a tab is chosen (T 3); a later shop with an anvil must too.
- **`AnvilMarkup`** has its rows, the stage and all words.
- **A cheaper part** (GM6-20) shows its saving, and small under it "Total 7 Gold · 20 Silver" (GM6-52). Only a staff's or a wand's part can be one, so it is first
  seen in GM7; the tests open an Institute's anvil for it.
- **The card** of the part pointed at, else of the one the keyboard is on, lies over the window (GM6-34): under its part as in the old
  window, above it where there is no room below, moved with it when a panel scrolls or the window's size changes, and hidden
  while its part is scrolled out of sight. Escape closes a card that can be seen first, then the window.
- **The keyboard does all of it** (T 7): a piece placed puts the focus on part 2, a part chosen on that part, a reforge on part 2, a piece taken off
  on the free slot. What the keyboard reaches is scrolled into view, in every shop's window.
- **What a reforge says when the name stays** (GM6-35) is `Anvil`'s: "Empowered Lumium Greataxe was reforged: Silver Handle, Iron Pommel.", and
  "Quenchwood Pommel by Dwarven" where only the maker is another.

**Small additions to step B2's window:** `ShopFrame.BeforeEscape`, asked before Escape closes the window; the keyboard's focus scrolled into view there;
`ShopMarkup.Row` without a price.

**The seams** (on `TownShops`): `Companions` (`ICompanionGear`: `Now`, `Keep`) for GM11, and until then only the hero's own pieces are listed;
`Reforged`, the counts (GM6-11), in `TownShops.State`, which is the save's since 2027-01-01. A reforge changes purse, gear, counts
and companions in one save.

**Left out, each where it belongs:** the anvil and its sparks (C3) and the sounds (C7), both done since; "15% off here" (GM13), the live pictures of the pieces (GM3).

**What differs from the old window on purpose:** the worn copies and the spare ones have rows of their own (GM6-10); why Reforge is off is always written
under it, not only in a tooltip (A 21); an option's words use the row's width (T 5); the card isn't cut off (GM6-34); the message when a name
stays (GM6-35); "Choose a piece from the list", without "on the left", where it isn't in a narrow window.

**Checked.** `ShopReferenceTests`: all 12 captured states of the anvil, at 1 and 1.65, brought about in the port's own window with the same hero and presses; every
element lies within half a pixel of the old one's and every text says the same, but for what differs on purpose, which is named there; the card
(cut off in the captures) is held to the old one line by line. `AnvilTabTests`: the tab's own behaviour, the keyboard, the cards at 1440 × 950 and 820 × 600, a
companion who leaves. `AnvilTests` and `OldAnvilTests`: the new messages (73 of the old game's 109 reforges leave the name as it was). I looked at ten of
the states beside their pictures (light and dark, 1 and 1.65, 1440 × 950 and 820 × 600) and at an Institute's anvil for the saving. Broken on purpose: 114 places in the code and
16 of `shop.css`; 17 weren't noticed at first, so tests were added for them or needless code went. Two can't show: forgetting the chosen parts after a reforge (they
are the piece's own then), and laying the page out before the focus is given (writing the stage already does).

### Step B4: the Apothecary's window (2026-12-24)

Her five menus over B2's window, in the old window's markup and classes: Potions, Ingredients, Brewing, Recipes, Sell. All in
`Statventure.Game/Screens/Shops/`; the few rules of its own style are in `Assets/UI/styles/apothecary.css`.

- **`ApothecaryScreen`** is the window: the command `open-apothecary`, on only where `MayTrade` says so, as `open-shop`. It opens on Potions
  with nothing in the details ("Hover over an entry …", as the old one); from the first row pointed at on, what is gone gives way to
  the first entry (GM6-33). It shuts when the hero can't trade here any more.
- **`CauldronPanel`** is the cauldron: the three boxes, the pot with its field, Brew, Clear, the pack's ingredients. It shows and passes on
  what is pressed; the rules are `AlchemyRules`'. **Everything is a button, so mouse and keyboard do the same** (the old window had no
  dragging either). What is off looks so (`aria-disabled`) but isn't `disabled`: it can be pressed and says why (A 21), and it keeps the
  focus when a press turns it off, as Brew does by brewing and an ingredient by its last copy (A 19). The boxes, the pot and the two
  buttons stay the same elements while the window lives; only the ingredients are written again.
- What lies in the boxes stays there through all five menus and is out of what she buys (A 17); when the window closes, the boxes are
  empty.
- **Brew** puts the potion into the pack at once (GM6-4). The pot bubbles for 1.2 seconds, as the old one, and nothing waits for it: the
  next brew can follow. What was brewed comes up over it meanwhile (GM6-48).
- **`ApothecaryMarkup`** has her rows and words. An entry of the recipes' lists is the recipe's own id, not its potion's: a mod's may differ.
- **`TownShops`** has more for her: `Learned` (the recipes bought since the character was opened), `Herbs` (her stock here),
  `StockUpApothecary`, `Learn`. One `TownShops` for both screens (`StatFickGame.NewScreens`).

**In the shared window** four things are new: a `ShopTab` can name the `data-mode` its panels lie by (hers are "buy", "brewing" and "sell"); `ShopFrame.ShowPart`
writes a part of a shop's own with its pictures and lets the old ones go; every picture in the window is let go when it closes,
not only the list's and the details'; a row can have no price (a recipe the hero knows).

**What a player sees that the old window hadn't:** how many recipes she still offers (GM6-24) and lines for none, how many of the region's rarer
ingredients she has, none too (GM6-14), "restocked every 12 hours" (GM6-3), the countdown (GM6-26), "Sold out" in the details, a question before a
favourite is sold, a word for every button that does nothing. Inks that can be read: the potion's name on the pot and "You carry no
ingredients." on the dark panel, the recipes' counts on the parchment (A 20). Brew and Clear in the window's dress (they were the browser's
grey buttons).

**The cauldron's room** (GM6-36): the pot's row is never lower than 160 px, in a window under 700 px high 108, which is what the field on the
pot needs; the drawing is as high as its row, at most the old 210 px; the panel scrolls to the ingredients. So boxes, pot, Brew and Clear show
at 820 × 600 without scrolling, with all 56 ingredients too.

**The seams:** `Learned` and her stock live in `TownShops.State`, which is the save's since 2027-01-01; the counts
go up in `ApothecaryScreen.Brew` (one potion) and `Sell` (`Sale.Count`). The room's place is `#apothecary-scene` (C2). The pot is a `surface` (`IFixtureViews`, step C3). The potions' and ingredients' pictures
are `surface`s asked for by `IItemViews` (C4, C5): 66 × 42 in the rows, 42 × 42 round in the boxes and among the ingredients.

**Left out, each where it belongs:** what Alchemists read and Assimilators ate in an ingredient's details (GM8), Use in the pack (B5), the save (A8).

**Checked.** `ApothecaryReferenceTests`: 22 of her 23 captured states (all but `brewing-ready`, GM6-4), at 1 and 1.65, brought about in the port's window
with the same hero, goods and presses; every element lies within half a pixel of the old one's and every text says the same. What differs on
purpose is named there. Not compared: the details in `recipes-learned` and `apothecary-sold` (GM6-33) and in `ingredients-lore` (GM8). Put back before
the comparison, so that all around it can be compared: the line about the menu where the port has its own, the words about the next goods, the
line for messages without its room, the plain Brew and Clear, the pot without room in `brewing-full-dark` and `brewing-small`.
`ApothecaryScreenTests`: the window's own behaviour, the pointer reaching all of the cauldron at both sizes, the inks' contrast (4.5 : 1) in both
themes, Brew and Clear in the menus' colours. I looked at 16 of the states beside their pictures (light and dark, 1440 × 950 and 820 × 600, two
of them also at 1.65), and ran the real program: a hero made, her window opened by the command, an ingredient bought, the cauldron shown. Broken
on purpose: 144 places in the code; 16 weren't noticed at first. Tests were added for 14 of them, one was a line that did nothing (taken
out), and one can't be noticed (the panels' layout before the window was ever opened). 16 more in `apothecary.css`: 15 noticed, one
a number the old sheet already had (taken out).

### Step B5, first part: Use in the pack (2026-12-24)

A potion that is drunk outside a battle has **Use** in the inventory, right of its star: the ten Health and Mana Potions and Panacea
(`PotionRules.DrunkOutside`). The three cures have none (GM6-12). Camping Supplies have none either, as in the old game: only the map's Camp
uses them, and their details say "Used from the regional map". The rest of B5, Rest, Camp and "You can rest here.", waits for GM4's map.

- **The button** is `InventoryMarkup.Use`, the old one's markup and words. On, its tooltip is "Use it now, outside battle"; off, it looks faint, can be pressed and says why (GM6-62), its tooltip the reason by
  `PotionRules.WhyNot`: "Already at full strength", for an undead "Potions can't heal you" (A 5). During a battle it is grey with
  "Locked during a battle" (GM5-11), and free as soon as the battle is decided.
- **Pressed** (`InventoryScreen.Drink`), the hero drinks by `PotionRules.Drink`: HP and Mana go up, one copy goes, with the last one the star
  too, the save is changed (and with it the list, the sheet's numbers and bars behind the window), and the line under the list says
  "You drink Potion of Health: +84 HP.". Whatever the button shows, a press that would do nothing, or one during a battle, changes nothing: it says why, with
  `ui-refused`.
- **The focus** stays on Use as long as it can be pressed, so the key pressed again drinks the next one. When the hero is full it stays there, and Use then says why (GM6-62); when the last
  copy is gone, to the row now in its place (or the one above, or the category's button), whose details are shown. It never comes to another potion's Use.
  The old game lost it at every use, and kept the details of what was gone. `FocusKept.OverRows` does it for any list whose rows have a key, the shops' too.
- **In the engine:** an element that a click's own handler took out of the page was entered once more when the button was let go (`mouseenter` on what is
  gone), and the pack showed the drunk potion's details again. `UiInput.UpdateHover` enters only what is in the page, as Blink's `BuildAncestorChain`.

**The seams.** GM11: the list of who drinks (`item-use-target`) stands before the button in `InventoryMarkup.Use`; `WhyNot` and `Drink` take the companion and the
companions already (both none now), and Use is on when anybody can drink. The choice has to outlive a use (A 26). GM8: `PotionBonuses` in
`InventoryScreen.Drink`, none now (Quartermaster). A8: nothing, the hero's save has it all. C5: the potion's picture in its row, a `surface` as every item's.

**Checked.** The old pack is captured in four states more (`pack-use`, `pack-use-full-dark`, `pack-used`, `pack-use-small`) with
`make-town-references.sh`, which now makes 62; the other 58 came out byte for byte as they were. They were made in a cloud session, as the 58, and are to be made
again on the user's PC. `PackReferenceTests`: the port's pack in the same four states at 1 and 1.65, every element within half a pixel of the
old one's and every text the same; put back before it compares: the line with "Refresh files" (GM3-P38), the rows without their pictures (Q6).
`InventoryTextsTests` has the old code's own 12 cases (`inventory.cjs`, part "potions"): five packs of every such potion, one mixed, six drunk; otherwise on purpose are
the cures (GM6-12) and the undead's words (A 5), counted. `PackPotionTests` has the rest, `FocusKeptTests` the focus, `BattleLockTests` the lock, `UiInputTests`
the engine's. I looked at the four states, light and dark, and ran the real program: a potion bought, Use grey at full HP, Titan's Band put on (32 of 36 HP), Use
pressed ("+4 HP."), and 36 of 36 with the potion gone after a new start. Broken on purpose: 53 places; three weren't noticed at first, tests were added for two, the third
was one that a test of the equip buttons notices.

### Step C7: the towns' sounds (2026-12-24)

One sound for each thing that is done, none for what has one (GM6-2, GM6-68 to GM6-73):

| Moment | Sound | Why |
| --- | --- | --- |
| Something bought, the carriage | `coins` | Two coins on the counter. Heard often, so 3 dB softer, its pitch ±3 % by chance |
| Something sold: one, a row's all, all non-favourites; after the question's yes too | `item-sold` | A handful of coins into the purse: what comes in sounds otherwise than what goes out (GM6-70). As soft as `coins` |
| A recipe learnt | `recipe-learnt` | A page turned, and the quill writes it down; the coins it costs aren't heard (GM6-72) |
| A shop entered or left, all four, however its window closes | `shop-door` | In place of `ui-open` and `ui-close`: one goes through a door, and one action makes one sound |
| A piece laid on the anvil | `piece-laid` | |
| A reforge paid and done | `item-forged` | The one hammer strike of Dev Mode's forge (GM6-71) |
| An ingredient laid in a box; a recipe's three at once | `ingredient-added` | Once for the three. Heard often, so as `coins` |
| A brew | `potion-brewed` | The bubbling and its end in one sound, 1.2 s, as long as the pot bubbles; one voice, so the next brew takes over from the last |
| A potion drunk from the pack | `potion-uncorked` | The cork is pulled, one gulp (GM6-63): in place of the press of Use. In a battle it stays `potion-drunk`, two gulps, which goes with the figure's drinking |

As they were: every refusal (`ui-refused`), tabs, parts and options, a piece taken off the anvil, an ingredient taken out and "Clear" (`ui-press`), the question before a favourite is sold (`ui-open`,
`ui-close`). New goods arriving in an open window are silent: nobody did anything.

**The wiring.** `SoundNames.Towns` lists the eight; `GameSounds.Weight` gives them 5, as the gear's, so each is heard instead of the click or the window it comes with. `ShopScreen` and `ApothecaryScreen` ask for the
door as they open, `ShopFrame` as its window closes; their `Answer(message, done, sound)` asks for the thing's sound when it is done and for the refusal's when not. `AnvilTab` asks for its two itself, so a later shop
with an anvil (the Institute, Hearth Home) has them. The pack asks for its own in `InventoryScreen.Drink`, once the potion is drunk; a refusal there has the refusal's sound. What each patch is: `Docs/Audio.md`, "The game's sound effects".

**Checked.** The user heard them on two pages of three candidates each, nobody in the game yet. Rendered by the engine's own graph and in Chromium's OfflineAudioContext: the same within Chromium's summing order.
`TownSoundsTests` (6): what is heard at each moment in the three windows, once, and the refusal's sound when it is refused; `PackPotionTests`: the potion's in the pack; `SoundNamesTests`, `GameSoundsTests`: the names, the weight, each alone over its click.
For the three of the second page 20 places broken on purpose, all noticed.

**Worth knowing.** A window closed while the pot bubbles doesn't stop the sound; it runs out within 1.2 s (an effect can't be stopped). `coins` could serve the inn's 25 Silver (B5) too.

### Step D1, first part: the towns checked and played (2026-12-24)

What the old game's checks, its faults and the decisions ask of the towns was held against the port, rule by rule.

Each rule, fault and decision with the test that holds it: `Docs/Game/Survey/towns-checks.md`.

- **The old checks** (166 rules, parts 11 and 12 of the two surveys): 108 were held by a test, 16 had none or only a part and have one now, 11 are otherwise on
  purpose and held so, 5 ask for what the old game itself no longer had, 26 belong to steps that aren't built (A7, A8, B5's rest, C, GM4, GM5, GM7 to GM13).
- **The faults** (T 1 to T 18, A 1 to A 31): 34 mended and held, 3 kept on purpose (A 10, A 27, A 28), 11 open with their steps, and **A 8 came over**: "+10% hit chance with
  weapons" (Hawkeye Drops) and "-15% hit chance" (Blinding Powder) change Accuracy, not the chance. (Mended since: GM6-64.)
- **The decisions**: all that can be built today are built as worded, each held by a test; GM6-57 was the only one without. Open then: GM6-1, 2, 9, 15, 16, 45, 58, P10, P12.

New tests: `ShopScreenTests.ACitysOwnOfferIsPaidInCrystalsAlone` (Ravenwatch's Bloody Mary, from the refusal to its resale), `AlchemyContentTests` (what potions, poisons,
ingredients and recipes keep to whatever their numbers; `ItemDataTests` holds them equal to the old files only as long as nobody changes one on purpose),
`AnvilTabTests.ThePartWhoseListIsOpenIsOutlinedOnce`, and in `StartSequenceTests.NoShopCanBeUsedInABattle` two shops' windows left open: they shut as the battle begins.

**A day in a town, end to end.** `Tools/Scripts/end-to-end.sh` plays it on the packaged game (`town_runs` in `Tools/Packaging/end_to_end.py`): nine starts on a per-user folder of
their own, in Dev Mode's "Nowhere". A hero made, 99 Platinum, a longsword and a mace forged, a purchase at the Blacksmith's, the mace a favourite: the sale asked about, kept
and then made, the worn sword reforged; a purchase at the Tailor's and the General Store's; at the Apothecary's a potion, three ingredients and a recipe bought
and a potion brewed; that potion drunk from the pack; a battle begun over an open shop; and the hero opened again with the same purse and pack. Every coin is reckoned
after from shop to shop: for that a shop's first line in the log ends with the purse (`TownShops.PurseSaid`). Goods, learnt recipes and counts aren't looked for
after a start (they are since 2027-01-01, GM6-202); the recipe learnt is brewed in `ApothecaryScreenTests.ARecipeBoughtIsTheHerosForGood`.

**One way to keep the focus in a list.** `ShopFrame.ShowList` uses `FocusKept.OverRows` now. A row that can have the focus itself has it when its button can't any more (in the
shops), else its first control has it (in the pack, as before).

**Checked.** 57 of 57 expectations of the day in a town held on the worktree's own build under Xvfb; the whole of `end-to-end.sh` on packages wasn't run. All tests of the shops,
the pack, the focus and the items' rules: 420 of 420. Broken on purpose: 38 places (the focus in a list, the purse in the log, the windows shut by a battle, a city's own offer,
the outline, ten entries of the data); every one is noticed. I looked at the windows of the real program, light and dark, at 1440 × 950 and 820 × 600. Seen and left, for they
are the old window's or belong to C: at 820 × 600 a shop's list shows less than one row, its Buy below the fold (GM6-45, GM6-58); the pack's rows say "Consumable · Consumable"
of traps and potions; the countdown is in capitals at the three shops and not at the Apothecary's. Seen and the engine's: a button that turns off under a still
pointer shows its reason at once, and at the cauldron's lowest row that lies over the message about what was just done. (Mended since: GM6-65, 66, 67.)

### The answers of 2026-12-24 in the windows and the pack (2026-12-24)

What eight of the user's answers change (GM6-48, 52, 55, 62, 64 to 67; "What the answers change", 2 to 4). The sounds are apart.

- **"Accuracy"** (GM6-64). Hawkeye Drops, Blinding Powder and four artifacts (Steady-Eye Lens, Wraithguard, Sunforged Sigil, Hawkwind Fletch) say
  Accuracy where they said hit chance, and so does `EffectWords`. The rule is the old one. "Critical hit chance" stays: that is the chance itself. The battle's rules and
  `AccuracyTitle` still say how a hit chance comes of Accuracy and Evasion. The old results are read with the new words (`OldGameReference.Reworded`), as with the healing gear's.
- **"Consumable · Potion"** (GM6-65): `ItemRules.ItemKindLabel` says what a consumable is used as: Potion (50), Poison (12), Trap (8), and "Supplies" for Camping
  Supplies. It shows in the pack's and the catalogue's rows.
- **A word once** (GM6-74): `ItemRules.ItemWords` says what a row calls an item: its category and its kind, or the one word both are. The pack (`InventoryMarkup.Row`) and the catalogue (`CatalogueMarkup.Words`)
  both take it from there, so they can't part. It changes the rows of the 85 artifacts (a masterwork artifact at any level too), the 5 key items and the 56 ingredients: "Artifact", "Key Item", "Ingredient"
  in the pack; "Artifact · 1 Platinum · 60 Gold", "Key Item · Not sold by shops", "Ingredient · Not sold by shops" in the catalogue. In the pack a masterwork artifact's words took
  two lines (in a window 1440 wide the second "Artifact" didn't fit beside "Masterwork"); they take one now, and the row is 22 px lower. Nothing else changes: a consumable has "Consumable · Trap", a rune "Rune · Scaling rune", an id that nothing loaded knows "Artifact · Unavailable", and no weapon type, armour type or masterwork of the
  forge is called "Weapon" or "Armor".
- **"Trap" and "Supplies" in the details** (GM6-75), over the name in capitals and as the badge, in the pack and in the General Store: `ItemRules.ConsumableKind` is the one place that says what a consumable is
  called (`ConsumableUse`, the same by now, is gone). The Apothecary has only potions and poisons, and the battle's item picker names no kind: nothing changes there.
- **The countdown** has no capitals in any of the four shops (GM6-67, `shop.css`).
- **At the anvil** a part's saving has "Total 7 Gold · 20 Silver" under it (GM6-52; only a staff's or a wand's part can save, so GM7 shows it first). Where the
  piece keeps its name, the line under the parts is "New: Silver Handle, Iron Pommel" in place of "Becomes …" (GM6-55): the words of the message (GM6-35), both from
  `Anvil.ChangedParts`. A staff's rarity is its handle's and isn't in its name, so another one stands before the parts: "New: Rare Quenchwood Handle".
- **Use** that would do nothing is faint and can be pressed (GM6-62): `aria-disabled`, as the cauldron's buttons. It then says why in the line under the list, with `ui-refused`; the
  reason is its tooltip too. It keeps the focus when the hero is full, so the key pressed once more says why. During a battle it is `disabled`, as before (GM6-59).
- **Tooltips after a move** (GM6-66, the engine's): `UiDocument.TooltipsNeedMoves`, off by default (Chromium's way, which the editor and the comparisons keep); `GameUi` turns it on.
  *The rule:* the text the pointer came to by moving shows half a second after it rests, as in Chromium, also when its control is written anew meanwhile with the same words. If
  another text comes under the pointer while it rests, because the control changed, appeared or was scrolled there, the old tooltip goes, and the new one waits until the
  pointer has moved to another point (or comes back into the window). A move while a scrollbar is held counts.
- **The potion over the pot** (GM6-48): `CauldronPanel.Bubble` shows what was brewed for the 1.2 seconds the pot bubbles, 42 × 42 as in the boxes, above the field's one line. It
  comes up from behind that line, stands, and fades; with reduced motion it only stands there. It covers no word, button or box, and the pointer goes through it. If all three boxes
  are filled again before that, it goes at once, for the field then shows what they make. Since C3 it is the flask's model that comes up out of the brew (`PotView`).

**Checked.** Every item has tests of its own (`ConsumableTextsTests`, `AnvilTabTests`, `PackPotionTests`, `ShopScreenTests`, `ApothecaryScreenTests`, `UiTooltipTests`); the comparisons with the
old game name what now says something else (`OldGameReference.Reworded`, `PackReferenceTests`, `ShopReferenceTests`, `ApothecaryReferenceTests`, `CatalogueTextsTests`). Three of the catalogue's pictures were made
again in Chromium 152 (`game-screen-catalogue-end-light`, `-filter-consumable-light`, `-plain-dark`). On a busy machine two of them came out before all was painted: a new golden is to be looked at beside the old
one before it is committed. I looked at the potion over the pot at 1280 × 720 and 820 × 600, light and dark, at four moments: the first look's glow was too faint and too low, and was changed. Broken on
purpose: 49 places (8 in the rules, 9 in the tooltips, 18 in the screens, 14 in the css); 47 were noticed, a test was added for one (the cursor over a faint Use), and one can't be noticed (three full boxes
have taken the last potion away before the next is brewed).

- **The same words everywhere** (GM6-77 to GM6-79). The shops' rows take theirs from `ItemRules.ItemWords` too (`ShopMarkup.Kind`; a forged piece's level after them); `ItemRules.ConsumableUsage` begins with what the
  thing is called; an artifact has one badge wherever its details stand. Held by `ShopScreenTests.TheRowsSayWhatThePackSays`; the comparisons with the old windows put the old words back and name them
  (`ShopReferenceTests.OldRows`, `ConsumableTextsTests`, `InventoryTextsTests.OldDetails`). The pictures `game-screen-inventory-artifact-light`, `-masterwork-artifact-dark` and `-slot-artifact-light` were made again.

**Checked (GM6-74, GM6-75).** `ConsumableTextsTests.AWordIsSaidOnce` looks at every item of the data, every type and every masterwork; `CatalogueTextsTests.ThePackAndTheCatalogueSayTheSameWords` holds each item's row in one
window against the other's. The comparisons with the old game name both: `InventoryTextsTests` and `CatalogueTextsTests` (`SaidOnce`: 34 and 1,274 old rows said a word twice), `ConsumableTextsTests` (eight traps and
Camping Supplies), `ShopReferenceTests.LikeTheOld` (the Smoke Trap's details in three states). Five of the screens' pictures were made again in Chromium 152 (`game-screen-inventory-filter-artifact-dark`,
`-inventory-slot-artifact-light`, `-inventory-long-name-end-light`, `-catalogue-filter-artifact-dark`, `-catalogue-slot-artifact-light`), and looked at beside the old ones. The list of the fixtures changes for 32 more, whose
changed rows are out of sight: captured again too, they differ from the committed
ones by more than 12 levels in at most 34 pixels of the list's scrollbar, and in the hero's Armor and Evasion, dimmed behind the window, which count what is worn since an earlier step; those pictures stay. Broken
on purpose: 25 places (13 in the rules, 12 in the windows), every one noticed.

**Checked (GM6-77 to GM6-79).** 2026-12-24, lavapipe only: the tests of the item texts, the pack, the catalogue, the shops and the Apothecary, and every painted screen (626 of 628 passed; the two others
were wrong expectations of the new test, mended; then 373 of 373 with the final test and pictures); five rules broken on purpose, all noticed. Not run: a graphics card, Windows.

### Step A7: rest and camp (2026-12-24)

Rules and words only; the map isn't there yet (B5's rest).

- **`RestRules`** (`Shops/`): `Rest(place, hero, companions, busy)` and `Camp(hero, companions, keepChance, random, busy)` give back a `Rested`: the hero, the companions, the words for the status
  line, the minutes to pass (600, 480) and why not (`RestRefusal`, then the very same party and 0 minutes). `WhyNoRest` and `WhyNoCamp` ask the same without doing it.
- **Who may.** Rest: in a settlement with 15 Silver (town) or 25 (castle city), whoever travels along. Camp: with Camping Supplies in the pack, anywhere, in a settlement too. Neither during a battle, a
  waiting encounter or a journey (the shops' one lock, `TownShops.Busy`). At full strength both work: they pass the time.
- **What it gives.** Everybody all HP and Mana, but no HP to whom nothing heals, hero or companion (GM6-16). The words and the buttons' tooltips are the
  old ones for every party: "HP and Mana fully restored." (GM6-95).
- **Camping Supplies:** one set goes, the first in the pack, a favourite's star with the last (T 12). `keepChance` is the classes' (GM8); the draw is always taken, as in the old game (GM6-P2).
- **`TownButtons`** (`Game/Statventure.Game/Screens/Shops/`), pure: `Shown` gives the bar's buttons in the old order with ids, keys (C R B G O U), words, tooltips and commands (`rest`, `camp`, `open-shop …`,
  `open-apothecary`); `Html` writes one; `Arrived` is the arrival's sentence (GM4-P2; to one too poor to rest only "Arrived in Alderkeep.", GM6-97). Too poor, Rest stays, faint, with "You need 25 Silver to rest here" as its tooltip; pressed, it says so (GM6-9, as GM6-47).

**Checked.** `OldRestTests`: the old game's cases of `town-rest`, step by step: 25 rests, 87 camps, 55 refused; all with the same words. Otherwise on purpose: 22 too poor (GM6-9: the old button was
gone), 9 undead companions (GM6-16), 1 star (T 12), 33 refusals that were silent. `RestRulesTests`; `TownButtonsTests`: the 17 looks at the old map, 4 of them too poor.

### Step A8: what a save keeps of the towns (2026-12-24)

- **`town.state`** (`TownState`, version 1): the goods (`shop.stocks`), the recipes bought, and four counts: items sold, potions brewed, items reforged, bows and crossbows among them (GM6-P10, GM6-11).
  What lies in the cauldron's boxes isn't saved, as in the old game (A6).
- **`TownShops` holds one** (`State`); its `Stocks`, `Learned` and `Reforged` are views of it. A sale counts `Sale.Count` items, a brew one potion, before the hero is written, so that one save has both.
- **Only the goods of now are kept.** Every shop's goods change at the same moment (GM6-P3), so when new ones are made, those of past windows go, in all settlements (`ShopStocks.Current`). The save
  doesn't grow with each settlement seen (a castle city's shelves are about 2.5 KB, a town's 1.4).
- **On opening** (`Corrected`, silently, the very same when nothing is wrong): counts not below 0, no more bows than items reforged, each recipe once (one whose mod is gone stays and works again
  when it is back). A shelf loses what can't lie on it: something unknown, another shop's goods, an artifact in the General Store, another settlement's own offer, and what no shop sells: a masterwork nobody
  offers (any more), an Outlaw's piece, an offer that costs nothing (GM6-41). Nothing lies there twice. The rest stays; the old game made the whole stock anew for one bad piece.

**Checked.** `TownStateTests`: written and read back; each field changed alone is another state and comes back changed (a field added later is found by itself, 29 changes now); two parties with the same draws,
one of which closes the game after everything it does, see and buy the same to the last draw (fault T 1); of the old game's 42 saved shelves the 23 it refused (13 mended, 10 left as they are), the others untouched; whatever a shop can have, at every level, is left
alone. `ModFaultTests.ASavedShelfHasOnlyWhatIsStillSoldThere`: shelves opened with other mods than they were made with. `TownShopsTests`: the counts through the real windows. The layout and a fixture are kept as every record's (`LibraryRecordLayoutTests`).

**Looked over a second time** by another helper the same night: a saved shelf kept what no shop sells any more (a masterwork whose offer went with its mod, an Outlaw's piece, an offer that costs nothing);
mended, with two tests that failed before. 132 rules broken on purpose in both rounds, all noticed but one, a variant of the check for an offer without a price that wasn't run against `ModFaultTests`, the class that holds it. All of the shops' and towns' test classes, the pack's potions, the consumables' texts and the record layouts together on lavapipe: 421 passed.

### Steps C3 to C6: what a town sells and works with, as models (2026-12-25)

Made and judged on three pages by the user (GM6-80 to GM6-94, GM6-120 to GM6-129, GM6-135, GM6-136).

**The models** (`Tools/Models/things/`; its README has the flasks' system, what holds for ingredients and traps, and the files): 62 flasks from one system, 56 ingredients, eight traps, Camping Supplies, the horse carriage; the cauldron
with its brew, ladle, fire, bubble, ring and steam; the anvil, its hammer, a spark; the Tailor's table: 139. `Tools/Scripts/make-parts.sh build things` makes them in Blender and packs them (`Assets/Packs/models-things.pak`, 5.0 MB). In short:

- *A flask's* shape says what it does, the sign on its label exactly what, its finish the rarity; the colour only repeats it.
- *An ingredient* is the thing its name and text say, whole, as it was found, never in a flask. No two look alike at 50 × 32 pixels, for ordinary eyes, for green-blind and red-blind ones, or in grey. That settles the survey's fault A 31 (the
  placeholder pictures mistook some things).
- *A trap* lies on the ground, open, seen from above, what sets it off in the middle.
- *Glass* is a shell of which only the far side is drawn (`Docs/Renderer-3D.md`, "Glass").

**As data:** `models/things/<name>/model` and beside it `models/things/<name>/look` (record `thing.look`, with `thing.tone`: `Data/Things/ThingLook.cs`): the model, its turn and how far from above it is seen, the colours by slot, and the
colour of its brew. An item's name is its id. A mod gives its item a picture, or changes one of the game's, by records at these paths.

**The pictures** (`Figures/`): `ScreenPictures`, made by the game on its window, gives every screen the same set: `LiveItemViews` (the rows, the boxes, the details; through GM3's `ItemPictureViews`, so stills, their cache and the rocking are the one
way of all items; the kind `ItemPictureKind.Thing` stands from the front, seen from as far above as its look says) and `LiveFixtureViews` (the pot, the anvil). What has no look keeps its box's dark ground with the rarity's glow: a mod's item
without one (GM6-121), and **until GM3's step 20 every weapon, armour piece, artifact, key item and rune: `LiveItemViews.PictureOf` is where that step adds them.** The details of a consumable and an ingredient have a picture in the pack, in the
catalogue and in the shops alike, under the badges, 12 px below them (`inventory.css`).

- A list that is written again (a purchase, a tab, a star, a filter) shows its new pictures before it lets the old ones go (`ShopFrame.ShowList`, `InventoryScreen.Render`, `CatalogueScreen.Render`): with the last still shown,
  `StillPictures` gives everything back, and every row would be drawn anew. The pack and its catalogue let their pictures go when they close, as the shops do; opened again, the pack shows its details' picture again.
- A mod's model without a mesh, which the mod check lets pass, isn't seen in the cauldron, and the log says so (`FixtureParts.Of`).

**The cauldron** (`PotView`): what lies in the boxes floats half sunk, its colour water at first, tinted by each ingredient (62, 80 and 95 of a hundred of the way to their mixture, in OKLab: `BrewColours`); a recipe the hero knows has its
potion's colour; three others stay the mixture, so the colour gives no unknown recipe away. A brew takes the old 1.2 seconds: stirred twice round, the ingredients melt, the potion comes up. The words stand beside the pot. It
simmers all the time the tab is open (GM6-122), 30 pictures a second: the fire flickers, the brew heaves a little, what floats bobs, bubbles and steam rise; with nothing in it, water over a low fire.

**The anvil** (`AnvilView`): the hero's own weapon or shield lies on it, put together by the item pictures' own code; reforged, it has the new part and the hammer strikes twice (0.9 s, blows at 0.22 and 0.54, on the sound). Armour, which has
models only as it is worn, stands beside it on a low round of oak (GM6-125, `armour-stand`), on the plain mannequin of the hero's sex and build that the details have (Q8), whole; the hammer strikes the anvil all the same. The Tailor has a table, and every word there says "table". The picture is 420 × 150, in a window lower than 700 px 88 high. At rest the anvil isn't drawn again.

Both are told what to show by `IFixtureViews` (`Screens/Shops/`), which a window without pictures leaves empty. Nothing waits for a movement: the next brew or reforge begins at once, its movement anew. With "Shop animations" off (GM6-165) or the
system's reduced motion there is no movement: the pot stands still, a brew shows its potion over it for the 1.2 seconds, a reforge only the new piece; switched on in the middle of a movement, the same from then on.

**The carriage's details** (GM6-93): "Price 5 Platinum" (or "Owned"; "Not sold yet" only without a world), "TRANSPORT", "Horse Carriage", the badges "Transport" and "Bought once", its picture, "Twice as fast on roads, half again as fast on open land", its price, "A covered
wagon and the horse that draws it. You switch to it on the map." The shop still opens with the first ware's details; with an empty shelf, the carriage's.

**What it costs** (lavapipe on a cloud machine's CPU, 1440 × 900 at 1 and 1.65; no real GPU measured). A still is drawn once, when its row first comes into view, at most six a frame. Scrolled from top to bottom for the first time in 60 frames, a
frame with new stills takes 60 to 104 ms on average (a still 22 to 80 ms; the flasks take the most), the longest 390. Every later pass: at most 0.1 ms in the middle, single frames up to 7, nothing drawn. Kept: all 62 potions 0.6 MB (1.7 at 1.65),
everything the Apothecary buys (118) 1.2 (3.2), the pack with all 127 1.9 (5.2; the bound is 8). Device memory with the window open: 17 to 39 MB more, with the cauldron 50 to 67; all of it back when it closes. The pot, or a turning flask, is drawn
while it moves: on the CPU about 0.1 s a picture, up to 0.26 for a glowing flask.

**Checked:** `ThingLookTests` (every ware has a look and a model and nothing else does; the brews; the record), `LiveItemViewsTests`, `FixtureViewTests`, `ThingGoldenTests` (18 pictures looked at one by one, compared box by box: every ware in a
row, twelve in the details at three moments, the pot in 14 states, the anvil in 12 and low in 5, the table, twelve windows, some also in the light theme and at 820 × 600), and in the windows' own tests what each picture is told. A box of a
golden may differ in one pixel of twenty, and in one of eight in any 32 px square of it (chosen without a real GPU: if one differs more at the edges, `ThingGoldenTests.Match` is the place). 87 rules broken on purpose, one at a time; 17 went unnoticed
at first and have their test now. The old captures: the words over the pot, the small anvil, the picture over the heading and the Tailor's "anvil" are put back before the comparison (`LikeTheOld`), each named there. The program itself was started
and captured in all five windows, on the CPU. Not run: Windows, the user's PC, a real GPU.

### Steps C1 and C2: how the rooms are made (2026-12-24 and 25)

`Tools/Scripts/make-room.sh <room> --out <folder>` makes a room's pictures; how, with which files, and how to add a room: `Tools/Models/rooms/README.md`. No picture is in the repo until the user has seen the new scenes (GM6-164).

- **Two halves.** Blender (`make.py`, Cycles on the CPU) renders the room not as a picture but as measurements: each thing's two tones (GP-11's cel material), how much light each group of lamps throws on every point, place and direction, and, at
  twice the size, which part of which thing stands there. `paint.py` (numpy, scipy, Pillow) paints the hour from that: light in clean steps, shadow tones, the country and the sky, ink, shafts, sparks, steam, glow. A region is a row of
  `tones.REGIONS` (oak, sandstone, granite, basalt) and of the rooms' own tables, its own land out of doors (`country.LAND`) and its own sky (`paint.SKIES`), made after the oak room.
- **Composition:** 1280 × 900 points; what matters stands at y 130 to 350, under the title and above the panels.
- **People:** GP-11's fit bodies (`Tools/Models/anime/`), dressed and posed for each room, the study's heads and hair, faces drawn by `faces.py`, bolder than the study's because a head is only about 45 points high. The game's garments are armour and the
  packs hold no plain clothes, so shirts, aprons and skirts are the rooms' own.
- **What is on the shelves is what the shops sell:** flasks, ingredients, traps, Camping Supplies, the carriage, the cauldron and the Tailor's table are the models of `Tools/Models/things/`; the arms in the castle city's Blacksmith are the game's own.
- **The seven rooms** (survey 8.2; `towerSanctum`, `stormChapel` and the guild halls belong to GM7, GM11 and GM13). What was new when they were first painted; the kept pictures show it:

  | Room | What it is |
  | --- | --- |
  | `smithy`, the town's Blacksmith | all the old room had, where it had it; new a window, two lanterns, a wheel, a crate, flags; the farmer is a woman, the apprentice works the bellows |
  | `store`, the town's General Store | sage-green shelves and counter, the stove, an open shop front with the street in it; the keeper with spectacles and a lantern, the pointing traveller, a girl who reaches for the black cat, the dog |
  | `apothecary`, the town's | (the old room was a stand-in) a niche with 24 flasks, a leaded window over her herb garden, the cauldron on a brick hearth, a chest of small drawers; a patient with a bandaged head and an arm in a sling holds a healing potion |
  | `tailor`, both kinds of place | (a stand-in) a workroom under the slope of the roof, lit through a skylight; the old master pins the sleeve of a customer on the stool, the apprentice sews on the cutters' table |
  | `armshall`, the castle city's Blacksmith | a stone hall, the forge behind a pointed arch, three lancets of coloured glass; a dwarf keeps the counter, a woman is the master at the anvil, a knight tries a sword, the page holds the helm |
  | `emporium`, the castle city's General Store | shelves to the rafters, a great window with the castle in it, ten lanterns of coloured paper, a model ship, a globe, a spyglass; the merchant shows the gravity well to a wizard, a boy on the ladder, a porter |
  | `laboratory`, the castle city's Apothecary | (a stand-in) the round chamber at the top of a tower, the great cauldron on three steps at its heart, two niches of shining flasks on a painted night sky; only the old master, who lets one drop fall into a flask |

- **Time and memory** on the cloud machine (four cores, shared): at 2560 × 1800 with 32 samples a room is measured in 423 to 894 s (4.9 to 5.6 GB of memory, 700 MB of disk, deleted afterwards), its tones in another region in some 4 min; an hour is painted in
  11 to 23 s. At size 0.75 for a look about a minute, 1.5 to 2.3 GB. Two runs on one machine gave the same passes byte for byte (at size 0.3). No test covers the scripts.
- **Every hour a scene of its own (GM6-164):** who does what stands in `Tools/Models/rooms/README.md` ("A scene for each hour"). `acting.py`: a scene says in the room's places what a person does (a hand to a place, a grip round a stick, the look at a thing,
  a sleeper's head laid down), and lays a cloth over knees, bolts and sleepers. At 1920 × 1350 with 32 samples a green lands' picture takes 268 to 543 s (3.1 to 3.7 GB of memory, 373 MB of passes), another family's after it some 140 s (2.2 GB).
- **All of them:** `Tools/Scripts/make-rooms.sh --out <folder>`: scene by scene the oak room and the other three families after it, what was measured deleted after each; run again, it goes on where it was cut off.

**The four families (2026-12-26)**

The dark lands have their family, `basalt`: dark volcanic stone and among it single stones of bloodstone red, charred timber with a worn warm edge, ash in the lime, ember red cloth; the gold trim and the painted counters (a dark bloodstone green) stay.
Dark, not black: the pictures are 6 to 22 % darker than the green lands' ones on average (the emporium least, the armshall and the Apothecary most); people, clothes and goods keep their own tones and stand out from it. The first try had red veins in the flagstones: they looked like stains and went.

Each family has its own land before the door and the windows now, not only its colours: the desert palms, agaves, flat clay houses with domes, dunes; the mountains firs, slate roofs, peaks with snow; the dark lands dark pines on a heath of ash and a burning
mountain with its smoke (to be seen in the town's Blacksmith's and the castle city's General Store), whose fire and the small fires on the hills tell by night. `--after` makes that part of the picture anew (light and lines in the rectangle where the land is seen) and takes the rest from the oak room.

All seven rooms were looked at in all four families by day, dusk and night at a small size (84 pictures). Mended on the way: straw that vanished on the desert's sand, the Tailor in granite, which was too like the green lands' one (its lime is blue-white now, its
boards grey), the armshall's red squares, which ran together with the guards' coats at dusk. The oak rooms are what they were, byte for byte (one hour of each room, passes and picture).

*Weak:* the light that falls into a room is the green lands' in every family, so the shadow of a round tree can fall in where a fir stands. In the desert's General Store by night the house over the way shows only slivers of its lit windows. The snowshoes hang on
the wall in the desert too.

### What moves in the rooms (GM6-115, 2026-12-25)

Fire, sparks, steam and the lanterns' light move in the painted rooms; people stand still. The picture itself stays as it is painted, so that a room without this data, with it damaged or with the movement off shows the whole picture.

- **Cels, as in a drawn film.** `Tools/Models/rooms/moves.py` (run by `make-room.sh` after `paint.py`) cuts from the finished picture what moves, out of the same passes and facts, so a new scene brings its own places. Beside `<picture>.jpg` lie
  `<picture>-moves.png`, one sheet with the cut-outs (the ground without the flame, each flame whole, what stands before it) and a small map of light, 320 × 225: how much of each point's light the fire gives and how much the lamps, these in up to two
  groups (three where no fire burns); and `<picture>-moves`, the record `ui.picture-moves`: the layers from back to front (`still`, `flame`, `steam`, `rising`, `struck`) in the picture's pixels, and up to three lights.
- **The game** (`UI/MovingPicture.cs`, `picture_moves.frag`) draws all of it into one see-through picture over the room, in a `surface` element inside the `.shop-room`: so it goes with the room when the hour changes, scales with it (`cover`,
  `center top`), lies under panels and title and takes no pointer. The painted flames are bent and drawn out from their foot up by noise that climbs; steam and sparks are computed; the light only ever becomes less than it is painted, by at most
  24 % of the fire's and 22 % of a lamp's (a black veil whose strength comes from the map). Everything follows from the time by noise, not from a loop: it doesn't begin again. It starts as it is painted and goes over into movement within 1.5 s.
- **At most 30 pictures a second** (`MovingPicture.Rate`), only while a shop's window is open and the room is in view. The sheet is loaded beside the frame once a window is open and something may move, and let go with the room.
- **Whether anything moves** is decided in one place, `WindowRoomMoves.Moves` (`Screens/Shops/RoomMoves.cs`): not with the system's "Reduce motion", nor with "Shop animations" off. Both act at once; the picture then stands as it is painted.
- **A mod:** a picture without a record and sheet stands still. Both count only when they come from the same or a later mod than the picture: another picture under the same path shows no fire of the old one's. A damaged record is named in the mod check
  and in the log ("Rooms"), a sheet smaller than its record says in the log ("UI"); the picture stands still.
- **In the game's packs** since 2026-12-26: `make-rooms-pack.sh --moves <folder>` takes the data into `rooms.pak`; without `--moves` the pictures stand still, and a picture put in anew loses the old one's.
- **What doesn't lick:** a flame in the colour of what is round it (in a bright lantern's glass, behind the General Store's grate): there only the light breathes. The Tailor's has nothing but light.

**What it costs** (the real program, Release, a hidden window of 1440 × 900 on lavapipe, the castle city's Blacksmith at dusk, which has the most: 18 flames, 29 cut-outs; other agents on the machine; no real GPU measured): a frame of the open window takes
2.38 s of the processor (lavapipe draws all of it there) with the room still and 2.42 to 2.44 s with it moving, so some 50 ms, 2 %, for each moving picture, at most 30 of them a second; the frame's own thread takes 3.3 ms either way. With the window
closed nothing is drawn. Memory: 5 to 9 MB more in the process while it moves, no growth over 110 frames; reckoned for a graphics card: the sheet up to 1020 × 645 with its half, 3.3 MB, and the picture it is drawn into, 4.4 MB at that size. In the
pack 0.15 MB a picture (21 sheets: 3.1 MB). `moves.py` takes 20 to 60 s a picture.

**Checked.** `PictureMovesTests` (the record: every field's check), `EngineKindMarksTests` (its marks), `MovingPictureTests` (drawn on the GPU device: where a cut-out lies in four windows, at most 30 a second, the flame's foot stands and its tip licks, the light
only dims and where it falls, steam climbs and thins out, sparks, no moment comes again in two minutes), `RoomMovesTests` (the window: nothing loaded before it opens, both settings, the hours, a mod's picture, damaged data),
`ShopRoomsTests.ThePackHasEveryRoomAtEveryHour` (once the pack has moves). 66 rules broken on purpose, one at a time: five went unnoticed at first and have their test now, two were lines that did nothing and are gone. The shops' windows still
paint as Chromium does. Looked at: seven rooms, one hour each, large and frame by frame. No test covers `moves.py`. Not run: whole suites, end to end, a real GPU, Windows, the user's PC.

### Step C2: the rooms in the windows (2026-12-25)

Behind each shop's window stands its painted room: by shop and kind of settlement one of seven, by region its materials, by the clock its light and its scene.

- **Which picture:** `ShopRooms` (`Statventure.Game.Data/Shops/`), a pure function: `PictureOf(shop, castleCity, family, minutes, exists)`. A picture is the file `ui/images/rooms/<room>-<family>-<hour>.jpg`: hours `day` (6 to 18), `dusk` (18 to 20, and
  dawn, 5 to 6) and `night`. A family without this picture, or whose name can't be a file's, shows `oak`'s; without that the window keeps its dark ground, with no word in the log.
- **Memory:** `TownRooms` (on `TownShops.Rooms`). As soon as the hero is in a settlement the pictures of its four shops for this hour are loaded beside the frame, one after the other, an open shop's first; with the hour come the next ones; when the hero
  leaves the settlement, closes the character or the hour has covered them, they are let go. A picture that doesn't decode is reported once by the UI and not asked for again.
- **Showing it:** `RoomScene`, the element `#shop-scene` or `#apothecary-scene`: a `.shop-room` for each picture. A window opens with its room; one that comes later, and the next hour's, comes over the last within a second (GM6-152), with "Reduce motion"
  at once.
- **The layout** is a sheet of its own, `Assets/UI/styles/shop-rooms.css`, so that all of it can be taken back in one place; but for the rows' rule (GM6-140) and the words beside the pot, `shop.css` and `apothecary.css` are as they were. The panels take
  half the height (GM6-113), in a low window up to 58 % or 400 px (GM6-154); the line about the goods and the purse lie on a dark strip (GM6-114); in the small window list and details stand side by side, 54 % high (GM6-45, GM6-58); with a large UI
  scale they are at least 288 px high and the window scrolls over a room that stays where it is (GM6-155). A part's card stays inside a narrow window (`AnvilTab.PlaceCard`).
- **What stands over the picture itself** (GM6-161): the tabs, the button beside their line and the × have a ring of their own when the keyboard is on them: the title's cream, 3 px, on a dark edge that reaches 8 px round the button, because no one
  colour can be seen beside every picture. Measured over 21 pictures at 1440 × 950 and at 820 × 600 with 150 %, in both themes: at least 8.5 : 1 along every side. Buttons on a panel and all other windows have the rings they had.
- **The message** (GM6-162): where a window is too low for its parts it scrolls as a whole; `ShopFrame` then gives the hall the class `is-scrolling` (a `UiResizeObserver`; one pixel, the parts' rounding, doesn't count), and the message's line stays at the
  lower edge, on a dark strip, as long as it has words. It is as high as the line, so nothing moves. While it is there, what Tab goes to stays clear of it, and when a message comes, the button that has the focus moves out from under it.
- **The shadow at the top** (GM6-163) is the heading's (`.dialog-header::before`), measured from the heading's lower edge: with a title of one line the old one of 220 px, with two longer by the second line. It scrolls away with the heading. The gold word
  of the title over all 21 pictures and six sizes: at least 3.5 : 1, at most sizes 4.5 and more; every other word over a picture keeps 4.5 : 1 at the darkest twentieth of its ground.
- **Where the pictures lie:** `Assets/Packs/rooms.pak`, an area pack like `ui` (`Application.AreaPacks`; the game does without it), made by `Tools/Scripts/make-rooms-pack.sh <folder>` from what `make-room.sh`
  painted (`Tools/Models/rooms/pictures.py` makes the JPEGs: 1920 × 1350, quality 90, no colour subsampling). In the repo since 2026-12-26 (62 MB; GitHub takes no file over 100).
- **A mod** gives another picture under the same path, or a family of its own by naming it for a region.
- **In the engine:** JPEG images and large pictures decoded beside the frame (`Docs/Assets.md`, "UI images", "Large pictures").

**What it costs** (the real program, Release, a hidden window on lavapipe, other agents on the machine; no real GPU measured):

| | with rooms | without |
| --- | --- | --- |
| the rooms' own code on the frame's thread, arriving / the hour changes | 0.3 to 0.45 ms / 0.1 to 0.25 ms | |
| a frame while they load (median) | 1.5 to 1.8 ms | 1.7 to 1.8 ms |
| the first frame of a window that opens | 16.6 to 29 ms | 16 to 21.7 ms |
| the first frame of a new hour, the window open | 12.3 to 54 ms | 11.5 to 26.3 ms |
| the process's memory after leaving the town, first / second / third visit | 785 / 736 / 701 MB | 724 to 762 / 669 to 680 / 650 to 654 MB |

The large first frames are the window's own (all its rows and styles made anew). A picture takes 22 to 38 ms to decode, beside the frame, 0.6 MB in the pack, 13 MB in memory (itself and its half). Each has memory of its own, which goes back when it is let
go, and one thread decodes all that wait, and ends. Some 50 MB more than without rooms stay, most of it in the C library, and from the third visit on it is the same. A graphics card (reckoned, not measured) holds 52 MB in a town and none of it on the
road; 13 MB more for each picture until its copy is made.

**Checked.** The choice (`ShopRoomsTests`), the pictures' life (`TownRoomsTests`), the layout in ten windows and scales, every tab (`ShopRoomLayoutTests`), the large pictures and the JPEGs (`UiPicturesTests`, `UiHostResourceTests`, `UiResourcesTests`). Five
windows over a test picture are drawn as Chromium draws them, at 1 and 1.65 (`GameScreenTests`; they have `ui/styles/shop-rooms` among their sheets, so a change of `shop.css` or `shop-rooms.css` wants `make-game-screen-references.sh shop-smith-buy-dark …`
again), and the same in the program's own window (`ProgramPathScreenTests`). The comparisons with the old game's shops leave the rooms' sheet out by name (`ShopWindow.WithoutTheRoomsLayout`) and put its rows back (`ShopReferenceTests.OldNarrowRows`).
About 120 rules broken on purpose, one at a time: each is caught, but for two that only cost time. *A second look* mended: a mod's JPEG with an EXIF offset past 2 GB ended the frame that showed it; a file of 700 bytes that says 23,000 × 23,000 took
2.8 GB, one of 12 kB with a thousand scans 12 s; a region whose family can't be a file's name stopped the arrival; `licenses.txt` had no line for `rooms.pak`. The end-to-end run looks for the rooms by itself once the pack is there (`room_seen` in
`Tools/Packaging/end_to_end.py`: `armshall` behind the smith's, `laboratory` behind the Apothecary's). Not run: a real GPU, Windows, the user's PC.

**Mended (2026-12-25):** at 820 × 600 the Blacksmith in a castle city (tab Sell, its line in two rows) was one pixel higher than the window, and had a scroll bar for it: the panels' least height was 290 px, now 288.

### What is left of the rooms

1. **Done: the 14 scenes** (GM6-164), the dark lands' family (`basalt`), the desert's and the mountains' own land, and the script that makes them all (`make-rooms.sh`). All 84 were looked at small.
2. **Done: the user's look** at all 84 (GM6-191 to GM6-201, 2026-12-26).
3. **Done: the 84 finished pictures** (`make-rooms.sh`, some five hours of the cloud machine, 2026-12-26), each looked at whole.
4. The passes aren't kept, and a picture gets what moves in it from its passes: a changed picture is made again whole.
5. **Done (2026-12-26): `rooms.pak` in the repo**, with its line in `Tools/Packaging/listings/stat-fick-linux.txt` and `stat-fick-windows.txt`. After a change: `make-rooms-pack.sh --moves <folder>` (without `--fresh`), then `make-data-pack.sh`, since the mod check's
   results hash every pack. Every change of the pack adds its whole size to the repo's history, so rooms go in together where they can.
6. **What moves in them** (GM6-115) is built. `make-room.sh` cuts it out with every new picture; `make-rooms-pack.sh` takes it in with `--moves`. By hand: the smithy's fire licks, sparks rise and now and then fly off the anvil, steam
   stands over the barrel, the lanterns breathe; change the hour, scroll at 150 %, make the window small: it stays on its place. "Shop animations" off, and the system's "Reduce motion": it stands still at once.
7. **Tests:** `ShopRoomsTests.ThePackHasEveryRoomAtEveryHour`: every room and hour in all four families, 84 pictures of 1920 × 1350 and no other, beside each a sound record of what moves and a sheet of the right size.
8. **Later rooms** (the Magic Tower, the Institute, the church, two Guild Halls, Hearth Home; GM7, GM11, GM13) take the same function and script; `masonry.py`, `arms.py` and the round chamber of `laboratory.py` will serve them.

### What is left of A7, A8 and B5 once GM4 has the save, the clock and the map

**B3, the save:** done 2027-01-01 ("The towns in the save" below).

**C1, the clock.**
1. `Rested.Minutes` passes in one go on the `WorldClock`, only when `Refusal` is null. **Write the party first, then let the minutes pass:** what the hours and a new day change in the hero (the daily skills, GM8) would be undone by a
   party made before them. (The old game's order was the other one, but it changed the hero in place.) The hours' 5 % then finds everybody full.
   **The hours mustn't heal an undead companion either (GM6-99):** the old ones did (only the hero was left out: `app.js` 5554–5560, `World.md`, "The clock."), and ten of them would give back half of what GM6-16 withholds.
2. `TownShops.Minutes` follows the clock, `Place` the settlement (null in Nocturne Keep for who isn't a Vampire), `Busy` is battle, waiting encounter or journey. New goods, the open window's message and the pruning then come by themselves,
   and the rooms: `Place = null` on the way lets their pictures go. The region's record gets a field for its rooms' family, a text (GM6-151, the list in GM6-157), "oak" where it is missing: `new ShopPlace(settlement, name) { RoomFamily = … }`. A region that names a family no
   picture has shows the usual rooms and says nothing: the check of the world's data should name it. The clock's one function for day, dusk and night (GM6-P12) takes the place of `ShopRooms.HourOf`, which has the old game's hours until then.
3. A rest over midnight raises DayChanged once.

**D1 and B5's rest, the map.**
1. Draw `TownButtons.Shown(shops.Place, hero, companions, sheets, busy)` with `Html`. In Dev Mode `shops.Place` is the made-up "Nowhere" on the way: use the world's own place here.
2. Commands: `open-shop` and `open-apothecary` exist; register `TownButtons.RestCommand` and `CampCommand`. Keys: `data-map-hotkey`. Both work on a button that is off too: it says why.
3. After a rest, and after a camp just the same: write hero and companions, clear destination and route, set `lastRestKm`, pass the minutes, show `Rested.Message`. A refusal shows the message with `ui-refused`; `coins` could serve the inn (no decision on that yet).
4. `TownButtons.Arrived(place, hero)` when a journey ends in a settlement.
5. `styles/map.css`, from the old `styles.css` 737–738, 1136 (narrow: no margin) and 2730–2736 (the keys): `#map-camp { margin-left: auto; color: var(--ember-dark); border-color: var(--ember) }`, `#map-rest { color: var(--sage); border-color: var(--sage) }`, `[data-map-hotkey]::after` as there; off as the pack's Use: `[aria-disabled="true"] { cursor: not-allowed; opacity: .45 }`.

**Later.** GM8: `keepChance`, the sum of the hero's classes (as remade: Traveler 50 at level 1, Pilgrim 25 at 2, Camp Cook 20 at 3, Cartographer 20 at 4; the old game's Traveler had it at 2), and Keen Harvest's count (`town.state` field 8; 7 is what the Institute has, GM7's step A19).
GM10: Forage stands between Rest and Blacksmith; its count is the next field. Each new field is a new version of `town.state` once saves have it. GM7 and GM13: the Institute's and the Storm Reliquary's own masterworks
(Doctor's Orders, Stormhide Cuirass) have a `SoldAt` but no offer; on a shelf of `shop.stocks` `Corrected` would take them away, so it needs a word about them then. GM11: the companions, as `Drinker`s (id, name, sheet).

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

## Checks by hand on Linux

Each step that shows or sounds something adds its part here.

- **GM6-202, goods that stay:** Dev Mode on, `--run continue --run open-shop=blacksmith`; buy something; the same again: the same goods, what was bought sold out. In the General Store buy the Horse Carriage (5 Platinum): "Owned", after another start too.
- **B2, the shop window:** with a character and Dev Mode on in the settings, start the game with `--run continue --run open-shop=blacksmith` (then
  `tailor`, `general`). Buy with the keyboard until a row says "Sold out": the focus goes to that row (its button is off), Enter does nothing more, Escape closes. Star something in the pack and sell it: it asks.
- **B3, the anvil:** as B2's, then the tab "Reforge" (`open-shop=blacksmith`, `tailor`). Only with the keyboard: place a forged piece (buy one first if the pack has none), open part 2, choose a part, reforge, take it off.
  Point at a part: its card is whole, at the window's lower edge too. Escape closes the card, then the window.
- **B4, the Apothecary:** with a character and Dev Mode on in the settings, `--run continue --run open-apothecary`. Buy Meadowmint, Redcap Berry and Riverreed, go to
  Brewing and brew with the keyboard alone (Tab, Enter): the pot bubbles, the potion is in the pack, the focus stays on Brew, pressing it again says why
  not. The potion appears over the pot for a moment; with the mouse left still on Brew no tooltip comes until it moves. Make the window as small as it goes (820 × 600): boxes, pot, Brew and Clear can all be pressed; the ingredients are below, by scrolling.
- **B5, Use in the pack:** with Dev Mode on in the settings, buy a Potion of Lesser Health (`--run continue --run open-apothecary`), put on something that gives HP (Titan's Band
  from the catalogue), open the inventory: Use is on. Press it with the keyboard: the HP behind the window go up, the line says how many. At full HP Use is faint; pressed (mouse or
  Enter) it says "Already at full strength." with the refusal's sound.
- **D1, a day in a town:** `Tools/Scripts/end-to-end.sh --publish --version <v>`, or with the two archives already made: the lines from "the town's hero: made" on say "ok", and
  `run/captures/` has a picture of each of the nine starts.
- **C3 to C6, the pictures:** as B2's, B3's and B4's visits. On a real graphics card: the cauldron simmers, the brew (1.2 seconds) and the hammer's two blows run smoothly and fit their sounds; the long lists scroll without a stutter the first time.
  Then "Shop animations" off in the settings: nothing moves, a brew still shows its potion.
- **C2, the rooms:** with `rooms.pak` in the packs, Dev Mode on: `--run continue --run open-shop=blacksmith` (then `tailor`, `general`, `open-apothecary`): the castle city's rooms at 08:00. Without the pack: the dark ground, nothing red. Make the
  window as small as it goes, set the UI scale to 150 %, scroll; sell something there: the message stays in sight.

## Status

- **2026-12-23, A0 done (docs only, a cloud session, the branch `claude/eloquent-planck-snimdz`):** the two surveys, GM6-1 to
  GM6-14 answered the same day (GM6-1, GM6-3 and GM6-4 not the recommendation), this design.
- **2026-12-23, A1 done** (the same cloud session, plain Node): the old towns' results.
- **2026-12-23, A3 done** (the same cloud session): the shops' goods, rules only.
- **2026-12-23, A5, A2 and A4 done** (the same cloud session, in this order): the anvil's rules, the records, buying and selling.
- **2026-12-23, A6 done** (the same cloud session): the Apothecary's recipes, brewing, potions outside battle, rules only. GM6-22 to
  GM6-24 answered.
- **2026-12-23, B1 done** (the same cloud session): the old windows captured in 58 states; the engine lays each out as Chromium did.
- **2026-12-23, B2 done** (the same cloud session; not run on Windows or the user's PC): the shop window, Buy and Sell. GM6-43 to GM6-45 answered. What only a mod's
  data can break in the shops mended ("A mod's faults in the shops").
- **2026-12-24, B4 done** (the same cloud session; not run on Windows or the user's PC): the Apothecary's window. GM6-46 to GM6-51 built for now.
- **2026-12-24, B3 done** (the same cloud session; not run on Windows or the user's PC): the anvil's tab at the Blacksmith's and the
  Tailor's. GM6-52 to GM6-58 built for now.
- **2026-12-24, B5's first part done** (the same cloud session; not run on Windows or the user's PC): Use in the pack. GM6-59 to GM6-63 built for now.
  Its rest (Rest, Camp, the arrival's sentence), A7 and A8 wait for GM4.
- **2026-12-24, D1's first part done** (the same cloud session; not run on Windows or the user's PC): the towns checked against the old checks, the faults and the
  decisions, a day in a town end to end. The rest of D1 waits for A7, A8, B5's rest and C. GM6-64 to GM6-67 asked.
- **2026-12-24, the night's questions answered** (docs only): GM6-46 to GM6-73, thirteen of them changed from what was built, the towns' sounds chosen. "What the answers change" ("Decisions") comes next.
- **2026-12-24, C7 done** (the same cloud session; the user heard the sounds on two pages, nobody in the game yet; not run on Windows or the user's PC): eight sounds, one of them the pack's.
- **2026-12-24, the answers in the windows and the pack** (the same cloud session; not run on Windows or the user's PC): GM6-48, 52, 55, 62, 64 to 67 built. Merged with GM5's answers of the same day: 1,252 tests of both on lavapipe, all passed.
- **2026-12-24, two of the fifteen answers** (the same cloud session; not run on Windows or the user's PC): GM6-74 and GM6-75 built.
- **2026-12-25, the shops played at random** (the same cloud session, at night; not run on Windows or the user's PC): `Combat.md`, "The random player". Of its ten mends the shops' are: HP held to the maximum after a reforge, the row of a
  medium window, the panels of the smallest, a mod's long word. GM6-140 and GM6-141 asked. In the afternoon the pack's names in a small window, which had no room beside the pictures: GM6-142 asked. All three answered the same day.
- **2026-12-24, the parts of A7 and A8 that don't wait for GM4 done** (the same cloud session, at night; not run on Windows or the user's PC): rest and camp as rules, the map's buttons and words, the towns' record. GM6-95 to GM6-99 asked, answered on 2026-12-25.
- **2026-12-25, C3 to C6 done** (the same cloud session; not run on Windows, the user's PC or a real GPU): 139 models, the pictures of all goods, the cauldron, the anvil, the Tailor's table, the carriage's details.
- **2026-12-25, C1 and C2: all seven rooms painted in the green lands' materials and shown behind the windows** (the same cloud session, with a Blender of its own; not run on Windows, the user's PC or a real GPU). Their pictures aren't in the repo.
- **2026-12-25, everything open answered** (GM6-15 to GM6-163, on one page with GM5's, then GM6-164 and GM6-165): GM6-95, 97, 110, 116 to 118, 122, 123, 125, 130 to 133 and 160 not the recommendation. Things and rooms are approved; each hour of a room
  gets a scene of its own. What is left of GM6: "What the answers change", 8 to 13, and what waits for GM4.
- **2026-12-26, the rooms are in the game** (the same cloud session; not run on a graphics card, Windows or the user's PC): the dark lands' family, all 84 pictures painted, seen and approved, `rooms.pak` with what moves in them. GM6-188 to GM6-201 are answered, none is open.
  GM6 is done but for what waits for GM4.
