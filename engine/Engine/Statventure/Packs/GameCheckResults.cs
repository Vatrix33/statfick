using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Statventure.Records;

namespace Statventure.Packs;

/// <summary>What a check asked the game's data (<see cref="DataReads"/> as recorded; <see cref="GameCheckResults"/>).</summary>
[Record("mod.game-reads", 1)]
public sealed record GameReads
{
    /// <summary>The paths read or asked about (the reference lookup's too), in ordinal order.</summary>
    [Field(1)] public string[] Paths { get; init; } = [];

    /// <summary>The folders listed, in ordinal order ("" for every path).</summary>
    [Field(2)] public string[] Folders { get; init; } = [];

    /// <summary>Whether it asked for something that depends on every path (the mounts).</summary>
    [Field(3)] public bool Everything { get; init; }

    internal DataReads Recorded() => DataReads.Recorded(Paths, Folders, Everything);

    /// <summary>Whether entries added, replaced or taken away at <paramref name="changed"/> could change what was asked (<see cref="DataReads.Touches"/>).</summary>
    public bool Touches(IReadOnlySet<string> changed) => Recorded().Touches(changed);

    internal static GameReads Of(DataReads reads) => new()
    {
        Paths = [.. reads.Paths.Order(StringComparer.Ordinal)],
        Folders = [.. reads.Folders.Order(StringComparer.Ordinal)],
        Everything = reads.Everything,
    };
}

/// <summary>A problem a game record's check gives (<see cref="RecordProblem"/>): where in the record, step by step, and what.</summary>
[Record("mod.game-problem", 1)]
public sealed record GameProblem
{
    /// <summary>
    /// The steps from the record's root (none for the root): a field as <c>.</c> and its JSON name, a list's element as
    /// <c>#</c> and its index, a map's value as <c>=</c> and its key's text.
    /// </summary>
    [Field(1)] public string[] At { get; init; } = [];

    /// <summary>The problem in words.</summary>
    [Field(2)] public string Message { get; init; } = "";

    internal RecordProblem Problem()
    {
        var at = RecordPath.Root;
        foreach (var step in At)
            at = step.Length == 0 ? throw Unknown(step) : step[0] switch
            {
                '.' => at.Field(step[1..]),
                '#' => at.Index(int.Parse(step.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture)),
                '=' => at.Key(step[1..]),
                _ => throw Unknown(step),
            };
        return new RecordProblem(at, Message);
    }

    static RecordFormatException Unknown(string step) => new($"a problem's step \"{step}\" is none of a field, an element or a key");

    internal static GameProblem Of(RecordProblem problem) => new()
    {
        At = [.. problem.Path.Segments.Select(s => s.Kind switch
        {
            RecordPathKind.Field => "." + s.Name,
            RecordPathKind.Index => "#" + s.Index.ToString(CultureInfo.InvariantCulture),
            _ => "=" + s.Name,
        })],
        Message = problem.Message,
    };
}

/// <summary>
/// One record of the game's data as its check over the game's data alone left it (<see cref="GameCheckResults"/>): kept
/// when the check asked the data something or found a problem (a record without one asked nothing and found none).
/// </summary>
[Record("mod.game-record", 1)]
public sealed record GameRecordResult
{
    /// <summary>The record's path.</summary>
    [Field(1)] public string Path { get; init; } = "";

    /// <summary>Its own problems (its check on the value alone).</summary>
    [Field(2)] public GameProblem[] Own { get; init; } = [];

    /// <summary>What its check with the game's data and the game's kinds adds to them.</summary>
    [Field(3)] public GameProblem[] Added { get; init; } = [];

    /// <summary>What that check asked the data.</summary>
    [Field(4)] public GameReads Reads { get; init; } = new();

    /// <summary>Its own problems as the checks give them.</summary>
    public IReadOnlyList<RecordProblem> OwnProblems() => GameCheckResults.Problems(Own);

    /// <summary>What the game's data adds, as the checks give it.</summary>
    public IReadOnlyList<RecordProblem> AddedProblems() => GameCheckResults.Problems(Added);

    /// <summary>
    /// Whether its check over data where entries were added, replaced or taken away at <paramref name="changed"/> (and the
    /// kinds there with them) has no problems, known without reading it: it had none over the game's data and nothing
    /// changed touches what it asked.
    /// </summary>
    public bool CleanWith(IReadOnlySet<string> changed) => Own.Length == 0 && Added.Length == 0 && !Reads.Touches(changed);
}

/// <summary>
/// The game's side of the mod check, made when the game's packs are built and shipped in them (the user's Q196,
/// 2026-12-14; Docs/Assets.md, "The mod check's game side, shipped"): every record of the game's data with its kind, its
/// check's results over the game's data alone (its own problems and what the data adds) and what that check asked the
/// data, and what the music's loading asked. The <see cref="ModChecker"/> takes it in place of reading and checking every
/// game record at the first mod: a game record is read, and checked with a mod's data, only when the mod holds a path it
/// asked about or one below a folder it listed, which is when its <c>Independent</c> shortcut checks one again (GM1 step
/// 6b). It is tied to the data it was made over by <see cref="Data"/>, a hash of the game's packs' names and indexes
/// (<see cref="DataOf"/>): when it is missing, doesn't read, or the data isn't the same, the checker reads and checks every
/// game record as before. Made only when every record of the game's data reads, the music loads (its problem would name
/// the pack's place on the machine) and no problem names a pack's place. Only the game's own data holds one
/// (<see cref="NotAPackKindAttribute"/>: the editor offers no New of it and refuses one imported).
/// </summary>
[Record("mod.game-results", 1)]
[NotAPackKind]
public sealed record GameCheckResults
{
    /// <summary>Where the game's data holds it (data.pak's <c>data/mods/game-results</c>).</summary>
    public const string Path = "data/mods/game-results";

    /// <summary>How much of a record's start <see cref="Make"/> reads for its kind (a longer type table: the whole record).</summary>
    const int HeadLength = 512;

    /// <summary>The hash of the game's data it was made over (<see cref="DataOf"/>), lowercase hexadecimal.</summary>
    [Field(1)] public string Data { get; init; } = "";

    /// <summary>Every record of the game's data (this one too) and its kind (a union's value: its subtype's), in path order.</summary>
    [Field(2)] public OrderedDictionary<string, string> Kinds { get; init; } = [];

    /// <summary>The records whose check asked the data something or found a problem, in path order.</summary>
    [Field(3)] public GameRecordResult[] Checked { get; init; } = [];

    /// <summary>What the music's loading asked the game's data (it loads: none is made otherwise).</summary>
    [Field(4)] public GameReads Music { get; init; } = new();

    /// <summary>
    /// The hash of the game's data that <paramref name="game"/> mounts, from the packs' names and indexes alone (nothing
    /// decoded): per pack in order, its file's name, then each entry's path, whether it is a record and its content's hash,
    /// <see cref="Path"/>'s entry left out; null when a mount isn't a pack (a loose folder: the dev setup's) or a pack
    /// doesn't open. A pack's bytes damaged under an index that is still whole are found when the entry is read.
    /// </summary>
    public static string? DataOf(IReadOnlyList<Mount> game)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var mount in game)
        {
            if (mount.Kind != MountKind.Pack)
                return null;
            hash.AppendData(Encoding.UTF8.GetBytes(System.IO.Path.GetFileName(mount.Path)));
            hash.AppendData([0xFF]);
            try
            {
                using var pack = PackFile.Open(mount.Path);
                foreach (var entry in pack.Entries)
                {
                    if (entry.Path == Path)
                        continue;
                    hash.AppendData(Encoding.UTF8.GetBytes(entry.Path));
                    hash.AppendData([0, entry.IsRecord ? (byte)1 : (byte)0]);
                    hash.AppendData(entry.Hash);
                }
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                return null;
            }
            hash.AppendData([0xFF]);
        }
        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    /// <summary>
    /// Makes the game's side over the data <paramref name="game"/> mounts (packs only), its records read with
    /// <paramref name="kinds"/>: each record checked over the game's data alone as the <see cref="ModChecker"/> checks it,
    /// what it asked recorded. One record is held at a time (each record's kind first, <see cref="KindsOf"/>). An
    /// <see cref="InvalidOperationException"/> when a record doesn't read, the music doesn't load, or a problem names a
    /// pack's place; an <see cref="ArgumentException"/> when a mount isn't a pack.
    /// </summary>
    public static GameCheckResults Make(IReadOnlyList<Mount> game, RecordTypes kinds)
    {
        var digest = DataOf(game) ?? throw new ArgumentException("the game's data isn't packs alone", nameof(game));
        using var data = new VirtualFileSystem(game);
        // The kinds first (what the checks' lookup gives); this record's too, as the game's data will hold it.
        var kindsAt = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (path, kind) in KindsOf(data, game, kinds, leaveOut: path => path == Path))
            kindsAt[path] = kind ?? throw Unreadable(path);
        kindsAt[Path] = RecordTypes.NameOf(typeof(GameCheckResults));
        var places = game.Select(m => System.IO.Path.GetFullPath(m.Path)).ToList();
        List<string> paths = [.. kindsAt.Keys.Where(path => path != Path)];
        var results = Check(data, paths, kindsAt, new ModCheck.KindLookup(kindsAt), kinds, oneWalk: true);
        var records = new List<GameRecordResult>();
        for (var i = 0; i < paths.Count; i++)
        {
            var (own, added, asked) = results[i] ?? throw Unreadable(paths[i]);
            if (own.Concat(added).FirstOrDefault(p => places.Exists(place => p.Message.Contains(place, StringComparison.Ordinal))) is { } placed)
                throw new InvalidOperationException($"the game's {paths[i]} has a problem naming a pack's place on this machine: {placed}");
            if (GameReads.Of(asked!) is var reads && (reads.Everything || reads.Paths.Length > 0 || reads.Folders.Length > 0 || own.Count > 0 || added.Count > 0))
                records.Add(new GameRecordResult { Path = paths[i], Own = [.. own.Select(GameProblem.Of)], Added = [.. added.Select(GameProblem.Of)], Reads = reads });
        }
        var music = DataReads.During(() => ModCheck.Music(data), out var musicReads);
        if (music is not null)
            throw new InvalidOperationException($"the game's music doesn't load: {music.Message}");
        var kindsInOrder = new OrderedDictionary<string, string>(kindsAt.Count, StringComparer.Ordinal);
        foreach (var (path, kind) in kindsAt)
            kindsInOrder.Add(path, kind);
        return new GameCheckResults { Data = digest, Kinds = kindsInOrder, Checked = [.. records], Music = GameReads.Of(musicReads) };

        static InvalidOperationException Unreadable(string path) => new($"the game's {path} doesn't read");
    }

    /// <summary>
    /// Every record <paramref name="data"/> shows, in path order, with its kind (null for one found not to read), but those
    /// <paramref name="leaveOut"/> accepts. A record in a pack of <paramref name="game"/> is known from its start (its type
    /// table's first type; not checked against its hash, so one damaged further on has a kind here and is found when it is
    /// read); a union's (its kind its value's subtype), one whose start doesn't tell and one in a loose folder from the
    /// whole record, read and let go.
    /// </summary>
    internal static IEnumerable<(string Path, string? Kind)> KindsOf(VirtualFileSystem data, IReadOnlyList<Mount> game, RecordTypes kinds, Func<string, bool> leaveOut)
    {
        var packs = new Dictionary<string, PackFile>(StringComparer.Ordinal);
        try
        {
            foreach (var file in game.Where(m => m.Kind == MountKind.Pack).Select(m => System.IO.Path.GetFullPath(m.Path)))
                if (!packs.ContainsKey(file))
                    packs[file] = PackFile.Open(file);
            foreach (var path in data.List())
                if (!leaveOut(path) && data.IsRecord(path))
                    yield return (path, packs.TryGetValue(System.IO.Path.GetFullPath(data.Origin(path)!), out var pack) && StartKind(pack, path, kinds) is { } kind
                        ? kind
                        : ModCheck.GameRecord(data, path, kinds) is { } value ? RecordTypes.NameOf(value.GetType()) : null);
        }
        finally
        {
            foreach (var pack in packs.Values)
                pack.Dispose();
        }
    }

    /// <summary>The kind a record's start tells; null when only the whole record can (a union, a type table longer than the start, a start that doesn't read or names a kind not known here).</summary>
    static string? StartKind(PackFile pack, string path, RecordTypes kinds)
    {
        if (pack.Find(path) is not { } entry)
            return null;
        try
        {
            var name = RecordSerializer.RootType(pack.ReadStart(entry, HeadLength)).Name;
            return kinds.Find(name) is { } type && !RecordShape.Of(type).IsUnion ? name : null;
        }
        catch (Exception problem) when (problem is RecordFormatException or DataFileException)
        {
            return null;
        }
    }

    /// <summary>
    /// The records at <paramref name="paths"/> checked over <paramref name="data"/> one at a time
    /// (<see cref="ModCheck.CheckRecords"/>), each read, checked and let go: the game's side, when it is made to be shipped and
    /// when a <see cref="ModChecker"/> finds none shipped.
    /// </summary>
    internal static IReadOnlyList<RecordResult?> Check(VirtualFileSystem data, IReadOnlyList<string> paths, IDictionary<string, string> kindsAt,
        ModCheck.KindLookup lookup, RecordTypes kinds, bool oneWalk) =>
        ModCheck.CheckRecords(paths, i => CheckOne(data, paths[i], kindsAt, lookup, kinds, oneWalk), data: null).Records;

    /// <summary>
    /// The record of <paramref name="data"/> at <paramref name="path"/> read, checked and let go; one that can't be read is
    /// null and gone from <paramref name="kindsAt"/>. An <see cref="InvalidOperationException"/> when its kind isn't the one
    /// given there (its start is read apart, unchecked).
    /// </summary>
    internal static RecordResult? CheckOne(VirtualFileSystem data, string path, IDictionary<string, string> kindsAt, ModCheck.KindLookup lookup, RecordTypes kinds, bool oneWalk)
    {
        if (ModCheck.GameRecord(data, path, kinds) is not { } value)
        {
            kindsAt.Remove(path);
            return null;
        }
        if (RecordTypes.NameOf(value.GetType()) is var kind && kind != kindsAt[path])
            throw new InvalidOperationException($"the game's {path} starts as {kindsAt[path]} but reads as {kind}");
        return ModCheck.CheckRecord(path, value, data, lookup, oneWalk: oneWalk);
    }

    /// <summary>
    /// The game's side shipped in <paramref name="data"/> (the data <paramref name="game"/> mounts), when it was made over
    /// that data; null when it is missing, doesn't read as one, or the data isn't the same (<see cref="DataOf"/>).
    /// </summary>
    public static GameCheckResults? Load(VirtualFileSystem data, IReadOnlyList<Mount> game)
    {
        try
        {
            if (!data.Exists(Path) || !data.IsRecord(Path) || data.Load(RecordTypes.Engine, Path) is not GameCheckResults results)
                return null;
            // (Its problems read back too, and its records are in path order, each once: else it doesn't read as one.)
            var checkedOnes = results.Checked;
            for (var i = 0; i < checkedOnes.Length; i++)
            {
                if (i > 0 && string.CompareOrdinal(checkedOnes[i - 1].Path, checkedOnes[i].Path) >= 0 || !results.Kinds.ContainsKey(checkedOnes[i].Path))
                    return null;
                _ = (Problems(checkedOnes[i].Own), Problems(checkedOnes[i].Added));
            }
            return results.Data == DataOf(game) ? results : null;
        }
        catch (Exception problem) when (problem is IOException or RecordFormatException or ArgumentException or FormatException or OverflowException)
        {
            return null;
        }
    }

    /// <summary>
    /// The results of the game's record at <paramref name="path"/> (one that asked nothing and found nothing: none and
    /// nothing), or null when the game's data has no record there.
    /// </summary>
    public GameRecordResult? Find(string path)
    {
        if (!Kinds.ContainsKey(path))
            return null;
        var at = Array.BinarySearch(Checked, new GameRecordResult { Path = path }, ByPath.Instance);
        return at >= 0 ? Checked[at] : new GameRecordResult { Path = path };
    }

    sealed class ByPath : IComparer<GameRecordResult>
    {
        public static readonly ByPath Instance = new();
        public int Compare(GameRecordResult? x, GameRecordResult? y) => string.CompareOrdinal(x!.Path, y!.Path);
    }

    /// <summary>The problems of a game record as <see cref="RecordProblem"/>s.</summary>
    internal static IReadOnlyList<RecordProblem> Problems(GameProblem[] problems) => [.. problems.Select(p => p.Problem())];
}
