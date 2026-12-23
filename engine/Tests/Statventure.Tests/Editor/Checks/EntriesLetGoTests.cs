using System.Runtime.CompilerServices;
using Statventure.Audio;
using Statventure.Editor.Session;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Packs;
using Statventure.Tests.Records.Variants;

namespace Statventure.Tests.Editor.Checks;

/// <summary>
/// The editor's checks let go of each game record listed unread once it is checked (2026-12-22; Docs/Editor.md, "GM1 step
/// 6b"): counted while the checks across entries and Save As's run (<see cref="HeldRecords"/>), never more than the one being
/// checked, those the session's changes touch and those with a problem to show are in memory, with the game's side taken
/// once, plainly, and while the entries can't be mounted together. What the user has opened or changed is never let go
/// of, and every entry shows what it showed when each record was read first and held (<see cref="WholeInMemory"/>).
/// </summary>
public class EntriesLetGoTests
{
    static readonly string[] Everyone = [.. Enumerable.Range(0, 10).Select(i => $"game {i}")];

    /// <summary>A game of ten counted records (two ask the data for a path, two name a record) in a folder of its own, its side <paramref name="shipped"/> with it or not.</summary>
    static string Game(TempFolder folder, int refused = -1, bool shipped = false)
    {
        void Fill(PackWriter w)
        {
            for (var i = 0; i < 10; i++)
                w.AddRecord($"held/{i}", new Held { Name = $"game {i}", Asks = i is 2 or 7 ? "notes/asked" : "", Names = i is 3 or 8 ? "held/5" : "", Refused = i == refused });
        }
        var file = ModCheckTesting.Mod(folder, "game/data.pak", Fill);
        if (shipped)
        {
            var made = GameCheckResults.Make([Mount.Pack(file)], Held.Kinds);
            ModCheckTesting.Mod(folder, "game/data.pak", w =>
            {
                Fill(w);
                w.AddRecord(GameCheckResults.Path, made);
            });
        }
        return folder["game"];
    }

    static EditorSession Session(string packs, bool shortcut, Action<PackWriter>? mod = null)
    {
        var session = new EditorSession(new GameData(packs, false) { Types = Held.Kinds });
        session.Checks.GameSideShortcut = shortcut;
        session.Open(CheckTesting.Mod(mod ?? (w => w.Add("notes/x.json", "{}"u8))));
        return session;
    }

    static string[] Problems(EditorSession session) => [.. session.EntriesWithProblems.Select(e => $"{e.Path}: {string.Join("; ", e.Problems)}")];

    /// <summary>The entries shown that hold a record of the game's.</summary>
    static string[] Holding(EditorSession session) => [.. session.Entries.Where(e => e is { Source: EntrySource.Game, IsRecord: true, IsUnread: false }).Select(e => e.Path)];

    static HeldRecords Run(EditorSession session) => HeldRecords.During(session.Checks.Run);

    /// <summary>
    /// What the entries show is what checking every record's value with the data as edited gives when all are read first
    /// (an entry whose draft doesn't build shows its own).
    /// </summary>
    static void AsWhenAllWereHeld(EditorSession session)
    {
        using var over = new VirtualFileSystem(session.Base!.Mounts);
        var values = new SortedDictionary<string, object>(StringComparer.Ordinal);
        var kinds = new Dictionary<string, string>(StringComparer.Ordinal);
        var music = true;
        foreach (var entry in session.Entries.Where(e => e.IsRecord))
        {
            if (!entry.IsUnread && !entry.Builds)
                music &= !entry.Path.StartsWith("audio/", StringComparison.Ordinal);
            else if ((entry.IsUnread ? ModCheck.GameRecord(over, entry.Path, session.Types) : entry.Build!.Value) is { } value)
                values[entry.Path] = value;
            else
                continue;
            kinds[entry.Path] = entry.Kind!.Name;
        }
        var data = session.EditedData;
        var (found, dataProblem) = WholeInMemory.Problems(values, data, new ModCheck.KindLookup(kinds), music);
        Assert.Equal(found.Where(f => f.Value.Count > 0).Select(f => $"{f.Key}: {string.Join("; ", f.Value)}"), Problems(session).Where(p => values.ContainsKey(p[..p.IndexOf(':')])));
        Assert.Equal(data is null ? session.EditedDataProblem : dataProblem, session.Checks.DataProblem);
    }

    /// <summary>
    /// Nothing touched: each record is checked and let go, every entry unread again. The game's side taken once knows them at the
    /// next run (none is read); the plain run reads each again.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NoMoreThanTheRecordBeingCheckedIsHeld(bool shortcut)
    {
        using var folder = new TempFolder();
        using var session = Session(Game(folder), shortcut);
        var changed = new List<EditorEntry>();
        session.EntryChanged += changed.Add;
        var first = Run(session);
        Assert.Equal((10, 1), (first.Names.Count, first.Most));
        Assert.Empty(Holding(session));
        Assert.Empty(changed);
        AsWhenAllWereHeld(session);
        Assert.Equal(shortcut ? [] : Everyone, Run(session).Names);
        Assert.Empty(Holding(session));
    }

    /// <summary>
    /// The entries that can't be mounted together (no data as edited): the same, each record checked once with the kinds alone; in
    /// a game whose side is shipped with its packs too, as an installed one's is (it tells of the checks with the data).
    /// </summary>
    [Theory]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void WithoutTheDataAsEditedTheSame(bool shortcut, bool shipped)
    {
        using var folder = new TempFolder();
        using var session = Session(Game(folder, shipped: shipped), shortcut);
        Assert.Equal(shipped, session.Shipped is not null);
        var beside = session.Add("notes/x", RecordDraft.From(new Held { Name = "beside", Names = "held/nowhere" }));
        Assert.Null(session.EditedData);
        var first = Run(session);
        Assert.Equal((11, 1), (first.Names.Count, first.Most));
        Assert.Empty(Holding(session));
        Assert.Equal(["notes/x: no record at held/nowhere"], Problems(session));
        AsWhenAllWereHeld(session);
        Assert.Equal(shortcut ? 1 : 11, Run(session).Names.Count);
        // Mounted again: the checks with the data.
        session.Remove(beside);
        session.Checks.Run();
        Assert.Empty(Problems(session));
        AsWhenAllWereHeld(session);
    }

    /// <summary>The records the session's changes touch stay held while they do (they are checked again at every run), and are let go when nothing touches them any more.</summary>
    [Fact]
    public void TheRecordsTheChangesTouchAreHeldWhileTheyDo()
    {
        using var folder = new TempFolder();
        using var session = Session(Game(folder), shortcut: true);
        session.Checks.Run();
        var asked = session.Add("notes/asked", RecordDraft.From(new Held { Name = "asked" }));
        var touched = Run(session);
        Assert.Equal(["game 2", "game 7", "asked"], touched.Names);
        Assert.Equal(["held/2: notes/asked is there", "held/7: notes/asked is there"], Problems(session));
        Assert.Equal(["held/2", "held/7"], Holding(session));
        AsWhenAllWereHeld(session);
        Assert.Equal(["game 2", "game 7"], touched.Now);
        var draft = DraftOf(session, "held/2");
        session.Remove(asked);
        session.Checks.Run();
        Assert.Empty(Problems(session));
        Assert.Empty(Holding(session));
        Assert.Empty(touched.Now);
        // (Its draft too.)
        GC.Collect();
        Assert.False(draft.IsAlive);
        // Touched without a problem: the record two name changed.
        session.Use(session.At("held/5"));
        session.Commit(session.At("held/5"), RecordDraft.From(new Held { Name = "changed" }));
        session.Checks.Run();
        Assert.Empty(Problems(session));
        Assert.Equal(["held/3", "held/5", "held/8"], Holding(session));
        AsWhenAllWereHeld(session);
        session.Revert(session.At("held/5"));
        session.Checks.Run();
        Assert.Equal(["held/5"], Holding(session));
        // A game record changed itself: its check over the game's packs doesn't stand for it.
        session.Commit(session.At("held/5"), RecordDraft.From(new Held { Name = "changed", Names = "held/nowhere" }));
        session.Checks.Run();
        Assert.Equal(["held/5: no record at held/nowhere"], Problems(session));
        AsWhenAllWereHeld(session);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeakReference DraftOf(EditorSession session, string path) => new(session.At(path).Draft!);

    /// <summary>A record with a problem of its own is held, for its row and its form to show it, and reported changed once.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ARecordWithAProblemIsHeldAndReported(bool shortcut)
    {
        using var folder = new TempFolder();
        using var session = Session(Game(folder, refused: 4), shortcut);
        var changed = new List<string>();
        session.EntryChanged += e => changed.Add($"{e.Path}: {string.Join("; ", e.Problems)}");
        // (Each read once; its draft builds its record once more.)
        Assert.Equal(11, Run(session).Read);
        Assert.Equal(["held/4: refused"], Problems(session));
        Assert.Equal(["held/4"], Holding(session));
        Assert.Equal(["held/4: refused"], changed);
        session.Checks.Run();
        Assert.Equal(["held/4: refused"], changed);
        AsWhenAllWereHeld(session);
    }

    /// <summary>An entry shown, previewed or changed keeps its record, its draft and its history through every run, one a check held before it was used too.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void WhatTheUserOpenedOrChangedIsNeverLetGo(bool shortcut)
    {
        using var folder = new TempFolder();
        using var session = Session(Game(folder), shortcut);
        var (shown, used, edited, touched) = (session.At("held/0"), session.At("held/1"), session.At("held/4"), session.At("held/2"));
        session.Select(shown);
        Assert.True(session.Use(used));
        session.Use(edited);
        session.Commit(edited, RecordDraft.From(new Held { Name = "edited" }));
        // Changed and taken back: the game's again, its history kept.
        session.Undo(edited);
        Assert.False(edited.IsChanged);
        // Held by a check first (its problem), then opened.
        var asked = session.Add("notes/asked", RecordDraft.From(new Held { Name = "asked" }));
        session.Checks.Run();
        Assert.False(touched.IsUnread);
        session.Select(touched);
        var drafts = new[] { shown, used, edited, touched }.Select(e => (Entry: e, e.Draft, e.Saved)).ToList();
        session.Remove(asked);
        for (var run = 0; run < 2; run++)
        {
            session.Checks.Run();
            session.SaveAsProblems([], folder["subset.pak"]);
            Assert.Empty(Problems(session));
            Assert.All(drafts, d => Assert.Equal((false, true, true), (d.Entry.IsUnread, ReferenceEquals(d.Draft, d.Entry.Draft), ReferenceEquals(d.Saved, d.Entry.Saved))));
        }
        Assert.Equal(["held/0", "held/1", "held/2", "held/4"], Holding(session));
        Assert.True(edited.CanRedo);
        Assert.True(session.Redo(edited));
        Assert.Equal("edited", ((Held)edited.LastBuilt!).Name);
        // A held entry's first change, without its form: kept as well.
        var asks = session.Add("notes/asked", RecordDraft.From(new Held { Name = "asked" }));
        session.Checks.Run();
        var seven = session.At("held/7");
        Assert.False(seven.IsUnread);
        session.Commit(seven, RecordDraft.From(new Held { Name = "seven" }));
        session.Undo(seven);
        session.Remove(asks);
        session.Checks.Run();
        Assert.True(seven.CanRedo);
    }

    /// <summary>
    /// Save As's check: each record under the entries ticked read, checked and let go; with the game's side taken once, by a
    /// Save As's check or a run before, none is read again but those the ticked entries touch.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SaveAsHoldsNoMoreThanTheRecordBeingChecked(bool shortcut)
    {
        using var folder = new TempFolder();
        using var session = Session(Game(folder), shortcut);
        var asked = session.Add("notes/asked", RecordDraft.From(new Held { Name = "asked" }));
        IReadOnlyList<SaveProblem> found = [];
        HeldRecords SaveAs(params EditorEntry[] ticked) => HeldRecords.During(() => found = session.SaveAsProblems(ticked, folder["subset.pak"]));
        var none = SaveAs();
        Assert.Equal((10, 1), (none.Names.Count, none.Most));
        Assert.Empty(found);
        var ticked = SaveAs(asked);
        Assert.Equal((shortcut ? 3 : 11, 1), (ticked.Names.Count, ticked.Most));
        Assert.Equal(["held/2: notes/asked is there", "held/7: notes/asked is there"], found.Select(p => p.ToString()));
        Assert.Empty(Holding(session));
        session.Remove(asked);
        session.Checks.Run();
        Assert.Equal(shortcut ? 0 : 10, SaveAs().Names.Count);
        asked = session.Add("notes/asked", RecordDraft.From(new Held { Name = "asked" }));
        Assert.Equal(shortcut ? ["asked", "game 2", "game 7"] : ["asked", .. Everyone], SaveAs(asked).Names);
        Assert.Equal(["held/2: notes/asked is there", "held/7: notes/asked is there"], found.Select(p => p.ToString()));
        // Ticked entries that can't be mounted together: the data's problem alone.
        var file = session.At("notes/x.json");
        var beside = session.Add("notes/x", RecordDraft.From(new Held { Name = "beside", Refused = true }));
        var together = SaveAs(file, beside);
        Assert.Null(Assert.Single(found).Entry);
        Assert.Equal(shortcut ? [] : Everyone, together.Names);
        // The session's entries not mounted together either, and nothing found before: read once, for the run and each Save As after it.
        using var other = Session(folder["game"], shortcut);
        var one = other.Add("notes/x", RecordDraft.From(new Held { Name = "beside" }));
        other.Checks.Run();
        Assert.NotNull(other.Checks.DataProblem);
        var clash = HeldRecords.During(() => found = other.SaveAsProblems([other.At("notes/x.json"), one], folder["subset.pak"]));
        Assert.Null(Assert.Single(found).Entry);
        Assert.Equal(shortcut ? [] : Everyone, clash.Names);
        var alone = HeldRecords.During(() => found = other.SaveAsProblems([one], folder["subset.pak"]));
        Assert.Empty(found);
        Assert.Equal((11, 1), (alone.Names.Count, alone.Most));
        Assert.Equal(shortcut ? 1 : 11, HeldRecords.During(() => other.SaveAsProblems([one], folder["subset.pak"])).Names.Count);
    }

    /// <summary>
    /// Save As's check over a game record with a problem of its own: said each time, before a run and after, and its row shows
    /// it, reported once; one under the mod's own entry is said while that isn't ticked, and no row of it is reported.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SaveAsSaysAndShowsAGameRecordsOwnProblem(bool shortcut)
    {
        using var folder = new TempFolder();
        var packs = Game(folder, refused: 4);
        using var session = Session(packs, shortcut);
        var changed = new List<string>();
        session.EntryChanged += e => changed.Add($"{e.Path}: {string.Join("; ", e.Problems)}");
        foreach (var run in new[] { false, true, true })
        {
            if (run)
                session.Checks.Run();
            Assert.Equal(["held/4: refused"], session.SaveAsProblems([], folder["subset.pak"]).Select(p => p.ToString()));
            Assert.Equal(["held/4: refused"], Problems(session));
            Assert.Equal(["held/4: refused"], changed);
        }
        using var over = Session(packs, shortcut, w => w.AddRecord("held/4", new Held { Name = "mine" }));
        changed.Clear();
        over.EntryChanged += e => changed.Add(e.Path);
        Assert.Equal(["held/4: refused"], over.SaveAsProblems([], folder["subset.pak"]).Select(p => p.ToString()));
        Assert.Empty(over.SaveAsProblems([over.At("held/4")], folder["subset.pak"]));
        Assert.Empty(changed);
        Assert.Empty(Problems(over));
    }

    /// <summary>Save As's check with a file ticked where the game has a record: the records naming it have their problem; with entries that can't be mounted together, only that is said.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SaveAsWithAFileTickedOverAGameRecord(bool shortcut)
    {
        using var folder = new TempFolder();
        using var session = Session(Game(folder), shortcut, w =>
        {
            w.Add("held/5", "Not a record."u8);
            w.Add("notes/x.json", "{}"u8);
        });
        var beside = session.Add("notes/x", RecordDraft.From(new Held { Name = "beside" }));
        Assert.Equal(["held/3: no record at held/5", "held/8: no record at held/5"], session.SaveAsProblems([session.At("held/5")], folder["subset.pak"]).Select(p => p.ToString()));
        Assert.Null(Assert.Single(session.SaveAsProblems([session.At("held/5"), session.At("notes/x.json"), beside], folder["subset.pak"])).Entry);
    }

    /// <summary>In a game whose side is shipped with its packs Save As's check reads only what the ticked entries touch.</summary>
    [Fact]
    public void SaveAsReadsOnlyWhatIsTouchedWhenTheGamesSideIsShipped()
    {
        using var folder = new TempFolder();
        using var session = Session(Game(folder, shipped: true), shortcut: true);
        Assert.NotNull(session.Shipped);
        IReadOnlyList<SaveProblem> found = [];
        Assert.Empty(HeldRecords.During(() => found = session.SaveAsProblems([], folder["subset.pak"])).Names);
        Assert.Empty(found);
        var asked = session.Add("notes/asked", RecordDraft.From(new Held { Name = "asked" }));
        Assert.Equal(["asked", "game 2", "game 7"], HeldRecords.During(() => found = session.SaveAsProblems([asked], folder["subset.pak"])).Names);
        Assert.Equal(["held/2: notes/asked is there", "held/7: notes/asked is there"], found.Select(p => p.ToString()));
    }

    /// <summary>
    /// The same game, a pack of it damaged since: a record Save As's check finds damaged changes nothing for one a run
    /// checked before that names it (what it found over the game's packs stands), as before each record was let go.
    /// </summary>
    [Fact]
    public void WhatARunFoundStandsWhenSaveAsFindsARecordDamaged()
    {
        using var folder = new TempFolder();
        void Fill(PackWriter w)
        {
            w.AddRecord("held/a", new Held { Name = "a", Names = "held/d" });
            w.AddRecord("held/d", new Held { Name = "d", Asks = "notes/asked" });
        }
        var file = ModCheckTesting.Mod(folder, "game/data.pak", Fill);
        var made = GameCheckResults.Make([Mount.Pack(file)], Held.Kinds);
        ModCheckTesting.Mod(folder, "game/data.pak", w =>
        {
            Fill(w);
            w.AddRecord(GameCheckResults.Path, made);
        });
        ModCheckTesting.DamageEnd(file, "held/d");
        using var session = Session(folder["game"], shortcut: true);
        Assert.NotNull(session.Shipped);
        session.Use(session.At("held/a"));
        session.Checks.Run();
        Assert.Empty(Problems(session));
        var asked = session.Add("notes/asked", RecordDraft.From(new Held { Name = "asked" }));
        session.SaveAsProblems([asked], folder["subset.pak"]);
        Assert.Equal(EntryContent.Unreadable, session.At("held/d").Content);
        session.Checks.Run();
        Assert.Empty(Problems(session));
    }

    /// <summary>
    /// A game record damaged past its start is unreadable from its turn on, its row reported once; a record naming it has its problem in
    /// the plain run and without the data as edited, a mod's own always, and Save As's check the same.
    /// </summary>
    [Fact]
    public void ARecordFoundDamagedWhenItsTurnComesIsGoneForThoseCheckedBeforeIt()
    {
        using var folder = new TempFolder();
        var packs = Game(folder);
        ModCheckTesting.DamageEnd(folder["game/data.pak"], "held/5");
        string[] named = ["held/3: no record at held/5", "held/8: no record at held/5"];
        void Mod(PackWriter w)
        {
            w.AddRecord("a/mine", new Held { Name = "mine", Names = "held/5" });
            w.Add("notes/x.json", "{}"u8);
        }
        foreach (var shortcut in new[] { true, false })
        {
            using var session = Session(packs, shortcut, Mod);
            var changed = new List<string>();
            session.EntryChanged += e => changed.Add($"{e.Path}: {e.Content}");
            // Save As's check first (it reads each): the damaged one's row, then the problems.
            Assert.Equal(["a/mine: no record at held/5", .. named], session.SaveAsProblems([session.At("a/mine")], folder["subset.pak"]).Select(p => p.ToString()));
            Assert.Equal(["held/5: Unreadable"], changed);
            Assert.StartsWith("the content doesn't match its hash", session.At("held/5").Reason);
            Assert.False(session.At("held/5").IsUnread);
            session.Checks.Run();
            Assert.Equal(["a/mine: no record at held/5", .. named], Problems(session));
            Assert.Equal(1, changed.Count(c => c == "held/5: Unreadable"));
            Assert.False(session.At("held/5").IsUnread);
        }
        foreach (var shortcut in new[] { true, false })
        {
            using var session = Session(packs, shortcut, Mod);
            // The checks first. (With the game's side taken once its kinds are as its packs were opened: a game record naming the
            // damaged one shows nothing, as before each record was let go.)
            session.Checks.Run();
            Assert.Equal(["a/mine: no record at held/5", .. shortcut ? [] : named], Problems(session));
            Assert.Equal(EntryContent.Unreadable, session.At("held/5").Content);
            Assert.Equal(["a/mine: no record at held/5", .. named], session.SaveAsProblems([session.At("a/mine")], folder["subset.pak"]).Select(p => p.ToString()));
        }
        foreach (var shortcut in new[] { true, false })
        {
            using var session = Session(packs, shortcut, Mod);
            session.Add("notes/x", RecordDraft.From(new Held { Name = "beside" }));
            Assert.Null(session.EditedData);
            foreach (var _ in new[] { 1, 2 })
            {
                session.Checks.Run();
                Assert.Equal(["a/mine: no record at held/5", .. named], Problems(session));
                AsWhenAllWereHeld(session);
            }
        }
    }

    /// <summary>The music's loading refusing a game record that was let go: the record is read again and shows it.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AProblemOfTheMusicsOnAGameRecordShowsOnIt(bool shortcut)
    {
        using var folder = new TempFolder();
        ModCheckTesting.Mod(folder, "game/audio.pak", w =>
        {
            w.AddRecord("audio/rooms/cave", new RoomSpec(3, 0.75, 0.25));
            w.AddRecord("audio/rooms/hall", new RoomSpec(1.5, 0.25, 0.5));
        });
        using var session = Session(folder["game"], shortcut);
        var changed = new List<EditorEntry>();
        session.EntryChanged += changed.Add;
        session.Checks.Run();
        Assert.Equal(["audio/rooms/cave: there is music in the data but no theme order ('audio/theme-order')"], Problems(session));
        Assert.Equal(["audio/rooms/cave"], Holding(session));
        Assert.Equal([session.At("audio/rooms/cave")], changed);
        Assert.Null(session.Checks.DataProblem);
        AsWhenAllWereHeld(session);
        // A room of the mod's that doesn't build holds the music back.
        session.Add("audio/rooms/new", RecordDraft.Blank(typeof(RoomSpec)));
        session.Checks.Run();
        Assert.True(session.At("audio/rooms/cave").IsUnread);
        AsWhenAllWereHeld(session);
    }
}
