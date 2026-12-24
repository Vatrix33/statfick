using System.Text.Json;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>
/// The anvil (<see cref="Anvil"/>, GM6 step A5) beside the old game's on its 71 visits (Reference/old-game/town-anvil.json; the
/// form in Tools/OldGameOracle/shared/town/visit.cjs): the same clicks, and after each the purse, the pack, what is worn, the
/// favourites, the companions' gear, the status line, and where the visit looks, what the window reads.
/// </summary>
public partial class OldAnvilTests
{
    const string OneAnvil = "T 3: the open shop's anvil works, not the one made last";
    const string OneHand = "T 6, GM6-10: of two equal swords in both hands only the chosen one is reforged, for the one price paid";
    const string SpareStays = "GM6-10: the spare one was reforged, so the new piece isn't called equipped";

    /// <summary>What the port does otherwise on purpose: the visit, why, and each thing that differs with its action's place in the visit.</summary>
    static readonly Dictionary<string, (string Why, string Differs)> OnPurpose = new()
    {
        ["the Tailor's anvil, then the Blacksmith's, then the Tailor's"] = (OneAnvil, "17 anvil, 18 nothing, 19 nothing, 20 anvil"),
        ["the Blacksmith's anvil, then the Tailor's, then the Blacksmith's"] = (OneAnvil, "13 anvil, 14 nothing, 15 nothing, 16 nothing, 17 anvil, 18 said, 18 purse, 18 pack"),
        ["a copy in each hand"] = (OneHand, "4 worn"),
        ["a companion's copy in each hand"] = (OneHand, "4 companion-1 worn"),
        ["one worn, one in the pack"] = (SpareStays, "5 anvil"),
        ["random-7"] = (SpareStays, "5 anvil"),
        ["random-24"] = (SpareStays, "9 anvil"),
        ["random-36"] = (SpareStays, "8 anvil"),
    };

    [Fact]
    public void ReforgingGoesAsInTheOldTowns()
    {
        var wrong = new List<string>();
        var (steps, reforged, bows, refused, looks, sameNames) = (0, 0, 0, 0, 0, 0);
        var cases = OldGameReference.Load("town-anvil").Cases;
        Assert.Equal(71, cases.Count);
        foreach (var (input, output) in cases)
        {
            var name = input.GetProperty("name").GetString()!;
            var visit = new Visit(input);
            var told = new List<(string Key, string Text)>();
            var at = 0;
            foreach (var (action, step) in input.GetProperty("actions").EnumerateArray().Zip(output.GetProperty("steps").EnumerateArray()))
            {
                // What differs once goes on differing: the first time tells.
                foreach (var (what, theirs, ours) in visit.Play(action, step))
                    if (theirs != ours && (what is "anvil" or "said" or "nothing" || !told.Any(one => one.Key.Split(' ', 2)[1] == what)))
                        told.Add(($"{at} {what}", $"{name}, {at} {what}: {theirs}, port {ours}"));
                at++;
                steps++;
            }
            reforged += visit.Party.Counts.Items;
            bows += visit.Party.Counts.Bows;
            refused += visit.Refused;
            looks += visit.Looks;
            sameNames += visit.SameNames;
            Assert.Equal((name, visit.Done, visit.BowsDone), (name, visit.Party.Counts.Items, visit.Party.Counts.Bows));
            var differs = string.Join(", ", told.Select(one => one.Key));
            var (why, expected) = OnPurpose.GetValueOrDefault(name, ("", ""));
            if (differs != expected)
                wrong.AddRange(told.Select(one => one.Text).Prepend($"--- {name}: \"{differs}\", expected \"{expected}\" {why}"));
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} lines\n" + string.Join("\n", wrong));
        Assert.True(OnPurpose.Keys.All(name => cases.Any(one => one.Input.GetProperty("name").GetString() == name)));
        Assert.Equal((765, 109, 8, 18, 60, 73), (steps, reforged, bows, refused, looks, sameNames));
    }

    /// <summary>A visit played on the port's rules by what the window will do: what lies on the anvil, which list is open, the parts chosen.</summary>
    sealed class Visit
    {
        static ItemRules Items => ItemRulesTests.Rules;

        public AnvilParty Party { get; private set; }
        public int Done { get; private set; }
        public int BowsDone { get; private set; }
        public int Refused { get; private set; }
        public int Looks { get; private set; }
        public int SameNames { get; private set; }

        readonly Dictionary<string, JsonElement> _old = [];
        readonly Dictionary<string, Dictionary<string, JsonElement>> _oldCompanions = [];
        string? _shop;
        Anvil? _anvil;
        AnvilPiece? _piece;
        ReforgeParts _parts;
        int? _choosing;   // 0 the pieces, 1 and 2 a part's list

        public Visit(JsonElement input)
        {
            var hero = input.GetProperty("hero");
            var purse = Ints(hero, "purse");
            Party = new AnvilParty(PurseOf(purse), Gear(hero),
                input.TryGetProperty("companions", out var companions)
                    ? [.. companions.EnumerateArray().Select((one, i) => new GearOwner($"companion-{i + 1}", Text(one, "name") ?? $"Companion {i + 1}", Gear(one)))] : []);
        }

        static int[] Ints(JsonElement of, string name) => of.TryGetProperty(name, out var list) ? [.. list.EnumerateArray().Select(one => one.GetInt32())] : [];
        static string? Text(JsonElement of, string name) => of.TryGetProperty(name, out var text) ? text.GetString() : null;
        static string[] Texts(JsonElement of, string name) => of.TryGetProperty(name, out var list) ? [.. list.EnumerateArray().Select(one => one.GetString()!)] : [];
        static Purse PurseOf(int[] coins) => new() { Silver = coins.ElementAtOrDefault(0), Gold = coins.ElementAtOrDefault(1), Platinum = coins.ElementAtOrDefault(2) };

        static ActorEquipment Equipment(JsonElement worn) => new()
        {
            PrimaryHand = Text(worn, "primaryHand"), OffHand = Text(worn, "offHand"), Armor = Text(worn, "armor"),
        };

        static ActorGear Gear(JsonElement person) => new()
        {
            Items = Texts(person, "items"), Favourites = Texts(person, "favourites"),
            Equipment = person.TryGetProperty("equipment", out var worn) ? Equipment(worn) : new(),
        };

        public IEnumerable<(string What, string Theirs, string Ours)> Play(JsonElement action, JsonElement step)
        {
            var kind = action.GetProperty("do").GetString()!;
            if (kind == "look")
                return step.TryGetProperty("anvil", out _) ? [("anvil", OldReading(step), Reading())] : [];
            var (said, refused, nothing) = (Text(step, "said") ?? "", step.TryGetProperty("refused", out _), step.TryGetProperty("nothing", out _));
            var (saidHere, refusedHere, nothingHere) = ("", false, false);
            switch (kind)
            {
                case "open":
                    (_shop, _anvil) = (Text(action, "shop"), null);
                    Empty();
                    break;
                case "menu":
                    _anvil = Text(action, "to") != "reforge" ? null : _shop switch { "blacksmith" => new(Items, ForgeAnvil.Smith), "tailor" => new(Items, ForgeAnvil.Tailor), _ => null };
                    Empty();
                    break;
                case "lift":
                    Empty();
                    break;
                case "lay":
                    Empty();
                    _choosing = _anvil is null ? null : 0;
                    if (Text(action, "id") is not { } id)
                        break;
                    // The old game reforged the spare one where there was one.
                    _piece = _anvil?.Pieces(Party).Where(one => one.Id == id && one.Companion == Text(action, "owner")).OrderBy(one => one.Slot is not null).FirstOrDefault();
                    if (_piece is null)
                        nothingHere = true;
                    else
                        _choosing = null;
                    break;
                case "part":
                    var index = action.GetProperty("index").GetInt32();
                    if (_piece is not null && index > 0 && Items.Forge.Decode(_piece.Id)!.Parts[index] is not null)
                        _choosing = _choosing == index ? null : index;
                    if (Text(action, "maker") is not { } maker)
                        break;
                    var part = new ForgePartOption(maker, Text(action, "material")!);
                    if (_piece is not null && _choosing == index && index > 0 && _anvil!.Options(_piece.Id, _parts, index).Any(one => one.Part == part))
                        (_parts, _choosing) = (_parts.With(index, part), null);
                    else
                        nothingHere = true;
                    break;
                case "reforge":
                    if (_piece is null)
                        break;
                    var result = _anvil!.Reforge(Party, _piece, _parts);
                    (saidHere, refusedHere) = (result.Message, !result.Success);
                    // Where the name stayed, the port names the changed parts instead (GM6-35; which, AnvilTests holds).
                    if (SameName().Match(said) is { Success: true } same && saidHere.StartsWith(same.Groups[1].Value + " was reforged: ", StringComparison.Ordinal))
                    {
                        said = saidHere;
                        SameNames++;
                    }
                    Refused += result.Success ? 0 : 1;
                    if (result.Success)
                    {
                        Done++;
                        BowsDone += _piece.Id.Contains("bow-") ? 1 : 0;
                        (_parts, _choosing) = (default, null);
                    }
                    (Party, _piece) = (result.Party, result.Piece);
                    break;
                case "go":
                    (_shop, _anvil) = (null, null);
                    Empty();
                    break;
                case "sell":
                    // Step A4's: only what is left of it.
                    if (Text(step, "said") is { } sold && sold.StartsWith("Sold"))
                        Party = Party with { Purse = PurseOf(Ints(step, "purse")), Gear = Party.Gear with { Items = Texts(step, "pack") } };
                    return Differences(step);
                case "spend":
                    Party = Party with { Purse = PurseOf(Ints(step, "purse")) };
                    break;
                case "close" or "load":
                    (_shop, _anvil) = (null, null);
                    Empty();
                    break;
                default:
                    throw new InvalidOperationException("no action " + kind);
            }
            return [("said", $"{said}{(refused ? " (refused)" : "")}", $"{saidHere}{(refusedHere ? " (refused)" : "")}"), ("nothing", $"{nothing}", $"{nothingHere}"), .. Differences(step)];
        }

        void Empty() => (_piece, _parts, _choosing) = (null, default, null);

        // The old state as the steps so far left it, beside the port's.
        IEnumerable<(string What, string Theirs, string Ours)> Differences(JsonElement step)
        {
            foreach (var field in step.EnumerateObject())
                _old[field.Name] = field.Value;
            if (step.TryGetProperty("companions", out var changed))
                foreach (var one in changed.EnumerateObject())
                    foreach (var field in one.Value.EnumerateObject())
                        (_oldCompanions.TryGetValue(one.Name, out var fields) ? fields : _oldCompanions[one.Name] = [])[field.Name] = field.Value;
            if (_old.TryGetValue("purse", out var purse))
                yield return ("purse", string.Join(" ", purse.EnumerateArray()), $"{Party.Purse.Silver} {Party.Purse.Gold} {Party.Purse.Platinum}");
            foreach (var one in Of("", _old, Party.Gear))
                yield return one;
            foreach (var companion in Party.Companions)
                foreach (var one in Of(companion.Id + " ", _oldCompanions.GetValueOrDefault(companion.Id) ?? [], companion.Gear))
                    yield return one;
        }

        readonly Dictionary<string, ActorGear> _first = [];

        // A field the old game hasn't changed is as it was at the start.
        IEnumerable<(string What, string Theirs, string Ours)> Of(string whose, Dictionary<string, JsonElement> old, ActorGear gear)
        {
            _first.TryAdd(whose, gear);
            var first = _first[whose];
            static string List(JsonElement list) => string.Join(" ", list.EnumerateArray().Select(one => one.GetString()));
            static string Slots(ActorEquipment worn) => $"{worn.PrimaryHand} {worn.OffHand} {worn.Armor}";
            yield return (whose + "pack", old.TryGetValue("pack", out var pack) ? List(pack) : string.Join(" ", first.Items), string.Join(" ", gear.Items));
            yield return (whose + "favourites", old.TryGetValue("favourites", out var marked) ? List(marked) : string.Join(" ", first.Favourites), string.Join(" ", gear.Favourites));
            yield return (whose + "worn", Slots(old.TryGetValue("worn", out var worn) ? Equipment(worn) : first.Equipment), Slots(gear.Equipment));
        }

        // The window as it reads: the piece with its place, what it becomes, the cost and why not; then the list's rows.
        string OldReading(JsonElement look)
        {
            Looks++;
            var anvil = look.GetProperty("anvil").EnumerateArray().Select(text => text.GetString()!).ToList();
            var rows = look.TryGetProperty("rows", out var list)
                ? list.EnumerateArray().Select(row => row.GetProperty("id").GetString()!.Contains("|weapon-") || row.GetProperty("id").GetString()!.Contains("|armor-")
                    ? $"{Text(row, "id")} {Text(row, "name")}, {Text(row, "about")}"
                    : $"{Text(row, "id")} {Text(row, "price")} {row.GetProperty("buttons")[0].GetString()}")
                : [Text(look, "empty")!];
            var becomes = anvil.IndexOf("Becomes");
            var stage = anvil.IndexOf("Cost") is > 0 and var cost
                ? $"{anvil[0]} {anvil[1]}, {anvil[2]}; {(becomes > 0 ? $"{anvil[becomes + 1]} {anvil[becomes + 2]}" : "")}; {anvil[cost + 1]}; {(anvil[^1] == "Take it off the anvil" ? "" : anvil[^1])}"
                : anvil[0];
            return string.Join("\n    ", rows.Prepend(stage));
        }

        string Reading()
        {
            static string Named(string id) => $"{ItemRules.ItemRarityLabel(Items.Get(id)!.Rarity)} {Items.Get(id)!.Name}";
            var stage = _choosing == 0 ? "Choose a piece from the list on the left" : "Place a piece on the anvil";
            if (_piece is not null)
            {
                var offer = _anvil!.Offer(Party.Purse, _piece.Id, _parts);
                // The old button had this reason only as its title. (What the line says of a piece that keeps its name is the window's, GM6-55.)
                var reason = offer.Reason == "Choose a new part first." ? "" : offer.Reason;
                stage = $"{Named(_piece.Id)}, {_piece.Place}; {(offer.Id is null ? "" : Named(offer.Id))}; {ShopRules.FormatPrice(offer.Price)}; {reason}";
            }
            IEnumerable<string> rows = _choosing switch
            {
                0 => _anvil!.Pieces(Party).Select(one => $"{one.Companion ?? "player"}|{one.Id} {Items.Get(one.Id)!.Name}, {ItemRules.ItemRarityLabel(Items.Get(one.Id)!.Rarity)} {one.Place}{(one.Count > 1 ? $" · ×{one.Count}" : "")}")
                    .DefaultIfEmpty("Nothing you or your companions carry can be reforged here."),
                { } index => _anvil!.Options(_piece!.Id, _parts, index).Select(one =>
                    $"{index}|{one.Part.Maker}|{one.Part.Material} {(one.Chosen ? "Chosen Keep" : $"{ShopRules.FormatPrice(one.Price)} Choose")}"),
                null => [_piece is null ? "Click the anvil's free slot to choose a piece." : "Click part 2 or part 3 on the anvil to see every part that can take its place."],
            };
            return string.Join("\n    ", rows.Prepend(stage));
        }
    }

    [GeneratedRegex(@"^(.+) was reforged into \1 for .+\.$")]
    private static partial Regex SameName();
}
