using System.Collections.Immutable;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

/// <summary>What a fighter keeps count of from one blow to the next (GM5 steps A4 and A9), for one battle.</summary>
public sealed record FighterTally
{
    public static FighterTally None { get; } = new();

    /// <summary>Hits in a row that could have been critical and weren't: each makes the next likelier (<see cref="CombatRules.CritChanceAfterMisses"/>).</summary>
    public int HitsWithoutCrit { get; init; }

    /// <summary>Critical hits in a row with a weapon that gathers light from them (Quasar Jet).</summary>
    public int CritsInARow { get; init; }

    /// <summary>Attacks made with a weapon whose every so many is stronger (Moneyshot), missed ones too.</summary>
    public int CountedAttacks { get; init; }

    /// <summary>The percentage its next attack gets for a blow it evaded (Phantom Step Pin).</summary>
    public double EvadedPercent { get; init; }

    /// <summary>Its chance now to defy death (an Undead's falls each time); not set: as its race has it.</summary>
    public double? DefyChance { get; init; }

    /// <summary>The season its armour is in (Rootbark): its place in the armour's list; not set: none yet.</summary>
    public int? Season { get; init; }

    /// <summary>The enemies whose fall was its doing, its summons' too.</summary>
    public int Kills { get; init; }

    /// <summary>What happens once in a battle and has happened to it: <see cref="FirstHitSoftened"/> and its kin.</summary>
    public ImmutableHashSet<string> Once { get; init; } = [];

    /// <summary>The charges its armour has gathered from damage, by <see cref="ChargeKey"/>.</summary>
    public ImmutableDictionary<string, int> Charges { get; init; } = ImmutableDictionary<string, int>.Empty;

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

    internal FighterTally WithCharges(GameItem item, Effect effect, int charges) =>
        this with { Charges = charges == 0 ? Charges.Remove(ChargeKey(item, effect)) : Charges.SetItem(ChargeKey(item, effect), charges) };

    internal FighterTally Mark(string once) => this with { Once = Once.Add(once) };
}
