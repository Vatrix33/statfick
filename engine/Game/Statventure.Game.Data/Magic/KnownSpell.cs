using Statventure.Game.Data.Actors;
using Statventure.Records;

namespace Statventure.Game.Data.Magic;

/// <summary>
/// A spell somebody knows (<c>actor.known-spell</c>; GM7 step A23; Docs/Game/Magic.md, "How it works", step A23), a part of their sheet
/// (<see cref="ActorSheet.Spells"/>): the spell's id, the ranks bought for it at the Augmentation Circle (SP10; each hero and companion has
/// their own, SP13) and what was paid for them. The spell itself is the data's (<see cref="SpellCatalogue"/>): one whose mod is gone
/// stays here with its ranks and is passed over (GM7-P14), so the id is no reference that a check would refuse. A later version has the
/// Spellweaver's weavings (GM8).
/// </summary>
[NotAPackKind]
[Help("A spell a character knows, with the ranks bought for it.")]
[Record("actor.known-spell", 1)]
public sealed record KnownSpell
{
    /// <summary>The most ranks a spell holds, all its attributes together (SP10).</summary>
    public const int MostRanks = 10;

    [Field(1)] [Help("The spell's id.")]
    public string Id { get; init; } = "";

    [Field(2)] [Help("The ranks bought, by what they raise: power, penetration, strength, duration, chance, mana, and for a summon vitality, might, speed. At most 5 of each (duration 3) and 10 together; what isn't named has none.")]
    public IReadOnlyDictionary<string, int> Ranks { get; init; } = new Dictionary<string, int>();

    /// <summary>One sum for all of them, after each one's discounts: half of it comes back with a reset (SP13, GM7-P15).</summary>
    [Field(3)] [Help("What was paid for all its ranks together.")] [Unit("silver")]
    public long PaidSilver { get; init; }

    /// <summary>The most ranks an attribute can have: 5, the duration 3 (SP10; Spell-Augmentation.md, 4).</summary>
    public static int MostIn(string attribute) => attribute == Spell.AugmentDuration ? 3 : 5;

    /// <summary>The ranks it has in an attribute (one of <see cref="Spell.AllAugments"/>).</summary>
    public int RanksIn(string attribute) => Ranks.GetValueOrDefault(attribute);

    /// <summary>All its ranks together.</summary>
    public int AllRanks => Ranks.Values.Sum();

    /// <summary>What comes back when its ranks are undone, by a reset or as it is unlearned: half of what was paid for them (SP13), a half Silver dropped.</summary>
    public long PaidBack => AllRanks > 0 ? Math.Max(0, PaidSilver) / 2 : 0;

    /// <summary>
    /// The spell as the game opens it, silently, as the rest of the sheet (<see cref="SheetCorrection"/>): no attribute above its limit, not more
    /// than ten ranks together (those at the end of <see cref="Spell.AllAugments"/> go first), none below 1, none in something that can't be
    /// raised; what was paid 0 or more. Ranks in something the spell doesn't offer stay here, where the data isn't asked:
    /// <see cref="OnlyOffered"/> takes them off.
    /// The very same when nothing was wrong.
    /// </summary>
    public KnownSpell Corrected()
    {
        var ranks = new Dictionary<string, int>();
        var left = MostRanks;
        foreach (var attribute in Spell.AllAugments)
            if (Math.Min(Math.Min(RanksIn(attribute), MostIn(attribute)), left) is > 0 and var held)
            {
                ranks.Add(attribute, held);
                left -= held;
            }
        var corrected = this with { Ranks = ranks, PaidSilver = Math.Max(0, PaidSilver) };
        return corrected == this ? this : corrected;
    }

    /// <summary>
    /// The spell without the ranks in what <paramref name="spell"/>, the data's, no longer offers since a mod or a new version changed it (GM7-45): they
    /// go without a refund, and their part of what was paid with them, so that nothing comes back for them later either. Which rank was bought when,
    /// and at which discount, isn't kept (one sum, GM7-P15), so each rank stands for the same part of it: with 2 of 5 ranks go two fifths, a part of
    /// a Silver with them. The very same when it offers all it has.
    /// </summary>
    public KnownSpell OnlyOffered(Spell spell)
    {
        var ranks = Ranks.Where(rank => spell.Augments.Contains(rank.Key)).ToDictionary();
        return ranks.Count == Ranks.Count ? this : this with { Ranks = ranks, PaidSilver = (long)((decimal)PaidSilver * ranks.Values.Sum() / Math.Max(1, AllRanks)) };
    }

    public bool Equals(KnownSpell? other) =>
        other is not null && Id == other.Id && PaidSilver == other.PaidSilver && Ranks.Count == other.Ranks.Count
            && Ranks.All(rank => other.Ranks.TryGetValue(rank.Key, out var ranks) && ranks == rank.Value);

    public override int GetHashCode() => HashCode.Combine(Id, Ranks.Count, PaidSilver);
}
