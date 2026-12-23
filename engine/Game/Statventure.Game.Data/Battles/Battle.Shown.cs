namespace Statventure.Game.Data.Battles;

/// <summary>What a piece of armour has gathered for its wearer's next attack: its charges of at most <paramref name="Most"/>, and what they add in percent.</summary>
public sealed record Gathered(string Item, int Charges, double Most, double Percent);

// What a screen shows of the battle beside the fighters' own fields (GM5 step C2). Nothing here draws or changes anything.
public sealed partial class Battle
{
    /// <summary>What <paramref name="fighter"/>'s armour has gathered, the pieces without a charge left out.</summary>
    public IReadOnlyList<Gathered> GatheredBy(Fighter fighter) =>
        [.. ChargesOf(fighter).Select(charge => new Gathered(charge.Item.Name, charge.Charges, charge.Effect.Maximum, charge.Percent))];
}
