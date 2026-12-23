using Statventure.Records;

namespace Statventure.Packs;

/// <summary>The shortcuts a <see cref="ModChecker"/> takes (each gives exactly the plain check's results).</summary>
[Flags]
internal enum ModShortcuts
{
    /// <summary>The plain check: every record of the data read and checked for each mod (<see cref="ModCheck.Check"/>).</summary>
    None = 0,
    /// <summary>The game's own records checked alone (without data) once per checker, not once per mod (each read again for every mod: none is kept).</summary>
    GameOnce = 1,
    /// <summary>
    /// A game record checked with the data (and the music loaded) once, over the game's data alone, its questions to the
    /// data recorded (<see cref="DataReads"/>); checked again with a mod only when the mod holds a path it read, or one
    /// below a folder it listed. Takes the game's side as <see cref="GameOnce"/> does.
    /// </summary>
    Independent = 2,
    /// <summary>
    /// A record checked with the data first, recorded; when that check didn't use the data (<see cref="DataReads.UsedTheData"/>)
    /// its problems are its problems alone too, so it isn't checked alone again (one walk of it, not two).
    /// </summary>
    OneWalk = 4,
    /// <summary>
    /// The game's side taken from the game's data when it ships it, made over the same data (<see cref="GameCheckResults"/>,
    /// the user's Q196): no game record read until a mod holds a path it asked about (then read and checked with the mod's
    /// data, as <see cref="Independent"/> does); with <see cref="Independent"/> only.
    /// </summary>
    Shipped = 8,
    All = GameOnce | Independent | OneWalk | Shipped,
}

/// <summary>
/// The shared mod check (<see cref="ModCheck"/>; GM1-P13, the user's Q4) for several mods over the same game's data (GM1 step
/// 6b; the manager's decision of 2026-11-14 after the user kept the full check, Q27): each mod gets exactly the problems
/// <see cref="ModCheck.Check"/> gives it, in the same order and words, while the game's side is done once: the game's
/// records read and checked alone once (<c>GameOnce</c>), and each checked with the game's data once, recording what it
/// asked the data (the paths it read or asked about, the folders it listed, the kinds the references looked up), so that
/// for a mod it is checked again with the mod's data only when the mod holds one of those paths or a path below one of
/// those folders (<c>Independent</c>); the music's loading the same way. A check is a function of its value and of what it
/// asks the data (the engine's and the data library's are), so a record whose questions the mod doesn't touch gets the
/// same answers and the same problems. A record whose check with the data never used it (never asked for the data or the
/// lookup, nothing read) has the same problems alone, so it is walked once, not twice (<c>OneWalk</c>). The game's mounts
/// are mounted once, at the first mod (when they can't be, every mod is checked plainly, as <see cref="ModCheck.Check"/>
/// would). When the game's data ships its side (<see cref="GameCheckResults"/>, the user's Q196 of 2026-12-14: reading and
/// checking every game record at a start with a mod took 4.7 s with the forged items' packs and 8.1 s with four of the
/// armour's twelve) and it was made over the same data, that is the game's side (<c>Shipped</c>): a game record is read
/// only when a mod touches what it asked; else every game record is read and checked as above, one held at a time, and read
/// again when a mod touches what it asked (those stay, for the mods after it). One checker per mount of the game's data
/// (the game's filter makes one each time the engine mounts the mods); not for use from several threads.
/// </summary>
public sealed class ModChecker : IDisposable
{
    readonly IReadOnlyList<Mount> _game;
    readonly RecordTypes _kinds;
    GameSide? _side;
    bool _sideTried, _disposed;

    /// <summary>A checker of mods over <paramref name="game"/> (the mounts the mods go over), their kinds <paramref name="kinds"/>, with every shortcut.</summary>
    public ModChecker(IReadOnlyList<Mount> game, RecordTypes kinds)
        : this(game, kinds, ModShortcuts.All)
    {
    }

    internal ModChecker(IReadOnlyList<Mount> game, RecordTypes kinds, ModShortcuts shortcuts)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(kinds);
        _game = [.. game];
        _kinds = kinds;
        Shortcuts = shortcuts;
    }

    /// <summary>The shortcuts it takes.</summary>
    internal ModShortcuts Shortcuts { get; }

    /// <summary>How many game records were checked again with a mod's data since the checker was made (tests).</summary>
    internal int Rechecked { get; private set; }

    /// <summary>How many records were walked once only (their check with the data didn't use it) since the checker was made (tests).</summary>
    internal int WalkedOnce { get; private set; }

    /// <summary>Whether the game's side is the one the game's data ships (<see cref="ModShortcuts.Shipped"/>), once a mod was checked (tests).</summary>
    internal bool TookShipped { get; private set; }

    /// <summary>How many game records were read since the checker was made (tests).</summary>
    internal int GameRead { get; private set; }

    bool Has(ModShortcuts shortcut) => (Shortcuts & shortcut) != 0;

    /// <summary>The mod in <paramref name="file"/> checked alone over the game's data: <see cref="ModCheck.Check"/>'s report, exactly.</summary>
    public ModReport Check(string file)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        file = Path.GetFullPath(file);
        PackFile pack;
        try
        {
            pack = PackFile.Open(file);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            // (An entry the pack's index names, when the index refuses one.)
            return new ModReport(file, null, [new ModProblem((problem as DataFileException)?.Entry, ModCheck.OpenProblem(problem))]);
        }
        using (pack)
        {
            ModInfo? info = null;
            try
            {
                var reads = pack.Entries.Select(entry => ModCheck.Read(pack, entry, _kinds)).ToList();
                info = reads.FirstOrDefault(r => r.Entry.Path == ModInfo.Path)?.Record as ModInfo;
                var unreadable = reads.Where(r => r.Problem is not null).Select(r => new ModProblem(r.Entry.Path, r.Problem!)).ToList();
                if (unreadable.Count > 0)
                    return new ModReport(file, info, unreadable);
                return new ModReport(file, info, Checked(file, reads));
            }
            catch (Exception problem) when (problem is not OutOfMemoryException)
            {
                // (A file that can't be read on, the system's error; anything else that throws.)
                return new ModReport(file, info, [new ModProblem(null, $"its check failed: {problem.Message}")]);
            }
        }
    }

    /// <summary>
    /// The record checks of a mod whose entries all read: the data the game would see with it, every record it shows
    /// checked, one game record read at a time and let go once it is checked (<see cref="ModCheck.CheckRecords"/>).
    /// </summary>
    List<ModProblem> Checked(string file, List<PackEntryRead> reads)
    {
        // The game's side first: when the game's data can't be mounted alone, the mod is checked plainly (with the mod over
        // it, that is the data's problem below).
        var side = Side();
        VirtualFileSystem data;
        try
        {
            data = new VirtualFileSystem([.. _game, Mount.Pack(file)]);
        }
        catch (DataFileException problem)
        {
            // The mod can't be mounted over the game's data (the editor's "entries that can't be mounted together").
            return [new ModProblem(null, problem.Message)];
        }
        using (data)
        {
            var mine = reads.ToDictionary(r => r.Entry.Path, StringComparer.Ordinal);
            var changed = new HashSet<string>(mine.Keys, StringComparer.Ordinal);
            // (A shipped game record of a kind not known here differs from the side's view as a mod's entry would.)
            if (side is not null)
                changed.UnionWith(side.Unknown);
            // The kinds of the records the data shows: the mod's own (on top) and the game's below. (A game path the game's
            // data gives no record at, a file or one it can't read, isn't checked.)
            var kindsAt = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (path, read) in mine)
                if (read.Record is { } value)
                    kindsAt[path] = RecordTypes.NameOf(value.GetType());
            foreach (var (path, kind) in side?.Records.Select(r => (r.Key, (string?)r.Value.Kind)) ?? GameCheckResults.KindsOf(data, _game, _kinds, leaveOut: mine.ContainsKey))
                if (kind is not null && !mine.ContainsKey(path))
                    kindsAt[path] = kind;
            var lookup = new ModCheck.KindLookup(kindsAt);
            List<string> paths = [.. data.List().Where(kindsAt.ContainsKey)];
            var result = ModCheck.CheckRecords(paths, i => Check(paths[i]), data,
                side is not null && Has(ModShortcuts.Independent) ? () => Music(side, data, changed) : null);
            var problems = new List<ModProblem>();
            for (var i = 0; i < paths.Count; i++)
                if (result.Records[i] is { HasProblems: true } found)
                    problems.Add(new ModProblem(paths[i], ModCheck.FirstPerPath([.. found.Own, .. found.Added])[0].ToString()));
            // A file where a mod keeps its info (a record of another kind there is a path rule).
            if (mine.TryGetValue(ModInfo.Path, out var info) && info.IsFile)
            {
                var at = problems.FindIndex(p => string.CompareOrdinal(p.Entry, ModInfo.Path) > 0);
                problems.Insert(at < 0 ? problems.Count : at, new ModProblem(ModInfo.Path, ModCheck.InfoProblem(null)));
            }
            if (result.DataProblem is { } dataProblem)
                problems.Add(new ModProblem(null, dataProblem));
            return problems;

            RecordResult? Check(string path)
            {
                if (mine.TryGetValue(path, out var read))
                    return Counted(ModCheck.CheckRecord(path, read.Record!, data, lookup, oneWalk: Has(ModShortcuts.OneWalk)));
                if (side is null)
                    return GameCheckResults.CheckOne(data, path, kindsAt, lookup, _kinds, oneWalk: false);
                var game = side.Records[path];
                // The mod touches nothing its check over the game's data asked: that check stands (Independent), and the
                // record isn't read. Else it is checked with the mod's data, its own problems known.
                if (Has(ModShortcuts.Independent))
                {
                    if (!game.Result.Reads!.Touches(changed))
                        return game.Result;
                    Rechecked++;
                }
                if (ValueOf(side, path, game) is { } value)
                    return ModCheck.CheckRecord(path, value, data, lookup, own: game.Result.Own);
                kindsAt.Remove(path);
                return null;
            }
        }
    }

    /// <summary>A result with <see cref="WalkedOnce"/> kept (<c>OneWalk</c>).</summary>
    RecordResult Counted(RecordResult result)
    {
        if (Has(ModShortcuts.OneWalk) && !result.Reads!.UsedTheData)
            WalkedOnce++;
        return result;
    }

    /// <summary>
    /// A game record's value for a mod that touches what its check asked, kept for the mods after it (<c>Independent</c>); without
    /// that shortcut every mod has every record checked, so none is kept. Null when it can't be read.
    /// </summary>
    object? ValueOf(GameSide side, string path, GameRecord game)
    {
        if (game.Touched is { } value)
            return value;
        GameRead++;
        value = ModCheck.GameRecord(side.Data, path, _kinds);
        if (Has(ModShortcuts.Independent))
            game.Touched = value;
        return value;
    }

    /// <summary>The music's loading with a mod's data: over the game's data alone (once, recording its questions) unless the mod touches them.</summary>
    DataFileException? Music(GameSide side, VirtualFileSystem data, IReadOnlySet<string> changed)
    {
        if (side.MusicReads is null)
        {
            side.Music = DataReads.During(() => ModCheck.Music(side.Data), out var reads);
            side.MusicReads = reads;
        }
        return side.MusicReads.Touches(changed) ? ModCheck.Music(data) : side.Music;
    }

    /// <summary>The game's side, made at the first mod when a shortcut is taken; null without one, or when the game's data can't be mounted alone (then every mod is checked plainly).</summary>
    GameSide? Side()
    {
        if (Shortcuts == ModShortcuts.None || _sideTried)
            return _side;
        _sideTried = true;
        VirtualFileSystem? data = null;
        try
        {
            data = new VirtualFileSystem(_game);
            if (Has(ModShortcuts.Shipped) && Has(ModShortcuts.Independent) && GameCheckResults.Load(data, _game) is { } shipped)
            {
                // Each game record as its check over the game's data left it, read when a mod touches what it asked. One of a
                // kind not known here can't be read here (the plain side leaves it out): left out, and its path counted as
                // changed by every mod (what asked about it is checked again, without it).
                var known = new Dictionary<string, GameRecord>(StringComparer.Ordinal);
                var unknown = new HashSet<string>(StringComparer.Ordinal);
                foreach (var (path, kind) in shipped.Kinds)
                {
                    if (_kinds.Find(kind) is null)
                    {
                        unknown.Add(path);
                        continue;
                    }
                    var record = shipped.Find(path)!;
                    known[path] = new GameRecord(kind, new RecordResult(record.OwnProblems(), record.AddedProblems(), record.Reads.Recorded()));
                }
                _side = new GameSide(data, known)
                {
                    Music = null,
                    MusicReads = shipped.Music.Recorded(),
                    Unknown = unknown,
                };
                TookShipped = true;
                return _side;
            }
            // Made as the shipped one is, one record held at a time.
            var kindsAt = GameCheckResults.KindsOf(data, _game, _kinds, leaveOut: _ => false).Where(k => k.Kind is not null).ToDictionary(k => k.Path, k => k.Kind!, StringComparer.Ordinal);
            List<string> paths = [.. kindsAt.Keys];
            var results = GameCheckResults.Check(data, paths, kindsAt, new ModCheck.KindLookup(kindsAt), _kinds, Has(ModShortcuts.OneWalk));
            var records = new Dictionary<string, GameRecord>(StringComparer.Ordinal);
            for (var i = 0; i < paths.Count; i++)
                if (results[i] is { } result)
                {
                    GameRead++;
                    records[paths[i]] = new GameRecord(kindsAt[paths[i]], Counted(result));
                }
            _side = new GameSide(data, records);
        }
        catch (Exception problem) when (problem is not OutOfMemoryException)
        {
            data?.Dispose();
            _side = null;
        }
        return _side;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _side?.Data.Dispose();
    }

    /// <summary>The game's data alone and its records; the music's loading over it once done.</summary>
    sealed class GameSide(VirtualFileSystem data, Dictionary<string, GameRecord> records)
    {
        public VirtualFileSystem Data { get; } = data;
        public Dictionary<string, GameRecord> Records { get; } = records;
        public DataFileException? Music { get; set; }
        public DataReads? MusicReads { get; set; }
        /// <summary>The paths of shipped game records of kinds not known here (none for a side read from the data).</summary>
        public IReadOnlySet<string> Unknown { get; init; } = new HashSet<string>();
    }

    /// <summary>A record of the game's data: its kind, its check over the game's data alone (its own problems, what that added and what it asked), and its value once a mod touched what it asked.</summary>
    sealed class GameRecord(string kind, RecordResult result)
    {
        public string Kind { get; } = kind;
        public RecordResult Result { get; } = result;
        public object? Touched { get; set; }
    }
}
