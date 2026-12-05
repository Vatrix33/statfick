using System.Globalization;
using System.Text.RegularExpressions;
using static Statventure.Game.Data.Actors.JsNumbers;

namespace Statventure.Game.Data.Forge;

/// <summary>
/// The old game's forge rules (GM3 step 7; GM3-P27, GM3-P29, GM3-P54; Docs/Game/Arms.md, "`ForgeRules` and `ItemRules`"
/// and "How it works", step 7): <c>old-game/scripts/forge-engine.js</c> (FE) without reforging, the legacy items and the
/// tower's id edits, as functions of the forge's records (<see cref="ForgeTables"/>, in the old tables' orders) and a draw
/// source (FE's <c>random</c>: a function giving a number in [0, 1), each call one draw, in FE's order). Each function is
/// the old one's arithmetic on doubles in its order, its words and its refusals, held to the old game's own code by the
/// oracle's <c>forge-*</c> modules. The formulas' constants stay code (Q9): the rarities' prices, the odds, the slot levels,
/// the name prefixes and words. The makers Outlaw and Vampiric and the metals Mythilium and Exium are named by id, as FE
/// names them. The old <c>item()</c> cache isn't kept (a cost choice, not a rule).
/// </summary>
public sealed partial class ForgeRules
{
    // FE's names the rules read by id.
    const string Outlaw = "outlaw";
    const string Vampiric = "vampiric";
    const string Mythilium = "mythilium";
    const string Exium = "exium";

    /// <summary>The highest level gear is forged at (FE's <c>MAX_LEVEL</c>, Limitless's 200).</summary>
    public const int MaxLevel = 200;

    /// <summary>The share of a weapon's damage an element rune deals as its element (FE's <c>ELEMENT_SHARE</c>).</summary>
    public const double ElementSharePercent = 50;

    /// <summary>The resistance an element rune gives armour (FE's <c>ARMOR_RUNE_RESIST</c>).</summary>
    public const double ArmorRuneResist = 25;

    /// <summary>A masterwork's other parts are its metal this often (FE's <c>MASTERWORK_MYTHILIUM_CHANCE</c>).</summary>
    public const double MasterworkMetalChance = 0.25;

    /// <summary>Fitting a rune costs this share of its price (FE's <c>RUNE_FIT_SHARE</c>).</summary>
    public const double RuneFitShare = 0.25;

    /// <summary>Removing a rune costs its price this many times (FE's <c>RUNE_REMOVAL_MULTIPLIER</c>).</summary>
    public const double RuneRemovalMultiplier = 3;

    const string IdPrefix = "weapon-forged-";
    const string ArmorPrefix = "armor-forged-";
    const string MasterworkPrefix = "weapon-masterwork-";
    const string MasterworkArmorPrefix = "armor-masterwork-";
    const string MasterworkTemplatePrefix = "masterwork-";
    const string RuneItemPrefix = "rune-";

    /// <summary>FE's <c>RARITY_PRICE</c>.</summary>
    static readonly Dictionary<string, double> RarityPrice = new()
    {
        ["common"] = 120, ["uncommon"] = 600, ["rare"] = 2400, ["epic"] = 6000, ["legendary"] = 12000, ["masterwork"] = 24000, ["exotic"] = 24000,
    };

    /// <summary>FE's <c>RUNE_PRICE</c>.</summary>
    static readonly Dictionary<string, double> RunePrice = new() { ["rare"] = 12000, ["epic"] = 18000, ["legendary"] = 26000 };

    /// <summary>FE's <c>STAT_CODES</c>.</summary>
    static readonly Dictionary<string, string> StatCodes = new()
    {
        ["strength"] = "S", ["vitality"] = "V", ["mind"] = "M", ["dexterity"] = "D", ["intelligence"] = "I", ["wisdom"] = "W", ["speed"] = "P", ["luck"] = "L",
    };

    /// <summary>FE's <c>STAT_NAMES</c>.</summary>
    public static readonly IReadOnlyDictionary<string, string> StatNames = new Dictionary<string, string>
    {
        ["strength"] = "Strength", ["vitality"] = "Vitality", ["mind"] = "Mind", ["dexterity"] = "Dexterity", ["intelligence"] = "Intelligence",
        ["wisdom"] = "Wisdom", ["speed"] = "Speed", ["luck"] = "Luck",
    };

    /// <summary>FE's <c>ELEMENT_PREFIX</c>: a weapon's element rune's and a staff's or wand's ink's word before its name.</summary>
    public static readonly IReadOnlyDictionary<string, string> ElementPrefix = new Dictionary<string, string>
    {
        ["basic"] = "Fated", ["fire"] = "Igniting", ["water"] = "Cascading", ["earth"] = "Eroding", ["wind"] = "Gusting", ["lightning"] = "Crackling",
        ["ice"] = "Freezing", ["holy"] = "Radiant", ["dark"] = "Darkening", ["nature"] = "Blooming", ["death"] = "Withering", ["blood"] = "Bleeding",
    };

    /// <summary>FE's <c>ELEMENT_NAMES</c>.</summary>
    public static readonly IReadOnlyDictionary<string, string> ElementNames = new Dictionary<string, string>
    {
        ["basic"] = "Basic", ["fire"] = "Fire", ["water"] = "Water", ["earth"] = "Earth", ["wind"] = "Wind", ["lightning"] = "Lightning", ["ice"] = "Ice",
        ["holy"] = "Holy", ["dark"] = "Dark", ["nature"] = "Nature", ["death"] = "Death", ["blood"] = "Blood", ["physical"] = "Physical",
    };

    /// <summary>FE's <c>ARMOR_ELEMENT_PREFIX</c>: armour's element rune's word before its name.</summary>
    public static readonly IReadOnlyDictionary<string, string> ArmorElementPrefix = new Dictionary<string, string>
    {
        ["basic"] = "Spellproof", ["fire"] = "Fireproof", ["water"] = "Tideproof", ["earth"] = "Stoneproof", ["wind"] = "Galeproof", ["lightning"] = "Stormproof",
        ["ice"] = "Frostproof", ["holy"] = "Sunproof", ["dark"] = "Shadowproof", ["nature"] = "Thornproof", ["death"] = "Deathproof", ["blood"] = "Bloodproof",
    };

    /// <summary>FE's <c>TIERS</c>: a jewel's or gem's tier 1–3, its name and value.</summary>
    static readonly (string Name, double Value)[] Tiers = [("", 0), ("Lesser", 5), ("Regular", 10), ("Greater", 20)];

    /// <summary>FE's <c>MASTERWORK_PREFIXES</c> and <c>MASTERWORK_ARMOR_PREFIXES</c>.</summary>
    static readonly Dictionary<string, string> MasterworkPrefixes = new()
    {
        ["Matching"] = "Flawless", ["Empowered"] = "Exalted", ["Piercing"] = "Rending", ["Surehit"] = "Unerring", ["Critical"] = "Fateful",
    };

    static readonly Dictionary<string, string> MasterworkArmorPrefixes = new()
    {
        ["Matching"] = "Flawless", ["Fortified"] = "Unyielding", ["Nimble"] = "Fleeting", ["Hardy"] = "Enduring", ["Resistant"] = "Sealed", ["Spiked"] = "Thorned",
        ["Thirsting"] = "Sanguine", ["Arcane"] = "Eldritch",
    };

    // FE's odds: the rarities' at Levels 1, 50 and 100 (ODDS_POINTS, 283) and the tiers' anchors (TIER_ANCHORS, 287).
    static readonly double[] OddsAt1 = [50, 25, 15, 7, 3], OddsAt50 = [20, 25, 30, 15, 10], OddsAt100 = [5, 10, 20, 40, 25];
    static readonly (int Level, double[] Odds)[] TierAnchors = [(1, [85, 13, 2]), (35, [47, 45, 8]), (50, [15, 75, 10]), (70, [8, 47, 45]), (100, [3, 17, 80])];

    readonly ForgeTables _tables;
    readonly Dictionary<string, string> _makerByCode = new(StringComparer.Ordinal), _materialByCode = new(StringComparer.Ordinal),
        _armorMaterialByCode = new(StringComparer.Ordinal), _handleByCode = new(StringComparer.Ordinal), _stoneByCode = new(StringComparer.Ordinal),
        _inkByCode = new(StringComparer.Ordinal), _runeByCode = new(StringComparer.Ordinal);
    readonly Dictionary<string, int> _runeIndex = new(StringComparer.Ordinal);
    readonly Regex _armorIdPattern;

    /// <summary>The rules over <paramref name="tables"/> (each kind read now).</summary>
    public ForgeRules(ForgeTables tables)
    {
        _tables = tables;
        MakerIds = [.. tables.Makers.Keys];
        ArmorMakerIds = [.. tables.Makers.Where(m => m.Value.Armor is not null).Select(m => m.Key)];
        CasterMakerIds = tables.CasterMakers;
        WeaponMaterialIds = tables.WeaponMaterials;
        ArmorMaterialIds = tables.ArmorMaterials;
        HandleIds = tables.HandleMaterials;
        StoneIds = [.. tables.Stones.Keys];
        InkIds = [.. tables.Inks.Keys];
        RuneIds = [.. tables.Runes.Keys];
        WeaponIds = [.. tables.Weapons.Keys];
        CasterIds = [.. WeaponIds.Where(id => tables.Weapons[id].Caster is not null)];
        RegularIds = [.. WeaponIds.Where(id => tables.Weapons[id].Caster is null)];
        ArmorIds = [.. tables.Armors.Keys];
        // FE's *_BY_CODE: each table's codes, a later entry's winning (the checks keep them apart).
        foreach (var id in MakerIds)
            _makerByCode[tables.Makers[id].Code] = id;
        foreach (var id in WeaponMaterialIds)
            _materialByCode[tables.Materials[id].Code] = id;
        foreach (var id in ArmorMaterialIds)
            _armorMaterialByCode[tables.Materials[id].Code] = id;
        foreach (var id in HandleIds)
            _handleByCode[tables.Materials[id].Code] = id;
        foreach (var id in StoneIds)
            _stoneByCode[tables.Stones[id].Code] = id;
        foreach (var id in InkIds)
            _inkByCode[tables.Inks[id].Code] = id;
        for (var i = 0; i < RuneIds.Count; i++)
        {
            _runeByCode[tables.Runes[RuneIds[i]].Code] = RuneIds[i];
            _runeIndex[RuneIds[i]] = i;
        }
        // FE's ARMOR_ID_PATTERN (968): the armour types' ids in their order.
        _armorIdPattern = new Regex(
            $@"^({string.Join("|", ArmorIds.Select(Regex.Escape))})-([0-9]{{1,3}})-([a-z]{{5}})-([a-z]{{5}})-([a-z]{{5}})-s([0-2])((?:[a-z]{{3}})*)\z",
            RegexOptions.CultureInvariant);
    }

    /// <summary>The records the rules read.</summary>
    public ForgeTables Tables => _tables;

    /// <summary>FE's <c>MAKER_IDS</c>.</summary>
    public IReadOnlyList<string> MakerIds { get; }

    /// <summary>The makers of armour in the makers' order (FE's <c>ARMOR_MAKERS</c>' keys).</summary>
    public IReadOnlyList<string> ArmorMakerIds { get; }

    /// <summary>The makers of staffs' and wands' parts (FE's <c>CASTER_MAKERS</c>' keys).</summary>
    public IReadOnlyList<string> CasterMakerIds { get; }

    /// <summary>FE's <c>MATERIALS</c>' keys, <c>ARMOR_MATERIAL_LIST</c>'s ids and <c>CASTER_HANDLES</c>' keys.</summary>
    public IReadOnlyList<string> WeaponMaterialIds { get; }

    public IReadOnlyList<string> ArmorMaterialIds { get; }

    public IReadOnlyList<string> HandleIds { get; }

    /// <summary>FE's <c>STONES</c>', <c>INKS</c>' keys and <c>RUNE_IDS</c>.</summary>
    public IReadOnlyList<string> StoneIds { get; }

    public IReadOnlyList<string> InkIds { get; }

    public IReadOnlyList<string> RuneIds { get; }

    /// <summary>FE's <c>WEAPON_IDS</c>, <c>CASTER_IDS</c>, <c>REGULAR_IDS</c> and <c>ARMOR_IDS</c>.</summary>
    public IReadOnlyList<string> WeaponIds { get; }

    public IReadOnlyList<string> CasterIds { get; }

    public IReadOnlyList<string> RegularIds { get; }

    public IReadOnlyList<string> ArmorIds { get; }

    IReadOnlyDictionary<string, ForgeMaker> Makers => _tables.Makers;
    IReadOnlyDictionary<string, ForgeMaterial> Materials => _tables.Materials;
    IReadOnlyDictionary<string, ForgeShape> Shapes => _tables.Shapes;
    IReadOnlyDictionary<string, ForgeArmorPart> ArmorParts => _tables.ArmorParts;
    IReadOnlyDictionary<string, ForgeWeapon> Weapons => _tables.Weapons;
    IReadOnlyDictionary<string, ForgeArmor> Armors => _tables.Armors;
    IReadOnlyDictionary<string, ForgeStone> Stones => _tables.Stones;
    IReadOnlyDictionary<string, ForgeInk> Inks => _tables.Inks;
    IReadOnlyDictionary<string, ForgeRune> Runes => _tables.Runes;
    IReadOnlyDictionary<string, ForgeMasterwork> Masterworks => _tables.Masterworks;

    // ---------- Numbers (FE 266–322) ----------

    /// <summary>FE's <c>clampLevel</c>: the whole level (0 and NaN as 1) held to 1–200.</summary>
    public static int ClampLevel(double level)
    {
        var number = double.IsNaN(level) || level == 0 ? 1 : level;
        return (int)Clamp(Math.Floor(number), 1, MaxLevel);
    }

    /// <summary>
    /// FE's <c>levelCurve</c> (274): 0 at Level 1 to 1 at 100, rising quickly early (<c>1 − (1 − (L − 1)/99)^1.4</c>), and
    /// past 100 at the average pace of Levels 1–100. <see cref="Math.Pow"/> is the C library's pow, as V8's on Linux.
    /// </summary>
    public static double LevelCurve(double level)
    {
        var value = ClampLevel(level);
        return value <= 100 ? 1 - Math.Pow(1 - (double)(value - 1) / 99, 1.4) : 1 + (double)(value - 100) / 99;
    }

    /// <summary>The level the odds are read at: they stop changing at Level 100 (FE's <c>oddsLevel</c>).</summary>
    static int OddsLevel(double level) => Math.Min(100, ClampLevel(level));

    static double Lerp(double from, double to, double t) => from + (to - from) * t;

    static double Clamp(double value, double min, double max) => Math.Min(max, Math.Max(min, value));

    static double Round2(double value) => Round(value * 100) / 100;

    /// <summary>FE's <c>rarityOdds</c> (288, <c>curveOdds</c>): the five rarities' odds in % at a level, one smooth curve each through Levels 1, 50 and 100.</summary>
    public static double[] RarityOdds(double level)
    {
        double x = OddsLevel(level);
        var la = (x - 50) * (x - 100) / ((1 - 50) * (1 - 100));
        var lb = (x - 1) * (x - 100) / ((50 - 1) * (50 - 100));
        var lc = (x - 1) * (x - 50) / ((100 - 1) * (100 - 50));
        var raw = new double[OddsAt1.Length];
        var total = 0.0;
        for (var i = 0; i < raw.Length; i++)
        {
            raw[i] = Math.Max(0, OddsAt1[i] * la + OddsAt50[i] * lb + OddsAt100[i] * lc);
            total += raw[i];
        }
        if (total == 0 || double.IsNaN(total))
            total = 1;
        for (var i = 0; i < raw.Length; i++)
            raw[i] = raw[i] * 100 / total;
        return raw;
    }

    /// <summary>FE's <c>tierOdds</c> (289–296): Lesser's, Regular's and Greater's odds in % at a level, straight between the anchors.</summary>
    public static double[] TierOdds(double level)
    {
        var x = OddsLevel(level);
        var upper = Array.FindIndex(TierAnchors, a => a.Level >= x);
        if (upper <= 0)
            return [.. TierAnchors[0].Odds];
        var (fromLevel, from) = TierAnchors[upper - 1];
        var (toLevel, to) = TierAnchors[upper];
        var t = (double)(x - fromLevel) / (toLevel - fromLevel);
        return [.. from.Select((value, i) => value + (to[i] - value) * t)];
    }

    /// <summary>FE's <c>weightedIndex</c> (305–310): one draw; weights below 0 count as 0; the last index when no weight takes the roll below 0.</summary>
    public static int WeightedIndex(IReadOnlyList<double> weights, Func<double> random)
    {
        var total = 0.0;
        foreach (var weight in weights)
            total += Math.Max(0, weight);
        var roll = random() * total;
        for (var i = 0; i < weights.Count; i++)
        {
            roll -= Math.Max(0, weights[i]);
            if (roll < 0)
                return i;
        }
        return weights.Count - 1;
    }

    /// <summary>FE's <c>pick</c> (311): one draw; none from an empty list (the draw taken all the same).</summary>
    public static T? Pick<T>(IReadOnlyList<T> list, Func<double> random) where T : class
    {
        var index = Math.Min(list.Count - 1, Math.Floor(random() * list.Count));
        return index >= 0 && index < list.Count ? list[(int)index] : null;
    }

    /// <summary>FE's <c>rollRarity</c> (312–315): a rarity index up to <paramref name="maxIndex"/> by the level's odds.</summary>
    public static int RollRarity(double level, int maxIndex, Func<double> random) =>
        WeightedIndex([.. RarityOdds(level).Select((value, i) => i <= maxIndex ? value : 0)], random);

    /// <summary>FE's <c>rollSlots</c> (317–322): a weapon's rune slots, 1 from Level 40, 2 from 60, 3 from 85; one more 4 % of the time, then another 15 %.</summary>
    public static int RollSlots(double level, Func<double> random)
    {
        var value = ClampLevel(level);
        var slots = value >= 85 ? 3 : value >= 60 ? 2 : value >= 40 ? 1 : 0;
        if (slots < 3 && random() < 0.04)
        {
            slots++;
            if (slots < 3 && random() < 0.15)
                slots++;
        }
        return slots;
    }

    /// <summary>FE's <c>rollArmorSlots</c> (902–907): armour's rune slots, 1 from Level 40, 2 from 60; one more 4 % of the time.</summary>
    public static int RollArmorSlots(double level, Func<double> random)
    {
        var value = ClampLevel(level);
        var slots = value >= 60 ? 2 : value >= 40 ? 1 : 0;
        if (slots < 2 && random() < 0.04)
            slots++;
        return slots;
    }

    /// <summary>A rarity's place among the seven (FE's <c>RARITIES.indexOf</c>; −1 for none).</summary>
    static int RarityIndex(string? rarity) => rarity is null ? -1 : IndexOf(ForgeNames.Rarities, rarity);

    static int IndexOf(IReadOnlyList<string> list, string value)
    {
        for (var i = 0; i < list.Count; i++)
            if (list[i] == value)
                return i;
        return -1;
    }

    /// <summary>FE's <c>rarityCap</c> (366): a maximum rarity's index, at most legendary's.</summary>
    static int RarityCap(string? maxRarity) => RarityIndex(maxRarity) is var index && index >= 0 ? Math.Min(4, index) : 4;

    /// <summary>The rarities a part is tried at (FE 349): the first, down to common, then up to the cap.</summary>
    static IEnumerable<int> FallbackOrder(int first, int maxIndex)
    {
        for (var i = first; i >= 0; i--)
            yield return i;
        for (var i = first + 1; i <= maxIndex; i++)
            yield return i;
    }

    /// <summary>
    /// A number as JavaScript's <c>String(n)</c> writes it (ECMA-262 Number::toString), as the old texts put numbers in:
    /// plain from 10⁻⁶ up to below 10²¹, "1.5e+21" and "1e-7" outside (the sheet's <c>SheetTexts.Number</c>, which the data
    /// library can't see).
    /// </summary>
    public static string Js(double value)
    {
        if (double.IsNaN(value))
            return "NaN";
        if (double.IsInfinity(value))
            return value > 0 ? "Infinity" : "-Infinity";
        if (value == 0)
            return "0";
        var text = Math.Abs(value).ToString("R", CultureInfo.InvariantCulture);
        var exponent = 0;
        var e = text.IndexOfAny(['E', 'e']);
        if (e >= 0)
        {
            exponent = int.Parse(text[(e + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            text = text[..e];
        }
        var dot = text.IndexOf('.');
        var whole = dot >= 0 ? text[..dot] : text;
        var all = whole + (dot >= 0 ? text[(dot + 1)..] : "");
        var n = whole.Length + exponent;
        var leading = 0;
        while (leading < all.Length - 1 && all[leading] == '0')
            leading++;
        var digits = all[leading..].TrimEnd('0');
        n -= leading;
        var k = digits.Length;
        string body;
        if (k <= n && n <= 21)
            body = digits + new string('0', n - k);
        else if (0 < n && n <= 21)
            body = digits[..n] + "." + digits[n..];
        else if (-6 < n && n <= 0)
            body = "0." + new string('0', -n) + digits;
        else
            body = digits[..1] + (k > 1 ? "." + digits[1..] : "") + "e" + (n - 1 >= 0 ? "+" : "-") + Math.Abs(n - 1).ToString(CultureInfo.InvariantCulture);
        return (value < 0 ? "-" : "") + body;
    }
}
