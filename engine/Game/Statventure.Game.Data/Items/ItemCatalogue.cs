using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Data.Items;

/// <summary>
/// The catalogue's artifacts and key items from the game's data (GM3 step 8): each kind's entries directly in its folder
/// whose names its name rule reads (<see cref="ArtifactNameRule"/>, <see cref="KeyItemNameRule"/>: an entry named otherwise is
/// passed over, as the old loader refused an id without its start), by id, in the old files' order (<c>order</c>, the same
/// number by id). <see cref="Load"/> is the game's (an entry there of another kind is the data's
/// <see cref="DataFileException"/>, as for the races and the forge); <see cref="Read"/> the checks' (it passes over an entry
/// that doesn't read). The records are the files' as written; <see cref="ArtifactLoading.Load"/> gives an artifact as the old
/// loader gave it.
/// </summary>
public sealed class ItemCatalogue
{
    ItemCatalogue(IReadOnlyDictionary<string, ItemArtifact> artifacts, IReadOnlyDictionary<string, ItemKeyItem> keyItems)
    {
        Artifacts = artifacts;
        KeyItems = keyItems;
    }

    /// <summary>The artifacts by id, in their order.</summary>
    public IReadOnlyDictionary<string, ItemArtifact> Artifacts { get; }

    /// <summary>The key items by id, in their order.</summary>
    public IReadOnlyDictionary<string, ItemKeyItem> KeyItems { get; }

    /// <summary>The items in <paramref name="data"/>; an entry in their folders that isn't of its folder's kind is the data's <see cref="DataFileException"/>.</summary>
    public static ItemCatalogue Load(VirtualFileSystem data) => new(
        Entries<ItemArtifact>(data, ItemNames.ArtifactsFolder, ArtifactNameRule.Instance, strict: true, a => a.Order),
        Entries<ItemKeyItem>(data, ItemNames.KeyItemsFolder, KeyItemNameRule.Instance, strict: true, k => k.Order));

    /// <summary>The items in <paramref name="data"/> as the checks read them: an entry that doesn't read as its folder's kind passed over.</summary>
    public static ItemCatalogue Read(VirtualFileSystem data) => new(
        Entries<ItemArtifact>(data, ItemNames.ArtifactsFolder, ArtifactNameRule.Instance, strict: false, a => a.Order),
        Entries<ItemKeyItem>(data, ItemNames.KeyItemsFolder, KeyItemNameRule.Instance, strict: false, k => k.Order));

    static IReadOnlyDictionary<string, T> Entries<T>(VirtualFileSystem data, string folder, NameRule rule, bool strict, Func<T, int> order) where T : class
    {
        var entries = new List<(string Name, T Value)>();
        foreach (var path in data.List(folder))
        {
            if (rule.NameOf(folder, path) is not { } name)
                continue;
            if (strict)
                entries.Add((name, data.Load<T>(path)));
            else if (Entry<T>(data, path) is { } value)
                entries.Add((name, value));
        }
        var ordered = new OrderedDictionary<string, T>(StringComparer.Ordinal);
        foreach (var (name, value) in entries.OrderBy(e => order(e.Value)).ThenBy(e => e.Name, StringComparer.Ordinal))
            ordered.Add(name, value);
        return ordered;
    }

    static T? Entry<T>(VirtualFileSystem data, string path) where T : class
    {
        try
        {
            return data.IsRecord(path) ? data.Load<T>(path) : null;
        }
        catch (DataFileException)
        {
            return null;
        }
    }
}
