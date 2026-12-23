using Statventure.Audio;
using Statventure.Records;

namespace Statventure.Packs;

/// <summary>
/// Which of a mods folder's mods mount (GM1-P13; Docs/Game/Foundation.md, "Mods: the list and the check at start"): asked
/// by a mods mount (<see cref="Mount.Mods"/>) each time the file system mounts it (when made, and on every
/// <see cref="VirtualFileSystem.Reload"/>), with the mods found there in the order they mount (full paths) and the mounts
/// below the mods folder (the game's data the mods go over, <paramref name="game"/>); gives the mods to mount. Those mount
/// in the order they were found; a file it gives that wasn't among <paramref name="mods"/> is ignored. The game gives one
/// (<c>ApplicationOptions.ModFilter</c>) that leaves out a mod switched off and a mod <see cref="ModCheck.Check"/> refuses.
/// </summary>
public delegate IEnumerable<string> ModFilter(IReadOnlyList<string> mods, IReadOnlyList<Mount> game);

/// <summary>
/// A problem the mod check found (<see cref="ModCheck"/>), in the editor's words: the entry at fault and what is wrong, or
/// (<see cref="Entry"/> null) a problem of the pack or of the data as a whole.
/// </summary>
public sealed record ModProblem(string? Entry, string Problem)
{
    /// <summary>As the editor's refusal to save lists it: "entry: problem", or the problem alone.</summary>
    public override string ToString() => Entry is null ? Problem : $"{Entry}: {Problem}";
}

/// <summary>What <see cref="ModCheck.Check"/> found for one mod: its file, its info (null when it has none that reads) and its problems, the first first.</summary>
public sealed record ModReport(string File, ModInfo? Info, IReadOnlyList<ModProblem> Problems)
{
    /// <summary>Whether the mod passed: no problem, so the game mounts it and the editor would save it.</summary>
    public bool Passed => Problems.Count == 0;
}

/// <summary>
/// One entry of a pack as the editor and the mod check read it (<see cref="ModCheck.Read"/>): a record of a kind known
/// here (<see cref="Record"/>, its value), a file (neither set), or unreadable (<see cref="Problem"/>, why).
/// </summary>
public sealed record PackEntryRead(PackEntry Entry, object? Record, string? Problem)
{
    /// <summary>A file (not a record), which read.</summary>
    public bool IsFile => Record is null && Problem is null;
}

/// <summary>
/// What checking one record found (<see cref="ModCheck.CheckRecords"/>): its own problems (its check on the value alone),
/// what the data adds to them, and what the check with the data asked it (<paramref name="Reads"/>; null for a result
/// that stands whatever the other records turn out to be). It holds nothing of the record's value.
/// </summary>
public sealed record RecordResult(IReadOnlyList<RecordProblem> Own, IReadOnlyList<RecordProblem> Added, DataReads? Reads = null)
{
    /// <summary>A record without problems.</summary>
    public static readonly RecordResult Clean = new([], []);

    /// <summary>A record that has no value to check (a draft that doesn't build).</summary>
    public static readonly RecordResult NoValue = new([], []) { HasValue = false };

    /// <summary>Whether there was a value to check.</summary>
    public bool HasValue { get; private init; } = true;

    /// <summary>Whether it has a problem, of its own or with the data.</summary>
    public bool HasProblems => Own.Count > 0 || Added.Count > 0;
}

/// <summary>
/// What <see cref="ModCheck.CheckRecords"/> found: for each path given, in the same order, its record's result (the
/// music's problem among what the data adds when it names that record; null for a record that can't be read); and a
/// problem of the data no record can show.
/// </summary>
public sealed record RecordsChecked(IReadOnlyList<RecordResult?> Records, string? DataProblem);

/// <summary>
/// The one check of a mod that the editor's save and the game's start share (GM1-P13; Docs/Game/Foundation.md, "Mods: the
/// list and the check at start"; the user's Q4: a broken mod is what the editor refuses to save). <see cref="Check"/> checks a
/// mod alone over the game's data, as the editor checks a mod it has open over the game's packs: the pack opens (its header
/// and its index's hash); every entry reads (its content's hash) and every record entry is a kind known here (the engine's
/// and the game's data library's) at a version it reads (<see cref="Read"/>, the editor's words for an entry it can't
/// read); then every record the data shows, the mod's and the game's below it, passes its checks with the game's data and
/// the mod as its data and the references resolved over them (<see cref="Problems"/>, <see cref="CheckRecords"/>: the
/// kinds' checks and the marks', the rules only an entry's path tells, <see cref="PathRules"/>), then the game's music
/// loading on it while no music record has a problem (G5: a theme that doesn't compile with the mod); and the mod's
/// <c>mod/info</c>, when there, is a mod's info that reads (<see cref="InfoProblem"/>). The editor's checks are built on
/// the same pieces (Tools/Editor/Checks/EntryChecks.cs and the session's saving), so both refuse the same, in the same
/// words: each entry's first problem as the editor's form shows it (its own check's first, then what the data adds, the
/// first at each path), in path order, then the data's problem.
/// </summary>
public static class ModCheck
{
    /// <summary>The folder the music is read from: while a record there has a problem, the music's loading isn't tried.</summary>
    const string MusicFolder = "audio/";

    /// <summary>The folder of the game's tables: each kind's entries directly in a folder of its own.</summary>
    const string Tables = "data/";

    /// <summary>
    /// The mod in <paramref name="file"/> checked alone over <paramref name="game"/> (the mounts the mods go over: the game's
    /// packs and its <c>classes/</c>), its record kinds <paramref name="kinds"/> (the engine's and the data library's). Its
    /// problems, the first first: the pack's that it doesn't open (one, in the words the editor's Open says it with, with the
    /// entry its index names when it refuses one); else
    /// the entries that can't be read (each with why); else each record with a problem, its first (the mod's and the game's,
    /// in path order, a file at <c>mod/info</c> among them), then the data's problem. A check that fails for another reason
    /// is a problem too ("its check failed: …"), never an exception. Nothing is written.
    /// </summary>
    public static ModReport Check(string file, IReadOnlyList<Mount> game, RecordTypes kinds)
    {
        // The plain check: every record read and checked for this mod alone (the reference the shortcuts of a
        // ModChecker are tested against).
        using var checker = new ModChecker(game, kinds, ModShortcuts.None);
        return checker.Check(file);
    }

    /// <summary>Why a pack can't be opened, as the editor's Open says it: the pack's problem, "the file isn't there", or the system's message.</summary>
    internal static string OpenProblem(Exception problem) => problem switch
    {
        DataFileException data => data.Problem,
        FileNotFoundException or DirectoryNotFoundException => "the file isn't there",
        _ => problem.Message,
    };

    /// <summary>The game's record at <paramref name="path"/> (below the mod), or null for a file or a record the game's data can't give (which the editor shows unreadable and doesn't check).</summary>
    internal static object? GameRecord(VirtualFileSystem data, string path, RecordTypes kinds)
    {
        if (!data.IsRecord(path))
            return null;
        try
        {
            return data.Load(kinds, path);
        }
        catch (Exception problem) when (problem is DataFileException or RecordFormatException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// The kinds of the record entries the data shows, by path (the editor's lookup is its session's entries, the same); each
    /// question noted in the <see cref="DataReads"/> recordings running, as the file system's are.
    /// </summary>
    public sealed class KindLookup(Func<string, string?> kindAt) : IReferenceLookup
    {
        /// <summary>The kinds <paramref name="kinds"/> holds when it is asked.</summary>
        public KindLookup(IReadOnlyDictionary<string, string> kinds)
            : this(path => kinds.GetValueOrDefault(path))
        {
        }

        public string? KindAt(string path)
        {
            DataReads.NotePath(path);
            return kindAt(path);
        }
    }

    /// <summary>
    /// One entry of <paramref name="pack"/> read as the editor reads it when it opens a pack (M11-16, P24; the reasons in the
    /// words of the pack's dump, <see cref="PackDump"/>): a record of a kind <paramref name="kinds"/> knows, with its value; a
    /// file; or unreadable with why: its content damaged (it doesn't match its hash), a record whose binary form doesn't
    /// start as one, of a kind not known here, or that doesn't read as its kind (a newer version than the engine reads,
    /// damaged data, values its type refuses).
    /// </summary>
    public static PackEntryRead Read(PackFile pack, PackEntry entry, RecordTypes kinds)
    {
        byte[] content;
        try
        {
            content = pack.Read(entry);
        }
        catch (DataFileException problem)
        {
            return new PackEntryRead(entry, null, problem.Problem);
        }
        if (!entry.IsRecord)
            return new PackEntryRead(entry, null, null);
        string name;
        try
        {
            name = RecordSerializer.RootTypeName(content);
        }
        catch (RecordFormatException problem)
        {
            return new PackEntryRead(entry, null, $"not a readable record: {problem.Message}");
        }
        if (kinds.Find(name) is not { } type)
            return new PackEntryRead(entry, null, $"a record of type {name}, which isn't a record type known here");
        try
        {
            return new PackEntryRead(entry, RecordSerializer.FromBinary(type, content), null);
        }
        catch (Exception problem) when (problem is RecordFormatException or ArgumentException)
        {
            return new PackEntryRead(entry, null, $"not a readable {name} record: {problem.Message}");
        }
    }

    /// <summary>
    /// The problems of the record <paramref name="value"/> at <paramref name="path"/>: its kind's checks and its marks'
    /// (<see cref="RecordChecks.Check"/>, with <paramref name="data"/> and <paramref name="references"/> when given), then the
    /// rules only its path tells (<see cref="PathRules"/>). A check that fails (a kind's own check throwing: a bug, or an
    /// entry it reads that the data can't give) is the record's problem, in its words ("its check failed: …"), rather than
    /// the end of the checks.
    /// </summary>
    public static IReadOnlyList<RecordProblem> Problems(string path, object value, VirtualFileSystem? data = null, IReferenceLookup? references = null)
    {
        try
        {
            return [.. RecordChecks.Check(value, data, references), .. PathRules(path, value)];
        }
        catch (Exception problem) when (problem is not OutOfMemoryException)
        {
            return [new(RecordPath.Root, $"its check failed: {problem.Message}")];
        }
    }

    /// <summary>
    /// The rules outside the kinds' checks that only the entry's path tells (Docs/Editor.md, "How it works", step 5): a theme
    /// in the music's folder must hold the id its path stores (<see cref="MusicLibrary.Load"/>'s words); a record at
    /// <c>mod/info</c> must be a mod's info (<see cref="InfoProblem"/>); an entry has a name its kind can hold.
    /// </summary>
    public static IEnumerable<RecordProblem> PathRules(string path, object value)
    {
        if (value is ThemeSpec theme && path.StartsWith(MusicNames.Themes + "/", StringComparison.Ordinal)
            && MusicNames.FromPathName(path[(MusicNames.Themes.Length + 1)..]) is { } name && theme.Id != name)
            yield return new(RecordPath.Root.Field(nameof(ThemeSpec.Id)), $"the theme's id is '{theme.Id}', but its path holds '{name}' (a theme's path is made from its id)");
        if (NameProblem(path, value.GetType()) is { } unnamed)
            yield return new(RecordPath.Root, unnamed);
        if (path == ModInfo.Path && value is not ModInfo)
            yield return new(RecordPath.Root, InfoProblem(RecordTypes.NameOf(value.GetType())));
    }

    /// <summary>
    /// Why a record of <paramref name="type"/> can't be found by its name (the user's answer of 2026-12-23: the game passed over
    /// such an entry without a word): it lies in its kind's folder, and the kind's rule makes no such path. Asked of the kinds with a
    /// rule of their own and of the game's tables (<c>data/</c>), whose folders are read as they are; another kind's record
    /// (a model, a stylesheet) is asked for by its whole path, so it may lie in any folder below.
    /// </summary>
    static string? NameProblem(string path, Type type)
    {
        var kind = RecordShape.Of(type);
        return kind.Folder is { } folder && path.StartsWith(folder + "/", StringComparison.Ordinal) && kind.NameOf(path) is null
            && (kind.Rule != NameRule.Plain || folder.StartsWith(Tables, StringComparison.Ordinal))
            ? $"\"{path[(folder.Length + 1)..]}\" can't be a name in {folder}, where a name {kind.Rule.Names}" : null;
    }

    /// <summary>
    /// Why what a mod holds at <c>mod/info</c> isn't its info (the mod's name, author, version and description the game's mod
    /// list shows): a record of the kind <paramref name="kind"/>, or (null) a file. A mod's info that is there must read as
    /// the engine's <c>mod.info</c>; its other ways of not reading (damaged, a newer version, not a record) are those of any
    /// entry (<see cref="Read"/>).
    /// </summary>
    public static string InfoProblem(string? kind) =>
        $"a mod's info must be a mod.info record ({(kind is null ? "this is a file" : $"this is a {kind} record")})";

    /// <summary>The first problem at each path, in order (the manager's decision of 2026-11-06: the editor shows only it).</summary>
    public static IReadOnlyList<RecordProblem> FirstPerPath(IEnumerable<RecordProblem> problems)
    {
        var seen = new HashSet<RecordPath>();
        return [.. problems.Where(p => seen.Add(p.Path))];
    }

    /// <summary>
    /// One record checked: its own problems (<paramref name="own"/> when they are known), what checking it with
    /// <paramref name="data"/> and its references resolved by <paramref name="references"/> (<see cref="Problems"/>) adds to
    /// them (the same path and words being the same problem), and what that check asked. <paramref name="oneWalk"/>: a check
    /// that didn't use the data (<see cref="DataReads.UsedTheData"/>) gave the record's own problems, so it isn't checked
    /// alone again.
    /// </summary>
    public static RecordResult CheckRecord(string path, object value, VirtualFileSystem? data, IReferenceLookup? references,
        IReadOnlyList<RecordProblem>? own = null, bool oneWalk = false)
    {
        var with = DataReads.During(() => Problems(path, value, data, references), out var reads);
        own ??= oneWalk && !reads.UsedTheData ? with : Problems(path, value);
        return new RecordResult(own, Without(with, own), reads);
    }

    /// <summary>
    /// The checks across records (the editor's, a pause after the last change, P17; the mod check's), one record at a time:
    /// <paramref name="check"/> reads the record at each of <paramref name="paths"/> (by its index, in order), checks it with
    /// the data and lets it go, so that no more than the record being checked is held (a pack's records take several times
    /// its size once read; all of the game's at once took 6.8 GB with GM3 step 18's packs). It gives null for a record that
    /// can't be read: such a one is left out, and since a record's kind is known from its start alone until it is read in
    /// full, the records whose checks asked about it (<see cref="RecordResult.Reads"/>) are checked again without it
    /// (<paramref name="check"/> takes it out of the kinds its lookup gives). Then, with <paramref name="data"/> and while no
    /// record under <c>audio/</c> has a problem (or has no value: a draft that doesn't build), the game's music loading on
    /// the data (<see cref="Music"/>, or <paramref name="music"/>'s result when given: what only it refuses, a music folder
    /// holding another kind, a name the music's rule can't store, music without a theme order, a theme that doesn't
    /// compile with the data), its problem added to the record it names when that is one given with a value, else the
    /// data's problem.
    /// </summary>
    public static RecordsChecked CheckRecords(IReadOnlyList<string> paths, Func<int, RecordResult?> check, VirtualFileSystem? data, Func<DataFileException?>? music = null)
    {
        var results = new RecordResult?[paths.Count];
        var gone = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < results.Length; i++)
            if ((results[i] = check(i)) is null)
                gone.Add(paths[i]);
        if (gone.Count > 0)
            for (var i = 0; i < results.Length; i++)
                if (results[i]?.Reads?.Touches(gone) == true)
                    results[i] = check(i);
        return new RecordsChecked(results, data is null ? null : MusicProblem(paths, data, results, music));
    }

    /// <summary>The music's loading for <see cref="CheckRecords"/>: null when it loads or isn't tried, or its problem is a record's (added to it there).</summary>
    static string? MusicProblem(IReadOnlyList<string> paths, VirtualFileSystem data, RecordResult?[] results, Func<DataFileException?>? music)
    {
        for (var i = 0; i < results.Length; i++)
            if (results[i] is { } result && (!result.HasValue || result.HasProblems) && paths[i].StartsWith(MusicFolder, StringComparison.Ordinal))
                return null;
        if ((music is null ? Music(data) : music()) is not { } problem)
            return null;
        if (problem.Entry is { } path)
            for (var i = 0; i < results.Length; i++)
                if (paths[i] == path && results[i] is { HasValue: true } result)
                {
                    results[i] = result with { Added = [.. result.Added, new(RecordPath.Root, problem.Problem)] };
                    return null;
                }
        return problem.Message;
    }

    /// <summary>The game's music loading (<see cref="MusicLibrary.Load"/>) on <paramref name="data"/>: null when it loads, else its problem naming the pack and entry.</summary>
    public static DataFileException? Music(VirtualFileSystem data)
    {
        try
        {
            MusicLibrary.Load(data);
            return null;
        }
        catch (DataFileException problem)
        {
            return problem;
        }
    }

    /// <summary><paramref name="all"/> without the problems of <paramref name="some"/> (by path and words).</summary>
    public static IReadOnlyList<RecordProblem> Without(IReadOnlyList<RecordProblem> all, IReadOnlyList<RecordProblem> some)
    {
        var known = new HashSet<RecordProblem>(some);
        return [.. all.Where(p => !known.Contains(p))];
    }
}
