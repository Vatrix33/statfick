using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Tests.Packs;

/// <summary>
/// The mod check as it was until 2026-12-22, every record of the data read and held before the first is checked, kept to
/// compare with: <see cref="ModCheck.Check"/> and the <see cref="ModChecker"/>, which let go of each record once it is checked,
/// give the same problems to the letter.
/// </summary>
static class WholeInMemory
{
    /// <summary>The problems of the mod at <paramref name="file"/> over <paramref name="game"/>.</summary>
    public static string[] Check(string file, IReadOnlyList<Mount> game, RecordTypes kinds)
    {
        PackFile opened;
        try
        {
            opened = PackFile.Open(file);
        }
        catch (DataFileException problem)
        {
            return [new ModProblem(problem.Entry, ModCheck.OpenProblem(problem)).ToString()];
        }
        using var pack = opened;
        var mine = pack.Entries.Select(e => ModCheck.Read(pack, e, kinds)).ToDictionary(r => r.Entry.Path, StringComparer.Ordinal);
        if (mine.Values.Where(r => r.Problem is not null).ToList() is { Count: > 0 } unread)
            return [.. unread.Select(r => $"{r.Entry.Path}: {r.Problem}")];
        VirtualFileSystem data;
        try
        {
            data = new VirtualFileSystem([.. game, Mount.Pack(file)]);
        }
        catch (DataFileException problem)
        {
            return [problem.Message];
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            // (A pack of the game's that isn't there.)
            return [$"its check failed: {problem.Message}"];
        }
        using (data)
        {
            var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
            foreach (var path in data.List())
                if ((mine.TryGetValue(path, out var read) ? read.Record : ModCheck.GameRecord(data, path, kinds)) is { } value)
                    values[path] = value;
            var (found, dataProblem) = Problems(values, data, new ModCheck.KindLookup(values.ToDictionary(v => v.Key, v => RecordTypes.NameOf(v.Value.GetType()))));
            if (mine.TryGetValue(ModInfo.Path, out var info) && info.IsFile)
                found[ModInfo.Path] = [new(RecordPath.Root, ModCheck.InfoProblem(null))];
            return [.. found.Where(f => f.Value.Count > 0).Select(f => $"{f.Key}: {f.Value[0]}"), .. dataProblem is null ? Array.Empty<string>() : [dataProblem]];
        }
    }

    /// <summary>
    /// Every record's problems with the data (its own first, then what the data adds, the first at each path), and the
    /// data's: the music's loading while no record of the music's has a problem and <paramref name="music"/> isn't held back.
    /// </summary>
    public static (SortedDictionary<string, IReadOnlyList<RecordProblem>> Found, string? Data) Problems(
        IReadOnlyDictionary<string, object> values, VirtualFileSystem? data, IReferenceLookup kinds, bool music = true)
    {
        var found = new SortedDictionary<string, IReadOnlyList<RecordProblem>>(StringComparer.Ordinal);
        foreach (var (path, value) in values)
        {
            var own = ModCheck.Problems(path, value);
            found[path] = ModCheck.FirstPerPath([.. own, .. ModCheck.Problems(path, value, data, kinds).Where(p => !own.Contains(p))]);
        }
        if (data is null || !music || found.Any(f => f.Value.Count > 0 && f.Key.StartsWith("audio/", StringComparison.Ordinal)) || ModCheck.Music(data) is not { } problem)
            return (found, null);
        if (problem.Entry is not { } entry || !found.ContainsKey(entry))
            return (found, problem.Message);
        found[entry] = [new(RecordPath.Root, problem.Problem)];
        return (found, null);
    }
}
