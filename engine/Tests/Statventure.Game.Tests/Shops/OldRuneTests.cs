using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// The runecarvers (<see cref="RuneTrade"/>, GM7 step A18) beside the old Magic Tower's and Institute's on their 139 visits
/// (Reference/old-game/magic-runes.json; the form in Tools/OldGameOracle/shared/town/tower.cjs): the same clicks, and after each the
/// purse, the pack, the favourites, what is worn, how much was sold, the questions, the status line, and where a visit looks, what the
/// lists hold and what everything costs. A piece or a rune the old window didn't offer must not be offered here either.
/// </summary>
public class OldRuneTests
{
    // Why, and what the old game did.
    const string OneHand = "W 3, GM6-10, GM6-19: of two equal pieces in both hands only the chosen one changes, for the one price paid; both did";
    const string OnePrice = "W 7: the Institute's list has the Institute's price; it had the Tower's";
    const string InUse = "W 12: a placed rune counts as used and isn't sold under the circle; it was, and the runes no longer fitted";
    const string StarGone = "T 12, W 11: a favourite rune's star went with its last copy, so the next one of its kind has none; it had the old one's";
    const string OneRune = "W 26: one rune is called one; it was called these runes";
    const string WholeSilver = "GM6-31: 15 % more than 60 Gold are 69; they were a Silver less, by a double's rounding";

    /// <summary>
    /// What the port does otherwise on purpose: the visit, why, and each thing that differs, with its action's place in the visit and what
    /// the port says there (<see cref="OfThePort"/>), so that another difference is no more right than the old answer.
    /// </summary>
    static readonly Dictionary<string, (string Why, string[] Port)> OnPurpose = new()
    {
        ["the circle, step by step, at the Institute"] = (OnePrice,
            ["9 reads: rune-cinder Rune of Cinder ×1 Fit 24 Gold / rune-day Rune of Day ×1 Fit 36 Gold / rune-heft Rune of Heft ×2 Fit 24 Gold"]),
        ["W 7: two prices for one fitting at the Institute"] = (OnePrice, ["4 reads: rune-day Rune of Day ×1 Fit 36 Gold"]),
        ["W 12: a placed rune sold under the circle"] = (InUse,
        [
            "6 reads: Sell all non-favorites (off)", "7 said: Those runes cannot be sold. (refused)", "7 purse: 0 0 20",
            "7 pack: weapon-forged-longsword-85-hfhel-ablum-hfman-s3 rune-heft rune-cinder", "7 sold: 0",
            "10 said: 2 runes fitted for 60 Gold. It is now the Igniting Empowered Hellstone Longsword.", "10 purse: 0 40 19",
            "10 pack: weapon-forged-longsword-85-hfhel-ablum-hfman-s3cinhef", "11 nothing: True", "12 reads: nothing / nothing", "13 said: nothing",
            "13 nothing: True",
        ]),
        ["W 3: one rune, a copy in each hand"] = (OneHand,
        [
            "4 worn: offHand=weapon-forged-longsword-85-hfhel-ablum-hfman-s3",
            "6 reads: weapon-forged-longsword-85-hfhel-ablum-hfman-s3 Empowered Hellstone Longsword  Equipped 0 of 3 rune slots filled",
            "9 worn: as the old again",
        ]),
        ["W 3: a rune out, a copy in each hand"] = (OneHand, ["3 worn: offHand=weapon-forged-longsword-85-hfhel-ablum-hfman-s3cin"]),
        ["W 11: the last of a favourite rune fitted, nothing asked, its star stays"] = (StarGone, ["10 favourites: nothing", "12 reads: Sell all non-favorites · 60 Gold"]),
        ["random circle 5"] = (StarGone, ["12 favourites: nothing", "22 favourites: as the old again"]),
        ["random circle 28"] = (StarGone,
        [
            "10 favourites: armor-forged-scale-armor-1-hmboi-bbraw-hfraw-s1 rune-heft",
            "16 favourites: rune-heft armor-forged-scale-armor-1-hmboi-bbraw-hfraw-s1wit",
        ]),
        ["runes with a Treasure Seeker, level 1"] = (WholeSilver,
        [
            "2 reads: rune-heft Rune of Heft ×1 69 Gold each / Sell all non-favorites · 2 Platinum · 76 Gold", "3 said: Sold 1 rune for 69 Gold.",
            "3 purse: 0 69 20", "4 purse: 0 76 22", "6 purse: 0 56 21",
        ]),
        ["a Salesman's runes with a Treasure Seeker"] = (WholeSilver,
        [
            "3 asked: Sell all 2 non-favorited runes for 2 Platinum · 48 Gold · 40 Silver? Favorites are kept.",
            "3 said: Sold 2 runes for 2 Platinum · 48 Gold · 40 Silver.", "3 purse: 20 31 23",
        ]),
        ["random circle 15"] = (OneHand,
        [
            "5 worn: offHand=weapon-forged-longsword-61-hfabo-hfvul-rtpin-s1", "7 worn: as the old again",
            "11 worn: offHand=weapon-forged-longsword-61-hfabo-hfvul-rtpin-s1", "16 worn: offHand=weapon-forged-longsword-61-hfabo-hfvul-rtpin-s1mus",
            "18 reads: weapon-forged-longsword-61-hfabo-hfvul-rtpin-s1mus Runed Piercing Ancient Boreum Longsword  Equipped 1 of 1 rune slots filled",
        ]),
        ["random circle 31"] = (OneHand, ["4 worn: offHand=weapon-forged-spear-72-dwdam-dwdws-dwoak-s1", "10 worn: as the old again"]),
        ["random circle 33"] = (OneHand, ["6 worn: offHand=weapon-masterwork-winged-hussar-33-rtexi-elbir-dwman-s2"]),
        ["random circle 39"] = (OneHand,
        [
            "10 worn: offHand=weapon-forged-axe-13-ablum-rtrei-hmpin-s3",
            "18 reads: weapon-forged-axe-13-ablum-rtrei-hmpin-s3 Empowered Lumium Axe  Equipped 0 of 3 rune slots filled",
        ]),
        ["random circle 41"] = (OneRune, ["7 said: Removing this rune costs 2 Platinum · 88 Gold. (refused)"]),
    };

    // Every action played, how many the old window had no button for, and how many were refused or declined.
    const string Counted = "a favourite in every shop's words 12, busy 12, buy-rune 68, buy-rune refused 18, choose 242, choose nothing 4, close 1, fit 200, fit nothing 68, fit refused 9, go 4, listed with a reason 18, look 117, look at fitting 96, "
        + "look at runes 5, look at sell 14, menu 179, menu nothing 2, one favourite asked about 7, one rune 44, open 141, place 280, place nothing 102, point 9, remove 83, remove declined 6, "
        + "remove nothing 32, remove refused 7, runes' stars gone 32, sell 74, sell nothing 1, sell refused 3, sell-all 32, sell-all declined 15, sell-rest 19, sell-rest declined 4, slot 43, "
        + "slot nothing 8, spend 5";

    [Fact]
    public void RunesAreBoughtSoldFittedAndTakenOutAsInTheOldTowers()
    {
        var cases = OldGameReference.Load("magic-runes").Cases.Where(one => one.Input.TryGetProperty("actions", out _)).ToList();
        Assert.Equal(139, cases.Count);
        var wrong = new List<string>();
        var counts = new Dictionary<string, int>();
        foreach (var (input, output) in cases)
        {
            var name = input.GetProperty("name").GetString()!;
            var visit = new Visit(input, counts);
            var told = new List<(string Port, string Text)>();
            var going = new Dictionary<string, string>();
            var at = 0;
            foreach (var (action, step) in input.GetProperty("actions").EnumerateArray().Zip(output.GetProperty("steps").EnumerateArray()))
            {
                foreach (var (what, theirs, ours) in visit.Play(action, step))
                {
                    var port = theirs == ours ? "" : OfThePort(what, theirs, ours);
                    // What somebody has goes on differing: told where it begins, changes or ends.
                    var before = what is "reads" or "said" or "nothing" or "asked" ? "" : going.GetValueOrDefault(what, "");
                    if (port != before)
                        told.Add(($"{at} {what}: {(port.Length > 0 ? port : "as the old again")}", $"{name}, {at} {what}: {theirs}\n    port {ours}"));
                    going[what] = port;
                }
                at++;
            }
            visit.CountStars();
            var (why, expected) = OnPurpose.GetValueOrDefault(name, ("", []));
            if (!told.Select(one => one.Port).SequenceEqual(expected))
                wrong.AddRange([$"--- {name}: {why}", .. told.Select(one => $"\"{one.Port}\","), "expected", .. expected, .. told.Select(one => one.Text)]);
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} lines\n" + string.Join("\n", wrong));
        Assert.True(OnPurpose.Keys.All(name => cases.Any(one => one.Input.GetProperty("name").GetString() == name)));
        var counted = string.Join(", ", counts.OrderBy(one => one.Key, StringComparer.Ordinal).Select(one => $"{one.Key} {one.Value}"));
        Assert.True(counted == Counted, counted);
    }

    // The port's words where they differ: of what a visit reads the lines that do, of what is worn the slots; all of it where the old game has
    // more lines or fewer.
    static string OfThePort(string what, string theirs, string ours)
    {
        string[] Parts(string text) => what switch { "reads" => text.Split(Line), "worn" => text.Split(' '), _ => [text] };
        var (old, port) = (Parts(theirs), Parts(ours));
        return string.Join(" / ", (old.Length == port.Length ? port.Where((part, at) => part != old[at]) : port).Select(part => part.Length > 0 ? part : "nothing"));
    }

    // Between those lines.
    const string Line = "\n    ";

    /// <summary>A visit played on the port's rules by what the window will do: what lies in the circle, the runes placed, the open list.</summary>
    sealed class Visit(JsonElement input, Dictionary<string, int> counts)
    {
        static ItemRules Items => ItemRulesTests.Rules;
        static readonly TradeRules Trade = new(Items);

        // The middle's list is open.
        const int PieceList = -1;

        ActorSheet _hero = Sheet(input.GetProperty("hero"));
        readonly ActorSheet _first = Sheet(input.GetProperty("hero"));
        readonly bool _salesman = input.GetProperty("hero").TryGetProperty("classes", out var classes) && classes.TryGetProperty("salesman", out _);
        readonly int _soldBefore = input.GetProperty("hero").TryGetProperty("sold", out var sold) ? sold.GetInt32() : 0;
        readonly Dictionary<string, JsonElement> _old = [];
        int _sold, _starsGone;
        MagicPlace _place;
        string? _menu;
        // A battle, an encounter, a journey, or another settlement: the caller's to know (RuneTrade's summary).
        bool _shut;
        RunePiece? _piece;
        string?[] _placed = [];
        int? _choosing;

        RuneTrade Runes => new(Items, _place);
        TradeBonuses Bonuses => Trade.BonusesOf([_hero], _salesman ? 20 : 0);
        List<string> Placed => [.. _placed.OfType<string>()];

        static ActorSheet Sheet(JsonElement person)
        {
            var worn = new ActorEquipment();
            if (person.TryGetProperty("equipment", out var slots))
                foreach (var slot in EquipmentSlots.All)
                    worn = worn.With(slot, Text(slots, EquipmentSlots.Key(slot)));
            return new()
            {
                Purse = person.TryGetProperty("purse", out var purse) ? PurseOf(purse) : new(),
                Gear = new() { Items = Texts(person, "items"), Favourites = Texts(person, "favourites"), Equipment = worn },
            };
        }

        static Purse PurseOf(JsonElement coins)
        {
            var of = coins.EnumerateArray().Select(one => one.GetInt32()).ToList();
            return new() { Silver = of.ElementAtOrDefault(0), Gold = of.ElementAtOrDefault(1), Platinum = of.ElementAtOrDefault(2) };
        }

        static string? Text(JsonElement of, string name) => of.TryGetProperty(name, out var text) ? text.GetString() : null;
        static string[] Texts(JsonElement of, string name) => of.TryGetProperty(name, out var list) ? [.. list.EnumerateArray().Select(one => one.GetString()!)] : [];

        /// <summary>Counts the runes' stars that went in this visit.</summary>
        public void CountStars() => counts["runes' stars gone"] = counts.GetValueOrDefault("runes' stars gone") + _starsGone;

        void Count(string what) => counts[what] = counts.GetValueOrDefault(what) + 1;

        // The runes the open slot's list lets be placed. Those that can't go in stand there with the reason (W 13), which the old list left
        // out without a word: they are no difference here but counted at each look, and held by RuneRulesTests and RuneTradeTests.
        IEnumerable<RuneChoice> Offered => Listed.Where(one => one.Reason.Length == 0);
        IEnumerable<RuneChoice> Listed => _piece is null ? [] : Runes.Choices(_hero, _piece.Id, Placed);

        public IEnumerable<(string What, string Theirs, string Ours)> Play(JsonElement action, JsonElement step)
        {
            var kind = Text(action, "do")!;
            Count(kind);
            var id = Text(action, "id") ?? Text(step, "id");
            // One of what is offered, of which there was nothing: nor may there be here.
            var none = action.TryGetProperty("pick", out _) && id is null;
            var (said, refused, asked, nothing) = ("", false, "", false);
            switch (kind)
            {
                case "look":
                    return step.TryGetProperty("list", out _) && _menu is not null ? [("reads", OldReading(step), Reading())] : [];
                case "point":
                    // What the panel says of a rune or a piece is the window's.
                    return [];
                case "open":
                    (_place, _menu) = (Text(action, "shop") == "tower" ? MagicPlace.Tower : MagicPlace.Institute, null);
                    Empty();
                    break;
                case "close":
                    _menu = null;
                    Empty();
                    break;
                case "go":
                    _shut = !_shut;
                    break;
                case "busy":
                    _shut = Text(action, "by") is not null;
                    break;
                case "menu":
                    var to = Text(action, "to")!;
                    nothing = to is "runes" or "sell" && Runes.ForSale.Count == 0;
                    if (!nothing)
                        _menu = to;
                    break;
                case "spend":
                    _hero = _hero with { Purse = PurseOf(step.GetProperty("purse")) };
                    break;
                case "choose":
                    _choosing = PieceList;
                    if (none)
                        nothing = Runes.Pieces(_hero).Count == 0;
                    else if (id is not null)
                        nothing = !Choose(id);
                    break;
                case "slot":
                    nothing = !Click(action.GetProperty("index").GetInt32());
                    break;
                case "place":
                    if (none)
                        nothing = !Offered.Any();
                    else if (action.TryGetProperty("slot", out var slot) && _choosing != slot.GetInt32() && !Click(slot.GetInt32())
                        || _choosing is not >= 0 || !Offered.Any(one => one.Id == "rune-" + id))
                        nothing = true;
                    else
                    {
                        (_placed[_choosing.Value], _choosing) = ("rune-" + id, null);
                        // The words are the window's (C6); that it could be placed is told by them.
                        said = Text(step, "said")!;
                    }
                    break;
                case "fit":
                    nothing = _piece is null || Placed.Count == 0;
                    if (nothing || _shut)
                        break;
                    var fitted = Runes.Fit(_hero, _piece!, Placed);
                    Assert.Equal(fitted.Success ? Placed.Count : 0, fitted.Runes);
                    Done(fitted);
                    if (fitted.Success)
                        Empty();
                    break;
                case "remove":
                    nothing = _piece is null || Runes.RemovalPrice(_piece.Id) == 0;
                    if (nothing || _shut)
                        break;
                    asked = Runes.QuestionBeforeTakingOut(_piece!.Id);
                    if (action.TryGetProperty("no", out _))
                        break;
                    var removed = Runes.TakeOut(_hero, _piece);
                    Done(removed);
                    if (removed.Success)
                        Lay(removed.Piece!);
                    break;
                case "buy-rune":
                    if (_shut)
                        break;
                    var bought = Runes.Buy("rune-" + id, _hero, Bonuses);
                    Unchanged(bought.Refusal is not null, bought.Hero);
                    // What isn't sold has no row and no button: a rune nobody knows, and every one at the Institute (W 9).
                    if (bought.Refusal != PurchaseRefusal.NotThere)
                        (said, refused) = (bought.Message, bought.Refusal is not null);
                    break;
                case "sell" or "sell-all" or "sell-rest":
                    nothing = none && Runes.Sellable(_hero, Placed).Count == 0;
                    if (_shut || none)
                    {
                        // The old window asked first and did nothing then.
                        asked = Text(step, "asked") ?? "";
                        break;
                    }
                    var scope = kind switch { "sell" => SaleScope.One, "sell-all" => SaleScope.Row, _ => SaleScope.Unstarred };
                    IReadOnlyList<ShopEntry> wanted = scope switch
                    {
                        SaleScope.One => [new() { Item = id!, Quantity = 1 }],
                        SaleScope.Row => [.. Runes.Sellable(_hero, Placed).Where(entry => entry.Item == id)],
                        _ => Runes.Unstarred(_hero, Placed),
                    };
                    // Without a row there is no such button, and the Institute has no such list.
                    if (wanted.Count == 0 || _place == MagicPlace.Institute)
                        break;
                    asked = Runes.QuestionBefore(_hero, wanted, scope, Bonuses) ?? "";
                    if (scope == SaleScope.One && asked.Length > 0)
                    {
                        // The old Tower sold one favourite unasked (GM6-27; the words are RuneTradeTests').
                        Assert.Contains(id!, _hero.GearOrEmpty.Favourites);
                        Count("one favourite asked about");
                        asked = "";
                    }
                    if (action.TryGetProperty("no", out _))
                        break;
                    var sale = Runes.Sell(_hero, wanted, Bonuses, Placed);
                    (said, refused) = (sale.Message, sale.Count == 0);
                    Unchanged(refused, sale.Hero);
                    _sold += sale.Count;
                    break;
                default:
                    throw new InvalidOperationException("no action " + kind);
            }
            if (nothing || refused || asked.Length > 0 && said.Length == 0)
                Count(kind + (nothing ? " nothing" : refused ? " refused" : " declined"));
            return [("asked", Favoured(OfOne(Text(step, "asked") ?? "")), asked), ("said", Told(OfOne(Text(step, "said") ?? ""), step.TryGetProperty("refused", out _)), Told(said, refused)),
                ("nothing", $"{step.TryGetProperty("nothing", out _)}", $"{nothing}"), .. Differences(step)];

            void Done(RuneWork work)
            {
                (said, refused) = (work.Message, !work.Success);
                Unchanged(refused, work.Hero);
            }
        }

        // Whoever is refused has what they had, to the very record.
        void Unchanged(bool refused, ActorSheet after)
        {
            Assert.Equal(refused, ReferenceEquals(_hero, after));
            _hero = after;
        }

        // The old words where they are of one rune, as the port has them (W 26). (One rune's removal refused is RuneTradeTests'.)
        string OfOne(string old)
        {
            var one = old.Replace("Remove all 1 runes from", "Remove 1 rune from", StringComparison.Ordinal).Replace("Sell all 1 non-favorited runes", "Sell 1 non-favorited rune", StringComparison.Ordinal)
                .Replace("Sell all 1 copies of ", "Sell ", StringComparison.Ordinal);
            if (one.StartsWith("Remove 1 rune", StringComparison.Ordinal))
                one = one.Replace("The runes return", "The rune returns", StringComparison.Ordinal);
            if (one != old)
                Count("one rune");
            return one;
        }

        // A favourite's question starts with every shop's words (GM7-26); the Tower had its own.
        string Favoured(string old)
        {
            const string Towers = "This rune is favorited. ";
            if (!old.StartsWith(Towers, StringComparison.Ordinal))
                return old;
            Count("a favourite in every shop's words");
            return "This item is favorited. " + old[Towers.Length..];
        }

        static string Told(string said, bool refused) => refused ? said + " (refused)" : said;

        void Empty() => (_piece, _placed, _choosing) = (null, [], null);

        void Lay(RunePiece piece)
        {
            var spec = Items.Get(piece.Id)!.ForgedSpec!;
            (_piece, _placed, _choosing) = (piece, new string?[spec.Slots - spec.Runes.Count], null);
        }

        bool Choose(string id)
        {
            // The old game changed the spare one where there was one.
            if (Runes.Pieces(_hero).Where(one => one.Id == id).OrderBy(one => one.Slot is not null).FirstOrDefault() is not { } piece)
                return false;
            Lay(piece);
            return true;
        }

        // A slot that isn't fitted: a placed rune is taken back, an empty one opens its list.
        bool Click(int index)
        {
            if (index >= _placed.Length)
                return false;
            _choosing = _placed[index] is null ? index : null;
            _placed[index] = null;
            return true;
        }

        // The old state as the steps so far left it, beside the port's.
        IEnumerable<(string What, string Theirs, string Ours)> Differences(JsonElement step)
        {
            foreach (var field in step.EnumerateObject())
                _old[field.Name] = field.Value;
            static string Coins(Purse purse) => $"{purse.Silver} {purse.Gold} {purse.Platinum}";
            static string Slots(ActorEquipment worn) => string.Join(" ", EquipmentSlots.All.Select(slot => $"{EquipmentSlots.Key(slot)}={worn[slot]}"));
            string List(string name, IEnumerable<string> first) => string.Join(" ", _old.ContainsKey(name) ? _old[name].EnumerateArray().Select(one => one.GetString()) : first);
            var (gear, before) = (_hero.GearOrEmpty, _first.GearOrEmpty);
            yield return ("purse", Coins(_old.TryGetValue("purse", out var purse) ? PurseOf(purse) : _first.Purse), Coins(_hero.Purse));
            yield return ("pack", List("pack", before.Items), string.Join(" ", gear.Items));
            // A rune's star goes with its last copy (T 12, W 11); the old game kept it.
            var starred = List("favourites", before.Favourites).Split(' ');
            var kept = starred.Where(id => !id.StartsWith("rune-", StringComparison.Ordinal) || gear.Items.Contains(id)).ToList();
            _starsGone = Math.Max(_starsGone, starred.Length - kept.Count);
            yield return ("favourites", string.Join(" ", kept), string.Join(" ", gear.Favourites));
            var worn = _old.TryGetValue("worn", out var slots)
                ? EquipmentSlots.All.Aggregate(new ActorEquipment(), (all, slot) => all.With(slot, Text(slots, EquipmentSlots.Key(slot)))) : before.Equipment;
            yield return ("worn", Slots(worn), Slots(gear.Equipment));
            yield return ("sold", $"{(_old.TryGetValue("sold", out var count) ? count.GetInt32() : _soldBefore)}", $"{_soldBefore + _sold}");
        }

        // What the open list holds, the circle's two buttons, and what "Sell all non-favorites" brings.
        string OldReading(JsonElement look)
        {
            IEnumerable<string> rows = look.TryGetProperty("rows", out var list) ? list.EnumerateArray().Select(row => _menu switch
            {
                "fitting" when Text(row, "id")!.StartsWith("rune-", StringComparison.Ordinal) => $"{Text(row, "id")} {Text(row, "name")} {Part(row, "×")} {Text(row, "price")}",
                "fitting" => $"{Text(row, "id")} {Text(row, "name")} {Part(row, "×")} {Part(row, "Equipped")} {Text(row, "extra")}",
                "runes" => $"{Text(row, "id")} {Text(row, "name")} {Text(row, "price")}",
                _ => $"{Text(row, "id")} {Text(row, "name")} {Part(row, "×")} {Text(row, "price")}",
            }) : [];
            if (look.TryGetProperty("circle", out var circle))
                rows = rows.Append(circle.GetProperty("caption")[0].GetString()!.Replace("Click the field in the middle of the circle to choose a weapon or armor piece.", "", StringComparison.Ordinal))
                    .Append(Button(circle.GetProperty("fit"))).Append(Button(circle.GetProperty("remove")));
            if (look.TryGetProperty("sellRest", out var rest))
                rows = rows.Append(Button(rest));
            return string.Join(Line, rows);

            // "Epic Longsword · Lv 85 · ×2 · Equipped", "Rare Elemental rune · ×1 owned".
            static string? Part(JsonElement row, string start) =>
                Text(row, "about")!.Split(" · ").FirstOrDefault(part => part.StartsWith(start, StringComparison.Ordinal))?.Split(' ')[0];
            static string Button(JsonElement button) => button.ValueKind == JsonValueKind.Null ? "" : Text(button, "text") + (button.TryGetProperty("off", out _) ? " (off)" : "");
        }

        string Reading()
        {
            Count($"look at {_menu}");
            static string Named(string id) => $"{id} {Items.Get(id)!.Name}";
            static string Times(int count, bool always = true) => always || count > 1 ? $"×{count}" : "";
            var rows = new List<string>();
            if (_menu == "fitting")
            {
                if (_choosing == PieceList)
                    // Its rows are one for every worn copy now (GM6-10); together they are the old ones.
                    rows.AddRange(Runes.Pieces(_hero).GroupBy(one => one.Id).Select(copies =>
                        $"{Named(copies.Key)} {Times(copies.Sum(one => one.Count), always: false)} {(copies.Any(one => one.Slot is not null) ? "Equipped" : "")} "
                        + $"{Items.Get(copies.Key)!.ForgedSpec!.Runes.Count} of {Items.Get(copies.Key)!.ForgedSpec!.Slots} rune slots filled"));
                else if (_choosing is not null)
                {
                    rows.AddRange(Offered.Select(one => $"{Named(one.Id)} {Times(one.Count)} Fit {ShopRules.FormatPrice(one.Price)}"));
                    foreach (var _ in Listed.Except(Offered))
                        Count("listed with a reason");
                }
                rows.Add(_piece is null ? "" : Items.Get(_piece.Id)!.Name);
                rows.Add(Placed.Count == 0 ? "" : $"Fit {(Placed.Count == 1 ? "rune" : $"{Placed.Count} runes")} · {Price(Runes.FitPrice(Placed))}");
                rows.Add(_piece is null || Runes.RemovalPrice(_piece.Id) == 0 ? "" : $"Remove all runes · {Price(Runes.RemovalPrice(_piece.Id))}");
            }
            else if (_menu == "runes")
                rows.AddRange(Runes.ForSale.Select(id => $"{Named(id)} {ShopRules.FormatPrice(TradeRules.PriceOf(Items.Get(id)!, Bonuses))}"));
            else
            {
                double Each(string id) => TradeRules.SalePriceOf(Items.Get(id)!, Bonuses);
                rows.AddRange(Runes.Sellable(_hero, Placed).Select(one => $"{Named(one.Item)} {Times(one.Quantity)} {ShopRules.FormatPrice(Each(one.Item))} each"));
                var rest = Runes.Unstarred(_hero, Placed).Sum(one => one.Quantity * Each(one.Item));
                rows.Add("Sell all non-favorites" + (rest > 0 ? $" · {ShopRules.FormatPrice(rest)}" : " (off)"));
            }
            return string.Join(Line, rows);

            string Price(double price) => ShopRules.FormatPrice(price) + (ShopRules.WalletValue(_hero.Purse) < price ? " (off)" : "");
        }
    }
}
