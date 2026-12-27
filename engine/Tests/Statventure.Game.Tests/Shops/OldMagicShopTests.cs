using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// The Magic Tower's and the Institute's goods, prices and spells (<see cref="MagicShops"/>, <see cref="SpellLearning"/>, <see cref="StockMaker.StockUpInstitute"/>;
/// GM7 steps A17 and A19) beside the old game's (Reference/old-game/magic-tower.json; the form in Tools/OldGameOracle/shared/town/tower.cjs), with its 388 spells
/// (GM7-P17) and goods for six hours: 193 visits, the goods drawn draw by draw among them, after each click the purse, the pack, the spells known, the shelves, the
/// question and the status line, and what the lists read; and what every spell costs for every class. The runes are <see cref="OldRuneTests"/>'.
/// </summary>
public class OldMagicShopTests
{
    // ---------- The old game's spells and what makes them cheaper ----------

    static readonly SpellCatalogue Spells = new(OldSpells.All.ToDictionary(spell => spell.Key, spell => new Spell
    {
        Name = spell.Value.GetProperty("name").GetString()!, Element = spell.Value.GetProperty("element").GetString()!, Tier = spell.Value.GetProperty("tier").GetInt32(),
        PriceSilver = spell.Value.GetProperty("priceSilver").GetInt32(), InShops = !spell.Value.TryGetProperty("shopAvailable", out var there) || there.GetBoolean(),
    }));

    // Which class takes how many percent off from which level, for which element or up to which tier (old-game/classes; GM8 has the rules).
    static readonly (string Class, int Level, string? Element, int MostTier, double Percent)[] Cheaper =
    [
        .. new[] { ("aeromancer", "wind"), ("aquamancer", "water"), ("botanomancer", "nature"), ("cryomancer", "ice"), ("electromancer", "lightning"), ("geomancer", "earth"), ("hemomancer", "blood"), ("hierophant", "basic"),
            ("luxomancer", "holy"), ("necromancer", "death"), ("pyromancer", "fire"), ("umbramancer", "dark") }.Select(one => (one.Item1, 8, (string?)one.Item2, 10, 30.0)),
        ("cleric", 7, "holy", 10, 30), ("warlock", 6, "dark", 10, 30), ("druid", 4, "nature", 10, 50), ("cardinal-priest", 3, "holy", 10, 50), ("mage", 3, null, 2, 50), ("archivist", 1, null, 10, 10), ("archivist", 4, null, 10, 10),
        ("scholar", 1, null, 10, 15), ("scholar", 3, null, 10, 15), ("spellcaster", 4, null, 10, 5), ("wizard", 4, null, 10, 5), ("wise-man", 1, null, 10, 25), ("great-mage", 4, null, 10, 50),
    ];

    /// <summary>Somebody of the party: their classes and the spells they know.</summary>
    sealed record Member(Dictionary<string, int> Classes, IReadOnlyCollection<string> Known);

    /// <summary>What a spell costs one of the party less, in percent: their own classes', and half where another knows it and a Wizard of level 7 is with them.</summary>
    static double DiscountOf(string id, Member learner, IReadOnlyList<Member> party)
    {
        var spell = Spells.Spells[id];
        return Cheaper.Where(one => learner.Classes.GetValueOrDefault(one.Class) >= one.Level && (one.Element ?? spell.Element) == spell.Element && spell.Tier <= one.MostTier).Sum(one => one.Percent)
            + (party.Any(one => one != learner && one.Known.Contains(id)) && party.Any(one => one.Classes.GetValueOrDefault("wizard") >= 7) ? 50 : 0);
    }

    static string? Text(JsonElement of, string name) => of.TryGetProperty(name, out var text) ? text.GetString() : null;
    static string[] Texts(JsonElement of, string name) => of.TryGetProperty(name, out var list) ? [.. list.EnumerateArray().Select(one => one.GetString()!)] : [];
    static Dictionary<string, int> ClassesOf(JsonElement person) => person.TryGetProperty("classes", out var classes) ? classes.EnumerateObject().ToDictionary(one => one.Name, one => one.Value.GetInt32()) : [];

    /// <summary>
    /// All 388 without a discount, and a spell of each element's lower tiers and a dearer one with every class's discount, the first level before it, several together and a Wizard's
    /// teaching: at both places, and what a companion pays. A few are a Silver dearer: a tenth or a third off left a hair less than a whole Silver as a double, and the old
    /// game dropped all of it (GM6-31).
    /// </summary>
    [Fact]
    public void EverySpellCostsWhatItDidButForALostSilver()
    {
        var wrong = new List<string>();
        MagicShops tower = new(ItemRulesTests.Rules, Spells, MagicPlace.Tower), institute = new(ItemRulesTests.Rules, Spells, MagicPlace.Institute);
        int cases = 0, prices = 0, lost = 0, nothing = 0;
        foreach (var (input, output) in OldGameReference.Load("magic-tower").Cases.Where(one => one.Input.TryGetProperty("prices", out _)))
        {
            cases++;
            var ids = Texts(input, "prices");
            Member MemberOf(JsonElement person) => new(ClassesOf(person), Texts(person, "spells"));
            var hero = MemberOf(input.GetProperty("hero"));
            var companions = input.TryGetProperty("companions", out var mates) ? mates.EnumerateArray().Select(MemberOf).ToList() : [];
            IReadOnlyList<Member> party = [hero, .. companions];
            void Compare(string where, JsonElement theirs, Member who, MagicShops shop)
            {
                Assert.Equal(ids.Length, theirs.GetArrayLength());
                foreach (var (id, old) in ids.Zip(theirs.EnumerateArray().Select(price => price.GetDouble())))
                {
                    prices++;
                    var discount = DiscountOf(id, who, party);
                    var ours = shop.PriceOf(Spells.Spells[id], discount);
                    nothing += ours == 0 ? 1 : 0;
                    // The Silver that was lost at the Tower; the Institute's four fifths are of that.
                    var exact = Spells.Spells[id].PriceSilver * (100 - (decimal)discount) / 100;
                    if (ours != old && exact == Math.Floor(exact) && ours == (shop == tower ? (double)exact : Math.Round((double)exact * 0.8)) && ours == old + 1)
                        lost++;
                    else if (ours != old)
                        wrong.Add($"{Text(input, "name")}, {where}, {id}, {discount} % off: {old}, port {ours}");
                }
            }
            Compare("the Tower", output.GetProperty("tower"), hero, tower);
            Compare("the Institute", output.GetProperty("institute"), hero, institute);
            foreach (var (theirs, who) in (output.TryGetProperty("companions", out var list) ? list.EnumerateArray().ToList() : []).Zip(companions))
                Compare("a companion", theirs, who, tower);
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n{string.Join("\n", wrong.Take(20))}");
        Assert.Equal((61, 7048, 166, 210), (cases, prices, lost, nothing));
    }

    // ---------- The visits ----------

    // Why, and what the old game did.
    const string Kept = "W 2, W 23, GM6-P5: goods stay for their window, and an opened save loses only what can't lie there; the old game made them all anew, or left them",
        TooHigh = "W 23: a spell that can't be learned yet says so; the old button was there and did nothing",
        NotTaught = "W 23: what no place teaches has no price and no button; it had both",
        WholeSilver = "GM6-31: a third or an eighth off leaves whole Silver where there is one; a double's rounding lost it",
        CheapestPrice = "W 4, GM6-5: no shop pays more than the piece costs at the cheapest place; the old ones did, with a Treasure Seeker",
        BuyersLevel = "R11: Doctor's Orders has the level of who buys it; it had the one the hero had as the shelves were filled",
        AnotherTower = "who goes away leaves the window; the old one went on teaching the Tower's spells in another city",
        ModGone = "GM7-P14: a spell whose mod is gone stays and isn't shown; the old game dropped it at its next start, and asked about unlearning Nothing",
        WrittenAnew = "what the open list says is so; the old one still said Known",
        OwnLevel = "W 19: whoever learns a spell needs the level for it; the old companions didn't",
        CompanionsWords = "the question and the answer are the same for all, until the companions have names (GM11); they said for whom",
        DevMode = "what the Dev Mode gives isn't the shops' (C2, GM11)";

    /// <summary>What the port does otherwise on purpose: the visit, why, and each thing that differs, with its action's place and what the port says there.</summary>
    static readonly Dictionary<string, (string Why, string[] Port)> OnPurpose = new()
    {
        ["W 2: every loading brings other goods, the Tower"] = (Kept, ["4 goods: kept, 6 staffs and wands, 12 spells"]),
        ["W 2: every loading brings other goods, the Institute"] = (Kept, ["4 goods: kept, 6 staffs and wands, 7 clothing, 12 spells"]),
        ["W 23: a lower level leaves the Institute's spells, some can't be learned"] = (TooHigh,
        [
            "3 reads: Event Horizon 48 Gold LevelTooLow / Glacial Spear 48 Gold LevelTooLow / Sanguine Pact 46 Gold · 40 Silver LevelTooLow / Verdant Eruption 48 Gold · 80 Silver LevelTooLow / "
                + "Aether Rupture 47 Gold · 20 Silver LevelTooLow",
        ]),
        ["W 23: a lower level draws the Tower's spells anew"] = (TooHigh,
        [
            "3 reads: Inferno Orb 59 Gold LevelTooLow / Summon - Greater Water Spirit 65 Gold LevelTooLow / Arcane Barrage 55 Gold LevelTooLow / Soul Extinction 60 Gold LevelTooLow / Quake Hammer 60 Gold · 70 Silver LevelTooLow",
            "4 goods: kept, 6 staffs and wands, 12 spells",
        ]),
        ["saved shelves: the Tower's, a staff short"] = (Kept, ["0 goods: kept, 5 staffs and wands, 12 spells"]),
        ["saved shelves: the Tower's, the same staff twice"] = (Kept, ["0 goods: kept, 5 staffs and wands, 12 spells"]),
        ["saved shelves: the Tower's, a sword among the staffs"] = (Kept, ["0 goods: kept, 5 staffs and wands, 12 spells"]),
        ["saved shelves: the Tower's, a robe among the staffs"] = (Kept, ["0 goods: kept, 5 staffs and wands, 12 spells"]),
        ["saved shelves: the Tower's, eleven spells"] = (Kept, ["0 goods: kept, 6 staffs and wands, 11 spells"]),
        ["saved shelves: the Tower's, no spells"] = (Kept, ["0 goods: kept, 6 staffs and wands, 0 spells"]),
        ["saved shelves: the Tower's, one spell twice"] = (Kept, ["0 goods: kept, 6 staffs and wands, 11 spells"]),
        ["saved shelves: the Tower's, two spells early"] = (Kept, ["0 goods: kept, 6 staffs and wands, 12 spells"]),
        ["saved shelves: the Tower's, a spell twenty levels early"] = (Kept, ["0 goods: kept, 6 staffs and wands, 12 spells"]),
        ["saved shelves: the Tower's, a creature's spell"] = (Kept, ["0 goods: kept, 6 staffs and wands, 12 spells"]),
        ["saved shelves: the Tower's, a spell nobody knows"] = (Kept, ["0 goods: kept, 6 staffs and wands, 12 spells"]),
        ["saved shelves: the Tower's, a level lower"] = (Kept, ["0 goods: kept, 6 staffs and wands, 12 spells"]),
        ["saved shelves: the Institute's, a staff short"] = (Kept, ["0 goods: kept, 5 staffs and wands, 7 clothing, 12 spells"]),
        ["saved shelves: the Institute's, the same staff twice"] = (Kept, ["0 shelf of tower: 5 of 6, without nothing, with nothing"]),
        ["saved shelves: the Institute's, a sword among the staffs"] = (Kept, ["0 shelf of tower: 5 of 6, without weapon-forged-longsword-34-abdam-hfoak-hfque-s0×1, with nothing"]),
        ["saved shelves: the Institute's, a robe among the staffs"] = (Kept, ["0 shelf of tower: 5 of 6, without armor-forged-robe-34-olsth-olraw-bblin-s0×1, with nothing"]),
        ["saved shelves: the Institute's, one spell twice"] = (Kept, ["0 shelf of spells: 11 of 12, without nothing, with nothing"]),
        ["saved shelves: the Institute's, a spell twenty levels early"] = (TooHigh, ["2 reads: Arcane Cataclysm 89 Gold · 60 Silver LevelTooLow"]),
        ["saved shelves: the Institute's, a creature's spell"] = (NotTaught, ["2 reads: Summon - Imp Retinue 0 Silver NotTaught"]),
        ["saved shelves: the Institute's, no Doctor's Orders"] = (Kept, ["0 goods: kept, 6 staffs and wands, 6 clothing, 12 spells"]),
        ["saved shelves: the Institute's, a staff among the clothes"] = (Kept, ["0 shelf of clothing: 6 of 7, without weapon-forged-staff-34-eleme2-ctbir-elcyn×1, with nothing"]),
        ["saved shelves: the Institute's, a seventh robe for Doctor's Orders"] = (Kept, ["0 shelf of clothing: 6 of 7, without armor-forged-robe-34-olsth-olraw-bblin-s0×1, with nothing"]),
        ["saved shelves: the Institute's, two of one robe"] = (Kept, ["0 goods: kept, 6 staffs and wands, 7 clothing, 12 spells"]),
        ["spells learned, how they read, the Institute"] = (TooHigh,
        [
            "2 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow", "4 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow", "7 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow",
        ]),
        ["exactly enough for a spell, the Institute"] = (TooHigh, ["2 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow", "4 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow"]),
        ["a silver short of a spell, the Institute"] = (TooHigh, ["2 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow"]),
        ["spells cost a Scholar less"] = (WholeSilver,
        [
            "2 reads: Fire Bolt 4 Gold · 55 Silver Learn / Lesser Heal 4 Gold · 90 Silver Learn / Mana Fracture 10 Gold · 15 Silver Learn / Arcane Barrage 38 Gold · 50 Silver Learn",
            "4 said: Lesser Heal learned for 4 Gold · 90 Silver.", "4 purse: 10 95 19", "5 said: Mana Fracture learned for 10 Gold · 15 Silver.", "5 purse: 95 84 19",
        ]),
        ["W 8: two prices side by side for a Scholar"] = (WholeSilver,
        [
            "2 reads: Fire Bolt 3 Gold · 64 Silver Learn / Lesser Heal 3 Gold · 92 Silver Learn / Mana Fracture 8 Gold · 12 Silver Learn / Arcane Barrage 30 Gold · 80 Silver Learn / "
                + "Control Weather 1 Platinum · 79 Gold · 20 Silver LevelTooLow", "4 said: Lesser Heal learned for 3 Gold · 92 Silver.", "4 purse: 8 96 19",
        ]),
        ["unlearned and learned again at the full price"] = (WrittenAnew, ["4 reads: Fire Bolt 6 Gold · 50 Silver Learn"]),
        ["a spell nobody knows any more, gone at the next start"] = (ModGone + "; " + OwnLevel + "; " + Kept,
        [
            "2 offered: no Burning Horizon · 90 Gold · 40 Silver", "3 spells: nothing fire-bolt-fire-damage", "3 companion's spells: nothing lesser-heal-holy-support",
            "5 goods: kept, 6 staffs and wands, 12 spells",
        ]),
        ["a spell nobody knows any more, unlearned"] = (ModGone, ["0 asked: nothing", "0 said: nothing", "0 spells: nothing fire-bolt-fire-damage"]),
        ["W 10: robes and clothing don't say when they are made anew"] = (TooHigh, ["3 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow"]),
        ["Doctor's Orders at the level it was made at, not the buyer's"] = (BuyersLevel,
        [
            "3 pack: armor-masterwork-doctors-orders-60-immyt-elwma-ctiro-s0", "9 pack: armor-masterwork-doctors-orders-60-immyt-elwma-ctiro-s0 armor-masterwork-doctors-orders-60-immyt-elvoi-ctmyt-s2",
        ]),
        ["W 4: bought at the Institute, sold for more, Treasure Seeker base"] = (CheapestPrice,
        [
            "9 said: Sold 1 item for 6 Gold · 80 Silver.", "9 purse: 54 25 19", "13 said: Sold 1 item for 74 Gold · 46 Silver.", "13 purse: 0 0 20",
        ]),
        ["W 4: bought at the Institute, sold for more, Treasure Seeker level 1"] = (CheapestPrice, ["9 said: Sold 1 item for 4 Gold · 60 Silver.", "9 purse: 34 23 19", "13 purse: 71 73 19"]),
        ["W 4: bought at the Institute, sold for more, Treasure Seeker level 100"] = (CheapestPrice,
        [
            "9 said: Sold 1 item for 6 Gold · 80 Silver.", "9 purse: 54 25 19", "13 said: Sold 1 item for 74 Gold · 46 Silver.", "13 purse: 0 0 20",
        ]),
        ["gone with the window open"] = (AnotherTower, ["5 said: nothing", "5 purse: 0 0 20", "5 spells: nothing"]),
        ["shut while an encounter waits, the Institute"] = (TooHigh, ["18 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow"]),
        ["shut while a battle is fought, the Institute"] = (TooHigh, ["18 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow"]),
        ["shut while on a journey, the Institute"] = (TooHigh, ["18 reads: Control Weather 2 Platinum · 56 Gold LevelTooLow"]),
        ["W 19: a companion learns far above its level, and nothing is said"] = (OwnLevel,
        [
            "0 offered: no Arcane Lance · 31 Gold / no Flame Spiral · 33 Gold · 80 Silver / no Arcane Barrage · 55 Gold / no Pressure Wave · 61 Gold · 40 Silver / no Absolute Zero · 60 Gold / "
                + "no Dragonbreath - Rimefang · 35 Gold / no Burning Horizon · 90 Gold · 40 Silver", "1 purse: 0 0 20", "1 companion's spells: lesser-heal-holy-support",
            "2 offered: no Arcane Lance · 31 Gold / no Flame Spiral · 33 Gold · 80 Silver / no Pressure Wave · 61 Gold · 40 Silver / no Absolute Zero · 60 Gold / no Dragonbreath - Rimefang · 35 Gold / "
                + "no Burning Horizon · 90 Gold · 40 Silver",
        ]),
        ["a companion's spell, exactly enough and a silver short"] = (OwnLevel,
        [
            "3 offered: no Arcane Lance · 31 Gold / no Flame Spiral · 33 Gold · 80 Silver / no Arcane Barrage · 55 Gold / no Pressure Wave · 61 Gold · 40 Silver / no Absolute Zero · 60 Gold / "
                + "no Dragonbreath - Rimefang · 35 Gold / no Burning Horizon · 90 Gold · 40 Silver",
        ]),
        ["a companion's spell, unlearned"] = (CompanionsWords + "; " + OwnLevel,
        [
            "0 asked: Unlearn Lesser Heal? You will need to learn or purchase it again.", "1 asked: Unlearn Lesser Heal? You will need to learn or purchase it again.", "1 said: Lesser Heal unlearned",
            "2 offered: no Arcane Lance · 31 Gold / no Flame Spiral · 33 Gold · 80 Silver / no Arcane Barrage · 55 Gold / no Pressure Wave · 61 Gold · 40 Silver / no Absolute Zero · 60 Gold / "
                + "no Dragonbreath - Rimefang · 35 Gold / no Burning Horizon · 90 Gold · 40 Silver",
        ]),
        ["in the Dev Mode a companion is taught every spell for nothing, a creature's too"] = (DevMode, ["0 companion's spells: lesser-heal-holy-support"]),
        ["a companion pays by its own classes, a Wizard teaches"] = (OwnLevel + "; " + WholeSilver,
        [
            "0 offered: no Burning Horizon · 90 Gold · 40 Silver",
            "5 reads: Lesser Heal 3 Gold · 15 Silver Learn / Soothing Rain 6 Gold · 75 Silver Learn / Arcane Lance 13 Gold · 95 Silver Learn / Flame Spiral 15 Gold · 21 Silver Learn / "
                + "Arcane Barrage 24 Gold · 75 Silver Learn / Pressure Wave 27 Gold · 63 Silver Learn / Absolute Zero 27 Gold Learn / Dragonbreath - Rimefang 15 Gold · 75 Silver Learn / Burning Horizon 40 Gold · 68 Silver Learn",
        ]),
        ["random visit 6"] = (WholeSilver,
        [
            "5 said: Aether Severance learned for 65 Gold · 52 Silver.", "5 purse: 51 41 2", "6 purse: 15 38 2",
            "8 reads: Frozen Sanctuary 31 Gold · 92 Silver Known / Aether Severance 65 Gold · 52 Silver Known / Cyclone Guard 31 Gold · 92 Silver Learn",
        ]),
        ["random visit 26"] = (WholeSilver,
        [
            "18 said: Dragonbreath - Dawnfire learned for 14 Gold · 40 Silver.", "18 purse: 31 37 17", "19 purse: 31 41 14", "21 reads: Dragonbreath - Dawnfire 14 Gold · 40 Silver Known",
        ]),
        ["random visit 35"] = (WholeSilver, ["7 reads: Arcane Reversal 64 Gold · 40 Silver Learn"]),
    };

    // Every action played, and why what was refused was, though the old window had no button for most of it.
    const string Counted = "buy: NotThere 3, buy: SoldOut 32, buy: TooFewCoins 14, buy: done 133, buy: from another list 5, buy: the place is shut 9, goods made, a Tower 26, goods made, the Institute 39, "
        + "learn: AlreadyKnown 40, learn: LevelTooLow 3, learn: NotTaught 8, learn: TooFewCoins 13, learn: done 175, learn: nothing there 3, learn: the place is shut 8, look at a companion 7, "
        + "look at casters 32, look at clothing 13, look at spells 83, sell: done 7, teach: AlreadyKnown 1, teach: LevelTooLow 2, teach: NotTaught 3, teach: TooFewCoins 1, teach: done 6, "
        + "teach: the place is shut 5, unlearn: NotKnown 2, unlearn: declined 13, unlearn: done 41";

    [Fact]
    public void BothPlacesSellAndTeachAsTheOldOnesDid()
    {
        var cases = OldGameReference.Load("magic-tower").Cases.Where(one => one.Input.TryGetProperty("actions", out _)).ToList();
        Assert.Equal(193, cases.Count);
        var wrong = new List<string>();
        var counts = new Dictionary<string, int>();
        foreach (var (input, output) in cases)
        {
            var name = Text(input, "name")!;
            var visit = new Visit(input, counts);
            var told = new List<(string Port, string Text)>();
            var going = new Dictionary<string, string>();
            void Tell(int at, IEnumerable<(string What, string Theirs, string Ours)> found)
            {
                foreach (var (what, theirs, ours) in found)
                {
                    var port = theirs == ours ? "" : OfThePort(theirs, ours);
                    // What somebody has goes on differing: told where it begins, changes or ends.
                    if (port != (what is "purse" or "pack" or "spells" or "companion's spells" ? going.GetValueOrDefault(what, "") : ""))
                        told.Add(($"{at} {what}: {(port.Length > 0 ? port : "as the old again")}", $"{name}, {at} {what}: {theirs}\n    port {ours}"));
                    going[what] = port;
                }
            }
            foreach (var (action, step, at) in input.GetProperty("actions").EnumerateArray().Zip(output.GetProperty("steps").EnumerateArray(), Enumerable.Range(0, 100)))
                Tell(at, visit.Play(action, step));
            var (why, expected) = OnPurpose.GetValueOrDefault(name, ("", []));
            if (!told.Select(one => one.Port).SequenceEqual(expected))
                wrong.AddRange([$"--- {name}: {why}", .. told.Select(one => $"\"{one.Port}\","), "expected", .. expected, .. told.Select(one => one.Text)]);
        }
        var counted = string.Join(", ", counts.OrderBy(one => one.Key, StringComparer.Ordinal).Select(one => $"{one.Key} {one.Value}"));
        Assert.True(wrong.Count == 0, $"{wrong.Count} lines\n" + string.Join("\n", wrong) + "\n" + counted);
        Assert.True(OnPurpose.Keys.All(name => cases.Any(one => Text(one.Input, "name") == name)));
        Assert.True(counted == Counted, counted);
    }

    // Between the lines of what a visit reads, and between shelves.
    const string Line = "\n    ";

    // The port's words where they differ: of lists the lines that do, or, where the old game has more or fewer, which are gone and which new.
    static string OfThePort(string theirs, string ours)
    {
        var (old, port) = (theirs.Split(Line), ours.Split(Line));
        return string.Join(" / ", old.Length == port.Length ? port.Where((part, at) => part != old[at]).Select(part => part.Length > 0 ? part : "nothing")
            : old.Except(port).Select(part => "no " + part).Concat(port.Except(old).Select(part => "also " + part)));
    }

    /// <summary>A visit played on the port's rules by what the window will do: which place and which list is open.</summary>
    sealed class Visit
    {
        static ItemRules Items => ItemRulesTests.Rules;
        static readonly TradeRules Trade = new(Items);

        readonly Dictionary<string, int> _counts;
        readonly List<Dictionary<string, int>> _classes;
        ActorSheet _hero;
        readonly List<ActorSheet> _companions;
        TownState _state = new();
        string? _settlement;
        double _minutes;
        // What is open: a magic place, a shop that buys, or nothing.
        MagicPlace? _place;
        ShopKind? _shop;
        string? _openedIn;
        string _menu = "";
        // A battle, an encounter or a journey: the caller's to know (MagicShops' summary).
        string _busy = "";

        // What the old game's people and shelves are now; none: nothing told yet.
        string _oldPurse, _oldPack;
        readonly List<string> _oldSpells;
        readonly Dictionary<string, List<ShopEntry>?> _oldShelves = [];

        public Visit(JsonElement input, Dictionary<string, int> counts)
        {
            _counts = counts;
            var hero = input.GetProperty("hero");
            var mates = input.TryGetProperty("companions", out var list) ? list.EnumerateArray().ToList() : [];
            (_hero, _companions, _classes) = (Sheet(hero), [.. mates.Select(Sheet)], [ClassesOf(hero), .. mates.Select(ClassesOf)]);
            _settlement = input.GetProperty("place")[1].GetString();
            _minutes = input.TryGetProperty("minutes", out var minutes) ? minutes.GetDouble() : 600;
            (_oldPurse, _oldPack, _oldSpells) = (Coins(_hero.Purse), Pack(_hero), [.. _companions.Prepend(_hero).Select(Known)]);
            if (!input.TryGetProperty("stock", out var stock))
                return;
            Follow(input, sold: false);
            Adopt(name => stock.TryGetProperty(name, out var shelf) ? Entries(shelf) : []);
            // As a save is opened.
            _state = _state.Corrected(Items);
        }

        static List<ShopEntry> Entries(JsonElement shelf) =>
            [.. shelf.EnumerateArray().Select(entry => entry.ValueKind == JsonValueKind.Array ? new ShopEntry { Item = entry[0].GetString()!, Quantity = entry[1].GetInt32() } : new() { Item = entry.GetString()!, Quantity = 1 })];

        static ActorSheet Sheet(JsonElement person)
        {
            var worn = new ActorEquipment();
            if (person.TryGetProperty("equipment", out var slots))
                foreach (var slot in EquipmentSlots.All)
                    worn = worn.With(slot, Text(slots, EquipmentSlots.Key(slot)));
            return new()
            {
                Level = person.GetProperty("level").GetInt32(), Purse = person.TryGetProperty("purse", out var purse) ? PurseOf(purse) : new(),
                Gear = new() { Items = Texts(person, "items"), Equipment = worn }, Spells = person.TryGetProperty("spells", out _) ? [.. Texts(person, "spells").Select(id => new KnownSpell { Id = id })] : null,
            };
        }

        static Purse PurseOf(JsonElement coins)
        {
            var of = coins.EnumerateArray().Select(one => one.GetInt32()).ToList();
            return new() { Silver = of.ElementAtOrDefault(0), Gold = of.ElementAtOrDefault(1), Platinum = of.ElementAtOrDefault(2) };
        }

        static string Coins(Purse purse) => $"{purse.Silver} {purse.Gold} {purse.Platinum}";
        static string Known(ActorSheet sheet) => string.Join(' ', sheet.SpellsOrEmpty.Select(spell => spell.Id));
        static string Pack(ActorSheet sheet) => string.Join(' ', sheet.GearOrEmpty.Items);

        void Count(string what) => _counts[what] = _counts.GetValueOrDefault(what) + 1;

        // ---------- The goods ----------

        bool AtInstitute => _settlement == "institute-of-magic";
        bool AtTower => _settlement is not null && !AtInstitute && OldTowns.Settlements[_settlement].CastleCity;
        // Who goes away leaves the window (it shuts), and nothing is sold while something else is on.
        bool Open => _place is not null && _busy.Length == 0 && _openedIn == _settlement;

        // What a step tells of the old shelves: a whole one or none, which the look at them made, or then what was sold: a few goods' new counts.
        void Follow(JsonElement step, bool sold)
        {
            if (!step.TryGetProperty("stock", out var stock))
                return;
            foreach (var (name, shelf) in stock.EnumerateObject().Where(shelf => shelf.Value.ValueKind == JsonValueKind.Object == sold).Select(shelf => (shelf.Name, shelf.Value)))
                _oldShelves[name] = shelf.ValueKind switch
                {
                    JsonValueKind.Null => null,
                    // Of two of one kind the first.
                    JsonValueKind.Object => [.. _oldShelves[name]!.Select((entry, at) => shelf.TryGetProperty(entry.Item, out var count) && at == _oldShelves[name]!.FindIndex(one => one.Item == entry.Item) ? entry with { Quantity = count.GetInt32() } : entry)],
                    _ => Entries(shelf),
                };
        }

        // Goods as the old game has them, made in the window of now.
        void Adopt(Func<string, IReadOnlyList<ShopEntry>> shelf)
        {
            var window = StockRules.Window(_minutes, 360);
            IReadOnlyList<string> spells = [.. shelf("spells").Select(entry => entry.Item)];
            _state = AtInstitute ? _state with { Institute = new() { Window = window, Casters = shelf("tower"), Clothing = shelf("clothing"), Spells = spells } }
                : _state with
                {
                    Stocks = _state.Stocks.With(_settlement!, (_state.Stocks.Settlements.GetValueOrDefault(_settlement!) ?? new() { Blacksmith = shelf("blacksmith"), Tailor = shelf("tailor"), General = shelf("general") })
                        with { Window = window, Tower = shelf("tower"), Spells = spells }),
                };
        }

        // The shelves are looked at: goods are made if it is time, with no more draws than the old game took. The old game made them at other times too, and then
        // the visit goes on with its own.
        IEnumerable<(string What, string Theirs, string Ours)> Look(JsonElement step)
        {
            var drawn = step.TryGetProperty("draws", out var steps) ? steps.EnumerateArray().SelectMany(one => one[1].EnumerateArray()).Select(draw => draw.GetDouble()).ToList() : [];
            var draws = Draws.Of(drawn);
            _state = AtInstitute ? _state with { Institute = OldTowns.OldShops.StockUpInstitute(_state.Institute, _hero.Level, _minutes, draws.Next) }
                : _state with { Stocks = OldTowns.OldShops.StockUp(_state.Stocks, OldTowns.Settlements[_settlement!], _hero.Level, _minutes, draws.Next) };
            if (draws.Taken.Count > 0)
                Count(AtInstitute ? "goods made, the Institute" : "goods made, a Tower");
            var kept = drawn.Count > 0 && draws.Taken.Count == 0;
            if (kept)
                yield return ("goods", "made anew", "kept, " + string.Join(", ", Shelves.Select(shelf => $"{shelf.Goods.Count} {(shelf.Name == "tower" ? "staffs and wands" : shelf.Name)}")));
            else
            {
                yield return ("draws", $"{drawn.Count}", $"{draws.Taken.Count}");
                foreach (var difference in OnShelves())
                    yield return difference;
            }
            if (kept || OnShelves().Any(shelf => shelf.Theirs != shelf.Ours))
                Adopt(name => _oldShelves.GetValueOrDefault(name) ?? []);
        }

        // The port's shelves where the hero is, as the old game calls them.
        IEnumerable<(string Name, IReadOnlyList<ShopEntry> Goods)> Shelves
        {
            get
            {
                static IReadOnlyList<ShopEntry> Taught(IEnumerable<string> spells) => [.. spells.Select(id => new ShopEntry { Item = id, Quantity = 1 })];
                if (AtInstitute)
                    return [("tower", _state.Institute!.Casters), ("clothing", _state.Institute.Clothing), ("spells", Taught(_state.Institute.Spells))];
                var tower = _state.Stocks.Settlements[_settlement!];
                return [("tower", tower.Tower), ("spells", Taught(tower.Spells))];
            }
        }

        // Each shelf the old game has: what the port has less, or more.
        IEnumerable<(string What, string Theirs, string Ours)> OnShelves()
        {
            static string Listed(IEnumerable<ShopEntry> shelf) => string.Join(' ', shelf.Select(entry => $"{entry.Item}×{entry.Quantity}").DefaultIfEmpty("nothing"));
            foreach (var (name, ours) in Shelves)
                if (_oldShelves.GetValueOrDefault(name) is { } theirs)
                    yield return ("shelf of " + name, Listed(theirs), ours.SequenceEqual(theirs) ? Listed(theirs) : $"{ours.Count} of {theirs.Count}, without {Listed(theirs.Except(ours))}, with {Listed(ours.Except(theirs))}");
        }

        // ---------- The clicks ----------

        MagicShops Shop => new(Items, Spells, AtInstitute ? MagicPlace.Institute : MagicPlace.Tower, _settlement ?? "");
        TradeBonuses Bonuses => Trade.BonusesOf([_hero]);
        Learner Who(int member) => new(_hero, member == 0 ? null : _companions[member - 1]);

        double Discount(string id, int member = 0)
        {
            List<Member> party = [.. _companions.Prepend(_hero).Zip(_classes, (sheet, classes) => new Member(classes, [.. sheet.SpellsOrEmpty.Select(spell => spell.Id)]))];
            return Spells.Spells.ContainsKey(id) ? DiscountOf(id, party[member], party) : 0;
        }

        // Whoever is refused has what they had, to the very record.
        void Take(SpellLesson lesson, int member)
        {
            if (lesson.Refusal is not null)
                Assert.True(ReferenceEquals(lesson.Who.Hero, _hero) && (member == 0 || ReferenceEquals(lesson.Who.Companion, _companions[member - 1])));
            _hero = lesson.Who.Hero;
            if (member > 0)
                _companions[member - 1] = lesson.Who.Companion!;
        }

        // The status line. The old window had no button for most that is refused, and a click without one said nothing: such a refusal is counted by its reason.
        string Said(string kind, string message, string? refusal)
        {
            Count($"{kind}: {refusal ?? "done"}");
            return refusal is null ? message : refusal == nameof(PurchaseRefusal.TooFewCoins) ? message + " (refused)" : "";
        }

        public IEnumerable<(string What, string Theirs, string Ours)> Play(JsonElement action, JsonElement step)
        {
            var kind = Text(action, "do")!;
            var id = Text(action, "id") ?? Text(step, "id");
            var member = Text(action, "owner") == "companion-1" || Text(action, "at") == "companion-1" ? 1 : 0;
            var theirsSaid = Text(step, "said") + (step.TryGetProperty("refused", out _) ? " (refused)" : "");
            var (said, asked) = ("", "");
            List<(string, string, string)> found = [];

            Follow(step, sold: false);
            if (step.TryGetProperty("minutes", out var minutes))
                _minutes = minutes.GetDouble();
            if (step.TryGetProperty("purse", out var purse) && purse.ValueKind == JsonValueKind.Array)
                _oldPurse = Coins(PurseOf(purse));
            if (step.TryGetProperty("pack", out _))
                _oldPack = string.Join(' ', Texts(step, "pack"));
            if (step.TryGetProperty("spells", out _))
                _oldSpells[0] = string.Join(' ', Texts(step, "spells"));
            if (step.TryGetProperty("companions", out var mates))
                _oldSpells[1] = string.Join(' ', Texts(mates.GetProperty("companion-1"), "spells"));
            if (kind == "open")
            {
                var shop = Text(action, "shop");
                _openedIn = _settlement;
                (_place, _shop, _menu) = (_busy.Length == 0 && (shop == "tower" && AtTower || shop == "institute" && AtInstitute) ? AtInstitute ? MagicPlace.Institute : MagicPlace.Tower : null,
                    shop == "blacksmith" ? ShopKind.Blacksmith : shop == "tailor" ? ShopKind.Tailor : null, "casters");
            }
            // An open window has the goods of now; whoever looks at a companion sees what the Tower teaches.
            if (Open || member == 1 && kind is "look" or "teach" && AtTower)
                found.AddRange(Look(step));

            switch (kind)
            {
                case "open" or "wait" or "point" or "hurt":
                    // What the panel says is the window's.
                    break;
                case "look" when member == 1:
                    found.Add(("offered", string.Join(Line, step.GetProperty("offered").EnumerateArray().Select(row => row[1].GetString())), AtTower ? Offered() : ""));
                    break;
                case "look" when step.TryGetProperty("rows", out var rows) && _place is not null && _menu is "casters" or "clothing" or "spells":
                    found.Add(("reads", string.Join(Line, rows.EnumerateArray().Select(row => $"{Text(row, "name")} {Text(row, "price")} {row.GetProperty("buttons")[0].GetString()}")), Reading()));
                    break;
                case "look" or "use-spell":
                    // The map, the spell book and Use (C2, C8, B4), the circle (OldRuneTests) and the anvil.
                    (said, asked) = (theirsSaid, Text(step, "asked") ?? "");
                    break;
                case "lay" or "part" or "lift" or "reforge" or "spend":
                    // The anvil is the same as every shop's (GM6 step A5, town-reforge): what it leaves is taken over.
                    said = theirsSaid;
                    if (step.TryGetProperty("purse", out purse))
                        _hero = _hero with { Purse = PurseOf(purse) };
                    if (step.TryGetProperty("pack", out _))
                        _hero = _hero with { Gear = _hero.GearOrEmpty with { Items = Texts(step, "pack") } };
                    break;
                case "close":
                    (_place, _shop) = (null, null);
                    break;
                case "menu":
                    // The Tower has no clothing and no anvil, the Institute no runes.
                    var menu = Text(action, "to")!;
                    if (menu is not "clothing" and not "reforge" || _place != MagicPlace.Tower)
                        _menu = menu;
                    break;
                case "go":
                    _settlement = Text(action, "settlement");
                    break;
                case "busy":
                    _busy = Text(action, "by") ?? "";
                    break;
                case "level":
                    _hero = _hero with { Level = action.GetProperty("to").GetInt32() };
                    break;
                case "load":
                    (_state, _hero) = (_state.Corrected(Items), SheetCorrection.Correct(_hero, spells: Spells));
                    break;
                case "buy" when id is not null && Open:
                    // Clothing is bought in its own list, a staff not there.
                    var goods = Shop.Goods(_state, _hero);
                    if ((_menu == "clothing" ? goods.Casters : goods.Clothing).Any(entry => entry.Item == id))
                    {
                        Count("buy: from another list");
                        break;
                    }
                    var bought = Shop.Buy(id, _hero, _state, Bonuses);
                    Assert.Equal(bought.Refusal is not null, ReferenceEquals(bought.Hero, _hero) && ReferenceEquals(bought.State, _state));
                    (_hero, _state) = (bought.Hero, bought.State);
                    said = Said(kind, bought.Message, bought.Refusal?.ToString());
                    break;
                case "learn" when id is not null && Open:
                    var lesson = Shop.Learn(id, Who(0), _state, Discount(id));
                    Take(lesson, 0);
                    said = Said(kind, lesson.Message, lesson.Refusal?.ToString());
                    break;
                case "teach" when AtTower && id!.Length > 0 && _busy != "battle":
                    // What is said of it is the companions' sheet's (W 19, GM11).
                    lesson = Shop.Learn(id, Who(1), _state, Discount(id, 1));
                    Take(lesson, 1);
                    Said(kind, "", lesson.Refusal?.ToString());
                    said = theirsSaid;
                    break;
                case "unlearn" when id is not null:
                    var learning = new SpellLearning(Spells);
                    asked = learning.QuestionBeforeUnlearning(id, Who(member)) ?? "";
                    if (action.TryGetProperty("no", out _))
                    {
                        Count("unlearn: declined");
                        break;
                    }
                    lesson = learning.Unlearn(id, Who(member));
                    Take(lesson, member);
                    said = Said(kind, lesson.Message, lesson.Refusal?.ToString());
                    break;
                case "sell" when _shop is { } shop:
                    var sale = Trade.Sell(shop, _hero, [new() { Item = id!, Quantity = 1 }], Bonuses);
                    (_hero, said) = (sale.Hero, Said(kind, sale.Message, sale.Count == 0 ? "nothing" : null));
                    break;
                case "buy" or "learn" or "teach" or "unlearn":
                    Count($"{kind}: {(id is null ? "nothing there" : "the place is shut")}");
                    said = kind == "teach" ? theirsSaid : "";
                    break;
                default:
                    throw new InvalidOperationException("no action " + kind);
            }
            Follow(step, sold: true);
            if (Open)
                found.AddRange(OnShelves().Where(shelf => shelf.Theirs != shelf.Ours));
            return [.. found, ("asked", Text(step, "asked") ?? "", asked), ("said", theirsSaid, said), ("purse", _oldPurse, Coins(_hero.Purse)), ("pack", _oldPack, Pack(_hero)),
                ("spells", _oldSpells[0], Known(_hero)), .. _companions.Take(1).Select(one => ("companion's spells", _oldSpells[1], Known(one)))];
        }

        // What the open list has: each good's name, price and button.
        string Reading()
        {
            Count($"look at {_menu}");
            var goods = Shop.Goods(_state, _hero);
            string Piece(ShopEntry entry)
            {
                var (item, price) = (Items.Get(entry.Item)!, Shop.PriceOf(Items.Get(entry.Item)!, Bonuses));
                return $"{item.Name} {ShopRules.FormatPrice(price)} {(entry.Quantity == 0 ? "Sold out" : ShopRules.WalletValue(_hero.Purse) < price ? "Cannot afford" : "Buy")}";
            }
            string Lesson(string id) => $"{Spells.Spells[id].Name} {ShopRules.FormatPrice(Shop.PriceOf(Spells.Spells[id], Discount(id)))} " + Shop.WhyNotLearn(id, Who(0), _state, Discount(id))?.Refusal switch
            {
                null => "Learn", LearningRefusal.AlreadyKnown => "Known", LearningRefusal.TooFewCoins => "Cannot afford", var refusal => refusal.ToString(),
            };
            return string.Join(Line, _menu == "spells" ? goods.Spells.Select(Lesson) : (_menu == "casters" ? goods.Casters : goods.Clothing).Select(Piece));
        }

        // What a companion can learn at the Tower, coins or no coins.
        string Offered()
        {
            Count("look at a companion");
            return string.Join(Line, Shop.Goods(_state, _hero).Spells.Where(id => Shop.WhyNotLearn(id, Who(1), _state, Discount(id, 1))?.Refusal is null or LearningRefusal.TooFewCoins)
                .Select(id => $"{Spells.Spells[id].Name} · {ShopRules.FormatPrice(Shop.PriceOf(Spells.Spells[id], Discount(id, 1)))}"));
        }
    }
}
