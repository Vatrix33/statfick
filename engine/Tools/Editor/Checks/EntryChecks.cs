using System.Runtime.CompilerServices;
using Statventure.Audio;
using Statventure.Editor.References;
using Statventure.Editor.Session;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Editor.Checks;

/// <summary>
/// The editor's checks of its entries (M11-12, P16, P17; Docs/Editor.md, "How it works", step 10). Each record entry
/// that builds shows the problems of two checks:
/// <list type="bullet">
/// <item><b>Its own</b>, run at every change of its draft (each commit, undo and redo; <see cref="EditorSession.AddCheck"/>):
/// its kind's checks and its marks' (limits, choices) on the value alone (<see cref="RecordChecks.Check"/> with no data
/// and no lookup), and the rule the music's loading keeps that only its path can tell (a theme's id against its path).</item>
/// <item><b>Across entries</b>, run for every record entry, the game's too, a pause after the last change (<see cref="Pause"/>;
/// <see cref="Run"/>, scheduled by the view's <see cref="ChecksPart"/>): the same with the data as the game would see it
/// after saving (<see cref="EditorSession.EditedData"/>) and the references resolved against the session's entries
/// (<see cref="SessionReferences"/>), and then, while no music entry has a problem, the game's own music loading
/// (<see cref="MusicLibrary.Load"/>) on that data, its first problem on the entry it names.</item>
/// </list>
/// What the second adds to the first (its cross-entry problems) stays shown after a commit until the next pause
/// replaces it (the manager's decision Q-B, 2026-11-07). Only the first problem at each path shows (the manager's
/// decision of 2026-11-06): the kind's own, in the words the game logs. Both checks are the engine's shared mod check's
/// (<see cref="ModCheck"/>, GM1-P13: <see cref="ModCheck.Problems"/>, <see cref="ModCheck.CheckRecords"/>), the one the
/// game runs on each mod at its start, so what the editor refuses to save the game leaves out.
/// </summary>
public sealed class EntryChecks
{
    /// <summary>How long after the last change the checks across entries run (P17), in milliseconds.</summary>
    public const double Pause = 200;

    readonly EditorSession _session;
    /// <summary>Each entry's own check of its last value (gone with the entry).</summary>
    readonly ConditionalWeakTable<EditorEntry, OwnResult> _own = [];
    /// <summary>What the last run found across entries besides each entry's own problems (entries with none left out).</summary>
    Dictionary<EditorEntry, IReadOnlyList<RecordProblem>> _cross = [];
    bool _running;

    sealed record OwnResult(object Value, string Path, IReadOnlyList<RecordProblem> Problems);

    internal EntryChecks(EditorSession session)
    {
        _session = session;
        session.EntryChanged += _ => Changed();
        session.EntriesChanged += change =>
        {
            Changed();
            // Its own check reads its path too (a theme's id): checked again at once.
            if (change.Kind == EntriesChangeKind.Renamed && change.Entry is { IsRecord: true } renamed)
                session.Recheck(renamed);
        };
        session.AddCheck(Shown);
    }

    /// <summary>Whether something changed since the checks across entries last ran (<see cref="Run"/> is due).</summary>
    public bool Pending { get; private set; }

    /// <summary>The checks across entries became due (the view starts its pause, <see cref="Pause"/>, again).</summary>
    public event Action? Due;

    /// <summary>
    /// A problem of the data as edited that no record entry can show (a file or an unreadable entry the game's music
    /// loading refuses; the session's entries that can't be mounted together, <see cref="EditorSession.EditedDataProblem"/>),
    /// as of the last <see cref="Run"/>; null when there is none. Saving (step 11) refuses while it is set, as for an
    /// entry with a problem.
    /// </summary>
    public string? DataProblem { get; private set; }

    /// <summary>The checks across entries ran (each entry whose problems changed was reported changed first).</summary>
    public event Action? Ran;

    void Changed()
    {
        if (_running)
            return;
        Pending = true;
        Due?.Invoke();
    }

    /// <summary>Runs the checks across entries if something changed since they last ran (saving asks first, step 11).</summary>
    public void RunPending()
    {
        if (Pending)
            Run();
    }

    /// <summary>
    /// The checks across entries, now: every record entry that builds checked with the data as edited and the
    /// session's references, then the game's music loading; each entry whose problems change is reported changed
    /// (<see cref="EditorSession.EntryChanged"/>). A game record listed unread is read when its turn comes and let go once
    /// it is checked (<see cref="ModCheck.CheckRecords"/>): an entry holds one afterwards only while it shows a problem or
    /// the session's changes touch what its check asked (it is checked again at every run), and those used or changed.
    /// </summary>
    public void Run()
    {
        Pending = false;
        _running = true;
        try
        {
            var data = _session.EditedData;
            var references = new ModCheck.KindLookup(new SessionReferences(_session).KindAt);
            var game = GameSideShortcut ? GameSide(data is not null) : null;
            var changedPaths = ChangedPaths();
            // Without the data the kinds the game's side looked up are the session's now: one found unreadable since is gone.
            if (data is null)
                changedPaths.UnionWith(_session.GameEntries().Where(e => e.Content == EntryContent.Unreadable).Select(e => e.Path));
            var entries = _session.Entries.Where(e => e.IsRecord).ToList();
            var touched = new HashSet<EditorEntry>();
            var result = ModCheck.CheckRecords([.. entries.Select(e => e.Path)], i => Check(entries[i], data, references, game, changedPaths, touched), data,
                game is null ? null : () => game.MusicFor(data!, changedPaths));
            var cross = new Dictionary<EditorEntry, IReadOnlyList<RecordProblem>>();
            for (var i = 0; i < entries.Count; i++)
                if (result.Records[i] is { HasValue: true } found)
                {
                    cross[entries[i]] = found.Added;
                    // (Its one problem the music's loading of it, found after it was let go.)
                    if (found.HasProblems && entries[i].IsUnread && _session.ReadForCheck(entries[i]) is { } value)
                        _session.HoldForCheck(entries[i], value);
                }
            DataProblem = data is null ? _session.EditedDataProblem : result.DataProblem;
            _cross = cross;
            // Reported when what it shows changes.
            var changed = _session.Entries.Where(e => e.Builds && !e.Problems.SequenceEqual(Shown(e, e.Build!.Value!))).ToList();
            foreach (var entry in changed)
                _session.Recheck(entry);
            foreach (var entry in entries)
                if (entry.Problems.Count == 0 && !touched.Contains(entry) && entry.LetGo())
                    _own.Remove(entry);
        }
        finally
        {
            _running = false;
        }
        Ran?.Invoke();
    }

    /// <summary>
    /// An entry's part of <see cref="Run"/>: a game entry the session doesn't change gets what its check over the game's packs
    /// found (<paramref name="game"/>) unless <paramref name="changed"/> touches what that asked (then it is among
    /// <paramref name="touched"/>); it and any other is checked with the data as edited. Null for one found unreadable.
    /// </summary>
    RecordResult? Check(EditorEntry entry, VirtualFileSystem? data, ModCheck.KindLookup references, GameChecks? game, HashSet<string> changed, HashSet<EditorEntry> touched)
    {
        var side = entry.Source == EntrySource.Game && !entry.IsChanged ? game : null;
        // (Left unread when the game's side shipped with its packs tells that it has no problems with the session's changes, Q196.)
        if (entry.IsUnread && side?.Shipped is not null && _session.ShippedClean(entry.Path, changed))
            return RecordResult.Clean;
        var known = side?.Known(entry);
        // (With the data, the kinds the game's side looked up are the game's as its packs were opened: a record found
        // unreadable since doesn't change what stands. Without it the plain run's, which reads every record first.)
        if (known is not null && !known.Reads!.Touches(changed))
            return known;
        // (One whose draft doesn't build has no value: it holds the music back.)
        if (!entry.IsUnread && !entry.Builds)
            return RecordResult.NoValue;
        if ((entry.IsUnread ? _session.ReadForCheck(entry) : entry.Build!.Value) is not { } value)
        {
            if (data is null)
                changed.Add(entry.Path);
            return null;
        }
        var own = Own(entry, value);
        known ??= side?.Check(entry, value, own);
        var stands = known is not null && !known.Reads!.Touches(changed);
        if (known is not null && !stands)
        {
            GameRechecked++;
            touched.Add(entry);
        }
        var result = stands ? known! : ModCheck.CheckRecord(entry.Path, value, data, references, own);
        if (entry.IsUnread && (result.HasProblems || touched.Contains(entry)))
            _session.HoldForCheck(entry, value);
        return result;
    }

    /// <summary>
    /// Whether the checks across entries take the game's side once (GM1 step 6b, the shared mod check's <c>ModChecker</c>
    /// shortcut): each game entry the session doesn't change checked with the data over the game's packs alone, once per
    /// pack opened, its questions to the data recorded (<see cref="DataReads"/>), and checked again with the data as edited
    /// only when the session's own entries (the open pack's, the new ones, the game's it changed) hold a path it asked
    /// about or one below a folder it listed; the music's loading the same way. While the session's entries can't be mounted
    /// together (no data as edited) the same without the data: each checked once with the game's kinds alone. Each entry's
    /// problems are what the plain run gives. On by default; the tests compare it with the plain run, which reads every
    /// game record again each time.
    /// </summary>
    internal bool GameSideShortcut { get; set; } = true;

    /// <summary>How many game entries were checked again with the data as edited since the session's checks began (tests).</summary>
    internal int GameRechecked { get; private set; }

    GameChecks? _game, _gameWithoutData;

    /// <summary>The game's side for the pack open now (made again when another pack is opened), with the game's data or without.</summary>
    GameChecks? GameSide(bool withData)
    {
        if (_session.Base is not { } over)
            return null;
        ref var side = ref withData ? ref _game : ref _gameWithoutData;
        if (side?.Over != over)
        {
            // The kinds of the game's record entries, shown or under the pack's (what the session's references give where
            // the session changes nothing).
            var kinds = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var entry in _session.GameEntries())
                if (entry.IsRecord && entry.Kind is { } kind)
                    kinds[entry.Path] = kind.Name;
            side = new GameChecks(over, withData, new ModCheck.KindLookup(kinds), withData ? _session.Shipped : null);
        }
        return side;
    }

    /// <summary>The paths where the data as edited and its references differ from the game's packs: every entry shown that isn't a game entry as the game has it.</summary>
    HashSet<string> ChangedPaths() =>
        new(_session.Entries.Where(e => e.Source != EntrySource.Game || e.IsChanged).Select(e => e.Path), StringComparer.Ordinal);

    /// <summary>
    /// The check of the game's entries under the entries <paramref name="ticked"/> for a Save As
    /// (<see cref="EditorSession.SaveAsProblems"/>), one at a time with the data and the kinds they give: an entry's problems in
    /// the order that check meets them (as what the data adds). One the ticked entries don't touch and that has no problems
    /// over the game's packs isn't read: the side shipped with them tells, or what a <see cref="Run"/> or a Save As's check
    /// before found (then what it asked about must read too). Null for one found unreadable. Without data (the ticked entries can't
    /// be mounted together) an entry is read only for what its row then shows, once.
    /// </summary>
    internal Func<EditorEntry, RecordResult?> Under(IReadOnlySet<string> ticked, VirtualFileSystem? data, ModCheck.KindLookup references)
    {
        var made = _game is null || _game.Over != _session.Base;
        var side = GameSideShortcut && data is not null ? GameSide(withData: true) : null;
        var unreadable = _session.GameEntries().Where(e => e.Content == EntryContent.Unreadable).Select(e => e.Path).ToHashSet(StringComparer.Ordinal);
        return Check;

        RecordResult? Check(EditorEntry entry)
        {
            if (GameSideShortcut && (_session.ShippedClean(entry.Path, ticked) || data is null && (_game?.Known(entry) ?? _gameWithoutData?.Known(entry)) is not null))
                return RecordResult.Clean;
            var known = side?.Known(entry);
            if (known is not null && Stands(known))
                return known;
            if ((entry.IsUnread ? _session.ReadForCheck(entry) : entry.Saved) is not { } value)
            {
                unreadable.Add(entry.Path);
                // (A side made here took its kinds before this one was found not to have one: the next run makes its own.)
                if (made)
                    _game = null;
                return null;
            }
            var own = Own(entry, value);
            if (entry.IsUnread && own.Count > 0)
                _session.HoldForCheck(entry, value);
            if (data is null)
                return RecordResult.Clean;
            if (known is null && side?.Check(entry, value, own) is { } found && Stands(found))
                return found;
            var problems = DataReads.During(() => ModCheck.Problems(entry.Path, value, data, references), out var reads);
            return new RecordResult([], problems, reads);
        }

        bool Stands(RecordResult found) => !found.HasProblems && !found.Reads!.Touches(ticked) && !found.Reads.Touches(unreadable);
    }

    /// <summary>
    /// The game's packs (the session's base) with the game's record kinds; each game entry's check over them (or, without the
    /// data, over the kinds alone), and the music's loading over them, once; the game's side shipped with them when there is
    /// one (Q196). It holds no record: a game entry the session doesn't change is always the record its pack holds.
    /// </summary>
    sealed class GameChecks(VirtualFileSystem over, bool withData, ModCheck.KindLookup lookup, GameCheckResults? shipped)
    {
        public VirtualFileSystem Over { get; } = over;
        public GameCheckResults? Shipped { get; } = shipped;
        readonly ConditionalWeakTable<EditorEntry, RecordResult> _results = [];
        DataReads? _musicReads;
        DataFileException? _music;

        /// <summary>What the check of <paramref name="entry"/> found, when it was made.</summary>
        public RecordResult? Known(EditorEntry entry) => _results.TryGetValue(entry, out var known) ? known : null;

        public RecordResult Check(EditorEntry entry, object value, IReadOnlyList<RecordProblem> own)
        {
            var result = ModCheck.CheckRecord(entry.Path, value, withData ? Over : null, lookup, own);
            _results.AddOrUpdate(entry, result);
            return result;
        }

        public DataFileException? MusicFor(VirtualFileSystem edited, IReadOnlySet<string> changed)
        {
            // (Shipped: the music loads over the game's packs alone.)
            if (Shipped is { } shipped)
                return shipped.Music.Touches(changed) ? ModCheck.Music(edited) : null;
            if (_musicReads is null)
                _music = DataReads.During(() => ModCheck.Music(Over), out _musicReads);
            return _musicReads.Touches(changed) ? ModCheck.Music(edited) : _music;
        }
    }

    /// <summary>The problems an entry shows (the session's check): its own, then those across entries of the last pause, the first at each path.</summary>
    IEnumerable<RecordProblem> Shown(EditorEntry entry, object value)
    {
        var own = Own(entry, value);
        return FirstPerPath(_cross.TryGetValue(entry, out var cross) ? own.Concat(cross) : own);
    }

    /// <summary>The entry's own check on its value (kept while the entry holds the value and the path is the same).</summary>
    IReadOnlyList<RecordProblem> Own(EditorEntry entry, object value)
    {
        if (_own.TryGetValue(entry, out var known) && ReferenceEquals(known.Value, value) && known.Path == entry.Path)
            return known.Problems;
        // The kind's checks and the marks' alone, and the path's rules (the shared check's, ModCheck.Problems).
        var problems = ModCheck.Problems(entry.Path, value);
        // (Not for a value read for a check: the table would hold it.)
        if (!entry.IsUnread)
            _own.AddOrUpdate(entry, new(value, entry.Path, problems));
        return problems;
    }

    /// <summary>The first problem at each path, in order (the manager's decision of 2026-11-06; the shared check's, <see cref="ModCheck.FirstPerPath"/>).</summary>
    public static IReadOnlyList<RecordProblem> FirstPerPath(IEnumerable<RecordProblem> problems) => ModCheck.FirstPerPath(problems);
}
