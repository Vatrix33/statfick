using Statventure.Game.Data.World;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The game's world with entries put over it, as a mod's would be: <c>world.pak</c>, the music (<c>audio.pak</c>) and the map's models
/// (<c>models-map.pak</c>, GM4 step C7) mounted,
/// and over them a scratch folder; each record's problems as the mod check and the editor report them, the data's and the
/// references' over all of it.
/// </summary>
sealed class TestWorld : IDisposable
{
    readonly ScratchFolder _folder = new();
    VirtualFileSystem? _data;

    static readonly Lazy<IReadOnlyDictionary<string, string>> GameKinds = new(() =>
    {
        using var data = new VirtualFileSystem(Packs);
        return data.List().Where(data.IsRecord).ToDictionary(p => p, p => RecordTypes.NameOf(data.Load(Mods.GameMods.GameKinds, p).GetType()), StringComparer.Ordinal);
    });

    static Mount[] Packs => [Mount.Pack(Path.Combine(TestPaths.Packs, "audio.pak")), Mount.Pack(Path.Combine(TestPaths.Packs, "models-map.pak")), Mount.Pack(Path.Combine(TestPaths.Packs, "world.pak"))];

    readonly Dictionary<string, string> _kinds = new(GameKinds.Value, StringComparer.Ordinal);

    public string Root => _folder.Root;

    public void Write(string path, object record)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_folder[path + ".json"])!);
        File.WriteAllBytes(_folder[path + ".json"], RecordSerializer.ToJsonUtf8(record.GetType(), record));
        _kinds[path] = RecordTypes.NameOf(record.GetType());
        _data?.Dispose();
        _data = null;
    }

    public VirtualFileSystem Data => _data ??= new VirtualFileSystem([.. Packs, Mount.Folder(_folder.Root)]);

    /// <summary>Every problem of <paramref name="record"/> over the world as it is.</summary>
    public IReadOnlyList<string> Problems(object record) => [.. RecordChecks.Check(record, Data, new ModCheck.KindLookup(_kinds)).Select(p => p.ToString())];

    /// <summary>The problems of the region <paramref name="id"/> put over the world as <paramref name="region"/>.</summary>
    public IReadOnlyList<string> RegionProblems(string id, WorldRegion region)
    {
        Write(WorldNames.RegionPath(id), region);
        return Problems(region);
    }

    /// <summary>Every record of the world with problems, by its path.</summary>
    public IReadOnlyDictionary<string, IReadOnlyList<string>> AllProblems()
    {
        var all = new SortedDictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        foreach (var path in Data.List(WorldNames.Folder))
            if (Problems(Data.Load(Mods.GameMods.GameKinds, path)) is { Count: > 0 } problems)
                all.Add(path, problems);
        return all;
    }

    public void Dispose()
    {
        _data?.Dispose();
        _folder.Dispose();
    }
}
