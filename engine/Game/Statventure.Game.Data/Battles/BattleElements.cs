using Statventure.Game.Data.Items;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.Battles;

/// <summary>
/// The elements' statuses and reactions from the game's data (GM5 step A6): each kind's entries in its folder by id, in their
/// <c>order</c>. One that names a status that isn't there can't do what it says, so it is left out by <see cref="Read"/>, and
/// by <see cref="Load"/> it is the data's <see cref="DataFileException"/> (across entries, so no check of the record's alone).
/// </summary>
public sealed class BattleElements
{
    /// <summary>No statuses and no reactions: a battle without them.</summary>
    public static BattleElements None { get; } = new(new Dictionary<string, BattleStatus>(), new Dictionary<string, BattleReaction>());

    internal BattleElements(IReadOnlyDictionary<string, BattleStatus> statuses, IReadOnlyDictionary<string, BattleReaction> reactions) => (Statuses, Reactions) = (statuses, reactions);

    /// <summary>The statuses by id, in their order.</summary>
    public IReadOnlyDictionary<string, BattleStatus> Statuses { get; }

    /// <summary>The reactions by id, in their order.</summary>
    public IReadOnlyDictionary<string, BattleReaction> Reactions { get; }

    /// <summary>The same without the reaction <paramref name="id"/>: what it is worth is the difference (Tools/BattleStudy).</summary>
    internal BattleElements Without(string id) => new(Statuses, new OrderedDictionary<string, BattleReaction>(Reactions.Where(reaction => reaction.Key != id), StringComparer.Ordinal));

    /// <summary>The game's: an entry in their folders that isn't of its folder's kind, or names a status there isn't, is the data's <see cref="DataFileException"/>.</summary>
    public static BattleElements Load(VirtualFileSystem data) => From(data, strict: true);

    /// <summary>The checks' and the screens': one bad entry keeps out only itself and what names it.</summary>
    public static BattleElements Read(VirtualFileSystem data) => From(data, strict: false);

    static BattleElements From(VirtualFileSystem data, bool strict)
    {
        var statuses = ItemCatalogue.Entries<BattleStatus>(data, BattleStatus.Folder, NameRule.Plain, strict, status => status.Order);
        // Leaving one out may leave another without what it names.
        for (var whole = false; !whole;)
        {
            var known = Known(data, BattleStatus.Folder, statuses, statuses.Keys, status => [status.Becomes, .. status.Respite?.Statuses ?? []], strict);
            whole = known.Count == statuses.Count;
            statuses = known;
        }
        var reactions = ItemCatalogue.Entries<BattleReaction>(data, BattleReaction.Folder, NameRule.Plain, strict, reaction => reaction.Order);
        return new(statuses, Known(data, BattleReaction.Folder, reactions, statuses.Keys,
            reaction => [.. reaction.Statuses, reaction.Certain, reaction.Feeds, reaction.StruckGet], strict));
    }

    // The entries whose statuses are all there.
    static IReadOnlyDictionary<string, T> Known<T>(VirtualFileSystem data, string folder, IReadOnlyDictionary<string, T> entries, IEnumerable<string> statuses,
        Func<T, IEnumerable<string?>> named, bool strict)
    {
        var there = statuses.ToHashSet(StringComparer.Ordinal);
        var known = new OrderedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var (id, entry) in entries)
            if (named(entry).OfType<string>().FirstOrDefault(status => !there.Contains(status)) is not { } unknown)
                known.Add(id, entry);
            else if (strict)
                throw data.Problem(NameRule.Plain.PathOf(folder, id)!, $"no status \"{unknown}\"");
        return known;
    }
}
