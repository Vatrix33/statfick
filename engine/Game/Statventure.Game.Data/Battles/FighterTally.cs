using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>What a fighter keeps count of from one blow to the next (GM5 steps A4 and A9), for one battle.</summary>
[NotAPackKind]
[Record("battle.tally", 1)]
public sealed record FighterTally
{
    public static FighterTally None { get; } = new();

    /// <summary>Hits in a row that could have been critical and weren't: each makes the next likelier (<see cref="CombatRules.CritChanceAfterMisses"/>).</summary>
    [Field(1)] public int HitsWithoutCrit { get; init; }

    /// <summary>Critical hits in a row with a weapon that gathers light from them (Quasar Jet).</summary>
    [Field(2)] public int CritsInARow { get; init; }

    /// <summary>Attacks made with a weapon whose every so many is stronger (Moneyshot), missed ones too.</summary>
    [Field(3)] public int CountedAttacks { get; init; }

    /// <summary>The percentage its next attack gets for a blow it evaded (Phantom Step Pin).</summary>
    [Field(4)] public double EvadedPercent { get; init; }

    /// <summary>Its chance now to defy death (an Undead's falls each time); not set: as its race has it.</summary>
    [Field(5)] public double? DefyChance { get; init; }

    /// <summary>The season its armour is in (Rootbark): its place in the armour's list; not set: none yet.</summary>
    [Field(6)] public int? Season { get; init; }

    /// <summary>The enemies whose fall was its doing, its summons' too.</summary>
    [Field(7)] public int Kills { get; init; }

    /// <summary>What happens once in a battle and has happened to it, in that order: <see cref="FirstHitSoftened"/> and its kin.</summary>
    [Field(8)] public IReadOnlyList<string> Once { get; init; } = [];

    /// <summary>The charges its armour has gathered from damage, by <see cref="ChargeKey"/>.</summary>
    [Field(9)] public IReadOnlyDictionary<string, int> Charges { get; init; } = new Dictionary<string, int>();

    /// <summary>The spell it cast last, by its id; not set: none yet.</summary>
    [Field(10)] public string? LastSpell { get; init; }

    /// <summary>How often in a row it has cast that one, missed casts too: only another spell ends the row, no attack and no other turn (Lesser Cascade).</summary>
    [Field(11)] public int CastsInARow { get; init; }

    /// <summary>How many spells of each element it has cast, missed ones too (Thunderbolt Ascendant).</summary>
    [Field(12)] public IReadOnlyDictionary<string, int> CastsByElement { get; init; } = new Dictionary<string, int>();

    internal const string FirstHitSoftened = "first-hit";
    internal const string DeathSaved = "death-save";
    internal const string BellRung = "bell";
    internal const string FirstStrikeMade = "first-strike";

    /// <summary>It has attacked in this battle.</summary>
    internal const string FirstAttackMade = "first-attack";

    /// <summary>Its fall was counted for whoever caused it.</summary>
    internal const string Credited = "credited";

    /// <summary>Its fall has paid.</summary>
    internal const string Paid = "paid";
    internal static string Summoned(GameItem item) => "summon:" + item.Id;
    static string ChargeKey(GameItem item, Effect effect) => $"{item.Id}/{effect.Type}";

    /// <summary>The charges an armour's effect has now.</summary>
    public int ChargesOf(GameItem item, Effect effect) => Charges.GetValueOrDefault(ChargeKey(item, effect));

    internal FighterTally WithCharges(GameItem item, Effect effect, int charges)
    {
        var all = new Dictionary<string, int>(Charges) { [ChargeKey(item, effect)] = charges };
        if (charges == 0)
            all.Remove(ChargeKey(item, effect));
        return this with { Charges = all };
    }

    /// <summary>How often in a row it has cast this spell, up to now.</summary>
    public int InARow(string spell) => LastSpell == spell ? CastsInARow : 0;

    internal FighterTally WithCast(string spell, string element) => this with
    {
        LastSpell = spell, CastsInARow = InARow(spell) + 1, CastsByElement = new Dictionary<string, int>(CastsByElement) { [element] = CastsByElement.GetValueOrDefault(element) + 1 },
    };

    internal FighterTally Mark(string once) => Once.Contains(once) ? this : this with { Once = [.. Once, once] };
}
