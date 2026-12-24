namespace Statventure.Game.Sounds;

/// <summary>
/// The game's sounds' names: GM1's eight interface sounds (GM1-11, Q13, Q14; Docs/Game/Foundation.md, "The sounds") and
/// GM2's seven for the hero (Q38; Docs/Game/Hero.md, "Sounds" and "How it works", step 12) and GM3's five for the gear
/// (Q13, Q151–Q155; Docs/Game/Arms.md, "How it works", step 17), each an effect patch at
/// <c>audio/effects/&lt;name&gt;</c> in <c>audio.pak</c> (GM1 step 4's and GM2 step 12's patches), played by name through
/// <c>GameUi.Sound</c> (a name with no patch in the data is logged once and skipped). Which action plays which of GM2's
/// seven, and when, is GM2-P17 (Hero.md, "How it works", step 12), wired by GM2's steps 7 and 8; GM3's five, GM3 step 17's
/// (an equip by the item's category, a shield's as armour's; an unequip; a Forge in Dev Mode's catalogue, a reforge on a shop's anvil: GM6-71). GM6's eight for the towns
/// (GM6-2, GM6-63, GM6-68 to GM6-73; Docs/Game/Towns.md, "How it works", step C7) are asked for by the shops' windows, the last by the pack.
/// </summary>
public static class SoundNames
{
    /// <summary>A button pressed (and a volume slider let go, at the new level).</summary>
    public const string Press = "ui-press";
    /// <summary>A switch, box or select changed.</summary>
    public const string Toggle = "ui-toggle";
    /// <summary>A window opening.</summary>
    public const string Open = "ui-open";
    /// <summary>A window closing.</summary>
    public const string Close = "ui-close";
    /// <summary>A character file written.</summary>
    public const string Saved = "game-saved";
    /// <summary>A character opened: Continue, Open, New, Load Character.</summary>
    public const string Opened = "game-opened";
    /// <summary>An action refused: a file that isn't a character, an empty name.</summary>
    public const string Refused = "ui-refused";
    /// <summary>A character deleted.</summary>
    public const string Deleted = "game-deleted";

    /// <summary>A race chosen in the carousel, or changed (Dev Mode's too): the race's emblem stamped firmly.</summary>
    public const string RaceChosen = "race-chosen";
    /// <summary>One of the maker's choices changed, a preset picked among them: a pattern book's page flicked.</summary>
    public const string MakerChoice = "maker-choice";
    /// <summary>The maker's random roll: the pounce pot shaken.</summary>
    public const string MakerRandom = "maker-random";
    /// <summary>A free point spent on an attribute, once per point: an ink drop.</summary>
    public const string PointSpent = "point-spent";
    /// <summary>A level up (Dev Mode's without EXP too): gold leaf laid and burnished.</summary>
    public const string LevelUp = "level-up";
    /// <summary>The free points spent given back: the wax tablet smoothed.</summary>
    public const string Respec = "respec";
    /// <summary>The hero confirmed ("Begin as …"): the book clapped shut.</summary>
    public const string HeroConfirmed = "hero-confirmed";

    /// <summary>A weapon put in a hand (Q151): drawn slowly from leather.</summary>
    public const string WeaponEquipped = "weapon-equipped";

    /// <summary>Armour or a shield put on (Q152): a buckle snapped shut.</summary>
    public const string ArmorEquipped = "armor-equipped";

    /// <summary>An artifact put on (Q153): a ring slipped on.</summary>
    public const string ArtifactEquipped = "artifact-equipped";

    /// <summary>A slot's item taken off (Q154): a buckle undone, the piece set down.</summary>
    public const string ItemUnequipped = "item-unequipped";

    /// <summary>A piece forged in Dev Mode's catalogue (Q155), one reforged and paid for on a shop's anvil (GM6-71): one hammer strike.</summary>
    public const string ItemForged = "item-forged";

    /// <summary>The hero pays in a shop: a purchase, the carriage.</summary>
    public const string Coins = "coins";

    /// <summary>A piece laid on a shop's anvil.</summary>
    public const string PieceLaid = "piece-laid";

    /// <summary>An ingredient laid into the cauldron's boxes, or a recipe's three at once.</summary>
    public const string IngredientAdded = "ingredient-added";

    /// <summary>A potion or poison brewed: the pot bubbles as long as it is seen to, 1.2 seconds, the one sound that may last longer than 0.3.</summary>
    public const string PotionBrewed = "potion-brewed";

    /// <summary>A shop entered or left: the little bell over its door, in place of a window's opening and closing (GM6-69, GM6-73).</summary>
    public const string ShopDoor = "shop-door";

    /// <summary>Something sold in a shop, one piece or many (GM6-70): a handful of coins into the purse.</summary>
    public const string ItemSold = "item-sold";

    /// <summary>A recipe learnt at the Apothecary's (GM6-72): a page turned, the quill writes it down.</summary>
    public const string RecipeLearnt = "recipe-learnt";

    /// <summary>A potion drunk from the pack, outside a battle (GM6-63): the cork is pulled, one gulp. In a battle it is <see cref="PotionDrunk"/>.</summary>
    public const string PotionUncorked = "potion-uncorked";

    /// <summary>GM2's seven (Q38), in its order: each outweighs every sound of GM1's in an action (GM2-P17).</summary>
    public static IReadOnlyList<string> Hero { get; } = [RaceChosen, MakerChoice, MakerRandom, PointSpent, LevelUp, Respec, HeroConfirmed];

    /// <summary>GM3's five (Q13), in the order they were asked (Q151–Q155): each outweighs every sound of GM1's in an action, as GM2's.</summary>
    public static IReadOnlyList<string> Gear { get; } = [WeaponEquipped, ArmorEquipped, ArtifactEquipped, ItemUnequipped, ItemForged];

    /// <summary>GM6's eight for the towns, in the order they were made: each outweighs every sound of GM1's in an action, as the gear's.</summary>
    public static IReadOnlyList<string> Towns { get; } = [Coins, PieceLaid, IngredientAdded, PotionBrewed, ShopDoor, ItemSold, RecipeLearnt, PotionUncorked];

    // ---------- The battle (GM5 step D5) ----------

    /// <summary>A blow with a blade hits: swords, daggers, axes, claws.</summary>
    public const string BladeHits = "hit-blade";
    /// <summary>A blow with something blunt hits: maces, clubs, hammers, flails, staffs, horns.</summary>
    public const string BluntHits = "hit-blunt";
    /// <summary>A point hits: spears, lances, rapiers, antlers, arrows and bolts.</summary>
    public const string PointHits = "hit-point";
    /// <summary>A blow with the bare hand hits.</summary>
    public const string FistHits = "hit-fist";
    /// <summary>A blow is critical: laid over its own sound.</summary>
    public const string CriticalHit = "critical-hit";
    /// <summary>A blow lands on somebody whose guard takes some of it (GM5-116): a wooden shield's knock, laid over its own sound.</summary>
    public const string BlowGuarded = "blow-guarded";
    /// <summary>A blow or a shot misses.</summary>
    public const string Missed = "miss";
    /// <summary>A bow or a crossbow lets go.</summary>
    public const string BowReleased = "bow-release";
    /// <summary>Guard is taken.</summary>
    public const string GuardTaken = "guard";
    /// <summary>Evade is taken: the leap back and its landing.</summary>
    public const string EvadeTaken = "evade";
    /// <summary>Somebody falls.</summary>
    public const string Falls = "fall";
    /// <summary>A potion drunk, or given to an ally.</summary>
    public const string PotionDrunk = "potion-drunk";
    /// <summary>A poison thrown at an enemy.</summary>
    public const string FlaskBroken = "flask-broken";
    /// <summary>A trap laid.</summary>
    public const string TrapLaid = "trap-laid";
    /// <summary>A trap goes off (GM5-117, GM5-122), one with iron jaws: Spring Trap, Sentry Trap, any kind added later.</summary>
    public const string TrapSprung = "trap-sprung";
    /// <summary>A trap of cords goes off: Tripwire, Weighted Net.</summary>
    public const string CordSprung = "trap-sprung-cord";
    /// <summary>A trap of runes goes off: Spell Rune Trap, Frost Glyph, Gravity Well.</summary>
    public const string RuneSprung = "trap-sprung-rune";
    /// <summary>A Smoke Trap goes off.</summary>
    public const string SmokeSprung = "trap-sprung-smoke";
    /// <summary>A battle begins.</summary>
    public const string BattleBegun = "battle-begun";
    /// <summary>The turn of one of the player’s heroes.</summary>
    public const string HeroTurn = "hero-turn";
    /// <summary>A step of an attack from near: on the way in, and landing back.</summary>
    public const string Step = "step";
    /// <summary>Somebody meditates.</summary>
    public const string Meditated = "meditate";
    /// <summary>The party flees.</summary>
    public const string PartyFlees = "flight";
    /// <summary>A battle won.</summary>
    public const string Victory = "victory";
    /// <summary>A battle lost.</summary>
    public const string Defeat = "defeat";

    /// <summary>An element's reaction: each its own sound, by its id in the data (<c>data/battle/reactions/&lt;id&gt;</c>); a mod's brings its own patch.</summary>
    public static string Reaction(string id) => "reaction-" + id;

    /// <summary>
    /// The battle's thirty-seven (Docs/Game/Combat.md, "How it works", step D5), in the order the listening page asked for
    /// them, the four of the second page beside those they go with; heard through <c>BattleSounds</c>. Chosen by the user by ear.
    /// </summary>
    public static IReadOnlyList<string> Battle { get; } =
    [
        BladeHits, BluntHits, PointHits, FistHits, CriticalHit, BlowGuarded, Missed, BowReleased,
        GuardTaken, EvadeTaken, Falls, PotionDrunk, FlaskBroken, TrapLaid, TrapSprung, CordSprung, RuneSprung, SmokeSprung,
        BattleBegun, HeroTurn, Step, Meditated, PartyFlees, Victory, Defeat,
        .. new[] { "resonance", "melt", "steam", "topple", "wildfire", "electrocute", "flash-freeze", "purify", "devour", "overgrowth", "exsanguinate", "blood-harvest" }.Select(Reaction),
    ];

    /// <summary>Those of <see cref="Battle"/> the user wants to be silent.</summary>
    public static IReadOnlyList<string> BattleSilent { get; } = [];

    /// <summary>Those of <see cref="Battle"/> that aren't asked for: the ones the user wants to be silent.</summary>
    public static IReadOnlyCollection<string> BattleUnheard => [.. Battle.Except(All)];

    /// <summary>All of them: GM1's eight in its design's order, GM2's seven in Q38's, GM3's five, GM6's eight, then GM5's 37 for the battle.</summary>
    public static IReadOnlyList<string> All { get; } = [Press, Toggle, Open, Close, Saved, Opened, Refused, Deleted, .. Hero, .. Gear, .. Towns, .. Battle.Except(BattleSilent)];

    /// <summary>Where a sound's patch is in the game's data.</summary>
    public static string PatchPath(string name) => "audio/effects/" + name;
}
