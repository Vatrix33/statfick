using Statventure.Audio;
using Statventure.Editor.Session;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;
using Statventure.Tests.Packs;
using Statventure.Tests.Records;
using Statventure.Tests.Records.Variants;

namespace Statventure.Tests.Editor.Checks;

/// <summary>
/// The editor's checks across entries with the game's side taken once (GM1 step 6b; <c>EntryChecks.GameSideShortcut</c>):
/// after every change of a session every entry shows exactly what the plain run shows, and the data's problem is the same;
/// a game entry is checked again only when the session's own entries touch what its check asked the data about.
/// </summary>
public class EntryChecksGameSideTests
{
    /// <summary>
    /// Each entry's problems (path and words) and the data's problem, after a run with the shortcut and after a plain run
    /// (then a run with the shortcut again, which the session keeps).
    /// </summary>
    static void SameAsPlain(EditorSession session, string when)
    {
        session.Checks.GameSideShortcut = true;
        session.Checks.Run();
        var fast = Shown(session);
        session.Checks.GameSideShortcut = false;
        session.Checks.Run();
        var plain = Shown(session);
        session.Checks.GameSideShortcut = true;
        session.Checks.Run();
        Assert.True(plain.SequenceEqual(fast), $"{when}: plain [{string.Join(" | ", plain)}] but [{string.Join(" | ", fast)}]");
    }

    static List<string> Shown(EditorSession session) =>
        [.. session.Entries.Where(e => e.Problems.Count > 0).Select(e => $"{e.Path}: {string.Join("; ", e.Problems)}"), $"data: {session.Checks.DataProblem}"];

    [Fact]
    public void EveryChangeShowsWhatThePlainRunShows()
    {
        var theme = ModCheckTesting.GameRecord<ThemeSpec>("audio/themes/alder-vale");
        var instrumentPath = MusicNames.PathOf(MusicNames.Instruments, theme.Sections.Values.SelectMany(s => s.Layers ?? []).First(l => l.Type == "pad").Instrument!);
        var instrument = ModCheckTesting.GameRecord<InstrumentSpec>(instrumentPath);
        var order = ModCheckTesting.GameRecord<ThemeOrder>("audio/theme-order");
        using var session = CheckTesting.Session(w => w.AddRecord("audio/effects/chime", ModCheckTesting.Chime));
        SameAsPlain(session, "opened");
        Assert.Empty(session.EntriesWithProblems);
        // Nothing of the game's touched: no game entry checked again.
        Assert.Equal(0, session.Checks.GameRechecked);

        // An edit no game entry asks about (an effect: only the music lists them): still none.
        session.Change(session.At("audio/effects/chime"), "Level", 0.5);
        SameAsPlain(session, "the chime's level");
        Assert.Equal(0, session.Checks.GameRechecked);

        // The game's instrument the themes play changed in the session, made silent: the themes are refused, as in the
        // plain run, each checked again.
        session.Commit(session.At(instrumentPath), RecordDraft.From(instrument with { Voices = [] }));
        SameAsPlain(session, "the instrument silent");
        Assert.Contains(session.EntriesWithProblems, e => e.Path == "audio/themes/alder-vale");
        Assert.True(session.Checks.GameRechecked > 0);

        // Back as the game has it: nothing touched again, the problems gone.
        session.Commit(session.At(instrumentPath), RecordDraft.From(instrument));
        Assert.False(session.At(instrumentPath).IsChanged);
        SameAsPlain(session, "the instrument back");
        Assert.Empty(session.EntriesWithProblems);
        var rechecked = session.Checks.GameRechecked;
        session.Checks.Run();
        Assert.Equal(rechecked, session.Checks.GameRechecked);

        // A game entry changed in the session (the mod's copy of the theme order, naming a theme the data lacks).
        session.Commit(session.At("audio/theme-order"), RecordDraft.From(order with { Themes = [.. order.Themes, "nowhere"] }));
        SameAsPlain(session, "the order changed");
        Assert.Contains(session.EntriesWithProblems, e => e.Path == "audio/theme-order");

        // A new music entry that doesn't build (it holds the music back), then removed.
        var blank = session.Add("audio/rooms/new", RecordDraft.Blank(typeof(RoomSpec)));
        SameAsPlain(session, "a room that doesn't build");
        session.Remove(blank);
        SameAsPlain(session, "the room removed");
    }

    /// <summary>The music's loading refusing a file the mod puts in a folder it lists: the data's problem is the plain run's.</summary>
    [Fact]
    public void ADataProblemIsThePlainRunsToo()
    {
        using var session = CheckTesting.Session(w => w.Add("audio/rooms/echo", "Not a room."u8));
        SameAsPlain(session, "a file the music refuses");
        Assert.Contains("audio/rooms/echo", session.Checks.DataProblem);
    }

    /// <summary>
    /// A game of the tests' own whose records ask the data in several ways (<see cref="AsksData"/>: whether a path is there,
    /// a folder's paths two levels down, a record loaded, the mounts): the session's own entries added where they ask, a
    /// game entry one of them loads changed, and entries that can't be mounted together (no data as edited: the plain
    /// run's checks without the data, the game's side not used).
    /// </summary>
    [Fact]
    public void AGameAskingTheDataInAnyWayShowsWhatThePlainRunShows()
    {
        static AsksData Asks(string way, string at = "") => new() { Way = way, At = at };
        var game = CheckTesting.Mod(w =>
        {
            w.AddRecord("asks/exists", Asks("exists", "data/new"));
            w.AddRecord("asks/list", Asks("list", "deep"));
            w.AddRecord("asks/load", Asks("load", "targets/one"));
            w.AddRecord("asks/mounts", Asks("mounts"));
            // One the session never touches (its answer over the game's packs kept throughout).
            w.AddRecord("asks/elsewhere", Asks("exists", "elsewhere/x"));
            w.AddRecord("targets/one", Asks("first"));
            w.Add("deep/x/y.txt", "y"u8);
        }, "data.pak");
        using var session = new EditorSession(new GameData(Path.GetDirectoryName(game)!, false) { Types = AsksData.Kinds });
        _ = session.Checks;
        session.Open(CheckTesting.Mod(w => w.Add("notes/x.json", "{}"u8)));
        SameAsPlain(session, "opened");
        // The record asking for the mounts is checked again (the open pack is one more mount, whatever it holds).
        Assert.True(session.Checks.GameRechecked > 0);
        Assert.Contains(session.EntriesWithProblems, e => e.Path == "asks/mounts");
        Assert.Contains(session.EntriesWithProblems, e => e.Path == "asks/elsewhere");
        var added = session.Add("data/new", RecordDraft.From(Asks("added")));
        SameAsPlain(session, "a path asked about added");
        var deep = session.Add("deep/x/z", RecordDraft.From(Asks("deeper")));
        SameAsPlain(session, "a path below a folder listed added");
        session.Commit(session.At("targets/one"), RecordDraft.From(Asks("changed")));
        SameAsPlain(session, "a game entry loaded changed");
        // No data as edited: the checks without the data, as the plain run's.
        var beside = session.Add("notes/x", RecordDraft.From(Asks("beside")));
        SameAsPlain(session, "entries that can't be mounted together");
        Assert.NotNull(session.Checks.DataProblem);
        Assert.DoesNotContain(session.EntriesWithProblems, e => e.Path.StartsWith("asks/", StringComparison.Ordinal));
        session.Remove(beside);
        session.Remove(deep);
        session.Remove(added);
        SameAsPlain(session, "back");
    }

    /// <summary>Another pack opened in the same session: its game entries checked over its own game's packs, as the plain run does.</summary>
    [Fact]
    public void AnotherPackOpenedIsCheckedOverItsOwnBase()
    {
        var theme = ModCheckTesting.GameRecord<ThemeSpec>("audio/themes/alder-vale");
        var instrumentPath = MusicNames.PathOf(MusicNames.Instruments, theme.Sections.Values.SelectMany(s => s.Layers ?? []).First(l => l.Type == "pad").Instrument!);
        var instrument = ModCheckTesting.GameRecord<InstrumentSpec>(instrumentPath);
        using var session = CheckTesting.Session(w => w.AddRecord("audio/effects/chime", ModCheckTesting.Chime));
        SameAsPlain(session, "the first pack");
        Assert.Empty(session.EntriesWithProblems);
        session.Open(CheckTesting.Mod(w => w.AddRecord(instrumentPath, instrument with { Voices = [] })));
        SameAsPlain(session, "another pack");
        Assert.Contains(session.EntriesWithProblems, e => e.Path == "audio/themes/alder-vale");
    }

    /// <summary>
    /// A game folder of the committed audio.pak and ui.pak with data.pak holding the game's side made over them (the user's
    /// Q196, <see cref="GameCheckResults"/>), the kinds of <paramref name="kinds"/> (the engine's by default).
    /// </summary>
    static string ShippingGame(TempFolder folder, RecordTypes? kinds = null)
    {
        var packs = folder["game"];
        Directory.CreateDirectory(packs);
        foreach (var name in new[] { "audio.pak", "ui.pak" })
            File.Copy(Path.Combine(TestPaths.Packs, name), Path.Combine(packs, name));
        ModCheckTesting.Mod(folder, "game/data.pak", _ => { });
        var mounts = Statventure.Core.Application.GamePackFiles(packs).Select(Mount.Pack).ToList();
        var made = GameCheckResults.Make(mounts, kinds ?? RecordTypes.Engine);
        ModCheckTesting.Mod(folder, "game/data.pak", w => w.AddRecord(GameCheckResults.Path, made));
        return packs;
    }

    /// <summary>
    /// With the game's side shipped in the game's packs (Q196), the same changes made in a session that takes it and in one
    /// that runs plainly (every game record read and checked, Q195's fallback): after each, every entry shows the same
    /// problems and the data the same problem, and Save As finds the same; the game's records that nothing changed touches
    /// and that have no problems stay unread in the first (only those the changes touch are read), every one is read and let
    /// go in the second.
    /// </summary>
    [Fact]
    public void WithTheGameSideShippedEveryChangeShowsWhatThePlainRunShowsReadingOnlyWhatItTouches()
    {
        using var folder = new TempFolder();
        var packs = ShippingGame(folder);
        var theme = ModCheckTesting.GameRecord<ThemeSpec>("audio/themes/alder-vale");
        var instrumentPath = MusicNames.PathOf(MusicNames.Instruments, theme.Sections.Values.SelectMany(s => s.Layers ?? []).First(l => l.Type == "pad").Instrument!);
        var instrument = ModCheckTesting.GameRecord<InstrumentSpec>(instrumentPath);
        var order = ModCheckTesting.GameRecord<ThemeOrder>("audio/theme-order");
        var mod = CheckTesting.Mod(w => w.AddRecord("audio/effects/chime", ModCheckTesting.Chime));
        using var shipped = new EditorSession(new GameData(packs, false));
        using var plain = new EditorSession(new GameData(packs, false));
        plain.Checks.GameSideShortcut = false;
        shipped.Open(mod);
        plain.Open(mod);
        int Unread(EditorSession session) => session.Entries.Count(e => e.IsUnread);
        var listed = Unread(shipped);
        Assert.True(listed > 100);
        var used = new HashSet<string> { instrumentPath, "audio/theme-order" };
        void Same(string when)
        {
            shipped.Checks.Run();
            plain.Checks.Run();
            var fast = Shown(shipped);
            var slow = Shown(plain);
            Assert.True(slow.SequenceEqual(fast), $"{when}: plain [{string.Join(" | ", slow)}] but [{string.Join(" | ", fast)}]");
            // (The plain run reads every one and lets each go: only those with a problem, used or changed are held after it.)
            Assert.All(plain.Entries.Where(e => e is { Source: EntrySource.Game, IsRecord: true, IsUnread: false }), e => Assert.True(e.Problems.Count > 0 || used.Contains(e.Path), e.Path));
            var ticked = new[] { "audio/effects/chime", instrumentPath, "audio/theme-order" }.Select(p => p).ToList();
            List<string> SaveAs(EditorSession session) =>
                [.. session.SaveAsProblems(session.SaveEntries.Where(e => ticked.Contains(e.Path)), Path.Combine(folder.Root, "subset.pak")).Select(p => p.ToString())];
            Assert.Equal(SaveAs(plain), SaveAs(shipped));
        }
        void Both(Action<EditorSession> change)
        {
            change(shipped);
            change(plain);
        }
        Same("opened");
        Assert.Empty(shipped.EntriesWithProblems);
        // Nothing of the game's touched: the game's records stay unread (the music folders' listing touches none of them).
        Assert.Equal(listed, Unread(shipped));
        Both(s => s.Change(s.At("audio/effects/chime"), "Level", 0.5));
        Same("the chime's level");
        Assert.Equal(listed, Unread(shipped));
        // The instrument the themes play made silent: the themes are refused, each read and checked again.
        Both(s =>
        {
            s.Use(s.At(instrumentPath));
            s.Commit(s.At(instrumentPath), RecordDraft.From(instrument with { Voices = [] }));
        });
        Same("the instrument silent");
        Assert.Contains(shipped.EntriesWithProblems, e => e.Path == "audio/themes/alder-vale");
        var touched = Unread(shipped);
        Assert.InRange(touched, 1, listed - 2);
        Assert.False(shipped.At("audio/themes/alder-vale").IsUnread);
        Assert.True(shipped.At("audio/rooms/hall").IsUnread || theme.Room == "hall");
        // Back as the game has it, the theme order changed (naming a theme the data lacks), a room that doesn't build, removed.
        Both(s => s.Commit(s.At(instrumentPath), RecordDraft.From(instrument)));
        Same("the instrument back");
        Assert.Empty(shipped.EntriesWithProblems);
        Both(s =>
        {
            s.Use(s.At("audio/theme-order"));
            s.Commit(s.At("audio/theme-order"), RecordDraft.From(order with { Themes = [.. order.Themes, "nowhere"] }));
        });
        Same("the order changed");
        Assert.Contains(shipped.EntriesWithProblems, e => e.Path == "audio/theme-order");
        EditorEntry blank = null!, blankToo = null!;
        blank = shipped.Add("audio/rooms/new", RecordDraft.Blank(typeof(RoomSpec)));
        blankToo = plain.Add("audio/rooms/new", RecordDraft.Blank(typeof(RoomSpec)));
        Same("a room that doesn't build");
        shipped.Remove(blank);
        plain.Remove(blankToo);
        Same("the room removed");
        // Another pack opened: its side shipped too.
        var other = CheckTesting.Mod(w => w.AddRecord(instrumentPath, instrument with { Voices = [] }));
        Both(s => s.Open(other));
        Assert.Equal(listed, Unread(shipped) + 1);
        Same("another pack");
        Assert.Contains(shipped.EntriesWithProblems, e => e.Path == "audio/themes/alder-vale");
        // A file the music's loading refuses (a folder it lists): the data's problem, as the plain run's.
        var echo = CheckTesting.Mod(w => w.Add("audio/rooms/echo", "Not a room."u8));
        Both(s => s.Open(echo));
        Same("a file the music refuses");
        Assert.Contains("audio/rooms/echo", shipped.Checks.DataProblem);
    }

    /// <summary>
    /// The side shipped made with kinds the session doesn't all know (the tests' creatures): the game's creature is
    /// unreadable here, so the game's dark part naming it (a reference to a creature, clean over the game's packs with the
    /// kinds the side was made with) is read and checked, and refused as the plain run refuses it, not taken as clean.
    /// </summary>
    [Fact]
    public void AGameRecordAskingAboutOneOfAKindNotKnownHereIsReadAndChecked()
    {
        using var folder = new TempFolder();
        var packs = folder["game"];
        void Fill(PackWriter w)
        {
            w.AddRecord("parts/arm", new Part { Name = "ogre", Shade = Shade.Dark });
            w.AddRecord("parts/leg", new Part { Name = "arm" });
            w.AddRecord("creatures/ogre", new Creature { Name = "ogre" });
            // One refused over the game's packs alone (the side ships its problem: it is read and shows it).
            w.AddRecord("parts/hand", new Part { Name = "nowhere" });
        }
        ModCheckTesting.Mod(folder, "game/data.pak", Fill);
        var mounts = Statventure.Core.Application.GamePackFiles(packs).Select(Mount.Pack).ToList();
        var both = new RecordTypes(new Dictionary<string, Type>(RecordTypes.Engine.ByName) { ["test.part"] = typeof(Part), ["test.creature"] = typeof(Creature) });
        var made = GameCheckResults.Make(mounts, both);
        Assert.True(made.Find("parts/arm")!.CleanWith(new HashSet<string>()));
        ModCheckTesting.Mod(folder, "game/data.pak", w =>
        {
            Fill(w);
            w.AddRecord(GameCheckResults.Path, made);
        });
        var parts = new RecordTypes(new Dictionary<string, Type>(RecordTypes.Engine.ByName) { ["test.part"] = typeof(Part) });
        using var shipped = new EditorSession(new GameData(packs, false) { Types = parts });
        using var plain = new EditorSession(new GameData(packs, false) { Types = parts });
        plain.Checks.GameSideShortcut = false;
        var mod = CheckTesting.Mod(w => w.Add("notes/x.txt", "x"u8));
        shipped.Open(mod);
        plain.Open(mod);
        Assert.NotNull(shipped.Shipped);
        Assert.Equal(EntryContent.Unreadable, shipped.At("creatures/ogre").Content);
        shipped.Checks.Run();
        plain.Checks.Run();
        Assert.Equal(Shown(plain), Shown(shipped));
        Assert.Contains(shipped.EntriesWithProblems, e => e.Path == "parts/arm");
        Assert.Contains(shipped.EntriesWithProblems, e => e.Path == "parts/hand");
        // The part naming another part stays unread (nothing it asked about differs here).
        Assert.True(shipped.At("parts/leg").IsUnread);
    }
}
