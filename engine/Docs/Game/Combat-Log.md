# The battle's log: every sentence beside the old one (GM5 step C3, 2026-12-24)

What `Game/Statventure.Game/Screens/Battle/BattleStory.cs` tells of each event of the rules, beside the old log's line for the same.
`BattleStoryTests` holds the right column letter by letter. How the log works: `Combat.md`, "Step C3"; the open questions on its
words: GM5-97 to GM5-104 there.

"—": the old log had no line for it. "The same": word for word. The names are examples. Several lines in one cell come of one action.

**The battle and its turns**

| Event | The old line | The line now |
| --- | --- | --- |
| `BattleBegan` | the same | Combat begins against Bandit Captain, Highway Bandit ×2. |
| `TurnBegan` | the same | Your turn — 5 AP. |
| `TurnBegan` | the same | Enemy 1's turn — 5 AP. |
| `TurnEnded` | You ends their turn. | You end your turn. |
| `TurnEnded` | the same | Mira Fenwick ends their turn. |
| `TurnLost` | You is stunned and loses their turn. | You are stunned and lose your turn. |
| `TurnLost` | the same | Enemy 1 is stunned and loses their turn. |
| `TurnForfeited` | — | Double Down fails: you lose the 2 AP left of your turn. |
| `WentHome` | Grey Wolf returns from where it was summoned. | Grey Wolf returns to where it was summoned from. |
| `ActionPointsLost` | You struggles against the binding roots and loses 1 AP. | You struggle against the binding roots and lose 1 AP. |
| `ActionPointsLost` | the same | Enemy 1 reels and loses 2 AP. |
| `ActionPointsLost` | You is caught in the traps and loses 1 AP. | You are caught in the traps and lose 1 AP. |
| `ActionPointsLost` | — | Enemy 1 is shocked and loses 1 AP. |
| `ActionPointsGained` | You gains 1 AP from the Hourglass of Haste. | You gain 1 AP from the Hourglass of Haste. |
| `ActionPointsGained` | the same | Enemy 1 recovers 1 AP with Rally the Line. |
| `FootingKept` | You keeps their footing: no AP lost. | You keep your footing: no AP lost. |
| `MeterPushed` | — | Rally the Line brings your next turn closer. |
| `MeterPushed` | — | Rally the Line brings Enemy 1's next turn further away. |

**Blows**

| Event | The old line | The line now |
| --- | --- | --- |
| `AttackBegan` + `StrikeLanded` + `HpLost` | You attacks Enemy 1 with Longsword: 23 damage (critical). | You attack Enemy 1 with Longsword: 23 damage (critical). |
| `StrikeLanded` + `HpLost` | the same | Mira Fenwick attacks Enemy 1 with Longsword (off-hand): 9 damage. |
| `StrikeLanded` + `HpLost` | Enemy 1 attacks You: 5 damage. | Enemy 1 attacks you: 5 damage (8 absorbed). |
| `StrikeLanded` | Enemy 1 attacks You: 0 damage. | Enemy 1 attacks you: 0 damage. |
| `StrikeMissed` | You misses Enemy 1 with Longsword (off-hand). | You miss Enemy 1 with Longsword (off-hand). |
| `StrikeMissed` | Enemy 1 misses You. | Enemy 1 misses you. |
| `StrikeLanded` + `HpLost` + `StruckAgain` | the same | Longsword strikes Enemy 1 again: 12 damage. |
| `StrikeLanded` + `HpLost` | the same | Longsword splashes 6 damage to Enemy 2. |
| `StrikeLanded` + `HpLost` | the same | Longsword deals 5 additional Basic damage to Enemy 1. |
| `StrikeLanded` + `HpLost` | Divine Smite deals 7 additional holy damage. | Divine Smite deals 7 additional Holy damage to Enemy 1. |
| `StrikeLanded` + `LightSplit` + `HpLost` | The Golden Apex splits the blow into light: 6 fire, 5 ice. | The Golden Apex splits the blow into light: 6 Fire, 5 Ice.<br>You attack Enemy 1 with Golden Apex: 23 damage. |
| `HpLost` | You takes 4 damage from Enemy 1's spiked armor. | You take 4 damage from Enemy 1's spiked armor. |
| `HpLost` | Enemy 1 takes 4 damage from You's Thornknot Brooch. | Enemy 1 takes 4 damage from your Thornknot Brooch. |
| `HpLost` | the same | Starfall Orb: a falling star deals 5 Holy damage to Enemy 1. |
| `HpLost` | Fleeting Rootbark: Autumn turns 5 nature damage back on Enemy 1. | Fleeting Rootbark: Autumn deals 5 Nature damage to Enemy 1. |
| `HpLost` | You ripostes for 9 damage. | You riposte for 9 damage. |
| `HpLost` | the same | Enemy 1's spectral echo deals 9 damage. |
| `HpLost` | — | Rally the Line deals 9 Fire damage to you. |
| `SteppedIn` | You blocks the attack meant for Mira Fenwick with Aegis Bond. | You block the attack meant for Mira Fenwick with Aegis Bond. |
| `SteppedIn` | You intercepts the attack meant for Mira Fenwick. | You intercept the attack meant for Mira Fenwick. |
| `SteppedIn` | Enemy 1 draws You's attention. | Enemy 1 draws your attention. |
| `Saved` | Second Chance Locket: You clings on at 1 HP. | Second Chance Locket: you cling on at 1 HP. |
| `Saved` | the same | Enemy 1 defies death (45% chance). |
| `Saved` | Undying Draught: You will not fall and holds on at 1 HP. | Undying Draught: you will not fall and hold on at 1 HP. |
| `RoseAgain` | Phoenix Plume: You rises again at 30 HP. | Phoenix Plume: you rise again at 30 HP. |
| `RoseAgain` | the same | Phoenix Down: Enemy 1 falls, and rises again at 50 HP. |
| `PlumeKindled` | Phoenix Plume smoulders for You. | Phoenix Plume smoulders for you. |
| `DamageSoftened` | Pillow of Clouds softens the first blow against You. | Pillow of Clouds softens the first blow against you. |
| `Fell` | You falls. | You fall. |
| `Fell` | the same | Enemy 1 falls. |
| `Fell` | Mira Fenwick falls; their Battle Standard collapses. | Mira Fenwick's Battle Standard collapses. |
| `KillCredited` | You has defeated at least 3 enemies in one combat. | You have defeated at least 3 enemies in one combat. |
| `BurdenShared` | Exalted Balancer spreads 6 damage from You over 2 allies. | Exalted Balancer spreads 6 damage from you over 2 allies. |
| `BurdenShared` | Exalted Balancer spreads 6 healing from You over 1 ally. | Exalted Balancer spreads 6 healing from you over 1 ally. |
| `BurdenShared` | the same | Exalted Balancer takes 6 damage off Mira Fenwick; no ally shares it. |
| `PowerReleased` | the same | Moneyshot's fifth attack pays out: +50% damage. |
| `StrikeLanded` + `HpLost` | the same | Moneyshot echoes 6 damage to Enemy 2. |
| `StrikeLanded` + `HpLost` | the same | Keening echoes 6 unreducible damage to Enemy 2. |
| `StrikeLanded` + `HpLost` | the same | Anvil Hammer deals 6 additional damage from Armor. |
| `HpLost` | Cinder Cloak retaliates for 5 fire damage. | Cinder Cloak turns 5 Fire damage back on Enemy 1. |
| `StrikeLanded` + `HpLost` | Enemy summon-3 attacks You: 5 damage. | Bone Servant attacks you: 5 damage. |

**HP, Mana and the like**

| Event | The old line | The line now |
| --- | --- | --- |
| `ItemUsed` + `HpRestored` | You restores 20 HP with Potion of Health. | You restore 20 HP with Potion of Health. |
| `HpRestored` + `ManaRestored` | You restores 20 HP and 10 Mana with Panacea. | You restore 20 HP and 10 Mana with Panacea. |
| `HpRestored` | the same | Enemy 1 restores HP. |
| `HpRestored` | the same | Enemy 1 restores HP with Creature of Gluttony. |
| `ManaRestored` | the same | Enemy 1 restores 12 Mana. |
| `HpRestored` | You drinks 5 HP through the Bloodmoon Chalice. | You drink 5 HP through the Bloodmoon Chalice. |
| `HpRestored` | the same | Enemy 1 drains HP through Leech Hook. |
| `HpRestored` | You drinks 5 HP through Vampiric armor. | You drink 5 HP through Vampiric armor. |
| `HpRestored` | You regains 5 HP with Fleeting Rootbark. | You regain 5 HP with Fleeting Rootbark. |
| `HpRestored` + `ManaRestored` | You restores 20 HP with Potion of Health.<br>You restores 10 Mana with Panacea. | You restore 20 HP with Potion of Health.<br>You restore 10 Mana with Panacea. |
| `HpRestored` | Soulharvest Sickle: You restores 5 HP. | Soulharvest Sickle: you restore 5 HP. |
| `HpRestored` | You recovers 5 HP with Second Wind. | You recover 5 HP with Second Wind. |
| `EffectEnded` + `HpRestored` | Undying Draught ends: You recovers 60 HP. | Undying Draught ends: you recover 60 HP. |
| `Meditated` + `ManaRestored` | You meditates and restores 18 Mana. | You meditate and restore 18 Mana. |
| `Meditated` | the same | Enemy 1 meditates and restores 0 Mana. |
| `HpLost` + `ManaRestored` | You exchanges 20 HP for 30 Mana with Blood Channel. | You exchange 20 HP for 30 Mana with Blood Channel. |
| `HpLost` + `HpRestored` | You gives 20 HP to heal Mira Fenwick by 35. | You give 20 HP to heal Mira Fenwick by 35. |
| `HpLost` + `HpRestored` | Enemy 1 gives 20 HP to heal Enemy 2 by 35. | Enemy 1 gives HP to heal Enemy 2. |
| `HpLost` | — | You give 20 HP for Rally the Line. |
| `HpLost` | — | You lose 20 HP to Rally the Line. |
| `ManaLost` | — | You lose 12 Mana to Rally the Line. |
| `ManaLost` | You's Immortal Body absorbs 12 damage with Mana. | Your Immortal Body absorbs 12 damage with Mana. |
| `ManaLost` | the same | World Ender burns 12 Mana from Enemy 1. |
| `ManaLost` + `ManaRestored` | Exalted Sunder drains 12 Mana and shares it among the party. | Exalted Sunder drains 12 Mana from Enemy 1 and shares it among the party. |
| `ManaLost` + `ManaRestored` | Exalted Sunder drains 12 Mana and shares it among the party. | Exalted Sunder drains 12 Mana from you and shares it among the enemies. |
| `KiRestored` | You restores Ki (3/4). | You restore Ki (3/4). |
| `BloodSuppliesChanged` | — | You gain 2 Blood Supplies (3 left). |
| `BloodSuppliesChanged` | — | Mira Fenwick uses 1 Blood Supply (0 left). |
| `BarrierRaised` | Ironskin Phial wraps You in a 80 HP barrier. | Ironskin Phial wraps you in an 80 HP barrier. |
| `BarrierRaised` | Mira Fenwick's Warden's Bell rings: You gains a 50 HP barrier. | Warden's Bell rings: you gain a 50 HP barrier. |
| `BannerRaised` | Banner of Kings rises over You's side: +10% damage and +5% Armor for the battle. | Banner of Kings rises over your side: +10% damage and +5% Armor for the battle. |
| `BannerRaised` | Banner of Kings rises over Enemy 1's side: +10% damage and +5% Armor for the battle. | Banner of Kings rises over the enemies' side: +10% damage and +5% Armor for the battle. |

**What gathers and is let go**

| Event | The old line | The line now |
| --- | --- | --- |
| `PowerReleased` | the same | Exalted Quasar Jet releases its gathered light: +20% damage. |
| `PowerReleased` | You releases Flawless Seventh Cycle: +20% damage (2 charges). | You release Flawless Seventh Cycle: +20% damage (2 charges). |
| `PowerReleased` | — | All Things Random strengthens your blow: +12.3% damage. |
| `AttackReadied` | Phantom Step Anklet: You's next weapon attack deals +30% damage. | Phantom Step Anklet: your next weapon attack deals +30% damage. |
| `SeasonTurned` | You's Fleeting Rootbark turns to Autumn. | Your Fleeting Rootbark turns to Autumn. |

**Statuses, poisons and what else lasts**

| Event | The old line | The line now |
| --- | --- | --- |
| `EffectBegan` | — | Enemy 1 is Burning for 3 turns. |
| `EffectBegan` | — | You are Cracked (2×) for 1 turn. |
| `EffectBegan` | — | Enemy 1 is Shocked. |
| `EffectBegan` | — | Enemy 1 is Thawed for 1 turn. |
| `HpLost` + `EffectEnded` | — | Enemy 1 suffers 5 Fire damage from Burning. |
| `HpLost` + `EffectEnded` | You suffers 5 poison damage. | You suffer 5 poison damage (2 absorbed). |
| `HpLost` | You loses 5 HP to Burning Brand. | You lose 5 HP to Burning Brand. |
| `HpLost` | the same | Enemy 1 loses HP to Burning Brand. |
| `HpLost` | You loses 5 HP to Burning Brand. | You lose 5 HP to Burning Brand (3 absorbed). |
| `HpLost` + `EffectCured` | You suffers 5 poison damage.<br>Panacea removes Venom from You. | You suffer 5 poison damage.<br>Panacea removes Venom from you. |
| `HpLost` + `EffectEnded` | You loses 40 HP as Berserker's Brew ends. | You lose 40 HP as Berserker's Brew ends. |
| `EffectBegan` | the same | Burning Brand sets Enemy 1 burning. |
| `EffectBegan` | Frostbound Ring slows You. | Frostbound Ring slows you. |
| `EffectBegan` | the same | Venomglass Vial poisons Enemy 1. |
| `EffectBegan` | the same | Thunderhead Crown stuns Enemy 1. |
| `EffectBegan` | the same | Shatter Stone cracks Enemy 1's Armor (2×). |
| `EffectBegan` | Warcry Horn: You's weapon power +20% for 3 turns. | Warcry Horn: your weapon power is +20% for 3 turns. |
| `EffectBegan` | Rallying Banner Pin: You and every ally gain +6% to all attributes for 2 turns. | Rallying Banner Pin: you and every ally gain +6% to all attributes for 2 turns. |
| `EffectBegan` | Kugelblitz marks Enemy 1, Enemy 2: spells cost 20% more Mana. | Kugelblitz marks Enemy 1 and Enemy 2: spells cost 20% more Mana. |
| `EffectBegan` | the same | Enemy 1 is marked by Claw of Beowulf for 2 turns. |
| `EffectBegan` | the same | First Comet stuns Enemy 1. |
| `StrikeLanded` + `EffectBegan` | Fletcher breaks 5% of Enemy 1's Armor (critical). | Fletcher breaks 5% of Enemy 1's Armor (critical) for 2 turns. |
| `EffectBegan` | the same | Sealed Avalanche comes down: every enemy loses 20% Speed for 2 turns. |
| `EffectBegan` | Sealed Avalanche comes down: every enemy loses 20% Speed for 2 turns. | Sealed Avalanche comes down: you and every ally lose 20% Speed for 2 turns. |
| `EffectBegan` | You gains Barkskin Tonic for 1 turns. | You gain Barkskin Tonic for 1 turn. |
| `EffectBegan` | You gains Elixir of Ascendance for 3 turns. (twice) | You gain Elixir of Ascendance for 3 turns. |
| `EffectBegan` | Berserker's Brew fades and takes its toll on You. | Berserker's Brew fades and takes its toll on you. |
| `EffectBegan` | Viper Flask poisons Enemy 1.<br>Enemy 1 gains Viper Flask for 2 turns. | Viper Flask poisons Enemy 1 for 3 turns. |
| `EffectBegan` | Bulwark Potion wraps You in a 30 HP barrier.<br>You gains Bulwark Potion for 3 turns. | Bulwark Potion wraps you in a 30 HP barrier. |
| `EffectBegan` | You gains Barkskin Tonic for 3 turns.<br>You gains Elixir of Ascendance for 2 turns. | You gain Barkskin Tonic for 3 turns.<br>You gain Elixir of Ascendance for 2 turns. |
| `EffectBegan` | — | You, Mira Fenwick and Grey Wolf gain Rally the Line for 2 turns. |
| `EffectBegan` | — | You and Mira Fenwick gain Rally the Line for 2 turns.<br>Grey Wolf gains Rally the Line for 3 turns. |
| `EffectBegan` | You is stunned by Rally the Line. | You are stunned by Rally the Line. |
| `EffectBegan` | You challenges Enemy 1 to a protected duel. | You challenge Enemy 1 to a protected duel. |
| `EffectBegan` | You guards Mira Fenwick with Interpose. | You guard Mira Fenwick with Interpose. |
| `EffectBegan` | — | Enemy 1 marks you with Hexbrand. |
| `EffectBegan` | You foretells that Enemy 1 will skill. | You foretell that Enemy 1 will use a skill. |
| `ForetellingTold` + `EffectBegan` | You correctly foretold Enemy 1's guard action and gains 20% Armor and Evasion. | You correctly foretold Enemy 1's defense and gain 20% Armor and Evasion. |
| `ForetellingTold` | Enemy 1 incorrectly foretold You's skill action and gains 10% Armor and Evasion. | Enemy 1 incorrectly foretold what you would do. |
| `EffectBegan` | the same | Paralytic Toxin stuns Enemy 1. |
| `EffectCured` | Panacea removes Venom from You.<br>Panacea removes Venom from Mira Fenwick. | Panacea removes Venom from you.<br>Panacea removes Venom from Mira Fenwick. |
| `EffectCured` | Cleansing Bead washes Poisoned from You. | Cleansing Bead washes Venom from you. |
| `EffectCured` | Panacea removes Venom, Hexed from You. | Panacea removes Venom and Hexed from you. |
| `NothingToCure` | Panacea finds nothing to cure on You. | Panacea finds nothing to cure on you. |
| `NothingToCure` | Miracle finds no debuff to remove from You. | Miracle finds no debuff to remove from you. |
| `LossesLifted` | — | Panacea frees you: no AP lost on your next turn. |
| `StrikeLanded` + `EffectDispelled` | You unravels Barkskin Tonic. | You unravel Enemy 1's Barkskin Tonic. |
| `SkillUsed` + `EffectDispelled` | — | Enemy 1 activates Unravel.<br>Enemy 1 unravels your Barkskin Tonic. |
| `EffectRefused` | the same | Enemy 1 resists the stun from Paralytic Toxin. |
| `EffectRefused` | — | Enemy 1 can't be Frozen. |
| `EffectRefused` | the same | Enemy 1 shrugs off Viper Flask. |
| `LossAwaits` | the same | Rootbind Net roots Enemy 1: 1 AP lost on their next turn. |
| `LossAwaits` | — | Sonic Clap staggers you: 1 AP lost on your next turn. |
| `LossRefused` | the same | Enemy 1 resists Rootbind Net's binding. |
| `LossRefused` | — | You shrug off Sonic Clap. |
| `BurdenShared` + `HpLost` | Exalted Balancer spreads 6 damage from You over 1 ally. | Exalted Balancer spreads 6 damage from you over 1 ally. |

**Reactions of the elements**

| Event | The old line | The line now |
| --- | --- | --- |
| `ElementsReacted` + `EffectCured` + `HpLost` | — | You set off Melt on Enemy 1 (Chilled): +40% damage.<br>Scorch deals 14 Fire damage to Enemy 1. |
| `ElementsReacted` | — | Enemy 1 sets off Resonance on you (Soaked and Rooted). |

**What is used**

| Event | The old line | The line now |
| --- | --- | --- |
| `ItemUsed` + `EffectBegan` | You throws Viper Flask at Enemy 1.<br>Viper Flask poisons Enemy 1.<br>Enemy 1 gains Viper Flask for 3 turns. | You throw Viper Flask at Enemy 1.<br>Viper Flask poisons Enemy 1 for 3 turns. |
| `ItemUsed` | You throws Plague Bomb among the enemies. | You throw Plague Bomb among the enemies. |
| `ItemUsed` | You restores 0 HP with Potion of Health. | You use Potion of Health to no effect. |
| `ItemUsed` + `EffectBegan` | You places Spring Trap around Mira Fenwick. | You place Spring Trap around Mira Fenwick. |
| `EffectBegan` | You places Spring Trap. | You place Spring Trap. |
| `TrapSprung` + `HpLost` | the same | Spring Trap triggers against Enemy 1 and deals 12 damage. |
| `TrapSprung` + `DamageSoftened` + `HpLost` | the same | Spell Rune Trap prevents 6 damage and deals 6 damage to Enemy 1. |
| `TrapSprung` + `LossAwaits` | Tripwire trips Enemy 1: 1 AP lost on its next turn. | Tripwire trips Enemy 1: 1 AP lost on their next turn. |
| `TrapSprung` + `EffectBegan` | the same | Weighted Net entangles Enemy 1: stunned for 1 turn. |
| `TrapSprung` + `EffectRefused` | the same | Enemy 1 tears free of Weighted Net. |
| `TrapSprung` + `EffectBegan` | the same | Frost Glyph freezes Enemy 1: Speed −25% for 2 turns. |
| `TrapSprung` + `EffectRefused` | the same | Enemy 1 shrugs off Frost Glyph. |
| `TrapSprung` + `EffectBegan` | Smoke Trap bursts around You: You, Mira Fenwick gain +20% Evasion until You's next turn. | Smoke Trap bursts around you: you and Mira Fenwick gain +20% Evasion until your next turn. |
| `TrapSprung` + `LossAwaits` | Gravity Well collapses: every enemy loses 1 AP on its next turn. | Gravity Well collapses: every enemy loses 1 AP on their next turn. |
| `StanceTaken` + `EffectBegan` | You uses Guard until their next turn. | You use Guard until your next turn. |
| `StanceTaken` | the same | Enemy 1 uses Evade until their next turn. |
| `SkillUsed` + `ManaLost` | You activates Rally the Line (3 AP). | You activate Rally the Line (20 Mana, 3 AP). |
| `SkillUsed` + `DieRolled` | You uses 6-sided Luck and rolls 3. The skill remains ready. | You use 6-sided Luck and roll 3. The skill remains ready. |
| `DieRolled` | the same | Enemy 1 uses 6-sided Luck and rolls 6. Their next attack is a guaranteed critical hit. |
| `DieRolled` | — | You use Loaded Die and roll 6. |
| `SkillUsed` + `SkillsRefreshed` | — | You activate Rally the Line (3 AP).<br>Rally the Line: your other skills are ready again. |
| `Fell` + `SkillsRefreshed` | the same | Enemy 1 falls.<br>Rally the Line refreshes after Enemy 1 is defeated. |
| `WeaponStolen` | You steals Damascus Steel Longsword from Enemy 1. | You steal Damascus Steel Longsword from Enemy 1. |
| `Summoned` | You summons Grey Wolf for 3 turns with Rally the Line. | You summon Grey Wolf for 3 turns with Rally the Line. |
| `Summoned` | the same | Mira Fenwick raises a vulnerable Battle Standard (1187 HP). |
| `Reacted` + `ManaLost` + `HpLost` | You spends 50 Mana on Greater Hellish Rebuke, returning 12 Fire damage to Enemy 1. | You spend 50 Mana on Greater Hellish Rebuke, returning 12 Fire damage to Enemy 1. |
| `ReactionDeclined` | You declines Greater Hellish Rebuke. | You decline Greater Hellish Rebuke. |
| `EscapeTried` | You fails to escape (45% chance). | You fail to escape (45% chance). |
| `IntentRead` | You reads Enemy 1's intent: attack is most likely right now. | You read Enemy 1's intent: an attack on you is most likely right now. |
| `IntentRead` | You reads Enemy 1's intent: item is most likely right now. | You read Enemy 1's intent: Viper Flask on Mira Fenwick is most likely right now. |
| `IntentRead` | You reads Enemy 1's intent: skill is most likely right now. | You read Enemy 1's intent: Rally the Line is most likely right now. |
| `IntentRead` | You reads Enemy 1's intent: spell is most likely right now. | You read Enemy 1's intent: a spell on you is most likely right now. |
| `IntentRead` | You reads Enemy 1's intent: Guard is most likely right now. | You read Enemy 1's intent: Guard is most likely right now. |
| `IntentRead` | You reads Enemy 1's intent: meditate is most likely right now. | You read Enemy 1's intent: Meditate is most likely right now. |
| `IntentRead` | You reads Enemy 1's intent: end turn is most likely right now. | You read Enemy 1's intent: the end of their turn is most likely right now. |

**What it brings**

| Event | The old line | The line now |
| --- | --- | --- |
| `Paid` | the same | Bandit Captain grants 20 EXP and 3 Silver. |
| `WonAlone` | You earns a victory with no living ally remaining. | You earn a victory with no living ally remaining. |
| `WonUnhurt` | You finishes combat without taking damage. | You finish combat without taking damage. |
| `WonUnhurt` | the same | Mira Fenwick finishes combat without taking damage. |
