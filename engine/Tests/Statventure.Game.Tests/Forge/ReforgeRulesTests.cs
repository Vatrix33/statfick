using System.Text.Json;
using Statventure.Game.Data.Forge;

namespace Statventure.Game.Tests;

/// <summary>
/// The reforging rules (<c>ForgeRules.Reforge.cs</c>, GM6 step A5) against the old forge's on every case of
/// Reference/old-game/town-reforge.json (Tools/OldGameOracle/modules/town-reforge.cjs).
/// </summary>
public class ReforgeRulesTests
{
    static ForgeRules Rules => ForgeItemForms.Rules;

    static readonly (string Old, ForgeAnvil Anvil)[] Anvils =
        [("smith", ForgeAnvil.Smith), ("tailor", ForgeAnvil.Tailor), ("institute", ForgeAnvil.Institute), ("hearth", ForgeAnvil.Hearth)];

    // Anything else ("church") is no anvil.
    static ForgeAnvil? AnvilOf(string? old) => Anvils.Where(one => one.Old == old).Select(one => (ForgeAnvil?)one.Anvil).FirstOrDefault();

    static string Pair(ForgePartOption part) => $"{part.Maker}/{part.Material}";

    static ForgePartOption? Chosen(JsonElement part) => part.ValueKind == JsonValueKind.Null ? null : new(part[0].GetString()!, part[1].GetString()!);

    [Fact]
    public void ReforgingIsTheOldForges()
    {
        var cases = OldGameReference.Load("town-reforge").Cases;
        Assert.Equal(802, cases.Count);
        var wrong = new List<string>();
        var (refused, kinds) = (0, new HashSet<string>());
        foreach (var (input, output) in cases)
        {
            var (theirs, ours) = ("", "");
            if (input.TryGetProperty("anvils", out var asked))
            {
                var spec = Rules.Decode(asked.GetString());
                kinds.Add(output.GetProperty("kind").GetString() ?? "none");
                theirs = string.Join(" | ", Anvils.Select(one => output.GetProperty(one.Old).GetString()).Prepend(output.GetProperty("kind").GetString()));
                ours = string.Join(" | ", Anvils.Select(one => Rules.ReforgeReason(spec, one.Anvil)).Prepend(Rules.ReforgeKindOf(spec)?.ToString().ToLowerInvariant()));
            }
            else if (input.TryGetProperty("options", out var of))
            {
                theirs = string.Join(" ", output.EnumerateArray().Select(part => part.GetString()));
                ours = string.Join(" ", Rules.ReforgeOptions(Rules.Decode(of.GetString())!, input.GetProperty("part").GetInt32()).Select(Pair));
            }
            else
            {
                var made = Rules.Reforge(Rules.Decode(input.GetProperty("reforge").GetString()),
                    new(Chosen(input.GetProperty("parts")[0]), Chosen(input.GetProperty("parts")[1])), AnvilOf(input.GetProperty("anvil").GetString()));
                refused += made.Id is null ? 1 : 0;
                theirs = output.TryGetProperty("reason", out var reason) ? reason.GetString()!
                    : $"{output.GetProperty("id").GetString()} {output.GetProperty("cost").GetDouble()} {output.GetProperty("changed").GetBoolean()}";
                ours = made.Id is null ? made.Reason : $"{made.Id} {made.Cost} {made.Changed}{made.Reason}";
            }
            if (theirs != ours)
                wrong.Add($"{input.GetRawText()}: {theirs}, port {ours}");
        }
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ\n" + string.Join("\n", wrong.Take(20)));
        Assert.Equal(["armor", "caster", "clothing", "none", "weapon"], kinds.Order(StringComparer.Ordinal));
        Assert.Equal(34, refused);
    }

    static string Rarity(ForgePartOption part) => Rules.Tables.Materials[part.Material].Rarity;

    static string Highest(string id, int part, int above) =>
        Rules.ReforgeOptions(Rules.Decode(id)!, part, above).Select(Rarity).MaxBy(rarity => Array.IndexOf([.. ForgeNames.Rarities], rarity))!;

    /// <summary>Room for the Mastersmith (GM8): the limit can be handed in one rarity higher, and the piece is made with such a part.</summary>
    [Fact]
    public void TheRarityLimitCanBeRaised()
    {
        const string common = "weapon-forged-longsword-94-elste-elste-hmque-s3", plate = "armor-forged-full-plate-20-rtdam-rtsca-abraw-s0";
        Assert.Equal(("common", "uncommon", "legendary"), (Highest(common, 1, 0), Highest(common, 1, 1), Highest(common, 1, 9)));
        Assert.Equal(("uncommon", "rare"), (Highest(plate, 1, 0), Highest(plate, 1, 1)));
        var finer = new ReforgeParts(Rules.ReforgeOptions(Rules.Decode(common)!, 1, 1).Last(part => Rarity(part) == "uncommon"));
        Assert.Equal("That part can't go on this piece.", Rules.Reforge(Rules.Decode(common), finer, ForgeAnvil.Smith).Reason);
        Assert.Equal(1800, Rules.Reforge(Rules.Decode(common), finer, ForgeAnvil.Smith, 1).Cost);
        // A tier's handles stay.
        Assert.Equal(("uncommon", "uncommon"), (Highest("weapon-forged-staff-20-abhem1-eloak-elblk", 1, 0), Highest("weapon-forged-staff-20-abhem1-eloak-elblk", 1, 1)));
    }

    /// <summary>The main part has no list, nor has a part the piece doesn't have, and choosing one there changes nothing and costs nothing.</summary>
    [Fact]
    public void OnlyThePartsAPieceHasCanChange()
    {
        var staff = Rules.Decode("weapon-forged-quarterstaff-20-rtoak-rtiro-x-s0")!;
        Assert.Empty(Rules.ReforgeOptions(staff, 0));
        Assert.Empty(Rules.ReforgeOptions(staff, 2));
        Assert.NotEmpty(Rules.ReforgeOptions(staff, 1));
        var made = Rules.Reforge(staff, new(null, new("roundtable", "oakwood")), ForgeAnvil.Smith);
        Assert.Equal((Rules.Encode(staff), 0, false), (made.Id, made.Cost, made.Changed));
        Assert.Throws<ArgumentOutOfRangeException>(() => default(ReforgeParts)[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => default(ReforgeParts).With(3, null));
    }
}
