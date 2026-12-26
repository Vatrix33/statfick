# GM6 step D1, first part: what the old checks, the faults and the decisions ask, and what holds it

"held": a test of the port fails when it isn't so. "changed on purpose": a decision says otherwise, and a test holds that. "stale": the
check asks for what the old game itself no longer had. "open": belongs to a step that isn't built. "new test": nothing held it, or only a part.
A test without a class belongs to the class named before it, or its name is the only one of its kind.

## 1. The old checks

166 rows: 110 held, 24 open, 16 new test, 11 changed on purpose, 5 stale.

| Check | What it asserts | State | By what |
| --- | --- | --- | --- |
| `shop-browser.js` `runShopChecks` | a new character has 5 Gold | held | ActorSheetTests against `new-hero.json`; the log's line in StartSequenceTests.NoShopCanBeUsedInABattle |
| `shop-browser.js` `runShopChecks` | the free catalogue buttons are hidden outside Dev Mode | held | InventoryScreenTests.DevModeShowsThePlusWhichAsksForTheCatalogue, CatalogueScreenTests.ItIsDevModesAndACharactersOnly; the spell book: GM7 |
| `shop-browser.js` `runShopChecks` | every item has a whole price, 0 or more; 219 items | held | ItemDataTests (each entry is its old one); the number is stale |
| `shop-browser.js` `runShopChecks` | armour's and weapons' progressions, artifacts' effects, caster weapons (about 20 assertions) | stale | GM3: the forge replaced them (task 3); not GM6's |
| `shop-browser.js` `runShopChecks` | no spell tomes in the catalogue | held | ItemDataTests.TheKindsHaveTheOldFilesEntries |
| `shop-browser.js` `runShopChecks` | key items are neither bought nor sold | held | TradeRulesTests.EachShopTakesItsOwnTrade, ConsumableTextsTests.TheShopsPoolsAreTheOldOnes |
| `shop-browser.js` `runShopChecks` | 74 spells, none learnt | open | GM7 |
| `shop-browser.js` `runShopChecks` | a sale of 151 pays 75 | held | ItemHelpersTests (the old helpers on every case), OldTradeTests |
| `shop-browser.js` `runShopChecks` | the shops can be opened in a settlement | held | ShopScreenTests.ItOpensOnlyWhereTheHeroMayTrade, ApothecaryScreenTests the same; the map's buttons: B5 |
| `shop-browser.js` `runShopChecks` | only the usable one of Rest and Camp is shown | changed on purpose | GM6-9: TownButtonsTests.WhoIsTooPoorToRestIsToldSo; on the map with B5 |
| `shop-browser.js` `runShopChecks` | rest is 600 minutes and 25 Silver in a castle city | held | OldRestTests, RestRulesTests.AnInnAsksForItsPrice |
| `shop-browser.js` `runShopChecks` | a castle's smith has 8 different pieces | changed on purpose | R1–R29: 9; OldStockTests (each settlement, three levels), StockMakerTests.NoTwoPiecesOfAShelfHaveOneName |
| `shop-browser.js` `runShopChecks` | only weapons and armour lie there | held | OldStockTests |
| `shop-browser.js` `runShopChecks` | at least two weapons and two armour pieces, castle | held | OldStockTests |
| `shop-browser.js` `runShopChecks` | 8 kinds in a castle's General Store, no equipment among them | changed on purpose | GM6-28: 7 drawn and the Camping Supplies; StockMakerTests.EveryGeneralStoreHasCampingSuppliesBesideItsDrawnGoods |
| `shop-browser.js` `runShopChecks` | no artifact in the General Store's stock (also after a load, also an old save's) | held | OldStockTests, TheShopsPoolsAreTheOldOnes; what a save holds: TownStateTests.AShelfHoldsOnlyWhatCanLieOnIt, WhatIsOnlyFoundLiesOnNoShelf |
| `shop-browser.js` `runShopChecks` | key items never in stock | held | TheShopsPoolsAreTheOldOnes |
| `shop-browser.js` `runShopChecks` | ten spells in a castle | open | drawn already (GM6-P13, 12 of them), shown and sold in GM7 |
| `shop-browser.js` `runShopChecks` | an artifact's details show both prices | held | ShopScreenTests.TheDetailsNameTheHerosOwnPrices |
| `shop-browser.js` `runShopChecks` | the General Store buys artifacts | held | TradeRulesTests.EachShopTakesItsOwnTrade |
| `shop-browser.js` `runShopChecks` | … for half their price | held | OldTradeTests |
| `shop-browser.js` `runShopChecks` | a purchase takes the exact coin and leaves the shelf at 0 | held | ShopScreenTests.APurchaseTakesTheCoinsAndTheGoodAndIsSaved, OldTradeTests (301 purchases); every shop of the real program in `town_runs` |
| `shop-browser.js` `runShopChecks` | a sale pays half and keeps the copy that is worn | held | OldTradeTests, TradeRulesTests.OnlyWhatIsThereIsSold |
| `shop-browser.js` `runShopChecks` | spells bought, unlearnt, asked about (5 assertions) | open | GM7 |
| `shop-browser.js` `runShopChecks` | a town's shops hold 5, 5 and 7 | changed on purpose | R1–R29 and GM6-28: 6 pieces, 4 kinds and the Camping Supplies; OldStockTests, StockMakerTests |
| `shop-browser.js` `runShopChecks` | at least two weapons and two armour pieces, town | held | OldStockTests |
| `shop-browser.js` `runShopChecks` | 2–4 of each ware in a town | held | OldStockTests, StockMakerTests, StockRulesTests.ACountIsDrawnFromItsWholeRange |
| `shop-browser.js` `runShopChecks` | 3–6 of each ware in a castle | held | the same |
| `shop-browser.js` `runShopChecks` | the General Store always has the level's Health and Mana Potion | changed on purpose | P3: the Apothecary has; OldStockTests.TheHealthAndManaPotionsFollowTheLevel |
| `shop-browser.js` `runShopChecks` | all goods are new at every sixth hour | changed on purpose | GM6-3, GM6-P3: at noon and at midnight; StockRulesTests.NewGoodsComeAtMidnightAndAtNoon |
| `shop-browser.js` `runShopChecks` | the ten Health and Mana Potions and what they restore | held | ItemDataTests.EachConsumableIsItsOldEntry, PotionRulesTests |
| `shop-browser.js` `runShopChecks` | 14 consumables | stale | 71 today; ItemDataTests |
| `shop-browser.js` `runShopChecks` | a flat and a percentage restoration are added and rounded down | held | OldPotionTests |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | a masterwork with a legendary spear's power and scaling | held | the forge's tests (GM3 step 4); its old id is stale |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | always one in Ravenwatch, within the usual number | held | OldStockTests |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | beside it the least numbers of weapons and armour hold | held | OldStockTests |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | the row says "5 × Blood Crystal" and Masterwork, and its button is off with four, whatever the coins | **new test** | ShopScreenTests.ACitysOwnOfferIsPaidInCrystalsAlone (before: the captured state `smith-offer` with no crystal, and the rule alone) |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | the purchase itself is refused with four, nothing taken | held | TradeRulesTests.ARefusedPurchaseSaysWhyAndChangesNothing |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | six crystals and no coin are enough | **new test** | the same new test (before: the rule's part in TradeRulesTests.APurchaseTakesOneOffItsShelfAlone) |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | exactly five go, one spear comes, the coins stay | **new test** | the same |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | sold out it can't be bought again | **new test** | the same |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | payment, spear and "sold out" survive a load | held as a record | open: its field in the save (B3). TownStateTests.GoodsLastThroughAnOpenedSave, AGameOpenedAgainGoesOnAsIfItHadNeverBeenClosed |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | it is back with the next goods | **new test** | the same new test, at noon (GM6-3) |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | ordinary wares cost coins, never crystals | held | OldTradeTests |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | it can be sold | **new test** | the same new test |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | … for half its price, no crystal given back | **new test** | the same new test |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | its details name the barter price and "Crit Chance ×1.5" | held | ShopScreenTests.ForgedPiecesNameTheHerosOwnPricesAndTheirSmithToo, ShopReferenceTests `smith-offer` |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | no other settlement has it | held | OldStockTests |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | a false old stock can't bring it elsewhere | held as a record | open: its field in the save (B3). TownStateTests.AShelfHoldsOnlyWhatCanLieOnIt; an offer itself is made for its place alone: ASettlementsOwnOffersComeFromBothKindsOfRecord |
| `bloody-mary-browser.js` `runBloodyMaryChecks` | ×1.5 critical hits against monsters and vampires, the ward against blood spells (11 assertions) | open | GM5's and GM7's; the 40 % limit is gone |
| `shop-rework-browser.js` `checkReforgeRules` | a changed part costs three times its rarity's part price: 360 to 72,000 | held | ReforgeRulesTests.ReforgingIsTheOldForges (802 cases: every price) |
| `shop-rework-browser.js` `checkReforgeRules` | a part may be any that shops make, of its shape, up to the main part's rarity, never Outlaw or Vampiric | held | ReforgeRulesTests (173 lists, none with either); GM6-39: every maker marked `lootOnly`, ModFaultTests |
| `shop-rework-browser.js` `checkReforgeRules` | the present part is among them | held | ReforgeRulesTests; one that isn't on offer: AnvilTabTests.AnOwnPartThatIsNotOnOfferLeavesNoneMarked |
| `shop-rework-browser.js` `checkReforgeRules` | every rarity up to the main part's is offered | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | the main part has no list | held | ReforgeRulesTests.OnlyThePartsAPieceHasCanChange |
| `shop-rework-browser.js` `checkReforgeRules` | one common part: 360; main part, level and slots stay | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | two parts: each by its new rarity | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | nothing changed costs nothing | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | another main part is ignored | held | the port's `ReforgeParts` can't name one (ReforgeRulesTests.OnlyThePartsAPieceHasCanChange: index 0 has no list and throws) |
| `shop-rework-browser.js` `checkReforgeRules` | an Outlaw part is refused | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | a part above the main part's rarity is refused | held | ReforgeRulesTests, TheRarityLimitCanBeRaised |
| `shop-rework-browser.js` `checkReforgeRules` | the Blacksmith's anvil: weapons and armour, no clothing, staffs or wands | held | ReforgeRulesTests (77 pieces at four anvils), AnvilTabTests.TheBlacksmithAndTheTailorHaveOneAndTheGeneralStoreNone |
| `shop-rework-browser.js` `checkReforgeRules` | the Tailor's: clothing alone | held | the same |
| `shop-rework-browser.js` `checkReforgeRules` | the Institute's: staffs and wands alone | held | ReforgeRulesTests; the window GM7 |
| `shop-rework-browser.js` `checkReforgeRules` | Hearth Home's: masterworks too, no other | held | ReforgeRulesTests; the window GM13 |
| `shop-rework-browser.js` `checkReforgeRules` | a club can't be reforged | held | ReforgeRulesTests, AnvilTabTests.ItSaysWhyNothingCanBeReforged |
| `shop-rework-browser.js` `checkReforgeRules` | plate, leather, a shield and a robe follow the same rule | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | Hearthforge and Institute pieces have that maker's main part (4) | open | GM7, GM13 (the forge can: `ForgeRulesOracleTests`) |
| `shop-rework-browser.js` `checkReforgeRules` | a masterwork's parts can be Mythilium, never Outlaw | held | ReforgeRulesTests (74 lists of masterworks, 62 with Mythilium) |
| `shop-rework-browser.js` `checkReforgeRules` | a reforged masterwork keeps main part, maker and runes | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | a Mythilium part costs 72,000 | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | a staff's handle goes up to its stone's tier | held | ReforgeRulesTests, TheRarityLimitCanBeRaised |
| `shop-rework-browser.js` `checkReforgeRules` | the inscription can take any ink | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | a common handle and an ink: 360 + 360 | held | ReforgeRulesTests |
| `shop-rework-browser.js` `checkReforgeRules` | an ink alone: three times the handle's part price | held | ReforgeRulesTests |
| … `checkShopsAndTailor` | Crownspire has 9 pieces, 5 of them clothing's Tailor's 6; Stonefoot 6, 3, 4 | held | OldStockTests |
| … `checkShopsAndTailor` | armour fills the rest at the smith's, offers take its places | held | OldStockTests, StockMakerTests.ASettlementsOwnOffersComeFromBothKindsOfRecord |
| … `checkShopsAndTailor` | no clothing at the Blacksmith's | held | OldStockTests |
| … `checkShopsAndTailor` | the Tailor has clothing alone | held | OldStockTests |
| … `checkShopsAndTailor` | the map shows a Tailor | open | words and command held by TownButtonsTests.TheButtonsAreTheOldMaps; on the map with B5 |
| … `checkShopsAndTailor` | the Blacksmith buys a mace, no robe; the Tailor the other way round | held | TradeRulesTests.EachShopTakesItsOwnTrade, OldTradeTests |
| … `checkShopsAndTailor` | the Tailor's title, and an anvil there | held | ShopReferenceTests `tailor-*`, AnvilTabTests.TheBlacksmithAndTheTailorHaveOneAndTheGeneralStoreNone |
| … `checkShopsAndTailor` | the three new rooms are marked as placeholders | changed on purpose | GM6-1: all rooms are made new (C) |
| … `checkShopsAndTailor` | the General Store has no anvil | held | AnvilTabTests, the same |
| … `checkShopsAndTailor` | the anvil lists the pack, what is worn, and companions' worn pieces | changed on purpose | GM6-10, 19, 21: a row for each worn copy; AnvilTabTests.ItListsEachPieceAndWhereItIs, AnvilTests.EachWornCopyIsAnEntryOfItsOwn |
| … `checkShopsAndTailor` | each anvil lists only what it takes | held | AnvilTabTests, OldAnvilTests |
| … `checkShopsAndTailor` | the Blacksmith takes the full price | held | OldAnvilTests (109 paid), AnvilTests.ADiscountComesOffTheWholePrice |
| … `checkShopsAndTailor` | a reforge is paid and the worn piece is changed where it is | held | AnvilTests.OnlyTheChosenCopyChanges, AnvilTabTests.TheChosenPartsArePaidForAndTheNewPieceStaysOnTheAnvil |
| … `checkShopsAndTailor` | a companion's worn piece is changed on them | held | AnvilTests.ACompanionsPieceChangesOnlyThere, AnvilTabTests.ACompanionsPieceIsReforgedForTheHerosCoins; companions GM11 |
| … `checkNewTraps` | the five traps' names, rarities and prices | held | ItemDataTests.EachConsumableIsItsOldEntry |
| … `checkNewTraps` | what they do in battle | held | GM5: BattleItemsTests, OldItemsTests |
| … `checkNewTraps` | the General Store can have all five | held | TheShopsPoolsAreTheOldOnes, TheItemsRecordsGiveTheOldGamesLists |
| … `checkNewTraps` | rarer traps weigh more at higher levels | held | StockRulesTests.TheOddsAreTheOldGames |
| … the other functions | `checkDoctorsOrdersHealing`, `checkDoctorsOrdersSources`: the healing bonuses | held | GM5's; a potion of one's own by the same factor outside battle: GM6-13, PotionRulesTests, PackPotionTests.WhatTheHeroWearsCounts |
| … the other functions | `checkInstituteOfMagic`: site, window, stock, prices | open | GM4, GM7 (its cheapest price already limits a sale: GM6-P8) |
| … the other functions | `checkHearthHome`: lock, stock at 10 %, anvil at 15 % | open | GM13 (GM6-P8 likewise) |
| … the other functions | `checkOrnnInOldSaves` | stale | old saves aren't ported |
| … the other functions | `checkOrnnInGuildInformation` | open | GM11, GM13 |
| `potion-rework-browser.js` `checkAlchemyContent` | 40 new potions, 8 / 12 / 10 / 6 / 4 by rarity | **new test** | AlchemyContentTests.EveryRarityHasItsShareAndEveryEntryItsOwnNameTextAndPrice (before: only as "equal to the old file") |
| `potion-rework-browser.js` `checkAlchemyContent` | 12 poisons, 2 / 4 / 4 / 2 / 0 | **new test** | the same |
| `potion-rework-browser.js` `checkAlchemyContent` | each with a name of its own, a text, a price, effects | **new test** | the same |
| `potion-rework-browser.js` `checkAlchemyContent` | the ten Health and Mana Potions can be drunk outside a battle | held | PotionRulesTests, PackPotionTests; now the same new test too |
| `potion-rework-browser.js` `checkAlchemyContent` | 56 different ingredients | **new test** | the same new test |
| `potion-rework-browser.js` `checkAlchemyContent` | each is an item with a text | held | ItemDataTests, ConsumableTextsTests |
| `potion-rework-browser.js` `checkAlchemyContent` | 62 recipes, each of three different ingredients that exist | **new test** | AlchemyContentTests.EverythingCanBeBrewedAndNoIngredientIsForNothing; a mod's: ConsumableRecordTests |
| `potion-rework-browser.js` `checkAlchemyContent` | every potion and poison has a recipe | **new test** | the same |
| `potion-rework-browser.js` `checkAlchemyContent` | no two recipes share their three | held | ConsumableRecordTests.ThreeIngredientsAreOneRecipes (GM6-38) |
| `potion-rework-browser.js` `checkAlchemyContent` | every ingredient is in a recipe | **new test** | the same new test |
| `potion-rework-browser.js` `checkAlchemyContent` | every ingredient is found somewhere | open | GM9, GM10 (drops and forage) |
| `potion-rework-browser.js` `checkAlchemyContent` | every forage zone is a zone of its region | open | GM10 |
| `potion-rework-browser.js` `checkAlchemyContent` | every enemy has ingredients, every table an enemy (2) | open | GM9 |
| `potion-rework-browser.js` `checkAlchemyContent` | the rarer, the dearer | **new test** | AlchemyContentTests.BrewingPays |
| `potion-rework-browser.js` `checkAlchemyContent` | a recipe's ingredients cost less than its potion | **new test** | the same |
| `potion-rework-browser.js` `checkAlchemyContent` | a new character knows the two Lesser recipes | held | ItemDataTests.EachIngredientAndRecipeIsItsOldEntry, OldApothecaryTests |
| … `checkApothecaryShop` | every settlement has an Apothecary | held | OldStockTests.AnApothecarysGoodsAreTheOldGamesDrawByDraw; the map's button B5 |
| … `checkApothecaryShop` | her key is O | open | word and key held by TownButtonsTests.TheButtonsAreTheOldMaps; on the map with B5 |
| … `checkApothecaryShop` | castle and town have banners of their own (4) | held | ShopRoomsTests (C2); the pictures aren't in the repo yet |
| … `checkApothecaryShop` | the level's Health and Mana Potions and all weaker ones | held | OldStockTests.TheHealthAndManaPotionsFollowTheLevel, ApothecaryScreenTests.HerPotionsFollowTheHerosLevel |
| … `checkApothecaryShop` | they never run out | held | ApothecaryScreenTests.WhatSheAlwaysHasNeverRunsOutAndTheRestDoes |
| … `checkApothecaryShop` | 8 others in a castle, 3–6 of each | held | OldStockTests |
| … `checkApothecaryShop` | 5 in a town | held | OldStockTests |
| … `checkApothecaryShop` | every common ingredient, ten of each | held | OldStockTests |
| … `checkApothecaryShop` | the region's own rarer ones, at most five kinds | held | OldStockTests, StockMakerTests.TheRegionsIngredientsAreTheTablesAlone (GM6-P9) |
| … `checkApothecaryShop` | the stock stays until the restock | held | OldStockTests.SavedGoodsStayUntilTheirWindowIsOver, ApothecaryScreenTests.AllHerGoodsLastUntilTheHourOrAnotherCharacterComes |
| … `checkApothecaryShop` | she buys at half price | held | OldApothecaryTests |
| … `checkApothecaryShop` | the General Store has no potions, poisons or ingredients, nor buys them (2) | held | TheShopsPoolsAreTheOldOnes, TradeRulesTests.EachShopTakesItsOwnTrade |
| … `checkApothecaryShop` | restocked six hours later | changed on purpose | GM6-3: at noon and midnight; ApothecaryScreenTests.NewGoodsAreShownAtOnceAndSaid |
| … `checkRecipeOffers` | three recipes the hero doesn't know | held | OldStockTests |
| … `checkRecipeOffers` | ten times its potion's price, learnt at once | held | ApothecaryScreenTests.ARecipeBoughtIsTheHerosForGood, AlchemyRulesTests (GM6-37) |
| … `checkRecipeOffers` | a bought one isn't offered again | held | the same |
| … `checkRecipeOffers` | a known one can't be bought twice | held | AlchemyRulesTests, ApothecaryScreenTests.ARecipeThatIsGoneOrTooDearIsntTaught |
| … `checkRecipeOffers` | the offer stays until the restock, nothing is charged twice | held | ApothecaryScreenTests.AllHerGoodsLastUntilTheHourOrAnotherCharacterComes, OldApothecaryTests |
| … `checkRecipeOffers` | three new ones then, never a known one | held | OldStockTests, ApothecaryScreenTests.NewGoodsAreShownAtOnceAndSaid |
| … `checkRecipeOffers` | they lean toward the level's rarity | held | StockRulesTests.TheOddsAreTheOldGames, OldStockTests |
| … `checkRecipeOffers` | two when two are left | held | OldStockTests (0, 1, 2, 3 and 4 left); her line for it: GM6-24 |
| … `checkBrewing` | three boxes | held | ApothecaryScreenTests.ThreeIngredientsAreLaidInTakenOutAndBrewed |
| … `checkBrewing` | the known recipes beside them | held | ApothecaryScreenTests.ARecipeBoughtIsTheHerosForGood |
| … `checkBrewing` | two boxes brew nothing | held | OldApothecaryTests, ApothecaryScreenTests.WhatIsOffKeepsTheFocusAndSaysWhy |
| … `checkBrewing` | what is no known recipe uses nothing and says so | held | ApothecaryScreenTests.ThreeIngredientsAreLaidInTakenOutAndBrewed, OldApothecaryTests (every pair and triple) |
| … `checkBrewing` | the recipe is recognised before brewing | held | ApothecaryScreenTests, the same |
| … `checkBrewing` | exactly the three are used | held | OldApothecaryTests |
| … `checkBrewing` | nothing else is paid, and it is counted | held | OldApothecaryTests; the save's count: A8 |
| … `checkBrewing` | the potion waits on the cauldron, Collect takes it, so does closing the window (3) | changed on purpose | GM6-4: into the pack at once; ApothecaryScreenTests.ThePotBubblesForAMomentAndNothingWaitsForIt |
| … `checkBrewing` | a copy one hasn't got can't be laid in | held | OldApothecaryTests, ApothecaryScreenTests.TheFocusOfAnIngredientThatIsGoneGoesToTheMenu |
| … `checkBrewing` | a recipe without its ingredients says what is missing | held | ApothecaryScreenTests.WhatIsOffKeepsTheFocusAndSaysWhy |
| … `checkBrewing` | one with them fills the boxes | held | ApothecaryScreenTests.ARecipeLaysItsIngredientsInWhateverLayThere; `town_runs` |
| … `checkBrewing` | an unknown recipe can't be brewed | held | AlchemyRulesTests |
| … `checkPotionsInBattle`, its end: outside battle | a cure can't be used: "Nothing to cure outside battle" | changed on purpose | GM6-12: no Use at all; PackPotionTests.OnlyAPotionThatIsDrunkOutsideABattleHasUse; "Only in battle." in PotionRulesTests |
| … `checkPotionsInBattle`, its end: outside battle | a Health Potion heals and is gone | held | PackPotionTests.APotionPressedIsDrunk, OldPotionTests; `town_runs` |
| … `checkPotionsInBattle`, its end: outside battle | a Mana Potion restores a companion | held | PotionRulesTests; in the pack GM11 |
| … `checkPotionsInBattle`, its end: outside battle | at full strength it isn't drunk | held | PackPotionTests.AButtonThatWouldDoNothingLooksOffAndItsTooltipSaysWhy, AButtonThatWouldDoNothingSaysWhyWhenItIsPressed |
| … `checkPotionsInBattle`, its end: outside battle | the others only in battle | held | PotionRulesTests, OldPotionTests |
| … `checkPotionsInBattle`, its end: outside battle | the rest: potions in battle (about 40) | held | GM5: BattleItemsTests, OldItemsTests |
| … `checkAlchemySaves` | a fresh character has none of it | held as a record | a `town.state` of nothing is `new()`; its field in the save: B3 |
| … `checkAlchemySaves` | known recipes and counts come back (Keen Harvest: GM8) | held as a record | TownStateTests.NoFieldIsForgotten; its field in the save: B3 |
| … `checkAlchemySaves` | potions and ingredients stay in the pack | held | GearSaveTests; `town_runs` (opened again with its five pieces) |
| … `checkAlchemySaves` | her stock and offers come back | held as a record | TownStateTests.GoodsLastThroughAnOpenedSave, AGameOpenedAgainGoesOnAsIfItHadNeverBeenClosed; its field in the save: B3 |
| … `checkAlchemySaves` | an older save begins with the two Lesser recipes, not all | stale | old saves aren't ported |
| … `checkAlchemySaves` | … and keeps its Health Potions | stale | the same |
| … `checkAlchemySaves` | a broken record is cleaned on load | held as a record | TownStateTests.ABrokenShelfLosesOnlyWhatIsBroken, WhatIsWrongInTheCountsAndRecipesIsPutRight; its field in the save: B3 |
| … `checkAlchemySaves` | a potion's effect survives saving in a battle | open | GM5 (A11) |
| … the other functions | `checkPoisons` | held | GM5: BattleItemsTests |
| … the other functions | `checkAssimilator`, `checkAlchemyClasses` | open | GM8 |
| … the other functions | `checkForaging` | open | GM10 |
| … the other functions | `checkIngredientDrops` | open | GM9 |
| … the other functions | `checkCollectQuests` | open | GM11 |

## 2. The faults of the old game

49 rows: 38 mended, 8 open ("but for the save's field" and "held as a record" count as open), 3 kept on purpose.

| Fault | What | State | By what |
| --- | --- | --- | --- |
| T 1 | every load makes all goods anew | mended but for the save's field (B3) | TownStateTests.GoodsLastThroughAnOpenedSave, AGameOpenedAgainGoesOnAsIfItHadNeverBeenClosed |
| T 2 | the rooms are always lit by day | mended | ShopRoomsTests, TownRoomsTests (C2); GM4's clock moves the hour |
| T 3 | anvils add up | mended | one `AnvilTab` a window, told whose; AnotherTabOrShopOrVisitBeginsWithAnEmptyAnvil, OldAnvilTests |
| T 4 | money from nothing with Treasure Seeker | mended | GM6-5, 30, P8; TradeRulesTests.AShopNeverPaysMoreThanThePieceCostsTheHero, AMasterworkSellsForUpToItsFullPrice |
| T 5 | the anvil's options are squeezed | mended | TheWordsOfAPartHaveTheRowsWidth at both sizes |
| T 6 | two equal swords, one reforged | mended | GM6-10; OnlyTheChosenCopyChanges, TheWornOneAndTheSpareAreTwo |
| T 7 | Escape stops after a purchase | mended | APurchaseTakesTheCoinsAndTheGoodAndIsSaved, AReforgeNeedsNoMouse |
| T 8 | two prices for one thing | mended | TheDetailsNameTheHerosOwnPrices, ATreasureSeekerCountsInTheShopAndInThePacksDetails |
| T 9 | too poor to rest, no word of it | words held | open: on the map (B5). TownButtonsTests, RestRulesTests |
| T 10 | the room's seed holds the light | mended | the rooms are pictures (C2) |
| T 11 | selling doesn't ask for a waiting encounter | mended | one lock, `MayTrade`; ItShutsWhenTheHeroCanTradeHereNoMore, APurchaseIsOfTheGoodsOfNow, on the game's own screens NoShopCanBeUsedInABattle; the encounter itself GM10 |
| T 12 | a favourite's mark outlives the last copy | mended | OldTradeTests, TheFavouritesMarkGoesWithThePiece, PackPotionTests; resting: OldRestTests |
| T 13 | "Sell one" sells a favourite without a question | mended | GM6-7, 27; AFavouriteIsAskedForAndKeptOnCancel; `town_runs` |
| T 14 | goods change under the open window unseen | mended | GM6-25, P4; NewGoodsAreShownAtOnceAndSaid, AClickOnAGoodThatIsGoneBuysNothing |
| T 15 | the refresh's text can't be read | mended | TheNextGoodsCanBeReadOnTheDarkRoom |
| T 16 | texts that don't fit (four) | mended | sold out: ARefusedPurchaseSaysWhyAndChangesNothing; what is counted: APurchaseTakesTheCoinsAndTheGoodAndIsSaved; resting: RestRulesTests.WhomNothingHealsIsNamed, TheTooltipsPromiseNoHealingWhereNothingHeals. Hearth Home's title: GM13 |
| T 17 | Camping Supplies grow rare | mended | GM6-8, 28; EveryGeneralStoreHasCampingSuppliesBesideItsDrawnGoods |
| T 18 | a stock that can't be filled is made anew at every look | mended | GM6-P5; ShelvesThatCantBeFilledStayAsTheyAre, SavedGoodsStayUntilTheirWindowIsOver |
| A 1 | eating gives only the Mana | open | GM8 (Assimilator) |
| A 2 | three ingredients give nothing below Level 6 | open | GM8 |
| A 3 | Level 6 makes some worse | open | GM8 |
| A 4 | the cures can never be used outside battle | mended | GM6-12: their text says so, no Use; TheThreeCuresWorkOnlyInABattleAndSaySo, OnlyAPotionThatIsDrunkOutsideABattleHasUse |
| A 5 | an undead hero hears "Already at full strength." | mended | PotionRulesTests, AButtonThatWouldDoNothingIsGreyAndSaysWhy |
| A 6 | Blinding Powder does nothing to a boss | mended | GM5-16; BattleItemsTests.APoisonDoesHalfToABoss (it holds the boss's whole next turn) |
| A 7 | a poison works one turn less than it says | mended | GM5-16; APotionLastsWholeTurnsWhoeverDrinksIt |
| A 8 | "+10% hit chance" is of Accuracy: 79 % becomes 81 % | mended | came over at first (no decision had named it); GM6-64: ConsumableTextsTests.WhatChangesAccuracySaysSo |
| A 9 | Enfeebling Vial and Elixir of Ascendance count twice on spells | open | GM7 (spells cast); a star's damage counts it once: WhatADraughtDoesForSpells |
| A 10 | Paralytic Toxin on a boss is only half halved | kept on purpose | 1 turn and 1 AP have no half (GM5 step A5); APoisonDoesHalfToABoss, AToxinRootsWhoeverItStrikes |
| A 11 | fewer rarer ingredients and recipes than said | mended | GM6-14, 24; AnApothecarySaysHowManyRarerIngredientsItReallyHas, ItSaysHowManyRecipes |
| A 12 | a heal's fixed part isn't said | mended | GM6-42; ConsumableTextsTests |
| A 13 | a potion kept is "recovered after placing it" | mended | PotionRulesTests ("kept"); the class GM8 |
| A 14 | a brewed potion that waits isn't saved | mended | GM6-4; ThreeIngredientsAreLaidInTakenOutAndBrewed |
| A 15 | no dropped ingredients before the first battle | mended | GM6-P9; ARegionsIngredientsDontWaitForABattle |
| A 16 | the open window doesn't notice the restock | mended | GM6-3, 25; ApothecaryScreenTests.NewGoodsAreShownAtOnceAndSaid (each menu) |
| A 17 | what lies in the boxes can be sold | mended | AFavouriteAndSeveralAreAskedForAndABoxedOneNeverSold, AYesSellsNoCopyThatIsOnlyLeftInABox |
| A 18 | "Sell all" asks nothing; the mark outlives the last copy | mended | GM6-7; the same, OldApothecaryTests |
| A 19 | Escape stops after a click | mended | WhatIsOffKeepsTheFocusAndSaysWhy, TheFocusOfAnIngredientThatIsGoneGoesToTheMenu |
| A 20 | inks that can't be read; plain grey buttons | mended | ItsTextsCanBeRead, BrewAndClearWearTheWindowsDressAndWhatIsOffIsFaint |
| A 21 | buttons that do nothing without a word | mended | WhatIsOffKeepsTheFocusAndSaysWhy, ItSaysWhyNothingCanBeReforged |
| A 22 | every first message moves the panels | mended | AMessageMovesNothing, NoMessageOfHersMovesAnything |
| A 23 | dead code | mended | not ported |
| A 24 | an undead companion is healed by a potion | mended | GM6-13; PotionRulesTests, OldPotionTests |
| A 25 | the Quartermaster's bonuses count only in battle | mended | GM6-13: `PotionBonuses`, PotionRulesTests; the class itself GM8 |
| A 26 | who drinks jumps back to "You" | open | GM11 (there is no such list before) |
| A 27 | most recipes earn money | kept on purpose | GM6-6 |
| A 28 | the Ultimate Mana Potion's worth | kept on purpose | balance ("Told, not asked") |
| A 29 | three zones without forage | open | GM10 |
| A 30 | one bad consumable keeps all out | mended | GM6-P6; ConsumableRecordTests.OneBadEntryKeepsOnlyItselfOut |
| A 31 | pictures that mistake things | mended | ThingLookTests, ThingGoldenTests (C4, C5) |

## 3. The decisions

62 rows: 58 built and held, 3 open, 1 new test.

| Decision | What | State | By what |
| --- | --- | --- | --- |
| GM6-1, 2, 15 | rooms and ingredients made new, sounds | built and held | ShopRoomsTests, ThingLookTests, C7's tests; the rooms' pictures aren't in the repo yet |
| GM6-3 | goods new every 12 hours | built and held | StockRulesTests.NewGoodsComeAtMidnightAndAtNoon, both windows' tests |
| GM6-4 | a brew goes into the pack at once | built and held | ApothecaryScreenTests, OldApothecaryTests |
| GM6-5 | never more than the cheapest price | built and held | TradeRulesTests, OldTradeTests |
| GM6-6 | brewing's money stays | built and held | nothing limits it; AlchemyContentTests.BrewingPays |
| GM6-7, 27 | ask before a favourite, also one | built and held | both windows' tests; `town_runs` |
| GM6-8, 18, 28, P7 | Camping Supplies always, last, in one of the places | built and held | StockMakerTests |
| GM6-9, 16 | Rest greyed with its reason; whom nothing heals | built and held but for the map (B5) | RestRulesTests, OldRestTests, TownButtonsTests |
| GM6-10, 19, 21 | a row for each worn copy, by the hand, worn first | built and held | AnvilTests, AnvilTabTests |
| GM6-11 | every paid reforge is counted | built and held | AnvilTests.EveryPaidReforgeIsCounted; kept from A8 on |
| GM6-12 | three cures only in battle | built and held | ItemDataTests, PackPotionTests |
| GM6-13 | one rule for potions everywhere | built and held | PotionRulesTests, PackPotionTests.WhatTheHeroWearsCounts |
| GM6-14 | the true number of rarer ingredients | built and held | StockMakerTests, ApothecaryReferenceTests |
| GM6-17 | an artifact's offer on the smith's rack | built and held | ASettlementsOwnOffersComeFromBothKindsOfRecord |
| GM6-20 | the saving and the total | built and held | AnOptionShowsWhatItAdds, APartThatSavesSaysWhatItAllCosts |
| GM6-22 | the Apothecary's new texts | built and held | AlchemyRulesTests, ApothecaryScreenTests |
| GM6-23 | the Triage Pouch's text | built and held | OldGameReference.Reworded, OldItemFiles |
| GM6-24 | the true number of recipes | built and held | ItSaysHowManyRecipes, ApothecaryReferenceTests |
| GM6-25 | "New goods have arrived." | built and held | NewGoodsAreShownAtOnceAndSaid, both |
| GM6-26 | a countdown in hours | built and held | TheCountdownCountsWholeHours |
| GM6-29 | "Sell price" is what one gets | built and held | ATreasureSeekerCountsInTheShopAndInThePacksDetails |
| GM6-30 | a masterwork up to its full price | built and held | AMasterworkSellsForUpToItsFullPrice |
| GM6-31 | 15 % on 100 pays 115 | built and held | APercentLosesNoSilver |
| GM6-32 | an artifact's picture and badge once | built and held | AnItemHasOnePictureInItsDetails, ShopReferenceTests |
| GM6-33 | the details go on to the first entry | built and held | WhenAPieceIsGoneTheDetailsAreTheFirstEntrys, ARecipeBoughtIsTheHerosForGood |
| GM6-34 | a part's card whole, over the window | built and held | APartsCardLiesOverTheWindow (three sizes) |
| GM6-35, 53, 54 | a reforge that keeps the name names its parts, no price, the maker where only it changed | built and held | AReforgeSaysWhatCameOfIt, OldAnvilTests |
| GM6-36, 50 | the pot keeps its room | built and held | EverythingAtTheCauldronCanBePressed |
| GM6-37 | discounts count for recipes | built and held | ADiscountCountsForRecipesToo |
| GM6-38 | two recipes of the same three refused | built and held | ConsumableRecordTests.ThreeIngredientsAreOneRecipes |
| GM6-39, 41 | `lootOnly` on any maker; an offer's whole cost | built and held | ModFaultTests, ForgeRecordTests |
| GM6-40 | one line with the sum | built and held | PotionRulesTests |
| GM6-42 | both parts of a healing | built and held | ConsumableTextsTests; seen in GM8 |
| GM6-43 | "No non-favorites to sell" on the button | built and held | ShopScreenTests.SellAllNonFavoritesLeavesTheFavouritesAndWhatIsWorn |
| GM6-44 | lines for one and none | built and held | ItSaysWhatIsLeft, ItSaysHowManyPotions |
| GM6-45, 58 | the rooms' height at 820 × 600 | built and held | ShopRoomLayoutTests (list and details side by side) |
| GM6-46 | Brew and Clear in the window's dress | built and held | BrewAndClearWearTheWindowsDressAndWhatIsOffIsFaint |
| GM6-47 | what is off can be pressed and says why | built and held | WhatIsOffKeepsTheFocusAndSaysWhy |
| GM6-48 | the pot bubbles 1.2 s, the potion over it | built and held | ThePotBubblesForAMomentAndNothingWaitsForIt, WhatWasBrewedComesUpOverThePot |
| GM6-49 | her new lines | built and held | ItSaysHowManyRecipes, ItSaysHowManyPotions, IngredientsAreCountedAsTheyGo |
| GM6-51 | inks that can be read | built and held | ItsTextsCanBeRead |
| GM6-52 | "Total 7 Gold · 20 Silver" | built and held | APartThatSavesSaysWhatItAllCosts |
| GM6-55 | "New: …", the changed parts, when the name stays | built and held | AnvilTabTests.APieceThatKeepsItsNameShowsItsNewParts |
| GM6-56 | "Choose a piece from the list" | built and held | ItListsEachPieceAndWhereItIs |
| GM6-57 | a part whose list is open has the old outline alone | **new test** | AnvilTabTests.ThePartWhoseListIsOpenIsOutlinedOnce (before: only that shop.css has no rule of its own) |
| GM6-59 | Use in a battle: grey, "Locked during a battle" | built and held | BattleLockTests.NothingIsDrunkFromThePackUntilTheBattleIsOver |
| GM6-60 | the details of the row in its place | built and held | AfterTheLastCopyTheRowInItsPlaceHasTheFocusAndTheDetails, ThePointerOverTheRowInItsPlaceAgreesWithTheDetails |
| GM6-61 | the focus on the row, never on another Use | built and held | the same, TheFocusStaysOnUseWhileThereIsACopy, FocusKeptTests |
| GM6-62 | a Use that would do nothing is faint; pressed, it says why | built and held | PackPotionTests.AButtonThatWouldDoNothingLooksOffAndItsTooltipSaysWhy, AButtonThatWouldDoNothingSaysWhyWhenItIsPressed |
| GM6-63 | a cork and a gulp | built and held | PackPotionTests.APotionPressedIsDrunk |
| GM6-P1 | a library without a screen | built and held | `Statventure.Game.Data` knows no screen (it wouldn't build) |
| GM6-P2 | the draws in the old order | built and held | OldStockTests: 107 + 109 stocks draw by draw |
| GM6-P3 | 00:00 and 12:00 | built and held | NewGoodsComeAtMidnightAndAtNoon |
| GM6-P4 | a click buys what was shown | built and held | AClickOnAGoodThatIsGoneBuysNothing, APurchaseIsOfTheGoodsOfNow |
| GM6-P5 | each settlement its own window | built and held | GoodsLastUntilNoonOrMidnightWhateverHappensElsewhere |
| GM6-P6 | one bad record keeps only itself out | built and held | OneBadEntryKeepsOnlyItselfOut |
| GM6-P8 | the cheapest place by the item's kind | built and held | AShopNeverPaysMoreThanThePieceCostsTheHero |
| GM6-P9 | the region's ingredients from the data | built and held | TheRegionsIngredientsAreTheTablesAlone, ARegionsIngredientsDontWaitForABattle |
| GM6-P10 | the counts are fields of the save | built and held | open: its field in the save (B3). TownStateTests, TownShopsTests |
| GM6-P11 | one frame, a dark ground for the room | built and held | ShopScreenTests and ApothecaryScreenTests over one `ShopFrame` |
| GM6-P12 | a picture's hour from GM4's clock | open | `ShopRooms.HourOf` until GM4 |
| GM6-P13 | the Magic Tower draws too | built and held | OldStockTests |
| GM6-64 | the texts say "Accuracy" | built and held | ConsumableTextsTests.WhatChangesAccuracySaysSo |
| GM6-65 | "Consumable · Potion", "· Poison", "· Trap" | built and held | ConsumableTextsTests.AConsumablesKindIsItsUse |
| GM6-66 | a tooltip under a resting pointer waits for a move | built and held | WhatTurnsOffUnderTheRestingPointerSaysWhyAfterAMove, TheTooltipOfAUseThatTurnedOffWaitsForAMove |
| GM6-67 | no capitals in the countdown | built and held | ShopScreenTests.TheCountdownHasNoCapitals |
| GM6-68, 70, 71, 72 | the towns' sounds: a sale, a reforge, a recipe | built and held | TownSoundsTests |
| GM6-69, 73 | the door on entering and leaving | built and held | TownSoundsTests.AShopIsEnteredAndLeftByItsDoor |
| GM6-74 | a word once in the pack's and the catalogue's rows | built and held | AWordIsSaidOnce, ThePackAndTheCatalogueSayTheSameWords |
| GM6-75 | "Trap" and "Supplies" in the details | built and held | AConsumablesKindIsItsUse, EveryConsumableIsTheOldItemWithItsDetails |
| GM6-76 | "New: …" before the changed parts | built and held | AnvilTabTests.APieceThatKeepsItsNameShowsItsNewParts |
| GM6-77 | the pack's words in the shops' rows | built and held | TheRowsSayWhatThePackSays |
| GM6-78 | "Trap · 1 AP in battle", "Supplies · …" | built and held | EveryConsumableIsTheOldItemWithItsDetails |
| GM6-79 | an artifact's badge once in the pack | built and held | TheDetailsAreTheOldOnes, AnItemHasOnePictureInItsDetails |
