namespace Statventure.Game.Sounds;

/// <summary>
/// The game's sounds' names: GM1's eight interface sounds (GM1-11, Q13, Q14; Docs/Game/Foundation.md, "The sounds") and
/// GM2's seven for the hero (Q38; Docs/Game/Hero.md, "Sounds" and "How it works", step 12) and GM3's five for the gear
/// (Q13, Q151–Q155; Docs/Game/Arms.md, "How it works", step 17), each an effect patch at
/// <c>audio/effects/&lt;name&gt;</c> in <c>audio.pak</c> (GM1 step 4's and GM2 step 12's patches), played by name through
/// <c>GameUi.Sound</c> (a name with no patch in the data is logged once and skipped). Which action plays which of GM2's
/// seven, and when, is GM2-P17 (Hero.md, "How it works", step 12), wired by GM2's steps 7 and 8; GM3's five, GM3 step 17's
/// (an equip by the item's category, a shield's as armour's; an unequip; a Forge in Dev Mode's catalogue). GM6's six for the towns
/// (GM6-2; Docs/Game/Towns.md, "How it works", step C7) are asked for by the shops' windows but have no patches until the user has
/// chosen them by ear: until then they are skipped as any name without one.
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

    /// <summary>A piece forged in Dev Mode's catalogue (Q155): one hammer strike.</summary>
    public const string ItemForged = "item-forged";

    /// <summary>Coins change hands in a shop: a purchase, a sale, the carriage, a recipe learnt.</summary>
    public const string Coins = "coins";

    /// <summary>A piece laid on a shop's anvil.</summary>
    public const string PieceLaid = "piece-laid";

    /// <summary>A piece reforged and paid for.</summary>
    public const string ItemReforged = "item-reforged";

    /// <summary>An ingredient laid into the cauldron's boxes, or a recipe's three at once.</summary>
    public const string IngredientAdded = "ingredient-added";

    /// <summary>A potion or poison brewed: the pot bubbles as long as it is seen to, 1.2 seconds, the one sound that may last longer than 0.3.</summary>
    public const string PotionBrewed = "potion-brewed";

    /// <summary>A shop entered: its door, in place of a window's opening.</summary>
    public const string ShopEntered = "shop-entered";

    /// <summary>GM2's seven (Q38), in its order: each outweighs every sound of GM1's in an action (GM2-P17).</summary>
    public static IReadOnlyList<string> Hero { get; } = [RaceChosen, MakerChoice, MakerRandom, PointSpent, LevelUp, Respec, HeroConfirmed];

    /// <summary>GM3's five (Q13), in the order they were asked (Q151–Q155): each outweighs every sound of GM1's in an action, as GM2's.</summary>
    public static IReadOnlyList<string> Gear { get; } = [WeaponEquipped, ArmorEquipped, ArtifactEquipped, ItemUnequipped, ItemForged];

    /// <summary>GM6's six for the towns, in the order of its candidates: each outweighs every sound of GM1's in an action, as the gear's.</summary>
    public static IReadOnlyList<string> Towns { get; } = [Coins, PieceLaid, ItemReforged, IngredientAdded, PotionBrewed, ShopEntered];

    /// <summary>The twenty that have patches: GM1's eight in its design's order, GM2's seven in Q38's, then GM3's five.</summary>
    public static IReadOnlyList<string> All { get; } = [Press, Toggle, Open, Close, Saved, Opened, Refused, Deleted, .. Hero, .. Gear];

    /// <summary>Where a sound's patch is in the game's data.</summary>
    public static string PatchPath(string name) => "audio/effects/" + name;
}
